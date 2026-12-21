using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.Larguero;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.PickTower;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 (Lote 11, ADR-0082): the floors of the aisles. A larguero at every post of the two lines of the front, hung at the nearest hole of the post,
    /// the one that goes on its troquel; a cover between them and a railing at the two ends. The BOM counts what the views draw. Lote 12: the
    /// entrepaños of the mezzanine hang between each two largueros, and the cover goes on them.
    /// </summary>
    public class PickTowerFloorTests
    {
        private const string Round = "LARGUERO_ESCALON_TROQUEL_REDONDO";
        private const string Escalon = "LARGUERO_ESCALON_CAL14_3_REMACHES";
        private const string Angle = "LARGUERO_ESCALON_CON_ANGULO_3_REMACHES";
        private const string RoundAngle = "LARGUERO_ESCALON_CON_ANGULO_TROQUEL_REDONDO";

        /// <summary>The sheet of the entrepaños, under the cover.</summary>
        private const double Sheet = 0.0747;

        private static PickTowerRack Example(FrameConstruction construction = FrameConstruction.StructuralBolted) =>
            PickTowerEditing.WithConstruction(PickTowerExample.Create(), construction);

        private static PickTowerPlans Plans(PickTowerRack rack, RackCatalog catalog = null) => new PickTowerPlans(rack, catalog ?? PickTowerTestKit.Catalog);

        // Without the larguero with an angle of round troquel, a tower of round troquel says where the entrepaños cannot go (below); the catalog has it since
        // Lote 13, and what the other tests look at is the rest.
        private static bool IsUnheld(PickTowerIssue issue) => issue.Text.Contains("no van entrepaños, porque", StringComparison.Ordinal);

        // What the notice says of the escalón of round troquel, which goes where the larguero with an angle is missing.
        private static string Instead(string label) => " (contados desde el lado A) no van entrepaños, porque el catálogo todavía no tiene el larguero escalón con ángulo de troquel redondo, y el «"
            + label + "», que va en su lugar, no tiene dónde apoyarlos de ese lado. Ahí la cubierta no tiene en qué apoyarse, y el BOM no los cuenta.";

        // «2-3, 4-5 y 6-7»: the posts of each field, counted from 1.
        private static string Pairs(IEnumerable<int> fields)
        {
            var all = fields.Select(i => (i + 1) + "-" + (i + 2)).ToList();
            return all.Count == 1 ? all[0] : string.Join(", ", all.SkipLast(1)) + " y " + all[^1];
        }

        // A copy of a file of the catalog with some of its rows changed.
        private static void Rewrite(string folder, string name, Func<string, string> change)
        {
            var path = Path.Combine(folder, name);
            File.WriteAllLines(path, File.ReadAllLines(path, Encoding.Latin1).Select(change), Encoding.Latin1);
        }

        // A row of connection-layout.csv with its point moved.
        private static string Moved(string row, double x = 0, double y = 0)
        {
            var cells = row.Split(',');
            cells[3] = (double.Parse(cells[3], CultureInfo.InvariantCulture) + x).ToString(CultureInfo.InvariantCulture);
            cells[6] = (double.Parse(cells[6], CultureInfo.InvariantCulture) + y).ToString(CultureInfo.InvariantCulture);
            return string.Join(",", cells);
        }

        private static List<PickTowerIssue> Others(PickTowerPlans plans) => plans.Issues.Where(issue => !IsUnheld(issue)).ToList();

        private static PickTowerRack With(PickTowerRack rack, Func<PickTowerFloors, PickTowerFloors> change) => PickTowerEditing.WithFloors(rack, change);

        private static PickTowerView View(PickTowerPlans plans, PickTowerViewKind kind, int number) => PickTowerViews.Build(plans, new PickTowerViewKey(kind, number));

        // ------------------------------------------------------------------ what there is and where

        [Theory]
        [InlineData(FrameConstruction.StructuralBolted, RackTroquel.Redondo, Round, RoundAngle, 0.875, 4.0, 6.8125, 1.584)]
        [InlineData(FrameConstruction.Formed, RackTroquel.GotaDeAgua, Escalon, Angle, 0.6053, 2.0, 4.9375, 3.0)]
        public void EveryPostOfTheAisleHasALargueroAtTheNearestHole(FrameConstruction construction, RackTroquel troquel, string edge, string inner, double hole, double pitch, double rise,
            double primary)
        {
            var plans = Plans(Example(construction));
            var floors = plans.Floors;
            Assert.Empty(Others(plans));
            Assert.Equal((troquel, edge, inner), (floors.Troquel, floors.Edge.Id, floors.Inner.Id));

            // Two aisles and three levels: six floors, each one from side A to side B with a larguero at each post.
            Assert.Equal(new[] { (7, 1), (7, 2), (7, 3), (21, 1), (21, 2), (21, 3) }, floors.Stretches.Select(one => (one.Front, one.Level)).OrderBy(one => one));
            var posts = plans.Layout.PostsOf(6).ToList();
            foreach (var stretch in floors.Stretches)
            {
                var beams = floors.Beams.Where(beam => beam.Front == stretch.Front && beam.Level == stretch.Level && !beam.IsRail).ToList();
                // Lote 15: a derived post is reinforced, and its largueros hang from its primary profile, which starts that far before its place.
                Assert.Equal(posts.Select(post => post.IsLoose ? post.Position - primary : post.Position), beams.Select(beam => beam.Position), new Tolerant());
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
                Assert.Equal(stretch.Elevation + rise + Sheet, stretch.Under, 6); // the cover is on the entrepaños
                Assert.Equal(stretch.Under + 1.5, stretch.Walked, 6);
            }
        }

        [Theory]
        [InlineData(FrameConstruction.StructuralBolted, true, 1.584)]
        [InlineData(FrameConstruction.StructuralBolted, false, 0.0)]
        [InlineData(FrameConstruction.Formed, true, 3.0)]
        [InlineData(FrameConstruction.Formed, false, 0.0)]
        public void ALargueroOfTheFloorHangsFromThePrimaryProfileOfAReinforcedDerivedPost(FrameConstruction construction, bool reinforced, double before)
        {
            // I-79 Lote 15: as the intermediate largueros of the Dinámico (I-72, decisions §38). The two channels of a structural post have nothing at the
            // place between them, and the one of a formed post that holds is the one with the base plate.
            var plans = Plans(Example(construction) with { DerivedPostReinforced = reinforced });
            Assert.Empty(Others(plans));
            var loose = plans.Layout.PostsOf(6).Where(post => post.IsLoose).Select(post => post.Position).ToList();
            var cut = plans.Cut(6).LooseInstances.ToList();
            var held = 0;
            foreach (var beam in plans.Floors.Beams.Where(beam => beam.Front == 7))
            {
                if (loose.FirstOrDefault(place => Math.Abs(beam.Position - place) < 4) is var place && place == 0) continue;
                Assert.Equal(place - before, beam.Position, 6);
                Assert.Contains(cut, piece => piece.Role == HeaderBlockRole.Post && !piece.MirroredX && Math.Abs(piece.ConnectionAnchor.X - beam.Position) < 1e-6);
                Assert.Contains(cut, piece => piece.Role == HeaderBlockRole.BasePlate && Math.Abs(piece.ConnectionAnchor.X - beam.Position) < 1e-6);
                held++;
            }

            Assert.Equal(3, held); // the post over the tunnel, at the three levels of the aisle
            Assert.Equal(reinforced ? 2 : 1, cut.Count(piece => piece.Role == HeaderBlockRole.Post && Math.Abs(piece.ConnectionAnchor.X - loose[0]) < 4));

            // The entrepaños go from it, and its line in the plan is where the larguero is.
            var panels = plans.Floors.Panels.Where(one => one.Front == 7 && one.Level == 1).ToList();
            Assert.Contains(panels, one => Math.Abs(one.From - (loose[0] - before)) < 1e-6);
            Assert.Contains(panels, one => Math.Abs(one.To - (loose[0] - before)) < 1e-6);
        }

        private sealed class Tolerant : IEqualityComparer<double>
        {
            public bool Equals(double x, double y) => Math.Abs(x - y) < 1e-6;

            public int GetHashCode(double obj) => 0;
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
            Assert.Empty(Others(low));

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
            Assert.Equal("Frente 7, nivel 1: " + Inside, Assert.Single(Others(At(60, both))).Text);
            var pair = Plans(PickTowerEditing.WithFloorAt(PickTowerEditing.WithFloorElevation(PickTowerEditing.WithFloorElevation(Example() with { CrossTunnels = both }, 1, 60), 2, 64),
                new[] { new PickTowerFloorCell(21, 2) }, has: false));
            Assert.Equal(new[] { "Frente 7, nivel 1: " + Inside, "Frente 7, nivel 2: " + Inside }, Others(pair).Select(issue => issue.Text));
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
            Assert.All(rails, rail => Assert.True(rail.Elevation + 4.9375 <= above.Under - Sheet - 4 + 1e-6)); // under the larguero, not under its entrepaños
            Assert.Equal(2 * 2 * 3, close.Floors.Beams.Count(beam => beam.IsRail && beam.Level == 2)); // the one above keeps its three
            Assert.Empty(Plans(At(110, 189)).Issues);
        }

        [Fact]
        public void TwoLarguerosThatRiseAnotherHeightAreSaidAndTheCoverGoesOverBoth()
        {
            var plans = Plans(With(Example(FrameConstruction.Formed), floors => floors with { EdgeBeamId = "LARGUERO_TUBO_1_9_3_REMACHES" }));
            Assert.Contains(plans.Issues, issue => !issue.IsError && issue.Text == "Piso de los pasillos: el larguero de en medio queda 1.75\" más arriba que el de las orillas, y la cubierta no se apoya en los dos. "
                + "Elige dos que queden a la misma altura, o «Automático».");
            Assert.All(plans.Floors.Stretches, one => Assert.Equal(4.9375 + Sheet, one.Under - one.Elevation, 6));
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
        public void WithNoCoverSomeoneWalksOnTheEntrepanosAndWithoutThemOnTheLargueros()
        {
            Assert.All(Plans(Example()).Floors.Stretches, one => Assert.Equal(1.5, one.Walked - one.Under, 6));
            Assert.All(Plans(With(Example(), floors => floors with { Deck = PickTowerDeck.None })).Floors.Stretches, one => Assert.Equal(one.Under, one.Walked));
            Assert.All(Plans(With(Example(), floors => floors with { Deck = PickTowerDeck.None, Joists = 0 })).Floors.Stretches,
                one => Assert.Equal((one.Elevation + 6.8125, one.Elevation + 6.8125), (Math.Round(one.Under, 6), Math.Round(one.Walked, 6))));
        }

        [Fact]
        public void WhatThePostsDoNotReachIsSaid()
        {
            var low = Plans(Example() with { Height = 300, IsHeightCalculated = false });
            var said = Assert.Single(Others(low));
            Assert.Equal((PickTowerIssueSeverity.Warning, (int?)3), (said.Severity, said.Level));
            Assert.Matches("^Frentes 7 y 21, nivel 3: el barandal del pasillo necesita cabeceras de [0-9.]+\" y llegan a 300\": se dibujan solo los travesaños que caben\\. Súbelas en «Avanzado»\\.$", said.Text);
            Assert.All(low.Floors.Beams, beam => Assert.True(beam.Elevation + 6.8125 <= 300 + 1e-6));

            // With the headers beside the aisles taller, as «Avanzado» writes them, it fits again.
            var aisles = new[] { 6, 7, 20, 21 }.SelectMany(line => low.Layout.Modules.Where(module => module.IsHeader).Select(module => low.Layout.KeyOf(line, module).Value));
            Assert.Empty(Others(Plans(PickTowerEditing.WithHeaderHeight(low.Rack, aisles, 372))));

            // A floor no post reaches is not drawn, and it says so.
            var over = Plans(PickTowerEditing.WithFloorElevation(Example(), 3, 330));
            Assert.Equal("Frentes 7 y 21, nivel 3: ningún poste llega al piso del pasillo, y no se dibuja. Sube las cabeceras de sus líneas en «Avanzado», o quítale el piso en «Matriz».",
                Assert.Single(Others(over)).Text);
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
            Assert.Equal(new[] { plans.Floors.Edge, plans.Floors.Inner }.Select(beam => "Piso de los pasillos: el larguero «" + beam.Label + "» no se hace con peralte 8\": va con 6\"."),
                Others(plans).Select(issue => issue.Text));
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

            // The cover has no block: a box in each view, and nothing else is a line.
            int Lines(PickTowerViewKind kind, int number) => View(plans, kind, number).Lines.Count(line => line.Kind == PickTowerLineKind.Deck);
            Assert.Equal((12, 8, 24), (Lines(PickTowerViewKind.Section, 7), Lines(PickTowerViewKind.LevelPlan, 2), Lines(PickTowerViewKind.Face, 0)));
            Assert.All(new[] { (PickTowerViewKind.Section, 7), (PickTowerViewKind.LevelPlan, 2), (PickTowerViewKind.Face, 0) },
                at => Assert.All(View(plans, at.Item1, at.Item2).Lines, line => Assert.Equal(PickTowerLineKind.Deck, line.Kind)));
            Assert.Empty(View(plans, PickTowerViewKind.Section, 1).Lines);

            // The entrepaños are blocks, as in the mezzanine: in the cut, one for each two largueros of the front, from one rest point to the other; in
            // the plan of its level and at the face of their larguero, one for each along the front.
            List<HeaderBlockInstance> Panels(PickTowerViewKind kind, int number) => View(plans, kind, number).Plan.Flatten().Instances.Where(piece => piece.Role == HeaderBlockRole.FloorPanel).ToList();
            var inCut = Panels(PickTowerViewKind.Section, 7);
            Assert.Equal(floors.Panels.Where(one => one.Front == 7).Select(one => (Math.Round(one.Start, 4), Math.Round(one.Top, 4), Math.Round(one.Length, 4))).OrderBy(one => one),
                inCut.Select(piece => (Math.Round(piece.Insertion.X, 4), Math.Round(piece.Insertion.Y, 4), piece.DynamicParameters[SelectiveRackDefaults.LengthParam])).OrderBy(one => one));
            Assert.All(inCut, piece => Assert.Equal(("ENTREPANO_DE_LAMINA_CALIBRE_14_LATERAL", false), (piece.BlockName, piece.MirroredX)));
            var inPlan = Panels(PickTowerViewKind.LevelPlan, 2);
            Assert.Equal(floors.Panels.Where(one => one.Level == 1).SelectMany(one => one.Along.Select(y => (Math.Round(one.PlanStart, 4), Math.Round(y, 4), Math.Round(one.PlanLength, 4)))).OrderBy(one => one),
                inPlan.Select(piece => (Math.Round(piece.Insertion.X, 4), Math.Round(piece.Insertion.Y, 4), piece.DynamicParameters[SelectiveRackDefaults.LengthParam])).OrderBy(one => one));
            Assert.Equal(floors.Panels.Where(one => one.From == 0).Sum(one => one.Along.Count), Panels(PickTowerViewKind.Face, 0).Count);
            Assert.Equal(floors.Panels.Where(one => Math.Abs(one.To - plans.Layout.TotalDepth) < 1e-6).Sum(one => one.Along.Count), Panels(PickTowerViewKind.Face, 1).Count);
            Assert.Equal(2 * 3 * 3, Panels(PickTowerViewKind.Face, 0).Count); // two aisles, three levels, three per front
            Assert.All(Panels(PickTowerViewKind.Face, 0), piece => Assert.Empty(piece.DynamicParameters));
            Assert.Empty(Panels(PickTowerViewKind.Section, 1));
            Assert.Empty(Panels(PickTowerViewKind.LevelPlan, 1));

            // The cut of the aisle says where it is walked on; the one of a front with beds says what it said.
            string[] Texts(PickTowerPlans of, int front) => View(of, PickTowerViewKind.Section, front).Plan.Flatten().Instances.Select(piece => piece.Text).Where(text => !string.IsNullOrEmpty(text)).ToArray();
            Assert.Contains(Texts(plans, 7), text => text.StartsWith("Nivel 1, piso ", StringComparison.Ordinal));
            Assert.DoesNotContain(Texts(off, 7), text => text.Contains("piso ", StringComparison.Ordinal));
            Assert.Equal(Texts(off, 1), Texts(plans, 1));
        }

        [Fact]
        public void TheBomCountsTheLarguerosTheEntrepanosAndTheSquareMeters()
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
            // The escalones of the two ends, the ones with an angle in between, and the rails of 3 in.
            Assert.Equal(new[] { 2 * 3 * 2, 2 * 3 * (posts.Count - 2), 2 * 3 * 2 * 3 }.OrderBy(count => count), beams.Select(one => one.Quantity).OrderBy(count => count));

            // Two aisles, three levels and three in each field between two posts.
            var panels = added.Where(one => one.ProfileId == MezzaninePanels.PanelId).ToList();
            Assert.Equal(2 * 3 * 3 * (posts.Count - 1), panels.Sum(one => one.Quantity));
            Assert.Equal(plans.Floors.Panels.Sum(one => one.Along.Count), panels.Sum(one => one.Quantity));
            Assert.Equal(plans.Floors.Panels.Select(one => Math.Round(one.Length, 2)).Distinct().OrderBy(length => length), panels.Select(one => one.Length).OrderBy(length => length));
            Assert.All(panels, one => Assert.Equal((PickTowerFloorPlan.Floor, PickTowerTestKit.Catalog.DescribeId(MezzaninePanels.PanelId)), (one.Category, one.Description)));

            var area = 2 * plans.Layout.TotalDepth * (plans.Lines[7] - plans.Lines[6] - 2.5) * 0.00064516;
            Assert.Equal(new[] { 1, 2, 3 }.Select(level => ("CUBIERTA_PISO_" + level, "Cubierta del Piso " + level + ", Rejilla (m²)", (int)Math.Round(area))),
                added.Where(one => one.ProfileId.StartsWith("CUBIERTA", StringComparison.Ordinal)).Select(one => (one.ProfileId, one.Description, one.Quantity)));
            Assert.Equal(added.Count, beams.Count + panels.Count + 3);
            Assert.Equal(3 * area, plans.FloorArea, 6);
            Assert.Equal(0.0, Plans(With(Example(), _ => PickTowerFloors.Off)).FloorArea);

            // The table of the drawing has them too, and with nothing over the largueros only they are left.
            var rows = PickTowerBom.StructureRows(plans);
            Assert.Equal(added.Count, rows.Count(row => row[0] == LargueroBomBuilder.Larguero || row[0] == PickTowerFloorPlan.Floor)
                                      - PickTowerBom.StructureRows(Plans(With(Example(), floors => floors with { IsOn = false }))).Count(row => row[0] == LargueroBomBuilder.Larguero));
            var bare = PickTowerBom.Build(With(Example(), floors => floors with { Joists = 0, Deck = PickTowerDeck.None, Rails = 0 }), PickTowerTestKit.Catalog);
            Assert.Equal(before.Components.Count + 2, bare.Components.Count); // the escalones of the ends and the ones with an angle
        }

        // ------------------------------------------------------------------ the entrepaños (Lote 12)

        // Inward from the post, the rest point of the angle and the one of the escalón, in the section and in the plan, and where the entrepaño is on top.
        [Theory]
        [InlineData(FrameConstruction.Formed, 0.0313, -0.125, 1.4688, 1.625, 4.9375, 3.0)] // of 3 rivets
        [InlineData(FrameConstruction.StructuralBolted, -0.053, -0.0375, 1.553, 1.5375, 6.8125, 1.584)] // of round troquel, as the blocks of the Owner have them (Lote 13)
        public void TheEntrepanosHangFromTheRestPointsOfTheTwoLarguerosOfEachField(FrameConstruction construction, double angleCut, double anglePlan, double stepCut, double stepPlan, double rise,
            double primary)
        {
            // An escalón at each end and one with an angle at each post in between. Its escalón looks to side B, mirrored on the right post of a header:
            // within a header the two escalones look at each other, over a separator the two angles, and from a loose post between two separators its escalón
            // and the angle of the next one.
            var plans = Plans(Example(construction));
            Assert.Empty(plans.Issues);
            var posts = plans.Layout.PostsOf(6).ToList();
            Assert.Equal(6, plans.Floors.Stretches.Count);
            foreach (var stretch in plans.Floors.Stretches)
            {
                var middle = (plans.Lines[stretch.Front - 1] + plans.Lines[stretch.Front]) / 2;
                var room = plans.Floors.Beams.First(beam => beam.Front == stretch.Front && !beam.IsRail).Length - MezzaninePanels.DefaultWidth;
                var panels = plans.Floors.Panels.Where(one => one.Front == stretch.Front && one.Level == stretch.Level).ToList();
                // Lote 15: the larguero of a reinforced derived post is on its primary profile.
                double At(PickTowerPost post) => Math.Round(post.IsLoose ? post.Position - primary : post.Position, 6);
                Assert.Equal(posts.Zip(posts.Skip(1), (from, to) => (At(from), At(to))), panels.Select(one => (Math.Round(one.From, 6), Math.Round(one.To, 6))));
                for (var i = 0; i < panels.Count; i++)
                {
                    var (from, to, one) = (posts[i], posts[i + 1], panels[i]);
                    (double Cut, double Plan) Inside(bool angle) => angle ? (angleCut, anglePlan) : (stepCut, stepPlan); // APOYO_ANGULO or APOYO_ESCALON, inward
                    var (start, end) = (Inside(from.IsRight), Inside(!to.IsRight));
                    Assert.Equal((Math.Round(one.From + start.Cut, 4), Math.Round(one.To - end.Cut - one.From - start.Cut, 4)), (Math.Round(one.Start, 4), Math.Round(one.Length, 4)));
                    Assert.Equal((Math.Round(one.From + start.Plan, 4), Math.Round(one.To - end.Plan - one.From - start.Plan, 4)), (Math.Round(one.PlanStart, 4), Math.Round(one.PlanLength, 4)));
                    Assert.Equal((stretch.Elevation, stretch.Elevation + rise), (one.Elevation, Math.Round(one.Top, 6)));

                    // Shared out in the length of the larguero less the width of one; the ones of the two sides of an angle a quarter apart, so they do not meet.
                    var place = i % 2 == 0 ? 0.25 : 0.75;
                    Assert.Equal(Enumerable.Range(0, 3).Select(j => Math.Round(middle - room / 2 + room * (j + place) / 3, 6)), one.Along.Select(y => Math.Round(y, 6)));
                }

                Assert.Equal(stretch.Elevation + rise + Sheet + 1.5, stretch.Walked, 6);
            }
        }

        // The catalog of the repository without the larguero with an angle of round troquel: as it was until the Owner added it (Lote 13), and as the catalog
        // of a computer that does not have it is.
        private static RackCatalog WithoutTheRoundAngle() => PickTowerTestKit.Load(folder =>
        {
            foreach (var name in new[] { "secciones.csv", "blocks.csv", "connection-layout.csv" })
            {
                var path = Path.Combine(folder, name);
                File.WriteAllLines(path, File.ReadAllLines(path, Encoding.Latin1)
                    .Where(row => !row.StartsWith(RoundAngle + ",", StringComparison.Ordinal) && !row.Contains("," + RoundAngle + ",", StringComparison.Ordinal)), Encoding.Latin1);
            }
        });

        [Fact]
        public void OnRoundTroquelTheyGoOnlyWithinAHeaderUntilTheCatalogHasItsLargueroWithAnAngle()
        {
            // The escalón of round troquel has a rest point toward one side only: they go between the two posts of a header, and over a separator they have none.
            var plans = Plans(Example(), WithoutTheRoundAngle());
            var posts = plans.Layout.PostsOf(6).ToList();
            var separators = Enumerable.Range(0, posts.Count - 1).Where(i => posts[i].IsRight || !posts[i + 1].IsRight).ToList();
            Assert.True(separators.Count > 1);
            var said = Assert.Single(plans.Issues);
            Assert.Equal((PickTowerIssueSeverity.Warning, (int?)null), (said.Severity, said.Level));
            Assert.Equal("Piso de los pasillos: entre los postes " + Pairs(separators) + Instead(plans.Floors.Inner.Label), said.Text);
            Assert.Equal(2 * 3 * posts.Count(post => post.IsRight), plans.Floors.Panels.Count);
            Assert.All(plans.Floors.Panels, one => Assert.Contains(posts, post => post.Position == one.From && !post.IsRight));
            View(plans, PickTowerViewKind.Section, 7); // a warning: the tower is still drawn

            // With it, as the Owner added it, they go in every field, its angle over the separators, and nothing is said.
            var added = Plans(Example());
            Assert.Empty(added.Issues);
            Assert.Equal((Round, RoundAngle), (added.Floors.Edge.Id, added.Floors.Inner.Id));
            Assert.Equal(2 * 3 * (posts.Count - 1), added.Floors.Panels.Count);
            var over = added.Floors.Panels.First(one => posts.Any(post => post.Position == one.From && post.IsRight));
            Assert.Equal((Math.Round(over.From - 0.053, 4), Math.Round(over.From - 0.0375, 4)), (Math.Round(over.Start, 4), Math.Round(over.PlanStart, 4)));
            Assert.Equal(over.Elevation + 6.8125, over.Top, 6);
        }

        [Fact]
        public void TooManyAreSaidAndStillDrawn()
        {
            // Twenty in a front of 48 in: they do not fit side by side, and the ones of the two sides of an angle meet.
            var plans = Plans(With(Example(FrameConstruction.Formed), floors => floors with { Joists = PickTowerRules.MaxFloorPieces }));
            Assert.Equal(new[] { "los entrepaños de los dos lados de un larguero con ángulo se enciman. Pon menos por frente.", "no caben tantos entrepaños por frente, y se enciman unos con otros. Pon menos." }
                    .SelectMany(text => new[] { 1, 2, 3 }.Select(level => "Frentes 7 y 21, nivel " + level + ": " + text)),
                plans.Issues.Select(issue => issue.Text));
            Assert.All(plans.Issues, issue => Assert.False(issue.IsError));
            Assert.All(plans.Floors.Panels, one => Assert.Equal(PickTowerRules.MaxFloorPieces, one.Along.Count));
            Assert.Contains(View(plans, PickTowerViewKind.Section, 7).Plan.Flatten().Instances, piece => piece.Role == HeaderBlockRole.FloorPanel);

            // Eight fit side by side, but the ones of the two sides of an angle meet.
            Assert.Equal(new[] { 1, 2, 3 }.Select(level => "Frentes 7 y 21, nivel " + level + ": los entrepaños de los dos lados de un larguero con ángulo se enciman. Pon menos por frente."),
                Plans(With(Example(FrameConstruction.Formed), floors => floors with { Joists = 8 })).Issues.Select(issue => issue.Text));

            // Five fit, and with the quarter apart the two sides clear each other.
            Assert.Empty(Plans(With(Example(FrameConstruction.Formed), floors => floors with { Joists = 5 })).Issues);
        }

        [Fact]
        public void WhereTheyCannotGoIsSaidOnceOrForEachLevelWhenTheLevelsAreNotAlike()
        {
            // A header of the first line of the first aisle cut lower: at its third level that aisle has other fields, and each level says its own.
            var plans = Plans(PickTowerEditing.WithHeaderHeight(Example(), new[] { new PickTowerHeaderKey(6, PickTowerHeaderZone.A, 2) }, 200), WithoutTheRoundAngle());
            var posts = plans.Layout.PostsOf(6).ToList();
            IEnumerable<int> Unheld(int front, int level) => plans.Floors.Stretches.Where(one => one.Front == front && one.Level == level).SelectMany(one => Enumerable.Range(0, posts.Count - 1)
                .Where(i => posts[i].Position >= one.From - 1e-6 && posts[i + 1].Position <= one.To + 1e-6 && (posts[i].IsRight || !posts[i + 1].IsRight)));
            var instead = Instead(plans.Floors.Inner.Label);
            Assert.Equal(new[]
            {
                "Frentes 7 y 21, nivel 1: entre los postes " + Pairs(Unheld(7, 1)) + instead,
                "Frentes 7 y 21, nivel 2: entre los postes " + Pairs(Unheld(7, 2)) + instead,
                "Frente 7, nivel 3: entre los postes " + Pairs(Unheld(7, 3)) + instead,
                "Frente 21, nivel 3: entre los postes " + Pairs(Unheld(21, 3)) + instead,
            }, plans.Issues.Where(IsUnheld).Select(issue => issue.Text));
            Assert.NotEqual(Pairs(Unheld(7, 3)), Pairs(Unheld(21, 3)));
            Assert.All(plans.Issues.Where(IsUnheld), issue => Assert.Equal((PickTowerIssueSeverity.Warning, false), (issue.Severity, issue.Level == null)));

            // The same escalón chosen by hand in between is not one that stands for another: the notice names it only.
            var chosen = Plans(With(Example(), floors => floors with { InnerBeamId = Round }));
            Assert.Equal("Piso de los pasillos: entre los postes " + Pairs(Enumerable.Range(0, posts.Count - 1).Where(i => posts[i].IsRight || !posts[i + 1].IsRight))
                + " (contados desde el lado A) no van entrepaños, porque el larguero «" + chosen.Floors.Inner.Label + "» no tiene dónde apoyarlos de ese lado. Ahí la cubierta no tiene en qué apoyarse, y el BOM no los cuenta.",
                Assert.Single(chosen.Issues.Where(IsUnheld)).Text);
        }

        [Fact]
        public void FromAFaceTheyAreOnTheLargueroOfThatFace()
        {
            // A larguero with an angle whose profile starts half an inch higher: in the cut an entrepaño goes over the higher of its two largueros; seen
            // from a face, on the larguero of that face, as in the mezzanine.
            var catalog = PickTowerTestKit.Load(folder => Rewrite(folder, "connection-layout.csv", row => row.StartsWith(Angle + ",INICIO_PERFIL,", StringComparison.Ordinal) ? Moved(row, y: 0.5) : row));
            var plans = Plans(Example(FrameConstruction.Formed), catalog);
            var depth = plans.Layout.TotalDepth;
            var (first, last) = (plans.Floors.Panels.First(one => one.From == 0), plans.Floors.Panels.First(one => Math.Abs(one.To - depth) < 1e-6));
            Assert.Equal((first.Elevation + 5.4375, first.Elevation + 4.9375, first.Elevation + 5.4375), (first.Top, first.TopAtFrom, first.TopAtTo));
            Assert.Equal((last.Elevation + 5.4375, last.Elevation + 5.4375, last.Elevation + 4.9375), (last.Top, last.TopAtFrom, last.TopAtTo));
            List<double> Heights(int face) => View(plans, PickTowerViewKind.Face, face).Plan.Flatten().Instances.Where(piece => piece.Role == HeaderBlockRole.FloorPanel)
                .Select(piece => Math.Round(piece.ConnectionAnchor.Y, 6)).Distinct().OrderBy(y => y).ToList();
            Assert.Equal(plans.Floors.Panels.Where(one => one.From == 0).Select(one => Math.Round(one.TopAtFrom, 6)).Distinct().OrderBy(y => y), Heights(0));
            Assert.Equal(plans.Floors.Panels.Where(one => Math.Abs(one.To - depth) < 1e-6).Select(one => Math.Round(one.TopAtTo, 6)).Distinct().OrderBy(y => y), Heights(1));
        }

        [Fact]
        public void TheirBlockGoesBackByItsOriginAndTheyShareOutTheShorterLarguero()
        {
            // The origin of the entrepaño away from its insertion, a wider one and a larguero with an angle one inch shorter: each block goes back by its
            // origin, and they share out the length of the shorter of the two largueros less the width of one.
            var catalog = PickTowerTestKit.Load(folder =>
            {
                Rewrite(folder, "connection-layout.csv", row => row.StartsWith(MezzaninePanels.PanelId + "," + MezzaninePanels.OriginPoint + ",", StringComparison.Ordinal) ? Moved(row, 0.5, 0.25)
                    : row.StartsWith(Angle + ",INICIO_PERFIL,FRONTAL,", StringComparison.Ordinal) ? Moved(row, x: 0.5) : row);
                Rewrite(folder, "secciones.csv", row =>
                {
                    if (!row.StartsWith("ENTREPANO," + MezzaninePanels.PanelId + ",", StringComparison.Ordinal)) return row;
                    var cells = row.Split(',');
                    cells[7] = "4";
                    return string.Join(",", cells);
                });
            });
            Assert.Equal(4.0, MezzaninePanels.WidthOf(catalog));
            var plans = Plans(Example(FrameConstruction.Formed), catalog);
            var length = plans.Floors.Beams.Where(beam => !beam.IsRail).Min(beam => beam.Length);
            Assert.Equal(plans.Floors.Beams.First(beam => beam.BeamId == Escalon).Length - 1, length, 6);
            foreach (var stretch in plans.Floors.Stretches)
            {
                var middle = (plans.Lines[stretch.Front - 1] + plans.Lines[stretch.Front]) / 2;
                var panels = plans.Floors.Panels.Where(one => one.Front == stretch.Front && one.Level == stretch.Level).ToList();
                for (var i = 0; i < panels.Count; i++)
                {
                    var place = i % 2 == 0 ? 0.25 : 0.75; // every field has a larguero with an angle at one end at least
                    Assert.Equal(Enumerable.Range(0, 3).Select(j => Math.Round(middle - (length - 4) / 2 + (length - 4) * (j + place) / 3, 6)), panels[i].Along.Select(y => Math.Round(y, 6)));
                }
            }

            foreach (var (kind, number) in new[] { (PickTowerViewKind.Section, 7), (PickTowerViewKind.LevelPlan, 2), (PickTowerViewKind.Face, 0) })
            {
                var pieces = View(plans, kind, number).Plan.Flatten().Instances.Where(piece => piece.Role == HeaderBlockRole.FloorPanel).ToList();
                Assert.NotEmpty(pieces);
                Assert.All(pieces, piece => Assert.Equal((Math.Round(piece.ConnectionAnchor.X - 0.5, 6), Math.Round(piece.ConnectionAnchor.Y - 0.25, 6)),
                    (Math.Round(piece.Insertion.X, 6), Math.Round(piece.Insertion.Y, 6))));
            }

            var cut = View(plans, PickTowerViewKind.Section, 7).Plan.Flatten().Instances.Where(piece => piece.Role == HeaderBlockRole.FloorPanel);
            Assert.Equal(plans.Floors.Panels.Where(one => one.Front == 7).Select(one => (Math.Round(one.Start, 4), Math.Round(one.Top, 4))).OrderBy(one => one),
                cut.Select(piece => (Math.Round(piece.ConnectionAnchor.X, 4), Math.Round(piece.ConnectionAnchor.Y, 4))).OrderBy(one => one));
        }

        [Fact]
        public void InThePlanTheyStartWhereTheTroquelOfThePostIs()
        {
            // The troquel of the post 0.3 in inside its plan block: the largueros of the plan go there, mirrored on a right post, and the entrepaños with
            // them; the cut does not change.
            var before = Plans(Example(FrameConstruction.Formed));
            var post = before.Floors.PostId;
            var moved = PickTowerTestKit.Load(folder => Rewrite(folder, "connection-layout.csv", row => row.StartsWith(post + ",TROQUEL_LARGUERO,PLANTA,", StringComparison.Ordinal) ? Moved(row, x: 0.3) : row));
            var after = Plans(Example(FrameConstruction.Formed), moved);
            var posts = before.Layout.PostsOf(6).ToList();
            double Toward(double at) => posts.Single(one => Math.Abs(one.Position - at) < 4).IsRight ? -0.3 : 0.3; // a reinforced derived post holds it 3 in before
            Assert.Equal(before.Floors.Panels.Count, after.Floors.Panels.Count);
            foreach (var (was, now) in before.Floors.Panels.Zip(after.Floors.Panels))
            {
                Assert.Equal(was.PlanStart + Toward(was.From), now.PlanStart, 6);
                Assert.Equal(was.PlanStart + was.PlanLength + Toward(was.To), now.PlanStart + now.PlanLength, 6);
                Assert.Equal((was.Start, was.Length), (now.Start, now.Length));
            }
        }

        [Fact]
        public void WithoutTheirPieceTheFloorIsDrawnAndCountedWithoutThem()
        {
            // None asked: no entrepaño, the cover is on the largueros and the BOM has none.
            var none = Plans(With(Example(FrameConstruction.Formed), floors => floors with { Joists = 0 }));
            Assert.Empty(none.Issues);
            Assert.Empty(none.Floors.Panels);
            Assert.All(none.Floors.Stretches, one => Assert.Equal(one.Elevation + 4.9375, one.Under, 6));
            Assert.DoesNotContain(PickTowerBom.Build(none).Components, one => one.ProfileId == MezzaninePanels.PanelId);
            Assert.DoesNotContain(View(none, PickTowerViewKind.Section, 7).Plan.Flatten().Instances, piece => piece.Role == HeaderBlockRole.FloorPanel);

            // A catalog without it says so once, as the mezzanine does, and goes on.
            var catalog = PickTowerTestKit.Load(folder =>
            {
                foreach (var name in new[] { "secciones.csv", "blocks.csv", "connection-layout.csv" })
                {
                    var path = Path.Combine(folder, name);
                    File.WriteAllLines(path, File.ReadAllLines(path, Encoding.Latin1).Where(row => !row.Contains(MezzaninePanels.PanelId, StringComparison.Ordinal)), Encoding.Latin1);
                }
            });
            var without = Plans(Example(FrameConstruction.Formed), catalog);
            Assert.Equal((PickTowerIssueSeverity.Warning, "Piso de los pasillos: el catálogo no tiene el entrepaño del piso («ENTREPANO_DE_LAMINA_CALIBRE_14», rol ENTREPANO): los pisos se dibujan y se cuentan sin él."),
                (Assert.Single(without.Issues).Severity, without.Issues[0].Text));
            Assert.Empty(without.Floors.Panels);
            Assert.All(without.Floors.Stretches, one => Assert.Equal(one.Elevation + 4.9375, one.Under, 6));
            Assert.Empty(Plans(With(Example(FrameConstruction.Formed), floors => floors with { Joists = 0 }), catalog).Issues);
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
