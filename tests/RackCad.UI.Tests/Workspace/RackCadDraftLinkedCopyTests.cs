#nullable enable
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>I-74 Lote 03 (Proposal V3 §§4.2, 6.4): «Duplicar» keeps the links of a new Selectivo, with the values in force, or makes no copy.</summary>
    public class RackCadDraftLinkedCopyTests
    {
        // «Borrador 1», a new Selectivo with «Holgura horizontal» linked to A (3 in).
        private static SelectiveEditorViewModel LinkedOriginal(DraftRig rig)
        {
            var original = rig.New();
            Enter(LinkableItem(original, ToleranceKey), "=A");
            return original;
        }

        [Fact]
        public void DuplicatingKeepsTheLinksWithItsOwnMap()
        {
            var rig = new DraftRig();
            var original = LinkedOriginal(rig);
            original.Name = "Nave A";

            var copy = rig.Duplicate(rig.Window.Drafts[0]);
            var linked = LinkableItem(copy, ToleranceKey);
            Assert.Equal(("=A", true, 3.0), (linked.Text, linked.IsLinked, copy.Draft.PalletTolerance));
            Assert.Equal(string.Empty, copy.Name);
            Assert.NotEqual(original.RackId, copy.RackId);
            Assert.StartsWith("Borrador 2: Selectivo nuevo en esta ventana, copia de Nave A. Todavía no está en el dibujo.", copy.Message);

            // Each one has its own map.
            Enter(linked, "=B");
            Assert.Equal(("=A", 3.0), (LinkableItem(original, ToleranceKey).Text, original.Draft.PalletTolerance));
            Assert.True(linked.Unlink(), linked.Error);
            Assert.Equal((false, 4.0), (linked.IsLinked, copy.Draft.PalletTolerance));
            Assert.True(LinkableItem(original, ToleranceKey).IsLinked);
        }

        [Theory]
        [InlineData(true, "El dibujo no se pudo leer.")]
        [InlineData(false, "registro ilegible")]
        public void ACopyWithLinksIsNotBornWhenTheReadFails(bool failed, string why)
        {
            var rig = new DraftRig();
            var original = LinkedOriginal(rig);

            rig.Window.DuplicateDraft(rig.Window.Drafts[0]);
            if (failed) rig.Door.FailTheRead("El dibujo no se pudo leer.");
            else rig.Door.AnswerTheRead(ProjectVariablesReadResult.Unreadable("registro ilegible"));

            Assert.Same(original, rig.Active());
            Assert.Single(rig.Window.Drafts);
            Assert.True(rig.Window.ActionFailed);
            Assert.StartsWith("No se pudo copiar el diseño: ", rig.Window.ActionMessage);
            Assert.Contains(why, rig.Window.ActionMessage);
            Assert.True(LinkableItem(original, ToleranceKey).IsLinked);
        }

        /// <summary>CD-L03-O1: the variable of the copy is gone; it is not followed, and the window says it.</summary>
        [Fact]
        public void UnlinkingInTheOriginalAllowsTheCopy()
        {
            var rig = new DraftRig();
            var original = LinkedOriginal(rig);
            var withoutA = Variables(Length(VarB, "B", 4.0));

            rig.Window.DuplicateDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(withoutA);
            Assert.Single(rig.Window.Drafts);
            Assert.StartsWith("No se pudo copiar el diseño: ", rig.Window.ActionMessage);

            var linked = LinkableItem(original, ToleranceKey);
            Assert.True(linked.Unlink(), linked.Error);
            var copy = rig.Duplicate(rig.Window.Drafts[0], withoutA);
            Assert.Equal((false, 3.0), (LinkableItem(copy, ToleranceKey).IsLinked, copy.Draft.PalletTolerance));
            Assert.False(rig.Window.ActionFailed);
        }

        [Fact]
        public void AHalfFrontThatStopsFittingIsNotDuplicated()
        {
            var rig = new DraftRig();
            rig.Template(SplitSecondFront(rest: 0.6));
            var original = rig.Duplicate(rig.Window.Drafts[0]);
            Enter(LinkableItem(original, PeralteKey), "=A");

            rig.Window.DuplicateDraft(rig.Window.Drafts[1]);
            rig.Door.AnswerTheRead(Holguras(a: 4.0));
            Assert.Equal(2, rig.Window.Drafts.Count);
            Assert.Same(original, rig.Active());
            Assert.True(rig.Window.ActionFailed);
            Assert.Contains("F2", rig.Window.ActionMessage);
            Assert.Equal(3.0, original.Draft.PostPeralte);
        }

        [Fact]
        public void DiscardingTheCopyGoesBackToTheLiteralBase()
        {
            var rig = new DraftRig();
            var original = LinkedOriginal(rig);
            var opened = original.BaselineDesignJson;

            var copy = rig.Duplicate(rig.Window.Drafts[0]);
            Assert.True(copy.IsDirty); // as its original
            Assert.True(LinkableItem(copy, ToleranceKey).IsLinked);

            copy.Discard();
            Assert.False(LinkableItem(copy, ToleranceKey).IsLinked);
            Assert.Equal(opened, Json(copy.Draft.Design));
            Assert.False(copy.IsDirty);
            Assert.Equal(RackCadDraftNaming.CopyDiscardedText, copy.Message);
            Assert.True(LinkableItem(original, ToleranceKey).IsLinked);
        }
    }
}
