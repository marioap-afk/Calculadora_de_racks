#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using RackCad.Application.Renaming;
using RackCad.UI.Shell;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>I-81: the real window of RACKRENOMBRAR (N-24 and N-25 of the Freeze; archetype C of ADR-0029).</summary>
    public sealed class I81WindowTests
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

        /// <summary>The window shown off the screen, and no binding error in all the body.</summary>
        private static void Shown(RackRenameBatch batch, Func<RackRenamePlan, RackRenameOutcome> apply, Action<RackRenameWindow> body)
            => StaTestRunner.Run(() =>
            {
                _unexpected = 0;
                var errors = new BindingErrors();
                PresentationTraceSources.Refresh();
                var source = PresentationTraceSources.DataBindingSource;
                var level = source.Switch.Level;
                source.Listeners.Add(errors);
                source.Switch.Level = SourceLevels.Error;
                var window = new RackRenameWindow(batch, apply) { WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false, Left = -10000, Top = -10000 };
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

                Assert.Empty(errors.Messages);
                Assert.Equal(0, _unexpected);
            });

        private static T Named<T>(RackRenameWindow window, string name) where T : class => Assert.IsType<T>(window.FindName(name));

        private static void Click(RackRenameWindow window, string button) => Named<Button>(window, button).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

        // The batch takes what fails while it applies as a write that failed and says it: throwing here would be seen by nobody. Shown looks at it.
        private static RackRenameOutcome Unexpected(RackRenamePlan plan)
        {
            _unexpected++;
            throw new InvalidOperationException("Nadie pidió aplicar.");
        }

        [ThreadStatic]
        private static int _unexpected;

        private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is T found) yield return found;
                foreach (var below in Descendants<T>(child)) yield return below;
            }
        }

        [Fact]
        public void TheTableShowsEveryRackAndTheFieldsChangeItAsTheyAreWritten()
        {
            var rig = I81BatchRig.Of(1, 2);
            Shown(rig.Batch, Unexpected, window =>
            {
                var grid = Named<DataGrid>(window, "RacksGrid");
                Assert.Equal(new[] { "Incluir", "Orden", "Nombre actual", "Sistema", "Fondos", "Nombre nuevo", "Estado" }, grid.Columns.Select(column => (string)column.Header));
                Assert.Equal(2, grid.Items.Count);

                Named<TextBox>(window, "PrefixBox").Text = "VNA ";
                Named<TextBox>(window, "SuffixBox").Text = " N";
                Named<CheckBox>(window, "PerFondoCheck").IsChecked = true;
                Named<Expander>(window, "AdvancedExpander").IsExpanded = true;
                Named<TextBox>(window, "SeparatorBox").Text = "+";
                Named<TextBox>(window, "IncrementBox").Text = "5";
                Named<TextBox>(window, "DigitsBox").Text = "2";
                Assert.Equal(new[] { "VNA 01 N", "VNA 06+11 N" }, rig.NewNames);
                Named<ComboBox>(window, "OrderBox").SelectedValue = RackRenameOrder.RightToLeft;
                Assert.Equal(new[] { "B", "A" }, rig.RackIds);
                Named<ComboBox>(window, "NumberingBox").SelectedValue = RackNameNumbering.Alphabetic;
                Assert.Equal("A", Named<TextBox>(window, "StartBox").Text);
                Assert.False(Named<TextBox>(window, "DigitsBox").IsEnabled);

                window.UpdateLayout();
                var shown = Descendants<TextBlock>(grid).Select(text => text.Text).ToList();
                Assert.Contains("VNA A+F N", shown);
                Assert.Contains("Viejo A", shown);
                Assert.Contains("Selectivo", shown);
                Descendants<CheckBox>(grid).First().IsChecked = false;
                Assert.Equal(new[] { "—", "VNA A N" }, rig.NewNames);
                Assert.Equal(1, rig.Reads);
            });
        }

        [Fact]
        public void ApplyingIsClosedWithItsReasonInSightWhileItCannotBeDone()
        {
            var rig = I81BatchRig.Of(1, 1);
            rig.Lock("A");
            rig.Select("A", "B");
            Shown(rig.Batch, rig.Apply, window =>
            {
                var apply = Named<Button>(window, "ApplyButton");
                Assert.False(apply.IsEnabled);
                Assert.Equal(rig.Batch.ApplyBlockedReason, apply.ToolTip);
                Assert.True(ToolTipService.GetShowOnDisabled(apply));
                Assert.Contains("mira su motivo en la tabla", Named<EditorStatusPresenter>(window, "ErrorsPresenter").Message.Text); // and written, not only on the pointer

                Click(window, "ErrorsButton");
                Assert.True(apply.IsEnabled);
                Assert.Null(apply.ToolTip);
                Assert.True(Named<EditorStatusPresenter>(window, "ErrorsPresenter").Message.IsEmpty);
                Assert.False(Named<Button>(window, "ErrorsButton").IsEnabled);
            });
        }

        [Fact]
        public void TheRowsThatAreSelectedStaySelectedWhenTheyMoveAndAreTakenOutTogether()
        {
            var rig = I81BatchRig.Of(1, 1, 1);
            Shown(rig.Batch, Unexpected, window =>
            {
                var grid = Named<DataGrid>(window, "RacksGrid");
                Assert.False(Named<Button>(window, "UpButton").IsEnabled);
                grid.SelectedItems.Add(rig.Batch.Items[1]);
                grid.SelectedItems.Add(rig.Batch.Items[2]);
                Assert.True(Named<Button>(window, "UpButton").IsEnabled);
                Click(window, "UpButton");
                Assert.Equal(new[] { "B", "C", "A" }, rig.RackIds);
                Assert.Equal(RackRenameOrder.Manual, Named<ComboBox>(window, "OrderBox").SelectedValue);
                Assert.Equal(2, grid.SelectedItems.Count);
                Click(window, "ExcludeButton");
                Assert.Equal(new[] { "—", "—", "1" }, rig.NewNames);
                Click(window, "IncludeButton");
                Assert.Equal(new[] { "1", "2", "3" }, rig.NewNames);
                Click(window, "DownButton");
                Assert.Equal(new[] { "A", "B", "C" }, rig.RackIds);
            });
        }

        [Fact]
        public void OnlyApplyingAppliesAndItClosesWhenTheDrawingHasIt()
        {
            var rig = I81BatchRig.Of(1, 1);
            var plans = new List<RackRenamePlan>();
            RackRenameWindow? shown = null;
            Shown(rig.Batch, plan => { plans.Add(plan); return rig.Apply(plan); }, window =>
            {
                shown = window;
                var closed = false;
                window.Closed += (_, _) => closed = true;
                rig.Rename("A", "Otro");
                Click(window, "ApplyButton");
                Assert.False(closed);
                Assert.Contains("no se escribió nada", Named<EditorStatusPresenter>(window, "StatusPresenter").Message.Text);
                Click(window, "ApplyButton");
                Assert.True(closed);
            });
            Assert.Equal(2, plans.Count);
            Assert.Same(rig.Batch.Plan, plans[1]); // what is applied is what the table shows
            Assert.Equal(RackRenameAsked.Nothing, shown!.Asked);
        }

        [Theory]
        [InlineData("SelectButton", RackRenameAsked.Select)]
        [InlineData("AddButton", RackRenameAsked.Add)]
        [InlineData("CancelButton", RackRenameAsked.Nothing)]
        public void TheOtherWaysOutApplyNothing(string button, RackRenameAsked asked)
        {
            var rig = I81BatchRig.Of(1, 1);
            RackRenameWindow? shown = null;
            Shown(rig.Batch, Unexpected, window =>
            {
                shown = window;
                Click(window, button);
                Assert.False(window.IsVisible);
            });
            Assert.Equal(asked, shown!.Asked);
            Assert.Equal(1, rig.Reads);
            Assert.True(rig.Batch.Status.IsEmpty); // and nothing was tried: an application that fails is said here
        }

        /// <summary>The key itself and the X of the window, with a plan that could be applied.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void EscapeAndTheXCloseWithoutApplying(bool isEscape)
        {
            var rig = I81BatchRig.Of(1, 1);
            RackRenameWindow? shown = null;
            Shown(rig.Batch, Unexpected, window =>
            {
                shown = window;
                Assert.True(Named<Button>(window, "ApplyButton").IsEnabled);
                if (isEscape) AccessKeyManager.ProcessKey(PresentationSource.FromVisual(window), "\x001B", false); // it answers whether more buttons have that key
                else window.Close();
                Assert.False(window.IsVisible);
            });
            Assert.Equal(RackRenameAsked.Nothing, shown!.Asked);
            Assert.Equal((1, true), (rig.Reads, rig.Batch.Status.IsEmpty));
        }

        /// <summary>Enter presses the default button of a window; here there is none, so it applies nothing.</summary>
        [Fact]
        public void EnterPressesNothing()
        {
            Shown(I81BatchRig.Of(1, 1).Batch, Unexpected, window =>
            {
                Assert.False(AccessKeyManager.IsKeyRegistered(PresentationSource.FromVisual(window), "\x000D"));
                Assert.True(window.IsVisible);
            });
        }

        [Fact]
        public void ANameThatIsCutCanBeReadWhole()
        {
            var rig = I81BatchRig.Of(1);
            rig.Batch.Prefix = new string('W', 200) + " ";
            Shown(rig.Batch, Unexpected, window =>
            {
                var cells = Descendants<TextBlock>(Named<DataGrid>(window, "RacksGrid")).ToList();
                Assert.Equal(rig.NewNames[0], cells.Single(text => text.Text == rig.NewNames[0]).ToolTip);
                Assert.Equal("Viejo A", cells.Single(text => text.Text == "Viejo A").ToolTip);
            });
        }

        [Fact]
        public void EscapeCancelsAndEnterAppliesNothing()
        {
            var rig = I81BatchRig.Of(1, 1);
            Shown(rig.Batch, Unexpected, window =>
            {
                var buttons = new[] { "SelectButton", "AddButton", "UpButton", "DownButton", "ExcludeButton", "IncludeButton", "ErrorsButton", "CancelButton", "ApplyButton" }.Select(name => Named<Button>(window, name)).ToList();
                Assert.Equal("CancelButton", Assert.Single(buttons, button => button.IsCancel).Name);
                Assert.DoesNotContain(buttons, button => button.IsDefault);
            });
        }

        [Fact]
        public void ItOpensOnTheFirstFieldOrOnPickingWhenThereIsNothing()
        {
            Shown(I81BatchRig.Of(1).Batch, Unexpected, window => Assert.Equal("PrefixBox", ((FrameworkElement)FocusManager.GetFocusedElement(window)).Name));
            Shown(new RackRenameBatch(), Unexpected, window =>
            {
                Assert.Equal("SelectButton", ((FrameworkElement)FocusManager.GetFocusedElement(window)).Name);
                Assert.Equal("Elige en el dibujo los racks que quieres renombrar.", Named<Button>(window, "ApplyButton").ToolTip);
            });
        }

        [Fact]
        public void ItOpensAgainAsItWasAfterPicking()
        {
            var rig = I81BatchRig.Of(1, 1, 1);
            rig.Select("C", "A");
            Shown(rig.Batch, Unexpected, window =>
            {
                Named<TextBox>(window, "PrefixBox").Text = "VNA ";
                Click(window, "AddButton");
            });
            StaTestRunner.Run(() => rig.AddPicked("B")); // the same thread as the window, as in AutoCAD
            Shown(rig.Batch, Unexpected, window =>
            {
                Assert.Equal("VNA ", Named<TextBox>(window, "PrefixBox").Text);
                Assert.Equal(RackRenameOrder.Clicks, Named<ComboBox>(window, "OrderBox").SelectedValue);
                Assert.Equal(new[] { "VNA 1", "VNA 2", "VNA 3" }, rig.NewNames);
                Assert.Equal(new[] { "C", "A", "B" }, rig.RackIds);
            });
        }

        [Fact]
        public void EveryFieldHasItsNameForWhoDoesNotSeeIt()
        {
            Shown(I81BatchRig.Of(1).Batch, Unexpected, window =>
            {
                Named<Expander>(window, "AdvancedExpander").IsExpanded = true;
                window.UpdateLayout();
                var labels = Descendants<Label>(window).ToDictionary(label => ((FrameworkElement)label.Target).Name, label => (string)label.Content);
                foreach (var field in new[] { "OrderBox", "NumberingBox", "StartBox", "PrefixBox", "SuffixBox", "IncrementBox", "DigitsBox", "SeparatorBox" }) Assert.True(labels.ContainsKey(field), field);
            });
        }
    }
}
