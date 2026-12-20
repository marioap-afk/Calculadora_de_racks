using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Renaming;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Application.Workspace.Drafts;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-81, what the review of the finished command found: what was picked stays the rack it was, an order stays where the racks are, and a name
    /// is never taken for another one. Each test is one drawing in which the command did something else.
    /// </summary>
    public class I81ConformityTests
    {
        private static readonly RackNameOptions Options = I81RenameKit.Options("N ");

        private static string Selectivo(I81Drawing drawing, string id, string name, string view = "frontal", int section = 0, bool picked = true, params I81Drawing.Text[] texts)
            => drawing.Add(I81RenameKit.Selective, id, name, view, section, I81RenameKit.Design(I81RenameKit.Selective, name), name + " " + view, picked: picked, texts: texts);

        // ---- what was picked is another thing now (N-14) -----------------------------------------------------------

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ARackWhoseReferenceWasLostIsNotWrittenHoweverManyTimesItIsApproved(bool erased)
        {
            var drawing = new I81Drawing();
            Selectivo(drawing, "a", "R1");
            var front = Selectivo(drawing, "b", "R2");
            var plant = Selectivo(drawing, "b", "R2", "planta", -1, picked: false);
            var other = Selectivo(drawing, "c", "R3", picked: false);
            var approved = drawing.Plan(Options, "a", "b");
            if (erased) drawing.EraseReference(front);
            else drawing.Repoint(front, other);

            var before = drawing.Everything();
            var outcome = drawing.Apply(approved);
            Assert.Equal(RackRenameOutcomeKind.Changed, outcome.Kind);
            Assert.Equal((RackRenameRowState.Error, "Lo que elegiste ya no dibuja este rack. Quítalo, o vuelve a seleccionar los racks."), (outcome.Plan.Rows[1].State, outcome.Plan.Rows[1].Message));
            Assert.False(outcome.Plan.CanApply);
            Assert.Throws<InvalidOperationException>(() => drawing.Apply(outcome.Plan)); // approving it again does not write it
            Assert.Equal(before, drawing.Everything());

            // Without it the others are renamed, and neither that rack nor the one the reference draws now is touched.
            var without = drawing.Plan(outcome.Plan.Request with { Entries = outcome.Plan.Request.Entries.Select(entry => entry with { IsIncluded = entry.RackId == "a" }).ToList() });
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(without).Kind);
            Assert.Equal(new[] { "N 1", "R2", "R3" }, new[] { "a", "b", "c" }.Select(id => drawing.Names()[id]));
            Assert.Equal("R2", drawing.EmbedOf(plant).Name);
        }

        [Fact]
        public void ARackThatKeepsOneOfItsReferencesIsStillTheOnePicked()
        {
            var drawing = new I81Drawing();
            var front = Selectivo(drawing, "a", "R1");
            Selectivo(drawing, "a", "R1", "planta", -1);
            var approved = drawing.Plan(Options, "a");
            drawing.EraseReference(front);
            var outcome = drawing.Apply(approved);
            Assert.Equal((RackRenameOutcomeKind.Changed, true), (outcome.Kind, outcome.Plan.CanApply));
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(outcome.Plan).Kind);
            Assert.Equal("N 1", drawing.Names()["a"]);
        }

        [Fact]
        public void AReferenceThatDrawsAnotherRackCountsForItWhenItIsPickedAgain()
        {
            RackRenamePicked One(string rackId, double x) => new RackRenamePicked("ref", RackRenamePickedKind.Rack, rackId, X: I81RenameKit.At(x));
            RackRenameSelection Click(RackRenamePicked one, int turn)
            {
                var turns = new RackRenameTurns(turn);
                turns.Added(new[] { one.ReferenceKey }, isClick: true);
                return RackRenameSelection.Of(new[] { one }, turns);
            }

            var first = Click(One("a", 1), 1);
            var lost = first.Now(new[] { One("b", 2) });
            Assert.Equal((true, false), (lost.IsLost("A"), lost.IsLost("b")));
            Assert.Equal(new[] { "a" }, lost.RackIds); // it is not taken out in silence

            var again = lost.With(Click(One("b", 2), lost.NextTurn));
            Assert.Equal(new[] { "a", "b" }, again.RackIds);
            Assert.Equal((true, false), (again.IsLost("a"), again.IsLost("b")));
            Assert.Equal(new[] { "ref" }, again.ReferenceKeys);
            Assert.Equal(new[] { I81RenameKit.At(5) }, again.Now(new[] { One("b", 5) }).Picks.Where(pick => pick.RackId == "b").Select(pick => pick.X));
            Assert.Equal(first.Picks, first.With(Click(One("a", 9), 2)).Picks); // the same one, picked twice, counts once
        }

        /// <summary>The preview is read with all that was picked, also the lines and the blocks of others; applying looks only at the racks.</summary>
        [Fact]
        public void WhatWasPickedWithTheRacksAndIsNotOneDoesNotMakeItAnotherPlan()
        {
            var drawing = new I81Drawing();
            Selectivo(drawing, "a", "R1");
            var request = drawing.Request(Options, RackRenameOrder.Clicks, "a");
            var snapshot = drawing.Read(new[] { "a" });
            var withMore = snapshot with { Selected = snapshot.Selected.Append(new RackRenamePicked("linea", RackRenamePickedKind.NotARack)).ToList() };
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(RackRenamePlan.Of(I81RenameKit.Read(withMore, new[] { "a" }), request)).Kind);
        }

        // ---- the racks moved (N-5 and N-14) ------------------------------------------------------------------------

        [Fact]
        public void RacksThatChangedOfPlaceAreNotNamedInTheOldOrder()
        {
            var drawing = new I81Drawing();
            var a = Selectivo(drawing, "a", "R1");
            var b = Selectivo(drawing, "b", "R2");
            var approved = drawing.Plan(drawing.Request(Options, RackRenameOrder.LeftToRight, "a", "b"));
            Assert.Equal(new[] { "a", "b" }, approved.Rows.Select(row => row.RackId));

            drawing.Places[a] = (500, 0);
            var outcome = drawing.Apply(approved);
            Assert.Equal((RackRenameOutcomeKind.Changed, 0), (outcome.Kind, drawing.Writes));
            Assert.Equal(new[] { "b", "a" }, outcome.Plan.Rows.Select(row => row.RackId));
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(outcome.Plan).Kind);
            Assert.Equal(new[] { "N 2", "N 1" }, new[] { drawing.EmbedOf(a).Name, drawing.EmbedOf(b).Name });
        }

        [Fact]
        public void AMoveThatLeavesTheOrderAsItWasOrAnOrderByHandIsTheSamePlan()
        {
            foreach (var order in new[] { RackRenameOrder.LeftToRight, RackRenameOrder.Manual, RackRenameOrder.Clicks })
            {
                var drawing = new I81Drawing();
                var a = Selectivo(drawing, "a", "R1");
                Selectivo(drawing, "b", "R2");
                var approved = drawing.Plan(drawing.Request(Options, order, "a", "b"));
                drawing.Places[a] = (order == RackRenameOrder.LeftToRight ? 50 : 500, 0);
                Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(approved).Kind);
            }
        }

        /// <summary>The view of a rack taken out decides how the others are put in order, so what it changes has to be approved again.</summary>
        [Fact]
        public void AnOrderThatCannotUseTheSameViewAnyMoreIsApprovedAgain()
        {
            var drawing = new I81Drawing();
            string Design(string name) => I81RenameKit.Design(I81RenameKit.Selective, name, label: false); // without a label there is nothing else to say
            drawing.Add(I81RenameKit.Selective, "a", "R1", "planta", -1, Design("R1"));
            var other = drawing.Add(I81RenameKit.Selective, "b", "R2", "planta", -1, Design("R2"));
            var request = drawing.Request(Options, RackRenameOrder.LeftToRight, "a", "b");
            request = request with { Entries = request.Entries.Select(entry => entry with { IsIncluded = entry.RackId == "a" }).ToList() };
            var approved = drawing.Plan(request);
            Assert.Empty(approved.Notices);

            drawing.Change(other, view => view with { Payload = new RackEmbedStore().Serialize(I81RenameKit.Embed(I81RenameKit.Selective, "b", "R2", "frontal", 0, Design("R2"))) });
            var outcome = drawing.Apply(approved);
            Assert.Equal((RackRenameOutcomeKind.Changed, 0), (outcome.Kind, drawing.Writes));
            Assert.Equal(RackRenameOrdering.Order(outcome.Plan.Request.Selection.Picks, RackRenameOrder.LeftToRight).Notice, Assert.Single(outcome.Plan.Notices));
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(outcome.Plan).Kind);

            // By hand nothing is put in order, and there is nothing to say.
            Assert.Empty(drawing.Plan(outcome.Plan.Request with { Order = RackRenameOrder.Manual }).Notices);
        }

        /// <summary>A click keeps its turn while its reference does not count: what is picked next goes behind it, also when it counts again.</summary>
        [Fact]
        public void WhatIsPickedLaterNeverSharesATurnWithWhatWasLost()
        {
            RackRenamePicked One(string reference, string rackId, double x) => new RackRenamePicked(reference, RackRenamePickedKind.Rack, rackId, X: I81RenameKit.At(x));
            var turns = new RackRenameTurns(1);
            foreach (var reference in new[] { "a1", "a2" }) turns.Added(new[] { reference }, isClick: true);
            var picked = RackRenameSelection.Of(new[] { One("a1", "a", 500), One("a2", "a", 600) }, turns);

            var without = picked.Now(new[] { One("a1", "a", 500), One("a2", "z", 600) }); // the second click draws another rack now
            Assert.Equal((1, 3), (without.Picks.Count, without.NextTurn));
            var later = new RackRenameTurns(without.NextTurn);
            later.Added(new[] { "b" }, isClick: true);
            var back = without.With(RackRenameSelection.Of(new[] { One("b", "b", 0) }, later)).Now(new[] { One("a2", "a", 600), One("b", "b", 0) });
            Assert.Equal(new[] { 2, 3 }, back.Picks.Select(pick => pick.Turn));
            Assert.Equal(new[] { "a", "b" }, RackRenameOrdering.Order(back.Picks, RackRenameOrder.Clicks).RackIds); // and not «b», which is at the left
        }

        // ---- every system is read with its variables (N-4, N-8 and N-14) -------------------------------------------

        [Theory]
        [InlineData(I81RenameKit.Cama)]
        [InlineData(I81RenameKit.Cabecera)]
        public void AVariableThatGivesNoValueStopsAlsoTheLooseSystems(string kind)
        {
            string design;
            if (kind == I81RenameKit.Cama)
            {
                var bed = CamaLinkedPropertyTests.Bed();
                bed.ValueLinks[CamaLinkedProperties.Length.Value] = CamaLinkedPropertyTests.LinkTextOf(CamaLinkedProperties.Length);
                design = new FlowBedConfigurationStore().Serialize(bed);
            }
            else
            {
                var cabecera = CabeceraLinkedPropertyTests.Formed();
                cabecera.ValueLinks[CabeceraLinkedProperties.Height.Value] = CabeceraLinkedPropertyTests.LinkTextOf(CabeceraLinkedProperties.Height);
                design = new RackProjectStore().Serialize(RackProject.ForSelective(cabecera));
            }

            var drawing = new I81Drawing { Variables = ProjectVariablesReadResult.Readable(G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(G9ContractTestSupport.IdA, "V", 120.0))) };
            drawing.Add(kind, "a", "R", kind == I81RenameKit.Cama ? null : "planta", -1, design);
            var approved = drawing.Plan(Options, "a");
            Assert.True(approved.CanApply, string.Join(" ", approved.Rows.Select(row => row.Message)));

            drawing.Variables = ProjectVariablesReadResult.Absent();
            var broken = drawing.Plan(Options, "a");
            Assert.Equal(RackRenameRowState.Error, broken.Rows[0].State);
            Assert.Contains("no se puede leer", broken.Rows[0].Message);
            Assert.Equal((RackRenameOutcomeKind.Changed, 0), (drawing.Apply(approved).Kind, drawing.Writes)); // and when it breaks after approving
        }

        // ---- a RackId is what it says (N-7) ------------------------------------------------------------------------

        [Fact]
        public void ARackIdWithAnOuterSpaceIsAnotherRack()
        {
            var drawing = new I81Drawing();
            var one = Selectivo(drawing, "ABC", "R");
            var spaced = Selectivo(drawing, "ABC ", "R", "planta", -1, picked: false);
            var plan = drawing.Plan(Options, "abc");
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(plan).Kind);
            Assert.Equal(("N 1", "R"), (drawing.EmbedOf(one).Name, drawing.EmbedOf(spaced).Name));
        }

        [Fact]
        public void TheWindowIsAskedForEveryWayTheRackIdIsWritten()
        {
            var drawing = new I81Drawing();
            Selectivo(drawing, "ABC", "R");
            Selectivo(drawing, "abc", "R", "planta", -1, picked: false);
            IReadOnlyCollection<string> asked = null;
            var outcome = drawing.Apply(drawing.Plan(Options, "ABC"), rackIds =>
            {
                asked = rackIds;
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["abc"] = "Tiene cambios sin escribir." };
            });
            Assert.Equal(new[] { "ABC", "abc" }, asked);
            Assert.Equal((RackRenameOutcomeKind.Changed, RackRenameRowState.Error), (outcome.Kind, outcome.Plan.Rows[0].State));
        }

        /// <summary>
        /// The panel keeps its work under the RackId as it was written when it was opened and looks for it minding the case. The window is asked also that
        /// way, whatever the state of the work: one in conflict may have no change of its own, and then nothing says it is at risk.
        /// </summary>
        [Fact]
        public void TheWindowIsAskedForTheWorkOfTheRackAsThePanelKeepsIt()
        {
            var rig = new WorkspaceHostRig().WithDocument(100);
            rig.Host.OpenPanel();
            var session = rig.ActiveSession;
            Assert.Empty(rig.Host.DraftRackIdsOf(session));
            var draft = DraftKit.Born(rig.Host.OpenDrafts, session, "ABC");
            DraftKit.Born(rig.Host.OpenDrafts, session, "otro");
            draft.ConfirmBase(DraftKit.Base(DraftKit.Mutable("D9")));
            Assert.Equal((DraftStatus.Conflict, false), (draft.Status, draft.IsDirty));

            var ask = new RackCadRenameAsk(session, new[] { "abc", "x" }, rig.Host.DraftRackIdsOf(session));
            Assert.Equal(new[] { "abc", "x", "ABC" }, ask.RackIds);
            Assert.Empty(rig.Host.DraftRackIdsOf(new SessionId(99)));
            Assert.Equal(new[] { "ABC" }, new RackCadRenameAsk(session, new[] { "ABC" }, rig.Host.DraftRackIdsOf(session)).RackIds);
        }

        // ---- the copy of the name inside (N-10 and N-17) -----------------------------------------------------------

        /// <summary>One view says the name and another one says none: the design inside, the same in both, does not hide it.</summary>
        [Fact]
        public void ViewsOfWhichOnlyOneSaysTheNameAreSaidToDiffer()
        {
            var drawing = new I81Drawing();
            var design = I81RenameKit.Design(I81RenameKit.Selective, "R");
            var blank = drawing.Add(I81RenameKit.Selective, "a", string.Empty, "frontal", 0, design, "uno");
            drawing.Add(I81RenameKit.Selective, "a", "R", "planta", -1, design, "dos", picked: false);
            var plan = drawing.Plan(Options, "a");
            Assert.Equal("R", plan.Rows[0].CurrentName);
            Assert.Contains("Las vistas de un rack tienen nombres distintos entre sí. Al aplicar, todas quedan con el nuevo.", plan.Notices);
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(plan).Kind);
            Assert.Equal("N 1", drawing.EmbedOf(blank).Name);
            Assert.DoesNotContain(drawing.Plan(I81RenameKit.Options("M "), "a").Notices, notice => notice.Contains("distintos"));
        }

        /// <summary>The name changes and what is drawn does not: the text is not written, and the screen is not drawn again (A-2).</summary>
        [Fact]
        public void ALabelThatAlreadySaysItIsNotDrawnAgain()
        {
            var drawing = new I81Drawing();
            var key = drawing.Add(I81RenameKit.Selective, "a", "R 1", "frontal", 0, block: "R 1", texts: drawing.Label("R 1", 9.0));
            drawing.InsideAnotherBlock = key;
            var outcome = drawing.Apply(drawing.Plan(I81RenameKit.Options(" R "), "a"));
            Assert.Equal((RackRenameOutcomeKind.Written, false, 0, 1), (outcome.Kind, outcome.NeedsRegen, drawing.Refreshed, drawing.Writes));
            Assert.Equal((" R 1", "R 1"), (drawing.EmbedOf(key).Name, drawing.Of(key).Texts[0].Value));

            outcome = drawing.Apply(drawing.Plan(I81RenameKit.Options("S "), "a"));
            Assert.Equal((true, 1, "S 1"), (outcome.NeedsRegen, drawing.Refreshed, drawing.Of(key).Texts[0].Value));
        }

        /// <summary>It is not written, and it is part of what was approved all the same: it is read back like any other.</summary>
        [Fact]
        public void ALabelThatIsNotDrawnAgainIsReadBackToo()
        {
            var drawing = new I81Drawing();
            var key = Selectivo(drawing, "a", "R 1", texts: drawing.Label("R 1", 9.0));
            var before = drawing.Everything();
            drawing.WithEachEnvelope = written => drawing.Change(written, view => view with { Texts = view.Texts.Select(text => text with { Value = "otro" }).ToList() });
            Assert.Contains("no quedó como se pidió", Assert.Throws<RackRenameException>(() => drawing.Apply(drawing.Plan(I81RenameKit.Options(" R "), "a"))).Message);
            Assert.Equal((before, 0), (drawing.Everything(), drawing.Commits));
            Assert.Equal("R 1", drawing.Of(key).Texts[0].Value);
        }


        [Theory]
        [InlineData("")]
        [InlineData("\"Name\":null,")]
        public void ARackWhoseCopyOfTheNameIsMissingIsNotUnchanged(string member)
        {
            var drawing = new I81Drawing();
            var design = I81RenameKit.Design(I81RenameKit.Selective, "N 1");
            Assert.Contains("\"Name\":\"N 1\",", design);
            var key = drawing.Add(I81RenameKit.Selective, "a", "N 1", design: design.Replace("\"Name\":\"N 1\",", member));
            var plan = drawing.Plan(Options, "a");
            Assert.Equal((1, 0), (plan.ChangeCount, plan.UnchangedCount));
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(plan).Kind);
            Assert.Equal("N 1", new SelectivePalletDesignStore().Deserialize(drawing.EmbedOf(key).Design).Name);
            Assert.Equal((0, 1), (drawing.Plan(Options, "a").ChangeCount, drawing.Plan(Options, "a").UnchangedCount));
        }

        [Fact]
        public void ASystemThatKeepsNoCopyIsUnchangedWithItsNameInTheEnvelope()
        {
            foreach (var kind in new[] { I81RenameKit.Dynamic, I81RenameKit.PushBack, I81RenameKit.Cama })
            {
                var drawing = new I81Drawing();
                drawing.Add(kind, "a", "N 1", kind == I81RenameKit.Cama ? null : "planta");
                Assert.Equal((kind, 1), (kind, drawing.Plan(Options, "a").UnchangedCount));
            }
        }

        // ---- the label is the one of the name of the envelope (N-11) -----------------------------------------------

        [Fact]
        public void ANoteWithTheFormerNameOfTheCopyInsideIsOfTheUser()
        {
            var drawing = new I81Drawing();
            var design = I81RenameKit.Design(I81RenameKit.Selective, "R2");
            var key = drawing.Add(I81RenameKit.Selective, "a", "R1", design: design, texts: drawing.Label("R2", 9.0));
            var plan = drawing.Plan(Options, "a");
            Assert.Contains(plan.Notices, notice => notice.Contains("etiqueta"));
            drawing.Apply(plan);
            Assert.Equal("R2", drawing.Of(key).Texts[0].Value);

            // An envelope without a name is drawn with the one inside: that one is its label.
            var old = new I81Drawing();
            var without = old.Add(I81RenameKit.Selective, "a", " ", design: design, block: "R2", texts: old.Label("R2", 9.0));
            old.Apply(old.Plan(Options, "a"));
            Assert.Equal("N 1", old.Of(without).Texts[0].Value);
        }

        // ---- the names of the blocks (N-12) ------------------------------------------------------------------------

        [Theory]
        [ClassData(typeof(I81Kinds))]
        public void TheOuterSpacesOfTheNameAreNotInTheNameOfTheBlock(string kind)
        {
            var drawing = new I81Drawing();
            var view = kind == I81RenameKit.Cama ? null : "planta";
            var key = drawing.Add(kind, "a", "R", view, -1, block: "viejo");
            drawing.Apply(drawing.Plan(I81RenameKit.Options(" N ") with { Suffix = " " }, "a"));
            Assert.Equal(" N 1 ", drawing.EmbedOf(key).Name);
            Assert.Equal(view == null ? "N 1" : "N 1 - planta", drawing.Of(key).BlockName);
        }

        [Fact]
        public void ABlockThatOnlyWouldChangeItsCaseKeepsItsNameAndItIsSaid()
        {
            var drawing = new I81Drawing();
            var key = drawing.Add(I81RenameKit.Selective, "a", "sel 1", block: "sel 1");
            var plan = drawing.Plan(I81RenameKit.Options("SEL "), "a");
            Assert.Contains(plan.Notices, notice => notice.Contains("«sel 1» conserva") && notice.Contains("solo cambia mayúsculas"));
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(plan).Kind);
            Assert.Equal(("SEL 1", "sel 1"), (drawing.EmbedOf(key).Name, drawing.Of(key).BlockName));

            var exact = new I81Drawing();
            exact.Add(I81RenameKit.Selective, "a", "otro", block: "SEL 1");
            Assert.DoesNotContain(exact.Plan(I81RenameKit.Options("SEL "), "a").Notices, notice => notice.Contains("conserva"));
        }

        // ---- an entry with something else (N-8) --------------------------------------------------------------------

        [Fact]
        public void AnEntryWithOtherValuesStopsItsRackAndNotTheOthers()
        {
            var drawing = new I81Drawing();
            var key = Selectivo(drawing, "a", "R1");
            Selectivo(drawing, "b", "R2");
            drawing.Change(key, view => view with { HoldsOtherData = true });
            var plan = drawing.Plan(Options, "a", "b");
            Assert.Contains("se perderían", plan.Rows[0].Message);
            Assert.Equal((RackRenameRowState.Error, RackRenameRowState.Renamed), (plan.Rows[0].State, plan.Rows[1].State));
            Assert.False(plan.CanApply);
            Assert.True(drawing.Plan(Options, "b").CanApply);
        }

        [Fact]
        public void TheReasonOfADesignThatIsNotOneIsForTheUserAndNotForALog()
        {
            foreach (var kind in I81RenameKit.Kinds)
            {
                var drawing = new I81Drawing();
                drawing.AddRaw(new RackEmbedStore().Serialize(new RackEmbedDocument { Kind = kind, Id = "a", Name = "R", View = "planta", Design = "no es un diseño" }), "R");
                Assert.DoesNotContain("invalid", drawing.Plan(Options, "a").Rows[0].Message);
                Assert.DoesNotContain("LineNumber", drawing.Plan(Options, "a").Rows[0].Message);
            }
        }
    }
}
