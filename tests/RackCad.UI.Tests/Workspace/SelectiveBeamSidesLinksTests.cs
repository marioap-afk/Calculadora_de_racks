#nullable enable
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-78: under the list «Lados del larguero» of the cells, the field of its variable (ADR-0068: «Variable…» in the list). While the variable
    /// governs it, the list shows «Variable…» and what it gives, and a cell on the floor has no such field. Generic sample racks, no data of a client.
    /// </summary>
    public sealed class SelectiveBeamSidesLinksTests
    {
        private const string VarLad = "6a1f0c3e-2b4d-4e8a-9c1f-7d3e5b2a0c31";

        private static ProjectVariableDocument SidesVariable(string id, string name, string text) => new ProjectVariableDocument
        {
            VariableId = id,
            Name = name,
            Type = VariableType.ChoiceBeamSides.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = "choice", Text = text },
        };

        private static ProjectVariablesReadResult Register() => Variables(Length(VarA, "A", 3.0), SidesVariable(VarLad, "LADO", "Front"));

        private static SelectiveLinkedFieldItem SidesLink(SelectiveEditorViewModel editor)
        {
            var field = Assert.IsType<SelectiveLinkedFieldItem>(Choice(editor.CellFields, "cBeamSides").Variable);
            Assert.Equal("cBeamSidesLink", field.Key);
            return field;
        }

        [Fact]
        public void TheVariableOfTheSidesOfACellGovernsThemAndItsListSaysSo()
        {
            var editor = Linkable(Structure(), Register());
            editor.ClickCell(1, 1, control: false, shift: false); // F2 · N2
            var link = SidesLink(editor);
            Assert.Equal(SelectiveEditorViewModel.ChoiceLinkLabel, link.Label);
            Assert.Contains(Choice(editor.CellFields, "cBeamSides").Options, o => o.Value == ListVariable.Value);

            Enter(link, "=LADO");
            Assert.Equal(SelectiveBeamSides.Front, editor.Draft.Design!.Bays[1].Levels[1].BeamSides);
            Assert.Equal(SelectiveBeamSides.Both, editor.Draft.Design!.Bays[0].Levels[1].BeamSides); // the other cells keep theirs
            var list = Choice(editor.CellFields, "cBeamSides");
            Assert.Equal((false, ListVariable.Value, "Front"), (list.IsReadOnly, list.SelectedValue, list.ValueInForce));
            Assert.True(editor.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates[SelectivePlace.Cell(0, 1, 1).Of(SelectiveChoiceProperties.BeamSides)].IsReference);

            // In the group of the larguero, under its list.
            Assert.Same(link, Choice(editor.BeamFields, "cBeamSides").Variable);
        }

        [Fact]
        public void ACellWhoseN1IsOnTheFloorHasNoFieldForTheSides()
        {
            var editor = Linkable(Structure(), Register());
            editor.ClickCell(1, 0, control: false, shift: false); // F2 · N1, on the floor
            Assert.Null(Choice(editor.CellFields, "cBeamSides").Variable);
            Assert.False(Choice(editor.CellFields, "cBeamSides").IsEnabled);
        }
    }
}
