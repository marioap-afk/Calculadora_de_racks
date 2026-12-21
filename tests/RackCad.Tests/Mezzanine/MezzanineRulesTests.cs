using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Mezzanine;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>What the tests of a mezzanine share: the catalog of the repository and small changes of the example.</summary>
    internal static class MezzanineTestKit
    {
        private static readonly Lazy<RackCatalog> Loaded = new Lazy<RackCatalog>(() => JsonRackCatalogProvider.FromBaseDirectory().Load());

        internal static RackCatalog Catalog => Loaded.Value;

        internal static MezzanineRack Example() => MezzanineExample.Create(Catalog);

        /// <summary>The same mezzanine with a railing of posts only: nothing hangs between them.</summary>
        internal static MezzanineRack PostsOnly(MezzanineRack rack) => rack with { Railing = rack.Railing with { Kind = MezzanineRailingKind.Posts } };

        internal static MezzanineGrid Grid(MezzanineRack rack) => MezzanineGrid.Of(rack, Catalog);

        /// <summary>Changes one line of a mezzanine.</summary>
        internal static MezzanineRack Line(MezzanineRack rack, int line, Func<MezzanineLine, MezzanineLine> change) => MezzanineEditing.WithLine(rack, line, change);

        /// <summary>What there is at the two ends of an aisle, on every floor.</summary>
        internal static MezzanineRack Ends(MezzanineRack rack, int aisle, MezzanineEnd left, MezzanineEnd right)
        {
            var floors = Enumerable.Range(0, rack.FloorCount).ToList();
            return MezzanineEditing.WithAisleEnds(MezzanineEditing.WithAisleEnds(rack, new[] { aisle }, MezzanineSide.Left, floors, left), new[] { aisle }, MezzanineSide.Right, floors, right);
        }
    }

    /// <summary>
    /// I-78 (Lote 5, ADR-0077): the rules of a modular mezzanine: which larguero each face of a floor takes, where each thing is, how high the
    /// cabeceras are, which posts rise as railing and what is wrong.
    /// </summary>
    public class MezzanineRulesTests
    {
        private const MezzanineFace Up = MezzanineFace.Up;
        private const MezzanineFace Down = MezzanineFace.Down;

        private static MezzanineRack Example() => MezzanineTestKit.Example();

        private static MezzanineRack Aisle(MezzanineRack rack, int aisle, int cell, int floor, bool on) => MezzanineEditing.WithAisleFloor(rack, new[] { (aisle, cell) }, floor, on);

        // ------------------------------------------------------------------ the larguero of a floor

        // So many in each front or, by distance, as many as leave no more than it from one to the next, evenly spread.
        [Fact]
        public void TheCargadoresAreCountedOrGoByTheirDistance()
        {
            foreach (var (distance, pitch, count) in new[] { (18.0, 96.0, 6), (16.0, 96.0, 6), (24.0, 96.0, 4), (95.0, 96.0, 2), (96.0, 96.0, 1), (200.0, 96.0, 1), (18.0, 63.5, 4), (4.0, 96.0, 24) })
            {
                var joists = new MezzanineJoists(true, 4, distance);
                Assert.Equal((distance, pitch, count), (distance, pitch, MezzanineRules.JoistsIn(joists, pitch)));
                Assert.True(pitch / count <= distance + 1e-9);
                Assert.Equal(4, MezzanineRules.JoistsIn(joists with { ByDistance = false }, pitch));
            }

            // Each aisle has its own, and the racks the ones of their floor; a wider cell takes more of them.
            var rack = MezzanineEditing.WithCellLength(Example(), new[] { 3 }, 60);
            rack = MezzanineEditing.WithAisle(rack, 1, aisle => aisle with { Joists = new MezzanineJoists(true, 4, 18) });
            var assembly = new MezzanineAssembly(rack, MezzanineTestKit.Catalog);
            int Count(MezzanineRack one, bool inAisle) => new MezzanineAssembly(one, MezzanineTestKit.Catalog).Panels.Where(field => field.InAisle == inAisle).Sum(field => field.Along.Count);
            var wide = Math.Ceiling((assembly.PostXs[4] - assembly.PostXs[3]) / 18 - 1e-9);
            var others = Enumerable.Range(0, 3).Sum(floor => Enumerable.Range(2, 4).Sum(aisle => Enumerable.Range(0, 12).Count(cell => MezzanineRules.HasFloor(rack, aisle, cell, floor))));
            Assert.Equal(3 * (11 * Math.Ceiling((assembly.PostXs[1] - assembly.PostXs[0]) / 18) + wide) + 4 * others, Count(rack, true));
            Assert.Equal((4.0, 6.0), (wide, Math.Ceiling((assembly.PostXs[1] - assembly.PostXs[0]) / 18)));

            var inside = Enumerable.Range(0, 3).Sum(floor => Enumerable.Range(0, 6).Sum(line => Enumerable.Range(0, 12).Count(cell => cell != 3 && MezzanineRules.HasInside(MezzanineRules.TypeAt(rack, line, cell), floor))));
            var narrow = Enumerable.Range(0, 3).Sum(floor => Enumerable.Range(0, 6).Count(line => MezzanineRules.HasInside(MezzanineRules.TypeAt(rack, line, 3), floor)));
            Assert.Equal(4 * (inside + narrow), Count(rack, false));
            Assert.Equal(6 * inside + 4 * narrow, Count(rack with { InsideJoists = new MezzanineJoists(true, 4, 18) }, false));

            // The BOM counts them all and the plans draw as many.
            foreach (var one in new[] { rack, rack with { InsideJoists = new MezzanineJoists(true, 1, 12) } })
            {
                var counted = MezzanineBom.Build(one, MezzanineTestKit.Catalog).Components.Where(it => it.ProfileId == MezzaninePanels.PanelId).Sum(it => it.Quantity);
                Assert.Equal(Count(one, true) + Count(one, false), counted);
                Assert.Equal(counted, Enumerable.Range(1, 3).Sum(floor => MezzanineViews.Build(new MezzanineAssembly(one, MezzanineTestKit.Catalog), new MezzanineViewKey(MezzanineViewKind.Plan, floor))
                    .Plan.Flatten().Instances.Count(piece => piece.Role == HeaderBlockRole.FloorPanel)));
            }

            foreach (var joists in new[] { new MezzanineJoists(true, 4, 3), new MezzanineJoists(false, 4, 0), new MezzanineJoists(false, -1, 18), null })
            {
                Assert.False(MezzanineRules.IsWhole(rack with { InsideJoists = joists }));
                Assert.False(MezzanineRules.IsWhole(MezzanineEditing.WithAisle(rack, 2, aisle => aisle with { Joists = joists })));
            }

            // All the aisles at once; the edges of the mezzanine have none to change.
            var all = MezzanineEditing.WithJoists(rack, one => one with { ByDistance = true, Distance = 12 });
            Assert.Equal(new[] { false, true, true, true, true, true, false }, all.Aisles.Select(aisle => aisle.Joists.ByDistance && aisle.Joists.Distance == 12).ToArray());
        }

        [Fact]
        public void TheExampleHasNoErrors()
        {
            var rack = Example();
            Assert.Empty(MezzanineRules.ErrorsOf(rack, MezzanineTestKit.Catalog));
            Assert.Empty(MezzanineRules.NoticesOf(rack));
            Assert.True(MezzanineRules.IsWhole(rack));
        }

        [Fact]
        public void EachFaceOfARackTakesTheLargueroOfTheFloorsAtItsSides()
        {
            // Line A, cell 1: levels over Floors 1 and 2, so no floor inside there; none over Floor 3.
            var rack = Example();
            Assert.Equal(new[] { MezzanineBeam.Inverted, MezzanineBeam.Inverted, MezzanineBeam.WithAngle }, Enumerable.Range(0, 3).Select(floor => MezzanineRules.BeamAt(rack, 1, 0, floor, Up)).ToArray());

            // The passage (cell 5) has floor inside at every floor.
            Assert.Equal(MezzanineBeam.WithAngle, MezzanineRules.BeamAt(rack, 1, 4, 0, Up));

            // With no floor in the aisle of one face, that face only holds the floor inside, or nothing.
            var without = Aisle(Aisle(rack, 1, 0, 0, false), 1, 4, 0, false);
            Assert.Equal(MezzanineBeam.None, MezzanineRules.BeamAt(without, 1, 0, 0, Up));
            Assert.Equal(MezzanineBeam.Step, MezzanineRules.BeamAt(without, 1, 4, 0, Up));
            Assert.Equal(MezzanineBeam.Inverted, MezzanineRules.BeamAt(without, 1, 0, 0, Down));
        }

        [Fact]
        public void ALineOfPostsTakesOneLarguero()
        {
            // The example has floor only after P1: a step. With floor before it too, an angle; with none, nothing.
            var rack = Example();
            Assert.Equal(MezzanineBeam.Step, MezzanineRules.BeamAt(rack, 0, 0, 0, Up));
            Assert.Equal(MezzanineBeam.WithAngle, MezzanineRules.BeamAt(Aisle(rack, 0, 0, 0, true), 0, 0, 0, Up));
            Assert.Equal(MezzanineBeam.None, MezzanineRules.BeamAt(Aisle(rack, 1, 0, 0, false), 0, 0, 0, Up));
            Assert.Single(MezzanineRules.FacesOf(MezzanineLineKind.Posts));
        }

        [Fact]
        public void TheFloorInsideFollowsTheLevelsRightAboveItAndCanBeSaid()
        {
            var type = Example().Types[0];
            Assert.Equal(new[] { false, false, true }, Enumerable.Range(0, 3).Select(floor => MezzanineRules.HasInside(type, floor)).ToArray());
            var said = type with { Inside = new[] { MezzanineInside.Yes, MezzanineInside.Automatic, MezzanineInside.No } };
            Assert.Equal(new[] { true, false, false }, Enumerable.Range(0, 3).Select(floor => MezzanineRules.HasInside(said, floor)).ToArray());
        }

        [Fact]
        public void AChosenLargueroRulesOnlyItsFace()
        {
            var rack = MezzanineEditing.WithBeam(Example(), new[] { (1, 0) }, 0, Up, MezzanineBeam.Tube);
            Assert.Equal(MezzanineBeam.Tube, MezzanineRules.BeamAt(rack, 1, 0, 0, Up));
            Assert.Equal(MezzanineBeam.Inverted, MezzanineRules.AutomaticBeam(rack, 1, 0, 0, Up));
            Assert.Equal(MezzanineBeam.Inverted, MezzanineRules.BeamAt(rack, 1, 0, 0, Down));
            Assert.Equal(MezzanineBeam.Inverted, MezzanineRules.BeamAt(rack, 1, 1, 0, Up));
            Assert.Null(MezzanineRules.ChosenBeam(MezzanineEditing.WithBeam(rack, new[] { (1, 0) }, 0, Up, null), 1, 0, 0, Up));
        }

        [Fact]
        public void AnAisleNeedsALineThatHoldsItAndASeparatorHasNoFloor()
        {
            // Lines D and E have no front in cell 1: the aisle between them has no floor there even when its mark is on.
            var rack = Aisle(Example(), 5, 0, 0, true);
            Assert.False(MezzanineRules.HasFloor(rack, 5, 0, 0));
            Assert.True(MezzanineRules.HasFloor(Aisle(rack, 4, 0, 0, true), 4, 0, 0)); // C has one there
            Assert.Contains("entre C y D, celda 1", Assert.Single(MezzanineRules.NoticesOf(Aisle(rack, 4, 0, 0, true))));

            var separated = MezzanineEditing.WithAisle(Example(), 2, aisle => aisle with { Use = MezzanineAisleUse.Separator });
            Assert.False(MezzanineRules.HasFloor(separated, 2, 3, 0));
            Assert.Equal(13, MezzanineRules.SeparatedPosts(separated, 2).Count);
            Assert.Empty(MezzanineRules.SeparatedPosts(separated, 3));
        }

        // ------------------------------------------------------------------ heights

        [Fact]
        public void EveryLargueroGoesToATroquel()
        {
            var rack = Example();
            var grid = MezzanineTestKit.Grid(rack);
            Assert.Equal(2.0, grid.Pitch);
            foreach (var row in MezzanineRules.StackOf(rack, grid, rack.Types[0]))
                Assert.Equal(0.0, (row.Y - grid.Base) / grid.Pitch - Math.Round((row.Y - grid.Base) / grid.Pitch), 9);

            // A separation that is not a number of troqueles goes up to the next one; a floor goes to the closest.
            Assert.Equal(14.0, grid.Step(12.5));
            Assert.Equal(grid.Base + 110, grid.Nearest(111.2), 9);
        }

        [Fact]
        public void TheCabecerasReachTheHighestLarguero()
        {
            var rack = Example();
            var height = MezzanineRules.AutomaticHeight(rack, MezzanineTestKit.Grid(rack));
            Assert.Equal(340, height);

            // Levels over the last floor, in a type that some front uses, make them taller.
            var taller = MezzanineEditing.AddLevel(MezzanineEditing.AddLevel(rack, "m1", 3), "m1", 3);
            Assert.True(MezzanineRules.AutomaticHeight(taller, MezzanineTestKit.Grid(rack)) > height);
            var unused = MezzanineEditing.AddType(rack, taller.Types[0]).Rack;
            Assert.Equal(height, MezzanineRules.AutomaticHeight(unused, MezzanineTestKit.Grid(rack)));
        }

        [Fact]
        public void LevelsThatDoNotFitAndShortCabecerasAreErrors()
        {
            var rack = Example();
            var tight = MezzanineEditing.AddLevel(MezzanineEditing.AddLevel(MezzanineEditing.AddLevel(rack, "m1", 0), "m1", 0), "m1", 0);
            Assert.Contains("«Módulo 1»: los niveles no caben debajo del Piso 1", Assert.Single(MezzanineRules.ErrorsOf(tight, MezzanineTestKit.Catalog)));

            var low = MezzanineEditing.WithFrame(rack, "c1", frame => frame with { AutoHeight = false, Height = 300 });
            Assert.Contains("«Cabecera 340» mide 300 in", Assert.Single(MezzanineRules.ErrorsOf(low, MezzanineTestKit.Catalog)));
            Assert.Empty(MezzanineRules.ErrorsOf(MezzanineEditing.WithFrame(rack, "c2", frame => frame with { AutoHeight = false, Height = 300 }), MezzanineTestKit.Catalog)); // nobody uses it

            var upside = MezzanineEditing.WithFloor(rack, 1, floor => floor with { Height = 100 });
            Assert.Contains("El Piso 2 no está más arriba que el Piso 1", Assert.Single(MezzanineRules.ErrorsOf(upside, MezzanineTestKit.Catalog))); // said once, not again as levels that do not fit

            Assert.Contains("Al pasillo entre A y B le falta su ancho", Assert.Single(MezzanineRules.ErrorsOf(MezzanineEditing.WithAisle(rack, 2, aisle => aisle with { Width = 0 }), MezzanineTestKit.Catalog)));
        }

        [Fact]
        public void AFixedCabeceraOnlyNeedsWhatItsOwnPostsCarry()
        {
            // Three levels over the last floor in the fronts of «Módulo 2» (C, D and E): the cabeceras of A and B, of «Módulo 1», do not carry them.
            var rack = MezzanineEditing.AddLevel(MezzanineEditing.AddLevel(MezzanineEditing.AddLevel(Example(), "m2", 3), "m2", 3), "m2", 3);
            rack = MezzanineTestKit.Line(MezzanineTestKit.Line(rack, 1, line => line with { FrameId = "c2" }), 2, line => line with { FrameId = "c2" });
            var fixedHeight = MezzanineEditing.WithFrame(rack, "c2", frame => frame with { AutoHeight = false, Height = 340 });
            var grid = MezzanineTestKit.Grid(rack);
            Assert.Equal(340, MezzanineRules.LeastHeight(fixedHeight, grid, fixedHeight.Frames[1]));
            Assert.True(MezzanineRules.LeastHeight(fixedHeight, grid, fixedHeight.Frames[0]) > 340);
            Assert.Equal(MezzanineRules.AutomaticHeight(fixedHeight, grid), MezzanineRules.LeastHeight(fixedHeight, grid, fixedHeight.Frames[0]));
            Assert.Empty(MezzanineRules.ErrorsOf(fixedHeight, MezzanineTestKit.Catalog));

            var third = MezzanineTestKit.Line(fixedHeight, 3, line => line with { OtherPosts = new[] { 1 }, OtherFrameId = "c2" });
            Assert.Contains("«Cabecera reforzada» mide 340 in y los largueros que lleva piden", Assert.Single(MezzanineRules.ErrorsOf(third, MezzanineTestKit.Catalog)));
        }

        [Fact]
        public void ParrillasThatDoNotFitAreSaid()
        {
            Assert.Empty(MezzanineRules.NoticesOf(Example()));
            var rack = MezzanineEditing.WithCellLength(Example(), new[] { 2, 4 }, 60); // cell 5 is the passage, with no levels
            Assert.StartsWith("En la celda 3 no caben 2 parrillas de 42 in por nivel", Assert.Single(MezzanineRules.NoticesOf(rack)));
            Assert.StartsWith("En la celda 1 a 4, 6 a 9, 11 a 12 no cabe la parrilla de 100 in", Assert.Single(MezzanineRules.NoticesOf(Example() with { Grating = new MezzanineGrating(100, 1) })));
            Assert.Empty(MezzanineRules.NoticesOf(rack with { Types = rack.Types.Select(type => type with
            {
                Sections = type.Sections.Select(section => (IReadOnlyList<MezzanineLevel>)section.Select(level => level with { Surface = MezzanineSurface.Sheet }).ToArray()).ToArray(),
            }).ToArray() }));
        }

        // ------------------------------------------------------------------ the railing

        [Fact]
        public void ThePostsWithNoFloorInFrontRiseAsRailing()
        {
            var rack = Example();

            // At an end the whole cabecera rises; in the middle of a line between two aisles with floor, none.
            Assert.True(MezzanineRules.HasRailing(rack, 1, 0, Up));
            Assert.True(MezzanineRules.HasRailing(rack, 1, 0, Down));
            Assert.False(MezzanineRules.HasRailing(rack, 1, 5, Up));

            // The last line has no floor after it: the post of that face rises, all along.
            Assert.True(MezzanineRules.HasRailing(rack, 5, 6, Down));
            Assert.False(MezzanineRules.HasRailing(rack, 5, 6, Up));

            // Where the end gives to another structure, nothing rises there, unless it carries the separators that close an aisle beside it.
            var open = MezzanineTestKit.Line(rack, 1, line => line with { RailLeft = false });
            Assert.True(MezzanineRules.HasRailing(open, 1, 0, Up));
            Assert.False(MezzanineRules.HasRailing(MezzanineTestKit.PostsOnly(open), 1, 0, Up));
            Assert.False(MezzanineRules.HasRailing(MezzanineTestKit.Ends(open, 1, MezzanineEnd.Other, MezzanineEnd.Railing), 1, 0, Up));
            Assert.False(MezzanineRules.HasRailing(rack with { Railing = rack.Railing with { Kind = MezzanineRailingKind.Posts, Rise = 0 } }, 5, 6, Down));
        }

        [Fact]
        public void NothingRisesWhereNobodyWalks()
        {
            // Cell 1 of A with no floor at the last height: neither in its aisles nor inside it.
            var rack = Aisle(Aisle(Example(), 1, 0, 2, false), 2, 0, 2, false);
            Assert.True(MezzanineRules.HasRailing(rack, 1, 0, Up)); // inside the rack someone still walks
            var (own, id) = MezzanineEditing.WithOwnType(rack, new[] { (1, 0) });
            own = MezzanineEditing.WithType(own, id, type => type with { Inside = type.Inside.Select(_ => MezzanineInside.No).ToArray() });
            Assert.False(MezzanineRules.HasRailing(own, 1, 0, Up));
            Assert.False(MezzanineRules.HasRailing(own, 1, 0, Down));
            Assert.True(MezzanineRules.HasRailing(rack, 1, 12, Up)); // the other end goes on
        }

        [Fact]
        public void BetweenTwoRacksBackToBackNothingRises()
        {
            var rack = MezzanineEditing.WithAisle(Example(), 2, aisle => aisle with { Use = MezzanineAisleUse.Separator, Width = 8 });
            Assert.False(MezzanineRules.HasRailing(rack, 1, 6, Down));
            Assert.False(MezzanineRules.HasRailing(rack, 2, 6, Up));

            // Where the other rack has nothing inside at the last floor, the floor ends there.
            var (own, id) = MezzanineEditing.WithOwnType(rack, new[] { (2, 6), (2, 5) });
            own = MezzanineEditing.WithType(own, id, type => type with { Inside = type.Inside.Select(_ => MezzanineInside.No).ToArray() });
            Assert.True(MezzanineRules.HasRailing(own, 1, 6, Down));
        }

        // ------------------------------------------------------------------ what is saved is whole

        [Fact]
        public void EveryPartThatDoesNotMatchIsFound()
        {
            var rack = Example();
            void Broken(MezzanineRack broken) => Assert.False(MezzanineRules.IsWhole(broken));
            Broken(null);
            Broken(rack with { CellLengths = new double?[0] });
            Broken(rack with { CellLengths = new double?[11] });
            Broken(rack with { Lines = Array.Empty<MezzanineLine>() });
            Broken(rack with { Floors = Array.Empty<MezzanineFloor>() });
            Broken(rack with { BeamLength = double.NaN });
            Broken(rack with { Depth = 0 });
            Broken(rack with { Types = rack.Types.Take(1).ToArray() });
            Broken(rack with { Types = rack.Types.Append(rack.Types[0]).ToArray() });
            Broken(rack with { Types = rack.Types.Select(type => type with { Inside = type.Inside.Take(2).ToArray() }).ToArray() });
            Broken(rack with { Frames = rack.Frames.Skip(1).ToArray() });
            Broken(rack with { Posts = Array.Empty<MezzanineFrame>() });
            Broken(rack with { Aisles = rack.Aisles.Skip(1).ToArray() });
            Broken(rack with { Accesses = new[] { rack.Accesses[0] with { To = 4 } } });
            Broken(rack with { Accesses = new[] { rack.Accesses[0] with { At = 6 } } });
            Broken(rack with { Overrides = new[] { new MezzanineBeamOverride(99, 0, 0, Up, MezzanineBeam.Step) } });
            Broken(rack with { Grating = null });
            Broken(MezzanineTestKit.Line(rack, 1, line => line with { Id = 1 }));
            Broken(MezzanineTestKit.Line(rack, 1, line => line with { Id = int.MaxValue }));
            Broken(rack with { LastLineId = int.MaxValue });
            foreach (var spoil in new Action<RackFrameConfiguration>[] { one => one.Height = 0, one => one.Depth = double.NaN, one => one.LeftPost = null, one => one.RightPost.PostCatalogId = " " })
            {
                var recipe = MezzanineFrames.Build(rack.Frames[0], 300, 40, 3, MezzanineTestKit.Catalog);
                Assert.True(MezzanineRules.IsWhole(MezzanineEditing.WithFrame(rack, "c1", frame => frame with { Recipe = recipe })));
                spoil(recipe);
                Broken(MezzanineEditing.WithFrame(rack, "c1", frame => frame with { Recipe = recipe }));
            }

            Broken(MezzanineTestKit.Line(rack, 0, line => line with { Cells = line.Cells.Select(_ => "m1").ToArray() }));
            Assert.Equal("Ninguna línea tiene frentes.", Assert.Single(MezzanineRules.ErrorsOf(
                rack with { Lines = rack.Lines.Select(line => line with { Cells = new string[12] }).ToArray() }, MezzanineTestKit.Catalog)));
        }

        [Fact]
        public void CellsAreSaidAsRanges() => Assert.Equal("1 a 4, 9", MezzanineRules.CellsText(new[] { 0, 1, 2, 3, 8 }));
    }
}
