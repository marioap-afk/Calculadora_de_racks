using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Mezzanine;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-78 (Lote 5, ADR-0077): what there is at the faces of the fronts in place of the railing, level by level with the ground: an entrance, a door, an elevator, another
    /// mezzanine, a wall or anything else. Neither the rails nor the largueros that brace go there; it is drawn with its name and counts nothing.
    /// </summary>
    public class MezzanineFrontsTests
    {
        private const MezzanineFace Up = MezzanineFace.Up;
        private const MezzanineFace Down = MezzanineFace.Down;
        private const int Ground = MezzanineRails.Ground;

        private static MezzanineRack Example() => MezzanineTestKit.Example();

        // The example without its stair and its gate.
        private static MezzanineRack Bare() => Example() with { Accesses = Array.Empty<MezzanineAccess>() };

        private static MezzanineRack With(MezzanineRack rack, int line, MezzanineFace face, int floor, MezzanineEnd end, params int[] cells) =>
            MezzanineEditing.WithFrontEnd(rack, cells.Select(cell => (line, cell, face)).ToList(), floor, end);

        private static string Along(MezzanineRack rack, int line, int floor, MezzanineFace face) =>
            string.Concat(Enumerable.Range(0, rack.CellCount).Select(cell => MezzanineRails.IsAlong(rack, line, cell, floor, face) ? 'b' : '-'));

        private static string Rises(MezzanineRack rack, int line, MezzanineFace face) =>
            string.Concat(Enumerable.Range(0, rack.CellCount + 1).Select(post => MezzanineRules.HasRailing(rack, line, post, face) ? 'b' : '-'));

        private static int Beams(MezzanineRack rack) => MezzanineBom.Build(rack, MezzanineTestKit.Catalog).Components.Where(one => one.Category == SelectiveBomBuilder.Beam).Sum(one => one.Quantity);

        private static MezzanineView Plan(MezzanineRack rack, int number) => MezzanineViews.Build(new MezzanineAssembly(rack, MezzanineTestKit.Catalog), new MezzanineViewKey(MezzanineViewKind.Plan, number));

        private static IReadOnlyList<MezzanineShape> Drawn(MezzanineRack rack, int number) => Plan(rack, number).Shapes.Where(shape => shape.Kind == MezzanineShapeKind.AisleEnd).ToList();

        private static IReadOnlyList<(string Text, double X, double Y)> Names(MezzanineRack rack, int number) => Plan(rack, number).Plan.Flatten().Instances
            .Where(piece => MezzanineCatalog.Ends.Select(MezzanineCatalog.LabelOf).Contains(piece.Text)).Select(piece => (piece.Text, Math.Round(piece.Insertion.X, 2), Math.Round(piece.Insertion.Y, 2))).ToList();

        // ------------------------------------------------------------------ where the railing goes

        [Theory]
        [InlineData(MezzanineEnd.Entrance)]
        [InlineData(MezzanineEnd.Door)]
        [InlineData(MezzanineEnd.Elevator)]
        [InlineData(MezzanineEnd.Mezzanine)]
        [InlineData(MezzanineEnd.Wall)]
        [InlineData(MezzanineEnd.Other)]
        public void AFrontThatSaysAnotherThingHasNoRailsAtThatLevelAlone(MezzanineEnd end)
        {
            var rack = With(With(Bare(), 0, Up, 0, end, 2), 0, Up, Ground, end, 2, 3);
            Assert.Empty(MezzanineRules.ErrorsOf(rack, MezzanineTestKit.Catalog));
            Assert.Equal(("bb--bbbbbbbb", "bb-bbbbbbbbb", "bbbbbbbbbbbb", "bbbbbbbbbbbb"), (Along(rack, 0, Ground, Up), Along(rack, 0, 0, Up), Along(rack, 0, 1, Up), Along(rack, 0, 2, Up)));
            Assert.Equal(3 + 2 * 2, Beams(Bare()) - Beams(rack)); // the three of its railing, and the two that brace in each of the others

            // Said again, it is the railing again.
            Assert.Empty(With(With(rack, 0, Up, 0, MezzanineEnd.Railing, 2), 0, Up, Ground, MezzanineEnd.Railing, 2, 3).Openings);
            Assert.Equal(end, MezzanineRails.FrontAt(rack, 0, 2, 0, Up));
            Assert.Equal(MezzanineEnd.Railing, MezzanineRails.FrontAt(rack, 1, 2, 0, Up));
        }

        [Fact]
        public void EachFaceOfARackSaysItsOwn()
        {
            // The last rack has its passages and its column open to the outside; the rest, its load levels close it.
            Assert.Equal("----bb---b--", Along(Bare(), 5, 0, Down));
            var rack = With(Bare(), 5, Down, 0, MezzanineEnd.Entrance, 4);
            Assert.Equal("-----b---b--", Along(rack, 5, 0, Down));
            Assert.Equal("----bb---b--", Along(With(Bare(), 5, Up, 0, MezzanineEnd.Entrance, 4), 5, 0, Down));

            // Only the places of rails can have another thing: a face with levels, with floor at both sides or of a front that is not there is not one.
            Assert.Equal("----bb---b--", string.Concat(Enumerable.Range(0, 12).Select(cell => MezzanineRails.TakesRails(rack, 5, cell, 0, Down) ? 'b' : '-')));
            Assert.Equal((true, false, false, false), (MezzanineRails.TakesRails(rack, 0, 0, Ground, Up), MezzanineRails.TakesRails(rack, 0, 0, Ground, Down), MezzanineRails.TakesRails(rack, 5, 4, Ground, Down), MezzanineRails.TakesRails(rack, 0, 0, 3, Up)));
            Assert.Equal((false, false), (MezzanineRails.TakesRails(rack, 0, 0, -2, Up), MezzanineRails.TakesRails(rack, 5, 0, 0, Down)));
        }

        // Nobody falls where there is a wall or another mezzanine, so its posts do not rise; at a door or an entrance they do, as at the ends of the aisles.
        [Theory]
        [InlineData(MezzanineRailingKind.Rails)]
        [InlineData(MezzanineRailingKind.Posts)]
        public void ThePostsRiseUnlessTheirFrontsHaveAWallOrAnotherMezzanine(MezzanineRailingKind kind)
        {
            var rack = Bare() with { Railing = Bare().Railing with { Kind = kind } };
            var all = Enumerable.Range(0, 12).ToArray();
            Assert.Equal("bbbbbbbbbbbbb", Rises(rack, 0, Up));
            foreach (var end in new[] { MezzanineEnd.Wall, MezzanineEnd.Mezzanine })
            {
                Assert.Equal((end, "b-----------b"), (end, Rises(With(rack, 0, Up, 2, end, all), 0, Up))); // the ends of the line are closed by their own mark
                Assert.Equal((end, "bbbb--bbbbbbb"), (end, Rises(With(rack, 0, Up, 2, end, 3, 4, 5), 0, Up))); // the ones at its sides carry the rails of the next fronts
                Assert.Equal((end, "bbbbbbbbbbbbb"), (end, Rises(With(rack, 0, Up, 1, end, all), 0, Up))); // another floor
            }

            foreach (var end in new[] { MezzanineEnd.Entrance, MezzanineEnd.Door, MezzanineEnd.Elevator, MezzanineEnd.Other }) Assert.Equal((end, "bbbbbbbbbbbbb"), (end, Rises(With(rack, 0, Up, 2, end, all), 0, Up)));

            // Where a gate arrives there is no wall.
            var gate = With(rack, 0, Up, 2, MezzanineEnd.Wall, all) with { Accesses = new[] { new MezzanineAccess("e1", MezzanineAccessKind.PalletGate, "Puerta", MezzanineSide.Top, 6, 0, 3, 60) } };
            Assert.Equal("b-----bb----b", Rises(gate, 0, Up));
            Assert.Equal("b-----------b", Rises(gate with { Accesses = new[] { gate.Accesses[0] with { To = 2 } } }, 0, Up));
            Assert.Equal("b-----------b", Rises(gate with { Accesses = new[] { gate.Accesses[0] with { Side = MezzanineSide.Bottom } } }, 0, Up));
        }

        // What was said of a front is kept while there is no place for it, and says nothing: neither the posts nor the notices look at it.
        [Fact]
        public void WhatCannotBeChosenHasNoForce()
        {
            var fronts = Enumerable.Range(2, 10).ToArray();
            var plain = MezzanineEditing.WithType(Bare(), "m2", type => type with { Sections = type.Sections.Select((section, at) => at < 3 ? section : new[] { new MezzanineLevel(40, MezzanineBeam.Step, 4, MezzanineSurface.Grating) }).ToArray() });
            var walled = With(Bare(), 5, Down, 2, MezzanineEnd.Wall, fronts);
            var rack = walled with { Types = plain.Types };
            var shown = fronts.Where(cell => MezzanineRails.TakesRails(rack, 5, cell, 2, Down)).ToArray();
            Assert.InRange(shown.Length, 1, 9);
            Assert.Equal(10, rack.Openings.Count);

            // With the railing again in the ones that can be chosen, it is as if nobody had said anything.
            var again = With(rack, 5, Down, 2, MezzanineEnd.Railing, shown);
            Assert.Equal(10 - shown.Length, again.Openings.Count);
            Assert.Equal(Rises(plain, 5, Down), Rises(again, 5, Down));
            Assert.NotEqual(Rises(plain, 5, Down), Rises(rack, 5, Down));

            string[] Notices(int cell) => MezzanineRules.NoticesOf(rack with { Accesses = new[] { new MezzanineAccess("e1", MezzanineAccessKind.PalletGate, "Puerta 1", MezzanineSide.Bottom, cell, 0, 3, 60) } }).Where(text => text.Contains("Pared")).ToArray();
            Assert.Single(Notices(shown[0]));
            Assert.Empty(Notices(fronts.Except(shown).First()));
        }

        [Fact]
        public void TheLinesHaveRailingWhereItIsAsked()
        {
            static string Has(MezzanineRailing railing) => string.Concat(Enumerable.Range(Ground, 4).Select(floor => MezzanineRails.LinesHaveRailing(Example() with { Railing = railing }, floor) ? 'b' : '-'));
            var rails = Example().Railing;
            Assert.Equal(("bbbb", "b---"), (Has(rails), Has(rails with { LongFaces = false }))); // over the ground they brace
            Assert.Equal("bb-b", Has(MezzanineEditing.WithRailLevel(Example(), 1, level => level with { BeamsBy = MezzanineRailBeams.None }).Railing));
            var posts = rails with { Kind = MezzanineRailingKind.Posts };
            Assert.Equal(("---b", "----", "----"), (Has(posts), Has(posts with { LongFaces = false }), Has(posts with { Rise = 0 })));
        }

        [Fact]
        public void ACutThroughAnEntranceIsNotEqualToTheOthers()
        {
            static string Cuts(MezzanineRack rack) => string.Join(" ", MezzanineViews.CutsOf(rack).Select(same => string.Join(",", same.Select(cell => cell + 1))));
            Assert.Equal("1 2 3 4,7,8,9,11 5,10 6 12", Cuts(Bare()));
            Assert.Equal("1 2 3 4 5,10 6 7,8,9,11 12", Cuts(With(Bare(), 0, Up, Ground, MezzanineEnd.Entrance, 3)));
            Assert.Equal("1 2 3 4,7,9,11 5,10 6 8 12", Cuts(With(Bare(), 0, Up, 1, MezzanineEnd.Door, 7)));
        }

        // ------------------------------------------------------------------ how it is drawn

        [Fact]
        public void ItIsDrawnWithItsNameAtItsLevelAndCountsNothing()
        {
            var rack = With(With(With(With(With(Bare(), 0, Up, 0, MezzanineEnd.Door, 2), 0, Up, 0, MezzanineEnd.Wall, 5, 6, 8), 0, Up, 0, MezzanineEnd.Elevator, 9, 10), 0, Up, 0, MezzanineEnd.Other, 0), 0, Up, Ground, MezzanineEnd.Entrance, 3);
            var xs = new MezzanineAssembly(rack, MezzanineTestKit.Catalog).PostXs;
            double Left(int cell) => Math.Round(xs[cell] + 1.5, 2);
            double Right(int cell) => Math.Round(xs[cell + 1] - 1.5, 2);
            double Middle(int first, int last) => Math.Round((xs[first] + xs[last + 1]) / 2, 2);

            // A wall goes on from front to front; a door and an elevator are of one each. «Otro» draws nothing.
            Assert.Equal(new[] { (Left(2), 0.0, Right(2), 3.0), (Left(5), 0, Right(6), 6), (Left(8), 0, Right(8), 6), (Left(9), 0, Right(9), 36), (Left(10), 0, Right(10), 36) },
                Drawn(rack, 1).Select(shape => (Math.Round(shape.X1, 2), shape.Y1, Math.Round(shape.X2, 2), shape.Y2)).ToArray());
            Assert.Equal(new[] { ("Puerta", Middle(2, 2), 24.0), ("Pared", Middle(5, 6), 24), ("Pared", Middle(8, 8), 24), ("Elevador", Middle(9, 9), 30), ("Elevador", Middle(10, 10), 30) }, Names(rack, 1).ToArray());
            Assert.All(Drawn(rack, 1), shape => Assert.True(shape.IsArea));

            // With floor at the other side too there is no railing to replace: it is not drawn there, and it is again when that floor goes.
            var closed = MezzanineEditing.WithAisleFloor(rack, new[] { (0, 2) }, 0, true);
            Assert.Equal((4, 5), (Drawn(closed, 1).Count, Drawn(MezzanineEditing.WithAisleFloor(closed, new[] { (0, 2) }, 0, false), 1).Count));

            // The way through, two arrows that come in.
            Assert.Equal(("Entrada", Middle(3, 3), 24.0), Assert.Single(Names(rack, 0)));
            var arrows = Drawn(rack, 0);
            Assert.Equal((6, 2), (arrows.Count, arrows.Count(line => (line.Y1, line.Y2, line.X1 == line.X2) == (18, 0, true))));
            Assert.All(arrows.Where(line => line.Y1 == 0), head => Assert.Equal((5.0, 2.5), (head.Y2, Math.Abs(head.X2 - head.X1))));
            Assert.Empty(Drawn(rack, 2));
            Assert.Empty(Names(rack, 3));

            // It is in the box of its view, and the BOM is the one of the same mezzanine with nothing there.
            foreach (var plan in new[] { 0, 1 })
                Assert.True(Plan(rack, plan).Plan.Flatten().Instances.Single(piece => piece.Text?.StartsWith("Mezzanine: ") == true).Insertion.Y >= Names(rack, plan).Max(name => name.Y) + 3 + 18); // the title, over it
            static string Bom(MezzanineRack one) => string.Join("\n", MezzanineBom.Build(one, MezzanineTestKit.Catalog).Components.Select(it => it.Description + "~" + it.Length + "~" + it.Quantity));
            Assert.Equal(Bom(rack with { Openings = rack.Openings.Select(one => one with { End = MezzanineEnd.Other }).ToArray() }), Bom(rack));
        }

        [Fact]
        public void ItGoesOnTheSideWhereNothingIsWalkedOn()
        {
            var assembly = new MezzanineAssembly(Bare(), MezzanineTestKit.Catalog);
            var bottom = -(assembly.LineYs[5] + assembly.DepthOf(5));
            (double, double) Span(MezzanineRack rack, int plan) => Drawn(rack, plan) is { Count: 1 } one ? (Math.Round(one[0].Y1, 2), Math.Round(one[0].Y2, 2)) : (double.NaN, double.NaN);
            (double, double) At(double from, double to) => (Math.Round(from, 2), Math.Round(to, 2));

            // Under the last line, and its name below.
            var last = With(Bare(), 5, Down, 0, MezzanineEnd.Door, 4);
            Assert.Equal(At(bottom, bottom - 3), Span(last, 1));
            Assert.Equal(Math.Round(bottom - 9, 2), Assert.Single(Names(last, 1)).Y);

            // A line of posts that is the last one, at its floors and at the ground; the first one, over it.
            var posts = MezzanineEditing.WithKind(Bare(), 5, MezzanineLineKind.Posts);
            var back = new MezzanineAssembly(posts, MezzanineTestKit.Catalog) is var one ? -(one.LineYs[5] + one.DepthOf(5)) : 0;
            foreach (var floor in new[] { Ground, 0 }) Assert.Equal((floor, At(back, back - 3)), (floor, Span(With(posts, 5, Up, floor, MezzanineEnd.Door, 4), floor + 1)));
            foreach (var floor in new[] { Ground, 0 }) Assert.Equal((floor, At(0, 3)), (floor, Span(With(posts, 0, Up, floor, MezzanineEnd.Door, 4), floor + 1)));

            // One between others, at the ground, over it. It does not go into the line there.
            var middle = MezzanineEditing.WithKind(Bare(), 2, MezzanineLineKind.Posts);
            var line = new MezzanineAssembly(middle, MezzanineTestKit.Catalog).LineYs[2];
            Assert.Equal(At(-line, -line + 36), Span(With(middle, 2, Up, Ground, MezzanineEnd.Elevator, 4), 0));
            var narrow = MezzanineEditing.WithAisle(middle, 2, aisle => aisle with { Width = 20 });
            line = new MezzanineAssembly(narrow, MezzanineTestKit.Catalog).LineYs[2];
            Assert.Equal(At(-line, -line + 20), Span(With(narrow, 2, Up, Ground, MezzanineEnd.Elevator, 4), 0));

            // Where the next line has no front there, it is not what limits it: under C, D starts at the second cell.
            var beside = MezzanineEditing.WithAisle(Bare(), 4, aisle => aisle with { Width = 20 });
            var under = new MezzanineAssembly(beside, MezzanineTestKit.Catalog) is var two ? -(two.LineYs[3] + two.DepthOf(3)) : 0;
            Assert.Equal(At(under, under - 36), Span(With(beside, 3, Down, 2, MezzanineEnd.Elevator, 0), 3));

            // At the hole of an aisle, in the aisle; at a front with nothing inside, in the rack, between its posts.
            var hole = MezzanineEditing.WithAisleFloor(Bare(), new[] { (2, 4) }, 0, false);
            Assert.Equal(At(-assembly.LineYs[2], -assembly.LineYs[2] + 36), Span(With(hole, 2, Up, 0, MezzanineEnd.Elevator, 4), 1));
            var column = MezzanineEditing.WithType(Bare(), "co", type => type with { Inside = new[] { MezzanineInside.No, MezzanineInside.No, MezzanineInside.No } });
            Assert.Equal(At(-assembly.LineYs[5] - 3, -assembly.LineYs[5] - 3 - (32.68 - 6)), Span(With(column, 5, Up, 0, MezzanineEnd.Elevator, 5), 1));
        }

        // Two faces that look at each other across a hole: an elevator that both say is one; two other things share the room.
        [Fact]
        public void WhatTwoFacesSayOfTheSameHoleFitsInIt()
        {
            static (double, double)[] Spans(MezzanineRack rack) => Drawn(rack, 1).Where(shape => shape.IsArea).Select(shape => (Math.Round(Math.Max(shape.Y1, shape.Y2), 2), Math.Round(Math.Min(shape.Y1, shape.Y2), 2))).OrderByDescending(span => span.Item1).ToArray();
            static (double, double) At(double from, double to) => (Math.Round(from, 2), Math.Round(to, 2));
            var hole = MezzanineEditing.WithAisleFloor(Bare(), new[] { (4, 4) }, 0, false);
            var assembly = new MezzanineAssembly(hole, MezzanineTestKit.Catalog);
            var (top, bottom) = (-(assembly.LineYs[3] + assembly.DepthOf(3)), -assembly.LineYs[4]);
            Assert.Equal((true, true), (MezzanineRails.TakesRails(hole, 3, 4, 0, Down), MezzanineRails.TakesRails(hole, 4, 4, 0, Up)));

            Assert.Equal(new[] { At(top, top - 36) }, Spans(With(With(hole, 3, Down, 0, MezzanineEnd.Elevator, 4), 4, Up, 0, MezzanineEnd.Elevator, 4)));
            Assert.Equal("Elevador", Assert.Single(Names(With(With(hole, 3, Down, 0, MezzanineEnd.Elevator, 4), 4, Up, 0, MezzanineEnd.Elevator, 4), 1)).Text);
            Assert.Equal(new[] { At(bottom + 36, bottom) }, Spans(With(hole, 4, Up, 0, MezzanineEnd.Elevator, 4))); // one side alone says it
            var half = (top - bottom) / 2 - 1;
            Assert.Equal(new[] { At(top, top - half), At(bottom + half, bottom) }, Spans(With(With(hole, 3, Down, 0, MezzanineEnd.Elevator, 4), 4, Up, 0, MezzanineEnd.Mezzanine, 4)));
            Assert.Equal(new[] { At(top, top - half), At(bottom + 3, bottom) }, Spans(With(With(hole, 3, Down, 0, MezzanineEnd.Elevator, 4), 4, Up, 0, MezzanineEnd.Door, 4)));
            Assert.Equal(2, Spans(With(With(hole, 3, Down, 0, MezzanineEnd.Wall, 4), 4, Up, 0, MezzanineEnd.Wall, 4)).Length); // two walls are two

            // With no front between them, the two faces are the ones of the lines that have one.
            var wide = MezzanineEditing.WithFronts(MezzanineEditing.WithAisleFloor(hole, new[] { (5, 4) }, 0, false), new[] { (4, 4) }, null);
            Assert.Single(Spans(With(With(wide, 3, Down, 0, MezzanineEnd.Mezzanine, 4), 5, Up, 0, MezzanineEnd.Mezzanine, 4)));

            // Over the ground each line of posts has its own at its side: they do not look at each other.
            var posts = MezzanineEditing.WithKind(MezzanineEditing.WithKind(Bare(), 2, MezzanineLineKind.Posts), 3, MezzanineLineKind.Posts);
            Assert.Equal(2, Drawn(With(With(posts, 2, Up, Ground, MezzanineEnd.Elevator, 4), 3, Up, Ground, MezzanineEnd.Elevator, 4), 0).Count);

            // Inside a rack, its two faces.
            var column = MezzanineEditing.WithFronts(MezzanineEditing.WithType(Bare(), "co", type => type with { Inside = new[] { MezzanineInside.No, MezzanineInside.No, MezzanineInside.No } }), new[] { (4, 5) }, "co");
            var inside = With(With(column, 4, Up, 0, MezzanineEnd.Elevator, 5), 4, Down, 0, MezzanineEnd.Elevator, 5);
            Assert.Equal(new[] { At(-assembly.LineYs[4] - 3, -assembly.LineYs[4] - 3 - (32.68 - 6)) }, Spans(inside));
        }

        // As at the ends of the aisles: the stair or the gate is what is drawn, and it is said.
        [Fact]
        public void WhereAStairOrAGateArrivesOnlyItIsDrawn()
        {
            var gate = new MezzanineAccess("e1", MezzanineAccessKind.PalletGate, "Puerta 1", MezzanineSide.Top, 6, 0, 2, 60);
            var rack = With(Bare(), 0, Up, 1, MezzanineEnd.Wall, 5, 6, 7) with { Accesses = new[] { gate } };
            Assert.Equal(2, Drawn(rack, 2).Count); // the wall, at both sides of it
            Assert.Equal("«Puerta 1» llega a la línea P1 en la celda 7, donde el Piso 2 dice «Pared». Ahí solo se dibuja «Puerta 1».", Assert.Single(MezzanineRules.NoticesOf(rack)));
            Assert.Empty(MezzanineRules.NoticesOf(rack with { Accesses = new[] { gate with { To = 1 } } }));
            Assert.Empty(MezzanineRules.NoticesOf(With(rack, 0, Up, 1, MezzanineEnd.Other, 6)));
            Assert.Empty(MezzanineRules.NoticesOf(rack with { Accesses = new[] { gate with { At = 9 } } }));
        }

        // Without its largueros over the ground nothing braces a line of single posts.
        [Fact]
        public void ALineOfPostsWithNoLargueroOverTheGroundIsSaid()
        {
            var all = Enumerable.Range(0, 12).ToArray();
            var open = With(Bare(), 0, Up, Ground, MezzanineEnd.Entrance, all);
            Assert.Equal("Línea P1: en la planta baja ninguno de sus frentes lleva largueros, y sin ellos sus postes no tienen nada que los arriostre.", Assert.Single(MezzanineRules.NoticesOf(open)));
            Assert.Empty(MezzanineRules.NoticesOf(With(open, 0, Up, Ground, MezzanineEnd.Railing, 4)));
            Assert.Empty(MezzanineRules.NoticesOf(MezzanineEditing.WithRailLevel(open, Ground, level => level with { BeamsBy = MezzanineRailBeams.None }))); // the whole level has none: it was asked
            Assert.Empty(MezzanineRules.NoticesOf(open with { Railing = open.Railing with { Kind = MezzanineRailingKind.Posts } }));

            var apart = MezzanineEditing.WithFronts(open, new[] { (0, 5) }, null);
            Assert.Contains("ninguno de sus frentes de la celda 1 a 5 lleva", Assert.Single(MezzanineRules.NoticesOf(With(apart, 0, Up, Ground, MezzanineEnd.Railing, 8)), text => text.StartsWith("Línea P1")));
        }

        // ------------------------------------------------------------------ it goes with its front

        [Fact]
        public void WhatThereIsAtAFrontGoesWithIt()
        {
            static string Said(MezzanineRack rack) => string.Join(" ", rack.Openings.Select(one => rack.Lines.First(line => line.Id == one.LineId).Name + (one.Face == Down ? "'" : "") + (one.Cell + 1) + "/" + (one.Floor + 1) + one.End));
            var rack = With(With(With(Bare(), 0, Up, Ground, MezzanineEnd.Entrance, 2), 0, Up, 2, MezzanineEnd.Wall, 11), 5, Down, 1, MezzanineEnd.Door, 4, 11);
            Assert.Equal("P13/0Entrance P112/3Wall E'5/2Door E'12/2Door", Said(rack));

            // A wall goes on along the new cells; a door is of its front alone.
            Assert.Equal("P13/0Entrance P112/3Wall E'5/2Door E'12/2Door P113/3Wall P114/3Wall", Said(MezzanineEditing.WithCells(rack, 14)));
            Assert.Equal("P13/0Entrance", Said(MezzanineEditing.WithCells(rack, 4)));

            // The floors: the new one takes what the last one had, and the ground stays.
            Assert.Equal("P13/0Entrance P112/3Wall E'5/2Door E'12/2Door P112/4Wall", Said(MezzanineEditing.AddFloor(rack)));
            Assert.Equal("P13/0Entrance P112/2Wall E'5/1Door E'12/1Door", Said(MezzanineEditing.RemoveFloor(rack, 0)));
            Assert.Equal("P13/0Entrance P112/2Wall", Said(MezzanineEditing.RemoveFloor(rack, 1)));

            // The lines: moved, repeated, taken away, of another kind or with no front there.
            Assert.Equal(Said(rack), Said(MezzanineEditing.MoveLineUp(rack, 5)));
            Assert.Equal(Said(rack) + " F'5/2Door F'12/2Door", Said(MezzanineEditing.RepeatLine(rack, 5)));
            Assert.Equal("E'5/2Door E'12/2Door", Said(MezzanineEditing.RemoveLine(rack, 0)));
            Assert.Equal("P13/0Entrance P112/3Wall", Said(MezzanineEditing.WithKind(rack, 5, MezzanineLineKind.Posts)));
            Assert.Equal("P112/3Wall E'5/2Door E'12/2Door", Said(MezzanineEditing.WithFronts(rack, new[] { (0, 2) }, null)));
            Assert.Equal(Said(rack), Said(With(rack, 5, Down, 1, MezzanineEnd.Door, 0))); // E has no front in the first cell
        }

        [Fact]
        public void OneThatIsNowhereIsNotAWholeMezzanine()
        {
            var rack = Example();
            foreach (var one in new[] { new MezzanineOpening(99, 0, 0, Up, MezzanineEnd.Door), new MezzanineOpening(1, 12, 0, Up, MezzanineEnd.Door), new MezzanineOpening(1, -1, 0, Up, MezzanineEnd.Door),
                         new MezzanineOpening(1, 0, 3, Up, MezzanineEnd.Door), new MezzanineOpening(1, 0, -2, Up, MezzanineEnd.Door), null })
                Assert.Equal("Lo que hay en un frente en lugar del barandal no tiene su lugar.", MezzanineRules.StructureProblem(rack with { Openings = new[] { one } }));
            foreach (var floor in new[] { -1, 2 }) Assert.Null(MezzanineRules.StructureProblem(rack with { Openings = new[] { new MezzanineOpening(1, 11, floor, Up, MezzanineEnd.Door) } }));
        }

        [Theory]
        [InlineData("3", "2")]
        [InlineData("3, 7 a 9", "2,6,7,8")]
        [InlineData(" 7-9 ,3,8 ", "2,6,7,8")]
        [InlineData("12 A 12", "11")]
        [InlineData("0", null)]
        [InlineData("13", null)]
        [InlineData("9 a 7", null)]
        [InlineData("3,", null)]
        [InlineData("", null)]
        [InlineData("a", null)]
        [InlineData("3 7", null)]
        [InlineData("99999999999999999999", null)]
        public void TheCellsOfATextAreTheOnesItSays(string text, string cells)
        {
            Assert.Equal(cells, MezzanineRules.CellsOf(text, 12) is { } read ? string.Join(",", read) : null);
            if (cells != null) Assert.Equal(MezzanineRules.CellsOf(text, 12), MezzanineRules.CellsOf(MezzanineRules.CellsText(MezzanineRules.CellsOf(text, 12)), 12));
        }
    }
}
