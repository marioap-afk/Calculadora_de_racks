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
    /// I-78 (Lote 5, ADR-0077): the rails of the railing: separators across the ends of the aisles and between the two posts of a cabecera over the last floor, and
    /// largueros along the lines, the first as close to the floor as its cover and the troqueles leave, the last at the height asked; drawn, cut and counted the same.
    /// </summary>
    public class MezzanineRailsTests
    {
        private const MezzanineFace Up = MezzanineFace.Up;
        private const MezzanineFace Down = MezzanineFace.Down;

        private static MezzanineRack Example() => MezzanineTestKit.Example();

        private static MezzanineRack Railed(MezzanineRack rack, Func<MezzanineRailing, MezzanineRailing> change) => rack with { Railing = change(rack.Railing) };

        private static MezzanineRack Aisle(MezzanineRack rack, int aisle, Func<MezzanineAisle, MezzanineAisle> change) => MezzanineEditing.WithAisle(rack, aisle, change);

        private static MezzanineRack Ends(MezzanineRack rack, int aisle, MezzanineEnd left, MezzanineEnd right) => MezzanineTestKit.Ends(rack, aisle, left, right);

        private static string Along(MezzanineRack rack, int line, int floor, MezzanineFace face) =>
            string.Concat(Enumerable.Range(0, rack.CellCount).Select(cell => MezzanineRails.IsAlong(rack, line, cell, floor, face) ? 'b' : '-'));

        private static IReadOnlyList<string> Errors(MezzanineRack rack) => MezzanineRules.ErrorsOf(rack, MezzanineTestKit.Catalog);

        // ------------------------------------------------------------------ how high

        // The standard: three, with the first as low as it goes, one in the middle and the third at 48 in.
        [Theory]
        [InlineData(MezzanineSeparator.Formed, 0.6875, 3.0835)]
        [InlineData(MezzanineSeparator.Structural, 1.0, 5.0)]
        public void TheStandardIsThreeFromTheFloorTo48(MezzanineSeparator separator, double below, double above)
        {
            var rack = Railed(Example(), one => one with { Separator = separator });
            Assert.Equal((MezzanineRailingKind.Rails, 3, 48.0), (rack.Railing.Kind, rack.Railing.Rails, rack.Railing.Top));
            var grid = MezzanineTestKit.Grid(rack);
            for (var floor = 0; floor < rack.FloorCount; floor++)
            {
                var walked = MezzanineRules.WalkedY(rack, grid, floor);
                Assert.Equal(MezzanineRules.FloorY(rack, grid, floor) + 4.9375 + 1.5, walked, 6); // over the larguero, its cover
                foreach (var (ys, first, under, over) in new[] { (MezzanineRails.SeparatorYs(rack, grid, floor), grid.SeparatorBase, below, above), (MezzanineRails.BeamYs(rack, grid, floor), grid.Base, 1.0625, 4.9375) })
                {
                    Assert.Equal(3, ys.Count);
                    Assert.All(ys, y => Assert.Equal(0, Math.IEEERemainder(y - first, grid.Pitch), 6)); // each in a troquel
                    Assert.InRange(ys[0] - under - walked, -1e-9, grid.Pitch - 1e-9); // over the cover, and the troquel below is not
                    Assert.InRange(ys[2] + over - walked - 48, -grid.Pitch / 2, grid.Pitch / 2);
                    Assert.InRange(ys[1] - (ys[0] + ys[2]) / 2, -grid.Pitch / 2, grid.Pitch / 2);
                }
            }

            var edges = MezzanineRails.EdgesOf(rack, grid);
            Assert.Equal(separator == MezzanineSeparator.Formed ? new[] { 4.2, 26.2, 48.2 } : new[] { 6.1, 28.1, 48.1 }, edges.Separators.Select(edge => Math.Round(edge, 1)).ToArray());
            Assert.Equal(new[] { 6.5, 28.5, 48.5 }, edges.Beams.Select(edge => Math.Round(edge, 1)).ToArray());
        }

        [Fact]
        public void TheyMayBeMoreAndHigher()
        {
            var grid = MezzanineTestKit.Grid(Example());
            double[] Edges(int rails, double top) => MezzanineRails.EdgesOf(Railed(Example(), one => one with { Rails = rails, Top = top }), grid).Separators.Select(edge => Math.Round(edge, 1)).ToArray();
            Assert.Equal(new[] { 48.2 }, Edges(1, 48)); // one alone is the one that holds
            Assert.Equal(new[] { 4.2, 48.2 }, Edges(2, 48));
            Assert.Equal(new[] { 4.2, 18.2, 32.2, 46.2, 60.2 }, Edges(5, 60));
            Assert.Equal(new[] { 4.2, 48.2, 90.2 }, Edges(3, 90));

            // The tube is lower over its hole than the others: it goes one troquel higher to be at the same height.
            var tube = MezzanineRails.EdgesOf(Railed(Example(), one => one with { Beam = MezzanineBeam.Tube }), grid).Beams.Select(edge => Math.Round(edge, 1)).ToArray();
            Assert.Equal(new[] { 4.8, 26.8, 48.8 }, tube);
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

        private static string Closed(MezzanineRack rack, int line) => string.Join(",", Enumerable.Range(0, rack.CellCount + 1).Where(post => MezzanineRails.IsFrameClosed(rack, line, post)));

        // Over the last floor there is no celosía between the two posts of a cabecera: the end of each rack is closed like the one of an aisle.
        [Fact]
        public void TheEndOfEachRackIsClosedOverTheLastFloor()
        {
            var rack = Example() with { Accesses = Array.Empty<MezzanineAccess>() }; // a line of posts and five racks; D starts at cell 2 and E at cell 3
            Assert.Equal(new[] { "", "0,12", "0,12", "0,12", "1,12", "2,12" }, Enumerable.Range(0, 6).Select(line => Closed(rack, line)).ToArray());

            // As its posts: with the mark of its line, and not with a wall or another mezzanine behind.
            Assert.Equal("12", Closed(MezzanineTestKit.Line(rack, 2, line => line with { RailLeft = false }), 2));
            Assert.Equal("0", Closed(MezzanineTestKit.Line(rack, 2, line => line with { RailRight = false }), 2));
            Assert.Equal("0,12", Closed(Ends(rack, 2, MezzanineEnd.Wall, MezzanineEnd.Door), 2));
            Assert.Equal("12", Closed(Ends(Ends(rack, 2, MezzanineEnd.Wall, MezzanineEnd.Door), 3, MezzanineEnd.Mezzanine, MezzanineEnd.Elevator), 2));
            Assert.All(new[] { Railed(rack, one => one with { Ends = false }), MezzanineTestKit.PostsOnly(rack), MezzanineTestKit.Line(rack, 2, line => line with { Depth = 6 }) }, one => Assert.Equal("", Closed(one, 2)));

            // Where it has no floor inside nobody walks, and load levels close it.
            MezzanineRack Type(string id, Func<MezzanineFrontType, MezzanineFrontType> change) => MezzanineEditing.WithType(rack, id, change);
            var id = rack.Lines[2].Cells[0];
            Assert.DoesNotContain(MezzanineRails.IsFrameClosed(Type(id, type => type with { Inside = type.Inside.Select(_ => MezzanineInside.No).ToArray() }), 2, 0), new[] { true });
            Assert.DoesNotContain(MezzanineRails.IsFrameClosed(Type(id, type => type with { Sections = type.Sections.Take(3).Append(type.Sections[0]).ToArray() }), 2, 0), new[] { true });

            // A stair or a gate beside a line leaves its end open when it gets to the last floor.
            MezzanineRack With(MezzanineSide side, int line, int from, int to, bool inAisle = false) =>
                rack with { Accesses = new[] { Example().Accesses[0] with { Side = side, At = line, From = from, To = to, InAisle = inAisle } } };
            Assert.Equal(("12", "0", "0,12", "0,12"), (Closed(With(MezzanineSide.Left, 2, 0, 3), 2), Closed(With(MezzanineSide.Right, 2, 2, 3), 2), Closed(With(MezzanineSide.Left, 2, 0, 2), 2), Closed(With(MezzanineSide.Left, 1, 0, 3), 2)));
            Assert.Equal(("12", "0,12"), (Closed(With(MezzanineSide.Left, 4, 0, 3), 4), Closed(With(MezzanineSide.Left, 2, 0, 3, inAisle: true), 2)));
        }

        // In the middle of a rack, the floor inside ends where a front has none: both sides of that hole are closed, whatever the marks of the line say.
        [Fact]
        public void TheSidesOfAHoleInsideARackAreClosed()
        {
            var rack = Example() with { Accesses = Array.Empty<MezzanineAccess>() };
            rack = MezzanineEditing.WithFronts(MezzanineTestKit.Line(rack, 2, line => line with { RailLeft = false, RailRight = false }), new[] { (2, 4), (2, 5) }, "pa");
            var hole = MezzanineEditing.WithType(rack, "pa", type => type with { Inside = new[] { MezzanineInside.Yes, MezzanineInside.Yes, MezzanineInside.No } });
            Assert.Equal(("", "4,6,9,10"), (Closed(rack, 2), Closed(hole, 2))); // it had another passage already
            Assert.All(new[] { 4, 6, 9, 10 }, post => Assert.True(MezzanineRules.HasRailing(hole, 2, post, Up) && MezzanineRules.HasRailing(hole, 2, post, Down)));
            Assert.True(MezzanineRules.HasRailing(Railed(hole, one => one with { LongFaces = false }), 2, 4, Up)); // for them alone
            Assert.Empty(Errors(hole));

            // A line with a front missing starts again after it, with its mark; a stair arrives at the end of the line, not there.
            var gap = MezzanineEditing.WithFronts(Example() with { Accesses = new[] { Example().Accesses[0] with { InAisle = false, At = 2, To = 3 } } }, new[] { (2, 6) }, null);
            Assert.Equal("6,7,12", Closed(gap, 2));
            Assert.Equal("6,12", Closed(MezzanineTestKit.Line(gap, 2, line => line with { RailLeft = false }), 2));
        }

        // A cabecera higher than the last floor closes with its own celosía as far as it goes.
        [Fact]
        public void AHighCabeceraLeavesOnlyTheSeparatorsOverIt()
        {
            var grid = MezzanineTestKit.Grid(Example());
            var walked = MezzanineRules.WalkedY(Example(), grid, 2);
            int[] Over(double height)
            {
                var rack = Example();
                rack = rack with { Frames = rack.Frames.Select(frame => frame with { AutoHeight = height <= 0, Height = Math.Max(1, height) }).ToArray() };
                Assert.Empty(Errors(rack));
                var all = MezzanineRails.SeparatorYs(rack, grid, 2);
                var ys = MezzanineRails.FrameYs(new MezzanineAssembly(rack, MezzanineTestKit.Catalog), 2, 0);
                Assert.Equal(all.Skip(3 - ys.Count), ys);
                var drawn = Pieces(rack, MezzanineViewKind.Plan, 3, HeaderBlockRole.Separator).Count;
                return new[] { ys.Count, drawn };
            }

            Assert.Equal(new[] { 3, 20 }, Over(0)); // the ten ends of the aisles, and the ten of the racks
            Assert.Equal(new[] { 3, 20 }, Over(Math.Ceiling(walked) + 2)); // the posts pass the lowest one, but not the celosía, which ends under the floor
            Assert.Equal(new[] { 2, 20 }, Over(Math.Ceiling(walked) + 10));
            Assert.Equal(new[] { 1, 20 }, Over(Math.Ceiling(walked) + 30));
            Assert.Equal(new[] { 0, 10 }, Over(Math.Ceiling(walked) + 60));
            Assert.Empty(MezzanineRails.FrameYs(new MezzanineAssembly(Example(), MezzanineTestKit.Catalog), 2, 5));

            // With none left over it, nothing asks its posts to rise; the one the celosía leaves over it, as it passes the end of the post, does.
            var tall = Railed(Enumerable.Range(1, 5).Aggregate(Example(), (rack, aisle) => Ends(rack, aisle, MezzanineEnd.Other, MezzanineEnd.Other)), one => one with { LongFaces = false, Rise = 0, Separator = MezzanineSeparator.Structural });
            IReadOnlyList<string> At(double height) => Errors(tall with { Frames = tall.Frames.Select(frame => frame with { AutoHeight = false, Height = height }).ToArray() });
            Assert.Empty(At(389));
            Assert.Contains("los postes deben subir al menos 2 in", Assert.Single(At(388)));
        }

        // A post holds the separator of the aisle and the one inside its cabecera by the same hole, each at one side of it: neither goes through the other.
        [Fact]
        public void TheSeparatorInsideACabeceraTakesTheOtherHalfOfItsPosts()
        {
            var rack = Example();
            var assembly = new MezzanineAssembly(rack, MezzanineTestKit.Catalog);
            var pieces = Pieces(rack, MezzanineViewKind.Plan, 3, HeaderBlockRole.Separator).ToLookup(piece => piece.MirroredY);
            Assert.Equal((10, 10), (pieces[false].Count(), pieces[true].Count()));
            foreach (var (mirrored, side) in new[] { (false, -1), (true, 1) })
                Assert.All(pieces[mirrored], piece =>
                {
                    var post = assembly.PostXs.OrderBy(x => Math.Abs(x - piece.ConnectionAnchor.X)).First();
                    Assert.Equal(side * 1.5, piece.ConnectionAnchor.X - post, 6); // the posts are 3 in wide
                    Assert.Equal(side * 0.0747, piece.Insertion.X - piece.ConnectionAnchor.X, 6);
                });
            var shared = pieces[false].Select(piece => (X: Math.Round(piece.ConnectionAnchor.X + 1.5, 3), Y: Math.Round(piece.ConnectionAnchor.Y, 3))).ToHashSet();
            Assert.Contains(pieces[true], piece => shared.Contains((Math.Round(piece.ConnectionAnchor.X - 1.5, 3), Math.Round(piece.ConnectionAnchor.Y - (32.68 - 2 * 0.875), 3))));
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
            Assert.Contains("no caben 12 largueros hasta 48 in", Assert.Single(Errors(Railed(Example(), one => one with { Rails = 12 })))); // twelve separators do fit: they are lower
            Assert.Equal(2, Errors(Railed(Example(), one => one with { Top = 8 })).Count);
            Assert.Contains("los postes deben subir al menos 50 in", Assert.Single(Errors(Railed(Example(), one => one with { Rise = 48 }))));
            Assert.Empty(Errors(Railed(Example(), one => one with { Rise = 50 })));
            Assert.Empty(Errors(Railed(MezzanineTestKit.PostsOnly(Example()), one => one with { Rise = 0, Rails = 12, Top = 8 }))); // only for the kind that has them

            // Only at the ends of the racks: with nothing across the aisles nor along the lines, they ask for the same.
            var racks = Railed(Enumerable.Range(1, 5).Aggregate(Example(), (rack, aisle) => Ends(rack, aisle, MezzanineEnd.Other, MezzanineEnd.Other)), one => one with { LongFaces = false });
            Assert.Empty(Errors(racks));
            Assert.Contains("los postes deben subir al menos 50 in", Assert.Single(Errors(Railed(racks, one => one with { Rise = 49 }))));
            Assert.Empty(Errors(Railed(racks, one => one with { Rise = 50 })));
            Assert.Contains("no caben 12 separadores hasta 40 in", Assert.Single(Errors(Railed(racks, one => one with { Rails = 12, Top = 40 }))));

            // Up to the larguero of the next floor, not through it.
            var tall = Errors(Railed(Example(), one => one with { Top = 110, Rise = 130 }));
            Assert.Equal(4, tall.Count); // separators and largueros of Floors 1 and 2
            Assert.Contains("Barandal del Piso 1: los separadores llegan hasta el larguero del Piso 2.", tall[0]);
            Assert.Empty(Errors(Railed(Example(), one => one with { Top = 96, Rise = 130 })));

            // Where a line is missing there is nothing to hang them from, and it is said; a railing of posts says only that the floor rests on one side.
            var alone = MezzanineEditing.WithAisleFloor(Example(), new[] { (4, 0) }, 0, true);
            Assert.EndsWith("el piso solo tiene apoyo de un lado. Donde falta la línea no lleva barandal.", Assert.Single(MezzanineRules.NoticesOf(alone)));
            Assert.EndsWith("el piso solo tiene apoyo de un lado.", Assert.Single(MezzanineRules.NoticesOf(MezzanineTestKit.PostsOnly(alone))));

            // Nothing hangs where nobody asked for it, so nothing is wrong.
            Assert.Empty(Errors(Railed(Example(), one => one with { Ends = false, LongFaces = false, Top = 8, Rise = 0 })));
            foreach (var broken in new Func<MezzanineRailing, MezzanineRailing>[] { one => one with { Rails = 0 }, one => one with { Rails = 13 }, one => one with { Top = 0 }, one => one with { BeamPeralte = 0 }, one => one with { Beam = MezzanineBeam.None } })
                Assert.False(MezzanineRules.IsWhole(Railed(Example(), broken)));
        }

        // ------------------------------------------------------------------ drawn and counted

        private static IReadOnlyList<HeaderBlockInstance> Pieces(MezzanineRack rack, MezzanineViewKind kind, int number, HeaderBlockRole role) =>
            MezzanineViews.Build(new MezzanineAssembly(rack, MezzanineTestKit.Catalog), new MezzanineViewKey(kind, number)).Plan.Flatten().Instances.Where(piece => piece.Role == role).ToList();

        [Theory]
        [InlineData(MezzanineSeparator.Formed, 29.18, 0.875)]
        [InlineData(MezzanineSeparator.Structural, 26.68, 3)]
        public void TheSeparatorsOfThePlansAndOfTheCutsAreTheOnesOfTheBom(MezzanineSeparator separator, double inside, double start)
        {
            var rack = Railed(Example(), one => one with { Separator = separator });
            var grid = MezzanineTestKit.Grid(rack);
            var ends = Enumerable.Range(0, 3).Sum(floor => Enumerable.Range(1, 5).Sum(aisle => MezzanineRails.AislePosts(rack, aisle, floor).Count));
            Assert.Equal(29, ends); // two per aisle and floor but the one of the stair
            Assert.Empty(Pieces(rack, MezzanineViewKind.Plan, 0, HeaderBlockRole.Separator));
            var plans = Enumerable.Range(1, 3).SelectMany(floor => Pieces(rack, MezzanineViewKind.Plan, floor, HeaderBlockRole.Separator)).ToList();
            Assert.Equal(ends + 10, plans.Count); // and the two ends of the five racks, over the last floor

            // 38.4 in from line to line; inside a cabecera of 32.68 in, from the hole of a post to the one of the other (the formed) or from face to face.
            var counted = MezzanineBom.Build(rack, MezzanineTestKit.Catalog).Components.Where(one => one.Category == SelectiveBomBuilder.Separador).ToList();
            Assert.Equal(new[] { (ends * 3, MezzanineCatalog.IdOf(separator), 38.4), (30, MezzanineCatalog.IdOf(separator), inside) }, counted.Select(one => (one.Quantity, one.ProfileId, one.Length)).ToArray());
            Assert.Equal(new[] { 0, 0, 10 }, Enumerable.Range(1, 3).Select(floor => Pieces(rack, MezzanineViewKind.Plan, floor, HeaderBlockRole.Separator).Count(piece => Length(piece) == inside)).ToArray());
            var assembly = new MezzanineAssembly(rack, MezzanineTestKit.Catalog);
            Assert.Equal(assembly.LineYs.Skip(1).Select(y => Math.Round(y + start, 3)).ToHashSet(), plans.Where(piece => Length(piece) == inside).Select(piece => Math.Round(-piece.ConnectionAnchor.Y, 3)).ToHashSet());
            Assert.Equal(start, separator == MezzanineSeparator.Formed ? (32.68 - inside) / 4 : (32.68 - inside) / 2, 6);

            // A cut has the ones at either side of its cell between two lines it goes through: the ones of D, that starts at cell 2, are in its cut and not in the one of cell 1.
            var cuts = Enumerable.Range(1, 12).SelectMany(cut => Pieces(rack, MezzanineViewKind.Section, cut, HeaderBlockRole.Separator)).ToList();
            Assert.Equal(new[] { 24 + 9, 9 + 3, 9 + 3, 0, 0, 0, 0, 0, 0, 0, 0, 45 + 15 }, Enumerable.Range(1, 12).Select(cut => Pieces(rack, MezzanineViewKind.Section, cut, HeaderBlockRole.Separator).Count).ToArray());
            Assert.All(plans.Concat(cuts), piece => Assert.True(piece.PieceId == MezzanineCatalog.IdOf(separator) && Length(piece) is double length && (length == 38.4 || length == inside)));
            Assert.Equal(30, cuts.Count(piece => Length(piece) == inside));

            // The side of a line has its own: the ones of E, at its fullest front, are in the cut of its end.
            var side = Pieces(rack, MezzanineViewKind.Lateral, rack.Lines[2].Id, HeaderBlockRole.Separator);
            Assert.Equal(MezzanineViews.FullestCell(rack, 2) == 0 ? 3 : 0, side.Count);
            Assert.All(side, piece => Assert.Equal((inside, start), (Length(piece), Math.Round(piece.ConnectionAnchor.X, 6))));
            var heights = Enumerable.Range(0, 3).SelectMany(floor => MezzanineRails.SeparatorYs(rack, grid, floor)).Select(y => Math.Round(y, 3)).ToHashSet();
            Assert.Equal(heights, cuts.Select(piece => Math.Round(piece.ConnectionAnchor.Y, 3)).ToHashSet());

            static double Length(HeaderBlockInstance piece) => Math.Round(piece.DynamicParameters[SelectiveRackDefaults.LengthParam], 3);
        }

        // What closes a rack is in the cut of its end, so that cut is not the one of the cell beside it.
        [Fact]
        public void ACutWithTheEndOfARackIsNotEqualToOneWithoutIt()
        {
            var rack = Railed(MezzanineTestKit.Line(Example() with { Accesses = Array.Empty<MezzanineAccess>() }, 2, line => line with { Cells = line.Cells.Select(_ => "pa").ToArray(), RailLeft = false, RailRight = false }), one => one with { LongFaces = false });
            string Cuts(MezzanineRack one) => string.Join(" ", MezzanineViews.CutsOf(one).Select(group => string.Join(",", group)));
            int Separators(MezzanineRack one, int cut) => Pieces(one, MezzanineViewKind.Section, cut + 1, HeaderBlockRole.Separator).Count;
            var alone = rack with { Lines = new[] { rack.Lines[2] }, Aisles = new[] { rack.Aisles[0], rack.Aisles[6] } };
            Assert.Equal(("0,1,2,3,4,5,6,7,8,9,10,11", 0), (Cuts(alone), Separators(alone, 0)));
            var marked = MezzanineTestKit.Line(alone, 0, line => line with { RailLeft = true });
            Assert.Equal(("0 1,2,3,4,5,6,7,8,9,10,11", 3, 0), (Cuts(marked), Separators(marked, 0), Separators(marked, 1)));

            // Both ends are equal; a stair opens one of them, whose posts go on rising.
            var both = MezzanineTestKit.Line(marked, 0, line => line with { RailRight = true });
            Assert.Equal(("0,11 1,2,3,4,5,6,7,8,9,10", 3, 3), (Cuts(both), Separators(both, 0), Separators(both, 11)));
            foreach (var (side, left, right) in new[] { (MezzanineSide.Left, 0, 3), (MezzanineSide.Right, 3, 0) })
            {
                var stair = both with { Accesses = new[] { Example().Accesses[0] with { Side = side, InAisle = false, At = 0, From = 2, To = 3 } } };
                Assert.Equal(("0 1,2,3,4,5,6,7,8,9,10 11", left, right), (Cuts(stair), Separators(stair, 0), Separators(stair, 11)));
            }

            // A cabecera of another height leaves others over it; a rack of one front has them at both sides, one behind the other.
            var other = MezzanineTestKit.Line(both, 0, line => line with { OtherPosts = new[] { 13 } }) with { Frames = both.Frames.Select(frame => frame.Id == "c2" ? frame with { AutoHeight = false, Height = 372 } : frame).ToArray() };
            Assert.Equal(("0 1,2,3,4,5,6,7,8,9,10 11", 3, 1), (Cuts(other), Separators(other, 0), Separators(other, 11)));
            Assert.Equal(3, Separators(MezzanineEditing.WithSpan(both, 0, 4, 1), 4));
            Assert.Equal("0,2,11 3,4,5,6,7,8,9,10", Cuts(MezzanineEditing.WithFronts(both, new[] { (0, 1) }, null)));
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
            Assert.Equal(3 * rails, Drawn(rack) - Drawn(posts));

            var entries = MezzanineBom.EntriesOf(new MezzanineAssembly(rack, MezzanineTestKit.Catalog)).Where(entry => entry.Component.Category == SelectiveBomBuilder.Beam).ToList();
            var ends = entries.Where(entry => entry.Group == MezzanineBomGroup.EndsAndAccesses).Select(entry => entry.Component).ToList();
            Assert.Equal(3 * rails, ends.Sum(one => one.Quantity));
            Assert.All(ends, one => Assert.Equal(MezzanineCatalog.InvertedBeamId, one.ProfileId));
            int Count(MezzanineRack one) => MezzanineBom.Build(one, MezzanineTestKit.Catalog).Components.Where(it => it.Category == SelectiveBomBuilder.Beam).Sum(it => it.Quantity);
            Assert.Equal(3 * rails, Count(rack) - Count(posts));

            // The load levels of a plan stay the same: the rails are a line, as they have other heights.
            for (var plan = 0; plan <= 3; plan++) Assert.Equal(Pieces(posts, MezzanineViewKind.Plan, plan, HeaderBlockRole.Beam).Count, Pieces(rack, MezzanineViewKind.Plan, plan, HeaderBlockRole.Beam).Count);
        }
    }
}
