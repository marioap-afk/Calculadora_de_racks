using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Renaming;
using RackCad.Application.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-81 N-5 and N-6: the order of a selection. A point here is already the centre of the geometry, and the UCS is the drawing's own unless the
    /// test says another; that AutoCAD gives that point and that UCS, and the clicks as they are made, is proved in the technical smoke.
    /// </summary>
    public class I81OrderingTests
    {
        private const DimensionViewKind Planta = DimensionViewKind.Planta;
        private const DimensionViewKind Frontal = DimensionViewKind.Frontal;
        private const DimensionViewKind Lateral = DimensionViewKind.Lateral;
        private const double Tolerance = RackRenameOrdering.Tolerance;

        private static RackRenamePick At(string id, double x, double y, int turn = 1, bool click = false, DimensionViewKind view = Planta, long created = 0)
            => new RackRenamePick(id, view, RackRenameOrdering.Along((x, y, 0), (1, 0, 0)), RackRenameOrdering.Along((x, y, 0), (0, 1, 0)), turn, click, created);

        /// <summary>The same in a UCS whose X goes that way.</summary>
        private static RackRenamePick In((double X, double Y) axis, string id, double x, double y)
            => new RackRenamePick(
                id, Planta, RackRenameOrdering.Along((x, y, 0), (axis.X, axis.Y, 0)), RackRenameOrdering.Along((x, y, 0), (-axis.Y, axis.X, 0)), Turn: 1, IsClick: false, Created: 0);

        private static string Order(RackRenameOrder order, params RackRenamePick[] picks)
        {
            var ordered = RackRenameOrdering.Order(picks, order).RackIds;
            Assert.Equal(ordered, RackRenameOrdering.Order(picks.Reverse().ToList(), order).RackIds); // never by how AutoCAD lists it
            return string.Join(" ", ordered);
        }

        [Theory]
        [InlineData(RackRenameOrder.LeftToRight, "a b c d")]
        [InlineData(RackRenameOrder.RightToLeft, "c d a b")]
        [InlineData(RackRenameOrder.TopToBottom, "a c b d")]
        [InlineData(RackRenameOrder.BottomToTop, "b d a c")]
        public void TheFourDirectionsBreakTheirTiesDownwardsAndToTheRight(RackRenameOrder order, string expected)
            => Assert.Equal(expected, Order(order, At("d", 100, 0), At("c", 100, 50), At("b", 0, 0), At("a", 0, 50)));

        [Fact]
        public void ARowIsWhatHasNoJumpInsideAndNotWhatIsNearItsFirst()
        {
            // 0, 0.009 and 0.018 are one column: compared by pairs, the first and the last would not be and the order would depend on who asks.
            Assert.Equal("top middle bottom", Order(RackRenameOrder.LeftToRight, At("bottom", 0.0, 0), At("middle", 0.009, 10), At("top", 0.018, 20)));
            Assert.Equal("bottom top", Order(RackRenameOrder.LeftToRight, At("bottom", 0.0, 0), At("top", 0.02, 20)));
            Assert.Equal("bottom top", Order(RackRenameOrder.LeftToRight, At("bottom", 0.0, 0), At("top", Tolerance, 20)));
        }

        /// <summary>A box that was moved or turned comes back with some noise in its last bits: it neither makes a row nor breaks one.</summary>
        [Theory]
        [InlineData(0.0)]
        [InlineData(100.0)]
        [InlineData(-12345.6)]
        public void TheNoiseOfAMeasureDecidesNothing(double at)
        {
            var largest = System.Math.Max(System.Math.Abs(at), System.Math.Abs(at + Tolerance)); // of the values that are compared
            var bit = System.Math.BitIncrement(largest) - largest;
            foreach (var noise in new[] { -4 * bit, -bit, 0.0, bit, 4 * bit })
            {
                Assert.Equal("bottom top", Order(RackRenameOrder.LeftToRight, At("bottom", at, 0), At("top", at + Tolerance + noise, 20)));
                Assert.Equal("top bottom", Order(RackRenameOrder.LeftToRight, At("bottom", at, 0), At("top", at + 0.009 + noise, 20)));

                // A real jump is not noise, however near it is of the tolerance.
                Assert.Equal("top bottom", Order(RackRenameOrder.LeftToRight, At("bottom", at, 0), At("top", at + 0.0099996 + noise, 20)));
                Assert.Equal("bottom top", Order(RackRenameOrder.LeftToRight, At("bottom", at, 0), At("top", at + 0.0100004 + noise, 20)));

                // The same with the two references of one rack: they are in one column, so the one above counts, and it is over the other rack.
                Assert.Equal("a b", Order(RackRenameOrder.LeftToRight, At("a", at, 0), At("a", at + noise, 50), At("b", at, 25)));
            }
        }

        /// <summary>Two racks one over the other, 50 units away, in a UCS turned a little: they are 0.0099999998 away along it, less than the tolerance.</summary>
        [Fact]
        public void ATurnedUcsGivesJumpsThatAreReallyShorterThanTheTolerance()
        {
            var length = System.Math.Sqrt(5000.0 * 5000.0 + 1.0);
            var axis = (5000.0 / length, 1.0 / length);
            Assert.Equal("top bottom", Order(RackRenameOrder.LeftToRight, In(axis, "bottom", 0, 0), In(axis, "top", 0, 50)));
            Assert.Equal("bottom top", Order(RackRenameOrder.LeftToRight, In(axis, "bottom", 0, 0), In(axis, "top", 0, 50.001)));
            foreach (var far in new[] { 200000.0, 1e6, 1e9 }) // and a third one, however far, changes nothing between those two
                Assert.Equal("top bottom far", Order(RackRenameOrder.LeftToRight, In(axis, "bottom", 0, 0), In(axis, "top", 0, 50), In(axis, "far", far, 0)));
        }

        /// <summary>
        /// Two racks that are the tolerance apart are in two columns wherever they are, though 50.01 - 50 is less than 0.01 in binary. Where the UCS has
        /// its origin is not even asked, and turned a quarter its axes come with a 6E-17 that is nothing.
        /// </summary>
        [Theory]
        [InlineData(0, 0, 20)]
        [InlineData(50, 0, 20)]
        [InlineData(1000, 0, 5000)]
        [InlineData(-123456.7, 98765.4, 5000)]
        [InlineData(300000, 300000, 5000)]
        public void AJumpOfTheToleranceIsAJumpWhereverTheRacksAreAndHoweverTheUcsIsTurned(double x, double y, double up)
        {
            foreach (var quarter in new[] { 0, 1, 2, 3 })
            {
                var axis = (X: System.Math.Cos(quarter * System.Math.PI / 2), Y: System.Math.Sin(quarter * System.Math.PI / 2));
                RackRenamePick Turned(string id, double along, double over) // the same two racks, seen from that UCS
                {
                    var (right, above) = (System.Math.Round(axis.X), System.Math.Round(axis.Y));
                    return In(axis, id, (x + along) * System.Math.Abs(right) + (x + over) * System.Math.Abs(above), (y + over) * System.Math.Abs(right) + (y + along) * System.Math.Abs(above));
                }

                var (first, second) = quarter < 2 ? (0.0, Tolerance) : (Tolerance, 0.0);
                var over = quarter == 0 || quarter == 3 ? up : -up; // the second one is always above, so one column would put it first
                Assert.Equal("a b", Order(RackRenameOrder.LeftToRight, Turned("a", first, 0), Turned("b", second, over)));
                Assert.Equal("b a", Order(RackRenameOrder.LeftToRight, Turned("a", first / 2, 0), Turned("b", second / 2, over)));
            }
        }

        /// <summary>
        /// The same with the UCS turned any other way: each of these is exactly 0.01 along it, 5 * -119.95 + 12 * 49.99 over 13 for one, and further up
        /// than the first. What the numbers lose is in the jump, not in each place, so neither the turn nor where they are decides.
        /// </summary>
        [Theory]
        [InlineData(3, 4, 5, -799.994, 600.008)]
        [InlineData(5, 12, 13, -119.95, 49.99)]
        [InlineData(5, 12, 13, -11999.95, 4999.99)]
        [InlineData(5, 12, 13, -119999.95, 49999.99)]
        public void AJumpOfTheToleranceIsAJumpAlsoInAnObliqueUcs(double right, double up, double length, double x, double y)
        {
            foreach (var (atX, atY) in new[] { (0.0, 0.0), (1000.0, -2000.0), (-54321.25, 98765.5) })
            {
                var axis = (right / length, up / length);
                Assert.Equal("a b", Order(RackRenameOrder.LeftToRight, In(axis, "a", atX, atY), In(axis, "b", atX + x, atY + y)));
                Assert.Equal("a b far", Order(RackRenameOrder.LeftToRight, In(axis, "a", atX, atY), In(axis, "b", atX + x, atY + y), In(axis, "far", 1e9, 1e9)));
                Assert.Equal("b a", Order(RackRenameOrder.LeftToRight, In(axis, "a", atX, atY), In(axis, "b", atX + x - 0.0001, atY + y)));
            }
        }

        /// <summary>
        /// Far from the origin a drawing does not keep two racks 0.01 apart: at ten million it has them at 0.0099999998, so they are in one column (A-3).
        /// Both of these pairs are stored at that same distance, however the numbers are written.
        /// </summary>
        [Theory]
        [InlineData(10000000.0, 10000000.01)]
        [InlineData(10000000.1, 10000000.11)]
        [InlineData(-10000000.11, -10000000.1)]
        public void AJumpIsTheOneTheDrawingKeeps(double first, double second)
        {
            Assert.Equal(0.0099999998, System.Math.Round(second - first, 10));
            Assert.Equal("b a", Order(RackRenameOrder.LeftToRight, At("a", first, 0), At("b", second, 5000)));
            Assert.Equal("a b", Order(RackRenameOrder.LeftToRight, At("a", first, 0), At("b", second + 0.0001, 5000)));
        }

        /// <summary>
        /// The jump of the first pair is 0.00999999995000518 along an axis of 10000 to 1, and that of the second is 0.01 with one of them five hundred
        /// million units up: both are 0.01 with ten decimals (A-3), and losing the eighteenth of one part of the axis would make them less.
        /// </summary>
        [Theory]
        [InlineData(10000, 1, 100, 0, 95.01, 50000)]
        [InlineData(1000000, 3, 0, 0, -1499.99, 500000000)]
        public void NothingIsLostInThePartsOfTheAxis(double right, double up, double x, double y, double otherX, double otherY)
        {
            var length = System.Math.Sqrt(right * right + up * up);
            var axis = (right / length, up / length);
            Assert.Equal("a b", Order(RackRenameOrder.LeftToRight, In(axis, "a", x, y), In(axis, "b", otherX, otherY)));
            Assert.Equal("b a", Order(RackRenameOrder.LeftToRight, In(axis, "a", x, y), In(axis, "b", otherX - 0.0001, otherY)));
        }

        /// <summary>It is the jump that has ten decimals, not each place: these two are 0.00999999992 apart, and 0.01 if each one is rounded first.</summary>
        [Fact]
        public void ThePlacesKeepAllTheirDecimals()
            => Assert.Equal("b a", Order(RackRenameOrder.LeftToRight, At("a", 0.00000000004, 0), At("b", 0.00999999996, 5000)));

        /// <summary>
        /// Twenty million units away, in a UCS of 3, 4 and 5: the first pair is 0.010000000149 apart along it and the second 0.0099999994. Added up as
        /// ordinary numbers they would be 0.0099999998 and 0.0100000016, the other way round.
        /// </summary>
        [Theory]
        [InlineData(20000000, -8250000, 19999240.25, -8249430.175, "a b")]
        [InlineData(250000, -22250000, 249202.25, -22249401.675, "b a")]
        public void TheSumLosesNothingEither(double x, double y, double otherX, double otherY, string expected)
            => Assert.Equal(expected, Order(RackRenameOrder.LeftToRight, In((0.6, 0.8), "a", x, y), In((0.6, 0.8), "b", otherX, otherY)));

        /// <summary>However far all of it is moved, what the drawing still keeps apart stays apart.</summary>
        [Theory]
        [InlineData(0)]
        [InlineData(1e15)]
        [InlineData(-1e18)]
        [InlineData(1e300)]
        public void NoPlaceIsTooFar(double far)
        {
            var step = System.Math.Max(5000, 4 * (System.Math.BitIncrement(System.Math.Abs(far)) - System.Math.Abs(far)));
            Assert.Equal("a b", Order(RackRenameOrder.LeftToRight, At("a", far, 0), At("b", far + step, 5000)));
            Assert.Equal("b a", Order(RackRenameOrder.RightToLeft, At("a", far, 5000), At("b", far + step, 0)));
        }

        /// <summary>The two references of one rack are in one column with less than the tolerance between them, so the one above is its place.</summary>
        [Fact]
        public void ThePlaceOfARackAlsoGoesByTheTolerance()
            => Assert.Equal("a b", Order(RackRenameOrder.LeftToRight, At("a", 0, 0), At("a", 0.009, 50), At("b", 0.005, 25)));

        /// <summary>The centre of a wide rack is off by the bits of its sides, not by its own.</summary>
        [Fact]
        public void TheCentreOfAWideRackNearTheOriginIsWhereItIs()
        {
            var centre = (-4999.98 + 5000.0) / 2;
            Assert.NotEqual(0.01, centre);
            Assert.Equal("a b", Order(RackRenameOrder.LeftToRight, At("a", 0, 0), At("b", centre, 20)));
        }

        /// <summary>Two racks in the same column are the same jump away from a third one, however far up they are: whoever was listed last says nothing.</summary>
        [Theory]
        [InlineData(0.0099996, 50, 1e9)]
        [InlineData(0.0099999998, 5000, 1e6)]
        public void TheOtherCoordinateDoesNotChangeAJump(double jump, double middle, double far)
        {
            Assert.Equal("c b a", Order(RackRenameOrder.LeftToRight, At("a", 0, 0), At("b", jump, middle), At("c", 0, far)));
            Assert.Equal("c b a", Order(RackRenameOrder.LeftToRight, At("a", 0, 0), At("c", 0, far), At("b", jump, middle)));
            Assert.Equal("a b c", Order(RackRenameOrder.BottomToTop, At("a", 0, 0), At("b", middle, jump), At("c", far, 0)));
            Assert.Equal("a b c", Order(RackRenameOrder.BottomToTop, At("a", 0, 0), At("c", far, 0), At("b", middle, jump)));
        }

        [Fact]
        public void WhatIsInTheSamePlaceGoesByItsTurnAndThenByItsAge()
        {
            Assert.Equal("second first", Order(RackRenameOrder.LeftToRight, At("first", 0, 0, turn: 2), At("second", 0, 0, turn: 1)));
            Assert.Equal("old new", Order(RackRenameOrder.LeftToRight, At("new", 0, 0, created: 9), At("old", 0, 0, created: 4)));
            Assert.Equal("old new", Order(RackRenameOrder.LeftToRight, At("new", 0.009, 0, created: 9), At("old", 0.0, 0.009, created: 4)));
        }

        [Fact]
        public void EveryRackIsPlacedByTheSameClassOfView()
        {
            // Both have a plan: their fronts, drawn somewhere else, do not count.
            Assert.Equal("a b", Order(RackRenameOrder.LeftToRight, At("a", 0, 0), At("a", 900, 0, view: Frontal), At("b", 50, 0), At("b", -900, 0, view: Frontal)));
            // One has no plan, and both have a front.
            Assert.Equal("b a", Order(RackRenameOrder.LeftToRight, At("a", 0, 0), At("a", 900, 0, view: Frontal), At("b", 500, 0, view: Frontal)));
            Assert.Equal("b a", Order(RackRenameOrder.LeftToRight, At("a", 0, 0), At("a", 900, 0, view: Lateral), At("b", 500, 0, view: Lateral)));
        }

        [Fact]
        public void WithoutACommonViewEachOneGoesByItsFirstAndItIsSaid()
        {
            var mixed = RackRenameOrdering.Order(new[] { At("a", 10, 0, view: Lateral), At("b", 0, 0), At("b", 99, 0, view: Frontal) }, RackRenameOrder.LeftToRight);
            Assert.Equal(new[] { "b", "a" }, mixed.RackIds);
            Assert.Contains("clase de vista", mixed.Notice);
            Assert.Null(RackRenameOrdering.Order(new[] { At("a", 10, 0), At("b", 0, 0) }, RackRenameOrder.LeftToRight).Notice);
        }

        [Fact]
        public void OfSeveralReferencesOfTheSameViewCountsTheFirstInThatDirection()
        {
            var picks = new[] { At("a", 0, 0), At("a", 100, 0), At("b", 50, 0) };
            Assert.Equal("a b", Order(RackRenameOrder.LeftToRight, picks));
            Assert.Equal("a b", Order(RackRenameOrder.RightToLeft, picks));
        }

        [Fact]
        public void TheClicksGiveTheOrderAndARackCountsByItsFirst()
        {
            var picks = new[] { At("c", 0, 0, 3, true), At("a", 90, 0, 1, true), At("b", 50, 0, 2, true), At("A", -50, 0, 4, true) };
            Assert.Equal("a b c", Order(RackRenameOrder.Clicks, picks));
            Assert.Null(RackRenameOrdering.Order(picks, RackRenameOrder.Clicks).Notice);
            Assert.Equal(RackRenameOrder.Clicks, RackRenameOrdering.Initial(picks));
        }

        [Fact]
        public void AWindowTakesItsTurnAndInsideGoesFromLeftToRight()
        {
            var picks = new[] { At("z", 500, 0, 1, true), At("right", 100, 0, 2), At("left", 0, 0, 2), At("last", -50, 0, 3, true) };
            Assert.Equal("z left right last", Order(RackRenameOrder.Clicks, picks));
            Assert.Contains("ventana", RackRenameOrdering.Order(picks, RackRenameOrder.Clicks).Notice);
            Assert.Equal(RackRenameOrder.LeftToRight, RackRenameOrdering.Initial(picks));
        }

        /// <summary>The class of view is the one all the racks of the table share, not the one of those that came in the same window.</summary>
        [Fact]
        public void AWindowGoesByTheViewOfTheWholeSelection()
        {
            var window = new[] { At("a", 0, 0, 2), At("b", 100, 0, 2), At("a", 900, 0, 2, view: Frontal), At("b", 500, 0, 2, view: Frontal) };
            Assert.Equal("a b", Order(RackRenameOrder.Clicks, window));
            var all = window.Prepend(At("c", 0, 0, 1, true, view: Frontal)).ToArray();
            Assert.Equal("c b a", Order(RackRenameOrder.Clicks, all));
            Assert.DoesNotContain("clase de vista", RackRenameOrdering.Order(all, RackRenameOrder.Clicks).Notice);

            // A front picked later, by itself, places its rack as well.
            Assert.Equal("c b a", Order(RackRenameOrder.Clicks, window.Take(3).Append(At("b", 500, 0, 3, true, view: Frontal)).Prepend(all[0]).ToArray()));
        }

        [Fact]
        public void AWindowWithoutACommonViewIsSaidAndClicksAloneAreNot()
        {
            var window = new[] { At("c", 0, 0, 1, true, view: Lateral), At("a", 100, 0, 2), At("b", 50, 0, 2, view: Frontal) };
            var ordered = RackRenameOrdering.Order(window, RackRenameOrder.Clicks);
            Assert.Equal(new[] { "c", "b", "a" }, ordered.RackIds);
            Assert.Contains("ventana", ordered.Notice);
            Assert.Contains("clase de vista", ordered.Notice);

            // Each click has its own turn: nothing is put in order by its place, so there is nothing to say.
            Assert.Null(RackRenameOrdering.Order(new[] { At("c", 0, 0, 1, true, view: Lateral), At("a", 100, 0, 2, true) }, RackRenameOrder.Clicks).Notice);
        }

        [Fact]
        public void AnEmptySelectionHasAnOrderToo()
        {
            Assert.Empty(RackRenameOrdering.Order(System.Array.Empty<RackRenamePick>(), RackRenameOrder.Clicks).RackIds);
            Assert.Empty(RackRenameOrdering.Order(System.Array.Empty<RackRenamePick>(), RackRenameOrder.TopToBottom).RackIds);
            Assert.Equal(RackRenameOrder.LeftToRight, RackRenameOrdering.Initial(System.Array.Empty<RackRenamePick>()));
        }

        // ---- What was picked, and when ----------------------------------------------------------------------------

        private static RackRenamePicked Rack(string reference, string id, double x = 0) => new RackRenamePicked(reference, RackRenamePickedKind.Rack, id, Planta, I81RenameKit.At(x));

        private static string Clicks(RackRenameSelection selection) => string.Join(" ", RackRenameOrdering.Order(selection.Picks, RackRenameOrder.Clicks).RackIds);

        [Fact]
        public void AReferenceTakenOutLosesItsTurnAndPickedAgainGetsANewOne()
        {
            var turns = new RackRenameTurns(1);
            turns.Added(new[] { "1" }, true);
            turns.Added(new[] { "2" }, true);
            turns.Removed(new[] { "1" });
            turns.Added(new[] { "3" }, true);
            turns.Added(new[] { "1" }, true);
            // AutoCAD gives the selection at the end in its own order.
            Assert.Equal("b c a", Clicks(RackRenameSelection.Of(new[] { Rack("1", "a"), Rack("2", "b"), Rack("3", "c") }, turns)));
        }

        [Fact]
        public void PickingAgainWhatIsAlreadyPickedDoesNotMoveIt()
        {
            var turns = new RackRenameTurns(1);
            turns.Added(new[] { "1" }, true);
            turns.Added(new[] { "2" }, true);
            turns.Added(new[] { "1" }, true);
            Assert.Equal("a b", Clicks(RackRenameSelection.Of(new[] { Rack("2", "b"), Rack("1", "a") }, turns)));
        }

        [Fact]
        public void WhatWasSelectedBeforeTheCommandHasNoClicks()
        {
            var selection = RackRenameSelection.Of(new[] { Rack("1", "right", 10), Rack("2", "left", 0) }, new RackRenameTurns(1));
            Assert.Equal("left right", Clicks(selection));
            Assert.Equal(RackRenameOrder.LeftToRight, RackRenameOrdering.Initial(selection.Picks));
        }

        [Fact]
        public void WhatIsAddedLaterGoesAfterAndDoesNotMoveWhatWasThere()
        {
            var first = new RackRenameTurns(RackRenameSelection.Empty.NextTurn);
            first.Added(new[] { "1" }, true);
            first.Added(new[] { "2" }, true);
            var selection = RackRenameSelection.Of(new[] { Rack("1", "a"), Rack("2", "b") }, first);

            var second = new RackRenameTurns(selection.NextTurn);
            second.Added(new[] { "3" }, true);
            second.Added(new[] { "1" }, true);
            var all = selection.With(RackRenameSelection.Of(new[] { Rack("3", "c"), Rack("1", "a") }, second));

            Assert.Equal("a b c", Clicks(all));
            Assert.Equal(new[] { "1", "2", "3" }, all.ReferenceKeys);
            Assert.Equal(4, all.NextTurn);
        }

        [Fact]
        public void WhatIsLeftOutIsCounted()
        {
            var picked = new List<RackRenamePicked>
            {
                Rack("1", "a"), new("2", RackRenamePickedKind.NotARack), new("3", RackRenamePickedKind.NotARack), new("4", RackRenamePickedKind.External),
                new("5", RackRenamePickedKind.WithoutIdentity), new("6", RackRenamePickedKind.PaperSpace),
            };
            var selection = RackRenameSelection.Of(picked, new RackRenameTurns(1));
            Assert.Equal(new[] { "a" }, selection.RackIds);
            Assert.Equal("De lo elegido se dejó fuera: 2 objetos que no son racks; 1 de una referencia externa; 1 bloque de RackCad sin identidad; 1 en espacio papel.", selection.Notice);
            Assert.Null(RackRenameSelection.Of(new[] { Rack("1", "a") }, new RackRenameTurns(1)).Notice);
        }
    }
}
