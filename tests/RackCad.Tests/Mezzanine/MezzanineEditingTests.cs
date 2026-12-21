using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-78 (Lote 5, ADR-0077): every change the page makes leaves a whole mezzanine, and does only what it says.</summary>
    public class MezzanineEditingTests
    {
        private static MezzanineRack Example() => MezzanineTestKit.Example();

        private static MezzanineRack Whole(MezzanineRack rack)
        {
            Assert.Null(MezzanineRules.StructureProblem(rack));
            return rack;
        }

        [Fact]
        public void AnyRunOfChangesLeavesAWholeMezzanine()
        {
            var random = new Random(20261218);
            for (var round = 0; round < 40; round++)
            {
                var rack = Example();
                for (var step = 0; step < 40; step++)
                {
                    var (line, cell, floor) = (random.Next(rack.Lines.Count), random.Next(rack.CellCount), random.Next(rack.FloorCount));
                    var type = rack.Types[random.Next(rack.Types.Count)].Id;
                    var section = random.Next(rack.FloorCount + 1);
                    var fronts = new[] { (line, cell), (random.Next(rack.Lines.Count), random.Next(rack.CellCount)) };
                    rack = Whole(random.Next(28) switch
                    {
                        0 => MezzanineEditing.WithCells(rack, random.Next(1, 20)),
                        1 => MezzanineEditing.WithSpan(rack, line, cell, random.Next(0, 14)),
                        2 => MezzanineEditing.WithKind(rack, line, (MezzanineLineKind)random.Next(2)),
                        3 => MezzanineEditing.AddLine(rack, (MezzanineLineKind)random.Next(2)),
                        4 => MezzanineEditing.RepeatLine(rack, line),
                        5 => MezzanineEditing.RemoveLine(rack, line),
                        6 => MezzanineEditing.MoveLineUp(rack, line),
                        7 => MezzanineEditing.WithFronts(rack, fronts, random.Next(3) == 0 ? null : type),
                        8 => MezzanineEditing.WithBeam(rack, fronts, floor, (MezzanineFace)random.Next(2), random.Next(3) == 0 ? null : (MezzanineBeam)random.Next(5)),
                        9 => MezzanineEditing.AddFloor(rack),
                        10 => MezzanineEditing.RemoveFloor(rack, floor),
                        11 => MezzanineEditing.AddType(rack, random.Next(2) == 0 ? null : rack.Types[0]).Rack,
                        12 => MezzanineEditing.RemoveType(rack, type),
                        13 => MezzanineEditing.WithOwnType(rack, fronts).Rack,
                        14 => MezzanineEditing.AddLevel(rack, type, section),
                        15 => MezzanineEditing.SpreadLevels(rack, MezzanineTestKit.Grid(rack), type, section),
                        16 => MezzanineEditing.CopySection(rack, type, floor),
                        17 => MezzanineEditing.DuplicateFrame(rack, rack.Frames[0].Id),
                        18 => MezzanineEditing.RemoveFrame(rack, rack.Frames[rack.Frames.Count - 1].Id),
                        19 => MezzanineEditing.AddAccess(rack, (MezzanineAccessKind)random.Next(2)),
                        20 => rack.Accesses.Count == 0 ? rack : MezzanineEditing.WithAccess(rack, rack.Accesses[0].Id, one => one with { Side = (MezzanineSide)random.Next(4), From = floor }),
                        21 => MezzanineEditing.WithAisleFloor(rack, new[] { (random.Next(rack.Aisles.Count), cell) }, floor, random.Next(2) == 0),
                        22 => rack.Accesses.Count == 0 ? rack : MezzanineEditing.RemoveAccess(rack, rack.Accesses[0].Id),
                        23 => MezzanineEditing.WithAisleEnds(rack, new[] { random.Next(rack.Aisles.Count) }, (MezzanineSide)random.Next(2), new[] { floor }, (MezzanineEnd)random.Next(7)),
                        24 => MezzanineEditing.WithFondos(rack, new[] { line }, random.Next(1, 4)),
                        25 => MezzanineEditing.WithFrontEnd(rack, fronts.Select(front => (front.Item1, front.Item2, (MezzanineFace)random.Next(2))).ToList(), random.Next(-1, rack.FloorCount), (MezzanineEnd)random.Next(7)),
                        26 => MezzanineEditing.WithAisle(rack, random.Next(rack.Aisles.Count), one => one with { Use = (MezzanineAisleUse)random.Next(2), Width = 8 }),
                        _ => MezzanineEditing.WithCellLength(rack, new[] { cell }, random.Next(48, 140)),
                    });
                }
            }
        }

        // ------------------------------------------------------------------ size and lines

        [Fact]
        public void MoreCellsRepeatTheLastOneAndFewerDropWhatWasThere()
        {
            var more = Whole(MezzanineEditing.WithCells(Example(), 14));
            Assert.Equal("m1", more.Lines[1].Cells[13]);
            Assert.True(MezzanineRules.HasFloor(more, 2, 13, 0));
            var chosen = MezzanineEditing.WithBeam(Example(), new[] { (1, 11) }, 0, MezzanineFace.Up, MezzanineBeam.None);
            var fewer = Whole(MezzanineEditing.WithCells(chosen, 4));
            Assert.Empty(fewer.Overrides);
            Assert.Equal(3, fewer.Accesses[1].At); // the gate was at cell 6

            // What the last cell had chosen by hand, the new ones have; and the last post goes on being the last one where it has another cabecera.
            Assert.Equal(new[] { 11, 12, 13 }, Whole(MezzanineEditing.WithCells(chosen, 14)).Overrides.Select(one => one.Cell).ToArray());
            var other = MezzanineTestKit.Line(Example(), 1, line => line with { OtherPosts = new[] { 1, 6, 13 } });
            Assert.Equal(new[] { 1, 6, 15 }, MezzanineEditing.WithCells(other, 14).Lines[1].OtherPosts);
            Assert.Equal(new[] { 1, 5 }, MezzanineEditing.WithCells(other, 4).Lines[1].OtherPosts);
            Assert.Equal(MezzanineRules.MaxCells, MezzanineEditing.WithCells(Example(), 999).CellCount);
        }

        [Fact]
        public void TheLengthOfACellIsItsOwnOrTheOneOfTheMezzanine()
        {
            var rack = MezzanineEditing.WithCellLength(Example(), new[] { 2, 3 }, 60);
            Assert.Equal(new double?[] { null, 60, 60, null }, rack.CellLengths.Skip(1).Take(4).ToArray());
            Assert.Null(MezzanineEditing.WithCellLength(rack, new[] { 2 }, 92.5).CellLengths[2]);
        }

        [Fact]
        public void TheDepthGoesToTheLinesThatHadTheOldOne()
        {
            var rack = MezzanineEditing.WithDepth(MezzanineTestKit.Line(Example(), 2, line => line with { Depth = 42 }), 36);
            Assert.Equal(new[] { 36.0, 42.0, 36.0 }, rack.Lines.Skip(1).Take(3).Select(line => line.Depth).ToArray());
        }

        [Fact]
        public void TheRunOfALineGrowsWithTheTypeOfItsFirstFront()
        {
            var rack = Whole(MezzanineEditing.WithSpan(Example(), 5, 0, 12)); // E had nothing in cells 1 and 2
            Assert.Equal(new[] { "m2", "m2", "m2" }, rack.Lines[5].Cells.Take(3).ToArray());
            Assert.Equal("co", rack.Lines[5].Cells[5]);
            var shorter = Whole(MezzanineEditing.WithSpan(rack, 5, 4, 3));
            Assert.Equal((4, 6), Assert.Single(MezzanineRules.RunsOf(shorter, 5)));
            Assert.Empty(MezzanineRules.RunsOf(MezzanineEditing.WithSpan(rack, 5, 4, 0), 5));
        }

        [Fact]
        public void ARackBecomesALineOfPostsAndBack()
        {
            var chosen = MezzanineEditing.WithBeam(Example(), new[] { (4, 3) }, 0, MezzanineFace.Down, MezzanineBeam.None);
            var posts = Whole(MezzanineEditing.WithKind(chosen, 4, MezzanineLineKind.Posts));
            Assert.Null(posts.Lines[4].Cells[0]); // D had nothing there
            Assert.Equal(MezzanineRack.PostCell, posts.Lines[4].Cells[1]);
            Assert.Equal("p1", posts.Lines[4].FrameId);
            Assert.Empty(posts.Overrides);
            Assert.Equal("m1", Whole(MezzanineEditing.WithKind(posts, 4, MezzanineLineKind.Rack)).Lines[4].Cells[1]);
        }

        [Fact]
        public void ANewLineGoesAtTheEndWithTheLastAisle()
        {
            var wide = MezzanineEditing.WithAisle(Example(), 5, aisle => aisle with { Width = 50 });
            var rack = Whole(MezzanineEditing.AddLine(wide, MezzanineLineKind.Rack));
            Assert.Equal(("F", 7, 50.0), (rack.Lines[6].Name, rack.Lines[6].Id, rack.Aisles[6].Width));
            Assert.All(rack.Aisles[6].Floors, cell => Assert.All(cell, on => Assert.True(on)));
            Assert.Same(wide.Aisles[6], rack.Aisles[7]); // the edge stays at the edge
            Assert.Equal("P2", MezzanineEditing.AddLine(rack, MezzanineLineKind.Posts).Lines[7].Name);

            // The number of a line that went is not given again: its views may still be in the drawing.
            Assert.Equal((8, 8), (MezzanineEditing.AddLine(MezzanineEditing.RemoveLine(rack, 6), MezzanineLineKind.Rack) is var again ? again.Lines[6].Id : 0, again.LastLineId));

            var chosen = MezzanineEditing.WithBeam(Example(), new[] { (1, 0) }, 0, MezzanineFace.Up, MezzanineBeam.Tube);
            var repeated = Whole(MezzanineEditing.RepeatLine(chosen, 1));
            Assert.Equal(MezzanineBeam.Tube, MezzanineRules.BeamAt(repeated, 6, 0, 0, MezzanineFace.Up));
            Assert.Equal(rack.Lines[1].Cells, repeated.Lines[6].Cells);
        }

        [Fact]
        public void ALineGoesWithItsAisleAndTheOthersKeepTheirs()
        {
            var rack = Example() with { Aisles = Example().Aisles.Select((aisle, at) => aisle with { Width = at * 10 }).ToArray() };
            Assert.Equal(new[] { 0.0, 10, 30, 40, 50, 60 }, Whole(MezzanineEditing.RemoveLine(rack, 2)).Aisles.Select(aisle => aisle.Width).ToArray());
            Assert.Equal(new[] { 0.0, 20, 30, 40, 50, 60 }, Whole(MezzanineEditing.RemoveLine(rack, 0)).Aisles.Select(aisle => aisle.Width).ToArray());
            Assert.Equal((1, true), Stair(MezzanineEditing.RemoveLine(rack, 0))); // the stair was between A and B and stays there
            Assert.Equal((0, false), Stair(Enumerable.Range(0, 5).Aggregate(rack, (one, _) => MezzanineEditing.RemoveLine(one, 1)))); // a single line has no aisles

            var moved = Whole(MezzanineEditing.MoveLineUp(rack, 2));
            Assert.Equal(new[] { "P1", "B", "A", "C" }, moved.Lines.Take(4).Select(line => line.Name).ToArray());
            Assert.Same(rack, MezzanineEditing.MoveLineUp(rack, 0));
            Assert.Equal((2, true), Stair(moved)); // the aisle stays, with its stair

            var beside = Whole(rack with { Accesses = new[] { rack.Accesses[0] with { InAisle = false } } });
            Assert.Equal((1, false), Stair(MezzanineEditing.RemoveLine(beside, 0)));
            Assert.Equal(new[] { 1, 3, 2 }, new[] { 2, 3, 4 }.Select(line => Stair(MezzanineEditing.MoveLineUp(beside, line)).At).ToArray()); // the stair goes with B

            static (int At, bool InAisle) Stair(MezzanineRack one) => (Whole(one).Accesses[0].At, one.Accesses[0].InAisle);
        }

        [Fact]
        public void ALargueroChosenByHandGoesWithItsFront()
        {
            var chosen = MezzanineEditing.WithBeam(Example(), new[] { (1, 0), (1, 1) }, 0, MezzanineFace.Up, MezzanineBeam.Tube);
            var rack = Whole(MezzanineEditing.WithFronts(chosen, new[] { (1, 0) }, null));
            Assert.Equal(1, Assert.Single(rack.Overrides).Cell);
            Assert.Equal(MezzanineRack.PostCell, MezzanineEditing.WithFronts(Example(), new[] { (0, 2) }, "m1").Lines[0].Cells[2]);
        }

        // ------------------------------------------------------------------ floors

        [Fact]
        public void OneMoreFloorTakesTheLevelsThatWereOverTheLast()
        {
            var grown = MezzanineEditing.AddLevel(Example(), "m2", 3);
            var rack = Whole(MezzanineEditing.AddFloor(grown));
            Assert.Equal(446.61, rack.Floors[3].Height);
            Assert.Equal(new[] { 7, 7, 7, 7, 0 }, rack.Types[0].Sections.Select(section => section.Count).ToArray()); // none over the last: as the ones under it
            Assert.Equal(new[] { 4, 4, 4, 1, 0 }, rack.Types[1].Sections.Select(section => section.Count).ToArray());
            Assert.False(MezzanineRules.HasFloor(rack, 4, 0, 3)); // the aisle had no Floor 3 in cell 1
            Assert.True(MezzanineRules.HasFloor(rack, 4, 1, 3));
            Assert.Empty(MezzanineRules.ErrorsOf(rack, MezzanineTestKit.Catalog));
        }

        // What there is at the ends of an aisle goes with its floors, and a new aisle has the same as the last one.
        [Fact]
        public void TheEndsOfTheAislesGoWithTheFloors()
        {
            var rack = MezzanineEditing.WithAisleEnds(Example(), new[] { 5 }, MezzanineSide.Left, new[] { 1 }, MezzanineEnd.Door);
            rack = MezzanineEditing.WithAisleEnds(rack, new[] { 5 }, MezzanineSide.Right, new[] { 2 }, MezzanineEnd.Elevator);
            var (rail, door, elevator) = (MezzanineEnd.Railing, MezzanineEnd.Door, MezzanineEnd.Elevator);
            void Are(MezzanineRack one, int aisle, MezzanineEnd[] left, MezzanineEnd[] right) => Assert.Equal((string.Join(",", left), string.Join(",", right)), (string.Join(",", Whole(one).Aisles[aisle].Left), string.Join(",", one.Aisles[aisle].Right)));
            Are(MezzanineEditing.AddFloor(rack), 5, new[] { rail, door, rail, rail }, new[] { rail, rail, elevator, elevator });
            Are(MezzanineEditing.RemoveFloor(rack, 0), 5, new[] { door, rail }, new[] { rail, elevator });
            Are(MezzanineEditing.RemoveFloor(rack, 1), 5, new[] { rail, rail }, new[] { rail, elevator });
            Are(MezzanineEditing.AddLine(rack, MezzanineLineKind.Rack), 6, new[] { rail, door, rail }, new[] { rail, rail, elevator });
            Are(rack, 4, new[] { rail, rail, rail }, new[] { rail, rail, rail });

            // After racks joined by separators, as any new one.
            var joined = MezzanineEditing.WithAisle(rack, 5, aisle => aisle with { Use = MezzanineAisleUse.Separator, Width = 8 });
            Are(MezzanineEditing.AddLine(joined, MezzanineLineKind.Rack), 6, new[] { rail, rail, rail }, new[] { rail, rail, rail });
        }

        [Fact]
        public void AFloorGoesWithTheLevelsUnderIt()
        {
            var chosen = MezzanineEditing.WithBeam(MezzanineEditing.WithBeam(Example(), new[] { (1, 0) }, 2, MezzanineFace.Up, MezzanineBeam.Tube), new[] { (1, 0) }, 1, MezzanineFace.Up, MezzanineBeam.None);
            var rack = Whole(MezzanineEditing.RemoveFloor(chosen, 1));
            Assert.Equal(new[] { 110.61, 334.61 }, rack.Floors.Select(floor => floor.Height).ToArray());
            Assert.Equal(new[] { 7, 7, 0 }, rack.Types[0].Sections.Select(section => section.Count).ToArray());
            Assert.Equal((1, MezzanineBeam.Tube), (Assert.Single(rack.Overrides).Floor, rack.Overrides[0].Beam));
            Assert.Equal(2, rack.Accesses[1].To);

            var one = Whole(MezzanineEditing.RemoveFloor(MezzanineEditing.RemoveFloor(rack, 0), 0));
            Assert.Equal(1, one.FloorCount);
            Assert.All(one.Accesses, access => Assert.Equal((0, 1), (access.From, access.To)));
        }

        // ------------------------------------------------------------------ types of front and their levels

        [Fact]
        public void ATypeUsedByAFrontDoesNotGo()
        {
            var (rack, id) = MezzanineEditing.AddType(Example(), Example().Types[0]);
            Assert.Equal(("Módulo 1 (copia)", "3"), (rack.Types[4].Name, rack.Types[4].Code));
            Assert.NotEqual(rack.Types[0].Color, rack.Types[4].Color);
            Assert.Equal(4, MezzanineEditing.RemoveType(rack, id).Types.Count);
            Assert.Same(rack, MezzanineEditing.RemoveType(rack, "m1"));
        }

        [Fact]
        public void WhatIsAddedHasAName()
        {
            var rack = Example();
            foreach (var _ in Enumerable.Range(0, 3)) rack = MezzanineEditing.AddType(rack, rack.Types[rack.Types.Count - 1]).Rack;
            Assert.Equal(new[] { "Columna (copia)", "Columna (copia 2)", "Columna (copia 3)" }, rack.Types.Skip(4).Select(type => type.Name).ToArray());
            foreach (var _ in Enumerable.Range(0, 2)) rack = MezzanineEditing.DuplicateFrame(rack, "c1");
            Assert.Equal(new[] { "Cabecera 340 (copia)", "Cabecera 340 (copia 2)" }, rack.Frames.Skip(2).Select(frame => frame.Name).ToArray());

            rack = MezzanineEditing.AddAccess(MezzanineEditing.AddAccess(rack, MezzanineAccessKind.Stair), MezzanineAccessKind.Stair);
            rack = MezzanineEditing.AddAccess(MezzanineEditing.RemoveAccess(rack, rack.Accesses[2].Id), MezzanineAccessKind.Stair);
            Assert.Equal(new[] { "Escalera 1", "Escalera 3", "Escalera 2" }, rack.Accesses.Where(one => one.Kind == MezzanineAccessKind.Stair).Select(one => one.Name).ToArray());
            Assert.Equal("Módulo 3", MezzanineEditing.AddType(Example()).Rack.Types[4].Name);
        }

        [Fact]
        public void SomeFrontsTakeATypeOfTheirOwn()
        {
            var (rack, id) = MezzanineEditing.WithOwnType(Example(), new[] { (0, 0), (1, 0), (3, 0) });
            Whole(rack);
            Assert.Equal(new[] { id, id }, new[] { rack.Lines[1].Cells[0], rack.Lines[3].Cells[0] });
            Assert.Equal(MezzanineRack.PostCell, rack.Lines[0].Cells[0]);
            Assert.Equal(7, MezzanineRules.TypeOf(rack, id).Sections[0].Count);
            Assert.Null(MezzanineEditing.WithOwnType(Example(), new[] { (0, 0) }).Id);
        }

        [Fact]
        public void SpreadLevelsKeepTheFirstAndFillTheRoom()
        {
            var rack = Example();
            var grid = MezzanineTestKit.Grid(rack);
            var three = MezzanineEditing.AddType(rack).Rack;
            var spread = MezzanineEditing.SpreadLevels(three, grid, three.Types[4].Id, 1);
            var levels = spread.Types[4].Sections[1];
            Assert.Equal(8, levels[0].Separation);
            Assert.Equal(34, levels[1].Separation); // 112 of room, 8 for the first one: 104 in three, down to the troquel
            Assert.All(MezzanineRules.StackOf(spread, grid, spread.Types[4]), row => Assert.True(row.Fits));
            Assert.Same(rack, MezzanineEditing.SpreadLevels(rack, grid, "m1", 3)); // over the last floor there is no room to fill
        }

        [Fact]
        public void ASectionIsCopiedUnderEveryFloor()
        {
            var rack = MezzanineEditing.WithLevel(Example(), "m1", 0, 1, level => level with { Separation = 20 });
            var type = MezzanineEditing.CopySection(rack, "m1", 0).Types[0];
            Assert.Equal(new[] { 4.0, 8, 8 }, type.Sections.Take(3).Select(section => section[0].Separation).ToArray());
            Assert.All(type.Sections.Take(3), section => Assert.Equal(20, section[1].Separation));
            Assert.Empty(type.Sections[3]);
        }

        // ------------------------------------------------------------------ cabeceras, posts, accesses

        [Fact]
        public void ACabeceraInUseDoesNotGo()
        {
            var rack = MezzanineEditing.DuplicateFrame(Example(), "p1");
            Assert.Equal("Poste 340 reforzado (copia)", rack.Posts[1].Name);
            Assert.False(MezzanineEditing.CanRemoveFrame(rack, "c1"));
            Assert.False(MezzanineEditing.CanRemoveFrame(Example(), "p1"));
            Assert.True(MezzanineEditing.CanRemoveFrame(rack, rack.Posts[1].Id));

            // The other cabecera only counts while some post takes it.
            var other = MezzanineTestKit.Line(rack, 1, line => line with { OtherPosts = new[] { 1, 13 } });
            Assert.False(MezzanineEditing.CanRemoveFrame(other, "c2"));
            var without = Whole(MezzanineEditing.RemoveFrame(rack, "c2"));
            Assert.All(without.Lines.Skip(1), line => Assert.Equal("c1", line.OtherFrameId));
        }

        [Fact]
        public void TheNumbersOfATextAreItsPosts()
        {
            Assert.Equal(new[] { 1, 13 }, MezzanineEditing.PostsOf("13, 1; 1 y 99", 13));
            Assert.Empty(MezzanineEditing.PostsOf("ninguno", 13));
            Assert.Empty(MezzanineEditing.PostsOf(null, 13));
        }

        [Fact]
        public void AStairAlwaysGoesUp()
        {
            var rack = MezzanineEditing.AddAccess(Example(), MezzanineAccessKind.Stair);
            var id = rack.Accesses[2].Id;
            Assert.Equal("Escalera 2", rack.Accesses[2].Name);
            var third = MezzanineEditing.WithAccess(rack, id, one => one with { From = 2 });
            Assert.Equal((2, 3), FromTo(third));
            Assert.Equal((0, 1), FromTo(MezzanineEditing.WithAccess(third, id, one => one with { To = 1 })));

            // It starts at an aisle; at the other end it is still there, and over the mezzanine it starts at the first cell.
            var moved = MezzanineEditing.WithAccess(rack, id, one => one with { At = 4 });
            Assert.Equal((4, true), (moved.Accesses[2].At, moved.Accesses[2].InAisle));
            foreach (var (side, at, inAisle) in new[] { (MezzanineSide.Right, 4, true), (MezzanineSide.Top, 0, false) })
            {
                var other = Whole(MezzanineEditing.WithAccess(moved, id, one => one with { Side = side })).Accesses[2];
                Assert.Equal((at, inAisle), (other.At, other.InAisle));
            }

            var racks = MezzanineEditing.WithAisle(Example(), 1, aisle => aisle with { Use = MezzanineAisleUse.Separator, Width = 8 });
            Assert.Equal(2, MezzanineEditing.AddAccess(racks, MezzanineAccessKind.Stair).Accesses[2].At); // between two racks back to back nobody walks

            // Over the mezzanine and back, it is in an aisle again; and in one that becomes a separator it is said.
            var back = MezzanineEditing.WithAccess(MezzanineEditing.WithAccess(moved, id, one => one with { Side = MezzanineSide.Top }), id, one => one with { Side = MezzanineSide.Left });
            Assert.Equal((1, true), (Whole(back).Accesses[2].At, back.Accesses[2].InAisle));
            Assert.Empty(MezzanineRules.ErrorsOf(back, MezzanineTestKit.Catalog));
            var shut = MezzanineEditing.WithAisle(back, 1, aisle => aisle with { Use = MezzanineAisleUse.Separator, Width = 8 });
            Assert.StartsWith("«Escalera 2» está entre P1 y A, que van unidas con separadores: ahí no hay pasillo.", Assert.Single(MezzanineRules.ErrorsOf(shut, MezzanineTestKit.Catalog)));

            static (int, int) FromTo(MezzanineRack one) => (one.Accesses[2].From, one.Accesses[2].To);
        }

        // ------------------------------------------------------------------ levels taken from the drawing

        private static MezzanineSourceLevel At(double y, MezzanineBeam beam = MezzanineBeam.Step) => new MezzanineSourceLevel(y, beam, 4, MezzanineSurface.None);

        [Fact]
        public void ASourceThatFitsUnderTheFirstFloorIsRepeatedUnderEveryFloor()
        {
            var rack = Example();
            var grid = MezzanineTestKit.Grid(rack);
            var sections = MezzanineSources.SectionsOf(rack, grid, new[] { At(grid.Base + 52), At(grid.Base + 4) });
            Assert.Equal(new[] { 2, 2, 2, 0 }, sections.Select(section => section.Count).ToArray());
            Assert.Equal(new[] { 4.0, 48 }, sections[0].Select(level => level.Separation).ToArray());
            Assert.Equal(new[] { 8.0, 48 }, sections[2].Select(level => level.Separation).ToArray());
        }

        [Fact]
        public void ATallSourceIsCutByTheFloors()
        {
            var rack = Example();
            var grid = MezzanineTestKit.Grid(rack);
            var floor = MezzanineRules.FloorY(rack, grid, 0);
            var sections = MezzanineSources.SectionsOf(rack, grid, new[] { At(grid.Base + 40), At(floor, MezzanineBeam.WithAngle), At(floor + 6), At(floor + 60), At(floor + 400) });
            Assert.Equal(new[] { 1, 2, 0, 1 }, sections.Select(section => section.Count).ToArray());
            Assert.Equal(new[] { 6.0, 54 }, sections[1].Select(level => level.Separation).ToArray());

            var set = new MezzanineLevelSet(new MezzanineLevelSource(MezzanineSourceKind.Selective, "R1", 2, "Rack 1"), new[] { At(floor + 6) });
            var linked = Whole(MezzanineEditing.WithSource(rack, grid, "m1", set));
            Assert.Equal(("R1", 2), (linked.Types[0].Source.Id, linked.Types[0].Source.Front));
            Assert.Null(MezzanineEditing.WithSource(linked, grid, "m1", null).Types[0].Source);
            Assert.Equal(linked.Types[0].Sections, MezzanineEditing.WithSource(linked, grid, "m1", null).Types[0].Sections);
            Assert.Equal(set.Levels, linked.Types[0].SourceLevels);
            Assert.Empty(MezzanineEditing.WithSource(linked, grid, "m1", null).Types[0].SourceLevels);
        }

        [Fact]
        public void EachLevelOfASourceGoesToTheTroquelClosestToItsHeight()
        {
            // Two levels at a troquel and one that had to go up (it is under the first one): the others do not go up with it.
            var rack = Example();
            var grid = MezzanineTestKit.Grid(rack);
            foreach (var offset in new[] { -0.9, 0.0, 0.9 })
            {
                var sections = MezzanineSources.SectionsOf(rack, grid, new[] { At(grid.Base - 1), At(grid.Base + 30 + offset), At(grid.Base + 60 + offset) });
                var type = rack.Types[0] with { Sections = sections };
                Assert.Equal(new[] { grid.Base + 2, grid.Base + 30, grid.Base + 60 }.Select(y => Math.Round(y, 6)).ToArray(), MezzanineRules.StackOf(rack, grid, type).Where(row => !row.IsFloor && row.Section == 0).Select(row => Math.Round(row.Y, 6)).OrderBy(y => y).ToArray());
            }
        }

        [Fact]
        public void ALinkedTypeKeepsTheHeightsOfItsSourceWhenTheFloorsChange()
        {
            var rack = Example();
            var grid = MezzanineTestKit.Grid(rack);
            var floor = MezzanineRules.FloorY(rack, grid, 0);
            var set = new MezzanineLevelSet(new MezzanineLevelSource(MezzanineSourceKind.Selective, "R1", 2, "Rack 1"), new[] { At(grid.Base + 40), At(floor - 20), At(floor + 30), At(floor + 200) });
            var linked = Whole(MezzanineEditing.WithSource(rack, grid, "m1", set));
            Assert.Same(linked, MezzanineEditing.WithLinkedLevels(linked, grid)); // nothing changed
            Assert.Same(rack, MezzanineEditing.WithLinkedLevels(rack, grid));

            double[] Heights(MezzanineRack one) => MezzanineRules.StackOf(one, grid, one.Types[0]).Where(row => !row.IsFloor).Select(row => Math.Round(row.Y, 6)).OrderBy(y => y).ToArray();
            var before = Heights(linked);
            Assert.Equal(new[] { 2, 1, 1, 0 }, linked.Types[0].Sections.Select(section => section.Count).ToArray());

            // Floor 1 goes down under the second level: the level is now over it, at the height it had.
            var lower = MezzanineEditing.WithLinkedLevels(MezzanineEditing.WithFloor(linked, 0, one => one with { Height = one.Height - 40 }), grid);
            Assert.Equal(new[] { 1, 2, 1, 0 }, lower.Types[0].Sections.Select(section => section.Count).ToArray());
            Assert.Equal(before, Heights(lower));
            Assert.Equal(before, Heights(MezzanineEditing.WithLinkedLevels(MezzanineEditing.RemoveFloor(linked, 1), grid)));
            Assert.Equal(before, Heights(MezzanineEditing.WithLinkedLevels(MezzanineEditing.AddFloor(linked), grid)));
        }

        [Fact]
        public void ASourceWithAnotherNameIsFollowedWithoutSayingThatItsLevelsChanged()
        {
            var rack = Example();
            var grid = MezzanineTestKit.Grid(rack);
            var set = new MezzanineLevelSet(new MezzanineLevelSource(MezzanineSourceKind.Selective, "R1", 2, "Rack 1"), new[] { At(grid.Base + 40) });
            var linked = MezzanineEditing.WithSource(rack, grid, "m1", set);
            Assert.Same(linked, MezzanineEditing.FollowSources(linked, grid, new[] { set }).Rack);

            var (named, quiet) = MezzanineEditing.FollowSources(linked, grid, new[] { set with { Source = set.Source with { Name = "Rack 9" } } });
            Assert.Equal("Rack 9", named.Types[0].Source.Name);
            Assert.Empty(quiet);
            var (moved, changed) = MezzanineEditing.FollowSources(linked, grid, new[] { set with { Levels = new[] { At(grid.Base + 60) } } });
            Assert.Equal("Módulo 1", Assert.Single(changed));
            Assert.Equal(60, moved.Types[0].Sections[0][0].Separation);
        }

        [Fact]
        public void AFrontOfASelectivoGivesBackItsLevels()
        {
            // The run of a line of the mezzanine is a Selectivo: read as a source, it gives the levels it was made from.
            var rack = MezzanineTestKit.PostsOnly(Example());
            var assembly = new MezzanineAssembly(rack, MezzanineTestKit.Catalog);
            var sets = MezzanineSources.OfSelective("R7", "Rack 7", assembly.SystemOf(3, 0, 4, MezzanineParts.All), MezzanineTestKit.Catalog);
            Assert.Equal(new[] { "Selectivo «Rack 7», frentes 1 a 4", "Selectivo «Rack 7», frente 5" }, sets.Select(set => set.Source.Name).ToArray()); // one row for the fronts that are equal
            Assert.Equal(15, sets[0].Levels.Count); // 12 of load and 3 of floor
            var sections = MezzanineSources.SectionsOf(rack, assembly.Grid, sets[0].Levels);
            Assert.Equal(new[] { 4, 4, 4, 0 }, sections.Select(section => section.Count).ToArray());
            Assert.Equal(rack.Types[1].Sections.SelectMany(section => section), sections.SelectMany(section => section));
            Assert.Same(sets[1], MezzanineSources.Find(sets, sets[1].Source with { Name = "otro" }));

            // A link to a front of the group is still to that front, so it goes on with it the day it is not like the others.
            var third = sets[0].Source with { Front = 3 };
            Assert.Same(sets[0], MezzanineSources.Offered(sets, third));
            var found = MezzanineSources.Find(sets, third);
            Assert.Equal(third, found.Source);
            Assert.Same(sets[0].Levels, found.Levels);
            Assert.Null(MezzanineSources.Find(sets, third with { Front = 9 }));
            Assert.Null(MezzanineSources.Offered(sets, third with { Id = "R8" }));
        }

        [Fact]
        public void AFrontTemplateGivesItsLevels()
        {
            var template = new DrawingSystemTemplate { Id = "T1", Name = "Picking", Kind = DrawingSystemTemplateKind.Frente, FloorBeam = true, FloorBeamRise = 4 };
            for (var i = 0; i < 3; i++)
                template.Levels.Add(new SelectiveCell { Pallet = new Tarima { Frente = 42, Alto = 20 }, PalletCount = 2, BeamId = MezzanineCatalog.StepBeamId, BeamPeralte = 4 });
            SelectiveSystemTemplates.SetSafety(template, 1, true, null);

            var set = MezzanineSources.OfTemplate(template, MezzanineTestKit.Catalog);
            Assert.Equal("Plantilla de frente «Picking»", set.Source.Name);
            Assert.Equal(new[] { MezzanineSurface.None, MezzanineSurface.Grating, MezzanineSurface.None }, set.Levels.Select(level => level.Surface).ToArray());
            Assert.True(set.Levels[0].Y < set.Levels[1].Y && set.Levels[1].Y < set.Levels[2].Y);

            template.FloorBeam = false; // the first pallet on the ground has no larguero
            set = MezzanineSources.OfTemplate(template, MezzanineTestKit.Catalog);
            Assert.Equal(new[] { MezzanineSurface.Grating, MezzanineSurface.None }, set.Levels.Select(level => level.Surface).ToArray());
            Assert.Null(MezzanineSources.OfTemplate(new DrawingSystemTemplate { Id = "T2", Kind = DrawingSystemTemplateKind.Frente }, MezzanineTestKit.Catalog));
        }

        // The templates that only the Selectivos have are offered too. Of one that two bring different, always the same: a new name of a rack changes nothing.
        [Fact]
        public void ADrawingOffersTheTemplatesOfItsSelectivos()
        {
            DrawingSystemTemplate Template(string id, string name, int levels)
            {
                var template = new DrawingSystemTemplate { Id = id, Name = name, Kind = DrawingSystemTemplateKind.Frente, FloorBeam = true, FloorBeamRise = 4 };
                for (var i = 0; i < levels; i++)
                    template.Levels.Add(new SelectiveCell { Pallet = new Tarima { Frente = 42, Alto = 20 }, PalletCount = 2, BeamId = MezzanineCatalog.StepBeamId, BeamPeralte = 4 });
                return template;
            }

            RackEmbedDocument Rack(string id, string name, DrawingSystemTemplate template)
            {
                var design = new SelectivePalletDesign { PostId = MezzanineTestKit.Catalog.Defaults.Post };
                var bay = new SelectiveBayDesign();
                SelectiveSystemTemplates.Give(template, bay);
                design.Bays.Add(bay);
                design.SystemTemplates.Add(template);
                return new RackEmbedDocument { Id = id, Kind = RackEmbedDocument.KindSelective, Name = name, View = RackEmbedDocument.ViewFrontal, Design = new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(design, id, name)) };
            }

            IReadOnlyList<MezzanineLevelSet> Offered(string first, string second, params DrawingSystemTemplate[] register)
            {
                var templates = DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.WithSystems(register));
                Assert.True(templates.IsReadable);
                var broken = Rack("R0", "Roto", Template("T9", "Rota", 1));
                var bays = JsonNode.Parse(broken.Design)!.AsObject();
                bays[bays.Select(one => one.Key).Single(key => string.Equals(key, "Bays", StringComparison.OrdinalIgnoreCase))] = new JsonArray((JsonNode)null);
                broken.Design = bays.ToJsonString();
                return MezzanineSources.OfDrawing(new[] { broken, Rack("R2", second, Template("T1", "Picking", 2)), Rack("R1", first, Template("T1", "Picking", 3)), Rack("R1", first, Template("T1", "Picking", 3)) }, null, templates, MezzanineTestKit.Catalog);
            }

            foreach (var (first, second) in new[] { ("Norte", "Sur"), ("Zona", "Andén") })
            {
                var sets = Offered(first, second);
                Assert.Equal(("Plantilla de frente «Picking»", 3), (sets[0].Source.Name, sets[0].Levels.Count));
                Assert.Equal(new[] { first, second }.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).Select(name => "Selectivo «" + name + "», frente 1"), sets.Skip(1).Select(set => set.Source.Name));
            }

            // The ones that the racks bring go by name, after the ones of the drawing.
            var several = MezzanineSources.OfDrawing(new[] { Rack("R1", "Norte", Template("T1", "Zona", 1)), Rack("R2", "Sur", Template("T2", "Andén", 2)) }, null,
                DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.WithSystems(new[] { Template("T3", "Picking", 3) })), MezzanineTestKit.Catalog);
            Assert.Equal(new[] { 3, 2, 1 }, several.Take(3).Select(set => set.Levels.Count).ToArray());

            // The one of the drawing comes first, and it is the only one with its id.
            Assert.Equal(new[] { 1, 3, 2 }, Offered("Norte", "Sur", Template("T1", "Picking", 1)).Select(set => set.Levels.Count).ToArray());
        }
    }
}
