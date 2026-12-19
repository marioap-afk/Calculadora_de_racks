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
    /// I-78 (Lote 5, ADR-0077): the rails of the railing: separators across the ends of the aisles and largueros along the lines, the first as close to the
    /// floor as its cover and the troqueles leave, the last at the height asked; drawn, cut and counted the same.
    /// </summary>
    public class MezzanineRailsTests
    {
        private const MezzanineFace Up = MezzanineFace.Up;
        private const MezzanineFace Down = MezzanineFace.Down;

        private static MezzanineRack Example() => MezzanineTestKit.Example();

        private static MezzanineRack Railed(MezzanineRack rack, Func<MezzanineRailing, MezzanineRailing> change) => rack with { Railing = change(rack.Railing) };

        private static MezzanineRack Aisle(MezzanineRack rack, int aisle, Func<MezzanineAisle, MezzanineAisle> change) => MezzanineEditing.WithAisle(rack, aisle, change);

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

            // An end that gives to another structure is open; a hole in the middle never is.
            var open = MezzanineEditing.WithAisleFloor(Aisle(rack, 1, aisle => aisle with { RailLeft = false, RailRight = false }), new[] { (1, 5), (1, 6) }, 1, false);
            Assert.Empty(MezzanineRails.AislePosts(open, 1, 0));
            Assert.Equal(new[] { 5, 7 }, MezzanineRails.AislePosts(open, 1, 1));
            Assert.Equal(new[] { 0, 5, 7, 12 }, MezzanineRails.AislePosts(Aisle(open, 1, aisle => aisle with { RailLeft = true, RailRight = true }), 1, 1));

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

            // Up to the larguero of the next floor, not through it.
            var tall = Errors(Railed(Example(), one => one with { Top = 110, Rise = 130 }));
            Assert.Equal(4, tall.Count); // separators and largueros of Floors 1 and 2
            Assert.Contains("Barandal del Piso 1: los separadores llegan hasta el larguero del Piso 2.", tall[0]);
            Assert.Empty(Errors(Railed(Example(), one => one with { Top = 96, Rise = 130 })));

            // Nothing hangs where nobody asked for it, so nothing is wrong.
            Assert.Empty(Errors(Railed(Example(), one => one with { Ends = false, LongFaces = false, Top = 8, Rise = 0 })));
            foreach (var broken in new Func<MezzanineRailing, MezzanineRailing>[] { one => one with { Rails = 0 }, one => one with { Rails = 13 }, one => one with { Top = 0 }, one => one with { BeamPeralte = 0 }, one => one with { Beam = MezzanineBeam.None } })
                Assert.False(MezzanineRules.IsWhole(Railed(Example(), broken)));
        }

        // ------------------------------------------------------------------ drawn and counted

        private static IReadOnlyList<HeaderBlockInstance> Pieces(MezzanineRack rack, MezzanineViewKind kind, int number, HeaderBlockRole role) =>
            MezzanineViews.Build(new MezzanineAssembly(rack, MezzanineTestKit.Catalog), new MezzanineViewKey(kind, number)).Plan.Flatten().Instances.Where(piece => piece.Role == role).ToList();

        [Theory]
        [InlineData(MezzanineSeparator.Formed)]
        [InlineData(MezzanineSeparator.Structural)]
        public void TheSeparatorsOfThePlansAndOfTheCutsAreTheOnesOfTheBom(MezzanineSeparator separator)
        {
            var rack = Railed(Example(), one => one with { Separator = separator });
            var grid = MezzanineTestKit.Grid(rack);
            var ends = Enumerable.Range(0, 3).Sum(floor => Enumerable.Range(1, 5).Sum(aisle => MezzanineRails.AislePosts(rack, aisle, floor).Count));
            Assert.Equal(29, ends); // two per aisle and floor but the one of the stair
            Assert.Empty(Pieces(rack, MezzanineViewKind.Plan, 0, HeaderBlockRole.Separator));
            var plans = Enumerable.Range(1, 3).SelectMany(floor => Pieces(rack, MezzanineViewKind.Plan, floor, HeaderBlockRole.Separator)).ToList();
            Assert.Equal(ends, plans.Count);

            var counted = Assert.Single(MezzanineBom.Build(rack, MezzanineTestKit.Catalog).Components.Where(one => one.Category == SelectiveBomBuilder.Separador));
            Assert.Equal((ends * 3, MezzanineCatalog.IdOf(separator), 38.4), (counted.Quantity, counted.ProfileId, counted.Length));

            // A cut has the ones at either side of its cell between two lines it goes through: the ones of D, that starts at cell 2, are in its cut and not in the one of cell 1.
            var cuts = Enumerable.Range(1, 12).SelectMany(cut => Pieces(rack, MezzanineViewKind.Section, cut, HeaderBlockRole.Separator)).ToList();
            Assert.Equal(new[] { 24, 9, 9, 0, 0, 0, 0, 0, 0, 0, 0, 45 }, Enumerable.Range(1, 12).Select(cut => Pieces(rack, MezzanineViewKind.Section, cut, HeaderBlockRole.Separator).Count).ToArray());
            Assert.All(plans.Concat(cuts), piece => Assert.Equal((MezzanineCatalog.IdOf(separator), 38.4), (piece.PieceId, piece.DynamicParameters[SelectiveRackDefaults.LengthParam])));
            var heights = Enumerable.Range(0, 3).SelectMany(floor => MezzanineRails.SeparatorYs(rack, grid, floor)).Select(y => Math.Round(y, 3)).ToHashSet();
            Assert.Equal(heights, cuts.Select(piece => Math.Round(piece.ConnectionAnchor.Y, 3)).ToHashSet());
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
