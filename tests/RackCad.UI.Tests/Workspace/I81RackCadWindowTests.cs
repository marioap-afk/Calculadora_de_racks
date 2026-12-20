#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>I-81: what the RackCad window says to RACKRENOMBRAR and what it shows after it (N-15 and N-19 of the Freeze).</summary>
    public sealed class I81RackCadWindowTests
    {
        private static readonly SessionId Other = new(8);

        private static IReadOnlyDictionary<string, string> Unwritten(DraftRig rig, SessionId? session = null, params string[] rackIds)
        {
            var ask = new RackCadRenameAsk(session ?? DraftRig.Session, rackIds.Length == 0 ? new[] { "SEL-1", "DIN-1" } : rackIds);
            rig.Door.AskUnwritten(ask);
            Assert.NotNull(ask.Unwritten);
            return ask.Unwritten!;
        }

        private static SelectiveEditorViewModel Open(DraftRig rig)
            => rig.Edit(Store.Serialize(SelectivePalletDesignDocument.From(Structure(), RackId, "Selectivo A")), Holguras(), SelectiveLinkedContext.Of(UiSupport.LoadCatalogSafe()));

        /// <summary>Every state of the editor of the panel, and whether it holds work (I-81 §2.9).</summary>
        [Theory]
        [InlineData(PilotFieldState.Clean, false, false)]
        [InlineData(PilotFieldState.Clean, true, true)]
        [InlineData(PilotFieldState.Dirty, false, true)]
        [InlineData(PilotFieldState.Conflict, false, true)]
        [InlineData(PilotFieldState.Applying, false, true)]
        [InlineData(PilotFieldState.Unknown, false, true)]
        [InlineData(PilotFieldState.Error, false, true)]
        [InlineData(PilotFieldState.Undecidable, false, true)]
        [InlineData(PilotFieldState.NotOpen, false, false)]
        public void TheEditorOfThePanelSaysWhetherItHasWork(PilotFieldState state, bool isProtected, bool holds)
        {
            var rig = new DraftRig();
            rig.Pilot.Set(DraftRig.Session, "DIN-1", WorkspacePilotEditPortDouble.View(state, isProtected: isProtected));
            var unwritten = Unwritten(rig);
            Assert.Equal(holds ? new[] { "DIN-1" } : Array.Empty<string>(), unwritten.Keys);
            Assert.Equal(holds, RackCadRenameRules.Drafts(new RackCadRenameAsk(DraftRig.Session, new[] { "DIN-1" }) { Unwritten = unwritten }).ContainsKey("din-1"));
        }

        [Fact]
        public void AnEditorOfTheWindowSaysItOnlyWhenItHasChanges()
        {
            var rig = new DraftRig();
            Assert.Empty(Unwritten(rig));
            var editor = Open(rig);
            Assert.Empty(Unwritten(rig)); // open and without changes: it does not stop anything
            editor.Name = "Otro nombre";
            Assert.True(editor.IsDirty);
            Assert.Equal("Modificado (editor de la ventana)", Unwritten(rig)["SEL-1"]);
        }

        [Fact]
        public void AnEditorThatAutoCadIsWritingHasWork()
        {
            var rig = new DraftRig();
            var editor = Open(rig);
            editor.BeginWriting();
            Assert.Equal((true, false), (editor.IsWriting, editor.IsDirty));
            Assert.Equal(new[] { "SEL-1" }, Unwritten(rig).Keys);
        }

        /// <summary>
        /// The panel keeps its work under the RackId as it is written in the view it was opened from. Here the batch says it another way, and the
        /// register of the panel, as the real one, finds only the exact one.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheWorkOfThePanelIsFoundHoweverItsRackIdIsWritten(bool isUncertain)
        {
            var rig = new DraftRig();
            rig.Pilot.Set(DraftRig.Session, "din-1", WorkspacePilotEditPortDouble.View(PilotFieldState.Dirty));
            var written = new[] { "din-1" };
            rig.Pilot.RisksResponder = _ => isUncertain ? new PilotRiskView(Array.Empty<string>(), written) : new PilotRiskView(written, Array.Empty<string>());
            var unwritten = Unwritten(rig, null, "SEL-1", "DIN-1");
            Assert.Equal(new[] { "DIN-1" }, unwritten.Keys);
            Assert.Equal("Modificado", unwritten["DIN-1"]);
        }

        /// <summary>A text that was typed and not confirmed: the draft is clean, and it would be lost all the same.</summary>
        [Fact]
        public void ATextTypedAndNotConfirmedIsWork()
        {
            var rig = new DraftRig();
            rig.Pilot.Set(DraftRig.Session, "DIN-1", WorkspacePilotEditPortDouble.View(PilotFieldState.Clean));
            Assert.Empty(Unwritten(rig));
            rig.Pilot.RisksResponder = request => new PilotRiskView(request.Origin == DraftRig.Session ? new[] { "DIN-1" } : Array.Empty<string>(), Array.Empty<string>());
            Assert.Equal("Borrador sin escribir", Unwritten(rig)["DIN-1"]);
        }

        [Fact]
        public void NotKnowingWhatIsAtRiskIsNotAPermissionEither()
        {
            foreach (var fails in new[] { true, false })
            {
                var rig = new DraftRig();
                if (fails) rig.Pilot.Throws[WorkspacePilotEditPortDouble.RisksOp] = new InvalidOperationException("sin memoria");
                else rig.Pilot.RisksResponder = _ => WorkspacePilotEditPortDouble.UnknownRisk();
                var unwritten = Unwritten(rig);
                Assert.Equal(new[] { "DIN-1", "SEL-1" }, unwritten.Keys.OrderBy(id => id));
                Assert.All(unwritten.Values, text => Assert.Equal("Estado desconocido", text));
            }
        }

        [Fact]
        public void TheTwoPlacesAreAskedAndNotOnlyTheFirstThatHasTheRack()
        {
            var rig = new DraftRig();
            Open(rig);
            rig.Pilot.Set(DraftRig.Session, "SEL-1", WorkspacePilotEditPortDouble.View(PilotFieldState.Dirty));
            Assert.Equal("Modificado", Unwritten(rig)["SEL-1"]); // the editor of the window is clean, the one of the panel is not
        }

        [Fact]
        public void TheWorkOfTheSameRackInAnotherDrawingDoesNotCount()
        {
            var rig = new DraftRig();
            rig.Pilot.Set(Other, "DIN-1", WorkspacePilotEditPortDouble.View(PilotFieldState.Dirty));
            Assert.Empty(Unwritten(rig));
            Assert.Single(Unwritten(rig, Other)); // and the session asked is the one of the command, not the one the window shows
            Open(rig).Name = "Otro nombre";
            Assert.DoesNotContain("SEL-1", Unwritten(rig, Other).Keys);
        }

        [Fact]
        public void NotKnowingIsNotAPermission()
        {
            var rig = new DraftRig();
            rig.Pilot.Throws[WorkspacePilotEditPortDouble.GetFieldOp] = new InvalidOperationException("sin memoria");
            Assert.Equal(new[] { "DIN-1", "SEL-1" }, Unwritten(rig).Keys.OrderBy(id => id));
        }

        /// <summary>The window fails half way: its answer is none, never the part it had, and then no rack can be renamed.</summary>
        [Fact]
        public void AnAnswerThatFailsIsNoAnswer()
        {
            var ask = new RackCadRenameAsk(DraftRig.Session, new FailsAfterTheFirst());
            Assert.Throws<InvalidOperationException>(() => new DraftRig().Door.AskUnwritten(ask));
            Assert.Null(ask.Unwritten);
        }

        private sealed class FailsAfterTheFirst : IReadOnlyCollection<string>
        {
            public int Count => 2;

            public IEnumerator<string> GetEnumerator()
            {
                yield return "SEL-1";
                throw new InvalidOperationException("a medias");
            }

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        // ------------------------------------------------------------------ after applying

        private static RackCadRenamed Renamed(SessionId session, params (string Id, string Name)[] names)
            => new(session, names.ToDictionary(name => name.Id, name => name.Name, StringComparer.OrdinalIgnoreCase));

        private static string NameOf(DraftRig rig, string rackId) => rig.Window.RackList.Groups.SelectMany(group => group.Items).Single(item => item.RackId == rackId).Name;

        [Fact]
        public void TheListAndTheRackThatIsOpenSayTheNewNamesWithoutReadingTheDrawing()
        {
            var rig = new DraftRig();
            rig.Summary.Responder = call => WorkspaceBrowserSummaryPortDouble.Ready(call.RackId == "SEL-1" ? "Selectivo A" : "DIN 1", "selective", "frontal");
            rig.Window.OpenRack("DIN-1");
            rig.Window.OpenRack("SEL-1");
            Assert.Equal("Selectivo A", rig.Window.Panel.Browser.SurfaceTitle);
            var (lists, summaries) = (rig.Summary.ListCalls, rig.Summary.Received.Count);

            rig.Door.SayRenamed(Renamed(DraftRig.Session, ("sel-1", "VNA 1"), ("DIN-1", "VNA 2")));
            Assert.Equal("VNA 1", NameOf(rig, "SEL-1"));
            Assert.Equal("VNA 2", NameOf(rig, "DIN-1"));
            Assert.Equal("PB 1", NameOf(rig, "PB-1"));
            Assert.Equal("VNA 1", rig.Window.Panel.Browser.SurfaceTitle);
            Assert.Contains(rig.Window.Panel.Browser.Tabs, tab => tab.Title == "VNA 1");
            Assert.Equal(lists, rig.Summary.ListCalls);
            Assert.Equal(summaries, rig.Summary.Received.Count);
        }

        [Fact]
        public void TheListRememberedOfADrawingSaysThemWhenItComesBack()
        {
            var rig = new DraftRig();
            rig.Summary.ListResponder = (_, _) => BrowserRackList.Outdated(); // a drawing is read on its own only once
            rig.Present(8);
            rig.Door.SayRenamed(Renamed(DraftRig.Session, ("SEL-1", "VNA 1")));
            rig.Present(7);
            Assert.Equal("VNA 1", NameOf(rig, "SEL-1"));
        }

        [Fact]
        public void TheNamesOfAnotherDrawingDoNotTouchTheOneThatIsShown()
        {
            var rig = new DraftRig();
            rig.Door.SayRenamed(Renamed(Other, ("SEL-1", "VNA 1")));
            Assert.Equal("Selectivo A", NameOf(rig, "SEL-1"));
        }
    }
}
