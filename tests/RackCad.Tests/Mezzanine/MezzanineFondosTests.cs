using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-78 (Lote 5, ADR-0077): a rack of several fondos, as in the Selectivo: lines of racks joined one to the next with separators, each with its own levels, under one
    /// floor that goes on from one to the other.
    /// </summary>
    public class MezzanineFondosTests
    {
        private const MezzanineFace Up = MezzanineFace.Up;
        private const MezzanineFace Down = MezzanineFace.Down;

        private static MezzanineRack Example() => MezzanineTestKit.Example();

        private static MezzanineRack Fondos(MezzanineRack rack, int line, int count)
        {
            var result = MezzanineEditing.WithFondos(rack, new[] { line }, count);
            Assert.Null(MezzanineRules.StructureProblem(result));
            return result;
        }

        private static string Names(MezzanineRack rack) => string.Concat(rack.Lines.Select((line, at) => (at == 0 ? "" : rack.Aisles[at].Use == MezzanineAisleUse.Separator ? "=" : " ") + line.Name));

        private static string Text(MezzanineRack rack) => JsonSerializer.Serialize(rack with { LastLineId = 0 });

        private static IReadOnlyList<string> Errors(MezzanineRack rack) => MezzanineRules.ErrorsOf(rack, MezzanineTestKit.Catalog);

        [Fact]
        public void EachFondoIsAsTheLastOneAndGoesBehindItWithASeparator()
        {
            var rack = Fondos(Example(), 1, 3);
            Assert.Equal("P1 A=A-2=A-3 B C D E", Names(rack));
            Assert.Empty(Errors(rack));
            Assert.Equal((12.0, 12.0, 38.4), (rack.Aisles[2].Width, rack.Aisles[3].Width, rack.Aisles[4].Width));
            Assert.Equal((7, 8, 8), (rack.Lines[2].Id, rack.Lines[3].Id, rack.LastLineId));
            Assert.Equal(Text(Example() with { Lines = new[] { Example().Lines[1] with { Id = 7, Name = "A-2" } } }), Text(Example() with { Lines = new[] { rack.Lines[2] } }));
            Assert.Equal((1, 3), MezzanineRules.RackOf(rack, 2));
            Assert.Equal(new[] { (0, 0), (1, 3), (1, 3), (1, 3), (4, 4) }, Enumerable.Range(0, 5).Select(line => MezzanineRules.RackOf(rack, line)).ToArray());

            // Another one is behind the last, as it is; the width of the separator goes on too.
            rack = MezzanineEditing.WithAisle(MezzanineTestKit.Line(rack, 3, line => line with { Depth = 42 }), 3, aisle => aisle with { Width = 8 });
            var four = Fondos(rack, 2, 4); // by any of them
            Assert.Equal(("P1 A=A-2=A-3=A-4 B C D E", 42.0, 12.0, 8.0, 8.0), (Names(four), four.Lines[4].Depth, four.Aisles[2].Width, four.Aisles[3].Width, four.Aisles[4].Width));

            // The ones that go are the last, and with one it is the rack there was.
            Assert.Equal(Text(Example()), Text(Fondos(four, 3, 1)));
            Assert.Equal(Text(Example()), Text(Fondos(Example(), 1, 1)));
            Assert.Equal(Text(Example()), Text(Fondos(Example(), 1, 0)));
            Assert.Equal(Text(Example()), Text(Fondos(Example(), 0, 2))); // a line of posts has none

            // Nor is one a fondo of the rack beside it, though there is a separator between them.
            var beside = MezzanineEditing.WithAisle(Example(), 1, aisle => aisle with { Use = MezzanineAisleUse.Separator });
            Assert.Equal(new[] { (0, 0), (1, 1) }, new[] { 0, 1 }.Select(line => MezzanineRules.RackOf(beside, line)).ToArray());
            Assert.Equal("P1=A=A-2 B C D E", Names(Fondos(beside, 1, 2)));
        }

        [Fact]
        public void EveryRackTakesTheFondosAtOnce()
        {
            var rack = MezzanineEditing.WithFondos(Example(), Enumerable.Range(0, 6).ToList(), 2);
            Assert.Equal("P1 A=A-2 B=B-2 C=C-2 D=D-2 E=E-2", Names(rack));
            Assert.Empty(Errors(rack));
            Assert.Equal(Text(rack), Text(MezzanineEditing.WithFondos(rack, Enumerable.Range(0, rack.Lines.Count).ToList(), 2)));
            Assert.Equal(Text(Example()), Text(MezzanineEditing.WithFondos(rack, Enumerable.Range(0, rack.Lines.Count).ToList(), 1)));

            // There are no more lines than the ones a mezzanine can have.
            var full = MezzanineEditing.WithFondos(Example(), Enumerable.Range(0, 6).ToList(), 99);
            Assert.Equal((MezzanineRules.MaxLines, true), (full.Lines.Count, MezzanineRules.IsWhole(full)));
        }

        [Fact]
        public void TheNameOfAFondoIsTheOneOfItsRackWithItsNumber()
        {
            string Second(string name, string other = "B")
            {
                var rack = MezzanineTestKit.Line(MezzanineTestKit.Line(Example(), 1, line => line with { Name = name }), 2, line => line with { Name = other });
                return Fondos(rack, 1, 2).Lines[2].Name;
            }

            Assert.Equal(("Norte-2", "R-1-2", "A-3", "Diez let.-2", "A"), (Second("Norte"), Second("R-1"), Second("A", "a-2"), Second("Diez let."), Second("Doce letras."))); // one that does not fit is called as a new rack
        }

        // The stairs and gates of after it move with their line or their aisle.
        [Fact]
        public void TheStairsOfTheOthersGoWithThem()
        {
            MezzanineAccess Beside(MezzanineSide side, int at, bool inAisle) => new("e1", MezzanineAccessKind.Stair, "Escalera", side, at, 0, 1, 40) { InAisle = inAisle };
            MezzanineRack With(MezzanineAccess access) => Example() with { Accesses = new[] { access } };
            foreach (var (access, at) in new[] { (Beside(MezzanineSide.Left, 2, true), 4), (Beside(MezzanineSide.Left, 1, true), 1), (Beside(MezzanineSide.Right, 2, false), 4), (Beside(MezzanineSide.Right, 1, false), 1), (Beside(MezzanineSide.Top, 5, false), 5) })
            {
                var more = Fondos(With(access), 1, 3);
                Assert.Equal((access.At, at), (access.At, more.Accesses[0].At));
                Assert.Equal((access.At, access.At), (access.At, Fondos(more, 1, 1).Accesses[0].At));
            }

            // One beside a fondo that goes is beside the one that stays.
            var last = Fondos(Example(), 1, 3) with { Accesses = new[] { Beside(MezzanineSide.Left, 3, false) } };
            Assert.Equal((2, 1), (Fondos(last, 1, 2).Accesses[0].At, Fondos(last, 1, 1).Accesses[0].At));
            Assert.Equal((2, 1), (MezzanineEditing.RemoveLine(last, 3).Accesses[0].At, MezzanineEditing.RemoveLine(last with { Accesses = new[] { Beside(MezzanineSide.Left, 1, false) } }, 1).Accesses[0].At));
        }

        // The back face of the rack is the one of its last fondo.
        [Fact]
        public void WhatWasChosenForTheBackOfTheRackIsAtItsLastFondo()
        {
            static string Chosen(MezzanineRack rack) => string.Join(" ", rack.Overrides.Select(one => rack.Lines.First(line => line.Id == one.LineId).Name + one.Face + one.Beam)
                .Concat(rack.Openings.Select(one => rack.Lines.First(line => line.Id == one.LineId).Name + one.Face + one.End)));
            var rack = MezzanineEditing.WithBeam(MezzanineEditing.WithBeam(Example(), new[] { (5, 4) }, 0, Up, MezzanineBeam.Tube), new[] { (5, 4) }, 0, Down, MezzanineBeam.None);
            rack = MezzanineEditing.WithFrontEnd(MezzanineEditing.WithFrontEnd(rack, new[] { (5, 4, Down) }, 0, MezzanineEnd.Door), new[] { (5, 5, Up) }, 0, MezzanineEnd.Wall);
            Assert.Equal("EUpTube EDownNone EDownDoor EUpWall", Chosen(rack));
            var three = Fondos(rack, 5, 3);
            Assert.Equal("EUpTube E-3DownNone EUpWall E-3DownDoor", Chosen(three));
            Assert.Equal("EUpTube E-2DownNone EUpWall E-2DownDoor", Chosen(Fondos(three, 5, 2)));
            Assert.Equal("EUpTube EDownNone EUpWall EDownDoor", Chosen(Fondos(three, 5, 1)));

            // What was said of a face that looked at the other fondo goes with it: the back is one, and it is the one the rack had.
            var inner = MezzanineEditing.WithBeam(MezzanineEditing.WithFrontEnd(three, new[] { (6, 4, Down) }, 0, MezzanineEnd.Wall), new[] { (6, 4) }, 0, Down, MezzanineBeam.Tube);
            Assert.Equal("EUpTube E-2DownNone EUpWall E-2DownDoor", Chosen(Fondos(inner, 5, 2)));

            // The same when it is taken away from its row, at either side; the one in the middle takes only what is its own.
            Assert.Equal("EUpTube E-2DownNone EUpWall E-2DownDoor", Chosen(MezzanineEditing.RemoveLine(inner, 7)));
            Assert.Equal("EUpTube E-3DownNone EUpWall E-3DownDoor", Chosen(MezzanineEditing.RemoveLine(inner, 6)));
            Assert.Equal("E-3DownNone E-2DownTube E-2UpTube E-3DownDoor E-2DownWall E-2UpWall", Chosen(MezzanineEditing.RemoveLine(inner, 5)));

            // Where the fondo that is left has no front, there is nothing to say.
            var shorter = MezzanineEditing.WithFronts(three, new[] { (6, 4) }, null);
            Assert.Equal("EUpTube EUpWall", Chosen(MezzanineEditing.RemoveLine(shorter, 7)));
        }

        [Fact]
        public void ARackMovesAndIsRepeatedWithAllItsFondos()
        {
            var rack = Fondos(Fondos(Example(), 4, 2), 1, 3);
            rack = MezzanineEditing.WithAisle(MezzanineEditing.WithAisle(rack, 5, aisle => aisle with { Width = 50 }), 4, aisle => aisle with { Width = 40 });
            Assert.Equal("P1 A=A-2=A-3 B C D=D-2 E", Names(rack));
            rack = rack with { Accesses = new[] { new MezzanineAccess("e1", MezzanineAccessKind.Stair, "1", MezzanineSide.Left, 4, 0, 1, 40) { InAisle = true }, new MezzanineAccess("e2", MezzanineAccessKind.Stair, "2", MezzanineSide.Left, 3, 0, 1, 40), new MezzanineAccess("e3", MezzanineAccessKind.Stair, "3", MezzanineSide.Top, 4, 0, 1, 40) } };

            // B goes over the three of A; the aisle between them stays between them, with its stair, and the other stair goes with its line.
            foreach (var line in new[] { 4 })
            {
                var up = MezzanineEditing.MoveLineUp(rack, line);
                Assert.Equal("P1 B A=A-2=A-3 C D=D-2 E", Names(up));
                Assert.Equal((38.4, 40.0, 12.0, 50.0), (up.Aisles[1].Width, up.Aisles[2].Width, up.Aisles[3].Width, up.Aisles[5].Width));
                Assert.Equal(new[] { 2, 4, 4 }, up.Accesses.Select(one => one.At).ToArray());
                Assert.Equal(new[] { true, false, false }, up.Accesses.Select(one => one.InAisle).ToArray());
                Assert.Equal(Text(rack), Text(MezzanineEditing.MoveLineUp(up, 3))); // any of the fondos moves them all
            }

            Assert.Equal("P1 A=A-2=A-3 B D=D-2 C E", Names(MezzanineEditing.MoveLineUp(rack, 7)));
            Assert.Equal("A=A-2=A-3 P1 B C D=D-2 E", Names(MezzanineEditing.MoveLineUp(rack, 3)));
            var first = MezzanineEditing.MoveLineUp(rack, 3);
            Assert.Same(first, MezzanineEditing.MoveLineUp(first, 2));

            var again = MezzanineEditing.RepeatLine(rack, 2);
            Assert.Equal("P1 A=A-2=A-3 B C D=D-2 E F=F-2=F-3", Names(again));
            Assert.Equal((38.4, 12.0, 12.0), (again.Aisles[9].Width, again.Aisles[10].Width, again.Aisles[11].Width));
            Assert.Equal(again.Lines.Count, again.Lines.Select(line => line.Id).Distinct().Count());
            var full = MezzanineEditing.WithFondos(Example(), new[] { 1 }, 74);
            Assert.Equal(79, full.Lines.Count);
            Assert.Same(full, MezzanineEditing.RepeatLine(full, 1));
            Assert.Equal(80, MezzanineEditing.RepeatLine(full, 0).Lines.Count);
        }

        [Fact]
        public void WithoutItsFirstFondoTheOthersStayWhereTheyWere()
        {
            var rack = MezzanineEditing.WithAisle(Fondos(Example(), 2, 3), 2, aisle => aisle with { Width = 50 });
            Assert.Equal("P1 A B=B-2=B-3 C D E", Names(rack));
            rack = rack with { Accesses = new[] { new MezzanineAccess("e1", MezzanineAccessKind.Stair, "1", MezzanineSide.Left, 2, 0, 1, 40) { InAisle = true } } };
            var less = MezzanineEditing.RemoveLine(rack, 2);
            Assert.Equal(("P1 A B-2=B-3 C D E", 50.0, 2), (Names(less), less.Aisles[2].Width, less.Accesses[0].At));
            Assert.Equal("P1 A B=B-3 C D E", Names(MezzanineEditing.RemoveLine(rack, 3)));
            Assert.Equal("P1 A B=B-2 C D E", Names(MezzanineEditing.RemoveLine(rack, 4)));
            Assert.Equal("P1 A B-2=B-3=B-2-2 C D E", Names(Fondos(less, 2, 3)));

            // A new line goes after an aisle as the last one, whatever is between the last two.
            var last = MezzanineEditing.AddLine(Fondos(MezzanineEditing.WithAisle(Example(), 5, aisle => aisle with { Width = 44 }), 5, 2), MezzanineLineKind.Rack);
            Assert.Equal(("P1 A B C D E=E-2 F", 44.0), (Names(last), last.Aisles[7].Width));
        }

        // ------------------------------------------------------------------ its railing

        private static string Rises(MezzanineRack rack, int line, MezzanineFace face) =>
            string.Concat(Enumerable.Range(0, rack.CellCount + 1).Select(post => MezzanineRules.HasRailing(rack, line, post, face) ? 'b' : '-'));

        // The ends of a rack have the same behind whatever its fondos: the aisles at its sides.
        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void AWallBehindTheRackIsBehindAllItsFondos(int fondos)
        {
            var rack = Example() with { Accesses = Array.Empty<MezzanineAccess>() };
            foreach (var aisle in Enumerable.Range(1, 5)) rack = MezzanineEditing.WithAisle(rack, aisle, one => one with { Left = new[] { MezzanineEnd.Wall, MezzanineEnd.Wall, MezzanineEnd.Wall }, Right = new[] { MezzanineEnd.Wall, MezzanineEnd.Wall, MezzanineEnd.Wall } });
            const string none = "-------------";
            Assert.Equal((none, none), (Rises(rack, 1, Up), Rises(rack, 1, Down)));
            var many = Fondos(rack, 1, fondos);
            foreach (var line in Enumerable.Range(1, fondos))
            {
                Assert.Equal((line, none, none), (line, Rises(many, line, Up), Rises(many, line, Down)));
                Assert.False(MezzanineRails.CanRise(many, line, MezzanineSide.Left));
            }

            // With a wall at one side of the rack alone, all of them rise at that end.
            var half = MezzanineEditing.WithAisle(many, fondos + 1, one => one with { Left = new[] { MezzanineEnd.Wall, MezzanineEnd.Wall, MezzanineEnd.Railing } });
            foreach (var line in Enumerable.Range(1, fondos)) Assert.Equal((line, "b------------"), (line, Rises(half, line, Up)));
        }

        // The load levels of the other fondo go on from this one as its floor does.
        [Fact]
        public void NothingRisesBetweenAFondoAndTheLevelsOfTheOther()
        {
            var rack = Fondos(Example() with { Accesses = Array.Empty<MezzanineAccess>() }, 1, 2);
            MezzanineRack Above(int line)
            {
                var own = MezzanineEditing.WithOwnType(rack, Enumerable.Range(0, 12).Select(cell => (line, cell)).ToList());
                var result = MezzanineEditing.WithType(own.Rack, own.Id, type => type with { Sections = type.Sections.Select((section, at) => at < 3 ? section : new[] { new MezzanineLevel(40, MezzanineBeam.Step, 4, MezzanineSurface.Grating) }).ToArray() });
                Assert.Null(MezzanineRules.StructureProblem(result));
                return result;
            }

            var above = Above(2);
            var open = MezzanineEditing.WithAisle(above, 2, aisle => aisle with { Use = MezzanineAisleUse.Aisle, Floors = aisle.Floors.Select(cell => (IReadOnlyList<bool>)new[] { false, false, false }).ToArray() });
            Assert.Equal(("b-----------b", "bbbbbbbbbbbbb"), (Rises(above, 1, Down), Rises(open, 1, Down))); // at its ends, the whole cabecera
            Assert.Equal("b-----------b", Rises(Above(1), 2, Up));
        }

        // ------------------------------------------------------------------ the floor goes on over the separators

        [Fact]
        public void TheFloorGoesOnFromOneFondoToTheOther()
        {
            var one = Example() with { Accesses = Array.Empty<MezzanineAccess>() };
            var two = Fondos(one, 1, 2);
            // Over the last floor the racks have floor inside; under it, only their passages.
            Assert.Equal(("----b----b--", "bbbbbbbbbbbb"), (Over(0), Over(2)));
            string Over(int floor) => string.Concat(Enumerable.Range(0, 12).Select(cell => MezzanineRules.HasFloorOver(two, 2, cell, floor) ? 'b' : '-'));
            Assert.False(MezzanineRules.HasFloorOver(two, 3, 0, 2)); // an aisle has its own
            Assert.False(MezzanineRules.HasFloorOver(two, 0, 0, 2));
            Assert.False(MezzanineRules.HasFloor(two, 2, 0, 2));
            var apart = MezzanineEditing.WithFronts(two, new[] { (2, 3) }, "m1") is var same ? MezzanineEditing.WithFronts(same, new[] { (2, 3) }, null) : null;
            Assert.False(MezzanineRules.HasFloorOver(apart, 2, 3, 2)); // the other fondo has no front there

            // Counted in the cover of its floor, with no cargadores of its own.
            int Deck(MezzanineRack rack, int floor) => MezzanineBom.Build(rack, MezzanineTestKit.Catalog).Components.Where(it => it.ProfileId == "CUBIERTA_PISO_" + floor).Sum(it => it.Quantity);
            var strip = 12 * 96 * (32.68 + 12) / 1550.0031;
            Assert.InRange(Deck(two, 3) - Deck(one, 3), strip - 1, strip + 1);
            Assert.InRange(Deck(two, 1) - Deck(one, 1), strip / 6 - 1, strip / 6 + 1);
            double[] Joists(MezzanineRack rack) => MezzanineBom.Build(rack, MezzanineTestKit.Catalog).Components.Where(it => it.ProfileId == MezzanineBom.JoistId).Select(it => it.Length).Distinct().OrderBy(length => length).ToArray();
            Assert.Equal(Joists(one), Joists(two));

            // Drawn in the plan and in the cut, between the two faces that look at each other.
            var assembly = new MezzanineAssembly(two, MezzanineTestKit.Catalog);
            var (top, bottom) = (assembly.LineYs[1] + assembly.DepthOf(1), assembly.LineYs[2]);
            Assert.Equal(12, bottom - top, 6);
            MezzanineShape[] Shapes(MezzanineViewKind kind, int number, MezzanineShapeKind shape) => MezzanineViews.Build(assembly, new MezzanineViewKey(kind, number)).Shapes.Where(it => it.Kind == shape).ToArray();
            bool IsStrip(MezzanineShape shape) => Math.Abs(shape.Y1 + bottom) < 1e-6 && Math.Abs(shape.Y2 + top) < 1e-6;
            Assert.Equal((0, 2, 2, 1), (Plans(0), Plans(1), Plans(2), Plans(3)));
            int Plans(int floor) => Shapes(MezzanineViewKind.Plan, floor, MezzanineShapeKind.Floor).Count(IsStrip);
            Assert.Equal((assembly.PostXs[0], assembly.PostXs[12]), Shapes(MezzanineViewKind.Plan, 3, MezzanineShapeKind.Floor).Where(IsStrip).Select(shape => (shape.X1, shape.X2)).Single());
            int Cut(int cell, MezzanineShapeKind kind) => Shapes(MezzanineViewKind.Section, cell, kind).Count(shape => Math.Abs(shape.X1 - top) < 1e-6 && Math.Abs(shape.X2 - bottom) < 1e-6);
            Assert.Equal((1, 3, 0), (Cut(1, MezzanineShapeKind.Floor), Cut(5, MezzanineShapeKind.Floor), Cut(5, MezzanineShapeKind.Joist)));
        }

        // One rack more is what it adds, with its separators; nobody falls between two fondos.
        [Fact]
        public void TheRailingIsTheOneOfTheWholeRack()
        {
            var one = MezzanineEditing.WithSpan(Example(), 5, 0, 12);
            var two = Fondos(one, 5, 2);
            Assert.Empty(Errors(two));
            string Along(MezzanineRack rack, int line, int floor, MezzanineFace face) => string.Concat(Enumerable.Range(0, 12).Select(cell => MezzanineRails.IsAlong(rack, line, cell, floor, face) ? 'b' : '-'));
            for (var floor = 0; floor < 3; floor++)
                Assert.Equal((floor, Along(one, 5, floor, Down), "------------", "------------"), (floor, Along(two, 6, floor, Down), Along(two, 5, floor, Down), Along(two, 6, floor, Up)));
            Assert.Equal("bbbbbbbbbbbb", Along(two, 6, 2, Down));

            var separators = MezzanineBom.Build(two, MezzanineTestKit.Catalog).Components.Where(it => it.Category == SelectiveBomBuilder.Separador && it.Length == SelectiveRackDefaults.DefaultSeparator).Sum(it => it.Quantity);
            Assert.Equal(13 * two.SeparatorsPerFrame, separators);
        }
    }
}
