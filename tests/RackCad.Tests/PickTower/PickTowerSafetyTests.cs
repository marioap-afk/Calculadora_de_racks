using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Domain.Systems.PickTower.PickTowerSide;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 (Lote 9, ADR-0080): the safety elements of a tower, with the catalog of the repository. Each piece goes where the engine of the Dinámico puts its own, at the two
    /// faces; where a post stands on a tunnel there is nothing on the floor; and the views, the cuts and the BOM say the same.
    /// </summary>
    public class PickTowerSafetyTests
    {
        private const string Boot = "PROTECTOR_BOTA_H_3_16_18";
        private const string Guard = "PROTECTOR_LATERAL_BOTA_H_3_16_18";
        private const string Deflector = "DESVIADOR_A_3";
        private const string Defense = "DEFENSA_MONTACARGAS";
        private const string Guide = "GUIA_ENTRADA";

        private static PickTowerRack Example() => PickTowerExample.Create(PickTowerTestKit.Catalog);

        private static PickTowerPlans Plans(PickTowerRack rack) => new PickTowerPlans(rack, PickTowerTestKit.Catalog);

        /// <summary>The tower with its safety changed, as the page does: on a copy.</summary>
        private static PickTowerRack With(PickTowerRack rack, Action<IList<SelectiveSafetySelection>> change)
        {
            var copy = rack.Safety.Select(selection => selection.DeepCopy()).ToList();
            change(copy);
            return rack with { Safety = copy };
        }

        private static SelectiveSafetySelection Of(IEnumerable<SelectiveSafetySelection> safety, string id) => safety.Single(selection => selection.ElementId == id);

        private static PickTowerRack Only(PickTowerRack rack, string id, Action<SelectiveSafetySelection> change = null) => With(rack, safety =>
        {
            foreach (var other in safety.Where(selection => selection.ElementId != id).ToList()) safety.Remove(other);
            change?.Invoke(safety.Single());
        });

        private static IReadOnlyList<PickTowerSafetyPiece> Pieces(PickTowerRack rack, string id) => Plans(rack).Safety.Pieces.Where(piece => piece.ElementId == id).ToList();

        private static List<HeaderBlockInstance> Drawn(PickTowerRack rack, PickTowerViewKind kind, int number) =>
            PickTowerViews.Build(Plans(rack), new PickTowerViewKey(kind, number)).Plan.Flatten().Instances.Where(piece => piece.Role == HeaderBlockRole.Safety).ToList();

        private static string IdOf(BomComponent component) => component.ProfileId;

        private static double Length(HeaderBlockInstance piece) => piece.DynamicParameters.TryGetValue("LONGITUD", out var length) ? length : 0;

        private static (string, string, double, double, bool, bool, double) Place(HeaderBlockInstance piece) =>
            (piece.PieceId, piece.BlockName, Math.Round(piece.Insertion.X, 4), Math.Round(piece.Insertion.Y, 4), piece.MirroredX, piece.MirroredY, Math.Round(Length(piece), 4));

        private static IEnumerable<(string, string, double, double, bool, bool, double)> Places(IEnumerable<HeaderBlockInstance> pieces) =>
            pieces.Select(Place).Distinct().OrderBy(piece => piece.ToString(), StringComparer.Ordinal);

        // ------------------------------------------------------------------ where they go

        [Theory]
        [InlineData(FrameConstruction.Formed)]
        [InlineData(FrameConstruction.StructuralBolted)]
        public void EachPieceGoesWhereTheDinamicoPutsItsOwn(FrameConstruction construction)
        {
            // One front, no tunnels: a tower that is a Dinámico. Botas, defenses and deflectors on every post of the two faces.
            var bed = new PickTowerBed(PickTowerBedKind.Dynamic, 2);
            var rack = new PickTowerRack
            {
                Name = "Torre", Construction = construction, Height = 252, HeadersA = 2, HeadersB = 2, HeaderDepth = 42, SeparatorDepth = 24,
                PalletFront = 40, PalletDepth = 40, PalletHeight = 48, FrontWidth = 50, Levels = new[] { 110.0, 200.0 },
                Fronts = new[] { new PickTowerFront(PickTowerFrontUse.Loaded, null, new[] { new PickTowerCell(bed, bed, null), new PickTowerCell(bed, bed, null), new PickTowerCell(bed, bed, null) }) },
                Safety = PickTowerSafetyRules.Defaults(PickTowerTestKit.Catalog),
            };
            Assert.DoesNotContain(PickTowerRules.Check(rack), issue => issue.IsError);
            rack = With(rack, safety =>
            {
                safety.Remove(Of(safety, Guide)); // it goes with its bed, and the bed has its own test
                safety.Remove(Of(safety, Guard)); // in a tower it has the length of its side: below
            });

            var plans = Plans(rack);
            var system = Plans(rack).Frame(rack.Height);
            foreach (var selection in rack.Safety) system.SafetySelections.Add(selection.DeepCopy());
            var layout = DynamicFrontGeometry.Compute(system, PickTowerTestKit.Catalog);
            var plate = DynamicFrontGeometry.PlateId(system, PickTowerTestKit.Catalog);
            var engine = new DynamicSafetyMultiViewBuilder();

            var planta = new List<HeaderBlockInstance>();
            engine.AppendPlanta(planta, system, PickTowerTestKit.Catalog, layout, plate);
            Assert.Equal(Places(planta), Places(plans.Safety.Plan(0)));
            Assert.Equal(12, plans.Safety.Plan(0).Count); // a bota, a defense and a deflector on each of the four posts

            foreach (var (side, end) in new[] { (A, DynamicRackEnd.Exit), (B, DynamicRackEnd.Entrance) })
            {
                var face = new List<HeaderBlockInstance>();
                engine.AppendFrontal(face, system, PickTowerTestKit.Catalog, layout, plate, end);
                // The levels are each system's own; what is compared is where a deflector goes on its post.
                static IEnumerable<(string, string, double, double, bool, bool, double)> OfTheFace(IEnumerable<HeaderBlockInstance> pieces) =>
                    Places(pieces).Select(piece => piece.Item1 == Deflector ? piece with { Item4 = 0 } : piece).Distinct();
                Assert.Equal(OfTheFace(face), OfTheFace(plans.Safety.Frontal(side)));
                // The one on the floor is as high as there; the others go 6" under the beam of their level.
                var beams = new[] { 1, 2 }.Select(level => plans.BedOf(plans.BedsAt(1, level).First(key => key.LoadedAt == side)))
                    .Select(one => (side == A ? one.FaceA : one.FaceB).Where(piece => piece.Role == HeaderBlockRole.Beam).Min(piece => piece.Insertion.Y));
                var heights = plans.Safety.Frontal(side).Where(piece => piece.PieceId == Deflector).Select(piece => Math.Round(piece.Insertion.Y, 4)).Distinct().OrderBy(y => y).ToList();
                Assert.Equal(new[] { face.Where(piece => piece.PieceId == Deflector).Min(piece => piece.Insertion.Y) }.Concat(beams.Select(y => y - 6)).Select(y => Math.Round(y, 4)), heights);
            }

            var lateral = new DynamicSystemLateralBuilder().Build(system, PickTowerTestKit.Catalog, 0).Flatten().Instances.Where(piece => piece.Role == HeaderBlockRole.Safety).ToList();
            static IEnumerable<(string, string, double, double, bool, bool, double)> OnTheFloor(IEnumerable<HeaderBlockInstance> pieces) =>
                Places(pieces.Where(piece => piece.PieceId != Deflector || piece.Insertion.Y < 40));
            Assert.Equal(OnTheFloor(lateral), OnTheFloor(plans.Safety.Lateral(0)));
            Assert.Equal(6, OnTheFloor(lateral).Count());
        }

        [Fact]
        public void TheLateralGuardsCoverEachSideOfTheEndsUpToTheTunnel()
        {
            var rack = Example();
            var layout = PickTowerLayout.Of(rack);
            var guards = Pieces(rack, Guard);
            // The first line and the last one, at their two faces, each as long as the headers of its side: the tunnel stays open.
            Assert.Equal(new[] { (0, A), (0, B), (34, A), (34, B) }, guards.Select(guard => (guard.Line, guard.Side)));
            Assert.All(guards, guard => Assert.Equal(200.0, guard.Length)); // three headers and two separators of 40"
            Assert.Equal(new[] { false, false, true, true }, guards.Select(guard => guard.LooksAfter)); // the last line looks out to the other side

            // It stands for the bota of its face, and only there.
            var boots = Pieces(rack, Boot);
            Assert.DoesNotContain(boots, boot => boot.Line is 0 or 34);
            Assert.Equal(33, boots.Count(boot => boot.Side == A));

            // In the plan: from face A to the tunnel, and from face B back to it.
            var plan = Drawn(rack, PickTowerViewKind.LevelPlan, 1).Where(piece => piece.PieceId == Guard).ToList();
            Assert.Equal(4, plan.Count);
            var offset = plan.Min(piece => piece.Insertion.X);
            Assert.All(plan, piece => Assert.Equal(piece.Insertion.X > layout.TotalDepth / 2, piece.MirroredX));
            Assert.Equal(layout.TotalDepth - offset, plan.Max(piece => piece.Insertion.X), 6);
            Assert.Equal(new[] { false, false, true, true }, plan.OrderBy(piece => piece.Insertion.Y).Select(piece => piece.MirroredY));

            // With no tunnel, a side is up to the middle of the tower.
            var without = Pieces(PickTowerEditing.WithStructure(rack, tower => tower with { HasTunnel = false }), Guard);
            Assert.All(without, guard => Assert.Equal(200.0, guard.Length));
        }

        [Fact]
        public void WhereAPostStandsOnATunnelThereIsNothingOnTheFloor()
        {
            var rack = Example();
            // The posts of side B over the tunnels across: no bota, no defense and no deflector of the floor; side A of the same lines has them.
            var raised = Enumerable.Range(0, 35).Where(line => PickTowerLayout.IsLineRaised(rack, line, B)).ToList();
            Assert.NotEmpty(raised);
            foreach (var line in raised)
            {
                var pieces = Plans(rack).Safety.Pieces.Where(piece => piece.Line == line).ToList();
                Assert.DoesNotContain(pieces, piece => piece.Side == B && (piece.Family != SelectiveSafetyDefaults.DesviadorType || piece.Level == 0));
                Assert.Contains(pieces, piece => piece.Side == A && piece.ElementId == Boot);
                Assert.Contains(pieces, piece => piece.Side == A && piece.ElementId == Defense);
                // The deflectors of the levels over the tunnel beam stay: their post is there.
                Assert.Contains(pieces, piece => piece.Side == B && piece.Level == 3);
                Assert.All(pieces.Where(piece => piece.Side == B), piece => Assert.True(piece.Elevation >= PickTowerLayout.Of(rack).Across.Base));
            }

            // A blank front: the lines beside it are ends, with their guards; inside two blank ones there is no line at all.
            var blank = PickTowerEditing.WithUse(rack, new[] { 16, 17 }, PickTowerFrontUse.Blank);
            Assert.Equal(new[] { 0, 15, 17, 34 }, Pieces(blank, Guard).Select(guard => guard.Line).Distinct());
            Assert.DoesNotContain(Plans(blank).Safety.Pieces, piece => piece.Line == 16);
        }

        [Fact]
        public void TheDeflectorsGoWhereSomethingIsLoadedBesideThePost()
        {
            // Fronts 2 to 4 with nothing on the floor.
            var rack = PickTowerEditing.WithLoad(Only(Example(), Deflector), new[] { 2, 3, 4 }.SelectMany(front => new[] { new PickTowerCellKey(front, 0, A), new PickTowerCellKey(front, 0, B) }), PickTowerLoad.Nothing);
            bool IsWorked(int line, int level, PickTowerSide side) =>
                PickTowerSafetyRules.IsWorkedAt(rack, line, level, side) || PickTowerSafetyRules.IsWorkedAt(rack, line + 1, level, side);
            var pieces = Pieces(rack, Deflector);
            // The floor has pallets in some fronts only; the fourth level is crossed by beds worked at the two faces.
            for (var line = 0; line <= 34; line++)
                foreach (var side in new[] { A, B })
                    foreach (var level in new[] { 0, 3 })
                        Assert.Equal(IsWorked(line, level, side) && (level > 0 || !PickTowerLayout.IsLineRaised(rack, line, side)),
                            pieces.Any(piece => piece.Line == line && piece.Side == side && piece.Level == level));
            Assert.Contains(Enumerable.Range(0, 35), line => !IsWorked(line, 0, A));

            // One box off takes one piece; a side off takes the pieces of that face.
            var off = Only(rack, Deflector, one => RackCad.Application.VentanaRackCad.RackCadSafetyEdit.SetDesviador(one, 4, 2, false));
            Assert.Equal(pieces.Count - 2, Pieces(off, Deflector).Count);
            var onlyA = Only(rack, Deflector, one => one.Side = SafetySide.Left);
            Assert.Equal(pieces.Count(piece => piece.Side == A), Pieces(onlyA, Deflector).Count);
            Assert.All(Pieces(onlyA, Deflector), piece => Assert.Equal(A, piece.Side));

            // Where a Push Back and a Dinámico share a post, the lowest of their beams rules.
            var mixed = Pieces(PickTowerEditing.WithLoad(Only(Example(), Deflector), new[] { 3, 4 }.Select(front => new PickTowerCellKey(front, 1, A)), PickTowerLoad.Dynamic), Deflector);
            double At(int line) => mixed.Single(piece => piece.Line == line && piece.Side == A && piece.Level == 1).Elevation;
            Assert.True(At(3) > At(1));
            Assert.Equal((At(1), At(1)), (At(2), At(4)));
        }

        [Fact]
        public void TheDefensesAreShortAtTheEndsAndKeepWhatIsWritten()
        {
            var rack = Only(Example(), Defense);
            var pieces = Pieces(rack, Defense);
            Assert.All(pieces, piece => Assert.Equal(piece.Line is 0 or 34 ? 12.0 : 36.0, piece.Length));
            var written = Only(Example(), Defense, one => one.DefensaPosts.Add(new SafetyPostDefense { PostIndex = 3, ExitLength = 48, EntranceLength = 0, EntranceAuto = false }));
            Assert.Equal(new[] { (A, 48.0) }, Pieces(written, Defense).Where(piece => piece.Line == 3).Select(piece => (piece.Side, piece.Length)));
            Assert.Equal(pieces.Count - 1, Pieces(written, Defense).Count);
        }

        [Fact]
        public void TheGuardOfALineIsChosenByHandAndTheOthersStayAsTheyWere()
        {
            var rack = Only(Example(), Guard);
            var guard = rack.Safety.Single().DeepCopy();
            Assert.True(PickTowerSafetyRules.GuardFollowsRule(guard));
            Assert.True(PickTowerSafetyRules.SetGuard(guard, rack, 34, SafetySide.Left)); // the rule is written first, and the page says so
            Assert.False(PickTowerSafetyRules.SetGuard(guard, rack, 12, SafetySide.Right)); // on a tunnel: it stays written and is not drawn
            var by = rack with { Safety = new[] { guard } };
            Assert.Equal(new[] { SafetySide.Both, SafetySide.None, SafetySide.Right, SafetySide.Left }, new[] { 0, 1, 12, 34 }.Select(line => PickTowerSafetyRules.GuardAt(guard, by, line)));
            Assert.Equal(new[] { (0, A), (0, B), (34, A) }, Pieces(by, Guard).Select(piece => (piece.Line, piece.Side)));
        }

        // ------------------------------------------------------------------ the guides, with their bed

        [Fact]
        public void EachDinamicoBedHasItsPairOfGuidesWhereItIsLoaded()
        {
            var rack = Only(Example(), Guide);
            // Only the beds that cross the tower are Dinámico in the example: in 32 fronts, all on the last level.
            var count = PickTowerBom.Build(rack, PickTowerTestKit.Catalog).Components.Where(component => component.Category == SelectiveBomBuilder.Safety).ToList();
            Assert.Equal((Guide, 64), (IdOf(count.Single()), count.Single().Quantity));
            Assert.Equal(64, Drawn(rack, PickTowerViewKind.Face, 0).Count);
            Assert.Empty(Drawn(rack, PickTowerViewKind.Face, 1));

            // Loaded at B, they go there; a box off leaves its bed without them, and the bed itself does not change.
            var cells = new[] { new PickTowerCellKey(5, 3, A) };
            var turned = PickTowerEditing.WithDirection(rack, cells, loadedAtB: true);
            Assert.Equal((62, 2), (Drawn(turned, PickTowerViewKind.Face, 0).Count, Drawn(turned, PickTowerViewKind.Face, 1).Count));
            var off = Only(Example(), Guide, one => one.GuiaEntradaOffCells.Add(new SelectiveGridCell { Frente = 4, Level = 3 }));
            Assert.Equal(62, Drawn(off, PickTowerViewKind.Face, 0).Count);
            static string[] Without(BillOfMaterials bom) => bom.Components.Where(component => component.Category != SelectiveBomBuilder.Safety)
                .Select(component => component.Category + component.Description + component.Length + "x" + component.Quantity).OrderBy(text => text, StringComparer.Ordinal).ToArray();
            Assert.Equal(Without(PickTowerBom.Build(rack, PickTowerTestKit.Catalog)), Without(PickTowerBom.Build(off, PickTowerTestKit.Catalog)));
            Assert.Equal(Without(PickTowerBom.Build(PickTowerExample.Create(), PickTowerTestKit.Catalog)), Without(PickTowerBom.Build(Example(), PickTowerTestKit.Catalog)));

            // A Push Back has none, and a guide is 8" over its beam, at the loading face.
            Assert.DoesNotContain(Drawn(rack, PickTowerViewKind.LevelPlan, 2), piece => piece.PieceId == Guide);
            Assert.Equal(64, Drawn(rack, PickTowerViewKind.LevelPlan, 4).Count(piece => piece.PieceId == Guide));
            var cut = Drawn(rack, PickTowerViewKind.Section, 1).Single();
            Assert.Equal(0, cut.Insertion.X, 6);
            Assert.False(cut.MirroredX);
        }

        // ------------------------------------------------------------------ the views and the BOM say the same

        [Theory]
        [InlineData(FrameConstruction.StructuralBolted)]
        [InlineData(FrameConstruction.Formed)]
        public void TheBomCountsThePiecesTheViewsDraw(FrameConstruction construction)
        {
            foreach (var rack in new[] { Example() with { Construction = construction }, PickTowerTestKit.Full() with { Construction = construction, Safety = Example().Safety } })
            {
                var plans = Plans(rack);
                var bom = PickTowerBom.Build(plans).Components.Where(component => component.Category == SelectiveBomBuilder.Safety)
                    .GroupBy(IdOf).ToDictionary(group => group.Key, group => group.Sum(component => component.Quantity));
                Dictionary<string, int> Counted(IEnumerable<HeaderBlockInstance> pieces) => pieces.GroupBy(piece => piece.PieceId).ToDictionary(group => group.Key, group => group.Count());

                var faces = Counted(Drawn(rack, PickTowerViewKind.Face, 0).Concat(Drawn(rack, PickTowerViewKind.Face, 1)));
                Assert.Equal(bom.OrderBy(pair => pair.Key, StringComparer.Ordinal), faces.OrderBy(pair => pair.Key, StringComparer.Ordinal));
                var levels = Counted(Enumerable.Range(1, rack.LevelCount).SelectMany(level => Drawn(rack, PickTowerViewKind.LevelPlan, level)));
                Assert.Equal(bom.OrderBy(pair => pair.Key, StringComparer.Ordinal), levels.OrderBy(pair => pair.Key, StringComparer.Ordinal));
                Assert.Equal(new[] { Boot, Defense, Deflector, Guide, Guard }.OrderBy(id => id, StringComparer.Ordinal), bom.Keys.OrderBy(id => id, StringComparer.Ordinal));
            }

            // As in a Dinámico: the guard is made 4" longer than it is drawn, and each length is a line of its own.
            var lines = PickTowerBom.Build(Example() with { Construction = construction }, PickTowerTestKit.Catalog).Components.Where(component => component.Category == SelectiveBomBuilder.Safety).ToList();
            Assert.Equal((4, 204.0), lines.Where(line => IdOf(line) == Guard).Select(line => (line.Quantity, line.Length)).Single());
            Assert.Equal(new[] { 12.0, 36.0 }, lines.Where(line => IdOf(line) == Defense).Select(line => line.Length).OrderBy(length => length));
            // The table of the structure counts them too.
            var table = PickTowerBom.StructureRows(Plans(Example() with { Construction = construction }));
            Assert.Equal(lines.Select(line => line.Description + "|" + line.Quantity).OrderBy(line => line, StringComparer.Ordinal),
                table.Where(line => line[0] == SelectiveBomBuilder.Safety).Select(line => line[1] + "|" + line[3]).OrderBy(line => line, StringComparer.Ordinal));
        }

        [Fact]
        public void TwoFrontsWithTheSameCutHaveTheSameSafetyInIt()
        {
            foreach (var rack in new[]
            {
                Example(), PickTowerTestKit.Full() with { Safety = Example().Safety },
                Only(Example(), Deflector, one => one.Side = SafetySide.Right),
                With(Example(), safety => RackCad.Application.VentanaRackCad.RackCadSafetyEdit.SetDesviador(Of(safety, Deflector), 4, 2, false)),
                With(Example(), safety => Of(safety, Defense).DefensaPosts.Add(new SafetyPostDefense { PostIndex = 5, ExitLength = 50, EntranceAuto = true })),
                With(Example(), safety => Of(safety, Guide).GuiaEntradaOffCells.Add(new SelectiveGridCell { Frente = 4, Level = 3 })),
                With(Example(), safety => Of(safety, Boot).Bota.Posts.Add(new BootPostPlacement { PostIndex = 5, Placement = BootPlacement.None })),
                With(Example(), safety => PickTowerSafetyRules.SetGuard(Of(safety, Guard), Example(), 5, SafetySide.Both)),
            })
            {
                var plans = Plans(rack);
                var cuts = PickTowerViews.CutsOf(rack);
                foreach (var fronts in cuts)
                {
                    static string[] Text(HeaderRunPlan plan) => plan.Flatten().Instances
                        .Select(piece => piece.Role + Place(piece).ToString()).OrderBy(text => text, StringComparer.Ordinal).ToArray();
                    var first = Text(plans.Section(fronts[0]));
                    Assert.All(fronts, front => Assert.Equal(first, Text(plans.Section(front))));
                }

                // What is drawn in no cut would be in no lateral: every line of the tower but the last is the one of a cut.
                Assert.Equal(rack.Fronts.Count(front => front.Use != PickTowerFrontUse.Blank), cuts.Sum(fronts => fronts.Count));
            }

            // One thing of its own on one post: one more cut.
            var before = PickTowerViews.CutsOf(Example()).Count;
            Assert.Equal(before + 1, PickTowerViews.CutsOf(With(Example(), safety => Of(safety, Defense).DefensaPosts.Add(new SafetyPostDefense { PostIndex = 4, ExitLength = 50, EntranceAuto = true }))).Count);
        }

        // ------------------------------------------------------------------ the old towers, and the levels

        [Fact]
        public void ATowerSavedBeforeHasNoSafetyAndDrawsAsItDid()
        {
            var old = PickTowerExample.Create();
            Assert.Empty(old.Safety);
            Assert.DoesNotContain("SafetySelections", PickTowerDesign.JsonOf(old));
            var read = PickTowerDesign.Read(PickTowerDesign.JsonOf(old)).PickTower;
            Assert.Empty(read.Safety);
            Assert.Equal(5, PickTowerViews.CutsOf(read).Count);
            foreach (var key in PickTowerViews.KeysOf(read))
                Assert.DoesNotContain(PickTowerViews.Build(Plans(read), key).Plan.Flatten().Instances, piece => piece.Role == HeaderBlockRole.Safety);
            Assert.DoesNotContain(PickTowerBom.Build(read, PickTowerTestKit.Catalog).Components, component => component.Category == SelectiveBomBuilder.Safety);

            // And the safety goes there and back.
            var saved = PickTowerDesign.JsonOf(Example());
            Assert.Equal(saved, PickTowerDesign.JsonOf(PickTowerDesign.Read(saved).PickTower));
            Assert.Equal(Plans(Example()).Safety.Pieces, Plans(PickTowerDesign.Read(saved).PickTower).Safety.Pieces);
        }

        [Fact]
        public void WithoutALevelWhatWasWrittenForTheOnesOverItGoesDownWithThem()
        {
            var rack = With(Example(), safety =>
            {
                RackCad.Application.VentanaRackCad.RackCadSafetyEdit.SetDesviador(Of(safety, Deflector), 4, 1, false);
                RackCad.Application.VentanaRackCad.RackCadSafetyEdit.SetDesviador(Of(safety, Deflector), 4, 2, false);
                RackCad.Application.VentanaRackCad.RackCadSafetyEdit.SetDesviador(Of(safety, Deflector), 6, 0, false);
                Of(safety, Guide).GuiaEntradaOffCells.Add(new SelectiveGridCell { Frente = 4, Level = 3 });
            });
            var less = PickTowerEditing.WithLevelRemoved(rack, 1);
            Assert.Equal(new[] { (4, 1), (6, 0) }, Of(less.Safety, Deflector).DesviadorOffCells.Select(cell => (cell.Frente, cell.Level)).OrderBy(cell => cell));
            Assert.Equal(new[] { (4, 2) }, Of(less.Safety, Guide).GuiaEntradaOffCells.Select(cell => (cell.Frente, cell.Level)));
            Assert.Equal(3, Of(rack.Safety, Deflector).DesviadorOffCells.Count); // the one before is another tower
        }
    }
}
