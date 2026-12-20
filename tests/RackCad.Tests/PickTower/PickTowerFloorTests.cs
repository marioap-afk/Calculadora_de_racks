using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.Larguero;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 (Lote 11, ADR-0082): the floors of the aisles. A larguero at every post of the two lines of the front, hung at the nearest hole of the post,
    /// the one that goes on its troquel; joists and a cover between them and a railing at the two ends. The BOM counts what the views draw.
    /// </summary>
    public class PickTowerFloorTests
    {
        private const string Round = "LARGUERO_ESCALON_TROQUEL_REDONDO";
        private const string Escalon = "LARGUERO_ESCALON_CAL14_3_REMACHES";
        private const string Angle = "LARGUERO_ESCALON_CON_ANGULO_3_REMACHES";

        private static PickTowerRack Example(FrameConstruction construction = FrameConstruction.StructuralBolted) =>
            PickTowerEditing.WithConstruction(PickTowerExample.Create(), construction);

        private static PickTowerPlans Plans(PickTowerRack rack) => new PickTowerPlans(rack, PickTowerTestKit.Catalog);

        private static PickTowerRack With(PickTowerRack rack, Func<PickTowerFloors, PickTowerFloors> change) => PickTowerEditing.WithFloors(rack, change);

        private static PickTowerView View(PickTowerPlans plans, PickTowerViewKind kind, int number) => PickTowerViews.Build(plans, new PickTowerViewKey(kind, number));

        // ------------------------------------------------------------------ what there is and where

        [Theory]
        [InlineData(FrameConstruction.StructuralBolted, RackTroquel.Redondo, Round, Round, 0.875, 4.0, 6.8125)]
        [InlineData(FrameConstruction.Formed, RackTroquel.GotaDeAgua, Escalon, Angle, 0.6053, 2.0, 4.9375)]
        public void EveryPostOfTheAisleHasALargueroAtTheNearestHole(FrameConstruction construction, RackTroquel troquel, string edge, string inner, double hole, double pitch, double rise)
        {
            var plans = Plans(Example(construction));
            var floors = plans.Floors;
            Assert.Empty(plans.Issues);
            Assert.Equal((troquel, edge, inner), (floors.Troquel, floors.Edge.Id, floors.Inner.Id));

            // Two aisles and three levels: six floors, each one from side A to side B with a larguero at each post.
            Assert.Equal(new[] { (7, 1), (7, 2), (7, 3), (21, 1), (21, 2), (21, 3) }, floors.Stretches.Select(one => (one.Front, one.Level)).OrderBy(one => one));
            var posts = plans.Layout.PostsOf(6).ToList();
            foreach (var stretch in floors.Stretches)
            {
                var beams = floors.Beams.Where(beam => beam.Front == stretch.Front && beam.Level == stretch.Level && !beam.IsRail).ToList();
                Assert.Equal(posts.Select(post => post.Position), beams.Select(beam => beam.Position));
                Assert.Equal(posts.Select(post => post.IsRight), beams.Select(beam => beam.IsRight));
                Assert.Equal((0.0, plans.Layout.TotalDepth), (stretch.From, stretch.To));
                Assert.Equal((edge, edge), (beams[0].BeamId, beams[^1].BeamId));
                Assert.Equal((false, true), (beams[0].IsRight, beams[^1].IsRight)); // the ends look to the floor
                Assert.All(beams.Skip(1).SkipLast(1), beam => Assert.Equal(inner, beam.BeamId));
                Assert.All(beams, beam => Assert.Equal((stretch.Elevation, 4.0), (beam.Elevation, beam.Peralte)));

                // In a hole, counted from the floor, and the nearest one to the elevation of the beds.
                var holes = (stretch.Elevation - hole) / pitch;
                Assert.Equal(Math.Round(holes), holes, 6);
                Assert.InRange(Math.Abs(stretch.Elevation - plans.Layout.ElevationOf(stretch.Level)), 0, pitch / 2 + 1e-9);
                Assert.Equal(stretch.Elevation + rise, stretch.Under, 6);
                Assert.Equal(stretch.Under + 1.5, stretch.Walked, 6);
            }
        }

        [Fact]
        public void ALargueroGoesFromOneLineToTheOther()
        {
            // As the one of the Selectivo: from the hole of one post to the hole of the other, less where its profile begins.
            var plans = Plans(PickTowerEditing.WithWidth(Example(), new[] { 21 }, PickTowerExample.Create().FrontWidth + 48));
            double LengthAt(int front) => plans.Floors.Beams.Where(beam => beam.Front == front).Select(beam => beam.Length).Distinct().Single();
            Assert.Equal(plans.Lines[21] - plans.Lines[20] - 2 * (1.25 + 0.997), LengthAt(21), 6);
            Assert.Equal(48, LengthAt(21) - LengthAt(7), 6);
        }

        [Fact]
        public void TheRailingIsAtTheTwoEndsAndItsTopIsWhereItWasAsked()
        {
            var plans = Plans(Example());
            foreach (var stretch in plans.Floors.Stretches)
            {
                var rails = plans.Floors.Beams.Where(beam => beam.IsRail && beam.Front == stretch.Front && beam.Level == stretch.Level).ToList();
                Assert.Equal(new[] { stretch.From, stretch.To }, rails.Select(rail => rail.Position).Distinct());
                var atA = rails.Where(rail => rail.Position == 0).Select(rail => rail.Elevation).ToList();
                Assert.Equal(3, atA.Count);
                Assert.Equal(atA, rails.Where(rail => rail.Position > 0).Select(rail => rail.Elevation));
                Assert.All(rails, rail => Assert.Equal((Round, 3.0), (rail.BeamId, rail.Peralte)));
                Assert.InRange(atA[2] + 6.8125, stretch.Walked + 48 - 2, stretch.Walked + 48 + 2); // half a pitch
                Assert.True(atA[0] >= stretch.Walked + 1.0625);
                Assert.All(atA, elevation => Assert.Equal(0, Math.IEEERemainder(elevation - 0.875, 4), 6));
            }

            // None, one, and more than fit between the floor and the top: a hole takes one rail.
            int Rails(int count) => Plans(With(Example(), floors => floors with { Rails = count })).Floors.Beams.Count(beam => beam.IsRail && beam.Front == 7 && beam.Level == 1 && beam.Position == 0);
            Assert.Equal((0, 1, 2), (Rails(0), Rails(1), Rails(2)));
            var most = Rails(20);
            Assert.InRange(most, 9, 12);
            Assert.Equal(most, Rails(PickTowerRules.MaxFloorPieces));
        }

        [Fact]
        public void AFloorEndsWhereAPostDoesNotReachIt()
        {
            // The second header of side A of the first line of the first aisle is cut at 200: at the third level there is no floor there, nor over the
            // separators beside it.
            var plans = Plans(PickTowerEditing.WithHeaderHeight(Example(), new[] { new PickTowerHeaderKey(6, PickTowerHeaderZone.A, 2) }, 200));
            var third = plans.Floors.Stretches.Where(one => one.Front == 7 && one.Level == 3).ToList();
            Assert.Equal(2, third.Count);
            Assert.Equal((0.0, plans.Layout.Modules[0].End), (third[0].From, third[0].To));
            Assert.Equal((plans.Layout.Modules[4].Start, plans.Layout.TotalDepth), (third[1].From, third[1].To));
            Assert.Single(plans.Floors.Stretches, one => one.Front == 7 && one.Level == 1);
            Assert.Single(plans.Floors.Stretches, one => one.Front == 21 && one.Level == 3);
            // Each end has its railing, and the larguero without an angle.
            Assert.Equal(4, plans.Floors.Beams.Where(beam => beam.IsRail && beam.Front == 7 && beam.Level == 3).Select(beam => beam.Position).Distinct().Count());

            // Under the header over the tunnel there is no post: a floor lower than its beam is at the two sides of it.
            var low = Plans(PickTowerEditing.WithFloorElevation(Example(), 1, 90));
            var first = low.Floors.Stretches.Where(one => one.Front == 7 && one.Level == 1).ToList();
            Assert.Equal(2, first.Count);
            Assert.Equal((0.0, low.Layout.TotalDepth), (first[0].From, first[1].To));
            Assert.True(first[1].From - first[0].To >= Example().TunnelWidth - 1e-6);

            // A larguero needs its two posts. Over a tunnel across that ends in the aisle, the posts of one of its lines do not come down and those of the
            // other one do: there is no floor there either.
            var ends = Plans(PickTowerEditing.WithFloorElevation(Example() with { CrossTunnels = new[] { new PickTowerCrossTunnel(PickTowerSide.A, 6, 7) } }, 1, 90));
            Assert.Equal((true, false), (ends.Layout.PostsOf(6).First().Span.IsRaised, ends.Layout.PostsOf(7).First().Span.IsRaised));
            var rest = Assert.Single(ends.Floors.Stretches, one => one.Front == 7 && one.Level == 1);
            Assert.Equal((first[1].From, ends.Layout.TotalDepth), (rest.From, rest.To));
        }

        [Fact]
        public void AFloorLowerThanTheTunnelsStaysOutOfTheOneAcross()
        {
            // A tunnel across of one front has no post in the air: its two lines go down to the ground, and the floor would cross it.
            PickTowerPlans At(double elevation, params PickTowerCrossTunnel[] tunnels) => Plans(PickTowerEditing.WithFloorElevation(Example() with { CrossTunnels = tunnels }, 1, elevation));
            var b = new PickTowerCrossTunnel(PickTowerSide.B, 7, 7);
            static PickTowerFloorStretch[] First(PickTowerPlans plans, int front) => plans.Floors.Stretches.Where(one => one.Front == front && one.Level == 1).ToArray();
            var low = At(60, b);
            var end = low.Layout.Modules.Last(module => module.Zone == PickTowerZone.SideA).End;
            Assert.Equal(new[] { (0.0, end) }, First(low, 7).Select(one => (one.From, one.To)));
            Assert.DoesNotContain(low.Floors.Beams, beam => beam.Front == 7 && beam.Level == 1 && beam.Position > end + 1e-6);
            Assert.Equal(2, First(low, 21).Length); // the other aisle has no tunnel across
            Assert.Empty(low.Issues);

            // Over its free height the floor goes from face to face.
            Assert.Equal((0.0, low.Layout.TotalDepth), (Assert.Single(First(At(110, b), 7)).From, First(At(110, b), 7)[0].To));

            // What counts is the larguero, not the number written: hung under the free height, one of 4 in ends over it and one of 6 in would be in the way.
            var clear = Example().TunnelClear;
            PickTowerPlans Of(double peralte) => Plans(With(PickTowerEditing.WithFloorElevation(Example() with { CrossTunnels = new[] { b } }, 1, clear), floors => floors with { BeamPeralte = peralte }));
            Assert.True(First(Of(4), 7)[0].Elevation < clear);
            Assert.True(First(Of(4), 7)[0].Under - 4 > clear && First(Of(6), 7)[0].Under - 6 < clear);
            Assert.Equal((2, 1), (First(Of(4), 7).Length, First(Of(6), 7).Length));
            Assert.Equal(end, First(Of(6), 7)[0].To);

            // With one on each side nothing is left of it, and it is not for want of a header. Two that are not drawn are not one over the other.
            const string Inside = "el piso del pasillo queda dentro de un túnel, y no se dibuja. Súbelo, o quítaselo en «Matriz».";
            var both = new[] { b, b with { Side = PickTowerSide.A } };
            Assert.Equal("Frente 7, nivel 1: " + Inside, Assert.Single(At(60, both).Issues).Text);
            var pair = Plans(PickTowerEditing.WithFloorAt(PickTowerEditing.WithFloorElevation(PickTowerEditing.WithFloorElevation(Example() with { CrossTunnels = both }, 1, 60), 2, 64),
                new[] { new PickTowerFloorCell(21, 2) }, has: false));
            Assert.Equal(new[] { "Frente 7, nivel 1: " + Inside, "Frente 7, nivel 2: " + Inside }, pair.Issues.Select(issue => issue.Text));
        }

        [Fact]
        public void TwoFloorsDoNotShareAPlace()
        {
            PickTowerRack At(double first, double second) => PickTowerEditing.WithFloorElevation(PickTowerEditing.WithFloorElevation(Example(FrameConstruction.Formed), 1, first), 2, second);

            // Written apart, they go to the same hole.
            var same = Plans(At(110, 111));
            Assert.Equal((PickTowerIssueSeverity.Error, "Frentes 7 y 21, nivel 2: el piso del pasillo se encima con el del nivel 1. Súbelo, o quítale el piso a uno de los dos."),
                (Assert.Single(same.Issues).Severity, same.Issues[0].Text));

            // The railing of the one below ends under the larguero of the one over it.
            var close = Plans(At(110, 140));
            Assert.Equal("Frentes 7 y 21, nivel 1: el barandal del pasillo llega al piso del nivel 2: se dibujan solo los travesaños que caben. Baja su altura, o separa los dos pisos.",
                Assert.Single(close.Issues).Text);
            var above = close.Floors.Stretches.First(one => one.Level == 2);
            var rails = close.Floors.Beams.Where(beam => beam.IsRail && beam.Level == 1).ToList();
            Assert.NotEmpty(rails);
            Assert.All(rails, rail => Assert.True(rail.Elevation + 4.9375 <= above.Under - 4 + 1e-6));
            Assert.Equal(2 * 2 * 3, close.Floors.Beams.Count(beam => beam.IsRail && beam.Level == 2)); // the one above keeps its three
            Assert.Empty(Plans(At(110, 189)).Issues);
        }

        [Fact]
        public void TwoLarguerosThatRiseAnotherHeightAreSaidAndTheCoverGoesOverBoth()
        {
            var plans = Plans(With(Example(FrameConstruction.Formed), floors => floors with { EdgeBeamId = "LARGUERO_TUBO_1_9_3_REMACHES" }));
            Assert.Contains(plans.Issues, issue => !issue.IsError && issue.Text == "Piso de los pasillos: el larguero de en medio queda 1.75\" más arriba que el de las orillas, y la cubierta no se apoya en los dos. "
                + "Elige dos que queden a la misma altura, o «Automático».");
            Assert.All(plans.Floors.Stretches, one => Assert.Equal(4.9375, one.Under - one.Elevation, 6));
        }

        [Fact]
        public void ThePlanOfALevelHasThePostsItsFloorHangsFrom()
        {
            // The floor of level 2 is under its beds, and the headers between the two aisles only go up to it.
            var rack = PickTowerEditing.WithFloorElevation(PickTowerEditing.WithUse(Example(), new[] { 6 }, PickTowerFrontUse.Aisle), 2, 150);
            var layout = PickTowerLayout.Of(rack);
            rack = PickTowerEditing.WithFloorAt(PickTowerEditing.WithHeaderHeight(rack, layout.Modules.Where(module => module.IsHeader).Select(module => layout.KeyOf(6, module).Value), 190),
                new[] { new PickTowerFloorCell(6, 3), new PickTowerFloorCell(7, 3) }, has: false);
            rack = PickTowerEditing.WithLevel(rack, 2, 195);
            var plans = Plans(rack);
            var all = plans.PlanOf(2).Flatten().Instances;
            int PostsAt(int line) => all.Count(piece => piece.Role == HeaderBlockRole.Post && Math.Abs(piece.Insertion.Y - plans.Lines[line]) < 3);
            Assert.Contains(plans.Floors.Beams, beam => beam.Front == 7 && beam.Level == 2);
            Assert.Equal(PostsAt(5), PostsAt(6));
            Assert.NotEqual(0, PostsAt(6));
        }

        [Fact]
        public void WithNoCoverSomeoneWalksOnTheLargueros()
        {
            Assert.All(Plans(Example()).Floors.Stretches, one => Assert.Equal(1.5, one.Walked - one.Under, 6));
            Assert.All(Plans(With(Example(), floors => floors with { Deck = PickTowerDeck.None })).Floors.Stretches, one => Assert.Equal(one.Under, one.Walked));
        }

        [Fact]
        public void WhatThePostsDoNotReachIsSaid()
        {
            var low = Plans(Example() with { Height = 300, IsHeightCalculated = false });
            var said = Assert.Single(low.Issues);
            Assert.Equal((PickTowerIssueSeverity.Warning, (int?)3), (said.Severity, said.Level));
            Assert.Matches("^Frentes 7 y 21, nivel 3: el barandal del pasillo necesita cabeceras de [0-9.]+\" y llegan a 300\": se dibujan solo los travesaños que caben\\. Súbelas en «Avanzado»\\.$", said.Text);
            Assert.All(low.Floors.Beams, beam => Assert.True(beam.Elevation + 6.8125 <= 300 + 1e-6));

            // With the headers beside the aisles taller, as «Avanzado» writes them, it fits again.
            var aisles = new[] { 6, 7, 20, 21 }.SelectMany(line => low.Layout.Modules.Where(module => module.IsHeader).Select(module => low.Layout.KeyOf(line, module).Value));
            Assert.Empty(Plans(PickTowerEditing.WithHeaderHeight(low.Rack, aisles, 372)).Issues);

            // A floor no post reaches is not drawn, and it says so.
            var over = Plans(PickTowerEditing.WithFloorElevation(Example(), 3, 330));
            Assert.Equal("Frentes 7 y 21, nivel 3: ningún poste llega al piso del pasillo, y no se dibuja. Sube las cabeceras de sus líneas en «Avanzado», o quítale el piso en «Matriz».",
                Assert.Single(over.Issues).Text);
            Assert.DoesNotContain(over.Floors.Stretches, one => one.Level == 3);
        }

        // ------------------------------------------------------------------ which larguero

        [Fact]
        public void AChosenLargueroIsNeverChangedForAnother()
        {
            // One of three rivets on a post of round troquel: nothing is drawn nor counted, and it says why.
            var rack = With(Example(), floors => floors with { EdgeBeamId = Escalon });
            var plans = Plans(rack);
            var text = Assert.Single(plans.Issues, issue => issue.IsError).Text;
            Assert.Equal("Piso de los pasillos: el larguero «" + PickTowerTestKit.Catalog.BeamProfiles.First(beam => beam.Id == Escalon).Label
                         + "» no va en troquel redondo, que es el del poste. Elige otro, o «Automático».", text);
            Assert.Equal(text, Assert.Throws<RackOutputBlockedException>(() => View(plans, PickTowerViewKind.Section, 1)).Message);
            Assert.Equal(text, Assert.Throws<RackOutputBlockedException>(() => PickTowerBom.Build(rack, PickTowerTestKit.Catalog)).Message);
            Assert.Equal("Piso de los pasillos: el larguero «NO_ESTA» no está en el catálogo. Elige otro, o «Automático».",
                Plans(With(Example(), floors => floors with { InnerBeamId = "NO_ESTA" })).Issues.Single().Text);

            // The page takes it away when the post changes by hand; one that goes stays, and with the floors off nothing is asked of it.
            Assert.Null(PickTowerPosts.WithBeamsThatGo(rack, PickTowerTestKit.Catalog).Floors.EdgeBeamId);
            var kept = With(Example(), floors => floors with { EdgeBeamId = Round });
            Assert.Same(kept, PickTowerPosts.WithBeamsThatGo(kept, PickTowerTestKit.Catalog));
            Assert.Empty(Plans(With(rack, floors => floors with { IsOn = false })).Issues);
        }

        [Fact]
        public void ALargueroIsMadeWithTheNearestPeralteItHas()
        {
            var plans = Plans(With(Example(), floors => floors with { BeamPeralte = 8 }));
            Assert.All(plans.Floors.Beams.Where(beam => !beam.IsRail), beam => Assert.Equal(6.0, beam.Peralte));
            Assert.Equal("Piso de los pasillos: el larguero «" + plans.Floors.Edge.Label + "» no se hace con peralte 8\": va con 6\".", Assert.Single(plans.Issues).Text);
        }

        // ------------------------------------------------------------------ the views and the BOM

        [Theory]
        [InlineData(FrameConstruction.StructuralBolted)]
        [InlineData(FrameConstruction.Formed)]
        public void TheViewsDrawThemAtTheirPosts(FrameConstruction construction)
        {
            var plans = Plans(Example(construction));
            var off = Plans(With(Example(construction), floors => floors with { IsOn = false }));
            var floors = plans.Floors;
            var ofAisle = floors.Beams.Where(beam => beam.Front == 7).ToList();

            // What a view has with the floors and did not have without them: a larguero of the beds may be the same piece.
            static (string, double, double, bool) Place(HeaderBlockInstance piece) => (piece.PieceId, Math.Round(piece.Insertion.X, 6), Math.Round(piece.Insertion.Y, 6), piece.MirroredX);
            List<HeaderBlockInstance> Added(PickTowerViewKind kind, int number)
            {
                var without = View(off, kind, number).Plan.Flatten().Instances.Select(Place).ToHashSet();
                return View(plans, kind, number).Plan.Flatten().Instances.Where(piece => piece.Role == HeaderBlockRole.Beam && !without.Contains(Place(piece))).ToList();
            }

            // The cut: one at each post, the right ones mirrored, with the peralte only; nothing in the cut of a front with beds.
            var cut = Added(PickTowerViewKind.Section, 7);
            Assert.Equal(ofAisle.Select(beam => (beam.BeamId, Math.Round(beam.Position, 6), Math.Round(beam.Elevation, 6), beam.IsRight)).OrderBy(one => one), cut.Select(Place).OrderBy(one => one));
            Assert.All(cut, piece => Assert.Equal(new[] { "PERALTE" }, piece.DynamicParameters.Keys));
            Assert.Empty(Added(PickTowerViewKind.Section, 1));

            // Each face: two aisles, three levels, a larguero and three rails, as long as the aisle.
            foreach (var side in new[] { 0, 1 })
            {
                var face = Added(PickTowerViewKind.Face, side);
                Assert.Equal(2 * 3 * 4, face.Count);
                Assert.All(face, piece => Assert.Equal((false, Math.Round(ofAisle[0].Length, 6)), (piece.MirroredX, Math.Round(piece.DynamicParameters["LONGITUD"], 6))));
            }

            // The plan of its level: the largueros and not the rails over them; the floor of the building has none.
            foreach (var level in new[] { 1, 2, 3 }) Assert.Equal(2 * plans.Layout.PostsOf(6).Count(), Added(PickTowerViewKind.LevelPlan, level + 1).Count);
            Assert.Empty(Added(PickTowerViewKind.LevelPlan, 1));

            // The cover and the joists have no block: boxes, and a line for each joist seen from above.
            int Lines(PickTowerViewKind kind, int number, PickTowerLineKind what) => View(plans, kind, number).Lines.Count(line => line.Kind == what);
            Assert.Equal((12, 12), (Lines(PickTowerViewKind.Section, 7, PickTowerLineKind.Deck), Lines(PickTowerViewKind.Section, 7, PickTowerLineKind.Joist)));
            Assert.Equal((8, 6), (Lines(PickTowerViewKind.LevelPlan, 2, PickTowerLineKind.Deck), Lines(PickTowerViewKind.LevelPlan, 2, PickTowerLineKind.Joist)));
            Assert.Equal((24, 0), (Lines(PickTowerViewKind.Face, 0, PickTowerLineKind.Deck), Lines(PickTowerViewKind.Face, 0, PickTowerLineKind.Joist)));
            Assert.Empty(View(plans, PickTowerViewKind.Section, 1).Lines);

            // The cut of the aisle says where it is walked on; the one of a front with beds says what it said.
            string[] Texts(PickTowerPlans of, int front) => View(of, PickTowerViewKind.Section, front).Plan.Flatten().Instances.Select(piece => piece.Text).Where(text => !string.IsNullOrEmpty(text)).ToArray();
            Assert.Contains(Texts(plans, 7), text => text.StartsWith("Nivel 1, piso ", StringComparison.Ordinal));
            Assert.DoesNotContain(Texts(off, 7), text => text.Contains("piso ", StringComparison.Ordinal));
            Assert.Equal(Texts(off, 1), Texts(plans, 1));
        }

        [Fact]
        public void TheBomCountsTheLarguerosTheJoistsAndTheSquareMeters()
        {
            var plans = Plans(Example());
            var bom = PickTowerBom.Build(plans);
            var before = PickTowerBom.Build(With(Example(), floors => floors with { IsOn = false }), PickTowerTestKit.Catalog);
            static string Line(BomComponent one) => one.Category + "|" + one.Description + "|" + one.Length + "|" + one.Quantity;
            var was = before.Components.Select(Line).ToList();
            var added = bom.Components.Where(one => !was.Contains(Line(one))).ToList();
            Assert.Equal(before.Components.Count + added.Count, bom.Components.Count); // and nothing else changed

            var posts = plans.Layout.PostsOf(6).ToList();
            var beams = added.Where(one => one.Category == LargueroBomBuilder.Larguero).ToList();
            Assert.Equal(new[] { 2 * 3 * posts.Count, 2 * 3 * 2 * 3 }.OrderBy(count => count), beams.Select(one => one.Quantity).OrderBy(count => count)); // the largueros, and the rails of 3 in

            var joists = added.Where(one => one.ProfileId == PickTowerFloorPlan.JoistId).ToList();
            Assert.Equal(2 * 3 * 3 * (posts.Count - 1), joists.Sum(one => one.Quantity)); // two aisles, three levels, three joists between each two posts
            Assert.Equal(posts.Zip(posts.Skip(1), (from, to) => Math.Round(to.Position - from.Position, 4)).Distinct().OrderBy(length => length), joists.Select(one => one.Length).OrderBy(length => length));

            var area = 2 * plans.Layout.TotalDepth * (plans.Lines[7] - plans.Lines[6] - 2.5) * 0.00064516;
            Assert.Equal(new[] { 1, 2, 3 }.Select(level => ("CUBIERTA_PISO_" + level, "Cubierta del Piso " + level + ", Rejilla (m²)", (int)Math.Round(area))),
                added.Where(one => one.ProfileId.StartsWith("CUBIERTA", StringComparison.Ordinal)).Select(one => (one.ProfileId, one.Description, one.Quantity)));
            Assert.Equal(added.Count, beams.Count + joists.Count + 3);
            Assert.Equal(3 * area, plans.FloorArea, 6);
            Assert.Equal(0.0, Plans(With(Example(), _ => PickTowerFloors.Off)).FloorArea);

            // The table of the drawing has them too, and with nothing over the largueros only they are left.
            var rows = PickTowerBom.StructureRows(plans);
            Assert.Equal(added.Count, rows.Count(row => row[0] == LargueroBomBuilder.Larguero || row[0] == PickTowerFloorPlan.Floor)
                                      - PickTowerBom.StructureRows(Plans(With(Example(), floors => floors with { IsOn = false }))).Count(row => row[0] == LargueroBomBuilder.Larguero));
            var bare = PickTowerBom.Build(With(Example(), floors => floors with { Joists = 0, Deck = PickTowerDeck.None, Rails = 0 }), PickTowerTestKit.Catalog);
            Assert.Equal(before.Components.Count + 1, bare.Components.Count);
        }

        // ------------------------------------------------------------------ editing and reading it

        [Fact]
        public void EachLevelOfEachAisleTakesItsFloorAwayAndItsElevation()
        {
            var rack = PickTowerEditing.WithFloorAt(Example(), new[] { new PickTowerFloorCell(7, 2), new PickTowerFloorCell(7, 3) }, has: false);
            Assert.Equal(new[] { true, false, false, true, false, false },
                new[] { (7, 1), (7, 2), (7, 3), (21, 2), (21, 0), (1, 1) }.Select(at => rack.HasFloorAt(at.Item1, at.Item2)));
            Assert.Equal(4, Plans(rack).Floors.Stretches.Count);
            Assert.Equal(new[] { new PickTowerFloorCell(7, 3) }, PickTowerEditing.WithFloorAt(rack, new[] { new PickTowerFloorCell(7, 2) }, has: true).Floors.Without);

            // Two aisles with the same floors have the same cut; one without some of them is another.
            Assert.Contains(PickTowerViews.CutsOf(Example()), fronts => fronts.SequenceEqual(new[] { 7, 21 }));
            Assert.DoesNotContain(PickTowerViews.CutsOf(rack), fronts => fronts.SequenceEqual(new[] { 7, 21 }));

            // Its elevation, and back to the one of the beds.
            var own = PickTowerEditing.WithFloorElevation(rack, 2, 195);
            Assert.Equal(new double?[] { null, 195 }, own.Floors.Elevations);
            Assert.Equal(196.875, Plans(own).Floors.Stretches.First(one => one.Level == 2).Elevation, 6);
            Assert.Empty(PickTowerEditing.WithFloorElevation(own, 2, null).Floors.Elevations);

            // A level taken away takes its own; the ones over it go down with theirs. A new one has its floor.
            var less = PickTowerEditing.WithLevelRemoved(own, 1);
            Assert.Equal(new double?[] { 195 }, less.Floors.Elevations);
            Assert.Equal(new[] { new PickTowerFloorCell(7, 1), new PickTowerFloorCell(7, 2) }, less.Floors.Without);
            Assert.True(PickTowerEditing.WithLevelAdded(Example()).HasFloorAt(7, 4));
        }

        [Fact]
        public void WhatIsWrittenWrongIsSaidAndOnlyWhereThereIsAFloor()
        {
            static string[] Errors(PickTowerRack rack) => PickTowerRules.Check(rack).Where(issue => issue.IsError).Select(issue => issue.Text).ToArray();
            Assert.Empty(Errors(Example()));
            Assert.Single(Errors(PickTowerEditing.WithFloorElevation(Example(), 2, 100))); // under the floor of level 1
            Assert.Single(Errors(With(Example(), floors => floors with { RailHeight = 0 })));
            Assert.Single(Errors(With(Example(), floors => floors with { BeamPeralte = -1 })));
            Assert.Equal(2, Errors(With(Example(), floors => floors with { Joists = 21, Rails = -1 })).Length);
            Assert.Empty(Errors(With(Example(), floors => floors with { RailHeight = 0, Rails = 0 })));
            Assert.Empty(Errors(With(Example(), floors => floors with { BeamPeralte = -1, IsOn = false })));
        }

        [Theory] // the covers the owner named for a floor, and the ones the mezzanine has
        [InlineData(PickTowerDeck.None, "Sin cubierta")]
        [InlineData(PickTowerDeck.Chipboard, "Aglomerado 38 mm")]
        [InlineData(PickTowerDeck.Sheet, "Lámina antiderrapante")]
        [InlineData(PickTowerDeck.Grating, "Rejilla")]
        [InlineData(PickTowerDeck.Mdf, "MDF")]
        [InlineData(PickTowerDeck.Resindek, "Resindek")]
        [InlineData(PickTowerDeck.SteelDeck, "Losacero")]
        public void EachCoverIsSavedByItsNameAndCountedWithIt(PickTowerDeck deck, string name)
        {
            Assert.Equal(name, PickTowerFloorText.NameOf(deck));
            var rack = With(Example(), floors => floors with { Deck = deck });
            var json = PickTowerDesign.JsonOf(rack);
            Assert.Contains("\"Deck\":\"" + deck + "\"", json.Replace(" ", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
            Assert.Equal(deck, PickTowerDesign.Read(json).PickTower.Floors.Deck);
            Assert.Equal(deck == PickTowerDeck.None ? 0 : 3, PickTowerBom.Build(rack, PickTowerTestKit.Catalog).Components.Count(one => one.Description.Contains(", " + name + " (m²)", StringComparison.Ordinal)));
        }

        [Fact]
        public void ATowerSavedBeforeHasNoFloors()
        {
            // What a tower of Lote 10 does not say: no floors, no post and no heights of its own. It is drawn and counted as it was.
            var before = With(Example(), _ => PickTowerFloors.Off);
            var json = PickTowerDesign.JsonOf(before);
            foreach (var name in new[] { "Floors", "PostId", "HeaderHeights" }) Assert.DoesNotContain("\"" + name + "\"", json, StringComparison.Ordinal);
            var read = PickTowerDesign.Read(json).PickTower;
            Assert.Equal((PickTowerFloors.Off, (string)null, 0), (read.Floors, read.PostId, read.HeaderHeights.Count));
            Assert.Empty(Plans(read).Floors.Beams);
            Assert.Empty(View(Plans(read), PickTowerViewKind.Section, 7).Lines);
        }
    }
}
