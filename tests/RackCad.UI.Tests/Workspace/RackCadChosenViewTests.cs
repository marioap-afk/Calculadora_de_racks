#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-95 (G7): the views of the rack differ. A click in one opens the design of that one and the editor says so; the others stay until «Actualizar» is
    /// confirmed; and the write says which view its editor was read from.
    /// </summary>
    public partial class RackCadDrawingChangeTests
    {
        /// <summary>The door of a rack whose views differ: it opens the one the window chose, or refuses.</summary>
        private sealed class DifferingDoor : ClickDoor, IRackCadChosenViewPort
        {
            public List<RackChosenView?> Chosen { get; } = new();

            public bool Differ { get; set; } = true;

            public event Action<RackViewsDiffer>? ViewsDiffer;

            public void ChooseView(RackChosenView view) => Chosen.Add(view);

            protected override string? Answering(RackDoorRequest request)
            {
                if (!Differ) return null;
                if (Chosen.LastOrDefault() is not { } view || view.RequestId != request.RequestId) return RackSiblingDesigns.DivergentText;
                ViewsDiffer?.Invoke(new RackViewsDiffer(request.RequestId, request.RackId, view.View, "sello de " + view.View));
                return null;
            }
        }

        private static (Rig Rig, DifferingDoor Door) Differing()
        {
            var door = new DifferingDoor();
            return (new Rig(door), door);
        }

        private static void SelectView(Rig rig, string rack, string? view) => rig.Present(selection: SelectionContext.One(rack, view));

        [Theory]
        [MemberData(nameof(Kinds))]
        public void TheClickedViewOpensItsDesignAndTheOthersStayUntilActualizarIsConfirmed(string kind)
        {
            var (rig, door) = Differing();
            SelectView(rig, RackOf[kind], "2A2");
            Assert.Equal(new RackChosenView(door.Reads.Single().Request.RequestId, "2A2"), door.Chosen.Last());
            door.Rest();

            var editor = rig.Active(kind);
            Assert.True(editor != null, rig.Window.ActionMessage);
            var notice = ChangeOf(editor!);
            Assert.Equal((true, true, false), (notice.HasNotice, notice.ViewsDiffer, notice.IsChanged));
            Assert.Contains("El editor muestra el de la vista que elegiste; las otras siguen como están.", notice.Text);
            Assert.False((bool)((dynamic)editor!).IsDirty);
            Assert.Empty(door.Writes);

            // «Actualizar» is on without a change, asks first, and «Cancelar» writes nothing.
            Assert.True((bool)((dynamic)editor!).CanUpdate);
            RequestWrite(editor!);
            Assert.Empty(door.Writes);
            Assert.True(notice.IsConfirmingUpdate);
            Assert.StartsWith("¿Escribir este diseño en todas las vistas del rack?", notice.ConfirmText);
            notice.CancelUpdate();
            Assert.Empty(door.Writes);

            RequestWrite(editor!);
            notice.ConfirmUpdate();
            var write = Assert.Single(door.Writes);
            Assert.Equal(new RackChosenView(write.RequestId, "2A2", "sello de 2A2"), door.Chosen.Last());
            door.AnswerLastWrite(true);
            Assert.Equal((false, false), (notice.HasNotice, notice.ViewsDiffer));
            Assert.False((bool)((dynamic)editor!).CanUpdate);

            // Every view is the same now: the next write is about no view in particular.
            Change(editor!);
            RequestWrite(editor!);
            Assert.Equal(2, door.Writes.Count);
            Assert.Null(door.Chosen.Last());
        }

        [Fact]
        public void AnotherViewOpensItsOwnDesignAndAnEditorWithChangesIsNotReplaced()
        {
            var (rig, door) = Differing();
            SelectView(rig, "DIN-1", "2A1");
            door.Rest();
            var first = rig.Window.ActiveDynamicEditor;

            SelectView(rig, "DIN-1", "2A2");
            Assert.Equal("2A2", door.Chosen.Last()!.View);
            door.Rest();
            var second = rig.Window.ActiveDynamicEditor;
            Assert.NotSame(first, second);
            Assert.True(second.DrawingChange.ViewsDiffer);

            // The same view again, or several at once: nothing to read.
            SelectView(rig, "DIN-1", null);
            SelectView(rig, "DIN-1", "2A2");
            Assert.Equal(2, door.Reads.Count);

            Change(second);
            SelectView(rig, "DIN-1", "2A1");
            Assert.Same(second, rig.Window.ActiveDynamicEditor);
            Assert.Equal(2, door.Reads.Count);
            Assert.Equal(RackCadWindowViewModel.OtherViewHeldText, rig.Window.ActionMessage);
            Assert.Equal("Cambiado en la ventana", second.Name);

            // «Volver a leer del dibujo» discards the changes and opens the view that is selected.
            second.DrawingChange.Reread();
            Assert.Equal("2A1", door.Chosen.Last()!.View);
            door.AnswerLastRead();
            Assert.NotSame(second, rig.Window.ActiveDynamicEditor);
            Assert.Empty(door.Writes);
        }

        [Fact]
        public void FromTheListTheWindowAsksForTheViewAndAClickThenOpensIt()
        {
            var (rig, door) = Differing();
            rig.Window.OpenRack("DIN-1");
            Assert.Null(door.Chosen.Last());
            door.Rest();
            Assert.Null(rig.Window.ActiveDynamicEditor);
            Assert.Contains("haz clic en el dibujo en la vista que quieras conservar", rig.Window.ActionMessage);

            SelectView(rig, "DIN-1", "2A1");
            door.Rest();
            Assert.NotNull(rig.Window.ActiveDynamicEditor);
        }

        [Fact]
        public void ViewsThatDifferTakeNoOtherViewAndOnesThatDoNotSayNothing()
        {
            var (rig, door) = Differing();
            SelectView(rig, "DIN-1", "2A1");
            door.Rest();
            Assert.Equal(RackEditorDrawingChange.InsertViewsDifferText, rig.Window.ActiveDynamicEditor.InsertViewBlockedText);

            (rig, door) = Differing();
            door.Differ = false;
            SelectView(rig, "DIN-1", "2A1");
            door.Rest();
            var editor = rig.Window.ActiveDynamicEditor;
            Assert.False(editor.DrawingChange.HasNotice);
            SelectView(rig, "DIN-1", "2A2");
            Assert.Same(editor, rig.Window.ActiveDynamicEditor);
            Assert.Single(door.Reads);
        }

        // ------------------------------------------------------------------ after a «U»

        // The editor made the views equal and a command changed the drawing (a «U» gives each one its design back): a click reads the view.
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AfterAnUndoOfTheUpdateThatMadeThemEqualAClickOpensTheViewUnlessThereAreChanges(bool changes)
        {
            var (rig, door) = Differing();
            SelectView(rig, "DIN-1", "2A2");
            door.Rest();
            var editor = rig.Window.ActiveDynamicEditor;
            RequestWrite(editor);
            editor.DrawingChange.ConfirmUpdate();
            door.AnswerLastWrite(true);
            Assert.False(editor.DrawingChange.HasNotice);

            rig.ForeignCommand();
            Assert.Contains(RackEditorDrawingChange.MayDifferAgainText, editor.DrawingChange.Text);
            Assert.Single(door.Reads); // nothing is read on its own

            if (changes) Change(editor);
            SelectView(rig, "DIN-1", "2A1");
            Assert.Equal(changes ? 1 : 2, door.Reads.Count);
            Assert.Same(editor, rig.Window.ActiveDynamicEditor);
            if (changes)
            {
                Assert.Equal(RackCadWindowViewModel.PerhapsOtherViewHeldText, rig.Window.ActionMessage);
                return;
            }

            Assert.Equal("2A1", door.Chosen.Last()!.View);
            door.Rest();
            Assert.NotSame(editor, rig.Window.ActiveDynamicEditor);
            Assert.True(rig.Window.ActiveDynamicEditor.DrawingChange.ViewsDiffer);
        }

        // The door asked for a click in a view and the editor was open: that click has to read it.
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AfterARefusalBecauseTheViewsDifferTheClickItAsksForReadsTheView(bool ofAWrite)
        {
            var (rig, door) = Differing();
            door.Differ = false;
            SelectView(rig, "DIN-1", "2A1");
            door.Rest();
            var editor = rig.Window.ActiveDynamicEditor;
            var name = editor.Name;
            door.Differ = true;
            if (ofAWrite)
            {
                Change(editor);
                RequestWrite(editor);
                door.AnswerLastWrite(false, RackSiblingDesigns.DivergentText);
                editor.Name = name;
                Assert.False(editor.IsDirty);
            }
            else
            {
                rig.ForeignCommand();
                editor.DrawingChange.Reread();
                door.RefuseLastDynamicRead(RackSiblingDesigns.DivergentText);
            }

            Assert.True(editor.DrawingChange.IsChanged);
            var before = door.Reads.Count;
            SelectView(rig, "DIN-1", "2A2");
            Assert.Equal(before + 1, door.Reads.Count);
            Assert.Equal("2A2", door.Chosen.Last()!.View);
        }

        // ------------------------------------------------------------------ a view the design no longer has

        [Fact]
        public void AViewTheDesignNoLongerHasLetsActualizarRunWithoutChangesAndItAsksFirst()
        {
            var editor = OpenedWith(out var rig, 0, 98);
            Assert.False(editor.IsDirty);
            Assert.Equal(RackCadWindowViewModel.OrphansText, editor.DrawingChange.Text);
            Assert.True(editor.CanUpdate);
            RequestWrite(editor);
            Assert.Empty(rig.Door.Writes);
            Assert.Equal(RackCadWindowViewModel.ConfirmOrphansText, editor.DrawingChange.ConfirmText);
            editor.DrawingChange.ConfirmUpdate();
            Assert.Single(rig.Door.Writes);
            rig.Door.AnswerLastWrite(true);
            Assert.False(editor.DrawingChange.HasNotice);

            // Every view is there, or none is (then «Actualizar» is not the remedy): nothing to offer.
            Assert.False(OpenedWith(out _, 0, 1).DrawingChange.HasNotice);
            Assert.False(OpenedWith(out _, 98, 99).DrawingChange.HasNotice);
        }

        private static DynamicEditorViewModel OpenedWith(out Rig rig, params int[] posts)
        {
            rig = new Rig();
            var entry = Listed.Single(e => e.RackId == "DIN-1") with { ViewAddresses = posts.Select(RackViewAddress.Post).ToArray() };
            rig.Summary.ListResponder = (_, _) => BrowserRackList.Ready(new[] { entry });
            rig.Window.RackList.Reload();
            return (DynamicEditorViewModel)rig.Open(Dynamic);
        }

        // ------------------------------------------------------------------ a block without identity

        private sealed class IdentityDoor : ClickDoor, IRackCadIdentityDoorPort
        {
            public List<RackIdentityRequest> Identities { get; } = new();

            public event Action<RackIdentityAnswer>? IdentityAnswered;

            public RackCadClassicResult RequestIdentity(RackIdentityRequest request)
            {
                Identities.Add(request);
                return Answer;
            }

            public void AnswerIdentity(string? rack, bool asks, string text) => IdentityAnswered?.Invoke(new RackIdentityAnswer(Identities.Last().RequestId, rack, asks, text));
        }

        [Fact]
        public void ABlockWithoutIdentityIsRecoveredOnlyByItsButtonAndThenItsEditorOpens()
        {
            var door = new IdentityDoor();
            var rig = new Rig(door);
            Assert.False(rig.Window.ShowRecoverIdentity);
            rig.Present(selection: SelectionContext.WithoutIdentity("2B1"));
            Assert.True(rig.Window.ShowRecoverIdentity);
            Assert.Equal(RackIdentityRecovery.OfferText, rig.Window.RecoverIdentityText);
            Assert.Empty(door.Identities);
            Assert.Empty(door.Reads);

            rig.Window.RecoverIdentity();
            Assert.Equal(("2B1", false), (door.Identities.Single().View, door.Identities.Single().Confirmed));
            Assert.False(rig.Window.CanRecoverIdentity);
            door.AnswerIdentity(null, asks: true, "¿Solo este?");

            // The question stays when the selection ends with the command; «Cancelar» writes nothing.
            rig.Present();
            Assert.Equal("¿Solo este?", rig.Window.RecoverIdentityText);
            rig.Window.CancelRecoverIdentity();
            Assert.False(rig.Window.ShowRecoverIdentity);
            Assert.Single(door.Identities);

            rig.Present(selection: SelectionContext.WithoutIdentity("2B1"));
            rig.Window.RecoverIdentity();
            door.AnswerIdentity(null, asks: true, "¿Solo este?");
            rig.Window.RecoverIdentity();
            Assert.Equal(("2B1", true), (door.Identities.Last().View, door.Identities.Last().Confirmed));
            Assert.Empty(door.Reads);
            door.AnswerIdentity("DIN-1", asks: false, RackIdentityRecovery.RecoveredText);
            Assert.Equal("DIN-1", Assert.Single(door.Reads).Request.RackId);
            door.Rest();
            Assert.NotNull(rig.Window.ActiveDynamicEditor);
            Assert.Empty(door.Writes);
        }
    }
}
