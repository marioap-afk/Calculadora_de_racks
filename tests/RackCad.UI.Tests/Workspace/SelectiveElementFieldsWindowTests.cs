#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.Controls;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveHolguraLinkWindowTests;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 04 (ADR-0056): the fields of the elements in the editor shown: the tables draw the box alone, the inspector the whole field, and
    /// each one takes a variable with the keyboard. The keyboard focus is real.
    /// </summary>
    [Collection(RealFocusWindowCollection.Name)]
    public sealed class SelectiveElementFieldsWindowTests
    {
        private static ProjectVariablesReadResult Register() => Variables(Length(VarA, "A", 44.0), Length(VarB, "B", 50.0));

        private static void Shown(SelectiveEditorViewModel vm, Action<SelectiveEditorView> body)
        {
            var view = new SelectiveEditorView(vm);
            var window = new Window { Content = view, Width = 1500, Height = 900, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
            window.Show();
            try
            {
                Pump();
                body(view);
            }
            finally
            {
                window.Close();
            }
        }

        private static SelectiveLinkedFieldControl ControlOf(SelectiveEditorView view, string label)
            => Assert.Single(Descendants<SelectiveLinkedFieldControl>(view), control => ((SelectiveLinkedFieldItem)control.DataContext).Label == label && control.IsVisible);

        private static IReadOnlyList<string> Texts(DependencyObject root)
            => Descendants<TextBlock>(root).Where(text => text.IsVisible && !string.IsNullOrWhiteSpace(text.Text)).Select(text => text.Text).ToList();

        private static void Link(SelectiveEditorView view, string label, string text)
        {
            var editor = Assert.Single(Descendants<LinkedPropertyEditor>(ControlOf(view, label)));
            SelectiveHolguraLinkWindowTests.Type(editor.Box, text);
            Press(editor.Box, Key.Enter);
            Pump();
        }

        [Fact]
        public void TheTablesDrawTheBoxAloneAndTheInspectorTheWholeField() => StaTestRunner.Run(() =>
        {
            var vm = Linkable(TwoFondos(), Register());
            Shown(vm, view =>
            {
                view.Tabs.SelectedItem = view.RackTab;
                Pump();
                var depth = ControlOf(view, "Fondo 2: profundidad de tarima");
                Assert.True(depth.IsCompact);
                Assert.DoesNotContain("Fondo 2: profundidad de tarima", Texts(depth)); // the row and the column say it
                Assert.DoesNotContain("Literal", Texts(depth));

                Link(view, "Fondo 2: profundidad de tarima", "=A");
                Assert.Equal(44.0, vm.Draft.Fondo(1)!.PalletDepth);
                Assert.Same(depth, ControlOf(view, "Fondo 2: profundidad de tarima")); // the same control after the rebuild of the window
                Assert.Contains("Variable de proyecto «A»", Texts(depth));
                Assert.Contains("En vigor: 44 in", Texts(depth));

                view.Tabs.SelectedItem = view.MatrixTab;
                vm.ClickCell(0, 1, control: false, shift: false);
                Pump();
                var width = ControlOf(view, "Ancho de tarima");
                Assert.False(width.IsCompact);
                Assert.Contains("Ancho de tarima", Texts(width));
                Link(view, "Ancho de tarima", "=B");
                Assert.Equal(50.0, vm.Draft.Cell(0, 0, 1)!.Frente);

                // Another cell: the control shows what that one has, and writes there.
                vm.ClickCell(1, 1, control: false, shift: false);
                Pump();
                Assert.DoesNotContain("Variable de proyecto «B»", Texts(ControlOf(view, "Ancho de tarima")));
                Link(view, "Ancho de tarima", "47");
                Assert.Equal((50.0, 47.0), (vm.Draft.Cell(0, 0, 1)!.Frente, vm.Draft.Cell(0, 1, 1)!.Frente));

                view.Tabs.SelectedItem = view.AdvancedTab;
                Pump();
                Assert.True(ControlOf(view, "P2: peralte propio").IsCompact);
                Assert.Equal(string.Empty, vm.MessageIsError ? vm.Message : string.Empty);
            });
        });

        /// <summary>
        /// After the smoke of the session (2026-12-12): a screen reader reads the box of a linkable field by the name of its field, in a table
        /// and in the inspector, as it read the plain boxes these fields had before the Lote 04. The name was on the editor, which is not a control.
        /// </summary>
        [Fact]
        public void TheBoxOfALinkableFieldIsReadByTheNameOfItsField() => StaTestRunner.Run(() =>
        {
            var vm = Linkable(TwoFondos(), Register());
            Shown(vm, view =>
            {
                string ReadAs(string label)
                    => UIElementAutomationPeer.CreatePeerForElement(Assert.Single(Descendants<LinkedPropertyEditor>(ControlOf(view, label))).Box).GetName();

                view.Tabs.SelectedItem = view.RackTab;
                Pump();
                Assert.Equal("Fondo 2: profundidad de tarima", ReadAs("Fondo 2: profundidad de tarima"));

                view.Tabs.SelectedItem = view.MatrixTab;
                vm.ClickCell(0, 1, control: false, shift: false);
                Pump();
                Assert.Equal("Ancho de tarima", ReadAs("Ancho de tarima"));

                view.Tabs.SelectedItem = view.AdvancedTab;
                Pump();
                Assert.Equal("P2: peralte propio", ReadAs("P2: peralte propio"));
            });
        });

        /// <summary>After the smoke of the session: an option of a list says its label, not the shape of the record (the variants of the safety).</summary>
        [Fact]
        public void AnOptionOfAListSaysItsLabel()
            => Assert.Equal("Parrilla", new SelectiveChoiceOption("PARRILLA_GENERICA", "Parrilla").ToString());
    }
}
