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
    /// I-74 Lote 13: beside the list «Peralte del larguero» of the cells, the field of its variable of length. While the variable governs it,
    /// the list shows what the variable says and cannot be changed by hand; a peralte the larguero does not admit in the catalog is refused,
    /// as by hand. Generic sample racks, no data of a client.
    /// </summary>
    public sealed class SelectiveBeamPeralteLinksTests
    {
        private const string VarFive = "7b2e1d4f-3c5a-4f9b-8d2e-8e4f6c3b1d31";
        private const string VarSeven = "7b2e1d4f-3c5a-4f9b-8d2e-8e4f6c3b1d32";

        private static ProjectVariablesReadResult Register() => Variables(Length(VarA, "A", 3.0), Length(VarFive, "P55", 5.5), Length(VarSeven, "P7", 7.0));

        // I-74 Lote 23: under its list.
        private static SelectiveLinkedFieldItem PeralteLink(SelectiveEditorViewModel editor)
        {
            var field = Assert.IsType<SelectiveLinkedFieldItem>(Choice(editor.CellFields, "cPeralte").Variable);
            Assert.Equal("cPeralteLink", field.Key);
            return field;
        }

        [Fact]
        public void TheVariableOfThePeralteOfACellGovernsItAndItsListSaysSo()
        {
            var editor = Linkable(Structure(), Register());
            var others = editor.Draft.Design!.Bays[0].Levels[1].BeamPeralte;
            editor.ClickCell(1, 1, control: false, shift: false); // F2 · N2
            var link = PeralteLink(editor);
            Assert.Equal(SelectiveEditorViewModel.PeralteLinkLabel, link.Label);

            Enter(link, "=P55");
            Assert.Equal(5.5, editor.Draft.Design!.Bays[1].Levels[1].BeamPeralte);
            Assert.Equal(others, editor.Draft.Design!.Bays[0].Levels[1].BeamPeralte); // the other cells keep theirs
            var list = Choice(editor.CellFields, "cPeralte");
            Assert.Equal((false, ListVariable.Value), (list.IsReadOnly, list.SelectedValue));
            Assert.True(editor.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates[SelectivePlace.Cell(0, 1, 1).Of(SelectiveElementMeasures.BeamPeralte)].IsReference);

            // In the group of the larguero, under its list.
            Assert.Same(link, Choice(editor.BeamFields, "cPeralte").Variable);

            // Another peralte of the list takes the variable away (ADR-0068).
            var other = list.Options.First(option => option.Value != ListVariable.Value && option.Value != list.ValueInForce).Value;
            list.SelectedValue = other;
            Assert.False(editor.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates.ContainsKey(SelectivePlace.Cell(0, 1, 1).Of(SelectiveElementMeasures.BeamPeralte))
                && editor.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates[SelectivePlace.Cell(0, 1, 1).Of(SelectiveElementMeasures.BeamPeralte)].IsReference);
            Assert.Equal(other, Choice(editor.CellFields, "cPeralte").SelectedValue);
        }

        [Fact]
        public void APeralteTheLargueroDoesNotAdmitIsRefused()
        {
            var editor = Linkable(Structure(), Register());
            var before = editor.Draft.Design!.Bays[1].Levels[1].BeamPeralte;
            editor.ClickCell(1, 1, control: false, shift: false); // F2 · N2
            var link = PeralteLink(editor);

            link.Type("=P7");
            Assert.False(link.CommitByEnter());
            Assert.Contains("no admite un peralte de 7 in en el catálogo", link.Error);
            Assert.Equal(before, editor.Draft.Design!.Bays[1].Levels[1].BeamPeralte);
        }

        // Smoke of the session in AutoCAD (OV-05): the refusal said why, but the list «Larguero» kept showing the larguero it did not apply
        // until the cell was chosen again.
        [Fact]
        public void ALargueroTheGovernedPeralteRefusesGoesBackInItsList()
        {
            const string Tube = "LARGUERO_TUBO_1_9_3_REMACHES";
            var editor = Linkable(Structure(), Register());
            editor.ClickCell(1, 1, control: false, shift: false); // F2 · N2
            Enter(PeralteLink(editor), "=P55");
            var beam = editor.Draft.Design!.Bays[1].Levels[1].BeamId;
            var list = Choice(editor.CellFields, "cBeam");
            var shown = list.SelectedValue;
            Assert.Contains(list.Options, option => option.Value == Tube);

            list.SelectedValue = Tube;

            Assert.Contains("No se aplicó nada", list.Error);
            Assert.Equal(shown, list.SelectedValue); // the list goes back to the larguero it showed
            Assert.Equal(beam, editor.Draft.Design!.Bays[1].Levels[1].BeamId);
        }

        [Fact]
        public void ACellWhoseN1IsOnTheFloorHasNoFieldForThePeralte()
        {
            var editor = Linkable(Structure(), Register());
            editor.ClickCell(1, 0, control: false, shift: false); // F2 · N1, on the floor
            Assert.Null(Choice(editor.CellFields, "cPeralte").Variable);
        }
    }
}
