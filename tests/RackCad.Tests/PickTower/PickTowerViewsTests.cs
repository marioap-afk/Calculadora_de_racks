using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.PickTower;
using RackCad.Domain.Systems.PickTower;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 (Lote 2): the views of a tower along its length: the width of a front and its rules, the face of each outer block, the plan of
    /// each level, the table of positions and the sheet that lays the chosen views out from left to right.
    /// </summary>
    public class PickTowerViewsTests
    {
        private const double Tolerance = 1e-9;

        private static PickTowerLane Lane(PickTowerLaneType type, int positions) => new PickTowerLane(type, positions);

        private static PickTowerLevel Level(double elevation, PickTowerLane left, PickTowerLane right, double depth = 49) =>
            new PickTowerLevel(elevation, depth, left, right);

        // Two blocks of 196", a tunnel of 292" (87" clear, beam of 14": top at 101"), 20 fronts of 45", a load of 60".
        private static PickTowerSection Tower(params PickTowerLevel[] levels) =>
            new PickTowerSection("Torre", 20, 60, 196, 292, 87, 14, 196, levels);

        private static List<string> Errors(PickTowerSection section) =>
            PickTowerRules.Check(section).Where(i => i.IsError).Select(i => i.Text).ToList();

        private static IEnumerable<PickTowerCurve> Of(PickTowerSchematic view, PickTowerSchematicRole role) => view.Curves.Where(c => c.Role == role);

        private static (double MinX, double MinY, double MaxX, double MaxY) BoxOf(PickTowerCurve curve) =>
            (curve.Points.Min(p => p.X), curve.Points.Min(p => p.Y), curve.Points.Max(p => p.X), curve.Points.Max(p => p.Y));

        private static PickTowerText TextOf(PickTowerSchematic view, string text) => Assert.Single(view.Texts, t => t.Text == text);

        // ================================================================ the width of a front

        [Fact]
        public void TheExampleHasFrontsOf45InchesAndIsNineHundredLong()
        {
            var example = PickTowerExample.Create();

            Assert.Equal(PickTowerSection.DefaultFrontWidth, example.FrontWidth);
            Assert.Equal(45, example.FrontWidth);
            Assert.Equal(900, example.Length);
        }

        public static TheoryData<string, PickTowerSection, string> FrontErrors()
        {
            var good = PickTowerExample.Create();
            return new TheoryData<string, PickTowerSection, string>
            {
                { "ancho cero", good with { FrontWidth = 0 }, "Ancho de frente: debe ser mayor que 0." },
                { "ancho negativo", good with { FrontWidth = -45 }, "Ancho de frente: debe ser mayor que 0." },
                { "ancho infinito", good with { FrontWidth = double.PositiveInfinity }, "Ancho de frente: debe ser mayor que 0." },
                { "ancho absurdo", good with { FrontWidth = 20001 }, "Ancho de frente: como máximo 20000\"." },
                { "torre muy larga", good with { Fronts = 500 }, "Largo de la torre: 500 frentes de 45\" miden 22500\"; como máximo 20000\"." },
                { "demasiados frentes", good with { Fronts = 501 }, "Frentes: como máximo 500." },
            };
        }

        [Theory]
        [MemberData(nameof(FrontErrors))]
        public void TheWidthOfAFrontAndTheLengthOfTheTowerHaveTheirRules(string why, PickTowerSection section, string error)
        {
            Assert.False(string.IsNullOrEmpty(why));
            Assert.Equal(new[] { error }, Errors(section));
        }

        [Fact]
        public void TheLongestTowerThatFitsIsValid()
        {
            Assert.Empty(Errors(PickTowerExample.Create() with { Fronts = 444 }));
            Assert.Empty(Errors(PickTowerExample.Create() with { Fronts = 400, FrontWidth = 50 }));
        }

        // ================================================================ the faces

        [Fact]
        public void EachFaceSaysWhatTheLaneOfEachLevelDoesThere()
        {
            var example = PickTowerExample.Create();
            var levels = example.Levels;

            Assert.Equal("Dinámico 4 · carga", PickTowerFaceBuilder.LaneAt(example, levels[0], leftFace: true).Text);
            Assert.Equal("Dinámico 4 · carga", PickTowerFaceBuilder.LaneAt(example, levels[0], leftFace: false).Text);
            Assert.Equal("Push Back 6 · carga y descarga", PickTowerFaceBuilder.LaneAt(example, levels[1], leftFace: true).Text);
            Assert.Equal("Dinámico 13 · carga", PickTowerFaceBuilder.LaneAt(example, levels[3], leftFace: true).Text);
            // 13 × 49" = 637", short of the 684" of the tower: it does not reach the right face.
            Assert.Equal("sin carril en esta cara", PickTowerFaceBuilder.LaneAt(example, levels[3], leftFace: false).Text);
            Assert.False(PickTowerFaceBuilder.LaneAt(example, levels[3], leftFace: false).Reaches);
        }

        [Fact]
        public void ALaneThatCrossesTheTowerIsUnloadedAtTheOtherFaceUnlessItIsAPushBack()
        {
            // 12 × 57" = 684": the whole depth of the tower.
            var tower = Tower(Level(6, Lane(PickTowerLaneType.Dynamic, 4), Lane(PickTowerLaneType.Dynamic, 4)),
                Level(245, Lane(PickTowerLaneType.Dynamic, 12), PickTowerLane.Empty, 57),
                Level(315, PickTowerLane.Empty, Lane(PickTowerLaneType.PushBack, 12), 57),
                Level(385, Lane(PickTowerLaneType.PickCell, 12), PickTowerLane.Empty, 57));
            Assert.True(PickTowerRules.IsValid(tower));

            var through = PickTowerFaceBuilder.LaneAt(tower, tower.Levels[1], leftFace: false);
            Assert.Equal(PickTowerFaceUse.Unload, through.Use);
            Assert.Equal("Dinámico 12 · descarga", through.Text);
            Assert.Equal(PickTowerFaceUse.Back, PickTowerFaceBuilder.LaneAt(tower, tower.Levels[2], leftFace: true).Use);
            Assert.Equal("Push Back 12 · fondo del carril", PickTowerFaceBuilder.LaneAt(tower, tower.Levels[2], leftFace: true).Text);
            Assert.Equal(PickTowerFaceUse.Unload, PickTowerFaceBuilder.LaneAt(tower, tower.Levels[3], leftFace: false).Use);
            Assert.Equal(PickTowerFaceUse.Load, PickTowerFaceBuilder.LaneAt(tower, tower.Levels[3], leftFace: true).Use);
        }

        [Fact]
        public void TheLeftFaceHasAPostPerEdgeAndAPalletPerFrontOfEveryLevelThatReachesIt()
        {
            var example = PickTowerExample.Create();
            var face = PickTowerFaceBuilder.Build(example, PickTowerViewKind.LeftFace);

            Assert.Equal(PickTowerViewKind.LeftFace, face.View);
            Assert.Equal("Cara izquierda", face.Caption);
            Assert.Equal("_CARA_IZQUIERDA", face.BlockSuffix);
            Assert.Same(example, face.Section);
            Assert.Equal("Torre 1: cara izquierda · 20 frentes de 45\"", face.Title);
            Assert.Equal(21, Of(face, PickTowerSchematicRole.Post).Count());
            // The four levels reach the left face: a beam each and 20 pallets each.
            Assert.Equal(4, Of(face, PickTowerSchematicRole.Bed).Count());
            Assert.Equal(80, Of(face, PickTowerSchematicRole.Pallet).Count());
            TextOf(face, "Largo 900\" (20 frentes de 45\")");
            TextOf(face, "45\"");
            foreach (var number in new[] { "N1", "N2", "N3", "N4" }) TextOf(face, number);
        }

        [Fact]
        public void TheRightFaceLeavesOutALevelWhoseLaneDoesNotReachIt()
        {
            var face = PickTowerFaceBuilder.Build(PickTowerExample.Create(), PickTowerViewKind.RightFace);

            Assert.Equal("Torre 1: cara derecha · 20 frentes de 45\"", face.Title);
            Assert.Equal("_CARA_DERECHA", face.BlockSuffix);
            Assert.Equal(3, Of(face, PickTowerSchematicRole.Bed).Count());
            Assert.Equal(60, Of(face, PickTowerSchematicRole.Pallet).Count());
            var n4 = TextOf(face, "sin carril en esta cara");
            Assert.Equal(245 + 30, n4.Position.Y, 6);
            Assert.DoesNotContain(Of(face, PickTowerSchematicRole.Pallet), p => BoxOf(p).MinY >= 245 - Tolerance);
        }

        [Fact]
        public void EveryPalletOfAFaceStaysInsideItsFrontAndClearOfThePosts()
        {
            foreach (var width in new[] { 45.0, 4.0, 1.0 })
            {
                var section = PickTowerExample.Create() with { FrontWidth = width, Fronts = 7 };
                var face = PickTowerFaceBuilder.Build(section, PickTowerViewKind.LeftFace);
                var posts = Of(face, PickTowerSchematicRole.Post).Select(BoxOf).ToList();
                foreach (var pallet in Of(face, PickTowerSchematicRole.Pallet).Select(BoxOf))
                {
                    var front = Math.Floor((pallet.MinX + pallet.MaxX) / 2 / width);
                    Assert.True(pallet.MinX > front * width - Tolerance && pallet.MaxX < (front + 1) * width + Tolerance, "front " + front + " at " + width);
                    Assert.True(pallet.MaxX > pallet.MinX, "an empty pallet at " + width);
                    Assert.DoesNotContain(posts, post => post.MinX < pallet.MaxX - Tolerance && pallet.MinX < post.MaxX - Tolerance);
                }

                // The posts stay inside the tower: the two ends do not stick out.
                Assert.True(posts.Min(p => p.MinX) >= -Tolerance);
                Assert.True(posts.Max(p => p.MaxX) <= section.Length + Tolerance);
            }
        }

        [Fact]
        public void AFaceRefusesASectionWithErrorsAndAViewThatIsNotAFace()
        {
            Assert.Throws<ArgumentException>(() => PickTowerFaceBuilder.Build(PickTowerExample.Create() with { Fronts = 0 }, PickTowerViewKind.LeftFace));
            Assert.Throws<ArgumentOutOfRangeException>(() => PickTowerFaceBuilder.Build(PickTowerExample.Create(), PickTowerViewKind.Plan));
        }

        // ================================================================ the plans

        [Fact]
        public void ThePlanOfTheFloorLevelHasACellPerPositionAndTheTunnelBetweenItsBlocks()
        {
            var example = PickTowerExample.Create();
            var plan = PickTowerPlanBuilder.Build(example, 1);

            Assert.Equal(PickTowerViewKind.Plan, plan.View);
            Assert.Equal(1, plan.Level);
            Assert.Equal("Planta del nivel 1", plan.Caption);
            Assert.Equal("_PLANTA_N1", plan.BlockSuffix);
            Assert.Equal("Torre 1: planta del nivel 1 (6\") · 160 posiciones", plan.Title);

            // The tower and the edges of its blocks.
            var outline = Of(plan, PickTowerSchematicRole.Outline).ToList();
            Assert.Equal(3, outline.Count);
            Assert.Equal((0.0, 0.0, 684.0, 900.0), BoxOf(outline[0]));
            Assert.Equal((196.0, 0.0, 196.0, 900.0), BoxOf(outline[1]));
            Assert.Equal((488.0, 0.0, 488.0, 900.0), BoxOf(outline[2]));

            // Two lanes of four positions: their outline, three lines between positions and nineteen between fronts each.
            var beds = Of(plan, PickTowerSchematicRole.Bed).Select(BoxOf).ToList();
            Assert.Equal(new[] { (0.0, 0.0, 196.0, 900.0), (488.0, 0.0, 684.0, 900.0) }, beds);
            var lines = Of(plan, PickTowerSchematicRole.Pallet).Select(BoxOf).ToList();
            Assert.Equal(2 * (3 + 19), lines.Count);
            Assert.Equal(new[] { 49.0, 98, 147 }, lines.Where(l => l.MaxX <= 196 && l.MinX == l.MaxX).Select(l => l.MinX).OrderBy(x => x));
            Assert.Equal(new[] { 537.0, 586, 635 }, lines.Where(l => l.MinX >= 488 && l.MinX == l.MaxX).Select(l => l.MinX).OrderBy(x => x));
            Assert.Equal(Enumerable.Range(1, 19).Select(j => j * 45.0), lines.Where(l => l.MinX == 0 && l.MinY == l.MaxY).Select(l => l.MinY).OrderBy(y => y));

            TextOf(plan, "Túnel de picking");
            TextOf(plan, "Largo 900\"");
            TextOf(plan, "20 frentes de 45\"");
            TextOf(plan, "Fondo total 684\"");
            // Arrows above the plan, one per lane, one head each (Dinámico).
            var arrows = Of(plan, PickTowerSchematicRole.Arrow).ToList();
            Assert.Equal(4, arrows.Count);
            Assert.All(arrows, a => Assert.True(BoxOf(a).MinY > 900));
        }

        [Fact]
        public void APlanAboveTheBeamDrawsTheLanesThatCrossTheTunnelAndPushBackPointsBothWays()
        {
            var example = PickTowerExample.Create();

            var second = PickTowerPlanBuilder.Build(example, 2);
            Assert.Equal(new[] { (0.0, 0.0, 294.0, 900.0), (390.0, 0.0, 684.0, 900.0) }, Of(second, PickTowerSchematicRole.Bed).Select(BoxOf));
            Assert.DoesNotContain(second.Texts, t => t.Text == "Túnel de picking" || t.Text == "Sobre el túnel");
            Assert.Equal(2 + 4, Of(second, PickTowerSchematicRole.Arrow).Count());

            var top = PickTowerPlanBuilder.Build(example, 4);
            Assert.Equal(new[] { (0.0, 0.0, 637.0, 900.0) }, Of(top, PickTowerSchematicRole.Bed).Select(BoxOf));
            Assert.Equal("Torre 1: planta del nivel 4 (245\") · 260 posiciones", top.Title);

            // Above the beam with the lanes in their blocks: the level is over the tunnel.
            var over = Tower(Level(6, Lane(PickTowerLaneType.Dynamic, 4), Lane(PickTowerLaneType.Dynamic, 4)),
                Level(105, Lane(PickTowerLaneType.PushBack, 3), Lane(PickTowerLaneType.PushBack, 3)));
            TextOf(PickTowerPlanBuilder.Build(over, 2), "Sobre el túnel");
        }

        [Fact]
        public void APlanDrawsALinePerPositionAndPerFrontNotABoxPerPallet()
        {
            var longest = PickTowerExample.Create() with { Fronts = 444 };
            var plan = PickTowerPlanBuilder.Build(longest, 1);

            Assert.DoesNotContain(Of(plan, PickTowerSchematicRole.Pallet), c => c.IsClosed);
            Assert.Equal(2 * (3 + 443), Of(plan, PickTowerSchematicRole.Pallet).Count());
        }

        [Fact]
        public void APlanRefusesALevelThatDoesNotExist()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PickTowerPlanBuilder.Build(PickTowerExample.Create(), 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => PickTowerPlanBuilder.Build(PickTowerExample.Create(), 5));
        }

        // ================================================================ the table of positions

        [Fact]
        public void TheTableHasARowPerLevelAndSideThenPerTypeAndTheTotal()
        {
            var rows = PickTowerTableBuilder.Rows(PickTowerExample.Create());

            Assert.Equal(new[] { "Nivel", "Elevación", "Lado", "Tipo", "Frentes", "Fondo", "Total" }, PickTowerTableBuilder.Heads);
            Assert.Equal(10, rows.Count);
            Assert.Equal(new[] { "N1", "6\"", "Izquierda", "Dinámico", "20", "4", "80" }, rows[0]);
            Assert.Equal(new[] { "N1", "6\"", "Derecha", "Dinámico", "20", "4", "80" }, rows[1]);
            Assert.Equal(new[] { "N2", "105\"", "Izquierda", "Push Back", "20", "6", "120" }, rows[2]);
            Assert.Equal(new[] { "N4", "245\"", "Izquierda", "Dinámico", "20", "13", "260" }, rows[6]);
            Assert.Equal(new[] { "Total", "", "", "Dinámico", "", "", "420" }, rows[7]);
            Assert.Equal(new[] { "Total", "", "", "Push Back", "", "", "480" }, rows[8]);
            Assert.Equal(new[] { "Total", "", "", "Toda la torre", "", "", "900" }, rows[9]);
        }

        [Fact]
        public void ALevelWithNoLaneGetsOneRowThatSaysSoAndBigTotalsHaveTheirSeparator()
        {
            var tower = Tower(Level(6, Lane(PickTowerLaneType.Dynamic, 4), PickTowerLane.Empty), Level(105, PickTowerLane.Empty, PickTowerLane.Empty))
                with { Fronts = 400 };
            var rows = PickTowerTableBuilder.Rows(tower);

            Assert.Equal(new[] { "N1", "6\"", "Izquierda", "Dinámico", "400", "4", "1,600" }, rows[0]);
            Assert.Equal(new[] { "N2", "105\"", "—", "Sin carriles", "400", "0", "0" }, rows[1]);
            Assert.Equal(new[] { "Total", "", "", "Toda la torre", "", "", "1,600" }, rows[rows.Count - 1]);
        }

        [Fact]
        public void TheTableDrawsItsGridAndEachTextInsideItsCell()
        {
            var table = PickTowerTableBuilder.Build(PickTowerExample.Create());

            Assert.Equal(PickTowerViewKind.Table, table.View);
            Assert.Equal("Tabla de posiciones", table.Caption);
            Assert.Equal("_POSICIONES", table.BlockSuffix);
            Assert.Equal("Torre 1: posiciones por nivel · 900 posiciones", table.Title);

            var lines = Of(table, PickTowerSchematicRole.Table).Select(BoxOf).ToList();
            var rows = lines.Where(l => l.MinY == l.MaxY).ToList();
            var columns = lines.Where(l => l.MinX == l.MaxX).ToList();
            Assert.Equal(11 + 1, rows.Count);
            Assert.Equal(7 + 1, columns.Count);
            var height = 11 * PickTowerTableBuilder.RowHeight;
            Assert.Equal(height, rows.Max(r => r.MaxY), 6);
            Assert.Equal(0, rows.Min(r => r.MinY), 6);

            // Review of Lote 2: each text fits its cell even when every character is a whole text height wide (txt.shx), with room on each
            // side; the 0.8 of the other views would not catch a cell sized too tight.
            var edges = columns.Select(c => c.MinX).OrderBy(x => x).ToList();
            foreach (var text in table.Texts.Where(t => t.Text != table.Title))
            {
                var width = text.Text.Length * text.Height * 1.0;
                var cell = edges.Zip(edges.Skip(1), (a, b) => (a, b)).Single(c => c.a < text.Position.X && text.Position.X < c.b);
                Assert.True(text.Position.X - width / 2 >= cell.a + 5.9 && text.Position.X + width / 2 <= cell.b - 5.9, text.Text);
                Assert.InRange(text.Position.Y, 0, height);
            }

            Assert.Equal(7 + 7 * 7 + 3 * 3, table.Texts.Count - 1);
        }

        // ================================================================ the sheet

        [Fact]
        public void TheSheetHasEveryViewInItsOrder()
        {
            var example = PickTowerExample.Create();
            var views = PickTowerSheetBuilder.Views(example);

            Assert.Equal(new[] { "Lateral (corte)", "Cara izquierda", "Cara derecha", "Planta del nivel 1", "Planta del nivel 2", "Planta del nivel 3",
                "Planta del nivel 4", "Tabla de posiciones", "Piezas de la estructura" }, views.Select(v => v.Caption));
            Assert.All(views, v => Assert.Same(example, v.Section));
            Assert.Equal(views.Count, views.Select(v => v.BlockSuffix).Distinct().Count());
            Assert.Equal(string.Empty, views[0].BlockSuffix);
            Assert.All(views, v => Assert.All(v.Curves.SelectMany(c => c.Points), p => Assert.True(double.IsFinite(p.X) && double.IsFinite(p.Y))));
        }

        [Fact]
        public void TheSheetLaysTheViewsOutFromLeftToRightWithoutOverlapping()
        {
            var sheet = PickTowerSheetBuilder.Build(PickTowerExample.Create(), PickTowerViewSet.All);

            Assert.Equal(9, sheet.Views.Count);
            Assert.Equal(0, sheet.Views[0].OffsetX);
            Assert.Equal(900, sheet.Count.Total);
            for (var i = 1; i < sheet.Views.Count; i++)
            {
                var before = sheet.Views[i - 1];
                var after = sheet.Views[i];
                var gap = after.OffsetX + after.Schematic.Bounds().MinX - (before.OffsetX + before.Schematic.Bounds().MaxX);
                Assert.Equal(PickTowerSheetBuilder.Gap, gap, 6);
            }
        }

        [Fact]
        public void TheSheetTakesOnlyTheGroupsChosenAndTheFirstGoesAtThePoint()
        {
            var example = PickTowerExample.Create();

            var some = PickTowerSheetBuilder.Build(example, PickTowerViewSet.Faces | PickTowerViewSet.Table);
            Assert.Equal(new[] { PickTowerViewKind.LeftFace, PickTowerViewKind.RightFace, PickTowerViewKind.Table }, some.Views.Select(v => v.Schematic.View));
            Assert.Equal(0, some.Views[0].OffsetX);

            Assert.Equal(new[] { 1, 2, 3, 4 }, PickTowerSheetBuilder.Build(example, PickTowerViewSet.Plans).Views.Select(v => v.Schematic.Level));
            Assert.Empty(PickTowerSheetBuilder.Build(example, PickTowerViewSet.None).Views);
            Assert.Equal(PickTowerViewSet.Faces, PickTowerSheetBuilder.SetOf(PickTowerViewKind.RightFace));
        }

        [Fact]
        public void TheSheetRefusesAViewOfAnotherSection()
        {
            var example = PickTowerExample.Create();
            var foreign = PickTowerSchematicBuilder.Build(PickTowerExample.Create());

            Assert.Throws<ArgumentException>(() => PickTowerSheetBuilder.Arrange(example, new[] { foreign }));
            Assert.Throws<ArgumentException>(() => PickTowerSheetBuilder.Views(example with { Fronts = 0 }));
        }

        // ================================================================ review of Lote 2

        [Fact]
        public void TheBlockNamesKeepTheSuffixOfTheViewWhenTheNameOfTheTowerIsCut()
        {
            var longName = PickTowerExample.Create() with { Name = new string('x', 300) };
            var sheet = PickTowerSheetBuilder.Build(longName, PickTowerViewSet.All);
            var names = sheet.Views.Select(v => PickTowerBlockNames.Suggest(v.Schematic)).ToList();

            foreach (var (view, name) in sheet.Views.Zip(names, (v, n) => (v, n)))
            {
                Assert.EndsWith(view.Schematic.BlockSuffix, name, StringComparison.Ordinal);
                Assert.Equal(PickTowerBlockNames.HeadLength + view.Schematic.BlockSuffix.Length, name.Length);
                Assert.StartsWith(PickTowerBlockNames.Prefix + "xxx", name, StringComparison.Ordinal);
                Assert.True(name.Length + "_999".Length <= 255, name);
            }

            Assert.Equal(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.Equal("RACKCAD_TORRE_Torre_1", PickTowerBlockNames.Suggest(PickTowerSchematicBuilder.Build(PickTowerExample.Create())));
            Assert.Equal("RACKCAD_TORRE_Torre_N_1_CARA_IZQUIERDA",
                PickTowerBlockNames.Suggest(PickTowerFaceBuilder.Build(PickTowerExample.Create() with { Name = "Torre Ñ 1" }, PickTowerViewKind.LeftFace)));
        }

        [Fact]
        public void TheViewsOfOneInsertionShareOneNumberWhenANameIsTaken()
        {
            var wanted = new[] { "T", "T_CARA_IZQUIERDA", "T_POSICIONES" };

            Assert.Equal(wanted, PickTowerBlockNames.Reserve(wanted, _ => false));

            // Only the lateral of an earlier insertion is there: every view takes «_2», not just the lateral.
            var drawing = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "t" };
            Assert.Equal(new[] { "T_2", "T_CARA_IZQUIERDA_2", "T_POSICIONES_2" }, PickTowerBlockNames.Reserve(wanted, drawing.Contains));

            // «_2» is taken for one view only: all of them go to «_3».
            drawing.Add("T_POSICIONES_2");
            Assert.Equal(new[] { "T_3", "T_CARA_IZQUIERDA_3", "T_POSICIONES_3" }, PickTowerBlockNames.Reserve(wanted, drawing.Contains));

            Assert.Throws<ArgumentException>(() => PickTowerBlockNames.Reserve(new[] { "T", "t" }, _ => false));
        }

        [Fact]
        public void TheLargestTowerTheRulesAllowDrawsFiniteViewsInPlace()
        {
            // 444 fronts of 45" (19,980" long), 20 levels: the floor one in the blocks, the rest over the beam, as deep as the tower allows.
            var levels = new List<PickTowerLevel> { Level(6, Lane(PickTowerLaneType.Dynamic, 4), Lane(PickTowerLaneType.Dynamic, 4)) };
            for (var i = 1; i < PickTowerRules.MaxLevels; i++)
                levels.Add(i % 2 == 0
                    ? Level(105 + (i - 1) * 70, Lane(PickTowerLaneType.Dynamic, 13), PickTowerLane.Empty)
                    : Level(105 + (i - 1) * 70, Lane(PickTowerLaneType.PushBack, 6), Lane(PickTowerLaneType.PushBack, 6)));
            var section = Tower(levels.ToArray()) with { Fronts = 444 };
            Assert.Empty(Errors(section));

            var sheet = PickTowerSheetBuilder.Build(section, PickTowerViewSet.All);
            Assert.Equal(1 + 2 + PickTowerRules.MaxLevels + 2, sheet.Views.Count);
            foreach (var view in sheet.Views)
            {
                var (minX, minY, maxX, maxY) = view.Schematic.Bounds();
                foreach (var value in new[] { minX, minY, maxX, maxY, view.OffsetX }) Assert.True(double.IsFinite(value), view.Schematic.Caption);
                Assert.InRange(maxY - minY, 0, section.Length + 200);
                Assert.True(view.Schematic.Curves.All(c => c.Points.All(p => double.IsFinite(p.X) && double.IsFinite(p.Y))), view.Schematic.Caption);
                Assert.True(view.Schematic.Texts.All(t => double.IsFinite(t.Position.X) && double.IsFinite(t.Position.Y) && t.Height > 0), view.Schematic.Caption);
            }

            // The plan of a level over the beam is as long as the tower: its outline from 0 to the length.
            var plan = sheet.Views.Single(v => v.Schematic.View == PickTowerViewKind.Plan && v.Schematic.Level == 2).Schematic;
            Assert.Equal(section.Length, Of(plan, PickTowerSchematicRole.Outline).Max(c => BoxOf(c).MaxY), 6);
            var names = sheet.Views.Select(v => PickTowerBlockNames.Suggest(v.Schematic)).ToList();
            Assert.Equal(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }
    }
}
