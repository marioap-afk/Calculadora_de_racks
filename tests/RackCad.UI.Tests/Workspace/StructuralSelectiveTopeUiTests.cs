#nullable enable
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-72 A-11 — what the window of a Selectivo says about its topes when the rack has structural cabeceras (H-6): the tope
    /// of that cabecera is a piece of its own that the catalog does not carry yet, so the rack draws none and counts none, and
    /// the card «Topes», the note of the cell, the inspector and the matrix say it instead of «0 piezas». The variant, the cells
    /// and the measures the user chose are kept and can still be edited. Generic sample racks, no data of a client.
    /// </summary>
    public class StructuralSelectiveTopeUiTests
    {
        private const string Formed = nameof(FrameConstruction.Formed);
        private const string Structural = nameof(FrameConstruction.StructuralBolted);
        private const string Pending = SelectiveSafetyView.TopePendingText;
        private static readonly string TopeType = SelectiveSafetyDefaults.TopeType;

        private static string TopeId => SelectiveSafetyFamilies.VariantsOfType(UiSupport.LoadCatalogSafe().SafetyElements, TopeType).First().Id;

        private static SelectiveEditorViewModel Editor(bool withTope)
        {
            var design = Structure();
            if (withTope) design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = TopeId, Quantity = 1 });
            return SelectiveEditor(design);
        }

        private static void PickType(SelectiveEditorViewModel vm, string type)
        {
            var choice = vm.EssentialGroups.Single(group => group.Title == "Estructura").Fields.OfType<SelectiveChoiceItem>()
                .Single(item => item.Key == "headerConstruction");
            choice.SelectedValue = type;
            Assert.True(string.IsNullOrEmpty(choice.Error), choice.Error);
        }

        private static IEnumerable<SelectiveCellItem> Cells(SelectiveEditorViewModel vm) => vm.Rows.SelectMany(row => row.Cells);

        private static SelectiveCellItem CellAt(SelectiveEditorViewModel vm, int front, int level)
            => Cells(vm).Single(cell => cell.FrontIndex == front && cell.LevelIndex == level);

        private static SelectiveSafetyFamilyCard Card(SelectiveEditorViewModel vm) => vm.FamilyCards.Single(card => card.Letter == "T");

        private static int BomTopes(SelectiveEditorViewModel vm)
            => SelectiveBomBuilder.Build(vm.Draft.ResolveCopy()!, vm.Draft.Catalog).Components
                .Where(component => component.Category == SelectiveBomBuilder.Tope).Sum(component => component.Quantity);

        private static RackCadSafetyInspector Inspector(SelectiveEditorViewModel vm)
        {
            vm.SelectedTab = SelectiveEditorViewModel.SafetyTabIndex;
            vm.SafetyPanel.Pick(TopeType);
            return vm.SafetyPanel.Inspector;
        }

        // The cells with a larguero of the sample rack: F1 N1..N3 («Larguero a piso») and F2 N2; F2 N1 rests on the floor.
        private static readonly (int Front, int Level)[] Largueros = { (0, 0), (0, 1), (0, 2), (1, 1) };

        [Fact]
        public void TheWindowOfAStructuralSelectivoSaysItsTopesArePendingAndKeepsWhatWasChosen()
        {
            StaTestRunner.Run(() =>
            {
                var vm = Editor(withTope: true);
                vm.ClickCell(0, 1, control: false, shift: false);

                // A formed rack: what it always said.
                var formedTopes = BomTopes(vm);
                Assert.True(formedTopes > 0);
                Assert.Equal("En 4 de 4 celdas con larguero · " + formedTopes + " piezas.", Card(vm).Summary);
                Assert.Equal("Van por frente y nivel en todo el rack, como hoy. Su variante y sus medidas, en «Extremos y seguridad».", vm.SafetyNote);
                Assert.All(Largueros, at => Assert.True(CellAt(vm, at.Front, at.Level).ShowsTope));
                var formedInspector = Inspector(vm);
                Assert.True(formedInspector.HasVariant);
                Assert.Equal(string.Empty, formedInspector.Warning);
                Assert.Equal("En el dibujo: " + formedTopes + " topes, en 4 de 4 celdas con larguero. 2 topes por celda con larguero; en un medio frente, por tramo cargado.", formedInspector.Pieces); // I-73 adds the per-cell line
                Assert.DoesNotContain(Pending, formedInspector.Notes);
                var config = Card(vm).Config;

                PickType(vm, Structural);

                Assert.Equal(FrameConstruction.StructuralBolted, vm.Draft.HeaderConstruction);
                Assert.True(vm.CanUpdate, vm.UpdateBlockedText);

                // Nothing is placed, and the window says why instead of «0 piezas».
                Assert.Equal(0, BomTopes(vm));
                Assert.Equal("Pendiente. " + Pending + " Marcado en 4 de 4 celdas con larguero.", Card(vm).Summary);
                Assert.Equal(config, Card(vm).Config);
                Assert.DoesNotContain(Cells(vm), cell => cell.ShowsTope);
                Assert.DoesNotContain(Cells(vm), cell => cell.AccessibleText.Contains("con tope"));

                // The note of the cell: the box still writes the mark, which is the intent of the user.
                vm.ClickCell(0, 1, control: false, shift: false);
                Assert.Equal(
                    Pending + " Las marcas de tope se conservan. Van por frente y nivel en todo el rack, como hoy. Su variante y sus medidas, en «Extremos y seguridad».",
                    vm.SafetyNote);
                Assert.Equal(true, vm.SelectionTopeCheck);
                Assert.Equal("Tope (T)", vm.SelectionTopeLabel);
                Assert.True(vm.CanEditSelectionTope);

                // The inspector: the variant and its measures are there, with the reason and what is marked.
                var inspector = Inspector(vm);
                Assert.True(inspector.HasVariant);
                Assert.Equal(TopeId, inspector.Variant.SelectedValue);
                Assert.Equal(Pending + " La variante, las celdas y las medidas se conservan.", inspector.Warning);
                Assert.Equal("En el dibujo: ningún tope (pendiente). Marcado en 4 de 4 celdas con larguero.", inspector.Pieces);
                Assert.Contains(inspector.Fields.OfType<DynamicFieldItem>(), field => field.Key == "saque");

                // It can still be edited: the mark of one cell goes off, and the measure changes.
                vm.SelectedTab = 1;
                vm.ClickCell(0, 1, control: false, shift: false);
                vm.SelectionTopeCheck = false;
                Assert.False(vm.MessageIsError, vm.Message);
                Assert.Equal(false, vm.SelectionTopeCheck);
                Assert.Equal("Pendiente. " + Pending + " Marcado en 3 de 4 celdas con larguero.", Card(vm).Summary);
                Assert.False(SelectiveSafetyView.Tope(vm.Draft, 0, 1));
                Assert.True(SelectiveSafetyView.Tope(vm.Draft, 0, 2));
                Write(Inspector(vm).Fields.OfType<DynamicFieldItem>().Single(field => field.Key == "saque"), "5");
                Assert.False(vm.MessageIsError, vm.Message);
                Assert.Equal(5.0, SelectiveSafetyView.Selected(vm.Draft, TopeType)!.TopeSaque);
                Assert.Equal("En el dibujo: ningún tope (pendiente). Marcado en 3 de 4 celdas con larguero.", vm.SafetyPanel.Inspector.Pieces);
                Assert.Equal(0, BomTopes(vm));

                PickType(vm, Formed);

                // Back to formed cabeceras: the topes are back as they were left, and the window says nothing of «pendiente».
                Assert.Equal(FrameConstruction.Formed, vm.Draft.HeaderConstruction);
                var backTopes = BomTopes(vm);
                Assert.True(backTopes > 0 && backTopes < formedTopes);
                Assert.Equal("En 3 de 4 celdas con larguero · " + backTopes + " piezas.", Card(vm).Summary);
                Assert.False(CellAt(vm, 0, 1).ShowsTope);
                Assert.All(Largueros.Where(at => at != (0, 1)), at => Assert.True(CellAt(vm, at.Front, at.Level).ShowsTope));
                vm.SelectedTab = 1;
                vm.ClickCell(0, 2, control: false, shift: false);
                Assert.Equal("Van por frente y nivel en todo el rack, como hoy. Su variante y sus medidas, en «Extremos y seguridad».", vm.SafetyNote);
                var back = Inspector(vm);
                Assert.Equal(string.Empty, back.Warning);
                Assert.Equal("En el dibujo: " + backTopes + " topes, en 3 de 4 celdas con larguero. 2 topes por celda con larguero; en un medio frente, por tramo cargado.", back.Pieces); // I-73 adds the per-cell line
                Assert.Equal(5.0, SelectiveSafetyView.Selected(vm.Draft, TopeType)!.TopeSaque);
            });
        }

        [Fact]
        public void WithNoVariantTheInspectorOfAStructuralSelectivoSaysBeforeChoosingThatNoTopeWillBeDrawn()
        {
            StaTestRunner.Run(() =>
            {
                var vm = Editor(withTope: false);

                var formed = Inspector(vm);
                Assert.False(formed.HasVariant);
                Assert.DoesNotContain(Pending, formed.Notes);

                PickType(vm, Structural);

                // The card has nothing to count; the inspector says it first, where the variant is chosen.
                Assert.Equal("Sin variante elegida: no se dibujan.", Card(vm).Summary);
                var inspector = Inspector(vm);
                Assert.False(inspector.HasVariant);
                Assert.Equal(Pending, inspector.Notes.First());
                Assert.Equal(string.Empty, inspector.Pieces);

                // Choosing one is allowed: it is kept for when the piece exists, and nothing is drawn nor counted meanwhile.
                inspector.Variant.SelectedValue = TopeId;
                Assert.False(vm.MessageIsError, vm.Message);
                Assert.Equal(TopeId, SelectiveSafetyView.Selected(vm.Draft, TopeType)!.ElementId);
                Assert.Equal(0, BomTopes(vm));
                Assert.Equal(Pending + " La variante, las celdas y las medidas se conservan.", vm.SafetyPanel.Inspector.Warning);
                Assert.DoesNotContain(Pending, vm.SafetyPanel.Inspector.Notes);
                Assert.Equal("Pendiente. " + Pending + " Marcado en 4 de 4 celdas con larguero.", Card(vm).Summary);
                Assert.DoesNotContain(Cells(vm), cell => cell.ShowsTope);
            });
        }
    }
}
