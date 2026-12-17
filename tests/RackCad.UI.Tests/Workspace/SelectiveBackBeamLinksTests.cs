#nullable enable
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 12: beside the list «Larguero trasero» of the cells, the field of its variable of the list «Larguero». While the variable
    /// governs it, the list shows what the variable says and cannot be changed by hand; a back larguero that does not hold with the front one
    /// is refused, as by hand. Generic sample racks, no data of a client.
    /// </summary>
    public sealed class SelectiveBackBeamLinksTests
    {
        private const string VarTra = "6a1f0c3e-2b4d-4e8a-9c1f-7d3e5b2a0c21";
        private const string VarTub = "6a1f0c3e-2b4d-4e8a-9c1f-7d3e5b2a0c22";

        /// <summary>A back larguero that holds with the front one of the sample rack (the one of the tests of I-75).</summary>
        private const string Back = "LARGUERO_ESCALON_CON_ANGULO_3_REMACHES";

        /// <summary>A larguero with only a peralte of 1.9 in: as a back one it does not hold with the peralte of the sample rack.</summary>
        private const string Tube = "LARGUERO_TUBO_1_9_3_REMACHES";

        private static ProjectVariableDocument ChoiceVariable(string id, string name, string text) => new ProjectVariableDocument
        {
            VariableId = id,
            Name = name,
            Type = VariableType.ChoiceBeam.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = "choice", Text = text },
        };

        private static ProjectVariablesReadResult Register() => Variables(Length(VarA, "A", 3.0), ChoiceVariable(VarTra, "TRA", Back), ChoiceVariable(VarTub, "TUBO", Tube));

        // I-74 Lote 23: under its list.
        private static SelectiveLinkedFieldItem BackLink(SelectiveEditorViewModel editor)
        {
            var field = Assert.IsType<SelectiveLinkedFieldItem>(Choice(editor.CellFields, "cBackBeam").Variable);
            Assert.Equal("cBackBeamLink", field.Key);
            return field;
        }

        [Fact]
        public void TheVariableOfTheBackLargueroOfACellGovernsItAndItsListSaysSo()
        {
            var editor = Linkable(Structure(), Register());
            editor.ClickCell(1, 1, control: false, shift: false); // F2 · N2
            var link = BackLink(editor);
            Assert.Equal(SelectiveEditorViewModel.ChoiceLinkLabel, link.Label);

            Enter(link, "=TRA");
            Assert.Equal(Back, editor.Draft.Design!.Bays[1].Levels[1].BackBeamId);
            Assert.Null(editor.Draft.Design!.Bays[0].Levels[1].BackBeamId); // the other cells keep theirs
            Assert.Equal(BeamId, editor.Draft.Design!.Bays[1].Levels[1].BeamId); // and the front one is its own
            var list = Choice(editor.CellFields, "cBackBeam");
            Assert.Equal((false, ListVariable.Value, Back), (list.IsReadOnly, list.SelectedValue, list.ValueInForce));
            Assert.True(editor.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates[SelectivePlace.Cell(0, 1, 1).Of(SelectiveChoiceProperties.BackBeam)].IsReference);

            // In the group of the larguero, under its list.
            Assert.Same(link, Choice(editor.BeamFields, "cBackBeam").Variable);
        }

        [Fact]
        public void ABackLargueroThatDoesNotHoldWithTheFrontOneIsRefused()
        {
            var editor = Linkable(Structure(), Register());
            editor.ClickCell(1, 1, control: false, shift: false); // F2 · N2
            var link = BackLink(editor);

            link.Type("=TUBO");
            Assert.False(link.CommitByEnter());
            Assert.Contains("el larguero trasero «" + Tube + "» no admite un peralte de", link.Error);
            Assert.Null(editor.Draft.Design!.Bays[1].Levels[1].BackBeamId);
        }

        [Fact]
        public void ACellWhoseN1IsOnTheFloorHasNoFieldForTheBackLarguero()
        {
            var editor = Linkable(Structure(), Register());
            editor.ClickCell(1, 0, control: false, shift: false); // F2 · N1, on the floor
            Assert.Null(Choice(editor.CellFields, "cBackBeam").Variable);
        }
    }
}
