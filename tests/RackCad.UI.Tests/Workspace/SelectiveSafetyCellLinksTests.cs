#nullable enable
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.LinkedSafetyFixture;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 09 (ADR-0062): in the window, the three boxes of «Mostrar cotas en» and the tope and the parrilla of «Seguridad de la celda»
    /// have the field of their variable Sí/No beside them; while one governs, the box shows what it says and is not changed by hand. Generic
    /// sample racks, no data of a client.
    /// </summary>
    public sealed class SelectiveSafetyCellLinksTests
    {
        /// <summary>«PLACA», a variable Sí/No.</summary>
        private const string VarPlaca = "3f6c1a20-5b7e-4c1d-9a2e-0c4b8d7e1f0d";

        private static ProjectVariablesReadResult WithPlaca(bool placa)
            => Variables(Length(VarA, "A", 3.0), new ProjectVariableDocument
            {
                VariableId = VarPlaca,
                Name = "PLACA",
                Type = VariableType.Boolean.ToString(),
                Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = placa ? 1.0 : 0.0 },
            });

        // ------------------------------------------------------------------ «Mostrar cotas en»

        [Fact]
        public void EachViewOfTheDimensionsHasItsFieldAndItsVariableLocksOnlyItsBox()
        {
            var editor = Linkable(register: WithPlaca(false));
            var links = new[] { editor.DimensionsFrontalLink, editor.DimensionsLateralLink, editor.DimensionsPlantaLink };
            Assert.All(links, link =>
            {
                Assert.NotNull(link);
                Assert.Equal(SelectiveEditorViewModel.YesNoLinkLabel, link!.Label);
            });
            Assert.Equal(new[] { "Cotas en la frontal", "Cotas en la lateral", "Cotas en la planta" }, links.Select(link => link!.NamedLabel));
            Assert.DoesNotContain(editor.Essentials.OfType<SelectiveLinkedFieldItem>(), item => links.Any(link => link!.Key == item.Key));

            Enter(links[0]!, "=PLACA");
            Assert.False(editor.DimensionsFrontal);
            Assert.False(editor.DimensionsFrontalEditable);
            Assert.True(editor.DimensionsLateralEditable);
            Assert.True(editor.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates[SelectiveYesNoProperties.DimensionsFrontal].IsReference);

            editor.DimensionsFrontal = true; // read only: a click does nothing
            Assert.False(editor.DimensionsFrontal);
            editor.DimensionsLateral = false; // the others are still the user's
            Assert.False(editor.DimensionsLateral);
            Assert.False(editor.DimensionsFrontal);
            Assert.True(editor.DimensionsPlanta);

            Enter(links[0]!, "Sí"); // a word unlinks it with that value
            Assert.True(editor.DimensionsFrontal);
            Assert.True(editor.DimensionsFrontalEditable);
        }

        // ------------------------------------------------------------------ «Seguridad de la celda»

        [Fact]
        public void TheTopeOfTheCellsHasItsFieldAndItsVariableLocksTheBoxAndTheButtons()
        {
            var editor = Linkable(Carrying(Tope), WithPlaca(false));
            editor.ClickCell(0, 1, control: false, shift: false); // F1 · N2, with «Larguero a piso»: its larguero 2
            var field = Assert.IsType<SelectiveElementFieldItem>(editor.TopeLink);
            Assert.Equal(SelectiveEditorViewModel.YesNoLinkLabel, field.Linked.Label);
            Assert.Null(editor.ParrillaLink); // the rack has no parrilla
            Assert.Equal(true, editor.SelectionTopeCheck);
            Assert.True(editor.CanEditSelectionTope);

            Enter(field.Linked, "=PLACA");
            Assert.Equal(false, editor.SelectionTopeCheck);
            Assert.False(editor.CanEditSelectionTope);
            Assert.True(editor.Draft.IsLinked(SelectivePlace.SafetyCell(0, 1).Of(SelectiveElementMeasures.TopeCell)));

            editor.SelectionTopeCheck = true; // governed: a click does nothing
            Assert.Equal(false, editor.SelectionTopeCheck);
            Assert.NotNull(editor.SetTopeEverywhere(true));
            Assert.Contains("gobierna el tope de F1 · larguero 2", editor.Message);
            Assert.Equal(false, editor.SelectionTopeCheck);

            // Another cell is free.
            editor.ClickCell(0, 0, control: false, shift: false);
            Assert.True(editor.CanEditSelectionTope);
            Assert.Null(editor.SetTope(false));
        }

        [Fact]
        public void TheQuestionOfRemovingTheTopesNamesTheLinkOfItsBox()
        {
            var editor = Linkable(Carrying(Tope), WithPlaca(false));
            editor.ClickCell(0, 1, control: false, shift: false);
            Enter(Assert.IsType<SelectiveElementFieldItem>(editor.TopeLink).Linked, "=PLACA");

            var inspector = Inspect(editor, Tope);
            inspector.Variant.SelectedValue = RackCadSafetyPanelViewModel.NoVariant;
            Assert.True(inspector.IsAsking);
            Assert.Equal("el vínculo del tope de F1 · larguero 2 a «PLACA»", inspector.AskLoss.Last());
            inspector.CancelRemove();
            Assert.True(editor.Draft.IsLinked(SelectivePlace.SafetyCell(0, 1).Of(SelectiveElementMeasures.TopeCell)));
        }

        [Fact]
        public void TheParrillaOfTheCellsHasItsOwnField()
        {
            var editor = Linkable(Carrying(Parrilla), WithPlaca(false));
            editor.ClickCell(0, 1, control: false, shift: false);
            var field = Assert.IsType<SelectiveElementFieldItem>(editor.ParrillaLink);
            Assert.Null(editor.TopeLink);

            Enter(field.Linked, "=PLACA");
            Assert.Equal(false, editor.SelectionParrillaCheck);
            Assert.False(editor.CanEditSelectionParrilla);
        }

        [Fact]
        public void WithoutTheVariablesTheCellsHaveNoField()
        {
            var editor = SelectiveEditor(Carrying(Tope));
            editor.ClickCell(0, 1, control: false, shift: false);
            Assert.Null(editor.TopeLink);
            Assert.True(editor.CanEditSelectionTope);
        }
    }
}
