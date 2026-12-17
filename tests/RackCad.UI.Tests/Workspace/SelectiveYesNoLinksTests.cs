#nullable enable
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.LinkedSafetyFixture;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 06 (ADR-0058): the yes/no of the Selectivo in the window. Each one is still its box; beside it, the field of its variable Sí/No
    /// («Sí», «No» or «=» and its name); while a variable governs it, the box shows what it says and is not changed by hand. And the page
    /// «Variables» creates a variable Sí/No and says its value in words. Generic sample racks, no data of a client.
    /// </summary>
    public sealed class SelectiveYesNoLinksTests
    {
        /// <summary>«PLACA», a variable Sí/No.</summary>
        private const string VarPlaca = "3f6c1a20-5b7e-4c1d-9a2e-0c4b8d7e1f0d";

        private static ProjectVariableDocument YesNo(string id, string name, bool value) => new ProjectVariableDocument
        {
            VariableId = id,
            Name = name,
            Type = VariableType.Boolean.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value ? 1.0 : 0.0 },
        };

        /// <summary>A (3 in), a length, and PLACA, a Sí/No.</summary>
        private static ProjectVariablesReadResult WithPlaca(bool placa)
            => Variables(Length(VarA, "A", 3.0), YesNo(VarPlaca, "PLACA", placa));

        // ------------------------------------------------------------------ the boxes of the rack

        [Fact]
        public void EachBoxOfTheRackHasTheFieldOfItsVariableBesideItAndNotInLoEsencial()
        {
            var editor = Linkable(register: WithPlaca(false));

            var links = new[] { editor.DrawBasePlateLink, editor.NumberFrontsLink, editor.NumberLevelsLink, editor.DrawRackNameLink, editor.DrawPalletsLink };
            Assert.All(links, link =>
            {
                Assert.NotNull(link);
                Assert.Equal(SelectiveEditorViewModel.YesNoLinkLabel, link!.Label);
            });
            Assert.Equal("Sí", links[0]!.Text); // the rack of the fixture draws its base plate
            var keys = new[] { "basePlate", "numberFronts", "numberLevels", "rackName", "pallets" };
            Assert.Equal(keys, links.Select(link => link!.Key));
            Assert.DoesNotContain(editor.Essentials.OfType<SelectiveLinkedFieldItem>(), item => keys.Contains(item.Key));
            Assert.Equal(new[] { "Dibujar placa base", "Numerar frentes", "Numerar niveles", "Colocar nombre de rack", "Mostrar tarimas" },
                links.Select(link => link!.NamedLabel)); // the messages and the screen reader say which box it is
            Assert.True(editor.DrawBasePlateEditable);
        }

        [Fact]
        public void WithoutTheVariablesTheBoxesAreAsAlways()
        {
            var editor = SelectiveEditor();
            Assert.Null(editor.DrawBasePlateLink);
            Assert.True(editor.DrawBasePlate);

            editor.DrawBasePlate = false;
            Assert.False(editor.DrawBasePlate);
            Assert.False(editor.Draft.Design!.DrawBasePlate);
        }

        [Fact]
        public void TheVariableGovernsTheBoxAndTheBoxIsNotChangedByHandUntilItIsUnlinked()
        {
            var editor = Linkable(register: WithPlaca(false));
            var link = editor.DrawBasePlateLink!;
            Assert.True(editor.DrawBasePlate);

            Enter(link, "=PLACA");
            Assert.False(editor.DrawBasePlate);
            Assert.False(editor.Draft.Design!.DrawBasePlate);
            Assert.False(editor.DrawBasePlateEditable);
            Assert.True(editor.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates[SelectiveYesNoProperties.DrawBasePlate].IsReference);
            Assert.Equal("No", link.EffectiveText);

            editor.DrawBasePlate = true; // the box is read only: a click does nothing
            Assert.False(editor.DrawBasePlate);

            Enter(link, "Sí"); // a word unlinks it with that value
            Assert.True(editor.DrawBasePlate);
            Assert.True(editor.DrawBasePlateEditable);
            Assert.False(editor.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates[SelectiveYesNoProperties.DrawBasePlate].IsReference);
        }

        [Fact]
        public void TheFieldOfABoxTakesSiNoOrACondition()
        {
            var editor = Linkable(register: WithPlaca(true));
            var link = editor.DrawPalletsLink!;

            link.Type("1");
            Assert.False(link.CommitByEnter());
            Assert.Equal(LinkedPropertyEditSession.YesNoLiteralMessage, link.Error);

            void Refused(string text, string says)
            {
                link.Type(text);
                Assert.False(link.CommitByEnter());
                Assert.Equal(says, link.Error);
            }

            Refused("=PLACA+0", "«PLACA» da Sí o No, y ahí va un número: usa SI(PLACA, 1, 0).");
            Refused("=A", "«A» da un número, y aquí va una condición: escribe una comparación, por ejemplo =ALTO > 200."); // a length is not offered to a box
            Refused("=A > 2 > 1", "No se encadenan comparaciones: en vez de A < B < C, escribe Y(A < B, B < C).");
            Refused("=SI(PLACA, 1, 0)", "«SI(PLACA, 1, 0)» da un número, y aquí va una condición: escribe una comparación, por ejemplo =ALTO > 200.");
            Refused("=OTRA", SelectiveLinkedFieldItem.NoSuchYesNoText);
            Assert.False(editor.DrawPallets);
        }

        /// <summary>I-74 Lote 22 (ADR-0067): a condition governs a box as a variable does, and the peralte takes the number that SI chooses.</summary>
        [Fact]
        public void AConditionGovernsTheBoxAndSiTheMeasure()
        {
            var editor = Linkable(register: WithPlaca(false));
            var plate = editor.DrawBasePlateLink!;
            Enter(plate, "=Y(A>2,no(PLACA))");
            Assert.Equal("=Y(A > 2, NO(PLACA))", plate.Text);
            Assert.Equal(("Fórmula", "Sí"), (plate.SourceText, plate.EffectiveText));
            Enter(plate, "=A > 200");
            Assert.Equal((false, false), (editor.DrawBasePlate, editor.DrawBasePlateEditable));
            editor.DrawBasePlate = true; // read only while the condition governs it
            Assert.False(editor.Draft.Design!.DrawBasePlate);
            Assert.True(plate.CanUnlink);

            var peralte = PeralteItem(editor);
            Enter(peralte, "=SI(A = 3, 4, 3)");
            Assert.Equal(4.0, editor.Draft.Design!.PostPeralte);
            Assert.Equal("=SI(A = 3, 4, 3)", peralte.ExpressionText);
            peralte.Type("=A = 3");
            Assert.False(peralte.CommitByEnter());
            Assert.Equal("«A = 3» da Sí o No, y aquí va un número: usa =SI(A = 3, 1, 0).", peralte.Error);
            Assert.Equal(4.0, editor.Draft.Design!.PostPeralte);
        }

        // ------------------------------------------------------------------ «Larguero a piso» of the fronts

        [Fact]
        public void TheFloorBeamOfTheFrontsHasItsFieldAndItsVariableLocksTheBox()
        {
            var design = Structure();
            design.Bays[0].FloorBeam = false;
            var editor = Linkable(design, WithPlaca(true));
            editor.ClickCell(0, 0, control: false, shift: false); // the front F1
            var field = Assert.IsType<SelectiveElementFieldItem>(editor.FloorBeamLink);
            Assert.Equal(SelectiveEditorViewModel.YesNoLinkLabel, field.Linked.Label);
            Assert.False(editor.SelectionFloorBeam);

            Enter(field.Linked, "=PLACA");
            Assert.True(editor.SelectionFloorBeam);
            Assert.False(editor.FloorBeamEditable);

            editor.SelectionFloorBeam = false;
            Assert.True(editor.SelectionFloorBeam); // the variable governs it
            Assert.Contains("Una variable Sí/No gobierna el larguero a piso", editor.Message);
        }

        [Fact]
        public void WithTwoFondosTheFieldLinksTheFrontInBothAndAMixedSelectionIsLocked()
        {
            var editor = Linkable(TwoFondos(), WithPlaca(false));
            editor.ClickCell(0, 0, control: false, shift: false); // F1, in the two fondos of the scope
            var field = Assert.IsType<SelectiveElementFieldItem>(editor.FloorBeamLink);
            Assert.Equal(2, field.Elements.Count);

            Enter(field.Linked, "=PLACA");
            Assert.Equal(false, editor.SelectionFloorBeam);
            Assert.All(new[] { 0, 1 }, fondo => Assert.True(editor.Draft.IsLinked(SelectivePlace.Front(fondo, 0).Of(SelectiveElementMeasures.FloorBeam))));

            // F1 governed and F2 free, selected together: the box does not change any of them.
            var before = editor.Draft.ReadFronts(new[] { 1 }, front => front.FloorBeam);
            editor.ClickCell(1, 0, control: true, shift: false);
            Assert.False(editor.FloorBeamEditable);
            editor.SelectionFloorBeam = true;
            Assert.Contains("esos frentes", editor.Message);
            Assert.Equal(before.Value, editor.Draft.ReadFronts(new[] { 1 }, front => front.FloorBeam).Value);
            Assert.False(editor.Draft.ReadFronts(new[] { 0 }, front => front.FloorBeam).Value);
        }

        [Fact]
        public void WithoutTheVariablesTheFloorBeamHasNoField()
        {
            var editor = SelectiveEditor();
            editor.ClickCell(0, 0, control: false, shift: false);
            Assert.Null(editor.FloorBeamLink);
            Assert.True(editor.FloorBeamEditable);
        }

        // ------------------------------------------------------------------ «Extremos y seguridad»

        [Fact]
        public void TheFieldOfABoxOfAFamilyGoesUnderItsBoxAndItsVariableLocksIt()
        {
            var editor = Linkable(Carrying(Parrilla), WithPlaca(false));
            var fields = Inspect(editor, Parrilla).Fields.ToList();

            // I-74 Lote 23: the box stays, with its button «Variable…» under it.
            var frontal = Assert.IsType<RackCadSafetyCheckField>(Assert.Single(fields, field => field is RackCadSafetyCheckField { Key: "frontal" }));
            var link = Assert.IsType<SelectiveLinkedFieldItem>(frontal.Variable);
            Assert.Equal("parrillaFrontal", link.Key);
            Assert.Equal((false, true), (link.IsOpen, link.OffersOpen));
            Assert.DoesNotContain(fields, field => field is SelectiveLinkedFieldItem { Key: "parrillaFrontal" or "parrillaLateral" });
            var lateral = Assert.IsType<RackCadSafetyCheckField>(Assert.Single(fields, field => field is RackCadSafetyCheckField { Key: "lateral" }));
            Assert.Equal("parrillaLateral", lateral.Variable?.Key);
            Assert.Null(link.Open());
            Assert.True(link.IsOpen);
            Assert.True(link.ShowsCancel); // the box does not take it away: «Cancelar» does
            link.Close();
            Assert.Equal((false, true), (link.IsOpen, link.OffersOpen));

            Enter(link, "=PLACA");
            Assert.False(Selected(editor, Parrilla)!.ParrillaFrontal);
            var box = Assert.IsType<RackCadSafetyCheckField>(Inspect(editor, Parrilla).Fields.Single(field => field is RackCadSafetyCheckField { Key: "frontal" }));
            Assert.False(box.IsChecked);
            Assert.False(box.IsEnabled);
            Assert.Equal(RackCadSafetyPanelViewModel.GovernedBoxText, box.Hint);
        }

        [Fact]
        public void TheQuestionOfRemovingAFamilyNamesTheLinkOfItsBox()
        {
            var editor = Linkable(Carrying(Parrilla), WithPlaca(false));
            var link = Item(editor, Parrilla, "parrillaFrontal");
            Enter(link, "=PLACA");

            var inspector = Inspect(editor, Parrilla);
            inspector.Variant.SelectedValue = RackCadSafetyPanelViewModel.NoVariant;
            Assert.True(inspector.IsAsking);
            Assert.Equal("el vínculo de «Parrilla en la frontal» a «PLACA»", inspector.AskLoss.Last());
            inspector.CancelRemove();
        }

        // ------------------------------------------------------------------ the page «Variables»

        private static VariablesPageViewModel Page(ProjectVariablesReadResult register)
        {
            var page = new VariablesPageViewModel(new SessionId(7));
            Assert.True(page.Load(new VariablesDoorRead(1, true, register, new List<ProjectVariableScanEntry>(),
                new CustomPropertiesStore().Read(CustomPropertiesPayload.Absent()), null)));
            return page;
        }

        [Fact]
        public void ThePageSaysAVariableSiNoInWordsAndChoosesItsValue()
        {
            var page = Page(WithPlaca(true));
            var placa = page.Rows.Single(row => row.Name == "PLACA");
            Assert.True(placa.IsYesNo);
            Assert.Equal("Sí", placa.ValueText);
            Assert.Equal("Sí", placa.DefinitionShown);
            Assert.Equal("3 in", page.Rows.Single(row => row.Name == "A").ValueText);

            page.Select(placa);
            Assert.True(page.InspectorIsYesNo);
            Assert.True(page.InspectorIsWritten); // since the Lote 22, its condition is written
            Assert.Equal(string.Empty, page.InspectorUnit);
            Assert.True(page.InspectorYesNo);

            page.InspectorYesNo = false;
            Assert.Equal("No (antes Sí)", placa.ValueText);
            Assert.Equal("Modificada", placa.Tag);
        }

        [Fact]
        public void ANewVariableSiNoStartsAsSi()
        {
            var page = Page(WithPlaca(true));
            page.NewYesNoVariable();
            var row = page.Rows.Last();

            Assert.True(row.IsNew);
            Assert.Equal(VariableType.Boolean, row.Type);
            Assert.True(page.InspectorIsYesNo);
            Assert.True(page.InspectorYesNo);
            page.InspectorName = "PISO";
            page.CommitInspectorName();
            Assert.Equal("Sí", row.ValueText);
            Assert.False(row.HasProblem);
        }

        // ------------------------------------------------------------------ its condition (I-74 Lote 22, ADR-0067)

        private static void Define(VariablesPageViewModel page, string text)
        {
            page.InspectorDefinition = text;
            page.CommitInspectorDefinition();
        }

        [Fact]
        public void AVariableSiNoIsWrittenAsSiNoOrAsACondition()
        {
            var page = Page(WithPlaca(true));
            page.Select(page.Rows.Single(row => row.Name == "PLACA"));
            var placa = page.Selected;
            Assert.Equal(("Sí, No o una condición", "Sí", true), (page.InspectorDefinitionLabel, page.InspectorDefinition, page.InspectorYesNoEditable));

            Define(page, "=a>200");
            Assert.Equal(string.Empty, page.InspectorDefinitionError);
            Assert.Equal("=A>200", page.InspectorDefinition); // the name as the drawing writes it
            Assert.Equal(("No", "No (antes Sí)"), (page.InspectorValueText, placa.ValueText));
            Assert.Equal(new[] { "«PLACA»: Sí → =A>200 (Sí → No)." }, page.Changes);
            Assert.True(page.CanUpdate, page.UpdateBlockedText);

            // The box shows what the condition gives and is not touched by hand.
            Assert.Equal((false, false), (page.InspectorYesNo, page.InspectorYesNoEditable));
            page.InspectorYesNo = true;
            Assert.Equal("=A>200", placa.DefinitionShown);

            // It follows A, its value and its name.
            page.Select(page.Rows.Single(row => row.Name == "A"));
            Define(page, "240");
            page.InspectorName = "ALTO";
            page.CommitInspectorName();
            page.Select(placa);
            Assert.Equal(("=ALTO>200", "Sí", true), (page.InspectorDefinition, page.InspectorValueText, page.InspectorYesNo));

            // «No» written below takes the condition away and gives the box back.
            Define(page, "no");
            Assert.Equal(("No", "No", false, true), (page.InspectorDefinition, placa.ValueText.Split(' ')[0], page.InspectorYesNo, page.InspectorYesNoEditable));
            page.InspectorYesNo = true;
            Assert.Equal("Sí", page.InspectorDefinition);
        }

        [Theory]
        [InlineData("=A", "«A» da un número, y aquí va una condición: escribe una comparación, por ejemplo =ALTO > 200.")]
        [InlineData("=SI(A > 2, 1, 0)", "«SI(A > 2, 1, 0)» da un número, y aquí va una condición: escribe una comparación, por ejemplo =ALTO > 200.")]
        [InlineData("=A > 2 > 1", "No se encadenan comparaciones: en vez de A < B < C, escribe Y(A < B, B < C).")]
        [InlineData("=", "Después de «=» va la condición, por ejemplo =ALTO > 200.")]
        [InlineData("tal vez", "Escribe Sí o No, o «=» y una condición, por ejemplo =ALTO > 200.")]
        public void WhatIsNotAConditionIsRefusedInItsPlace(string text, string says)
        {
            var page = Page(WithPlaca(true));
            page.Select(page.Rows.Single(row => row.Name == "PLACA"));
            Define(page, text);
            Assert.Equal(says, page.InspectorDefinitionError);
            Assert.False(page.CanUpdate);
        }

        [Fact]
        public void ALengthTakesSiAndTheHelpNamesTheFunctions()
        {
            var page = Page(WithPlaca(true));
            page.Select(page.Rows.Single(row => row.Name == "A"));
            Define(page, "=SI(PLACA, 4, 3)");
            Assert.Equal((string.Empty, "4 in"), (page.InspectorDefinitionError, page.InspectorValueText));
            Assert.Equal(new[] { "«A»: 3 → =SI(PLACA, 4, 3) (3 → 4 in)." }, page.Changes);
            foreach (var said in new[] { "=SI(ALTO > 200, 3, 2)", "=ALTO > 200", "Y(…), O(…) y NO(…)" }) Assert.Contains(said, page.FormulaHelp);
        }
    }
}
