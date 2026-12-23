using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RackCad.Application.Bom;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.PushBack;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 (Lote 7, ADR-0076): the views and the BOM of a tower, made of the blocks RackCad already has, with the catalog of the repository. What
    /// stands on a tunnel beam is raised and cut, each bed goes from its face to its post, a view is drawn once per group of equal fronts, and the
    /// BOM counts the pieces the views draw.
    /// </summary>
    public class PickTowerViewsTests
    {
        private static PickTowerRack Example() => PickTowerExample.Create();

        private static PickTowerPlans Plans(PickTowerRack rack) => new PickTowerPlans(rack, PickTowerTestKit.Catalog);

        private static PickTowerViewKey Cut(int front) => new PickTowerViewKey(PickTowerViewKind.Section, front);

        private static PickTowerViewKey Face(int side) => new PickTowerViewKey(PickTowerViewKind.Face, side);

        private static PickTowerViewKey Plan(int level) => new PickTowerViewKey(PickTowerViewKind.LevelPlan, level + 1);

        private static IReadOnlyList<HeaderBlockInstance> Pieces(PickTowerPlans plans, PickTowerViewKey key) => PickTowerViews.Build(plans, key).Plan.Flatten().Instances;

        private static double Width(HeaderBlockInstance piece) => piece.DynamicParameters.Where(pair => pair.Key.Equals("LONGITUD", StringComparison.OrdinalIgnoreCase)).Select(pair => pair.Value).FirstOrDefault();

        // ------------------------------------------------------------------ which views there are

        [Fact]
        public void ATowerHasOneCutPerGroupOfEqualFronts()
        {
            // With pallets on the floor, without them, the aisles, and the fronts of the tunnels across with and without pallets on side A.
            var cuts = PickTowerViews.CutsOf(Example());
            Assert.Equal(new[] { 1, 2, 7, 9, 10 }, cuts.Select(fronts => fronts[0]).ToArray());
            Assert.Equal(new[] { 7, 21 }, cuts[2]);
            Assert.Equal(34, cuts.Sum(fronts => fronts.Count));

            // Another width, or what a cell in a tunnel has written, does not change a cut; another number of pallets does; a blank front has none.
            Assert.Equal(cuts, PickTowerViews.CutsOf(PickTowerEditing.WithWidth(Example(), new[] { 4 }, 96)));
            Assert.Equal(6, PickTowerViews.CutsOf(PickTowerEditing.WithPallets(Example(), new[] { new PickTowerCellKey(4, 1, PickTowerSide.A) }, 8)).Count);
            Assert.Equal(33, PickTowerViews.CutsOf(PickTowerEditing.WithUse(Example(), new[] { 4 }, PickTowerFrontUse.Blank)).Sum(fronts => fronts.Count));

            Assert.Equal(13, PickTowerViews.KeysOf(Example()).Count);
            Assert.Equal(new[] { Face(0), Face(1) }, PickTowerViews.KeysOf(Example(), PickTowerViewSet.Faces));
            Assert.Empty(PickTowerViews.KeysOf(Example(), PickTowerViewSet.None));
            Assert.Equal(new[] { true, false, false, true, false },
                new[] { Cut(34), Cut(35), Cut(0), Plan(3), Plan(4) }.Select(key => PickTowerViews.Has(Example(), key)).ToArray());
            Assert.False(PickTowerViews.Has(PickTowerEditing.WithUse(Example(), new[] { 4 }, PickTowerFrontUse.Blank), Cut(4)));
            Assert.Throws<ArgumentOutOfRangeException>(() => PickTowerViews.Build(Plans(Example()), Cut(35)));
        }

        [Theory]
        [InlineData(FrameConstruction.StructuralBolted)]
        [InlineData(FrameConstruction.Formed)]
        public void EveryViewIsMadeOfBlocksAndStaysInsideItsBox(FrameConstruction construction)
        {
            foreach (var rack in new[] { Example() with { Construction = construction }, PickTowerTestKit.FullOf(construction) with { DrawPallets = true } })
            {
                var plans = Plans(rack);
                var views = PickTowerViews.KeysOf(rack).Select(key => PickTowerViews.Build(plans, key)).ToList();
                foreach (var view in views)
                {
                    var pieces = view.Plan.Flatten().Instances;
                    Assert.NotEmpty(pieces);
                    // A block of the library for each piece, or a text or a dimension: the tower has no block of its own.
                    Assert.All(pieces, piece => Assert.True(piece.Role is HeaderBlockRole.Annotation or HeaderBlockRole.Dimension || !string.IsNullOrWhiteSpace(piece.BlockName), view.Caption));
                    Assert.DoesNotContain(pieces, piece => piece.BlockName != null && piece.BlockName.StartsWith("PICKING", StringComparison.OrdinalIgnoreCase));
                    Assert.All(pieces, piece => Assert.True(piece.Insertion.X >= view.MinX && piece.Insertion.X <= view.MaxX && piece.Insertion.Y >= view.MinY && piece.Insertion.Y <= view.MaxY,
                        view.Caption + " " + piece.Role + " " + piece.Insertion.X + "," + piece.Insertion.Y));
                    // Two nested definitions of one view never share a name with different pieces by accident: each has its pieces and its places.
                    Assert.All(view.Plan.Headers, group => Assert.True(group.Instances.Count > 0 && group.Placements.Count > 0));
                }

                Assert.Equal(views.Count, views.Select(view => view.BlockSuffix).Distinct().Count());

                // Laid out from left to right with ten feet between two, the first one at the point.
                var placed = PickTowerViews.Arrange(views);
                Assert.Equal(0, placed[0].OffsetX);
                for (var i = 1; i < placed.Count; i++)
                    Assert.Equal(120, placed[i].OffsetX + placed[i].View.MinX - placed[i - 1].OffsetX - placed[i - 1].View.MaxX, 6);
            }
        }

        // ------------------------------------------------------------------ the cut

        [Fact]
        public void TheCutHasTheHeadersOnTheFloorAndTheOnesOnTheTunnelBeamOverIt()
        {
            var rack = Example();
            var plans = Plans(rack);

            // A plain front: six headers on the floor and two on the beam, at 107.6" and with the 216.4" that are left.
            var plain = plans.Cut(0);
            var floor = plain.Headers.Where(group => !group.Name.EndsWith("VIGA", StringComparison.Ordinal)).SelectMany(group => group.Placements).ToList();
            var over = plain.Headers.Where(group => group.Name.EndsWith("VIGA", StringComparison.Ordinal)).SelectMany(group => group.Placements).ToList();
            Assert.Equal((6, 2), (floor.Count, over.Count));
            Assert.All(floor, placement => Assert.Equal(0, placement.InsertionY));
            Assert.All(over, placement => Assert.Equal(107.6, placement.InsertionY, 6));

            double[] Posts(HeaderRunPlan plan) => plan.Flatten().Instances.Where(piece => piece.Role == HeaderBlockRole.Post).Select(piece => Math.Round(Width(piece), 1)).Distinct().OrderBy(v => v).ToArray();
            Assert.Equal(new[] { 216.4, 324.0 }, Posts(plain));

            // Inside a tunnel across of side B its three headers are raised too; the line at its end is not.
            var across = plans.Cut(10);
            Assert.Equal((3, 5), (across.Headers.Where(group => !group.Name.EndsWith("VIGA", StringComparison.Ordinal)).Sum(group => group.Placements.Count),
                across.Headers.Where(group => group.Name.EndsWith("VIGA", StringComparison.Ordinal)).Sum(group => group.Placements.Count)));

            // Each on the beam of its own tunnel.
            Assert.Equal(new[] { 104.6, 104.6, 104.6, 107.6, 107.6 }, across.Headers.Where(group => group.Name.EndsWith("VIGA", StringComparison.Ordinal))
                .SelectMany(group => group.Placements).Select(placement => Math.Round(placement.InsertionY, 6)).OrderBy(y => y).ToArray());

            // Nothing stands under the free height between the two sides.
            var layout = plans.Layout;
            Assert.DoesNotContain(Pieces(plans, Cut(1)).Where(PickTowerPlans.IsFramePiece), piece =>
                piece.Insertion.X > layout.Modules[5].Start + 1 && piece.Insertion.X < layout.Modules[10].End - 1 && piece.Insertion.Y < rack.TunnelClear);
        }

        [Theory]
        [InlineData(109)]
        [InlineData(100)]
        [InlineData(88)]
        public void NoPostOverATunnelStandsHigherThanTheBeamsItHolds(double first)
        {
            // What the Owner saw: the posts over a tunnel across floated over the beams of the first level.
            var rack = Example() with { Levels = new[] { first, 189, 269 } };
            var plans = Plans(rack);
            var held = 0;
            for (var front = 1; front <= rack.Fronts.Count; front++)
                for (var level = 1; level < rack.LevelCount; level++)
                    foreach (var key in plans.BedsAt(front, level))
                        foreach (var beam in plans.BedOf(key).Lateral.Where(piece => piece.Role == HeaderBlockRole.Beam))
                        {
                            var module = plans.Layout.Modules.OrderBy(m => Math.Min(Math.Abs(m.Start - beam.Insertion.X), Math.Abs(m.End - beam.Insertion.X))).First(m => m.IsHeader);
                            var stands = plans.Layout.BaseOf(module.Zone, rack.TunnelAt(PickTowerSide.A, front) != null, rack.TunnelAt(PickTowerSide.B, front) != null);
                            if (stands == 0) continue;
                            held++;
                            Assert.True(beam.Insertion.Y > stands - 1.01, $"frente {front}, nivel {level}: {beam.Insertion.Y:0.##} con el poste en {stands:0.##}");
                        }

            Assert.True(held > 100);
        }

        [Fact]
        public void WithoutTunnelsEveryHeaderStandsOnTheFloor()
        {
            var rack = Example() with { HasTunnel = false, CrossTunnels = Array.Empty<PickTowerCrossTunnel>(), TunnelClear = 0, TunnelBeam = 0, TunnelWidth = 0 };
            var plan = Plans(rack).Cut(0);
            Assert.Equal(6, plan.Headers.Sum(group => group.Placements.Count));
            Assert.All(plan.Headers.SelectMany(group => group.Placements), placement => Assert.Equal(0, placement.InsertionY));
            Assert.All(plan.Flatten().Instances.Where(piece => piece.Role == HeaderBlockRole.Post), piece => Assert.Equal(324, Width(piece), 6));
        }

        [Fact]
        public void EachBedGoesFromItsFaceToItsPostWithItsPallets()
        {
            var rack = Example();
            var plans = Plans(rack);
            var total = plans.Layout.TotalDepth;

            (double From, double To) Span(PickTowerPlans of, PickTowerBedKey key)
            {
                var beams = of.BedOf(key).Lateral.Where(piece => piece.Role == HeaderBlockRole.Beam).Select(piece => piece.ConnectionAnchor.X).ToList();
                return (beams.Min(), beams.Max());
            }

            var keys = plans.BedsAt(1, 1).ToList();
            Assert.Equal(new[] { (PickTowerBedKind.PushBack, PickTowerSide.A, 8, 109.0, 9), (PickTowerBedKind.PushBack, PickTowerSide.B, 8, 109.0, 9) },
                keys.Select(key => (key.Kind, key.LoadedAt, key.Modules, key.Elevation, key.Pallets)).ToArray());
            Assert.InRange(Span(plans, keys[0]).From, -4, 4);
            Assert.InRange(Span(plans, keys[0]).To, 338, 350);
            Assert.InRange(Span(plans, keys[1]).From, total - 350, total - 338);
            Assert.InRange(Span(plans, keys[1]).To, total - 4, total + 4);

            // Side B is side A seen in a mirror.
            var a = plans.BedOf(keys[0]).Pallets.Select(pallet => Math.Round(pallet.Insertion.X, 3)).OrderBy(x => x).ToArray();
            Assert.Equal((9, 9), (a.Length, plans.BedOf(keys[1]).Pallets.Count));

            // «Dinámico de lado a lado»: one bed, from face to face; its high end is where it is loaded.
            var crossing = Assert.Single(plans.BedsAt(1, 3));
            Assert.Equal((PickTowerBedKind.Dynamic, 16, 18), (crossing.Kind, crossing.Modules, plans.BedOf(crossing).Pallets.Count));
            Assert.InRange(Span(plans, crossing).To - Span(plans, crossing).From, total - 8, total + 8);
            double Rise(PickTowerBedKey key)
            {
                var pallets = plans.BedOf(key).Pallets.OrderBy(pallet => pallet.Insertion.X).ToList();
                return pallets[pallets.Count - 1].Insertion.Y - pallets[0].Insertion.Y;
            }

            Assert.True(Rise(crossing) < -10, "loaded at A, it goes down towards B: " + Rise(crossing));
            Assert.True(Rise(crossing with { LoadedAt = PickTowerSide.B }) > 10);
            // A Push Back rises away from the face it is loaded at.
            Assert.True(Rise(keys[0]) > 5 && Rise(keys[1]) < -5);

            // Pallets on the floor are not a bed; a front of a tunnel keeps side A alone; an aisle has nothing.
            Assert.Empty(plans.BedsAt(1, 0));
            Assert.Empty(plans.BedsAt(7, 1));
            Assert.Equal(10, Pieces(plans, Cut(1)).Count(piece => piece.Role == HeaderBlockRole.Pallet && Math.Abs(piece.Insertion.Y) < 1e-6));
            Assert.Equal(5, Pieces(plans, Cut(9)).Count(piece => piece.Role == HeaderBlockRole.Pallet && Math.Abs(piece.Insertion.Y) < 1e-6));

            // Without «Mostrar tarimas» there is none, and everything else is the same.
            var without = Plans(rack with { DrawPallets = false });
            Assert.DoesNotContain(Pieces(without, Cut(1)), piece => piece.Role == HeaderBlockRole.Pallet);
            Assert.Equal(Pieces(plans, Cut(1)).Count(piece => piece.Role != HeaderBlockRole.Pallet), Pieces(without, Cut(1)).Count);
        }

        [Fact]
        public void TheDepthsOfAvanzadoMoveTheHeadersAndTheBedsFollow()
        {
            var rack = PickTowerEditing.WithModuleDepth(PickTowerEditing.WithModuleDepth(Example(), 0, 48, both: true), 5, 60, both: true);
            var plans = Plans(rack);
            var headers = plans.Cut(0).Headers.SelectMany(group => group.Placements)
                .Select(placement => plans.Layout.Modules.Single(module => module.IsHeader && Math.Abs((placement.Mirrored ? module.End : module.Start) - placement.InsertionX) < 1).Index)
                .OrderBy(index => index).ToArray();
            Assert.Equal(new[] { 0, 2, 4, 6, 9, 11, 13, 15 }, headers);

            // 48 + 40 × 4 + 60 + 48 + 49 = 365: the rear post of the Push Back of side A.
            var bed = plans.BedOf(plans.BedsAt(1, 1).First());
            Assert.InRange(bed.Lateral.Where(piece => piece.Role == HeaderBlockRole.Beam).Max(piece => piece.ConnectionAnchor.X), 357, 369);

            // The cut measures each piece and the real tunnel, 314".
            var measures = Pieces(plans, Cut(1)).Where(piece => piece.Role == HeaderBlockRole.Dimension)
                .Select(piece => Math.Round(Math.Abs(piece.ConnectionAnchor.X - piece.Insertion.X) + Math.Abs(piece.ConnectionAnchor.Y - piece.Insertion.Y), 1)).ToList();
            Assert.Equal(new[] { 48, 40, 40, 40, 40, 60, 48, 49, 49, 48, 60, 40, 40, 40, 40, 48, 730, 314, 86.6, 324 }, measures);

            // The BOM counts a header of 48" apart from the ones of 40".
            var depths = PickTowerBom.Build(rack, PickTowerTestKit.Catalog).Components.Where(component => component.Category == BomBuilder.Cabecera)
                .GroupBy(component => component.Description).ToDictionary(group => group.Key, group => group.Sum(component => component.Quantity));
            Assert.Equal(280, depths.Values.Sum()); // 35 lines of 8 headers
            Assert.True(depths.Count >= 3, string.Join(" / ", depths.Keys));
        }

        // ------------------------------------------------------------------ the front views and the plans

        [Fact]
        public void TheFrontViewOfASideShowsItsLinesAndWhatReachesIt()
        {
            var plans = Plans(Example());
            Assert.Equal(35, plans.Lines.Count);

            int Posts(PickTowerSide side, bool raised) => plans.Face(side).Flatten().Instances.Count(piece => piece.Role == HeaderBlockRole.Post && (piece.Insertion.Y > 100) == raised);
            Assert.Equal((35, 0), (Posts(PickTowerSide.A, false), Posts(PickTowerSide.A, true)));
            Assert.Equal((27, 8), (Posts(PickTowerSide.B, false), Posts(PickTowerSide.B, true))); // four lines inside each tunnel across

            // A pallet per bed that reaches that face: 32 fronts × 3 levels, and the 22 of the floor (17 on side B, whose tunnels take five).
            int Pallets(PickTowerSide side) => plans.Face(side).Flatten().Instances.Count(piece => piece.Role == HeaderBlockRole.Pallet);
            var floorB = Enumerable.Range(1, 34).Count(front => !PickTowerLayout.EffectiveBed(plans.Rack, front, 0, PickTowerSide.B).IsEmpty);
            Assert.Equal((96 + 22, 96 + floorB), (Pallets(PickTowerSide.A), Pallets(PickTowerSide.B)));

            // Two blank fronts together: the line between them is gone, in every view.
            var blank = Plans(PickTowerEditing.WithUse(Example(), new[] { 4, 5 }, PickTowerFrontUse.Blank));
            Assert.Equal(34, blank.Face(PickTowerSide.A).Flatten().Instances.Count(piece => piece.Role == HeaderBlockRole.Post));
            Assert.Equal(plans.PlanOf(1).Flatten().Instances.Count(piece => piece.Role == HeaderBlockRole.Post) / 35 * 34, blank.PlanOf(1).Flatten().Instances.Count(piece => piece.Role == HeaderBlockRole.Post));
        }

        [Fact]
        public void ThePlanOfTheFloorLeavesOutWhatStandsOnATunnelBeam()
        {
            var plans = Plans(Example());
            int Posts(int level) => plans.PlanOf(level).Flatten().Instances.Count(piece => piece.Role == HeaderBlockRole.Post);

            // Each line: eight headers of two posts and the loose one over the tunnel, reinforced (Lote 15); on the floor, six headers, and three in the eight
            // lines inside a tunnel.
            Assert.Equal(35 * 18, Posts(1));
            Assert.Equal(35 * 17, Plans(Example() with { DerivedPostReinforced = false }).PlanOf(1).Flatten().Instances.Count(piece => piece.Role == HeaderBlockRole.Post));
            Assert.Equal(27 * 12 + 8 * 6, Posts(0));

            // A level lower than the free height of the tunnels does not show the posts that stand over them either.
            var cells = Enumerable.Range(1, 34).SelectMany(front => new[] { new PickTowerCellKey(front, 1, PickTowerSide.A), new PickTowerCellKey(front, 1, PickTowerSide.B) });
            var low = Plans(PickTowerEditing.WithLoad(Example() with { Levels = new[] { 60.0, 180, 260 } }, cells, PickTowerLoad.Nothing));
            Assert.Equal((27 * 12 + 8 * 6, 35 * 18), (low.PlanOf(1).Flatten().Instances.Count(piece => piece.Role == HeaderBlockRole.Post),
                low.PlanOf(2).Flatten().Instances.Count(piece => piece.Role == HeaderBlockRole.Post)));

            // The beams of a level: the ones of its beds, in their fronts, none in an aisle.
            var beams = plans.PlanOf(1).Flatten().Instances.Where(piece => piece.Role == HeaderBlockRole.Beam).ToList();
            Assert.NotEmpty(beams);
            bool InFront(HeaderBlockInstance piece, int front) => piece.ConnectionAnchor.Y > plans.Lines[front - 1] + 6 && piece.ConnectionAnchor.Y < plans.Lines[front] - 6;
            Assert.DoesNotContain(beams, piece => InFront(piece, 7));
            Assert.DoesNotContain(plans.PlanOf(0).Flatten().Instances, piece => piece.Role == HeaderBlockRole.Beam); // pallets on the floor need none
        }

        // ------------------------------------------------------------------ the tables

        [Fact]
        public void ThePositionsAreCountedByLevelSideAndLoad()
        {
            var groups = PickTowerPositions.Of(Example());
            Assert.Equal(new[]
            {
                "0 A Picking a piso 5×22", "0 B Picking a piso 5×16", "1 A Push Back 9×32", "1 B Push Back 9×32", "2 A Push Back 9×32", "2 B Push Back 9×32", "3 A hacia B Dinámico de lado a lado 18×32",
            }, groups.Select(group => group.Level + " " + group.Side + " " + group.What + " " + group.Pallets + "×" + group.Fronts).ToArray());
            Assert.Equal(1918, PickTowerPositions.TotalOf(Example()));

            var rows = PickTowerPositions.Rows(Example());
            Assert.Equal(new[] { "Nivel 3", "269\"", "A hacia B", "Dinámico de lado a lado", "32", "18", "576" }, rows[6]);
            Assert.Equal(new[] { "190", "1,152", "576", "1,918" }, rows.Skip(7).Select(row => row[6]).ToArray());
            Assert.All(rows, row => Assert.Equal(PickTowerPositions.Heads.Count, row.Count));

            // The table is its rows inside its lines.
            var view = PickTowerViews.Build(Plans(Example()), new PickTowerViewKey(PickTowerViewKind.Positions, -1));
            Assert.Equal((rows.Count + 2) + PickTowerPositions.Heads.Count + 1, view.Lines.Count);
            Assert.Equal(1 + PickTowerPositions.Heads.Count + rows.Sum(row => row.Count(text => text.Length > 0)), view.Plan.LooseInstances.Count);
            Assert.All(view.Lines, line => Assert.True(line.X1 >= view.MinX && line.X2 <= view.MaxX && Math.Max(line.Y1, line.Y2) <= view.MaxY));
        }

        // ------------------------------------------------------------------ the BOM

        private static int Count(BillOfMaterials bom, string category) => bom.Components.Where(component => component.Category == category).Sum(component => component.Quantity);

        [Fact]
        public void TheBomCountsThePiecesOfTheWholeTower()
        {
            var bom = PickTowerBom.Build(Example(), PickTowerTestKit.Catalog);

            // 35 lines of 8 headers: on the floor the six of the sides, but the three of side B in the 8 lines inside a tunnel across.
            var headers = bom.Components.Where(component => component.Category == BomBuilder.Cabecera).OrderByDescending(component => component.Quantity).ToList();
            Assert.Equal(new[] { 186, 70, 24 }, headers.Select(header => header.Quantity).ToArray());
            Assert.Equal(new[] { 324.0, 216.4, 219.4 }, headers.Select(header => Math.Round(header.Pieces.Where(piece => piece.Category == BomBuilder.Post).Max(piece => piece.Length), 1)).ToArray());

            // The one between the two separators over the tunnel, reinforced (Lote 15): two posts on one plate, as the structural ones of the Dinámico.
            var posts = bom.Components.Single(component => component.Category == SystemBomBuilder.ReinforcedPost);
            Assert.Equal((35, 216.4), (posts.Quantity, Math.Round(posts.Length, 1)));
            Assert.Equal(new[] { (BomBuilder.Post, 216.4, 1), (BomBuilder.Post, 216.4, 1), (BomBuilder.BasePlate, 0.0, 1) },
                posts.Pieces.Select(piece => (piece.Category, Math.Round(piece.Length, 1), piece.Quantity)).ToArray());
            Assert.DoesNotContain(bom.Components, component => component.Category == SystemBomBuilder.DerivedPost);
            var alone = PickTowerBom.Build(Example() with { DerivedPostReinforced = false }, PickTowerTestKit.Catalog).Components.Single(component => component.Category == SystemBomBuilder.DerivedPost);
            Assert.Equal((35, 216.4, 2), (alone.Quantity, Math.Round(alone.Length, 1), alone.Pieces.Count)); // as before: one post and its plate

            // 32 loaded fronts: two levels with a Push Back per side and one bed that crosses.
            Assert.Equal((128 + 32, 128, 128), (Count(bom, SystemBomBuilder.Cama), Count(bom, PushBackBomBuilder.HighEndBeam), Count(bom, PushBackBomBuilder.RearTope)));
            Assert.Equal(128 + 64, Count(bom, SystemBomBuilder.InOutBeam));
            Assert.All(bom.Components, component => Assert.False(string.IsNullOrWhiteSpace(component.Description)));
            Assert.DoesNotContain(bom.Components.SelectMany(component => component.Pieces), piece => piece.Category.Contains("arima", StringComparison.OrdinalIgnoreCase)); // pallets never are

            // Fronts 11 to 13 blank, in the middle of a tunnel: the tower ends at the line after front 10, whose three headers of side B go down to the floor.
            var ended = PickTowerBom.Build(PickTowerEditing.WithUse(PickTowerEditing.WithFrontCount(Example(), 13), new[] { 11, 12, 13 }, PickTowerFrontUse.Blank)
                with { CrossTunnels = new[] { new PickTowerCrossTunnel(PickTowerSide.B, 9, 13) } }, PickTowerTestKit.Catalog);
            Assert.Equal(new[] { 11 * 6 - 3, 11 * 2, 3 }, ended.Components.Where(component => component.Category == BomBuilder.Cabecera).Select(component => component.Quantity)
                .OrderByDescending(quantity => quantity).ToArray());

            // One line per different piece of each part (Lote 14): nothing is listed twice in a part.
            Assert.Equal(bom.Components.Count, bom.Components.Select(component => (component.Part, component.Category, component.ProfileId, component.Description, component.Length,
                string.Join(";", component.Pieces.Select(piece => piece.Category + piece.ProfileId + piece.Length + "x" + piece.Quantity)))).Distinct().Count());

            Assert.Throws<ArgumentException>(() => PickTowerBom.Build(Example() with { Height = 0 }, PickTowerTestKit.Catalog));
            Assert.Throws<ArgumentNullException>(() => PickTowerBom.Build(null, PickTowerTestKit.Catalog));
        }

        [Theory]
        [InlineData(FrameConstruction.StructuralBolted)]
        [InlineData(FrameConstruction.Formed)]
        public void TheLowestTowerTheRulesTakeCanBeDrawn(FrameConstruction construction)
        {
            // Headers of 36" on the floor and, with tunnels, over their beam.
            var floor = new PickTowerCell(PickTowerTestKit.Floor(2), PickTowerBed.Empty, null);
            var low = Example() with
            {
                Construction = construction, Height = PickTowerRules.MinHeaderHeight, HasTunnel = false, CrossTunnels = Array.Empty<PickTowerCrossTunnel>(),
                Levels = Array.Empty<double>(), Fronts = new[] { new PickTowerFront(PickTowerFrontUse.Loaded, null, new[] { floor }) },
            };
            foreach (var rack in new[] { low, low with { HasTunnel = true, Height = low.TunnelTop + PickTowerRules.MinHeaderHeight } })
            {
                Assert.Empty(PickTowerRules.Check(rack));
                var plans = Plans(rack);
                Assert.All(PickTowerViews.KeysOf(rack), key => Assert.NotNull(PickTowerViews.Build(plans, key)));
                Assert.True(Count(PickTowerBom.Build(plans), BomBuilder.Cabecera) > 0);
            }
        }

        [Theory]
        [InlineData(FrameConstruction.StructuralBolted)]
        [InlineData(FrameConstruction.Formed)]
        public void TheStructureOfTheBomIsWhatTheCutsDraw(FrameConstruction construction)
        {
            var plans = Plans(Example() with { Construction = construction });
            var drawn = new Dictionary<HeaderBlockRole, int>();
            for (var line = 0; line < plans.Lines.Count; line++)
            {
                var cut = plans.Cut(line);
                foreach (var piece in cut.LooseInstances) drawn[piece.Role] = drawn.TryGetValue(piece.Role, out var known) ? known + 1 : 1;
            }

            var bom = PickTowerBom.Build(plans);
            Assert.Equal(drawn[HeaderBlockRole.Separator], Count(bom, SystemBomBuilder.Separator));
            Assert.Equal(280, Count(bom, BomBuilder.Cabecera));

            // Lote 15: each derived post is two posts on the plate the lateral draws; the BOM buys one plate for the pair when the header is structural, and one
            // under each when it is formed, as the BOM of the Dinámico.
            int Of(string piece) => bom.Components.Where(component => component.Category == SystemBomBuilder.ReinforcedPost)
                .Sum(component => component.Quantity * component.Pieces.Where(line => line.Category == piece).Sum(line => line.Quantity));
            Assert.Equal((70, 35), (drawn[HeaderBlockRole.Post], drawn[HeaderBlockRole.BasePlate]));
            Assert.Equal((70, construction == FrameConstruction.Formed ? 70 : 35, 35), (Of(BomBuilder.Post), Of(BomBuilder.BasePlate), Count(bom, SystemBomBuilder.ReinforcedPost)));
            Assert.Equal(0, Count(bom, SystemBomBuilder.DerivedPost));

            // Not reinforced, one post on each plate.
            var single = Plans(Example() with { Construction = construction, DerivedPostReinforced = false });
            var posts = Enumerable.Range(0, single.Lines.Count).Sum(line => single.Cut(line).LooseInstances.Count(piece => piece.Role == HeaderBlockRole.Post));
            Assert.Equal((35, 35, 0), (posts, Count(PickTowerBom.Build(single), SystemBomBuilder.DerivedPost), Count(PickTowerBom.Build(single), SystemBomBuilder.ReinforcedPost)));
        }

        // Lote 15: «observa como se dibujan las cotas en los otros sistemas, debe de haber opción de poner o no y cuantas».
        [Fact]
        public void HowManyDimensionsAndInWhichViewsAsTheOtherSystemsAndStandardAreTheOnesOfAlways()
        {
            var rack = Example();
            var layout = PickTowerLayout.Of(rack);
            var (cut, face, plan) = (Cut(1), new PickTowerViewKey(PickTowerViewKind.Face, 0), new PickTowerViewKey(PickTowerViewKind.LevelPlan, 2));
            List<HeaderBlockInstance> Dimensions(PickTowerRack of, PickTowerViewKey key) => Pieces(Plans(of), key).Where(piece => piece.Role == HeaderBlockRole.Dimension).ToList();
            int Count(PickTowerRack of, PickTowerViewKey key) => Dimensions(of, key).Count;

            // A new tower and one saved before draw the ones a tower always drew: each module, the whole depth, the tunnel and its free height and each
            // height of the headers in the cut; the whole length and each height in a front view; the two whole measures in a plan.
            Assert.Equal((DimensionDetail.Standard, (DimensionViewVisibility?)null), (rack.Dimensions, rack.DimensionViews));
            var line = layout.LineOf(layout.CutLineOf(1));
            var heights = layout.Modules.Where(module => module.IsHeader).Select(module => line.Spans[module.Index].Top).Distinct().Count();
            var faceHeights = layout.Lines.Select(one => one.Spans[0].Top).Distinct().Count();
            var (levels, fronts, modules) = (rack.LevelCount - 1, rack.Fronts.Count, layout.Modules.Count);
            Assert.Equal((modules + 1 + 2 + heights, 1 + faceHeights, 2), (Count(rack, cut), Count(rack, face), Count(rack, plan)));
            Assert.DoesNotContain("\"Dimensions\"", PickTowerDesign.JsonOf(rack), StringComparison.Ordinal);
            var old = PickTowerDesign.Read(PickTowerDesign.JsonOf(rack)).PickTower;
            Assert.Equal((DimensionDetail.Standard, (DimensionViewVisibility?)null), (old.Dimensions, old.DimensionViews));

            // «Mínimo», the whole measures; «Ninguna», none; «Detallado», also each front, each module of the plan and the elevation of each level.
            var minimal = rack with { Dimensions = DimensionDetail.Minimal };
            Assert.Equal((2, 2, 2), (Count(minimal, cut), Count(minimal, face), Count(minimal, plan)));
            var tall = PickTowerTestKit.Everything(withSteel: false) with { Dimensions = DimensionDetail.Standard, DimensionViews = null }; // headers of more than one height
            bool IsHeight(HeaderBlockInstance piece) => piece.Insertion.X == 0 && piece.ConnectionAnchor.X == 0 && piece.DimensionOffset <= -120;
            var cutsOfTall = PickTowerViews.KeysOf(tall).Where(key => key.Kind == PickTowerViewKind.Section).ToList();
            Assert.Contains(cutsOfTall, key => Dimensions(tall, key).Count(IsHeight) > 1);
            Assert.All(cutsOfTall, key => Assert.Equal(Dimensions(tall, key).Where(IsHeight).Max(piece => piece.ConnectionAnchor.Y),
                Assert.Single(Dimensions(tall with { Dimensions = DimensionDetail.Minimal }, key), IsHeight).ConnectionAnchor.Y));
            var none = rack with { Dimensions = DimensionDetail.None };
            Assert.Equal((0, 0, 0), (Count(none, cut), Count(none, face), Count(none, plan)));
            var detailed = rack with { Dimensions = DimensionDetail.Detailed };
            Assert.Equal((Count(rack, cut) + levels, Count(rack, face) + fronts + levels, 2 + modules + fronts), (Count(detailed, cut), Count(detailed, face), Count(detailed, plan)));
            var elevations = Dimensions(detailed, cut).Where(piece => piece.DimensionOffset > 0).OrderBy(piece => piece.ConnectionAnchor.Y).ToList();
            Assert.Equal(Enumerable.Range(1, levels).Select(layout.ElevationOf), elevations.Select(piece => piece.ConnectionAnchor.Y));
            Assert.All(elevations, piece => Assert.Equal((layout.TotalDepth, 0.0), (piece.Insertion.X, piece.Insertion.Y)));
            Assert.True(PickTowerViews.Build(Plans(detailed), cut).MaxX > PickTowerViews.Build(Plans(rack), cut).MaxX); // the view takes them in

            // «Mostrar cotas en»: only the kinds of view with their box.
            var cutsOnly = rack with { DimensionViews = DimensionViewVisibility.Lateral };
            Assert.Equal((Count(rack, cut), 0, 0), (Count(cutsOnly, cut), Count(cutsOnly, face), Count(cutsOnly, plan)));
            var noCuts = rack with { DimensionViews = DimensionViewVisibility.Frontal | DimensionViewVisibility.Planta };
            Assert.Equal((0, Count(rack, face), 2), (Count(noCuts, cut), Count(noCuts, face), Count(noCuts, plan)));
            var kept = PickTowerDesign.Read(PickTowerDesign.JsonOf(noCuts with { Dimensions = DimensionDetail.Minimal })).PickTower;
            Assert.Equal((DimensionDetail.Minimal, (DimensionViewVisibility?)(DimensionViewVisibility.Frontal | DimensionViewVisibility.Planta)), (kept.Dimensions, kept.DimensionViews));

            // The review of the dimensions: in the cut of an aisle with a floor the elevation is the height walked on, the one the name of the level says;
            // in a plan the chain of the fronts goes outside their numbers (at -24), and the whole length outside the chain.
            var aisle = rack.Fronts.Select((front, i) => (front, i)).First(one => one.front.Use == PickTowerFrontUse.Aisle).i + 1;
            var plansOf = Plans(detailed);
            var walked = plansOf.Floors.Stretches.Where(one => one.Front == aisle).ToDictionary(one => one.Level, one => one.Walked);
            Assert.NotEmpty(walked);
            var inTheAisle = Dimensions(detailed, Cut(aisle)).Where(piece => piece.DimensionOffset > 0).OrderBy(piece => piece.ConnectionAnchor.Y).Select(piece => piece.ConnectionAnchor.Y);
            Assert.Equal(Enumerable.Range(1, levels).Select(level => walked.TryGetValue(level, out var height) ? height : layout.ElevationOf(level)), inTheAisle);
            var named = Pieces(plansOf, Cut(aisle)).Where(piece => piece.Role == HeaderBlockRole.Annotation && piece.Text.Contains(", piso ")).ToList();
            Assert.Equal(walked.Keys.Count(level => level > 0), named.Count);
            Assert.All(named, label => Assert.Contains(inTheAisle, height => Math.Abs(height + PickTowerViews.TextHeight - label.Insertion.Y) < 1e-9));
            var vertical = Dimensions(detailed, plan).Where(piece => piece.Insertion.X == 0 && piece.ConnectionAnchor.X == 0).ToList();
            Assert.Equal((fronts, 1), (vertical.Count(piece => piece.DimensionOffset == -60), vertical.Count(piece => piece.DimensionOffset == -96)));
            Assert.Equal(-60, Assert.Single(Dimensions(rack, plan), piece => piece.Insertion.X == 0 && piece.ConnectionAnchor.X == 0).DimensionOffset);

            // The texts stay: the names of the levels and the numbers of the fronts are not dimensions.
            Assert.Equal(Pieces(Plans(rack), face).Count(piece => piece.Role != HeaderBlockRole.Dimension), Pieces(Plans(none), face).Count(piece => piece.Role != HeaderBlockRole.Dimension));
        }

        // The review of the dimensions: «Estándar» is pinned by the place of every dimension and the box of every view, not only by how many. The
        // fingerprints were taken with the code of 0907bb579, the one before the dimensions.
        [Fact]
        public void TheDimensionsOfStandardAreInThePlaceTheyHadBeforeTheDimensionsCouldBeChosen()
        {
            var everything = PickTowerTestKit.Everything(withSteel: false) with { Dimensions = DimensionDetail.Standard, DimensionViews = null };
            Assert.Equal(new[] { "318089A1BEFDC2EE 2153", "4305F4BAA90ACE0E 2153", "7174EC7F8100206F 1031" },
                new[] { Example(), PickTowerEditing.WithConstruction(Example(), FrameConstruction.Formed), everything }.Select(rack => Fingerprint(Plans(rack))));
        }

        // Every view of the tower, its box and the two points and the offset of each of its dimensions, in a short hash.
        private static string Fingerprint(PickTowerPlans plans)
        {
            static string N(double value) => Math.Round(value, 6).ToString("0.######", CultureInfo.InvariantCulture);
            var text = new StringBuilder();
            foreach (var key in PickTowerViews.KeysOf(plans.Rack))
            {
                var view = PickTowerViews.Build(plans, key);
                text.Append(key.Kind).Append(' ').Append(key.Number).Append(": ").Append(N(view.MinX)).Append(' ').Append(N(view.MinY)).Append(' ').Append(N(view.MaxX)).Append(' ')
                    .Append(N(view.MaxY)).Append('\n');
                foreach (var piece in view.Plan.Flatten().Instances.Where(piece => piece.Role == HeaderBlockRole.Dimension))
                    text.Append(N(piece.Insertion.X)).Append(',').Append(N(piece.Insertion.Y)).Append(' ').Append(N(piece.ConnectionAnchor.X)).Append(',')
                        .Append(N(piece.ConnectionAnchor.Y)).Append(' ').Append(N(piece.DimensionOffset)).Append('\n');
            }

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())))[..16] + " " + text.Length.ToString(CultureInfo.InvariantCulture);
        }

        public static TheoryData<string> Shapes => new TheoryData<string>
        {
            "narrow tunnel", "no tunnel", "formed and narrow", "one header a side", "a header over the tunnel of its own height", "blank fronts", "the template",
        };

        // Other towers than the example, made to fit when they do not.
        private static PickTowerRack Shape(string name)
        {
            var example = Example();
            var key = new PickTowerHeaderKey(6, PickTowerHeaderZone.Tunnel, 1);
            var rack = name switch
            {
                "narrow tunnel" => PickTowerEditing.WithTunnelWidth(example, 150),
                "no tunnel" => PickTowerEditing.WithTunnel(example, false),
                "formed and narrow" => PickTowerEditing.WithTunnelWidth(PickTowerEditing.WithConstruction(example, FrameConstruction.Formed), 150),
                "one header a side" => PickTowerEditing.WithStructure(example, old => old with { HeadersA = 1, HeadersB = 1 }),
                "a header over the tunnel of its own height" => PickTowerEditing.WithHeaderHeight(example, new[] { key }, 300),
                "blank fronts" => PickTowerEditing.WithUse(example, new[] { 2, 3, 4 }, PickTowerFrontUse.Blank),
                _ => PickTowerTestKit.Everything(withSteel: false),
            };
            return PickTowerRules.Check(rack).Any(issue => issue.IsError) ? PickTowerRules.WithoutWhatDoesNotFit(rack) : rack;
        }

        [Theory]
        [MemberData(nameof(Shapes))]
        public void EachDerivedPostTheCutsDrawIsCountedOnceWhateverTheShapeOfTheTower(string shape)
        {
            // Lote 15: the BOM knows the post of the reinforcement because it has no plate of its own where the engine draws it, after its primary one.
            foreach (var reinforced in new[] { true, false })
            {
                var rack = Shape(shape) with { DerivedPostReinforced = reinforced };
                Assert.DoesNotContain(PickTowerRules.Check(rack), issue => issue.IsError);
                var plans = Plans(rack);
                var cuts = plans.Layout.Lines.Select(line => plans.Cut(line.Line).LooseInstances.ToList()).ToList(); // the lines there are: none at a blank front
                var (posts, plates) = (cuts.Sum(cut => cut.Count(piece => piece.Role == HeaderBlockRole.Post)), cuts.Sum(cut => cut.Count(piece => piece.Role == HeaderBlockRole.BasePlate)));
                Assert.Equal(reinforced ? 2 * plates : plates, posts);
                Assert.Equal(shape == "no tunnel", posts == 0);

                var bom = PickTowerBom.Build(plans);
                var counted = bom.Components.Where(component => component.Category == (reinforced ? SystemBomBuilder.ReinforcedPost : SystemBomBuilder.DerivedPost)).ToList();
                Assert.DoesNotContain(bom.Components, component => component.Category == (reinforced ? SystemBomBuilder.DerivedPost : SystemBomBuilder.ReinforcedPost));
                int Of(string piece) => counted.Sum(component => component.Quantity * component.Pieces.Where(line => line.Category == piece).Sum(line => line.Quantity));
                var each = reinforced && rack.Construction == FrameConstruction.Formed ? 2 : 1;
                Assert.Equal((plates, posts, plates * each), (counted.Sum(component => component.Quantity), Of(BomBuilder.Post), Of(BomBuilder.BasePlate)));
            }
        }
    }
}
