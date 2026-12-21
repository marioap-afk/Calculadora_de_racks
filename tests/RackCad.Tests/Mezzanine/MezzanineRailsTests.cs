using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-78 (Lote 5, ADR-0077): the rails of the railing: separators across the ends of the aisles and largueros along the lines, floor by floor, the first as
    /// close to the floor as its cover and the troqueles leave, the last at the height asked; under Floor 1, the largueros that brace the lines of single posts; and between
    /// the two posts of a cabecera that rise, its celosía, or a diagonal where only one does. Drawn, cut and counted the same.
    /// </summary>
    public class MezzanineRailsTests
    {
        private const MezzanineFace Up = MezzanineFace.Up;
        private const MezzanineFace Down = MezzanineFace.Down;

        private static MezzanineRack Example() => MezzanineTestKit.Example();

        private static MezzanineRack Railed(MezzanineRack rack, Func<MezzanineRailing, MezzanineRailing> change) => rack with { Railing = change(rack.Railing) };

        // The same change on every floor; the ground stays as it is.
        private static MezzanineRack Leveled(MezzanineRack rack, Func<MezzanineRailLevel, MezzanineRailLevel> change) => Enumerable.Range(0, rack.FloorCount).Aggregate(rack, (one, floor) => MezzanineEditing.WithRailLevel(one, floor, change));

        private static MezzanineRack Ground(MezzanineRack rack, Func<MezzanineRailLevel, MezzanineRailLevel> change) => MezzanineEditing.WithRailLevel(rack, MezzanineRails.Ground, change);

        private static MezzanineRack Aisle(MezzanineRack rack, int aisle, Func<MezzanineAisle, MezzanineAisle> change) => MezzanineEditing.WithAisle(rack, aisle, change);

        private static MezzanineRack Ends(MezzanineRack rack, int aisle, MezzanineEnd left, MezzanineEnd right) => MezzanineTestKit.Ends(rack, aisle, left, right);

        private static string Along(MezzanineRack rack, int line, int floor, MezzanineFace face) =>
            string.Concat(Enumerable.Range(0, rack.CellCount).Select(cell => MezzanineRails.IsAlong(rack, line, cell, floor, face) ? 'b' : '-'));

        private static IReadOnlyList<string> Errors(MezzanineRack rack) => MezzanineRules.ErrorsOf(rack, MezzanineTestKit.Catalog);

        // ------------------------------------------------------------------ how high

        // Over the last floor, the ones that brace go up to the end of the posts that carry them, not of the ones of automatic height.
        [Fact]
        public void TheOnesThatBraceTheLastFloorGoUpToTheEndOfItsPosts()
        {
            var rack = MezzanineEditing.WithRailLevel(Example(), 2, one => one with { BeamsBy = MezzanineRailBeams.Bracing, Clear = 48 });
            void Reach(MezzanineRack one, double end)
            {
                Assert.Empty(Errors(one));
                var ys = MezzanineRails.BeamYs(one, MezzanineTestKit.Grid(one), 2);
                Assert.Equal((end, true), (end, ys[^1] < end && end - ys[^1] <= 48));
                Assert.All(ys.Zip(ys.Skip(1), (below, above) => above - below), apart => Assert.True(apart <= 48));
            }

            Reach(rack, 400);
            Reach(rack with { Frames = rack.Frames.Select(High).ToArray(), Posts = rack.Posts.Select(High).ToArray() }, 540);

            // Load levels over the last floor make the automatic height of the cabeceras, and the posts stay lower.
            var loads = new[] { new MezzanineLevel(20, MezzanineBeam.Step, 3, MezzanineSurface.Grating), new MezzanineLevel(60, MezzanineBeam.Step, 3, MezzanineSurface.Grating) };
            var loaded = MezzanineEditing.WithFrame(MezzanineEditing.WithType(rack, "m1", type => type with { Sections = type.Sections.Take(3).Append(loads).ToArray() }), "p1", post => post with { AutoHeight = false, Height = 340 });
            Assert.True(MezzanineRules.AutomaticHeight(loaded, MezzanineTestKit.Grid(loaded)) > 400);
            Reach(loaded, 400);

            static MezzanineFrame High(MezzanineFrame frame) => frame with { AutoHeight = false, Height = 480 };
        }

        // The standard: three, with the first as low as it goes, one in the middle and the third at 48 in.
        [Theory]
        [InlineData(MezzanineSeparator.Formed, 0.6875, 3.0835)]
        [InlineData(MezzanineSeparator.Structural, 1.0, 5.0)]
        public void TheStandardIsThreeFromTheFloorTo48(MezzanineSeparator separator, double below, double above)
        {
            var rack = Railed(Example(), one => one with { Separator = separator });
            Assert.Equal(MezzanineRailingKind.Rails, rack.Railing.Kind);
            var grid = MezzanineTestKit.Grid(rack);
            for (var floor = 0; floor < rack.FloorCount; floor++)
            {
                Assert.Equal(new MezzanineRailLevel(3, MezzanineRailBeams.Railing, 3, 48, 48), MezzanineRails.LevelAt(rack, floor));
                var walked = MezzanineRules.WalkedY(rack, grid, floor);
                Assert.Equal(MezzanineRules.FloorY(rack, grid, floor) + 4.9375 + 0.0747 + 1.5, walked, 6); // over the larguero, its entrepaños and its cover
                foreach (var (ys, first, under, over) in new[] { (MezzanineRails.SeparatorYs(rack, grid, floor), grid.SeparatorBase, below, above), (MezzanineRails.BeamYs(rack, grid, floor), grid.Base, 1.0625, 4.9375) })
                {
                    Assert.Equal(3, ys.Count);
                    Assert.All(ys, y => Assert.Equal(0, Math.IEEERemainder(y - first, grid.Pitch), 6)); // each in a troquel
                    Assert.InRange(ys[0] - under - walked, -1e-9, grid.Pitch - 1e-9); // over the cover, and the troquel below is not
                    Assert.InRange(ys[2] + over - walked - 48, -grid.Pitch / 2, grid.Pitch / 2);
                    Assert.InRange(ys[1] - (ys[0] + ys[2]) / 2, -grid.Pitch / 2, grid.Pitch / 2);
                }
            }

            var edges = MezzanineRails.EdgesOf(rack, grid, 0);
            Assert.Equal(separator == MezzanineSeparator.Formed ? new[] { 4.1, 26.1, 48.1 } : new[] { 6.0, 28.0, 48.0 }, edges.Separators.Select(edge => Math.Round(edge, 1)).ToArray());
            Assert.Equal(new[] { 6.4, 28.4, 48.4 }, edges.Beams.Select(edge => Math.Round(edge, 1)).ToArray());
        }

        [Fact]
        public void TheyMayBeMoreAndHigher()
        {
            var grid = MezzanineTestKit.Grid(Example());
            double[] Edges(int rails, double top) => MezzanineRails.EdgesOf(Leveled(Example(), one => one with { Separators = rails, Top = top }), grid, 1).Separators.Select(edge => Math.Round(edge, 1)).ToArray();
            Assert.Empty(Edges(0, 48));
            Assert.Equal(new[] { 48.1 }, Edges(1, 48)); // one alone is the one that holds
            Assert.Equal(new[] { 4.1, 48.1 }, Edges(2, 48));
            Assert.Equal(new[] { 4.1, 18.1, 32.1, 46.1, 60.1 }, Edges(5, 60));
            Assert.Equal(new[] { 4.1, 48.1, 90.1 }, Edges(3, 90));

            // The tube is lower over its hole than the others: it goes one troquel higher to be at the same height.
            var tube = MezzanineRails.EdgesOf(Railed(Example(), one => one with { Beam = MezzanineBeam.Tube }), grid, 2).Beams.Select(edge => Math.Round(edge, 1)).ToArray();
            Assert.Equal(new[] { 4.7, 26.7, 48.7 }, tube);
        }

        // Each floor has its own: so many separators, so many largueros or none, and its height.
        [Fact]
        public void EachFloorHasItsOwn()
        {
            var rack = MezzanineEditing.WithRailLevel(Example(), 1, one => one with { Separators = 5, Beams = 2, Top = 60 });
            rack = MezzanineEditing.WithRailLevel(rack, 0, one => one with { Separators = 0, BeamsBy = MezzanineRailBeams.None });
            var grid = MezzanineTestKit.Grid(rack);
            string Edges(int floor) => string.Join(" ", MezzanineRails.EdgesOf(rack, grid, floor).Separators.Select(edge => Math.Round(edge, 1))) + "/" + string.Join(" ", MezzanineRails.EdgesOf(rack, grid, floor).Beams.Select(edge => Math.Round(edge, 1)));
            Assert.Equal(new[] { "/", "4.1 18.1 32.1 46.1 60.1/6.4 60.4", "4.1 26.1 48.1/6.4 28.4 48.4" }, Enumerable.Range(0, 3).Select(Edges).ToArray());
            Assert.Empty(Errors(rack));

            // A floor with none has no ends closed nor faces with largueros, and the others go on.
            Assert.Equal((0, 5, 5), (Posts(rack, 0), Posts(rack, 1) / 2, Posts(rack, 2) / 2));
            Assert.Equal(new[] { false, true, true }, Enumerable.Range(0, 3).Select(floor => MezzanineRails.AlongAt(rack, floor).Any()).ToArray());
            static int Posts(MezzanineRack one, int floor) => Enumerable.Range(1, 5).Sum(aisle => MezzanineRails.AislePosts(one, aisle, floor).Count);

            // Adding a floor repeats the last one; taking one away takes its own.
            var added = MezzanineEditing.AddFloor(rack);
            Assert.Equal((5, rack.Railing.Levels[3]), (added.Railing.Levels.Count, added.Railing.Levels[4]));
            Assert.Equal(new[] { rack.Railing.Levels[0], rack.Railing.Levels[2], rack.Railing.Levels[3] }, MezzanineEditing.RemoveFloor(rack, 0).Railing.Levels);
        }

        // Under Floor 1 nobody falls, but a line of single posts has nothing that braces it: largueros all along, as few as leave the clear asked.
        [Fact]
        public void TheGroundBracesTheLinesOfPosts()
        {
            var rack = Example();
            Assert.Equal(new MezzanineRailLevel(0, MezzanineRailBeams.Bracing, 3, 48, 48), rack.Railing.Levels[0]);
            string Every(MezzanineRack one) => string.Join("|", Enumerable.Range(0, one.Lines.Count).Select(line => Along(one, line, MezzanineRails.Ground, Up) + Along(one, line, MezzanineRails.Ground, Down)));
            var expected = new string('b', 12) + new string('-', 12) + string.Concat(Enumerable.Repeat("|" + new string('-', 24), 5));
            Assert.Equal(expected, Every(rack));

            // Whatever the marks and the floors beside it say, and with a stair at its foot: they are not a railing.
            Assert.Equal(expected, Every(Railed(rack, one => one with { LongFaces = false, Ends = false })));
            Assert.Equal(expected, Every(MezzanineEditing.WithAisleFloor(rack, new[] { (0, 0), (0, 1) }, 0, true)));
            Assert.Equal(expected, Every(rack with { Accesses = new[] { rack.Accesses[1] with { Kind = MezzanineAccessKind.Stair, From = 0, To = 1 } } }));
            Assert.Equal("b--bbbbbbbbb", Along(MezzanineEditing.WithFronts(rack, new[] { (0, 1), (0, 2) }, null), 0, MezzanineRails.Ground, Up));
            Assert.DoesNotContain("b", Every(Ground(rack, one => one with { BeamsBy = MezzanineRailBeams.None })));
            Assert.DoesNotContain("b", Every(MezzanineTestKit.PostsOnly(rack)));

            var grid = MezzanineTestKit.Grid(rack);
            var next = MezzanineRules.FloorY(rack, grid, 0);
            // between two holes there may be more than in an even split: with 37.5 they are three
            foreach (var (clear, count) in new[] { (48.0, 2), (36.0, 3), (60.0, 1), (next + 1, 0), (38.0, 2), (37.5, 3), (36.5, 3) })
            {
                var one = Ground(rack, level => level with { Clear = clear });
                var ys = MezzanineRails.BeamYs(one, grid, MezzanineRails.Ground);
                Assert.Equal((clear, count), (clear, ys.Count));
                var apart = ys.Append(next).Zip(ys.Prepend(0.0), (high, low) => high - low).ToList();
                Assert.All(apart, gap => Assert.InRange(gap, (next / (count + 1)) - grid.Pitch, clear + 1e-6));
                Assert.All(ys, y => Assert.Equal(0, Math.IEEERemainder(y - grid.Base, grid.Pitch), 6)); // each in a troquel
                Assert.Empty(MezzanineRails.SeparatorYs(one, grid, MezzanineRails.Ground));
            }

            // A fixed number may go there too, and the largueros of a floor may go by their clear.
            Assert.Equal(new[] { 7.5, 31.5, 53.5 }, MezzanineRails.EdgesOf(Ground(rack, one => one with { BeamsBy = MezzanineRailBeams.Railing, Top = 54 }), grid, MezzanineRails.Ground).Beams.Select(edge => Math.Round(edge, 1)).ToArray());
            var braced = Leveled(rack, one => one with { BeamsBy = MezzanineRailBeams.Bracing, Clear = 40 });
            for (var floor = 0; floor < 3; floor++)
            {
                var (low, high) = (MezzanineRules.FloorY(rack, grid, floor), floor < 2 ? MezzanineRules.FloorY(rack, grid, floor + 1) : MezzanineRules.AutomaticHeight(rack, grid) + 60);
                var ys = MezzanineRails.BeamYs(braced, grid, floor);
                Assert.Equal((floor, floor < 2 ? 2 : 1), (floor, ys.Count));
                Assert.All(ys.Append(high).Zip(ys.Prepend(low), (over, under) => over - under), gap => Assert.InRange(gap, 20, 40));
            }

            Assert.Empty(Errors(braced));
        }

        // ------------------------------------------------------------------ where

        [Fact]
        public void TheEndsOfTheAislesAreClosedOnEveryFloor()
        {
            var rack = Example() with { Accesses = Array.Empty<MezzanineAccess>() };
            foreach (var floor in Enumerable.Range(0, 3))
                Assert.Equal(new[] { "0,12", "0,12", "0,12", "1,12", "2,12" }, Enumerable.Range(1, 5).Select(aisle => string.Join(",", MezzanineRails.AislePosts(rack, aisle, floor))).ToArray());
            Assert.All(new[] { 0, 6 }, edge => Assert.Empty(MezzanineRails.AislePosts(rack, edge, 0)));

            // An end with something else has no railing; a hole in the middle always does.
            var open = MezzanineEditing.WithAisleFloor(Ends(rack, 1, MezzanineEnd.Other, MezzanineEnd.Wall), new[] { (1, 5), (1, 6) }, 1, false);
            Assert.Empty(MezzanineRails.AislePosts(open, 1, 0));
            Assert.Equal(new[] { 5, 7 }, MezzanineRails.AislePosts(open, 1, 1));
            Assert.Equal(new[] { 0, 5, 7, 12 }, MezzanineRails.AislePosts(Ends(open, 1, MezzanineEnd.Railing, MezzanineEnd.Railing), 1, 1));

            // Where a line has no post there is nothing to hang it from.
            Assert.Equal(new[] { 12 }, MezzanineRails.AislePosts(MezzanineEditing.WithSpan(rack, 1, 2, 10), 1, 0));
            Assert.Empty(MezzanineRails.AislePosts(Railed(rack, one => one with { Ends = false }), 1, 0));
            Assert.Empty(MezzanineRails.AislePosts(MezzanineTestKit.PostsOnly(rack), 1, 0));
            Assert.Empty(MezzanineRails.AislePosts(Aisle(rack, 1, aisle => aisle with { Use = MezzanineAisleUse.Separator, Width = 8 }), 1, 0));
        }

        [Fact]
        public void AStairOrAGateLeavesItsPlaceOpen()
        {
            var rack = Example(); // a stair between A and B at the left, from the ground to Floor 1, and a gate over cell 6 at Floor 2
            Assert.Equal(new[] { "12", "0,12", "0,12" }, Enumerable.Range(0, 3).Select(floor => string.Join(",", MezzanineRails.AislePosts(rack, 2, floor))).ToArray());
            Assert.Equal(new[] { "bbbbbbbbbbbb", "bbbbb-bbbbbb", "bbbbbbbbbbbb" }, Enumerable.Range(0, 3).Select(floor => Along(rack, 0, floor, Up)).ToArray());

            // A stair from one floor to another opens both; a gate, the one it is at.
            var stair = rack with { Accesses = new[] { rack.Accesses[0] with { Side = MezzanineSide.Right, At = 3, From = 1, To = 3 } } };
            Assert.Equal(new[] { "0", "0,12", "0" }, Enumerable.Range(0, 3).Select(floor => string.Join(",", MezzanineRails.AislePosts(stair, 3, floor))).ToArray());
            var gate = rack with { Accesses = new[] { rack.Accesses[1] with { Side = MezzanineSide.Bottom, At = 7, From = 0, To = 3 } } };
            Assert.Equal((Along(stair, 5, 0, Down), "--bbbbb-bbbb"), (Along(gate, 5, 0, Down), Along(gate, 5, 2, Down)));

            // Beside a line nothing is closed, so nothing is open.
            Assert.Equal(new[] { 0, 12 }, MezzanineRails.AislePosts(rack with { Accesses = new[] { rack.Accesses[0] with { InAisle = false, At = 1 } } }, 2, 0));
        }

        // Along a line they go where someone walks at one side and at the other there is nothing; load levels over the floor already close it.
        [Fact]
        public void AlongTheLinesTheyCloseTheFacesWithNothingBehind()
        {
            var rack = Example() with { Accesses = Array.Empty<MezzanineAccess>() };

            // P1 has nothing over it: its only face, all along. E has levels, so under it only the passages and the column inside it are closed; over the last floor there are none.
            Assert.Equal(("bbbbbbbbbbbb", "------------"), (Along(rack, 0, 0, Up), Along(rack, 0, 0, Down)));
            Assert.Equal(new[] { "----bb---b--", "----bb---b--", "--bbbbbbbbbb" }, Enumerable.Range(0, 3).Select(floor => Along(rack, 5, floor, Down)).ToArray());
            Assert.Equal("------------", Along(rack, 5, 2, Up));

            // D starts at cell 2 and E at cell 3: the last floor of C and D ends there.
            Assert.Equal(("b-----------", "-b----------"), (Along(rack, 3, 2, Down), Along(rack, 4, 2, Down)));

            // With the floor of another structure beside it, it is not an edge.
            Assert.Equal("---bbbbbbbbb", Along(MezzanineEditing.WithAisleFloor(rack, new[] { (0, 0), (0, 1), (0, 2) }, 0, true), 0, 0, Up));

            // An aisle with no floor between two that have it: each side is closed, the ones with levels by them.
            var hole = MezzanineEditing.WithAisleFloor(rack, new[] { (1, 4), (1, 5) }, 0, false);
            Assert.Equal(("bbbb--bbbbbb", "----b-------"), (Along(hole, 0, 0, Up), Along(hole, 1, 0, Up)));

            // Across a separator is the other rack: where it has floor inside, it goes on; where it has levels, they close it.
            var racks = Aisle(rack, 2, aisle => aisle with { Use = MezzanineAisleUse.Separator, Width = 8 });
            Assert.Equal(("------------", "------------"), (Along(racks, 1, 0, Down), Along(racks, 2, 2, Up)));
            Assert.Equal("------------", Along(Railed(rack, one => one with { LongFaces = false }), 0, 0, Up));
            Assert.Equal("------------", Along(MezzanineTestKit.PostsOnly(rack), 0, 0, Up));
        }

        // The marks and the stairs are of the ends of the aisle, where both lines start or end: a floor that starts later is the side of a hole.
        [Fact]
        public void AHoleAtTheEndOfAnAisleIsClosedWhateverItsEndSays()
        {
            var rack = Example();
            var hole = MezzanineEditing.WithAisleFloor(Ends(rack, 2, MezzanineEnd.Elevator, MezzanineEnd.Mezzanine), new[] { (2, 0), (2, 1), (2, 11) }, 0, false);
            Assert.Equal(new[] { 2, 11 }, MezzanineRails.AislePosts(hole, 2, 0)); // with a stair at its left
            Assert.Empty(MezzanineRails.AislePosts(hole, 2, 1));

            // D starts at cell 2: that is the end of its aisle with C.
            Assert.Equal(new[] { 1, 12 }, MezzanineRails.AislePosts(rack, 4, 0));
            Assert.Equal(new[] { 12 }, MezzanineRails.AislePosts(Ends(rack, 4, MezzanineEnd.Door, MezzanineEnd.Railing), 4, 0));
        }

        // Each floor says what there is at each end of an aisle: the railing is only where it says so.
        [Fact]
        public void EachEndOfAnAisleSaysWhatItHasFloorByFloor()
        {
            var rack = Example() with { Accesses = Array.Empty<MezzanineAccess>() };
            foreach (var end in MezzanineCatalog.Ends)
            {
                var one = MezzanineEditing.WithAisleEnds(rack, new[] { 2, 3 }, MezzanineSide.Left, new[] { 0, 2 }, end);
                var open = end == MezzanineEnd.Railing ? "0,12" : "12";
                foreach (var aisle in new[] { 2, 3 })
                    Assert.Equal(new[] { open, "0,12", open }, Enumerable.Range(0, 3).Select(floor => string.Join(",", MezzanineRails.AislePosts(one, aisle, floor))).ToArray());
                Assert.Equal(new[] { 0, 12 }, MezzanineRails.AislePosts(one, 1, 0));
                Assert.Equal(((end, 0), (MezzanineEnd.Railing, 0), (MezzanineEnd.Railing, 12)),
                    (MezzanineRails.EndAt(one, 2, MezzanineSide.Left, 0).Value, MezzanineRails.EndAt(one, 2, MezzanineSide.Left, 1).Value, MezzanineRails.EndAt(one, 2, MezzanineSide.Right, 0).Value));
            }

            // Where the floor does not get to the end there is nothing to say, nor at the edges or between racks joined by separators.
            var shorter = MezzanineEditing.WithAisleFloor(rack, new[] { (2, 0), (3, 11) }, 1, false);
            Assert.Equal((null, true), (MezzanineRails.EndAt(shorter, 2, MezzanineSide.Left, 1), MezzanineRails.EndAt(shorter, 2, MezzanineSide.Left, 0).HasValue));
            Assert.Equal((null, true), (MezzanineRails.EndAt(shorter, 3, MezzanineSide.Right, 1), MezzanineRails.EndAt(shorter, 3, MezzanineSide.Left, 1).HasValue));
            Assert.All(new[] { 0, 6 }, edge => Assert.Null(MezzanineRails.EndAt(rack, edge, MezzanineSide.Left, 0)));
            Assert.Null(MezzanineRails.EndAt(Aisle(rack, 2, aisle => aisle with { Use = MezzanineAisleUse.Separator, Width = 8 }), 2, MezzanineSide.Left, 0));
        }

        // With a wall or another mezzanine behind, at both sides, nobody falls from the end of a line: its posts do not rise.
        [Fact]
        public void TheEndOfALineWithAWallBehindDoesNotRise()
        {
            var rack = Example() with { Accesses = Array.Empty<MezzanineAccess>() };
            bool Rises(MezzanineRack one, int line, int post) => MezzanineRules.HasRailing(one, line, post, Down);
            foreach (var (above, below, rises) in new[]
                     {
                         (MezzanineEnd.Wall, MezzanineEnd.Wall, false), (MezzanineEnd.Wall, MezzanineEnd.Mezzanine, false), (MezzanineEnd.Wall, MezzanineEnd.Railing, true),
                         (MezzanineEnd.Door, MezzanineEnd.Elevator, true), (MezzanineEnd.Wall, MezzanineEnd.Door, true), (MezzanineEnd.Other, MezzanineEnd.Other, true),
                     })
            {
                var one = Ends(Ends(rack, 2, above, MezzanineEnd.Railing), 3, below, MezzanineEnd.Railing);
                Assert.Equal((above, below, rises, true), (above, below, Rises(one, 2, 0), Rises(one, 2, 12)));
                Assert.Equal(rises, Rises(MezzanineTestKit.PostsOnly(one), 2, 0));
            }

            // Only the last floor counts, and only the aisles that end where the line does: D starts after C.
            Assert.True(Rises(MezzanineEditing.WithAisleEnds(rack, new[] { 2, 3 }, MezzanineSide.Left, new[] { 0, 1 }, MezzanineEnd.Wall), 2, 0));
            Assert.True(Rises(Ends(rack, 4, MezzanineEnd.Wall, MezzanineEnd.Railing), 3, 0));
            Assert.Equal((true, false), (MezzanineRules.HasRailing(rack, 3, 0, Up), MezzanineRules.HasRailing(Ends(rack, 3, MezzanineEnd.Wall, MezzanineEnd.Railing), 3, 0, Up)));
            Assert.Equal((false, true), (MezzanineRails.IsBacked(Ends(rack, 3, MezzanineEnd.Wall, MezzanineEnd.Wall), 2, 0, MezzanineSide.Left), MezzanineRails.IsBacked(Ends(Ends(rack, 3, MezzanineEnd.Wall, MezzanineEnd.Wall), 2, MezzanineEnd.Wall, MezzanineEnd.Wall), 2, 12, MezzanineSide.Right)));

            // Where a stair or a gate arrives at the last floor there is no wall, whatever the aisle says: the posts beside it rise.
            var walls = MezzanineEditing.WithAisleEnds(rack, new[] { 1, 2, 3, 4, 5 }, MezzanineSide.Left, new[] { 0, 1, 2 }, MezzanineEnd.Wall);
            foreach (var to in new[] { 2, 3 })
            {
                var stair = walls with { Accesses = new[] { Example().Accesses[0] with { From = to - 1, To = to } } }; // beside the aisle between A and B
                Assert.Equal((to, to == 3, to == 3, false), (to, Rises(stair, 1, 0), Rises(stair, 2, 0), MezzanineRules.HasRailing(stair, 3, 0, Up)));
                Assert.Equal((to, to == 3, false), (to, MezzanineRails.CanRise(stair, 1, MezzanineSide.Left), MezzanineRails.CanRise(stair, 3, MezzanineSide.Left)));
            }
        }

        private static string Braces(MezzanineRack rack, int line) => string.Concat(Enumerable.Range(0, rack.CellCount + 1).Select(post => "-cfb"[(int)MezzanineRails.BraceAt(rack, line, post)]));

        // Over the last floor, the two posts of a cabecera that rise go on with their celosía; where only one rises, a diagonal holds it.
        [Fact]
        public void TheCelosiaGoesOnWhereBothPostsRise()
        {
            var rack = Example() with { Accesses = Array.Empty<MezzanineAccess>() }; // a line of posts and five racks; D starts at cell 2 and E at cell 3
            Assert.Equal(new[] { "-------------", "c-----------c", "c-----------c", "cb----------c", "-cb---------c", "--cbbbbbbbbbc" }, Enumerable.Range(0, 6).Select(line => Braces(rack, line)).ToArray());
            for (var line = 1; line < 6; line++)
                for (var post = 0; post <= 12; post++)
                    Assert.Equal((MezzanineRules.HasRailing(rack, line, post, Up), MezzanineRules.HasRailing(rack, line, post, Down)) switch
                    {
                        (true, true) => MezzanineBrace.Celosia, (true, false) => MezzanineBrace.Front, (false, true) => MezzanineBrace.Back, _ => MezzanineBrace.None,
                    }, MezzanineRails.BraceAt(rack, line, post));

            // The kind of railing has nothing to do with it: posts alone are tied too.
            Assert.Equal("c-----------c", Braces(MezzanineTestKit.PostsOnly(rack), 2));

            // As its posts: without the mark of its line, or with a wall or another mezzanine behind, only what closes an aisle beside it rises.
            var open = Enumerable.Range(1, 5).Aggregate(rack, (one, aisle) => Ends(one, aisle, MezzanineEnd.Other, MezzanineEnd.Other));
            Assert.Equal(("------------c", "c------------"), (Braces(MezzanineTestKit.Line(open, 2, line => line with { RailLeft = false }), 2), Braces(MezzanineTestKit.Line(open, 2, line => line with { RailRight = false }), 2)));
            Assert.Equal("f-----------c", Braces(Ends(MezzanineTestKit.Line(open, 2, line => line with { RailLeft = false }), 2, MezzanineEnd.Railing, MezzanineEnd.Other), 2));
            Assert.Equal("b-----------c", Braces(Ends(MezzanineTestKit.Line(open, 2, line => line with { RailLeft = false }), 3, MezzanineEnd.Railing, MezzanineEnd.Other), 2));
            Assert.Equal("------------c", Braces(Ends(Ends(open, 2, MezzanineEnd.Wall, MezzanineEnd.Door), 3, MezzanineEnd.Mezzanine, MezzanineEnd.Elevator), 2));
            Assert.Equal("-------------", Braces(MezzanineTestKit.Line(rack, 2, line => line with { Depth = 6 }), 2)); // its posts touch

            // A stair or a gate beside a line leaves its end open when it gets to the last floor.
            MezzanineRack With(MezzanineSide side, int line, int from, int to, bool inAisle = false) =>
                rack with { Accesses = new[] { Example().Accesses[0] with { Side = side, At = line, From = from, To = to, InAisle = inAisle } } };
            Assert.Equal(("------------c", "c------------", "c-----------c", "c-----------c"), (Braces(With(MezzanineSide.Left, 2, 0, 3), 2), Braces(With(MezzanineSide.Right, 2, 2, 3), 2), Braces(With(MezzanineSide.Left, 2, 0, 2), 2), Braces(With(MezzanineSide.Left, 1, 0, 3), 2)));
            Assert.Equal(("--b---------c", "c-----------c"), (Braces(With(MezzanineSide.Left, 4, 0, 3), 4), Braces(With(MezzanineSide.Left, 2, 0, 3, inAisle: true), 2)));
        }

        // In the middle of a rack, the floor inside ends where a front has none: both sides of that hole are closed, whatever the marks of the line say.
        [Fact]
        public void TheSidesOfAHoleInsideARackAreClosed()
        {
            var rack = Example() with { Accesses = Array.Empty<MezzanineAccess>() };
            rack = MezzanineEditing.WithFronts(MezzanineTestKit.Line(rack, 2, line => line with { RailLeft = false, RailRight = false }), new[] { (2, 4), (2, 5) }, "pa");
            var hole = MezzanineEditing.WithType(rack, "pa", type => type with { Inside = new[] { MezzanineInside.Yes, MezzanineInside.Yes, MezzanineInside.No } });
            Assert.Equal(("c-----------c", "c---ccc--cc-c"), (Braces(rack, 2), Braces(hole, 2))); // it had another passage already; at its ends, the aisles beside it
            Assert.All(new[] { 4, 5, 6, 9, 10 }, post => Assert.True(MezzanineRules.HasRailing(hole, 2, post, Up) && MezzanineRules.HasRailing(hole, 2, post, Down)));
            Assert.True(MezzanineRules.HasRailing(Railed(hole, one => one with { LongFaces = false }), 2, 4, Up)); // for them alone
            Assert.False(MezzanineRules.HasRailing(Railed(hole, one => one with { LongFaces = false, Ends = false }), 2, 4, Up));
            Assert.Empty(Errors(hole));

            // A line with a front missing starts again after it, with its mark; a stair arrives at the end of the line, not there.
            var gap = MezzanineEditing.WithFronts(Example() with { Accesses = new[] { Example().Accesses[0] with { InAisle = false, At = 2, To = 3 } } }, new[] { (2, 6) }, null);
            Assert.Equal("------cc----c", Braces(gap, 2));
        }

        // How high the celosía of a cabecera goes: from its highest horizontal up to 4 in under the end of its posts, in panels of its own clear.
        [Fact]
        public void TheCelosiaOfTheRailingIsTheOneOfTheCabecera()
        {
            var rack = Example();
            var assembly = new MezzanineAssembly(rack, MezzanineTestKit.Catalog);
            Assert.Equal(340, assembly.Height);
            (string Horizontals, string Diagonals) Over(MezzanineAssembly one, MezzanineBrace brace)
            {
                var (plain, braced) = (one.CabeceraAt(2, 0), one.CabeceraAt(2, 0, brace));
                Assert.Equal((plain.Height, plain.LeftPost.ReinforcementHeight), (braced.Height, braced.LeftPost.ReinforcementHeight)); // the post goes on being the one of the cabecera
                var heights = braced.Horizontals.ToDictionary(horizontal => horizontal.Id, horizontal => horizontal.Elevation);
                Assert.Equal(heights.Count, braced.Horizontals.Select(horizontal => horizontal.Number).Distinct().Count());
                var added = braced.BracingPanels.Skip(plain.BracingPanels.Count).ToList();
                return (string.Join(" ", braced.Horizontals.Skip(plain.Horizontals.Count).Select(horizontal => Math.Round(horizontal.Elevation, 1))),
                    string.Join(" ", added.Where(panel => panel.Arrangement == RackCad.Domain.RackFrames.BracingPattern.SingleDiagonal).Select(panel => Math.Round(heights[panel.LowerHorizontalId], 1) + "-" + Math.Round(heights[panel.UpperHorizontalId], 1))));
            }

            Assert.Equal(336, assembly.CabeceraAt(2, 0).Horizontals.Max(horizontal => horizontal.Elevation));
            Assert.Equal(("380 396", "336-380"), Over(assembly, MezzanineBrace.Celosia));
            foreach (var (rise, horizontals, diagonals) in new[] { (50.0, "380 386", "336-380"), (48.0, "380 384", "336-380"), (40.0, "376", "336-376"), (100.0, "380 424 436", "336-380 380-424"), (12.0, "348", "336-348"), (6.0, "342", "") })
                Assert.Equal((rise, horizontals, diagonals), (rise, Over(new MezzanineAssembly(Railed(rack, one => one with { Rise = rise }), MezzanineTestKit.Catalog), MezzanineBrace.Celosia) is var over ? over.Horizontals : null, over.Diagonals));

            // Its panels, its profiles and its BOM are the ones of the rest of the cabecera.
            var (without, with) = (assembly.CabeceraAt(2, 0), assembly.CabeceraAt(2, 0, MezzanineBrace.Celosia));
            Assert.Equal(new[] { without.Horizontals[^1].ProfileId }, with.Horizontals.Skip(without.Horizontals.Count).Select(one => one.ProfileId).Distinct().ToArray());
            Assert.Equal((without.Horizontals.Count + 2, without.BracingPanels.Count + 2, without.Members.Count + 3), (with.Horizontals.Count, with.BracingPanels.Count, with.Members.Count));
            Assert.Equal(((string)null, 0), (Over(assembly, MezzanineBrace.None) is ("", "") ? null : "algo", assembly.CabeceraAt(2, 0, MezzanineBrace.None).Members.Count - without.Members.Count));
        }

        // A horizontal that would be in the hole of the last one, or almost, is left out; a diagonal goes only where it rises, whatever holes its recipe leaves at its ends.
        [Fact]
        public void TheCelosiaOfTheRailingNeverRepeatsAHole()
        {
            var catalog = MezzanineTestKit.Catalog;
            foreach (var height in new[] { 340.0, 341, 343, 345 })
                foreach (var rise in new[] { 0.5, 2, 3, 4, 6, 12, 44, 45, 46, 47, 48, 60, 89 })
                {
                    var rack = Railed(MezzanineEditing.WithFrame(MezzanineTestKit.PostsOnly(Example()), "c1", frame => frame with { AutoHeight = false, Height = height }), one => one with { Rise = rise });
                    foreach (var (from, to) in new[] { (2, 2), (3, 3), (5, 4) })
                    {
                        var recipe = MezzanineFrames.Build(rack.Frames[0], height, rack.Depth, 3, catalog);
                        (recipe.DiagonalStartOffsetTroqueles, recipe.DiagonalEndOffsetTroqueles) = (from, to);
                        new RackCad.Application.RackFrames.BracingPanelMemberBuilder().RefreshPhysicalModel(recipe);
                        var braced = MezzanineFrames.Braced(recipe, MezzanineBrace.Celosia, rise);
                        var drawn = new RackCad.Application.RackFrames.LateralHeaderLayoutBuilder().BuildForSystem(braced, RackCad.Application.RackFrames.LateralHeaderParametersFactory.FromConfiguration(braced), catalog).Instances;
                        var ys = drawn.Where(piece => piece.Role == HeaderBlockRole.Horizontal && piece.ConnectionAnchor.Y > height - 10).Select(piece => piece.ConnectionAnchor.Y).OrderBy(y => y).ToList();
                        Assert.All(ys.Zip(ys.Skip(1), (one, next) => next - one), apart => Assert.True(apart > 3.9, height + " +" + rise + ": " + apart));
                        Assert.All(ys, y => Assert.True(y < height + rise, height + " +" + rise + ": " + y));
                        Assert.All(drawn.Where(piece => piece.Role == HeaderBlockRole.Diagonal && piece.ConnectionAnchor.Y > height - 10),
                            piece => Assert.True(piece.DynamicParameters[SelectiveRackDefaults.LengthParam] * Math.Sin(piece.RotationRadians) > 1.9, height + " +" + rise + " " + from + "," + to));
                    }
                }
        }

        // Only one post rises: a diagonal goes from the end of the other to where the celosía would leave it.
        [Fact]
        public void ADiagonalHoldsThePostThatRisesAlone()
        {
            var rack = Example();
            var assembly = new MezzanineAssembly(rack, MezzanineTestKit.Catalog);
            foreach (var brace in new[] { MezzanineBrace.Front, MezzanineBrace.Back })
            {
                var (plain, held) = (assembly.CabeceraAt(2, 0), assembly.CabeceraAt(2, 0, brace));
                Assert.Equal((plain.Horizontals.Count, plain.BracingPanels.Count, plain.Members.Count + 1), (held.Horizontals.Count, held.BracingPanels.Count, held.Members.Count)); // no horizontal
                Assert.Equal(RackCad.Domain.RackFrames.FrameMemberType.DiagonalBrace, held.Members[^1].MemberType);

                var diagonal = MezzanineFrames.DiagonalOf(held, brace, 60, MezzanineTestKit.Catalog);
                var (length, angle) = (diagonal.DynamicParameters[SelectiveRackDefaults.LengthParam], diagonal.RotationRadians);
                var (low, high) = (diagonal.ConnectionAnchor, (X: diagonal.ConnectionAnchor.X + length * Math.Cos(angle), Y: diagonal.ConnectionAnchor.Y + length * Math.Sin(angle)));
                Assert.InRange(low.Y, 336, 340); // in a hole of the post that ends there
                Assert.InRange(high.Y, 388, 396);
                Assert.Equal((brace, brace == MezzanineBrace.Front), (brace, low.X > high.X)); // from the back post up to the front one, or the other way
                Assert.Null(MezzanineFrames.DiagonalOf(held, brace, 4, MezzanineTestKit.Catalog)); // there is no room for it
            }

            Assert.Null(MezzanineFrames.DiagonalOf(assembly.CabeceraAt(2, 0), MezzanineBrace.Celosia, 60, MezzanineTestKit.Catalog));
            Assert.Null(MezzanineFrames.DiagonalOf(assembly.CabeceraAt(2, 0), MezzanineBrace.None, 60, MezzanineTestKit.Catalog));
        }

        // Beside a stair that arrives at the last floor both posts rise with nothing between them: the BOM does not call it as the ones that are tied.
        [Fact]
        public void ACabeceraThatRisesWithNothingBetweenItsPostsSaysSo()
        {
            string[] Cabeceras(MezzanineRack one) => MezzanineBom.Build(one, MezzanineTestKit.Catalog).Components.Where(it => it.Category == BomBuilder.Cabecera && it.Description.Contains("barandal")).Select(it => it.Quantity + " " + it.Description).OrderBy(text => text, StringComparer.Ordinal).ToArray();
            var rack = Example();
            const string both = " Cabecera 340\" · fondo 32.7\" · barandal +60\" en los dos postes", alone = " Cabecera 340\" · fondo 32.7\" · barandal +60\" en un poste";
            Assert.Equal(new[] { "10" + both, "11" + alone }, Cabeceras(rack));
            var stair = rack with { Accesses = rack.Accesses.Append(new MezzanineAccess("e9", MezzanineAccessKind.Stair, "Escalera 9", MezzanineSide.Left, 2, 0, 3, 40)).ToArray() };
            Assert.Equal(MezzanineBrace.None, MezzanineRails.BraceAt(stair, 2, 0));
            Assert.Equal(new[] { "1" + both + ", sin celosía", "11" + alone, "9" + both }, Cabeceras(stair));
        }

        // What the cuts have over the cabeceras is what the BOM counts with them, and the ends of a stair have none.
        [Fact]
        public void TheCelosiaOfTheRailingIsDrawnAndCounted()
        {
            var rack = Example();
            var grid = MezzanineTestKit.Grid(rack);
            int[] Over(MezzanineRack one, MezzanineViewKind kind, int number) => new[] { HeaderBlockRole.Horizontal, HeaderBlockRole.Diagonal }
                .Select(role => Pieces(one, kind, number, role).Count(piece => piece.ConnectionAnchor.Y > 336.5 + grid.Base)).ToArray();

            // The cut of cell 1: A, B and C end there; D and E start later. The one of cell 2: C has only its back post, D its whole cabecera. The last one: the five.
            Assert.Equal(new[] { "6,3", "2,2", "2,2", "0,1", "10,5" }, new[] { 1, 2, 3, 6, 12 }.Select(cut => string.Join(",", Over(rack, MezzanineViewKind.Section, cut))).ToArray());
            Assert.Equal(new[] { 2, 1 }, Over(rack, MezzanineViewKind.Lateral, rack.Lines[2].Id));
            Assert.Equal(new[] { 0, 0 }, Over(MezzanineTestKit.PostsOnly(Railed(rack, one => one with { Rise = 0 })), MezzanineViewKind.Section, 1));

            // The same cabeceras with more celosía: eleven ends of racks but the ones of a stair, and a diagonal in each post that rises alone.
            int Members(MezzanineRack one, bool diagonals) => MezzanineBom.Build(one, MezzanineTestKit.Catalog).Components.Where(it => it.Category == BomBuilder.Cabecera)
                .Sum(it => it.Quantity * it.Pieces.Where(piece => piece.Category == (diagonals ? BomBuilder.Diagonal : BomBuilder.Horizontal)).Sum(piece => piece.Quantity));
            var flat = Railed(rack, one => one with { Kind = MezzanineRailingKind.Posts, Rise = 0 });
            var braces = string.Concat(Enumerable.Range(1, 5).Select(line => Braces(rack, line)));
            Assert.Equal((10, 11), (braces.Count(one => one == 'c'), braces.Count(one => one is 'f' or 'b')));
            Assert.Equal((2 * 10, 10 + 11), (Members(rack, false) - Members(flat, false), Members(rack, true) - Members(flat, true)));
        }

        // A line with a hole in the middle starts twice: its mark goes on deciding where it starts again, with no wall beside it.
        [Fact]
        public void TheMarkOfALineInTwoStretchesDecidesWhileOneOfThemCanRise()
        {
            var rack = MezzanineEditing.WithFronts(Example() with { Accesses = Array.Empty<MezzanineAccess>() }, new[] { (1, 5), (1, 6) }, null);
            rack = MezzanineEditing.WithAisleEnds(rack, new[] { 1, 2, 3, 4, 5 }, MezzanineSide.Left, new[] { 0, 1, 2 }, MezzanineEnd.Wall);
            MezzanineRack Marked(bool isOn) => MezzanineTestKit.Line(rack, 1, line => line with { RailLeft = isOn });
            Assert.Equal((false, true, false), (MezzanineRules.HasRailing(Marked(true), 1, 0, Down), MezzanineRules.HasRailing(Marked(true), 1, 7, Down), MezzanineRules.HasRailing(Marked(false), 1, 7, Down)));
            Assert.Equal((true, true, false), (MezzanineRails.CanRise(rack, 1, MezzanineSide.Left), MezzanineRails.CanRise(rack, 1, MezzanineSide.Right), MezzanineRails.CanRise(rack, 2, MezzanineSide.Left)));
        }

        [Fact]
        public void AStairThatArrivesAtAWallIsSaid()
        {
            var rack = Example(); // the stair arrives at the left of the aisle between A and B, at Floor 1
            string[] Notices(MezzanineEnd end) => MezzanineRules.NoticesOf(Ends(rack, 2, end, MezzanineEnd.Wall)).ToArray();
            Assert.Equal(new[] { "«Escalera 1» llega al extremo izquierdo del pasillo entre A y B, donde el Piso 1 dice «Pared». Ahí solo se dibuja «Escalera 1»." }, Notices(MezzanineEnd.Wall));
            Assert.Single(Notices(MezzanineEnd.Elevator));
            Assert.Empty(Notices(MezzanineEnd.Railing));
            Assert.Empty(Notices(MezzanineEnd.Other));
            Assert.Empty(MezzanineRules.NoticesOf(MezzanineEditing.WithAisleEnds(rack, new[] { 2 }, MezzanineSide.Left, new[] { 1, 2 }, MezzanineEnd.Wall)));
        }

        // Between the levels there is no room for them, even where the type says that there is floor inside.
        [Fact]
        public void WhereThereAreLoadLevelsThereAreNoRails()
        {
            var rack = Example() with { Accesses = Array.Empty<MezzanineAccess>() };
            MezzanineRack Type(string id, Func<MezzanineFrontType, MezzanineFrontType> change) => MezzanineEditing.WithType(rack, id, change);
            var inside = Type("m2", type => type with { Inside = new[] { MezzanineInside.Yes, MezzanineInside.Yes, MezzanineInside.Automatic } });
            for (var floor = 0; floor < 3; floor++)
                Assert.Equal((Along(rack, 5, floor, Up), Along(rack, 5, floor, Down)), (Along(inside, 5, floor, Up), Along(inside, 5, floor, Down)));

            // A level with no larguero closes nothing: then the rail is at the face of the aisle.
            var empty = Type("m2", type => type with { Sections = type.Sections.Select(levels => (IReadOnlyList<MezzanineLevel>)levels.Select(level => level with { Beam = MezzanineBeam.None }).ToArray()).ToArray() });
            Assert.Equal(("--bb--bbb-bb", "----bb---b--"), (Along(empty, 5, 0, Up), Along(empty, 5, 0, Down)));

            // Levels lower than the rails at the side of nothing are said; between two aisles with floor nobody falls.
            Assert.Empty(MezzanineRules.NoticesOf(rack));
            var low = Type("m2", type => type with { Sections = type.Sections.Select(levels => (IReadOnlyList<MezzanineLevel>)levels.Take(1).ToArray()).ToArray() });
            var notices = MezzanineRules.NoticesOf(low);
            Assert.All(notices, notice => Assert.EndsWith("sus niveles quedan más bajos que el barandal, y entre ellos no se pone.", notice));
            Assert.Contains(notices, notice => notice.StartsWith("Línea E, celda 3 a 4, 7 a 9, 11 a 12: arriba del Piso 1 ", StringComparison.Ordinal));
            Assert.DoesNotContain(notices, notice => notice.StartsWith("Línea A,", StringComparison.Ordinal) || notice.Contains("Piso 3"));
            Assert.Empty(MezzanineRules.NoticesOf(MezzanineTestKit.PostsOnly(low)));

            // It is the railing of that floor: one as low as the levels has nothing over them, nor one with no largueros.
            Assert.Empty(MezzanineRules.NoticesOf(Leveled(low, one => one with { Top = 8 })));
            Assert.Empty(MezzanineRules.NoticesOf(Leveled(low, one => one with { BeamsBy = MezzanineRailBeams.None })));
        }

        // A gate over the cell opens where the floor of that side starts, which may be the other face of the first rack.
        [Fact]
        public void AGateOpensTheFaceWhereTheFloorStarts()
        {
            var rack = MezzanineEditing.RemoveLine(Example(), 0);
            rack = MezzanineEditing.WithType(rack, "pa", type => type with { Inside = new[] { MezzanineInside.No, MezzanineInside.No, MezzanineInside.No } });
            var gate = Assert.Single(rack.Accesses.Where(access => access.Side == MezzanineSide.Top)) with { At = 4 };
            Assert.Equal(("------------", "----b----b--"), (Along(rack with { Accesses = Array.Empty<MezzanineAccess>() }, 0, 1, Up), Along(rack with { Accesses = Array.Empty<MezzanineAccess>() }, 0, 1, Down)));
            Assert.Equal("---------b--", Along(rack with { Accesses = new[] { gate } }, 0, 1, Down));
            Assert.Equal("----b----b--", Along(rack with { Accesses = new[] { gate } }, 0, 0, Down)); // it is at Floor 2

            // Beside the floor of another structure there is nothing to open: the hole behind it stays closed.
            var beside = MezzanineEditing.WithAisleFloor(rack with { Accesses = new[] { gate } }, new[] { (0, 4) }, 1, true);
            Assert.Equal(("----b-------", "----b----b--"), (Along(beside, 0, 1, Up), Along(beside, 0, 1, Down)));
        }

        // ------------------------------------------------------------------ what it hangs from

        [Fact]
        public void EveryPostThatCarriesThemOverTheLastFloorRises()
        {
            foreach (var rack in new[] { Example(), MezzanineEditing.WithAisleFloor(Example(), new[] { (3, 6) }, 2, false), MezzanineTestKit.Line(Example(), 1, line => line with { RailLeft = false }) })
            {
                var top = rack.FloorCount - 1;
                for (var aisle = 1; aisle < rack.Lines.Count; aisle++)
                    foreach (var post in MezzanineRails.AislePosts(rack, aisle, top))
                        Assert.True(MezzanineRules.HasRailing(rack, aisle - 1, post, rack.Lines[aisle - 1].Kind == MezzanineLineKind.Posts ? Up : Down) && MezzanineRules.HasRailing(rack, aisle, post, Up));
                foreach (var (line, cell, face) in MezzanineRails.AlongAt(rack, top))
                    Assert.True(MezzanineRules.HasRailing(rack, line, cell, face) && MezzanineRules.HasRailing(rack, line, cell + 1, face));
            }
        }

        [Fact]
        public void WhatDoesNotFitIsSaid()
        {
            Assert.Empty(Errors(Example()));
            Assert.Equal("Barandal de los Pisos 1 a 3: no caben 12 largueros hasta 48 in del piso. Pon menos o súbelo.", Assert.Single(Errors(Leveled(Example(), one => one with { Separators = 12, Beams = 12 })))); // twelve separators do fit: they are lower
            Assert.Equal(2, Errors(Leveled(Example(), one => one with { Top = 8 })).Count);
            Assert.Contains("los postes deben subir al menos 50 in", Assert.Single(Errors(Railed(Example(), one => one with { Rise = 48 }))));
            Assert.Empty(Errors(Railed(Example(), one => one with { Rise = 50 })));
            Assert.Empty(Errors(Railed(MezzanineTestKit.PostsOnly(Leveled(Example(), one => one with { Beams = 12, Top = 8 })), one => one with { Rise = 0 }))); // only for the kind that has them

            // Each floor says its own; the posts only have to rise for the last one.
            var second = MezzanineEditing.WithRailLevel(Example(), 1, one => one with { Separators = 12, Beams = 2, Top = 40 });
            Assert.Equal("Barandal del Piso 2: no caben 12 separadores hasta 40 in del piso. Pon menos o súbelo.", Assert.Single(Errors(second)));
            Assert.Empty(Errors(Railed(MezzanineEditing.WithRailLevel(Example(), 2, one => one with { Top = 36 }), one => one with { Rise = 40 })));
            Assert.Single(Errors(Railed(MezzanineEditing.WithRailLevel(Example(), 1, one => one with { Top = 36 }), one => one with { Rise = 40 })));

            // The ones that brace say their clear, and the ground too.
            Assert.Equal("Barandal del Piso 3: los largueros no caben con un claro de 8 in. Súbelo.", // one alone, but inside the floor
                Assert.Single(Errors(Railed(MezzanineEditing.WithRailLevel(Example(), 2, one => new MezzanineRailLevel(0, MezzanineRailBeams.Bracing, 1, 48, 8)), one => one with { Rise = 8 }))));
            Assert.Equal("Barandal de la planta baja: los largueros no caben con un claro de 5 in. Súbelo.", Assert.Single(Errors(Ground(Example(), one => one with { Clear = 5 }))));
            Assert.Equal("Barandal de la planta baja y de los Pisos 1 a 3: no caben 12 largueros hasta 48 in del piso. Pon menos o súbelo.",
                Assert.Single(Errors(Ground(Leveled(Example(), one => one with { Beams = 12 }), one => one with { BeamsBy = MezzanineRailBeams.Railing, Beams = 12 }))));
            Assert.Equal("Barandal de la planta baja: los largueros llegan hasta el larguero del Piso 1. Baja su altura.", Assert.Single(Errors(Ground(Example(), one => one with { BeamsBy = MezzanineRailBeams.Railing, Top = 112 }))));
            Assert.Empty(Errors(Ground(MezzanineEditing.RemoveLine(Example(), 0), one => one with { Clear = 5 }))); // with no line of posts there are none

            var low = MezzanineEditing.WithFloor(Example(), 0, floor => floor with { Height = 20 }) with { Accesses = Array.Empty<MezzanineAccess>() };
            low = low with { Types = low.Types.Select(type => type with { Sections = type.Sections.Select(_ => (IReadOnlyList<MezzanineLevel>)Array.Empty<MezzanineLevel>()).ToArray() }).ToArray() };
            Assert.Contains("Barandal de la planta baja: los largueros no caben con un claro de 8 in. Súbelo.", Errors(Ground(low, one => one with { Clear = 8 }))); // its height is not what there is to change

            // Up to the larguero of the next floor, not through it.
            var tall = Errors(Railed(Leveled(Example(), one => one with { Top = 110 }), one => one with { Rise = 130 }));
            Assert.Equal(4, tall.Count); // separators and largueros of Floors 1 and 2
            Assert.Contains("Barandal del Piso 1: los separadores llegan hasta el larguero del Piso 2.", tall[0]);
            Assert.Empty(Errors(Railed(Leveled(Example(), one => one with { Top = 96 }), one => one with { Rise = 130 })));

            // Where a line is missing there is nothing to hang them from, and it is said; a railing of posts says only that the floor rests on one side.
            var alone = MezzanineEditing.WithAisleFloor(Example(), new[] { (4, 0) }, 0, true);
            Assert.EndsWith("el piso solo tiene apoyo de un lado. Donde falta la línea no lleva barandal.", Assert.Single(MezzanineRules.NoticesOf(alone)));
            Assert.EndsWith("el piso solo tiene apoyo de un lado.", Assert.Single(MezzanineRules.NoticesOf(MezzanineTestKit.PostsOnly(alone))));

            // Nothing hangs where nobody asked for it, so nothing is wrong.
            Assert.Empty(Errors(Railed(Leveled(Example(), one => one with { Top = 8 }), one => one with { Ends = false, LongFaces = false, Rise = 0 })));
            Assert.Empty(Errors(Railed(Leveled(Example(), one => one with { Separators = 0, BeamsBy = MezzanineRailBeams.None }), one => one with { Rise = 0 })));
            foreach (var broken in new Func<MezzanineRailLevel, MezzanineRailLevel>[]
                     {
                         one => one with { Separators = -1 }, one => one with { Separators = 13 }, one => one with { Beams = 0 }, one => one with { Beams = 13 }, one => one with { Top = 0 }, one => one with { Clear = 0 }, one => null,
                     })
                for (var floor = MezzanineRails.Ground; floor < 3; floor++) Assert.False(MezzanineRules.IsWhole(MezzanineEditing.WithRailLevel(Example(), floor, broken)));
            Assert.False(MezzanineRules.IsWhole(Ground(Example(), one => one with { Separators = 1 }))); // across an aisle of the ground one walks
            foreach (var broken in new Func<MezzanineRailing, MezzanineRailing>[] { one => one with { Levels = one.Levels.Skip(1).ToArray() }, one => one with { Levels = null }, one => one with { BeamPeralte = 0 }, one => one with { Beam = MezzanineBeam.None } })
                Assert.False(MezzanineRules.IsWhole(Railed(Example(), broken)));
        }

        // ------------------------------------------------------------------ drawn and counted

        private static IReadOnlyList<HeaderBlockInstance> Pieces(MezzanineRack rack, MezzanineViewKind kind, int number, HeaderBlockRole role) =>
            MezzanineViews.Build(new MezzanineAssembly(rack, MezzanineTestKit.Catalog), new MezzanineViewKey(kind, number)).Plan.Flatten().Instances.Where(piece => piece.Role == role).ToList();

        // The reinforcement of a single post ends where the cabecera does: over it, what is between a line of posts and the next one is 3 in more.
        [Theory]
        [InlineData(MezzanineSeparator.Formed)]
        [InlineData(MezzanineSeparator.Structural)]
        public void TheSeparatorsOfThePlansAndOfTheCutsAreTheOnesOfTheBom(MezzanineSeparator separator)
        {
            var rack = Railed(Example(), one => one with { Separator = separator });
            var grid = MezzanineTestKit.Grid(rack);
            int Ends(int aisle, int floor) => MezzanineRails.AislePosts(rack, aisle, floor).Count;
            var ends = Enumerable.Range(0, 3).Sum(floor => Enumerable.Range(1, 5).Sum(aisle => Ends(aisle, floor)));
            Assert.Equal(29, ends); // two per aisle and floor but the one of the stair
            Assert.Empty(Pieces(rack, MezzanineViewKind.Plan, 0, HeaderBlockRole.Separator));
            var plans = Enumerable.Range(1, 3).Select(floor => Pieces(rack, MezzanineViewKind.Plan, floor, HeaderBlockRole.Separator)).ToList();
            Assert.Equal(new[] { "38.4:9", "38.4:10", "38.4:8 41.4:2" }, plans.Select(Lengths).ToArray());

            // Each floor, three; over the last one, the two ends of the aisle beside the line of posts reach its posts.
            var counted = MezzanineBom.Build(rack, MezzanineTestKit.Catalog).Components.Where(one => one.Category == SelectiveBomBuilder.Separador).OrderBy(one => one.Length).ToList();
            Assert.Equal(new[] { (ends * 3 - 6, MezzanineCatalog.IdOf(separator), 38.4), (6, MezzanineCatalog.IdOf(separator), 41.4) }, counted.Select(one => (one.Quantity, one.ProfileId, one.Length)).ToArray());

            // A cut has the ones at either side of its cell between two lines it goes through: the ones of D, that starts at cell 2, are in its cut and not in the one of cell 1.
            var cuts = Enumerable.Range(1, 12).Select(cut => Pieces(rack, MezzanineViewKind.Section, cut, HeaderBlockRole.Separator)).ToList();
            Assert.Equal(new[] { "38.4:21 41.4:3", "38.4:9", "38.4:9", "", "", "", "", "", "", "", "", "38.4:42 41.4:3" }, cuts.Select(Lengths).ToArray());
            Assert.All(plans.Concat(cuts).SelectMany(pieces => pieces), piece => Assert.Equal(MezzanineCatalog.IdOf(separator), piece.PieceId));
            Assert.Empty(Pieces(rack, MezzanineViewKind.Lateral, rack.Lines[2].Id, HeaderBlockRole.Separator));
            var heights = Enumerable.Range(0, 3).SelectMany(floor => MezzanineRails.SeparatorYs(rack, grid, floor)).Select(y => Math.Round(y, 3)).ToHashSet();
            Assert.Equal(heights, cuts.SelectMany(pieces => pieces).Select(piece => Math.Round(piece.ConnectionAnchor.Y, 3)).ToHashSet());

            // Without reinforcement the line of posts is 3 in deep, and all of them are equal; one that ends in the middle of a floor leaves two lengths there.
            MezzanineRack Reinforced(double height) => rack with { Posts = rack.Posts.Select(frame => frame with { WholeReinforcement = false, Reinforcement = height }).ToArray() };
            var bare = Reinforced(0);
            Assert.Equal(new[] { "38.4:9", "38.4:10", "38.4:10" }, Enumerable.Range(1, 3).Select(floor => Lengths(Pieces(bare, MezzanineViewKind.Plan, floor, HeaderBlockRole.Separator))).ToArray());
            var middle = Reinforced(MezzanineRails.SeparatorYs(rack, grid, 0)[1]);
            Assert.Equal("38.4:9 41.4:2", Lengths(Pieces(middle, MezzanineViewKind.Plan, 1, HeaderBlockRole.Separator)));
            Assert.Equal((2 * 1 + 2 * 3 + 2 * 3, 41.4), MezzanineBom.Build(middle, MezzanineTestKit.Catalog).Components.Where(one => one.Category == SelectiveBomBuilder.Separador).OrderBy(one => one.Length).Select(one => (one.Quantity, one.Length)).Last());

            // Where only the last post has no reinforcement, the cut of its cell has the ones of that post, and it is not the one of a cell like it.
            var (reinforced, other) = (rack with { Accesses = Array.Empty<MezzanineAccess>() }, rack.Posts[0] with { Id = "otro", Name = "Otro", WholeReinforcement = false });
            var last = MezzanineEditing.WithLine(reinforced with { Posts = new[] { rack.Posts[0], other } }, 0, line => line with { OtherPosts = new[] { 13 }, OtherFrameId = "otro" });
            Assert.Equal(("38.4:42 41.4:3", "38.4:36 41.4:9"), (Lengths(Pieces(reinforced, MezzanineViewKind.Section, 12, HeaderBlockRole.Separator)), Lengths(Pieces(last, MezzanineViewKind.Section, 12, HeaderBlockRole.Separator))));

            // Two racks of one front: equal cuts with equal posts. With another post at the last side, its cut has the separators of both, each from its own post.
            MezzanineRack Two(MezzanineRack one) => one with { Lines = one.Lines.Select((line, at) => line with { Cells = line.Cells.Select((_, cell) => cell is not (9 or 11) ? null : at == 0 ? MezzanineRack.PostCell : "m1").ToArray() }).ToArray() };
            Assert.Equal("9,11", string.Join(" ", MezzanineViews.CutsOf(Two(reinforced)).Select(same => string.Join(",", same))));
            Assert.Equal("9 11", string.Join(" ", MezzanineViews.CutsOf(Two(last)).Select(same => string.Join(",", same))));
            Assert.Equal(("38.4:42 41.4:3", "38.4:42 41.4:9"), (Lengths(Pieces(Two(last), MezzanineViewKind.Section, 10, HeaderBlockRole.Separator)), Lengths(Pieces(Two(last), MezzanineViewKind.Section, 12, HeaderBlockRole.Separator))));

            static string Lengths(IReadOnlyList<HeaderBlockInstance> pieces) => string.Join(" ", pieces.GroupBy(piece => Math.Round(piece.DynamicParameters[SelectiveRackDefaults.LengthParam], 3)).OrderBy(same => same.Key).Select(same => same.Key + ":" + same.Count()));
        }

        // What closes a rack is in the cut of its end, so that cut is not the one of the cell beside it.
        [Fact]
        public void ACutWithTheEndOfARackIsNotEqualToOneWithoutIt()
        {
            var rack = Railed(MezzanineTestKit.Line(Example() with { Accesses = Array.Empty<MezzanineAccess>() }, 2, line => line with { Cells = line.Cells.Select(_ => "pa").ToArray(), RailLeft = false, RailRight = false }), one => one with { LongFaces = false });
            string Cuts(MezzanineRack one) => string.Join(" ", MezzanineViews.CutsOf(one).Select(group => string.Join(",", group)));
            int Braces(MezzanineRack one, int cut) => Pieces(one, MezzanineViewKind.Section, cut + 1, HeaderBlockRole.Diagonal).Count - Pieces(Railed(one, it => it with { Kind = MezzanineRailingKind.Posts, Rise = 0 }), MezzanineViewKind.Section, cut + 1, HeaderBlockRole.Diagonal).Count;
            var alone = rack with { Lines = new[] { rack.Lines[2] }, Aisles = new[] { rack.Aisles[0], rack.Aisles[6] } };
            Assert.Equal(("0,1,2,3,4,5,6,7,8,9,10,11", 0), (Cuts(alone), Braces(alone, 0)));
            var marked = MezzanineTestKit.Line(alone, 0, line => line with { RailLeft = true });
            Assert.Equal(("0 1,2,3,4,5,6,7,8,9,10,11", 1, 0), (Cuts(marked), Braces(marked, 0), Braces(marked, 1)));

            // Both ends are equal; a stair opens one of them, whose posts go on rising.
            var both = MezzanineTestKit.Line(marked, 0, line => line with { RailRight = true });
            Assert.Equal(("0,11 1,2,3,4,5,6,7,8,9,10", 1, 1), (Cuts(both), Braces(both, 0), Braces(both, 11)));
            foreach (var (side, left, right) in new[] { (MezzanineSide.Left, 0, 1), (MezzanineSide.Right, 1, 0) })
            {
                var stair = both with { Accesses = new[] { Example().Accesses[0] with { Side = side, InAisle = false, At = 0, From = 2, To = 3 } } };
                Assert.Equal(("0 1,2,3,4,5,6,7,8,9,10 11", left, right), (Cuts(stair), Braces(stair, 0), Braces(stair, 11)));
            }

            // A rack of one front has both of its ends in one cut, one behind the other.
            Assert.Equal(1, Braces(MezzanineEditing.WithSpan(both, 0, 4, 1), 4));
            Assert.Equal("0,2,11 3,4,5,6,7,8,9,10", Cuts(MezzanineEditing.WithFronts(both, new[] { (0, 1) }, null)));
        }

        // Where one post of a cabecera rises at one side of a cell and the other one at the other side, the cut has both diagonals; with a celosía, only that.
        [Fact]
        public void ACutHasWhatTiesThePostsAtEitherSideOfItsCell()
        {
            var rack = Example() with { Accesses = Array.Empty<MezzanineAccess>() };
            foreach (var line in Enumerable.Range(1, 5))
                for (var cell = 0; cell < 12; cell++)
                {
                    if (!MezzanineRules.Has(rack, line, cell)) continue;
                    var sides = new[] { cell, cell + 1 }.Select(post => MezzanineRails.BraceAt(rack, line, post)).Where(brace => brace != MezzanineBrace.None).Distinct().ToList();
                    var alone = rack with { Accesses = Array.Empty<MezzanineAccess>() };
                    var (at, depth) = (new MezzanineAssembly(alone, MezzanineTestKit.Catalog).LineYs[line], rack.Lines[line].Depth);
                    var over = Pieces(alone, MezzanineViewKind.Section, cell + 1, HeaderBlockRole.Diagonal).Count(piece => piece.ConnectionAnchor.Y > 336 && piece.ConnectionAnchor.X > at - 1 && piece.ConnectionAnchor.X < at + depth + 1);
                    Assert.Equal((line, cell, sides.Contains(MezzanineBrace.Celosia) ? 1 : sides.Count), (line, cell, over));
                }
        }

        [Fact]
        public void TheLarguerosOfTheFrontsAreTheOnesOfTheBom()
        {
            var rack = Railed(Example(), one => one with { Beam = MezzanineBeam.Inverted, BeamPeralte = 3.5 });
            var posts = MezzanineTestKit.PostsOnly(rack);
            int Drawn(MezzanineRack one) => one.Lines.Sum(line => MezzanineViews.KindsOf(line.Kind).Where(kind => kind == MezzanineViewKind.FrontUp || kind == MezzanineViewKind.FrontDown)
                .Sum(kind => Pieces(one, kind, line.Id, HeaderBlockRole.Beam).Count));
            var rails = Enumerable.Range(0, 3).Sum(floor => MezzanineRails.AlongAt(rack, floor).Count());
            Assert.Equal(12 + 11 + 12 + 3 + 3 + 1 + 1 + 10, rails);
            var all = 3 * rails + 2 * 12; // three over each floor, and the two of the ground in the line of posts
            Assert.Equal(all, Drawn(rack) - Drawn(posts));

            var entries = MezzanineBom.EntriesOf(new MezzanineAssembly(rack, MezzanineTestKit.Catalog)).Where(entry => entry.Component.Category == SelectiveBomBuilder.Beam).ToList();
            var ends = entries.Where(entry => entry.Group == MezzanineBomGroup.EndsAndAccesses).Select(entry => entry.Component).ToList();
            Assert.Equal(all, ends.Sum(one => one.Quantity));
            Assert.All(ends, one => Assert.Equal(MezzanineCatalog.InvertedBeamId, one.ProfileId));
            int Count(MezzanineRack one) => MezzanineBom.Build(one, MezzanineTestKit.Catalog).Components.Where(it => it.Category == SelectiveBomBuilder.Beam).Sum(it => it.Quantity);
            Assert.Equal(all, Count(rack) - Count(posts));
            Assert.Equal(2 * 12 + 2 * 12, Count(Leveled(Ground(Railed(rack, one => one with { LongFaces = false }), one => one with { Clear = 36 }), one => one with { BeamsBy = MezzanineRailBeams.None })) - Count(posts) + 12); // with neither the faces nor the floors, the three of the ground stay

            // The load levels of a plan stay the same: the rails are a line, as they have other heights.
            for (var plan = 0; plan <= 3; plan++)
            {
                Assert.Equal(Pieces(posts, MezzanineViewKind.Plan, plan, HeaderBlockRole.Beam).Count, Pieces(rack, MezzanineViewKind.Plan, plan, HeaderBlockRole.Beam).Count);
                int Lines(MezzanineRack one) => MezzanineViews.Build(new MezzanineAssembly(one, MezzanineTestKit.Catalog), new MezzanineViewKey(MezzanineViewKind.Plan, plan)).Shapes.Count(shape => shape.Kind == MezzanineShapeKind.Railing && !shape.IsArea);
                Assert.Equal((plan, MezzanineRails.AlongAt(rack, plan - 1).Count()), (plan, Lines(rack) - Lines(posts)));
            }
        }

        // ------------------------------------------------------------------ the single posts

        // Reinforced all along, as they are alone: in the plans and the elevations, and the BOM says it.
        [Fact]
        public void TheSinglePostsAreReinforced()
        {
            var rack = Example();
            var assembly = new MezzanineAssembly(rack, MezzanineTestKit.Catalog);
            Assert.Equal((6.0, 32.68), (assembly.DepthOf(0), assembly.DepthOf(1)));
            Assert.Equal(6 + 38.4, assembly.LineYs[1], 6); // the aisle is measured from the reinforcement
            Assert.Equal(Enumerable.Repeat(340.0, 13), Enumerable.Range(0, 13).Select(post => MezzanineRules.SingleReinforcementAt(rack, 0, post, assembly.Height)));
            Assert.Empty(MezzanineRules.NoticesOf(rack));

            MezzanineRack Reinforced(double height) => rack with { Posts = rack.Posts.Select(frame => frame with { WholeReinforcement = false, Reinforcement = height }).ToArray() };
            int[] Plans(MezzanineRack one) => Enumerable.Range(0, 4).Select(plan => Pieces(one, MezzanineViewKind.Plan, plan, HeaderBlockRole.Post).Count).ToArray();
            string Posts(MezzanineRack one) => string.Join("; ", MezzanineBom.Build(one, MezzanineTestKit.Catalog).Components.Where(it => it.Category == MezzanineBom.SinglePost).Select(it => it.Quantity + " " + it.Description));
            foreach (var (height, plans, text, isSaid) in new[] { (0.0, 0, "340\" · ", true), (150.0, 2, "340\" reforzado hasta 150\" · ", true), (110.0, 1, "340\" reforzado hasta 110\" · ", true), (338.0, 4, "340\" reforzado hasta 338\" · ", false), (340.0, 4, "340\" reforzado · ", false) })
            {
                var one = Reinforced(height);
                var bare = Plans(Reinforced(0));
                Assert.Equal((height, string.Join(",", Enumerable.Range(0, 4).Select(plan => plan < plans ? 13 : 0))), (height, string.Join(",", Plans(one).Zip(bare, (with, without) => with - without))));
                Assert.Contains(text, Posts(one));
                Assert.Equal((height, isSaid ? 1 : 0), (height, MezzanineRules.NoticesOf(one).Count));
                Assert.Equal((height, height > 0 ? 6.0 : 3.0), (height, MezzanineRules.DepthOf(one, 0)));
                Assert.Equal((height, height > 0 ? 1 : 0), (height, Pieces(one, MezzanineViewKind.Section, 1, HeaderBlockRole.Post).Count - Pieces(Reinforced(0), MezzanineViewKind.Section, 1, HeaderBlockRole.Post).Count));
            }

            // One reinforced post makes the line as deep as it, where the line has a post; one that nobody uses is not said.
            var bare0 = Reinforced(0);
            var two = bare0 with { Posts = bare0.Posts.Append(rack.Posts[0] with { Id = "otro", Name = "Otro" }).ToArray() };
            MezzanineRack Other(int cells) => MezzanineEditing.WithLine(two, 0, line => line with { OtherFrameId = "otro", OtherPosts = new[] { 13 }, Cells = line.Cells.Select((id, cell) => cell < cells ? id : null).ToArray() });
            Assert.Equal((6.0, 3.0), (MezzanineRules.DepthOf(Other(12), 0), MezzanineRules.DepthOf(Other(10), 0)));
            Assert.Empty(MezzanineRules.NoticesOf(rack with { Posts = rack.Posts.Append(rack.Posts[0] with { Id = "otro", Name = "Otro", WholeReinforcement = false }).ToArray() }));

            // In the plan it is behind its post, as deep as it is.
            var first = Pieces(rack, MezzanineViewKind.Plan, 3, HeaderBlockRole.Post).Where(piece => piece.Insertion.Y > -5).Select(piece => (Math.Round(piece.Insertion.X, 3), Math.Round(piece.Insertion.Y, 3))).ToHashSet();
            Assert.Equal(assembly.PostXs.SelectMany(x => new[] { (Math.Round(x, 3), 0.0), (Math.Round(x, 3), -3.0) }).ToHashSet(), first);
        }
    }
}
