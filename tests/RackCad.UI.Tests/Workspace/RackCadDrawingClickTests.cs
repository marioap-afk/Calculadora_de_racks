#nullable enable
using System;
using System.Linq;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-95 (G5): a click in a block of the drawing (the selection AutoCAD already has) opens the editor of its rack in the window, as the list and the
    /// tabs do. The read asks for no command; nothing is written; an editor with changes stays; and what is not ONE rack opens nothing.
    /// </summary>
    public partial class RackCadDrawingChangeTests
    {
        /// <summary>The door of the Plugin: it keeps the read asked for a click and runs it when the drawing rests.</summary>
        private class ClickDoor : Door, IRackCadClickPort, IRackCadSteelBeamDoorPort
        {
            private Action? _answered;

            /// <summary>The reads asked with no command.</summary>
            public int InPlace { get; private set; }

            public event Action<SteelBeamRead>? SteelBeamRead;

            public event Action<SteelBeamWritten>? SteelBeamWritten { add { } remove { } }

            public RackCadClassicResult RequestSteelBeam(RackDoorRequest request)
            {
                Reads.Add(("viga", request));
                return Answer;
            }

            public RackCadClassicResult RequestSteelBeamWrite(SteelBeamWriteRequest request) => throw new InvalidOperationException("a click writes nothing");

            public void ReadWithoutCommand(Action ask, Action answered)
            {
                var before = Reads.Count;
                ask();
                if (!Answer.IsStarted) return;
                Assert.Equal(before + 1, Reads.Count);
                Assert.Null(_answered);
                InPlace++;
                _answered = answered;
            }

            /// <summary>I-95 (G7): before the answer of a read, inside its command.</summary>
            protected virtual string? Answering(RackDoorRequest request) => null;

            public void Rest(string? refusal = null)
            {
                var answered = _answered!;
                _answered = null;
                var (kind, request) = Reads.Last();
                refusal ??= Answering(request);
                if (kind == "viga") SteelBeamRead?.Invoke(global::RackCad.Application.VentanaRackCad.SteelBeamRead.Refused(request.RequestId, request.RackId, null!, refusal!));
                else if (refusal != null) RefuseLastDynamicRead(refusal);
                else AnswerLastRead();
                answered();
            }
        }

        private static (Rig Rig, ClickDoor Door) Clicked(params BrowserRackListEntry[] more)
        {
            var door = new ClickDoor();
            return (new Rig(door, more), door);
        }

        private static void Select(Rig rig, string? rack) => rig.Present(selection: rack == null ? SelectionContext.None : SelectionContext.One(rack));

        [Theory]
        [MemberData(nameof(Kinds))]
        public void AClickInABlockOpensTheEditorOfItsRackAndWritesNothing(string kind)
        {
            var (rig, door) = Clicked();
            Assert.Empty(door.Reads);
            Select(rig, RackOf[kind]);
            Assert.Equal((kind, RackOf[kind]), (Assert.Single(door.Reads).Kind, door.Reads[0].Request.RackId));
            Assert.Equal(1, door.InPlace);
            door.Rest();

            Assert.True(rig.Window.IsRackPage);
            var editor = rig.Active(kind);
            Assert.True(editor != null, rig.Window.ActionMessage);
            Assert.False((bool)((dynamic)editor!).IsDirty);
            Assert.False(ChangeOf(editor).IsChanged);

            // More presentations, the end of the selection and the same block again: the editor is the same and nothing is read.
            Select(rig, RackOf[kind]);
            Select(rig, null);
            Select(rig, RackOf[kind]);
            Assert.Same(editor, rig.Active(kind));
            Assert.Single(door.Reads);
            Assert.Empty(door.Writes);
        }

        [Fact]
        public void AnotherBlockShowsItsEditorAndTheChangesOfTheFirstStay()
        {
            var (rig, door) = Clicked();
            Select(rig, "DIN-1");
            door.Rest();
            var first = rig.Window.ActiveDynamicEditor;
            Change(first);

            Select(rig, "CAMA-1");
            door.Rest();
            Assert.NotNull(rig.Window.ActiveCamaEditor);

            Select(rig, "DIN-1");
            Assert.Same(first, rig.Window.ActiveDynamicEditor);
            Assert.True(first.IsDirty);
            Assert.Equal("Cambiado en la ventana", first.Name);
            Assert.Equal(2, door.Reads.Count);
            Assert.Empty(door.Writes);
        }

        [Fact]
        public void TheListOpensTheEditorToo()
        {
            var (rig, door) = Clicked();
            rig.Window.OpenRack("PB-1");
            Assert.Single(door.Reads);
            door.Rest();
            Assert.NotNull(rig.Window.ActivePushBackEditor);
            rig.Window.OpenRack("PB-1");
            Assert.Single(door.Reads);
        }

        [Fact]
        public void WhatIsNotOneRackOpensNothing()
        {
            var (rig, door) = Clicked();
            foreach (var selection in new[] { SelectionContext.None, SelectionContext.Selection(2, 0), SelectionContext.Selection(0, 3), SelectionContext.NoIdentity, SelectionContext.Diagnostic })
                rig.Present(selection: selection);
            Assert.Empty(door.Reads);
            Assert.False(rig.Window.IsWaitingForAutoCad);
        }

        [Fact]
        public void AnEditorClosedOpensAgainOnlyWithANewClick()
        {
            var (rig, door) = Clicked();
            Select(rig, "DIN-1");
            door.Rest();
            rig.Window.ActiveDynamicEditor.RequestClose();
            Assert.Null(rig.Window.ActiveDynamicEditor);
            Select(rig, "DIN-1");
            Select(rig, null);
            Assert.Single(door.Reads);

            Select(rig, "DIN-1");
            Assert.Equal(2, door.Reads.Count);
            door.Rest();
            Assert.NotNull(rig.Window.ActiveDynamicEditor);
        }

        [Fact]
        public void AChangeOfDrawingOpensNothingAndTheListStillDoes()
        {
            var (rig, door) = Clicked();
            Select(rig, "DIN-1");
            door.Rest();
            rig.Present(session: 8);
            rig.Present(session: 9, selection: SelectionContext.One("CAMA-1"));
            Assert.Single(door.Reads);
            rig.Window.OpenRack("CAMA-1");
            Assert.Equal(2, door.Reads.Count);
            Assert.Equal(9, door.Reads[1].Request.Session.Value);
        }

        [Fact]
        public void AClickWhileTheDoorReadsAnotherRackWaitsForItsAnswer()
        {
            var (rig, door) = Clicked();
            Select(rig, "DIN-1");
            Select(rig, "CAMA-1");
            Assert.Single(door.Reads);
            door.Rest();
            Assert.Equal("CAMA-1", door.Reads.Last().Request.RackId);
            door.Rest();
            Assert.NotNull(rig.Window.ActiveCamaEditor);
            Assert.Equal(2, door.Reads.Count);
        }

        [Fact]
        public void ARunningCommandIsWaitedAndAReadRefusedIsNotRepeated()
        {
            var (rig, door) = Clicked();
            rig.Present(block: WorkspaceActionBlock.CommandActive, selection: SelectionContext.One("DIN-1"));
            Assert.Empty(door.Reads);
            Select(rig, "DIN-1");
            Assert.Single(door.Reads);
            door.Rest("Las vistas del rack no coinciden.");
            Assert.Contains("Las vistas del rack no coinciden.", rig.Window.ActionMessage);
            Select(rig, "DIN-1");
            rig.Present(selection: SelectionContext.One("DIN-1"));
            Assert.Single(door.Reads);

            rig.Window.OpenRack("DIN-1"); // a new gesture tries again, once
            Assert.Equal(2, door.Reads.Count);
            door.Rest("Las vistas del rack no coinciden.");
            Assert.Equal(2, door.Reads.Count);
        }

        [Fact]
        public void ASystemWithAPageOfItsOwnIsReadToo()
        {
            var (rig, door) = Clicked(new BrowserRackListEntry("VIG-1", "V-1", "viga", new[] { "viga-frontal" }));
            Select(rig, "VIG-1");
            Assert.Equal(("viga", "VIG-1"), (Assert.Single(door.Reads).Kind, door.Reads[0].Request.RackId));
            door.Rest("La viga no se puede leer.");
            Assert.Single(door.Reads);
        }

        [Fact]
        public void ADoorThatCannotReadWithoutACommandWaitsForItsButton()
        {
            var rig = new Rig();
            Select(rig, "DIN-1");
            Assert.True(rig.Window.ShowDynamicOffer);
            Assert.Empty(rig.Door.Reads);
        }
    }
}
