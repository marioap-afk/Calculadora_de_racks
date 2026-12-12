#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 04 (ADR-0056): the fields of the fondos, the fronts, the cells and the posts with a variable or a formula. Each one is the field
    /// of always, by its key and its label, over the elements it writes now: one, a selection, a fondo or the whole rack.
    /// </summary>
    public class SelectiveElementFieldsTests
    {
        // A = 44, B = 50 and «Corta» = 3.
        private const string VarShort = "3f6c1a20-5b7e-4c1d-9a2e-0c4b8d7e1f0e";

        private static ProjectVariablesReadResult Register() => Variables(Length(VarA, "A", 44.0), Length(VarB, "B", 50.0), Length(VarShort, "Corta", 3.0));

        private static SelectiveEditorViewModel Editor(SelectivePalletDesign? design = null) => Linkable(design, Register());

        /// <summary>The field of elements with that key, wherever the window draws it: its type is asserted, never cast.</summary>
        private static SelectiveElementFieldItem Element(SelectiveEditorViewModel vm, string key)
            => Assert.IsType<SelectiveElementFieldItem>(Assert.Single(All(vm), field => field.Key == key));

        private static IEnumerable<DynamicFieldItem> All(SelectiveEditorViewModel vm)
            => vm.Essentials.OfType<DynamicFieldItem>()
                .Concat(vm.FondoRows.SelectMany(row => new[] { row.Depth, row.Cabecera, row.Separator }).Where(field => field != null)!)
                .Concat(vm.CellFields.OfType<DynamicFieldItem>()).Concat(vm.FrontFields).Concat(vm.PostRows.Select(row => row.Field));

        private static IReadOnlyList<string> Linked(SelectiveEditorViewModel vm) => vm.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates
            .Where(pair => pair.Value.IsReference || pair.Value.IsExpression).Select(pair => pair.Key.Value).OrderBy(token => token, StringComparer.Ordinal).ToList();

        private static void Pick(SelectiveEditorViewModel vm, params (int Front, int Level)[] cells)
        {
            for (var i = 0; i < cells.Length; i++) vm.ClickCell(cells[i].Front - 1, cells[i].Level - 1, control: i > 0, shift: false);
        }

        // ------------------------------------------------------------------ every one of them

        [Fact]
        public void EveryMeasureOfAnElementHasItsFieldWithTheKeyAndTheLabelOfAlways()
        {
            foreach (var design in new[] { Structure(), TwoFondos() })
            {
                design.Bays[0].FloorBeam = true;
                var plain = SelectiveEditor(design); // a read with no options: the fields of always
                var vm = Editor(design);
                Pick(plain, (1, 2));
                Pick(vm, (1, 2));

                Assert.Equal(All(plain).Where(field => !new[] { ToleranceKey, ClearanceKey, PeralteKey }.Contains(field.Key)).Select(field => field.Key + "|" + field.Label + "|" + field.Unit + "|" + field.Text + "|" + field.Hint + "|" + field.IsReadOnly),
                    All(vm).Select(field => field.Key + "|" + field.Label + "|" + field.Unit + "|" + field.Text + "|" + field.Hint + "|" + field.IsReadOnly));
                Assert.Empty(All(plain).OfType<SelectiveElementFieldItem>());

                var measures = All(vm).OfType<SelectiveElementFieldItem>().Select(field => SelectivePlace.BaseOf(field.Elements[0])).Distinct();
                var expected = vm.Draft.ElementMeasures.Where(measure => design.DepthCount > 1 || measure != SelectiveElementMeasures.Separator);
                Assert.Equal(expected.OrderBy(id => id.Value, StringComparer.Ordinal), measures.OrderBy(id => id.Value, StringComparer.Ordinal));
            }
        }

        [Theory]
        [InlineData("cFront", "selective.cell.palletFront@1.1.2")]
        [InlineData("cHeight", "selective.cell.palletHeight@1.1.2")]
        [InlineData("cLength", "selective.cell.beamLength@1.1.2")]
        [InlineData("cClear", "selective.cell.clear@1.1.2")]
        [InlineData("fRise", "selective.front.floorBeamRise@1.1")]
        [InlineData("fHeight", "selective.front.headerHeight@1.1")]
        [InlineData("fondo1Depth", "selective.fondo.palletDepth@2")]
        [InlineData("fondo1Cabecera", "selective.fondo.cabeceraDepth@2")]
        [InlineData("sep0", "selective.fondo.separator@1")]
        [InlineData("post1", "selective.post.peralte@2")]
        public void AFieldLinksItsElementShowsItAndUnlinksIt(string key, string token)
        {
            var design = TwoFondos();
            design.Bays[0].FloorBeam = true;
            var vm = Editor(design);
            vm.FondoScopeIndex = 1;
            Pick(vm, (1, 2));
            var variable = key == "post1" ? "Corta" : "A";
            var value = key == "post1" ? "3" : "44";
            if (key == "post1") design.PostPeralte = 4.0;
            var field = Element(vm, key);
            Assert.False(field.Linked.ShowsSource); // a number, as always

            Enter(field.Linked, "=" + variable);

            Assert.Equal(string.Empty, field.Error);
            Assert.Equal(new[] { token }, Linked(vm));
            Assert.True(field.Linked.ShowsSource);
            Assert.Equal(("Variable de proyecto «" + variable + "»", value + " in"), (field.Linked.SourceText, field.Linked.EffectiveText));
            Assert.Same(field, Element(vm, key)); // the same item, so its control keeps the focus

            // By formula, and then a number: its own, with no variable.
            Enter(field.Linked, "=" + variable + " * 2");
            Assert.Equal("Fórmula", field.Linked.SourceText);
            Assert.True(field.Linked.Unlink());
            Assert.Empty(Linked(vm));
            Assert.Equal(key == "post1" ? "6" : "88", field.Text);
        }

        // ------------------------------------------------------------------ a selection

        [Fact]
        public void ASelectionThatIsNotAlikeSaysItAndTakesOneVariableInEachCell()
        {
            var vm = Editor();
            Pick(vm, (1, 1));
            Enter(Element(vm, "cFront").Linked, "=A");
            Pick(vm, (1, 1), (2, 2));
            var field = Element(vm, "cFront");

            Assert.Equal((string.Empty, string.Empty), (field.Text, field.Hint)); // the line of the source says that it varies
            Assert.Equal("Varía: parte sigue una variable o una fórmula", field.Linked.SourceText);
            Assert.True(field.Linked.CanUnlink);

            Enter(field.Linked, "=B");
            Assert.Equal(new[] { "selective.cell.palletFront@1.1.1", "selective.cell.palletFront@1.2.2" }, Linked(vm));
            Assert.Equal("Variable de proyecto «B»", field.Linked.SourceText);

            // Only one of them again: what it shows is of that cell.
            Pick(vm, (2, 1));
            Assert.Equal("Literal", Element(vm, "cFront").Linked.SourceText);
            Pick(vm, (2, 2));
            Assert.Equal("Variable de proyecto «B»", Element(vm, "cFront").Linked.SourceText);
        }

        [Fact]
        public void UnlinkingASelectionThatIsNotAlikeLeavesEachCellWithItsValue()
        {
            var vm = Editor();
            Pick(vm, (1, 1));
            Enter(Element(vm, "cFront").Linked, "=A");
            Pick(vm, (1, 2));
            Enter(Element(vm, "cFront").Linked, "=B");
            Pick(vm, (2, 1));
            Write(Element(vm, "cFront"), "43");
            Pick(vm, (1, 1), (1, 2), (2, 1));

            Assert.True(Element(vm, "cFront").Linked.Unlink());

            Assert.Empty(Linked(vm));
            Assert.Equal((44.0, 50.0, 43.0), (vm.Draft.Cell(0, 0, 0)!.Frente, vm.Draft.Cell(0, 0, 1)!.Frente, vm.Draft.Cell(0, 1, 0)!.Frente));
        }

        // A field with nothing written is no change: Enter over «Varía» leaves every cell as it was.
        [Fact]
        public void EnterOnAFieldThatVariesAndWasNotWrittenChangesNothing()
        {
            var vm = Editor();
            Pick(vm, (1, 1));
            Write(Element(vm, "cFront"), "47");
            Pick(vm, (1, 1), (1, 2));
            var design = vm.Draft.Design;

            Assert.Equal((string.Empty, "Varía"), (Element(vm, "cFront").Text, Element(vm, "cFront").Hint));
            Element(vm, "cFront").Commit();

            Assert.Same(design, vm.Draft.Design);
            Assert.Equal(string.Empty, Element(vm, "cFront").Error);
        }

        [Fact]
        public void TheFieldsOfTheRackLinkEveryCellAndEveryFondo()
        {
            var vm = Editor(TwoFondos());
            vm.FondoScopeIndex = 1; // the tab «Rack» writes the whole rack, whatever the view is

            Enter(Element(vm, "rWidth").Linked, "=B");

            var cells = Enumerable.Range(0, 2).Sum(fondo => Enumerable.Range(0, vm.Draft.FrontCount(fondo)).Sum(front => vm.Draft.LevelCount(fondo, front)));
            Assert.Equal(cells, Linked(vm).Count);
            Assert.All(Linked(vm), token => Assert.StartsWith("selective.cell.palletFront@", token));
            Assert.Equal("50", Element(vm, "rWidth").Linked.EffectiveText.Split(' ')[0]);
            Assert.DoesNotContain("se omit", vm.Message);

            // «Variables» and the bar count them.
            Assert.Equal(new[] { "Ancho de tarima (" + cells + " celdas)" }, VariablesPageViewModel.PropertyNames(Linked(vm)));
            Assert.Equal(new[] { "Ancho de tarima de F1 · N2 del fondo 1", "Otra propiedad" },
                VariablesPageViewModel.PropertyNames(new[] { "selective.cell.palletFront@1.1.2", "selective.delFuturo" }));
        }

        // ------------------------------------------------------------------ a number by hand, over a link

        [Fact]
        public void ANumberWrittenInTheFieldTakesThePlaceOfTheVariableOnlyThere()
        {
            var vm = Editor();
            Pick(vm, (1, 1), (1, 2));
            Enter(Element(vm, "cFront").Linked, "=A");
            Pick(vm, (1, 2));

            Write(Element(vm, "cFront"), "46");

            Assert.Equal(new[] { "selective.cell.palletFront@1.1.1" }, Linked(vm));
            Assert.Equal((44.0, 46.0), (vm.Draft.Cell(0, 0, 0)!.Frente, vm.Draft.Cell(0, 0, 1)!.Frente));
        }

        [Fact]
        public void AnOptionalFieldIsEmptiedAndGoesBackToAutomatic()
        {
            var vm = Editor();
            Pick(vm, (1, 2));
            var automatic = Element(vm, "cClear").Hint;
            Enter(Element(vm, "cClear").Linked, "=B");
            Assert.Equal(50.0, vm.Draft.Cell(0, 0, 1)!.Clear);

            Write(Element(vm, "cClear"), string.Empty);

            Assert.Equal(string.Empty, Element(vm, "cClear").Error);
            Assert.Null(vm.Draft.Cell(0, 0, 1)!.Clear);
            Assert.Empty(Linked(vm));
            Assert.Equal(automatic, Element(vm, "cClear").Hint);
            Write(Element(vm, "cFront"), string.Empty); // one that is not optional
            Assert.NotEqual(string.Empty, Element(vm, "cFront").Error);
        }

        // ------------------------------------------------------------------ a text not confirmed

        [Fact]
        public void ATextNotConfirmedStopsTheWriteAndIsDroppedWithANoticeWhenTheSelectionChanges()
        {
            var vm = Editor();
            Pick(vm, (1, 1));
            Element(vm, "cFront").Linked.Type("=A");
            Assert.True(vm.IsDirty);
            vm.RequestWrite();
            Assert.Contains("Ancho de tarima", vm.Message);
            Assert.True(vm.MessageIsError);

            Pick(vm, (1, 2));

            Assert.Contains("Se descartó lo escrito sin confirmar en «Ancho de tarima».", vm.Message);
            Assert.False(Element(vm, "cFront").Linked.IsPending);
            Pick(vm, (1, 1));
            Assert.Equal("40", Element(vm, "cFront").Text);
            Assert.Empty(Linked(vm));
        }

        // The text of a fondo that leaves goes with it, and stops no write.
        [Fact]
        public void ATextOfAFondoThatLeavesGoesWithIt()
        {
            var vm = Editor(TwoFondos());
            Element(vm, "fondo1Depth").Linked.Type("=A");

            Write(Field(vm.Essentials, "fondos"), "1");

            Assert.Equal(1, vm.Draft.FondoCount);
            Assert.DoesNotContain(All(vm), field => field.Key == "fondo1Depth");
            Write(Field(vm.Essentials, "fondos"), "2");
            Assert.False(Element(vm, "fondo1Depth").Linked.IsPending);
            Assert.Empty(Linked(vm));
        }

        // ------------------------------------------------------------------ discard, and what was written

        [Fact]
        public void DiscardBringsTheLinksOfTheDrawingBack()
        {
            var vm = Editor();
            Pick(vm, (1, 1));
            Enter(Element(vm, "cFront").Linked, "=A");
            Assert.True(vm.IsDirty);

            vm.Discard();

            Assert.False(vm.IsDirty);
            Assert.Empty(Linked(vm));
            Assert.Equal(("40", "Literal"), (Element(vm, "cFront").Text, Element(vm, "cFront").Linked.SourceText));
        }

        [Fact]
        public void AConfirmedWriteLeavesTheLinkInTheFieldWithTheNamesOfNow()
        {
            var vm = Linkable(null, Register());
            Pick(vm, (1, 1));
            Enter(Element(vm, "cFront").Linked, "=A");
            var renamed = Variables(Length(VarA, "Ancho estándar", 44.0), Length(VarB, "B", 50.0));

            var confirmed = Confirmed(vm, renamed, linkable: true);
            Assert.True(confirmed.Opens, confirmed.Reason);
            vm.MarkWritten("Listo.", Json(vm.Draft.Design), string.Empty, confirmed);

            Assert.False(vm.IsDirty);
            Assert.Equal("Variable de proyecto «Ancho estándar»", Element(vm, "cFront").Linked.SourceText);
            Assert.Equal(new[] { "selective.cell.palletFront@1.1.1" }, Linked(vm));
        }
    }
}
