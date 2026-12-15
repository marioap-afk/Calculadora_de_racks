#nullable enable
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 11: in the table of the posts, the railing of the front and of the back post of each post line (I-75) links a variable of
    /// length where the post rises: formed cabeceras, and a fondo that reaches the post. Generic sample racks, no data of a client.
    /// </summary>
    public sealed class SelectiveRailingLinksTests
    {
        private static PropertyId Front(int post) => SelectivePlace.FrontPost(post).Of(SelectiveElementMeasures.RailingFront);

        private static PropertyId Back(int post) => SelectivePlace.BackPost(post).Of(SelectiveElementMeasures.RailingBack);

        private static SelectiveLinkedFieldItem Item(DynamicFieldItem field) => Assert.IsType<SelectiveElementFieldItem>(field).Linked;

        private static ProjectVariablesReadResult Barandal(double value) => Variables(Length(VarA, "BARANDAL", value));

        [Fact]
        public void EachPostHasTheVariableOfItsRailingWhereItRises()
        {
            // Fondo 1 has two fronts (P1 to P3) and fondo 2 three (P1 to P4): P4 has no front post that rises, but it has a back one.
            var editor = Linkable(TwoFondos(), Barandal(36.0));
            Assert.Equal(4, editor.PostRows.Count);
            Assert.All(editor.PostRows.Take(3), row => Assert.IsType<SelectiveElementFieldItem>(row.FrontRailing));
            Assert.IsNotType<SelectiveElementFieldItem>(editor.PostRows[3].FrontRailing);
            Assert.True(editor.PostRows[3].FrontRailing.IsReadOnly);
            Assert.All(editor.PostRows, row => Assert.IsType<SelectiveElementFieldItem>(row.BackRailing));
            Assert.Equal("railF1", editor.PostRows[1].FrontRailing.Key);
            Assert.Equal("P2: barandal adelante", editor.PostRows[1].FrontRailing.Label);

            Enter(Item(editor.PostRows[1].FrontRailing), "=BARANDAL");
            Assert.Equal(36.0, editor.Draft.PostExtension(1, back: false));
            Assert.Null(editor.Draft.PostExtension(1, back: true));
            Assert.True(editor.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates[Front(1)].IsReference);

            Enter(Item(editor.PostRows[3].BackRailing), "=BARANDAL");
            Assert.Equal(36.0, editor.Draft.PostExtension(3, back: true));
            Assert.True(editor.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates[Back(3)].IsReference);
        }

        [Fact]
        public void AStructuralRackHasNoRailingToLink()
        {
            var editor = Linkable(Structural(), Barandal(36.0));
            Assert.NotEmpty(editor.PostRows);
            Assert.All(editor.PostRows, row =>
            {
                Assert.IsNotType<SelectiveElementFieldItem>(row.FrontRailing);
                Assert.IsNotType<SelectiveElementFieldItem>(row.BackRailing);
                Assert.True(row.FrontRailing.IsReadOnly);
            });
        }

        [Fact]
        public void TheRailingBecomesLinkableWhenTheCabeceraIsFormedAndStopsWhenItIsStructural()
        {
            // Revisión independiente del Lote 11: the posts are as many, and the field of the railing is another kind of field.
            var editor = Linkable(Structural(), Barandal(36.0));
            Assert.IsNotType<SelectiveElementFieldItem>(editor.PostRows[0].FrontRailing);

            Choice(editor.Essentials, "headerConstruction").SelectedValue = nameof(FrameConstruction.Formed);
            Assert.Equal(FrameConstruction.Formed, editor.Draft.HeaderConstruction);
            Enter(Item(editor.PostRows[0].FrontRailing), "=BARANDAL");
            Assert.Equal(36.0, editor.Draft.PostExtension(0, back: false));

            Item(editor.PostRows[0].FrontRailing).Unlink();
            Choice(editor.Essentials, "headerConstruction").SelectedValue = nameof(FrameConstruction.StructuralBolted);
            Assert.Equal(FrameConstruction.StructuralBolted, editor.Draft.HeaderConstruction);
            Assert.IsNotType<SelectiveElementFieldItem>(editor.PostRows[0].FrontRailing);
            Assert.True(editor.PostRows[0].FrontRailing.IsReadOnly);
        }

        [Fact]
        public void WhileARailingIsLinkedTheRackDoesNotBecomeStructural()
        {
            var editor = Linkable(Structure(), Barandal(36.0));
            Enter(Item(editor.PostRows[0].BackRailing), "=BARANDAL");

            var type = Choice(editor.Essentials, "headerConstruction");
            type.SelectedValue = nameof(FrameConstruction.StructuralBolted);

            Assert.Equal(FrameConstruction.Formed, editor.Draft.HeaderConstruction);
            Assert.Contains(SelectiveDraftEditor.StructuralRailingText, type.Error + Choice(editor.Essentials, "headerConstruction").Error + editor.Message);
            Assert.Contains("Barandal atrás de P1", type.Error + Choice(editor.Essentials, "headerConstruction").Error + editor.Message);
        }
    }
}
