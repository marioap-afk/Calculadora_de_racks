#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using RackCad.Application.VentanaRackCad;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-80 (ID78): the button and the menu «Posición y tamaño» in the RackCad window, without AutoCAD. What each action does to the palette is
    /// in RackCadPlacementTests; here, what the user sees and that the rest of the window is left as it was.
    /// </summary>
    [Collection(RealFocusWindowCollection.Name)] // one of them puts the keyboard in a window: nothing else runs meanwhile
    public class RackCadPlacementMenuTests
    {
        private static readonly RackCadMonitor Main = new("MAIN", new ScreenRect(0, 0, 1920, 1080), new ScreenRect(0, 0, 1920, 1032), true);
        private static readonly RackCadMonitor Left = new("LEFT", new ScreenRect(-1920, 0, 1536, 864), new ScreenRect(-1920, 0, 1536, 816), false);

        private sealed class SurfaceDouble : IRackCadPaletteSurface
        {
            public ScreenRect Rect { get; set; } = new(300, 200, 700, 700);

            public bool Docked { get; set; }

            public List<RackCadMonitor> Monitors { get; } = new() { Main, Left };

            public Exception? Fault { get; set; }

            public bool Stubborn { get; set; }

            public bool NoReading { get; set; }

            public int Gestures { get; private set; }

            public int Reads { get; private set; }

            public RackCadPaletteReading Read()
            {
                Reads++;
                return NoReading ? null! : new RackCadPaletteReading { Rect = Rect, IsDocked = Docked, Monitors = Monitors.ToList() };
            }

            public void Float() => Do(() => Docked = false);

            public void Place(ScreenRect rect) => Do(() => Rect = rect);

            public void Dock(bool left) => Do(() => Docked = true);

            private void Do(Action gesture)
            {
                Gestures++;
                if (Fault != null) throw Fault;
                if (!Stubborn) gesture();
            }
        }

        private sealed class BindingErrors : TraceListener
        {
            public List<string> Messages { get; } = new();

            public override void Write(string? message)
            {
            }

            public override void WriteLine(string? message)
            {
                if (message != null) Messages.Add(message);
            }
        }

        private static void WithBindingErrors(Action<BindingErrors> body)
        {
            var errors = new BindingErrors();
            PresentationTraceSources.Refresh();
            var source = PresentationTraceSources.DataBindingSource;
            var level = source.Switch.Level;
            source.Listeners.Add(errors);
            source.Switch.Level = SourceLevels.Error;
            try
            {
                body(errors);
            }
            finally
            {
                source.Listeners.Remove(errors);
                source.Switch.Level = level;
            }
        }

        private static (RackCadWindowView View, SurfaceDouble Surface) Window(DraftRig? rig = null)
        {
            var surface = new SurfaceDouble();
            var view = new RackCadWindowView((rig ?? new DraftRig()).Window);
            view.UsePlacement(new RackCadPlacementController(surface));
            Lay(view);
            return (view, surface);
        }

        private static void Lay(FrameworkElement view, double width = 900, double height = 900)
        {
            view.Measure(new Size(width, height));
            view.Arrange(new Rect(0, 0, width, height));
            view.UpdateLayout();
        }

        private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is T match) yield return match;
                foreach (var nested in Descendants<T>(child)) yield return nested;
            }
        }

        private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

        private static List<Button> Entries(RackCadWindowView view) => Descendants<Button>(view.PlacementMenu).ToList();

        private static Button Entry(RackCadWindowView view, string name) => Entries(view).Single(b => AutomationProperties.GetName(b) == name);

        private static bool IsOpen(RackCadWindowView view) => view.PlacementMenu.Visibility == Visibility.Visible;

        private static void Open(RackCadWindowView view)
        {
            Click(view.PlacementButton);
            Lay(view);
            Assert.True(IsOpen(view));
        }

        [Fact]
        public void TheButtonIsShownOnlyWhenTheWindowHasItsPlacementAndTheMenuHasEveryAction()
        {
            StaTestRunner.Run(() =>
            {
                var without = new RackCadWindowView(new DraftRig().Window);
                Lay(without);
                Assert.Equal(Visibility.Collapsed, without.PlacementButton.Visibility);

                var (view, surface) = Window();
                Assert.Equal(Visibility.Visible, view.PlacementButton.Visibility);
                Assert.False(IsOpen(view));
                Assert.Equal(0, surface.Reads); // nothing is read until the user opens it

                Open(view);
                Assert.Equal(
                    new[]
                    {
                        "Mover a Monitor 1 (a la izquierda)", "Mover a Monitor 2 (principal), monitor actual", "Mover al siguiente monitor",
                        "Maximizar", "Restaurar tamaño anterior", "Mitad izquierda", "Mitad derecha", "Centrar en pantalla",
                        "Acoplar a la izquierda", "Acoplar a la derecha", "Desacoplar", "Restablecer posición y tamaño",
                    },
                    Entries(view).Select(AutomationProperties.GetName));
                Assert.Equal("Flotando en Monitor 2 (principal)", view.PlacementMenu.WhereText.Text);
                Assert.Equal(Visibility.Collapsed, view.PlacementMenu.NoticeText.Visibility);
                Assert.Equal(Visibility.Collapsed, view.PlacementMenu.MessageText.Visibility);
                Assert.Equal(1, surface.Reads);
                Assert.Equal(0, surface.Gestures);

                Click(view.PlacementButton); // the same button closes it
                Assert.False(IsOpen(view));
            });
        }

        [Fact]
        public void AnActionThatIsDoneClosesTheMenuAndOneThatIsNotSaysWhyAndStays()
        {
            StaTestRunner.Run(() =>
            {
                var (view, surface) = Window();
                Open(view);
                Click(Entry(view, "Maximizar"));
                Assert.Equal(Main.WorkArea, surface.Rect);
                Assert.False(IsOpen(view));

                Open(view);
                Assert.Equal("Maximizada en Monitor 2 (principal)", view.PlacementMenu.WhereText.Text);
                surface.Stubborn = true;
                Click(Entry(view, "Mitad izquierda"));
                Assert.True(IsOpen(view));
                Assert.Equal("AutoCAD no dejó la ventana como se pidió.", view.PlacementMenu.MessageText.Text);

                surface.Fault = new InvalidOperationException("eNoWindow");
                Lay(view);
                Click(Entry(view, "Mitad izquierda"));
                Assert.True(IsOpen(view));
                Assert.Equal("AutoCAD no pudo hacerlo: eNoWindow", view.PlacementMenu.MessageText.Text);
                Lay(view);
                Assert.Equal(12, Entries(view).Count);

                (surface.Fault, surface.Stubborn) = (null, false);
                Click(Entry(view, "Restaurar tamaño anterior"));
                Assert.Equal(new ScreenRect(300, 200, 700, 700), surface.Rect);
                Assert.False(IsOpen(view));
                Open(view); // an old message is not kept
                Assert.Equal(Visibility.Collapsed, view.PlacementMenu.MessageText.Visibility);
            });
        }

        [Fact]
        public void AnEntryThatCannotBeUsedIsOffAndItsReasonIsSeen()
        {
            StaTestRunner.Run(() =>
            {
                var (view, surface) = Window();
                surface.Monitors.Remove(Left);
                Open(view);
                foreach (var name in new[] { "Mover a Monitor 1 (principal), monitor actual", "Mover al siguiente monitor" })
                {
                    var entry = Entry(view, name);
                    Assert.False(entry.IsEnabled);
                    Assert.Equal("Solo hay un monitor.", entry.ToolTip);
                    Assert.True(ToolTipService.GetShowOnDisabled(entry));
                    Assert.Equal("Solo hay un monitor.", AutomationProperties.GetHelpText(entry));
                }

                Assert.Equal("Solo hay un monitor.", view.PlacementMenu.NoticeText.Text);
                Assert.Equal("La ventana no está acoplada.", Entry(view, "Desacoplar").ToolTip);
                Assert.True(Entry(view, "Maximizar").IsEnabled);
                Assert.Null(Entry(view, "Maximizar").ToolTip);
            });
        }

        [Theory]
        [InlineData(300, 320)] // the minimum of the palette
        [InlineData(269, 308)] // and what its frame leaves of it
        public void InTheNarrowestWindowTheButtonIsWholeAndTheMenuFitsAndScrolls(double width, double height)
        {
            StaTestRunner.Run(() =>
            {
                var (view, _) = Window();
                Lay(view, width, height);
                var button = Bounds(view.PlacementButton, view);
                Assert.True(button.Left >= 0 && button.Right <= width && button.Width >= 24, button.ToString());

                Click(view.PlacementButton);
                Lay(view, width, height);
                var menu = Bounds(view.PlacementMenu, view);
                Assert.True(menu.Left >= 0 && menu.Right <= width && menu.Top >= button.Bottom && menu.Bottom <= height, menu.ToString());
                Assert.True(view.PlacementMenu.EntriesScroll.ScrollableHeight > 0);
                foreach (var entry in Entries(view)) Assert.True(Bounds(entry, view).Right <= width, AutomationProperties.GetName(entry));
                var last = Entries(view).Last();
                view.PlacementMenu.EntriesScroll.ScrollToBottom();
                Lay(view, width, height);
                Assert.True(Bounds(last, view).Bottom <= height, "«Restablecer» is reached by scrolling");
            });

            static Rect Bounds(FrameworkElement part, Visual view)
                => part.TransformToAncestor(view).TransformBounds(new Rect(0, 0, part.ActualWidth, part.ActualHeight));
        }

        [Fact]
        public void EscClosesItOnlyWhileItIsOpenAndAClickOutsideClosesItAndStillWorks()
        {
            StaTestRunner.Run(() =>
            {
                var (view, _) = Window();
                using var source = new HwndSource(new HwndSourceParameters("I80", 10, 10) { WindowStyle = 0 }); // never shown: it takes no focus

                Assert.False(Esc(view.PlacementButton, source)); // closed, Esc is not ours
                Open(view);
                Assert.True(Esc(Entry(view, "Maximizar"), source));
                Assert.False(IsOpen(view));

                Open(view);
                Assert.False(Press(Entry(view, "Maximizar")));
                Assert.True(IsOpen(view));
                Assert.False(Press(view.HelpButton));
                Assert.False(IsOpen(view));
            });

            static bool Esc(UIElement on, PresentationSource source)
            {
                var key = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent };
                on.RaiseEvent(key);
                return key.Handled;
            }

            static bool Press(UIElement on)
            {
                var press = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.PreviewMouseDownEvent };
                on.RaiseEvent(press);
                return press.Handled;
            }
        }

        [Fact]
        public void TheKeyboardIsInTheMenuWhenItOpensAndAfterAnActionThatIsNotDoneAndGoesBackToTheButton()
        {
            StaTestRunner.Run(() =>
            {
                var surface = new SurfaceDouble { Stubborn = true };
                var view = new RackCadWindowView(new DraftRig().Window);
                view.UsePlacement(new RackCadPlacementController(surface));

                // A window of its own, out of every screen and never activated.
                using var source = new HwndSource(new HwndSourceParameters("I80", 900, 900)
                {
                    PositionX = -30000, PositionY = -30000, WindowStyle = unchecked((int)0x90000000), ExtendedWindowStyle = 0x08000080,
                });
                source.RootVisual = view;
                Pump();
                view.PlacementButton.Focus();
                Click(view.PlacementButton);
                Pump();
                Assert.True(view.PlacementMenu.IsKeyboardFocusWithin);

                Entry(view, "Mitad izquierda").Focus();
                Click(Entry(view, "Mitad izquierda"));
                Pump(); // the entry that had the keyboard is gone
                Assert.Equal(RackCadPlacementController.ElsewhereText, view.PlacementMenu.MessageText.Text);
                Assert.True(view.PlacementMenu.IsKeyboardFocusWithin);

                var escape = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent };
                ((UIElement)Keyboard.FocusedElement).RaiseEvent(escape);
                Assert.True(escape.Handled);
                Assert.False(IsOpen(view));
                Pump();
                Assert.Same(view.PlacementButton, Keyboard.FocusedElement);

                Click(view.PlacementButton);
                Pump();
                surface.NoReading = true; // and with no entry left, the button has it
                Click(Entry(view, "Maximizar"));
                Pump();
                Assert.Empty(Entries(view));
                Assert.True(IsOpen(view));
                Assert.Same(view.PlacementButton, Keyboard.FocusedElement);
                Click(view.PlacementButton);

                surface.NoReading = surface.Stubborn = false;
                Click(view.PlacementButton);
                Pump();
                Click(Entry(view, "Maximizar"));
                Pump();
                Assert.False(IsOpen(view));
                Assert.Same(view.PlacementButton, Keyboard.FocusedElement);
            });

            static void Pump() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
        }

        [Fact]
        public void MovingAndDockingLeavesTheOpenDraftItsEditorAndTheWindowAsTheyWere()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new DraftRig();
                var (view, surface) = Window(rig);
                var editor = rig.New();
                editor.NumberLevels = !editor.NumberLevels; // a change that is not written
                editor.SelectedTab = 2;
                Assert.True(editor.IsDirty);
                Lay(view);
                var shown = view.NewSelectiveRackHost.Content;
                Assert.NotNull(shown);
                var before = (editor.NumberLevels, editor.IsDirty, editor.SelectedTab, rig.Window.Page, rig.Window.Drafts.Count, view.RackPageHost.Content);

                foreach (var name in new[]
                         {
                             "Mover al siguiente monitor", "Maximizar", "Mitad izquierda", "Mitad derecha", "Restaurar tamaño anterior", "Centrar en pantalla",
                             "Acoplar a la derecha", "Acoplar a la izquierda", "Desacoplar", "Restablecer posición y tamaño",
                         })
                {
                    Open(view);
                    Click(Entry(view, name));
                    Assert.False(IsOpen(view), name + ": " + view.PlacementMenu.MessageText.Text);
                }

                Assert.True(surface.Gestures >= 10);
                Assert.Same(editor, rig.Window.NewSelectiveEditor);
                Assert.Same(shown, view.NewSelectiveRackHost.Content);
                Assert.Equal(before, (editor.NumberLevels, editor.IsDirty, editor.SelectedTab, rig.Window.Page, rig.Window.Drafts.Count, view.RackPageHost.Content));
            });
        }

        [Fact]
        public void BeforeItsPlacementTheWindowHasNoBindingErrorOfTheMenu()
        {
            StaTestRunner.Run(() => WithBindingErrors(errors =>
            {
                var view = new RackCadWindowView(new DraftRig().Window);
                Lay(view);
                Assert.Null(view.PlacementMenu.DataContext); // never the one of the window, which has none of what the menu shows
                view.UsePlacement(new RackCadPlacementController(new SurfaceDouble()));
                Lay(view);
                Open(view);
                Assert.Empty(errors.Messages);
            }));
        }

        [Fact]
        public void TheMenuHasNoBindingErrorInAnyOfItsStates()
        {
            StaTestRunner.Run(() => WithBindingErrors(errors =>
            {
                var (view, surface) = Window();
                Open(view);
                Click(view.PlacementButton);
                surface.Monitors.Remove(Left);
                Open(view);
                Click(view.PlacementButton);
                surface.Docked = true;
                Open(view);
                Click(view.PlacementButton);
                surface.NoReading = true;
                Open(view);
                Assert.Equal("AutoCAD no dio la posición de la ventana.", view.PlacementMenu.NoticeText.Text);
                Assert.Empty(Entries(view));
                Assert.Empty(errors.Messages);
            }));
        }
    }
}
