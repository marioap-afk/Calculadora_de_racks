#nullable enable
using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.UI.Controls;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.LinkedSafetyFixture;
using static RackCad.UI.Tests.SelectiveHolguraLinkWindowTests;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 03 (P-L03-01 and 35): the linkable field of «Variante y medidas» in a window shown, with the keyboard, the open list and the
    /// mouse, and the fields of «Lo esencial» with the control both share. The rule of I-73 (<see cref="SelectiveTopeWhereMouseTests"/>) with
    /// that field inside: a choice of an open list never replaces the list it comes from. The keyboard focus is real.
    /// </summary>
    [Collection(RealFocusWindowCollection.Name)]
    public sealed class SelectiveLinkedSafetyWindowTests
    {
        // The editor in a window shown, on that tab; type = the family of «Variante y medidas».
        private static void Shown(SelectiveEditorViewModel vm, string? type, Action<SelectiveEditorView> body)
        {
            var view = new SelectiveEditorView(vm);
            var window = new Window { Content = view, Width = 1500, Height = 900, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
            window.Show();
            try
            {
                Pump();
                view.Tabs.SelectedItem = type == null ? view.RackTab : view.SafetyTab;
                Pump();
                if (type != null) vm.SafetyPanel.Pick(type);
                Pump();
                body(view);
            }
            finally
            {
                window.Close();
            }
        }

        private static LinkedPropertyEditor EditorOf(DependencyObject view, SelectiveLinkedFieldItem item)
            => Assert.Single(Descendants<LinkedPropertyEditor>(view), editor => ReferenceEquals(editor.Session, item.Session));

        private static bool ListOpen(LinkedPropertyEditor editor) => editor.Children.OfType<Popup>().Single().IsOpen;

        private static Button Unlink(DependencyObject view, SelectiveLinkedFieldItem item)
            => Assert.Single(Descendants<Button>(view), button => ReferenceEquals(button.DataContext, item) && Equals(button.Content, "Desvincular"));

        // ------------------------------------------------------------------ the panel

        [Fact]
        public void ASyntheticFamilyRowIsLinkedWrittenAndReopenedInTheWindow() => StaTestRunner.Run(() =>
        {
            var rig = Rig();
            var drawn = Authored(Carrying(Parrilla));
            var vm = rig.Edit(drawn, Widths(), ContextOf(rig));
            Shown(vm, Parrilla, view =>
            {
                var item = Item(vm, Parrilla, "width");
                var editor = EditorOf(view.SafetyInspector, item);
                Assert.Equal(("40", WidthLabel), (editor.Box.Text, AutomationProperties.GetName(editor)));

                Type(editor.Box, "=A");
                Press(editor.Box, Key.Enter);
                Assert.Equal(("=A", 44.0), (editor.Box.Text, Selected(vm, Parrilla)!.ParrillaFrente));

                Type(editor.Box, "=");
                Click(editor, VarB);
                Assert.Equal(("=B", 46.0), (editor.Box.Text, Selected(vm, Parrilla)!.ParrillaFrente));
                Assert.Same(editor, EditorOf(view.SafetyInspector, item));
                Assert.Equal(Visibility.Visible, Unlink(view.SafetyInspector, item).Visibility);
            });

            vm.RequestWrite();
            var written = RackCadLinkedInsertionTests.Apply(rig, drawn, Widths(), ContextOf(rig));
            var document = Store.Deserialize(written)!;
            Assert.Equal((VarB, (double?)40.0), (document.PropertyValues[WidthToken].VariableId, document.SafetySelections.Single().ParrillaFrente)); // the number stays under the link

            vm.RequestClose();
            var again = rig.Edit(written, Widths(b: 45.0), ContextOf(rig));
            Assert.Equal(("=B", 45.0, "Limpio"), (Item(again, Parrilla, "width").Text, Selected(again, Parrilla)!.ParrillaFrente, again.StatusText));
        });

        /// <summary>The list of the field open and a click on a variable: the list closes, the field is the same and the window goes on.</summary>
        [Theory]
        [InlineData("TOPE", "saque")]
        [InlineData("PARRILLA", "width")]
        public void ChoosingAVariableWithTheMouseKeepsTheWindowAlive(string type, string key) => StaTestRunner.Run(() =>
        {
            var rig = Rig();
            var vm = rig.Edit(Authored(Carrying(type, TwoFondos())), Variables(Length(VarA, "A", 4.0), Length(VarB, "B", 5.0)), ContextOf(rig));
            Shown(vm, type, view =>
            {
                var item = Item(vm, type, key);
                var editor = EditorOf(view.SafetyInspector, item);
                foreach (var (variable, text, value) in new[] { (VarA, "=A", "4 in"), (VarB, "=B", "5 in"), (VarA, "=A", "4 in") })
                {
                    Type(editor.Box, "=");
                    Assert.True(ListOpen(editor));
                    Click(editor, variable);
                    Assert.False(ListOpen(editor));
                    Assert.Same(editor, EditorOf(view.SafetyInspector, item));
                    Assert.Equal((text, value), (editor.Box.Text, item.EffectiveText));
                }

                Assert.False(vm.MessageIsError, vm.Message);
            });
        });

        /// <summary>
        /// «Contra qué fondo» comes and goes with «Dónde va el tope», chosen in its open list: that list and the linked field are the same, and
        /// the field still offers its variables.
        /// </summary>
        [Fact]
        public void ChangingWhereTheTopeGoesKeepsTheLinkedFieldAndItsList() => StaTestRunner.Run(() =>
        {
            var rig = Rig();
            var vm = rig.Edit(Authored(Carrying(Tope, TwoFondos())), Variables(Length(VarA, "A", 4.0), Length(VarB, "B", 5.0)), ContextOf(rig));
            Shown(vm, Tope, view =>
            {
                ComboBox Where() => Descendants<ComboBox>(view.SafetyInspector).Single(c => AutomationProperties.GetName(c) == "Dónde va el tope");
                var item = Item(vm, Tope, "saque");
                var editor = EditorOf(view.SafetyInspector, item);
                Type(editor.Box, "=A");
                Press(editor.Box, Key.Enter);

                var where = Where();
                foreach (var (value, keys) in new[] { ("L", "saque,donde,frontal"), ("g1", "saque,donde,contra,frontal"), ("R", "saque,donde,frontal") })
                {
                    where.Focus();
                    where.IsDropDownOpen = true;
                    Pump();
                    var index = where.Items.Cast<SelectiveChoiceOption>().ToList().FindIndex(option => option.Value == value);
                    var choice = Assert.IsType<ComboBoxItem>(where.ItemContainerGenerator.ContainerFromIndex(index));
                    choice.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
                    Pump();

                    Assert.Equal(keys, string.Join(",", vm.SafetyPanel.Inspector.Fields.Select(KeyOf)));
                    Assert.Same(where, Where());
                    Assert.Same(editor, EditorOf(view.SafetyInspector, item));
                    Assert.Equal((value, "=A", 4.0), ((string)where.SelectedValue, editor.Box.Text, Selected(vm, Tope)!.TopeSaque));
                }

                Type(editor.Box, "=");
                Click(editor, VarB);
                Assert.Equal(("=B", 5.0), (editor.Box.Text, Selected(vm, Tope)!.TopeSaque));
            });
        });

        // ------------------------------------------------------------------ the control both views share

        /// <summary>Linking, Escape, «Desvincular», and a confirmed write, whose new session is attached to the same control.</summary>
        [Fact]
        public void TheFieldsOfLoEsencialStillWorkWithTheSharedControl() => StaTestRunner.Run(() =>
        {
            var rig = Rig();
            var drawn = Authored(Structure());
            var vm = rig.Edit(drawn, Holguras(), ContextOf(rig));
            Shown(vm, null, view =>
            {
                var item = LinkableItem(vm, ToleranceKey);
                var editor = EditorOf(view, item);
                Type(editor.Box, "=A");
                Press(editor.Box, Key.Enter);
                Assert.Equal(("=A", 3.0), (editor.Box.Text, ValueOf(vm, ToleranceKey)));

                Type(editor.Box, "7");
                Press(editor.Box, Key.Escape);
                Assert.Equal(("=A", false), (editor.Box.Text, item.IsPending));

                Unlink(view, item).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Pump();
                Assert.Equal(("3", false), (editor.Box.Text, item.IsLinked));

                Type(editor.Box, "=B");
                Press(editor.Box, Key.Enter);
                var before = item.Session;
                vm.RequestWrite();
                RackCadLinkedInsertionTests.Apply(rig, drawn, Holguras(), ContextOf(rig));
                Pump();
                Assert.NotSame(before, item.Session);
                Assert.Same(editor, EditorOf(view, item));
                Assert.Equal(("=B", "Limpio"), (editor.Box.Text, vm.StatusText));
                Type(editor.Box, "=A");
                Press(editor.Box, Key.Enter);
                Assert.Equal(3.0, ValueOf(vm, ToleranceKey));
            });
        });

        /// <summary>A failure while the control hands a gesture over: each view contains it and says it in its own line of messages.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AFailureOfTheControlIsSaidInItsOwnView(bool panel) => StaTestRunner.Run(() =>
        {
            var rig = Rig();
            var vm = rig.Edit(Authored(Carrying(Parrilla)), Widths(), ContextOf(rig));
            Shown(vm, panel ? Parrilla : null, view =>
            {
                var item = panel ? Item(vm, Parrilla, "width") : LinkableItem(vm, ToleranceKey);
                var editor = EditorOf(panel ? view.SafetyInspector : view, item);
                var said = string.Empty;
                if (panel) vm.SafetyPanel.Inspector.SayAction = (text, error) => said = error ? text : "sin error: " + text;
                var failed = false;
                vm.PropertyChanged += (_, e) =>
                {
                    if (failed || e.PropertyName != nameof(vm.IsDirty)) return;
                    failed = true;
                    throw new InvalidOperationException("prueba");
                };

                Type(editor.Box, "5");

                Assert.True(failed);
                Assert.Equal("El editor tuvo un fallo contenido: prueba", panel ? said : vm.Message);
            });
        });
    }
}
