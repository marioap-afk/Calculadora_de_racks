using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Mezzanine;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-90 (V10): «Solo las que faltan» of the page «Mezzanine», by its pure rules: the views the drawing has come from the words of the envelopes
    /// (exact), the command leaves out of the views asked the ones the drawing has NOW, and the answer of a write says which views it has after.
    /// </summary>
    public class I90MezzanineDrawnTests
    {
        private static readonly SessionId Session = new SessionId(7);

        private static MezzanineRack Example() => MezzanineTestKit.Example() with { Name = "Norte" };

        private static MezzanineViewKey Plan(int floor) => new MezzanineViewKey(MezzanineViewKind.Plan, floor);

        private static MezzanineViewKey Cut(int cell) => new MezzanineViewKey(MezzanineViewKind.Section, cell);

        private static RackEmbedDocument View(MezzanineRack rack, MezzanineViewKey key) =>
            new RackEmbedStore().Deserialize(MezzanineDesign.PayloadOf(MezzanineDesign.JsonOf(rack), "R1", "Norte", key));

        private static MezzanineWriteRequest Ask(MezzanineRack rack, bool onlyMissing, params MezzanineViewKey[] insert) =>
            new MezzanineWriteRequest(1, Session, rack, "R1", insert) { OnlyMissing = onlyMissing };

        [Fact]
        public void TheReadSaysWhichViewsTheMezzanineHasInTheDrawingEachOnce()
        {
            var rack = Example();
            var read = MezzanineDoorRules.AnswerForOpen(1, "R1", new[] { View(rack, Plan(0)), View(rack, Cut(2)), View(rack, Plan(0)) }, null);
            Assert.True(read.Opens, read.Reason);
            Assert.Equal(new[] { Plan(0), Cut(2) }, read.Drawn.ToArray()); // a copy placed again is one view

            var refused = MezzanineDoorRules.AnswerForOpen(1, "R1", new RackEmbedDocument[0], null);
            Assert.False(refused.Opens);
            Assert.Empty(refused.Drawn);
        }

        [Fact]
        public void OnlyTheMissingOnesLeavesOutTheViewsTheDrawingHasNowAndRefusesWhenNoneIsMissing()
        {
            var rack = Example();
            var views = new[] { View(rack, Plan(0)), View(rack, Plan(1)) };

            // Off: as before, a view that exists is placed again.
            var again = MezzanineDoorRules.PlanUpdate(Ask(rack, false, Plan(0), Plan(2)), views, MezzanineTestKit.Catalog);
            Assert.True(again.CanWrite, again.Reason);
            Assert.Equal(new[] { Plan(0), Plan(2) }, again.Insert.ToArray());

            // On: only the plan of floor 2 is added; the two that exist are redrawn in their place.
            var missing = MezzanineDoorRules.PlanUpdate(Ask(rack, true, Plan(0), Plan(2)), views, MezzanineTestKit.Catalog);
            Assert.True(missing.CanWrite, missing.Reason);
            Assert.Equal(new[] { Plan(2) }, missing.Insert.ToArray());
            Assert.Equal(2, missing.Redrawn);

            // Every view asked is there: nothing is written, not even the redraw (no unexpected result).
            var none = MezzanineDoorRules.PlanUpdate(Ask(rack, true, Plan(0), Plan(1)), views, MezzanineTestKit.Catalog);
            Assert.False(none.CanWrite);
            Assert.Equal(MezzanineDoorRules.AllDrawnText, none.Reason);

            // «Actualizar» asks no view: «Solo las que faltan» changes nothing of it.
            Assert.True(MezzanineDoorRules.PlanUpdate(Ask(rack, true), views, MezzanineTestKit.Catalog).CanWrite);
        }

        [Fact]
        public void TheAnswerOfAWriteSaysWhichViewsTheMezzanineHasAfterIt()
        {
            var rack = Example();
            var update = Ask(MezzanineEditing.RemoveFloor(rack, 2), true, Plan(1), Plan(0));
            var plan = MezzanineDoorRules.PlanUpdate(update, new[] { View(rack, Plan(0)), View(rack, Plan(3)) }, MezzanineTestKit.Catalog);
            Assert.True(plan.CanWrite, plan.Reason);
            var done = MezzanineDoorRules.Done(update, "R1", plan);
            Assert.Equal(new[] { Plan(0), Plan(1) }, done.Drawn.OrderBy(key => key.Number).ToArray()); // the plan of the floor removed was erased

            var fresh = new MezzanineWriteRequest(1, Session, rack, null, new[] { Plan(0), Cut(1) });
            Assert.Equal(new[] { Plan(0), Cut(1) }, MezzanineDoorRules.Done(fresh, "X", MezzanineDoorRules.PlanNew(fresh, "Sur", MezzanineTestKit.Catalog)).Drawn.ToArray());
            Assert.Null(MezzanineDoorRules.Cancelled(fresh).Drawn); // nothing written: not known
        }
    }
}
