#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using RackCad.Application.Renaming;
using RackCad.UI.Shell;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// Serializes <see cref="H200RenameWindowTests"/>. Its tests listen to the binding errors of the WHOLE process and push nested frames
    /// of the dispatcher (<c>Settle</c>) on the one STA thread of the suite (<see cref="StaTestRunner"/>): such a frame runs inside itself
    /// the bodies of OTHER test classes of the parallel collections, with their own windows, and their binding errors landed in this
    /// listener (the CI of the joint candidate OV23, «Cannot find source for binding with reference 'ElementName…'», while the local
    /// suite passed on the same SHA). Alone, the frame and the listener only see this window, so the assertion of no binding error keeps
    /// all its strength. Same remedy and idiom as <see cref="RealFocusWindowCollection"/>; the rest of the suite keeps its parallelism.
    /// Alone is not enough: a window that an earlier test made and never showed leaves its ElementName bindings queued in that thread, and the first
    /// frame of this class told their errors as its own. <c>Shown</c> empties the queue before it listens.
    /// </summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class RenameWindowNestedFrameCollection
    {
        public const string Name = "rackcad-rename-window-nested-frame";
    }

    /// <summary>
    /// H200: the real window of RACKRENOMBRAR with «Buscar», «Solo con errores», the counters, «Siguiente error» and «Localizar en el dibujo». The
    /// filters only hide lines; locating closes the window as picking does, and it opens again on the same batch with that line.
    /// </summary>
    [Collection(RenameWindowNestedFrameCollection.Name)]
    public sealed class H200RenameWindowTests
    {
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

        [ThreadStatic]
        private static int _unexpected;

        private static RackRenameOutcome Unexpected(RackRenamePlan plan)
        {
            _unexpected++;
            throw new InvalidOperationException("Nadie pidió aplicar.");
        }

        private static RackRenameWindow? Shown(RackRenameBatch batch, Action<RackRenameWindow> body)
        {
            RackRenameWindow? shown = null;
            StaTestRunner.Run(() =>
            {
                _unexpected = 0;
                Settle(); // what earlier tests left queued in this thread is not of this window
                var errors = new BindingErrors();
                PresentationTraceSources.Refresh();
                var source = PresentationTraceSources.DataBindingSource;
                var level = source.Switch.Level;
                source.Listeners.Add(errors);
                source.Switch.Level = SourceLevels.Error;
                var window = new RackRenameWindow(batch, Unexpected) { WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false, Left = -10000, Top = -10000 };
                shown = window;
                try
                {
                    window.Show();
                    window.UpdateLayout();
                    body(window);
                }
                finally
                {
                    window.Close();
                    source.Listeners.Remove(errors);
                    source.Switch.Level = level;
                }

                Assert.True(errors.Messages.Count == 0, string.Join(Environment.NewLine, errors.Messages)); // whole: they name the element
                Assert.Equal(0, _unexpected);
            });
            return shown;
        }

        private static I81BatchRig Blocked(int racks, params string[] locked)
        {
            var rig = I81BatchRig.Of(Enumerable.Repeat(1, racks).ToArray());
            foreach (var id in locked) rig.Lock(id);
            rig.Select(rig.RackIds.ToArray());
            return rig;
        }

        private static T Named<T>(RackRenameWindow window, string name) where T : class => Assert.IsType<T>(window.FindName(name));

        private static void Click(RackRenameWindow window, string button) => Named<Button>(window, button).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

        // A line that changes is looked at again by the view when the dispatcher gets to it, as it does in AutoCAD after each key.
        private static void Settle()
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
        }

        private static string[] Lines(DataGrid grid) => grid.Items.Cast<RackRenameItem>().Select(item => item.Row.RackId).ToArray();

        private static string[] Selected(DataGrid grid) => grid.SelectedItems.Cast<RackRenameItem>().Select(item => item.Row.RackId).OrderBy(id => id).ToArray();

        private static TextBlock WithAWrongBinding(string source)
        {
            var text = new TextBlock();
            text.SetBinding(TextBlock.TextProperty, new Binding("Text") { ElementName = source });
            return text;
        }

        /// <summary>What another test left queued in the thread is not told as of this window; a wrong binding of the window itself still is.</summary>
        [Fact]
        public void OnlyTheBindingErrorsOfThisWindowAreTold()
        {
            var batch = Blocked(1).Batch;
            StaTestRunner.Run(() =>
            {
                WithAWrongBinding("DeOtraPrueba"); // the same turn of the thread: nothing can empty the queue in between
                Shown(batch, _ => Settle());
            });

            var told = Assert.ThrowsAny<Exception>(() => Shown(batch, window =>
            {
                ((Panel)Named<TextBox>(window, "PrefixBox").Parent).Children.Add(WithAWrongBinding("DeEstaVentana"));
                Settle();
            }));
            Assert.Contains("DeEstaVentana", told.Message);
        }

        [Fact]
        public void TheFiltersHideLinesAndTheBatchStaysWholeAndInItsOrder()
        {
            var rig = Blocked(3, "B");
            var plan = rig.Batch.Plan;
            Shown(rig.Batch, window =>
            {
                var grid = Named<DataGrid>(window, "RacksGrid");
                var counters = Named<TextBlock>(window, "CountersTextBlock");
                Assert.Equal("Incluidos: 3 · Excluidos: 0 · Bloqueados: 1", counters.Text);
                grid.SelectedItems.Add(rig.Batch.Items[0]);
                grid.SelectedItems.Add(rig.Batch.Items[1]);

                Named<TextBox>(window, "SearchBox").Text = "VIEJO";
                Assert.Equal(new[] { "A", "B", "C" }, Lines(grid));
                Named<TextBox>(window, "SearchBox").Text = "viejo b";
                Assert.Equal(new[] { "B" }, Lines(grid));
                Assert.Equal(new[] { "B" }, Selected(grid)); // what is still seen stays selected
                Assert.EndsWith("Se ven 1 de 3", counters.Text);

                // Moving with hidden lines is closed, and says why.
                var up = Named<Button>(window, "UpButton");
                Assert.False(up.IsEnabled);
                Assert.Contains("hay filas que no se ven", (string)up.ToolTip);

                Named<TextBox>(window, "SearchBox").Text = string.Empty;
                Named<CheckBox>(window, "OnlyBlockedCheck").IsChecked = true;
                Assert.Equal(new[] { "B" }, Lines(grid));
                Named<CheckBox>(window, "OnlyBlockedCheck").IsChecked = false;
                Assert.Equal(new[] { "A", "B", "C" }, Lines(grid));

                Assert.Same(plan, rig.Batch.Plan);
                Assert.Equal(new[] { "A", "B", "C" }, rig.RackIds);
            });
        }

        [Fact]
        public void ALineIsLookedAtAgainWhenItChangesAndTheTakenOutWithAReasonStay()
        {
            var rig = Blocked(3, "A");
            Shown(rig.Batch, window =>
            {
                var grid = Named<DataGrid>(window, "RacksGrid");
                Named<TextBox>(window, "SearchBox").Text = "VNA 2";
                Assert.Empty(Lines(grid));
                Named<TextBox>(window, "PrefixBox").Text = "VNA "; // the new names change, and the line that now has it comes into sight
                Settle();
                Assert.Equal(new[] { "C" }, Lines(grid));

                Named<TextBox>(window, "SearchBox").Text = string.Empty;
                Named<CheckBox>(window, "OnlyBlockedCheck").IsChecked = true;
                Assert.Equal(new[] { "A" }, Lines(grid));
                rig.Batch.Items[1].IsIncluded = false; // B taken out by hand has no reason: it is not blocked
                Settle();
                Assert.Equal(new[] { "A" }, Lines(grid));
                rig.Batch.RemoveWithErrors(); // A taken out keeps its reason
                Settle();
                Assert.Equal(new[] { "A" }, Lines(grid));
                Assert.Equal("Incluidos: 1 · Excluidos: 2 · Bloqueados: 1 · Se ven 1 de 3", Named<TextBlock>(window, "CountersTextBlock").Text);
            });
        }

        [Fact]
        public void TheNextErrorSelectsTheNextBlockedLineFromTheButtonAndFromF8()
        {
            var rig = Blocked(4, "B", "D");
            Shown(rig.Batch, window =>
            {
                var grid = Named<DataGrid>(window, "RacksGrid");
                var next = Named<Button>(window, "NextErrorButton");
                Assert.True(next.IsEnabled);
                Assert.Contains("F8", (string)next.ToolTip);
                Click(window, "NextErrorButton");
                Assert.Equal(new[] { "B" }, Selected(grid));
                Click(window, "NextErrorButton");
                Assert.Equal(new[] { "D" }, Selected(grid));

                var key = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window), 0, Key.F8) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
                window.RaiseEvent(key);
                Assert.True(key.Handled);
                Assert.Equal(new[] { "B" }, Selected(grid));
            });

            Shown(Blocked(2).Batch, window =>
            {
                var next = Named<Button>(window, "NextErrorButton");
                Assert.False(next.IsEnabled);
                Assert.Equal("Ningún rack de la tabla está bloqueado.", next.ToolTip);
            });
        }

        [Fact]
        public void LocatingClosesAsksForThatRackAndAppliesNothing()
        {
            var rig = Blocked(3, "B");
            var reads = rig.Reads;
            var shown = Shown(rig.Batch, window =>
            {
                var grid = Named<DataGrid>(window, "RacksGrid");
                var locate = Named<Button>(window, "LocateButton");
                Assert.False(locate.IsEnabled);
                Assert.Equal("Elige en la tabla la fila bloqueada que quieres ver en el dibujo.", locate.ToolTip);
                grid.SelectedItem = rig.Batch.Items[0];
                Assert.False(locate.IsEnabled);
                Assert.Contains("Solo se localizan las filas bloqueadas", (string)locate.ToolTip);
                grid.SelectedItem = rig.Batch.Items[1];
                Assert.True(locate.IsEnabled);
                Click(window, "LocateButton");
                Assert.False(window.IsVisible);
            });
            Assert.Equal(RackRenameAsked.Locate, shown!.Asked);
            Assert.Equal("B", shown.LocatedRackId);
            Assert.Equal(reads, rig.Reads);
            Assert.True(rig.Batch.Status.IsEmpty);
        }

        [Fact]
        public void TheTableComesBackAsItWasOnTheLocatedLineOrWithWhyNot()
        {
            var rig = Blocked(3, "C");
            Shown(rig.Batch, window =>
            {
                Named<TextBox>(window, "PrefixBox").Text = "VNA ";
                Named<CheckBox>(window, "OnlyBlockedCheck").IsChecked = true;
                Named<DataGrid>(window, "RacksGrid").SelectedItem = rig.Batch.Items[2];
                Click(window, "LocateButton");
            });
            StaTestRunner.Run(() => rig.Batch.Located("C", null)); // the same thread as the window, as in AutoCAD
            Shown(rig.Batch, window =>
            {
                var grid = Named<DataGrid>(window, "RacksGrid");
                Assert.Equal("VNA ", Named<TextBox>(window, "PrefixBox").Text);
                Assert.True(Named<CheckBox>(window, "OnlyBlockedCheck").IsChecked);
                Assert.Equal(new[] { "C" }, Lines(grid));
                Assert.Equal(new[] { "C" }, Selected(grid));
                Assert.Equal("LocateButton", ((FrameworkElement)FocusManager.GetFocusedElement(window)).Name);
                Assert.True(Named<EditorStatusPresenter>(window, "StatusPresenter").Message.IsEmpty);
                Assert.Equal(new[] { "VNA 1", "VNA 2", "—" }, rig.NewNames);
            });

            StaTestRunner.Run(() => rig.Batch.Located("C", "El dibujo de la tabla ya no es el activo: vuelve a él para localizar el rack."));
            Shown(rig.Batch, window =>
            {
                Assert.Contains("ya no es el activo", Named<EditorStatusPresenter>(window, "StatusPresenter").Message.Text);
                Assert.Equal(new[] { "C" }, Selected(Named<DataGrid>(window, "RacksGrid")));
            });

            // Opened again for another reason, it selects nothing of before.
            Shown(rig.Batch, window => Assert.Empty(Selected(Named<DataGrid>(window, "RacksGrid"))));
        }

        [Fact]
        public void ALineLeftInEditionDoesNotStopTheFilters()
        {
            var rig = Blocked(3, "B");
            Shown(rig.Batch, window =>
            {
                var grid = Named<DataGrid>(window, "RacksGrid");
                grid.SelectedItem = rig.Batch.Items[0];
                grid.CurrentCell = new DataGridCellInfo(rig.Batch.Items[0], grid.Columns[0]);
                Assert.True(grid.BeginEdit()); // F2 on «Incluir»
                Named<TextBox>(window, "SearchBox").Text = "viejo b";
                Assert.Equal(new[] { "B" }, Lines(grid));
                Named<CheckBox>(window, "OnlyBlockedCheck").IsChecked = true;
                Assert.Equal(new[] { "B" }, Lines(grid));
                Assert.EndsWith("Se ven 1 de 3", Named<TextBlock>(window, "CountersTextBlock").Text);
            });
        }

        [Fact]
        public void WhatLocatingSaidIsOnlyForTheWindowThatComesAfterIt()
        {
            var rig = Blocked(2, "A");
            StaTestRunner.Run(() => rig.Batch.Located("A", "Las vistas que elegiste de este rack no tienen una extensión que enseñar en el dibujo."));
            Shown(rig.Batch, window => Assert.Contains("no tienen una extensión", Named<EditorStatusPresenter>(window, "StatusPresenter").Message.Text));
            Shown(rig.Batch, window => Assert.True(Named<EditorStatusPresenter>(window, "StatusPresenter").Message.IsEmpty)); // a picking that was cancelled
        }

        [Fact]
        public void TheNewControlsHaveTheirNameAndSayWhatTheyDoForWhoDoesNotSeeThem()
        {
            Shown(Blocked(2, "A").Batch, window =>
            {
                Assert.Equal("_Buscar", LabelsOf(window)["SearchBox"]);
                Assert.Equal("Solo con e_rrores", Named<CheckBox>(window, "OnlyBlockedCheck").Content);
                Assert.Equal(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(Named<TextBlock>(window, "CountersTextBlock")));
                Assert.False(string.IsNullOrEmpty(AutomationProperties.GetName(Named<TextBlock>(window, "CountersTextBlock"))));
                foreach (var name in new[] { "NextErrorButton", "LocateButton" })
                {
                    var button = Named<Button>(window, name);
                    Assert.Equal(button.ToolTip, AutomationProperties.GetHelpText(button));
                    Assert.False(button.IsDefault || button.IsCancel);
                }

                var key = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window), 0, Key.F) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
                window.RaiseEvent(key); // without Control it is a letter like any other
                Assert.False(key.Handled);
            });
        }

        private static Dictionary<string, string> LabelsOf(RackRenameWindow window)
        {
            var labels = new Dictionary<string, string>();
            foreach (var label in Descendants<Label>(window)) labels[((FrameworkElement)label.Target).Name] = (string)label.Content;
            return labels;
        }

        private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
        {
            for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
                if (child is T found) yield return found;
                foreach (var below in Descendants<T>(child)) yield return below;
            }
        }
    }
}
