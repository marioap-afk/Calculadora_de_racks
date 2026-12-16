#nullable enable
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 03 (Proposal V3 §4.2, CD-L03-57): a new Selectivo, and the copy of one, wait for the variables of the drawing before they are
    /// born. One request waits at a time, and nothing is queued.
    /// </summary>
    public class RackCadDraftWaitTests
    {
        private const string BornText = "Selectivo nuevo en esta ventana, con los valores por defecto del editor clásico. Todavía no está en el dibujo.";
        private const string BusyText = "AutoCAD todavía no respondió a la petición anterior de la ventana: espera a que termine o pulsa «Dejar de esperar».";

        [Fact]
        public void ANewSelectivoIsBornWithTheRead()
        {
            var rig = new DraftRig();
            var asked = rig.Window.OpenAsNewDraft(RackCadDraftSeed.Defaults(RackSystemKind.SelectiveRack));

            Assert.Empty(rig.Window.Drafts); // nothing until AutoCAD answers
            Assert.Equal((false, true, null), (asked.Opened, asked.IsWaiting, asked.Reason));
            Assert.Equal(DraftRig.Session, Assert.Single(rig.Door.Reads).Session);
            Assert.True(rig.Window.CanStopWaiting);
            Assert.StartsWith("Esperando a que AutoCAD lea las variables.", rig.Window.WaitingText);

            rig.Door.AnswerTheRead(Holguras());
            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.Equal("Borrador 1", Assert.Single(rig.Window.Drafts).Label);
            var editor = rig.Active();
            Assert.Equal(Json(SelectiveDraftEditor.CreateNew(UiSupport.LoadCatalogSafe()).Design), Json(editor.Draft.Design));
            Assert.False(editor.IsDirty);
            Assert.Equal(BornText, editor.Message);

            // AutoCAD may run the command, and answer, before the call returns.
            rig.Door.DuringTheCall = Holguras();
            var atOnce = rig.Window.OpenAsNewDraft(RackCadDraftSeed.Defaults(RackSystemKind.SelectiveRack));
            Assert.Equal((true, false), (atOnce.Opened, atOnce.IsWaiting));
            Assert.Same(rig.Window.Drafts[1], atOnce.Draft);

            foreach (var key in new[] { ToleranceKey, ClearanceKey, PeralteKey }) Assert.False(LinkableItem(editor, key).IsLinked);
        }

        [Fact]
        public void ASecondClickWhileItWaitsIsRefused()
        {
            var rig = new DraftRig();
            rig.Window.StartNewSelective();
            rig.Window.StartNewSelective();

            Assert.Empty(rig.Window.Drafts);
            Assert.Single(rig.Door.Reads);
            Assert.Equal((BusyText, true), (rig.Window.ActionMessage, rig.Window.ActionFailed));

            // Nothing was queued: one answer, one draft.
            rig.Door.AnswerTheRead(Holguras());
            Assert.Single(rig.Window.Drafts);
            Assert.Single(rig.Door.Reads);
            Assert.False(rig.Window.IsWaitingForAutoCad);

            // «Duplicar» waits for the same door.
            rig.Window.StartNewSelective();
            Assert.Equal(BusyText, rig.Window.DuplicateDraft(rig.Window.Drafts[0]).Reason);
            Assert.Equal(2, rig.Door.Reads.Count);
        }

        [Fact]
        public void StopWaitingCreatesNothingAndALateAnswerIsIgnored()
        {
            var rig = new DraftRig();
            rig.Window.StartNewSelective();
            Assert.Empty(rig.Window.Drafts);

            rig.Window.StopWaiting();
            Assert.Equal(new[] { rig.Door.Reads.Single().RequestId }, rig.Door.Abandoned);
            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.Equal("Se dejó de esperar a AutoCAD: no se creó ningún borrador.", rig.Window.ActionMessage);

            rig.Door.AnswerTheRead(Holguras());
            Assert.Empty(rig.Window.Drafts);

            // Nor does the late answer serve the click that came after.
            rig.Window.StartNewSelective();
            var late = new VariablesDoorRead(rig.Door.Reads[0].RequestId, true, Holguras(), System.Array.Empty<ProjectVariableScanEntry>(), null, null);
            rig.Door.AnswerWith(late);
            Assert.Empty(rig.Window.Drafts);
            Assert.True(rig.Window.IsWaitingForAutoCad);
        }

        [Fact]
        public void AnotherDrawingInFrontCreatesNothingAndSaysIt()
        {
            var rig = new DraftRig();
            rig.Window.StartNewSelective();
            Assert.Empty(rig.Window.Drafts);

            rig.Present(8);
            rig.Door.AnswerTheRead(Holguras());
            Assert.Empty(rig.Window.Drafts);
            Assert.Equal(("La ventana ya muestra otro dibujo: no se creó ningún borrador.", true), (rig.Window.ActionMessage, rig.Window.ActionFailed));
            rig.Present(7);
            Assert.Empty(rig.Window.Drafts);
        }

        [Fact]
        public void TheLimitIsCheckedAtTheClick()
        {
            var rig = new DraftRig();
            for (var i = 0; i < RackCadDraftNaming.MaxPerDrawing - 1; i++) rig.Template();

            // While one waits, no other draft is asked for: none can take its place.
            rig.Window.StartNewSelective();
            rig.Window.StartNewCama();
            Assert.Equal((RackCadDraftNaming.MaxPerDrawing, true), (rig.Door.Reads.Count, rig.Window.ActionFailed));
            rig.Door.AnswerTheRead(Holguras());
            Assert.Equal(RackCadDraftNaming.MaxPerDrawing, rig.Window.Drafts.Count);

            // With no place left, the click asks nothing.
            rig.Window.StartNewSelective();
            Assert.Equal((RackCadDraftNaming.LimitText, true), (rig.Window.ActionMessage, rig.Window.ActionFailed));
            Assert.Equal(RackCadDraftNaming.LimitText, rig.Window.DuplicateDraft(rig.Window.Drafts[0]).Reason);
            Assert.Equal(RackCadDraftNaming.MaxPerDrawing, rig.Door.Reads.Count); // one for each template, one for the click
            Assert.False(rig.Window.IsWaitingForAutoCad);
        }

        [Theory]
        [InlineData("failed", "El dibujo no se pudo leer.")]
        [InlineData("busy", "Hay un comando en curso en AutoCAD")]
        [InlineData("unusable", "registro ilegible")]
        public void WithoutAUsableRegisterItIsBornLiteralAndSaysWhy(string how, string why)
        {
            var rig = new DraftRig();
            if (how == "busy") rig.Door.ReadResult = RackCadClassicResult.Without(RackCadClassicStatus.Busy, null!);
            rig.Window.StartNewSelective();
            if (how == "failed") rig.Door.FailTheRead("El dibujo no se pudo leer.");
            if (how == "unusable") rig.Door.AnswerTheRead(ProjectVariablesReadResult.Unreadable("registro ilegible"));

            var editor = rig.Active();
            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.StartsWith(BornText + " Sus campos solo admiten números: no se pudieron leer las variables del proyecto. ", editor.Message);
            Assert.Contains(why, editor.Message);
            Assert.EndsWith(" Para vincularlos, pulsa «Volver a abrir».", editor.Message);
            foreach (var key in new[] { ToleranceKey, ClearanceKey }) LiteralHolgura(editor, key);
            LiteralPeralte(editor);
            Assert.False(editor.IsDirty);

            Assert.True(Assert.Single(rig.Window.Drafts).CanReopen);
        }

        /// <summary>CD-L03-93: the page is not the one that asked, so it neither waits nor takes the answer.</summary>
        [Fact]
        public void TheVariablesPageDoesNotTakeTheWaitOfADraftAsItsOwn()
        {
            var rig = new DraftRig();
            var page = rig.ChangeAVariable("5");
            rig.Window.StartNewSelective();

            Assert.True(rig.Window.IsWaitingForAutoCad);
            Assert.False(page.IsReading);
            Assert.Equal("AutoCAD está escribiendo o leyendo otra petición.", page.UpdateBlockedText);

            var said = page.Message;
            rig.Window.StopWaiting();
            Assert.Equal(said, page.Message);
            Assert.True(page.CanUpdate, page.UpdateBlockedText);

            // The answer makes the draft; what the page holds is not read again.
            rig.Window.StartNewSelective();
            rig.Door.AnswerTheRead(Holguras(a: 9.0));
            Assert.Single(rig.Window.Drafts);
            Assert.True(page.IsDirty);
            Assert.Equal(said, page.Message);
            Assert.True(page.CanUpdate, page.UpdateBlockedText);
        }

        [Fact]
        public void EverySystemWaitsForTheVariables()
        {
            var rig = new DraftRig();
            foreach (var kind in new[] { RackSystemKind.SelectiveRack, RackSystemKind.PalletFlow, RackSystemKind.PushBack, RackSystemKind.Cantilever, RackSystemKind.Cama, RackSystemKind.Selective })
            {
                var before = (Drafts: rig.Window.Drafts.Count, Reads: rig.Door.Reads.Count);
                Assert.True(rig.Window.OpenAsNewDraft(RackCadDraftSeed.Defaults(kind)).IsWaiting);
                Assert.Equal((before.Drafts, before.Reads + 1), (rig.Window.Drafts.Count, rig.Door.Reads.Count));
                rig.Door.AnswerTheRead(Holguras());
                Assert.Equal(before.Drafts + 1, rig.Window.Drafts.Count);
            }

            Assert.Equal(6, rig.Window.Drafts.Select(draft => draft.SystemLabel).Distinct().Count());
            Assert.False(rig.Window.IsWaitingForAutoCad);
        }

        /// <summary>
        /// I-74 Lote 05 (ADR-0057 §5): a design of the library waits for the variables as a new rack does, and its fields can be linked from the
        /// draft.
        /// </summary>
        [Fact]
        public void ATemplateWaitsForTheVariablesAndIsBornLinkable()
        {
            var rig = new DraftRig();
            var opening = rig.Window.OpenAsNewDraft(RackCadDraftSeed.FromProject(
                RackProject.ForSelectiveRack(SelectivePalletDesignDocument.From(Structure(), null, "Nave lib")), "de la biblioteca"));

            Assert.True(opening.IsWaiting);
            Assert.Empty(rig.Window.Drafts);
            Assert.Single(rig.Door.Reads);
            Assert.True(rig.Window.IsWaitingForAutoCad);

            rig.Door.AnswerTheRead(Holguras());
            var editor = rig.Active();
            Assert.Single(rig.Window.Drafts);
            Assert.Equal("Nave lib", editor.Name);
            Enter(LinkableItem(editor, PeralteKey), "=A");
            Assert.True(editor.Draft.IsLinked(ProjectPropertyIds.SelectivePostPeralte));
        }

        /// <summary>AR-L03-19: what changes in the original while AutoCAD reads does not reach the copy.</summary>
        [Theory]
        [InlineData("design")]
        [InlineData("link")]
        [InlineData("rows")]
        public void TheCopyIsTheDraftAtTheClick(string what)
        {
            var rig = new DraftRig();
            var original = rig.New();
            DraftRig.AddProperty(original, "Zona", "A");
            if (what == "link") Enter(LinkableItem(original, ToleranceKey), "=A");
            var before = Json(original.Draft.Design);

            rig.Window.DuplicateDraft(rig.Window.Drafts[0]);
            Assert.True(rig.Window.IsWaitingForAutoCad);
            if (what == "design") Write(Field(original.CellFields, "cHeight"), "72");
            if (what == "link") Enter(LinkableItem(original, ToleranceKey), "=B");
            if (what == "rows") DraftRig.AddProperty(original, "Pasillo", "2");
            rig.Door.AnswerTheRead(Holguras());

            var copy = rig.Active();
            Assert.NotSame(original, copy);
            Assert.Equal(before, Json(copy.Draft.Design));
            Assert.Equal(new[] { ("Zona", "A") }, DraftRig.Rows(copy));
            if (what == "link") Assert.Equal("=A", LinkableItem(copy, ToleranceKey).Text);
        }
    }
}
