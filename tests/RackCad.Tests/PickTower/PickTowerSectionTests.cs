using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.PickTower;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 (Lote 1): the cross-section of a picking tower: its rules (contract §8), its count of positions, how the page reads and writes its
    /// numbers, its lateral schematic and the pure rules of the door of the page «Torre de picking».
    /// </summary>
    public class PickTowerSectionTests
    {
        private static PickTowerLane Lane(PickTowerLaneType type, int positions) => new PickTowerLane(type, positions);

        private static PickTowerLevel Level(double elevation, PickTowerLane left, PickTowerLane right, double depth = 49) =>
            new PickTowerLevel(elevation, depth, left, right);

        // Two blocks of 196", a tunnel of 292" (87" clear, beam of 14": top at 101"), 20 fronts, a load of 60".
        private static PickTowerSection Tower(params PickTowerLevel[] levels) =>
            new PickTowerSection("Torre", 20, 60, 196, 292, 87, 14, 196, levels);

        private static PickTowerSection With(PickTowerSection section, Func<PickTowerSection, PickTowerSection> change) => change(section);

        private static List<string> Errors(PickTowerSection section) =>
            PickTowerRules.Check(section).Where(i => i.IsError).Select(i => i.Text).ToList();

        private static List<string> Warnings(PickTowerSection section) =>
            PickTowerRules.Check(section).Where(i => !i.IsError).Select(i => i.Text).ToList();

        // ================================================================ the example

        [Fact]
        public void TheExampleIsValidWithNoWarning()
        {
            var example = PickTowerExample.Create();

            Assert.Empty(PickTowerRules.Check(example));
            Assert.True(PickTowerRules.IsValid(example));
            Assert.Equal(4, example.Levels.Count);
            Assert.Equal(684, example.TotalDepth);
            Assert.Equal(101, example.TunnelTop);
        }

        // ================================================================ the rules of the tower

        public static TheoryData<string, PickTowerSection, string> TowerErrors()
        {
            var level = Level(6, Lane(PickTowerLaneType.Dynamic, 4), PickTowerLane.Empty);
            var good = Tower(level);
            return new TheoryData<string, PickTowerSection, string>
            {
                { "sin frentes", good with { Fronts = 0 }, "Frentes: pon al menos 1 frente." },
                { "demasiados frentes", good with { Fronts = PickTowerRules.MaxFronts + 1 }, "Frentes: como máximo 500." },
                { "sin alto de carga", good with { LoadHeight = 0 }, "Alto de la carga: debe ser mayor que 0." },
                { "alto de carga no numérico", good with { LoadHeight = double.NaN }, "Alto de la carga: debe ser mayor que 0." },
                { "bloque izquierdo negativo", good with { LeftBlockDepth = -1 }, "Fondo del bloque izquierdo: no puede ser negativo." },
                { "bloque derecho negativo", good with { RightBlockDepth = -1 }, "Fondo del bloque derecho: no puede ser negativo." },
                { "sin bloques", Tower(Level(6, PickTowerLane.Empty, PickTowerLane.Empty)) with { LeftBlockDepth = 0, RightBlockDepth = 0 },
                    "La torre necesita fondo en al menos uno de los dos bloques." },
                { "túnel sin ancho", good with { TunnelWidth = 0 }, "Ancho del túnel: debe ser mayor que 0." },
                { "túnel sin alto", good with { TunnelClearHeight = 0 }, "Alto libre del túnel: debe ser mayor que 0." },
                { "viga negativa", good with { TunnelBeamDepth = -2 }, "Peralte de la viga del túnel: no puede ser negativo." },
                { "sin niveles", Tower(), "Agrega al menos un nivel." },
                { "demasiados niveles", Tower(Enumerable.Range(0, PickTowerRules.MaxLevels + 1).Select(i => Level(6 + 70 * i, PickTowerLane.Empty, PickTowerLane.Empty)).ToArray()),
                    "Como máximo 20 niveles." },
                // Review of I-79 L01 (nit 6): an absurd length stops in the rules, before the count and the drawing.
                { "carga desmedida", good with { LoadHeight = 20001 }, "Alto de la carga: como máximo 20000\"." },
                { "bloque desmedido", good with { LeftBlockDepth = 1e308 }, "Fondo del bloque izquierdo: como máximo 20000\"." },
                { "bloque derecho desmedido", good with { RightBlockDepth = 20001 }, "Fondo del bloque derecho: como máximo 20000\"." },
                { "túnel desmedido", good with { TunnelWidth = 20001 }, "Ancho del túnel: como máximo 20000\"." },
                { "túnel desmedido de alto", good with { TunnelClearHeight = 20001 }, "Alto libre del túnel: como máximo 20000\"." },
                { "viga desmedida", good with { TunnelBeamDepth = 20001 }, "Peralte de la viga del túnel: como máximo 20000\"." },
            };
        }

        [Theory]
        [MemberData(nameof(TowerErrors))]
        public void EachRuleOfTheTowerSaysItsError(string caso, PickTowerSection section, string expected)
        {
            Assert.True(Errors(section).Contains(expected), caso + ": " + string.Join(" | ", Errors(section)));
            Assert.False(PickTowerRules.IsValid(section));
        }

        [Fact]
        public void ANullSectionIsAnError()
        {
            Assert.Equal(new[] { "No hay ningún corte que revisar." }, Errors(null));
        }

        // ================================================================ the rules of a level

        public static TheoryData<string, PickTowerLevel[], string> LevelErrors() => new TheoryData<string, PickTowerLevel[], string>
        {
            { "elevación negativa", new[] { Level(-1, Lane(PickTowerLaneType.Dynamic, 1), PickTowerLane.Empty) }, "Nivel 1: la elevación no puede ser negativa." },
            { "elevación que baja",
                new[] { Level(105, Lane(PickTowerLaneType.PushBack, 2), PickTowerLane.Empty), Level(6, Lane(PickTowerLaneType.Dynamic, 1), PickTowerLane.Empty) },
                "Nivel 2: la elevación (6\") debe ser mayor que la del nivel 1 (105\")." },
            { "elevación igual",
                new[] { Level(105, Lane(PickTowerLaneType.PushBack, 2), PickTowerLane.Empty), Level(105, Lane(PickTowerLaneType.PushBack, 2), PickTowerLane.Empty) },
                "Nivel 2: la elevación (105\") debe ser mayor que la del nivel 1 (105\")." },
            { "fondo por posición cero", new[] { Level(6, Lane(PickTowerLaneType.Dynamic, 1), PickTowerLane.Empty, depth: 0) },
                "Nivel 1: el fondo por posición debe ser mayor que 0." },
            { "posiciones sin tipo", new[] { Level(6, Lane(PickTowerLaneType.None, 3), PickTowerLane.Empty) },
                "Nivel 1, izquierda: hay posiciones sin tipo de carril; elige el tipo o pon 0." },
            { "carril sin posiciones", new[] { Level(6, PickTowerLane.Empty, Lane(PickTowerLaneType.PushBack, 0)) },
                "Nivel 1, derecha: pon cuántas posiciones de fondo tiene el carril." },
            { "demasiadas posiciones", new[] { Level(200, Lane(PickTowerLaneType.Dynamic, 101), PickTowerLane.Empty, depth: 1) },
                "Nivel 1, izquierda: como máximo 100 posiciones de fondo." },
            { "tipo que no existe", new[] { Level(6, Lane((PickTowerLaneType)42, 1), PickTowerLane.Empty) },
                "Nivel 1, izquierda: el tipo de carril no existe." },
            { "bajo la viga, la izquierda entra al túnel", new[] { Level(6, Lane(PickTowerLaneType.Dynamic, 5), PickTowerLane.Empty) },
                "Nivel 1, izquierda: 5 posiciones miden 245\" y el bloque izquierdo tiene 196\"; este nivel queda bajo la viga del túnel (6\" es menos que 101\") y no puede entrar al túnel." },
            { "bajo la viga, la derecha entra al túnel", new[] { Level(100, PickTowerLane.Empty, Lane(PickTowerLaneType.PickCell, 5)) },
                "Nivel 1, derecha: 5 posiciones miden 245\" y el bloque derecho tiene 196\"; este nivel queda bajo la viga del túnel (100\" es menos que 101\") y no puede entrar al túnel." },
            { "arriba, los dos carriles no caben", new[] { Level(105, Lane(PickTowerLaneType.PushBack, 7), Lane(PickTowerLaneType.PushBack, 7)) },
                "Nivel 1: los dos carriles juntos miden 686\" y la torre tiene 684\" de fondo." },
            { "elevación desmedida", new[] { Level(20001, Lane(PickTowerLaneType.Dynamic, 1), PickTowerLane.Empty) },
                "Nivel 1: la elevación no puede pasar de 20000\"." },
            { "fondo por posición desmedido", new[] { Level(6, Lane(PickTowerLaneType.Dynamic, 1), PickTowerLane.Empty, depth: 1e300) },
                "Nivel 1: el fondo por posición no puede pasar de 20000\"." },
        };

        [Theory]
        [MemberData(nameof(LevelErrors))]
        public void EachRuleOfALevelSaysItsError(string caso, PickTowerLevel[] levels, string expected)
        {
            var errors = Errors(Tower(levels));
            Assert.True(errors.Contains(expected), caso + ": " + string.Join(" | ", errors));
        }

        [Fact]
        public void ALevelErrorNamesItsLevel()
        {
            var issue = PickTowerRules.Check(Tower(Level(6, Lane(PickTowerLaneType.Dynamic, 1), PickTowerLane.Empty), Level(6, PickTowerLane.Empty, Lane(PickTowerLaneType.Dynamic, 1))))
                .Single(i => i.IsError);

            Assert.Equal(2, issue.Level);
        }

        [Fact]
        public void UnderTheBeamALaneThatFillsItsBlockExactlyFits()
        {
            // 4 × 49 = 196, exactly the block.
            Assert.True(PickTowerRules.IsValid(Tower(Level(6, Lane(PickTowerLaneType.Dynamic, 4), Lane(PickTowerLaneType.PickCell, 4)))));
        }

        [Fact]
        public void AtTheTopOfTheBeamALevelMayCrossTheTunnel()
        {
            // 101 is the top of the beam: a Dinámico of 13 (637") crosses the tunnel; 100 is under it and may not.
            Assert.True(PickTowerRules.IsValid(Tower(Level(101, Lane(PickTowerLaneType.Dynamic, 13), PickTowerLane.Empty))));
            Assert.False(PickTowerRules.IsValid(Tower(Level(100, Lane(PickTowerLaneType.Dynamic, 13), PickTowerLane.Empty))));
            Assert.True(PickTowerRules.IsUnderTunnelBeam(Tower(), Level(100, PickTowerLane.Empty, PickTowerLane.Empty)));
            Assert.False(PickTowerRules.IsUnderTunnelBeam(Tower(), Level(101, PickTowerLane.Empty, PickTowerLane.Empty)));
        }

        [Fact]
        public void AboveTheBeamTwoLanesThatFillTheTowerExactlyFit()
        {
            // 684 / 2 = 342 = 6 × 57.
            Assert.True(PickTowerRules.IsValid(Tower(Level(105, Lane(PickTowerLaneType.PushBack, 6), Lane(PickTowerLaneType.PushBack, 6), depth: 57))));
        }

        [Fact]
        public void AnEmptyLevelAndALoadThatReachesTheNextLevelAreWarningsThatDoNotStopTheInsertion()
        {
            var section = Tower(Level(6, Lane(PickTowerLaneType.Dynamic, 4), PickTowerLane.Empty), Level(40, PickTowerLane.Empty, PickTowerLane.Empty));

            Assert.Equal(new[] { "Nivel 1: la carga llega a 66\" y el nivel 2 está a 40\".", "Nivel 2: no tiene carriles." }, Warnings(section));
            Assert.Empty(Errors(section));
            Assert.True(PickTowerRules.IsValid(section));
        }

        [Fact]
        public void ATowerWithOnlyOneBlockIsValid()
        {
            var half = Tower(Level(6, Lane(PickTowerLaneType.Dynamic, 4), PickTowerLane.Empty)) with { RightBlockDepth = 0 };

            Assert.True(PickTowerRules.IsValid(half));
            Assert.False(PickTowerRules.IsValid(Tower(Level(6, PickTowerLane.Empty, Lane(PickTowerLaneType.Dynamic, 1))) with { RightBlockDepth = 0 }));
        }

        [Fact]
        public void TheLengthOfALaneIsItsPositionsTimesTheDepthOfOne()
        {
            var level = Level(6, Lane(PickTowerLaneType.Dynamic, 4), PickTowerLane.Empty, depth: 48.5);

            Assert.Equal(194, PickTowerRules.LaneLength(level, level.Left));
            Assert.Equal(0, PickTowerRules.LaneLength(level, level.Right));
            Assert.Equal(0, PickTowerRules.LaneLength(level, Lane(PickTowerLaneType.None, 3)));
        }

        // ================================================================ the count

        [Fact]
        public void TheCountOfTheExampleIsPerLevelPerTypePerFrontAndTotal()
        {
            var count = PickTowerCount.Of(PickTowerExample.Create());

            Assert.Equal(new[] { 8, 12, 12, 13 }, count.Levels.Select(l => l.PerFront).ToArray());
            Assert.Equal(new long[] { 160, 240, 240, 260 }, count.Levels.Select(l => l.Total).ToArray());
            Assert.Equal(45, count.PerFront);
            Assert.Equal(900, count.Total);
            Assert.Equal(new[] { (PickTowerLaneType.Dynamic, 420L), (PickTowerLaneType.PushBack, 480L) }, count.ByType.Select(t => (t.Type, t.Total)).ToArray());
            Assert.Equal("Dinámico: 420 · Push Back: 480", count.ByTypeText);
            Assert.Equal("Total de la torre: 900 posiciones (45 por frente × 20 frentes).", count.TotalText);
        }

        [Fact]
        public void TheLineOfALevelSaysItsLanesAndItsPositions()
        {
            var count = PickTowerCount.Of(PickTowerExample.Create());

            Assert.Equal("Nivel 1 (6\"): Dinámico 4 a la izquierda + Dinámico 4 a la derecha = 8 por frente × 20 frentes = 160 posiciones.", count.Levels[0].Text(20));
            Assert.Equal("Nivel 4 (245\"): Dinámico 13 a la izquierda = 13 por frente × 20 frentes = 260 posiciones.", count.Levels[3].Text(20));
            Assert.Equal("N2 · 105\" · Push Back 6 + Push Back 6 = 12 × 20 = 240", count.Levels[1].ShortText(20));
        }

        [Fact]
        public void AnEmptyLevelAndOneFrontAreSaidInTheSingular()
        {
            var section = Tower(Level(6, Lane(PickTowerLaneType.PickCell, 1), PickTowerLane.Empty), Level(105, PickTowerLane.Empty, PickTowerLane.Empty)) with { Fronts = 1 };
            var count = PickTowerCount.Of(section);

            Assert.Equal("Nivel 1 (6\"): Célula de picking 1 a la izquierda = 1 por frente × 1 frente = 1 posición.", count.Levels[0].Text(1));
            Assert.Equal("Nivel 2 (105\"): sin carriles.", count.Levels[1].Text(1));
            Assert.Equal("Total de la torre: 1 posición (1 por frente × 1 frente).", count.TotalText);
        }

        [Fact]
        public void ASideTheRulesRefuseCountsNothing()
        {
            var count = PickTowerCount.Of(Tower(Level(6, Lane(PickTowerLaneType.None, 3), Lane(PickTowerLaneType.Dynamic, -2))));

            Assert.Equal(0, count.Total);
            Assert.Empty(count.ByType);
            Assert.Equal(string.Empty, count.ByTypeText);
        }

        // ================================================================ the numbers of the page

        [Theory]
        [InlineData("196", 196)]
        [InlineData(" 196.5 ", 196.5)]
        [InlineData("196,5", 196.5)]
        [InlineData("36 5/16", 36.3125)]
        [InlineData("5/16", 0.3125)]
        [InlineData("48\"", 48)]
        [InlineData("48 in", 48)]
        [InlineData("-2", -2)]
        [InlineData("-5/16", -0.3125)]
        [InlineData("-0 5/16", -0.3125)]
        [InlineData("- 36 5/16", -36.3125)]
        public void ALengthIsReadInInches(string text, double expected)
        {
            Assert.True(PickTowerNumbers.TryParseLength(text, out var value));
            Assert.Equal(expected, value, 6);
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        [InlineData("abc")]
        [InlineData("1/0")]
        [InlineData("1,234.5")]
        [InlineData("3 /")]
        [InlineData("\"")]
        [InlineData("3 -5/16")]
        [InlineData("--5/16")]
        [InlineData("-36 -5/16")]
        [InlineData("-")]
        public void WhatIsNotALengthIsRefused(string text)
        {
            Assert.False(PickTowerNumbers.TryParseLength(text, out _));
        }

        [Fact]
        public void ACountIsAWholeNumber()
        {
            Assert.True(PickTowerNumbers.TryParseCount(" 20 ", out var fronts));
            Assert.Equal(20, fronts);
            Assert.False(PickTowerNumbers.TryParseCount("2.5", out _));
            Assert.False(PickTowerNumbers.TryParseCount("", out _));
            // A sign is read, so the rules say what is wrong with it («pon al menos 1 frente»), not «no es un número».
            Assert.True(PickTowerNumbers.TryParseCount("-3", out var negative));
            Assert.Equal(-3, negative);
        }

        [Fact]
        public void LengthsAndCountsAreWrittenAsThePageShowsThem()
        {
            Assert.Equal("196.5\"", PickTowerNumbers.Inches(196.5));
            Assert.Equal("36.31\"", PickTowerNumbers.Inches(36.3125));
            Assert.Equal("0", PickTowerNumbers.Plain(-0.001));
            Assert.Equal("1,234", PickTowerNumbers.Count(1234));
            Assert.Equal("Push Back", PickTowerNumbers.LaneTypeText(PickTowerLaneType.PushBack));
            Assert.Equal("Sin carril", PickTowerNumbers.LaneTypeText(PickTowerLaneType.None));
        }

        // ================================================================ the schematic

        [Fact]
        public void TheSchematicOfTheExampleDrawsTheStructureThePalletsAndTheArrows()
        {
            var section = PickTowerExample.Create();
            var schematic = PickTowerSchematicBuilder.Build(section);
            List<PickTowerCurve> Of(PickTowerSchematicRole role) => schematic.Curves.Where(c => c.Role == role).ToList();

            Assert.Same(section, schematic.Section);
            Assert.Single(Of(PickTowerSchematicRole.Floor));

            // Lote 3: the posts and the beam are pieces of the structure, placed as blocks, no longer curves of the lateral.
            Assert.Empty(Of(PickTowerSchematicRole.Post));
            Assert.Empty(Of(PickTowerSchematicRole.Beam));
            Assert.Equal(PickTowerStructure.Of(section).Pieces, schematic.Pieces);
            var edgePosts = schematic.Pieces.Where(p => p.Kind == PickTowerPieceKind.EdgePost).ToList();
            Assert.Equal(new double[] { 192, 488 }, edgePosts.Select(p => p.Corner.X).ToArray());
            Assert.All(edgePosts, p => Assert.Equal(305, p.Height)); // as high as the last load (245 + 60)
            var beam = Assert.Single(schematic.Pieces, p => p.Kind == PickTowerPieceKind.TunnelBeam);
            Assert.Equal((196.0, 87.0, 292.0, 14.0), (beam.Corner.X, beam.Corner.Y, beam.Width, beam.Height));

            // One box per position (45), one bed per lane (7), a shaft per lane and one head (Dinámico) or two (Push Back).
            Assert.Equal(45, Of(PickTowerSchematicRole.Pallet).Count);
            Assert.Equal(7, Of(PickTowerSchematicRole.Bed).Count);
            Assert.Equal(7 + 3 + 4 * 2, Of(PickTowerSchematicRole.Arrow).Count);
        }

        [Fact]
        public void TheLanesStartAtTheirLoadingFace()
        {
            var schematic = PickTowerSchematicBuilder.Build(PickTowerExample.Create());
            var beds = schematic.Curves.Where(c => c.Role == PickTowerSchematicRole.Bed).ToList();

            // Level 1: left 0..196, right 488..684 at 6"; level 4: the Dinámico of 13 runs 0..637 at 245".
            Assert.Contains(beds, b => b.Points[0] == new PickTowerPoint(0, 6) && b.Points[1] == new PickTowerPoint(196, 6));
            Assert.Contains(beds, b => b.Points[0] == new PickTowerPoint(488, 6) && b.Points[1] == new PickTowerPoint(684, 6));
            Assert.Contains(beds, b => b.Points[0] == new PickTowerPoint(0, 245) && b.Points[1] == new PickTowerPoint(637, 245));

            // The first pallet of the right lane of level 1 sits against the right face.
            Assert.Contains(schematic.Curves, c => c.Role == PickTowerSchematicRole.Pallet && Math.Abs(c.Points.Max(p => p.X) - 683) < 1e-9 && c.Points.Min(p => p.Y) == 6);
        }

        [Fact]
        public void TheArrowsPointWhereTheLoadRunsAndPushBackPointsBothWays()
        {
            var schematic = PickTowerSchematicBuilder.Build(PickTowerExample.Create());
            var arrows = schematic.Curves.Where(c => c.Role == PickTowerSchematicRole.Arrow).ToList();
            // A head is three points whose middle one is its tip; it points right when its wings are left of the tip.
            var heads = arrows.Where(a => a.Points.Count == 3).ToList();
            static int Way(PickTowerCurve head) => head.Points[0].X < head.Points[1].X ? 1 : -1;
            List<PickTowerCurve> At(double y) => heads.Where(h => Math.Abs(h.Points[1].Y - y) < 1e-9).ToList();

            // Level 1 (6", load 60: arrows at 36"): the left Dinámico runs right, its tip inside the left block; the right one runs left.
            var level1 = At(36);
            Assert.Equal(2, level1.Count);
            var leftTip = level1.Single(h => h.Points[1].X < 342);
            var rightTip = level1.Single(h => h.Points[1].X > 342);
            Assert.Equal(1, Way(leftTip));
            Assert.Equal(-1, Way(rightTip));
            Assert.InRange(leftTip.Points[1].X, 150, 196);
            Assert.InRange(rightTip.Points[1].X, 488, 534);

            // Level 2 (Push Back, arrows at 135"): two heads per lane, one each way, both at the ends of the same shaft.
            var level2 = At(135);
            Assert.Equal(4, level2.Count);
            Assert.Equal(2, level2.Count(h => Way(h) == 1));
            Assert.Equal(2, level2.Count(h => Way(h) == -1));
            var leftShaft = arrows.Single(a => a.Points.Count == 2 && Math.Abs(a.Points[0].Y - 135) < 1e-9 && a.Points[0].X < 342);
            Assert.True(leftShaft.Points[1].X > leftShaft.Points[0].X); // the left shaft runs from the loading face into the lane
            Assert.Contains(level2, h => h.Points[1] == leftShaft.Points[1] && Way(h) == 1);
            Assert.Contains(level2, h => h.Points[1] == leftShaft.Points[0] && Way(h) == -1);
        }

        [Fact]
        public void EveryTextIsInItsPlace()
        {
            var schematic = PickTowerSchematicBuilder.Build(PickTowerExample.Create());
            PickTowerText Of(string text) => schematic.Texts.Single(t => t.Text == text);

            // The number of a level, left of the tower, at the middle of its load; its count, right of the tower.
            Assert.Equal((new PickTowerPoint(-12, 36), PickTowerTextAlign.Right), (Of("N1").Position, Of("N1").Align));
            Assert.Equal((new PickTowerPoint(-12, 275), PickTowerTextAlign.Right), (Of("N4").Position, Of("N4").Align));
            var legend = Of("N1 · 6\" · Dinámico 4 + Dinámico 4 = 8 × 20 = 160");
            Assert.Equal((new PickTowerPoint(684 + 24, 36), PickTowerTextAlign.Left), (legend.Position, legend.Align));
            // The tunnel, in its middle; the depths below the floor; the title above the posts (305").
            Assert.Equal(new PickTowerPoint(342, 87 / 2.0 + 6), Of("Túnel de picking").Position);
            Assert.Equal(new[] { new PickTowerPoint(98, -20), new PickTowerPoint(586, -20) },
                schematic.Texts.Where(t => t.Text == "196\"").Select(t => t.Position).ToArray());
            Assert.Equal(new PickTowerPoint(342, -20), Of("292\"").Position);
            Assert.Equal(new PickTowerPoint(342, -44), Of("Fondo total 684\"").Position);
            var title = Of(schematic.Title);
            Assert.Equal((new PickTowerPoint(342, 305 + 18), PickTowerTextAlign.Center, PickTowerSchematicBuilder.TitleHeight), (title.Position, title.Align, title.Height));
            Assert.All(schematic.Texts.Where(t => t != title), t => Assert.Equal(PickTowerSchematicBuilder.TextHeight, t.Height));
        }

        [Fact]
        public void ABlockShallowerThanAPostKeepsItsPostsInsideTheTower()
        {
            var narrow = Tower(Level(105, Lane(PickTowerLaneType.Dynamic, 1), PickTowerLane.Empty)) with { LeftBlockDepth = 2 };
            var schematic = PickTowerSchematicBuilder.Build(narrow);

            // Lote 3: every piece inside the tower; the post of the narrow block as wide as the block, and no header in it.
            Assert.All(schematic.Pieces, p => Assert.True(p.Corner.X >= 0 && p.Corner.X + p.Width <= narrow.TotalDepth + 1e-9, p.BlockName));
            var leftPost = Assert.Single(schematic.Pieces, p => p.Kind == PickTowerPieceKind.EdgePost && p.Corner.X == 0);
            Assert.Equal(2, leftPost.Width);
            Assert.DoesNotContain(schematic.Pieces, p => p.Kind == PickTowerPieceKind.PickHeader && p.Corner.X < 2);
        }

        [Fact]
        public void TheTextsSayTheTunnelEachLevelTheDepthsAndTheTitle()
        {
            var schematic = PickTowerSchematicBuilder.Build(PickTowerExample.Create());
            var texts = schematic.Texts.Select(t => t.Text).ToList();

            Assert.Contains("Túnel de picking", texts);
            Assert.Contains("ancho 292\" · libre 87\"", texts);
            Assert.Equal(new[] { "N1", "N2", "N3", "N4" }, texts.Where(t => t.Length == 2 && t[0] == 'N').ToArray());
            Assert.Contains("N1 · 6\" · Dinámico 4 + Dinámico 4 = 8 × 20 = 160", texts);
            Assert.Contains("196\"", texts);
            Assert.Contains("292\"", texts);
            Assert.Contains("Fondo total 684\"", texts);
            Assert.Equal("Torre 1: corte esquemático · 900 posiciones (45 por frente × 20 frentes)", schematic.Title);
            Assert.Contains(schematic.Title, texts);
            Assert.Equal(2 + 4 * 2 + 4 + 1, texts.Count);
        }

        [Fact]
        public void ATowerWithOneBlockHasItsHeadersAndBothEdgePosts()
        {
            var half = Tower(Level(6, Lane(PickTowerLaneType.Dynamic, 4), PickTowerLane.Empty)) with { RightBlockDepth = 0 };
            var schematic = PickTowerSchematicBuilder.Build(half);

            // Lote 3: two headers in the left block, its post at the edge of the tunnel, and the post of the other edge at the right face.
            Assert.Equal(new double[] { 0, 96 }, schematic.Pieces.Where(p => p.Kind == PickTowerPieceKind.PickHeader).Select(p => p.Corner.X).ToArray());
            Assert.Equal(new double[] { 192, 484 }, schematic.Pieces.Where(p => p.Kind == PickTowerPieceKind.EdgePost).Select(p => p.Corner.X).ToArray());
            Assert.DoesNotContain(schematic.Texts, t => t.Text == "0\"");
        }

        [Fact]
        public void ATunnelWithNoBeamDrawsNoBeam()
        {
            var schematic = PickTowerSchematicBuilder.Build(Tower(Level(6, Lane(PickTowerLaneType.Dynamic, 1), PickTowerLane.Empty)) with { TunnelBeamDepth = 0 });

            Assert.DoesNotContain(schematic.Curves, c => c.Role == PickTowerSchematicRole.Beam);
            Assert.DoesNotContain(schematic.Pieces, p => p.Kind == PickTowerPieceKind.TunnelBeam || p.Kind == PickTowerPieceKind.BeamHeader);
        }

        [Fact]
        public void ASectionWithErrorsIsNotDrawn()
        {
            Assert.Throws<ArgumentException>(() => PickTowerSchematicBuilder.Build(Tower()));
            Assert.Throws<ArgumentNullException>(() => PickTowerSchematicBuilder.Build(null));
        }

        [Fact]
        public void TheBoundsHoldEveryCurveAndEveryText()
        {
            var schematic = PickTowerSchematicBuilder.Build(PickTowerExample.Create());
            var (minX, minY, maxX, maxY) = schematic.Bounds();

            Assert.All(schematic.Curves.SelectMany(c => c.Points), p => Assert.InRange(p.X, minX, maxX));
            Assert.All(schematic.Curves.SelectMany(c => c.Points), p => Assert.InRange(p.Y, minY, maxY));
            Assert.All(schematic.Texts, t => Assert.InRange(t.Position.Y, minY, maxY));
            // The legend at the right of the tower widens the box beyond the depth of the tower.
            Assert.True(maxX > 684 + 24);
        }

        [Fact]
        public void AnUnnamedTowerIsTitledAsATower()
        {
            var schematic = PickTowerSchematicBuilder.Build(Tower(Level(6, Lane(PickTowerLaneType.Dynamic, 1), PickTowerLane.Empty)) with { Name = "  " });

            Assert.StartsWith("Torre de picking: corte esquemático", schematic.Title, StringComparison.Ordinal);
        }

        // ================================================================ the door

        private static readonly SessionId Session = new SessionId(7);

        [Fact]
        public void TheDoorRefusesNothingAMismatchAndASectionWithErrors()
        {
            var section = PickTowerExample.Create();
            var sheet = PickTowerSheetBuilder.Build(section, PickTowerViewSet.All);
            var other = PickTowerSheetBuilder.Build(PickTowerExample.Create(), PickTowerViewSet.All);

            Assert.Equal(PickTowerDoorRules.NothingToInsertText, PickTowerDoorRules.RefusalOf(null));
            Assert.Equal(PickTowerDoorRules.NothingToInsertText, PickTowerDoorRules.RefusalOf(new PickTowerInsertRequest(1, Session, section, null)));
            Assert.Equal(PickTowerDoorRules.NothingToInsertText, PickTowerDoorRules.RefusalOf(new PickTowerInsertRequest(1, Session, null, sheet)));
            Assert.Equal(PickTowerDoorRules.MismatchText, PickTowerDoorRules.RefusalOf(new PickTowerInsertRequest(1, Session, section, other)));
            Assert.Null(PickTowerDoorRules.RefusalOf(new PickTowerInsertRequest(1, Session, section, sheet)));

            // Lote 2: a sheet with no view, and a sheet of this section that carries a view of another one.
            Assert.Equal(PickTowerDoorRules.NoViewsText,
                PickTowerDoorRules.RefusalOf(new PickTowerInsertRequest(1, Session, section, PickTowerSheetBuilder.Build(section, PickTowerViewSet.None))));
            var mixed = sheet with { Views = new[] { sheet.Views[0], other.Views[1] } };
            Assert.Equal(PickTowerDoorRules.MismatchText, PickTowerDoorRules.RefusalOf(new PickTowerInsertRequest(1, Session, section, mixed)));

            var broken = section with { Fronts = 0 };
            var brokenSheet = new PickTowerSheet(broken, sheet.Count, new[] { new PickTowerPlacedView(sheet.Views[0].Schematic with { Section = broken }, 0) });
            Assert.Equal(PickTowerDoorRules.ErrorsText, PickTowerDoorRules.RefusalOf(new PickTowerInsertRequest(1, Session, broken, brokenSheet)));
        }

        [Fact]
        public void TheAnswersOfTheDoorSayWhatHappened()
        {
            var inserted = PickTowerDoorRules.Inserted(3, new[] { "RACKCAD_TORRE_Torre_1" }, "linea", unitsWarned: true);
            Assert.True(inserted.Inserted);
            Assert.False(inserted.Failed);
            Assert.Equal(3, inserted.RequestId);
            Assert.Contains("«RACKCAD_TORRE_Torre_1»", inserted.Message, StringComparison.Ordinal);
            Assert.Contains("Un «U» lo deshace.", inserted.Message, StringComparison.Ordinal);
            Assert.True(inserted.UnitsWarned);
            Assert.Equal(new[] { "RACKCAD_TORRE_Torre_1" }, inserted.BlockNames);

            // Lote 2: several views, several blocks, one «U». Lote 4: the tower is a rack of the drawing, with its name.
            var several = PickTowerDoorRules.Inserted(3, new[] { "A", "B_CARA_IZQUIERDA" }, "linea", unitsWarned: false, rackName: " Torre 2 ");
            Assert.Equal("AutoCAD insertó la torre «Torre 2» en 2 bloques: «A», «B_CARA_IZQUIERDA». Ya es un rack del dibujo: sale en la lista de la "
                         + "ventana y en el BOM, y RACKDUPLICAR la copia; esta versión todavía no la reabre para editarla. Un «U» los deshace todos.",
                several.Message);
            Assert.Equal("Torre 2", several.RackName);
            Assert.Null(inserted.RackName);
            Assert.StartsWith("AutoCAD insertó la torre como el bloque «RACKCAD_TORRE_Torre_1». Ya es un rack del dibujo", inserted.Message, StringComparison.Ordinal);

            var cancelled = PickTowerDoorRules.Cancelled(3, null, false);
            Assert.False(cancelled.Inserted);
            Assert.False(cancelled.Failed);
            Assert.Equal(PickTowerDoorRules.CancelledText, cancelled.Message);

            var failed = PickTowerDoorRules.Failed(3, "sin capa.", null, false);
            Assert.True(failed.Failed);
            Assert.Equal("No se pudo dibujar la torre: sin capa. El dibujo no cambió.", failed.Message);

            // Review of Lote 3: the library had already copied blocks of pieces; the answer does not say the drawing did not change.
            Assert.Equal("No se pudo dibujar la torre: sin capa. No se insertó ninguna vista; solo quedaron en el dibujo 2 bloques de piezas copiados de "
                         + "la biblioteca, sin usar. Un «U» los quita.", PickTowerDoorRules.Failed(3, "sin capa.", null, false, 2).Message);
            Assert.Contains("1 bloque de pieza copiado de la biblioteca, sin usar.", PickTowerDoorRules.Failed(3, "x", null, false, 1).Message, StringComparison.Ordinal);

            var late = PickTowerDoorRules.DrawnButFailed(3, new[] { "B" }, "regen.", null, false);
            Assert.True(late.Inserted);
            Assert.True(late.Failed);
            Assert.DoesNotContain("no cambió", late.Message, StringComparison.Ordinal);
            Assert.Equal("AutoCAD insertó la torre en 2 bloques: «B», «C», pero después falló: regen. Revisa el dibujo: un «U» deshace la inserción.",
                PickTowerDoorRules.DrawnButFailed(3, new[] { "B", "C" }, "regen.", null, false).Message);

            Assert.Equal(PickTowerDoorRules.OtherDrawingText, PickTowerDoorRules.Refused(3, PickTowerDoorRules.OtherDrawingText).Message);
            Assert.Equal(PickTowerDoorRules.NothingToInsertText, PickTowerDoorRules.Refused(3, " ").Message);
        }

        [Fact]
        public void TheLineOfTheCommandLineSaysTheBlockAndThePositions()
        {
            var sheet = PickTowerSheetBuilder.Build(PickTowerExample.Create(), PickTowerViewSet.All);

            Assert.Equal("RackCad: torre insertada como bloque 'B'. 900 posiciones.", PickTowerDoorRules.ReportOf(sheet, new[] { "B" }, true, null));
            Assert.Equal("RackCad: torre 'Torre 1' insertada en 2 bloques ('B', 'C'). 900 posiciones.",
                PickTowerDoorRules.ReportOf(sheet, new[] { "B", "C" }, true, null, "Torre 1"));
            Assert.Equal("RackCad: insercion cancelada; no se dejo nada en el dibujo.", PickTowerDoorRules.ReportOf(sheet, null, false, null));
            Assert.Equal("RackCad: no se pudo dibujar la torre. x", PickTowerDoorRules.ReportOf(sheet, null, false, " x "));

            // Review of Lote 2 (finding 1): a failure AFTER the blocks reached the drawing says they are there, as the page does.
            Assert.Equal("RackCad: torre insertada en 2 bloques ('B', 'C'), pero despues fallo: regen. Revisa el dibujo: un 'U' deshace la insercion.",
                PickTowerDoorRules.ReportOf(sheet, new[] { "B", "C" }, true, "regen."));
            Assert.Equal("RackCad: torre insertada como bloque 'B', pero despues fallo: regen. Revisa el dibujo: un 'U' deshace la insercion.",
                PickTowerDoorRules.ReportOf(sheet, new[] { "B" }, true, " regen "));
        }

        [Fact]
        public void ManyBlocksAreSummedUpAndThePageKeepsThemAll()
        {
            // Review of Lote 2: with more than four blocks the answers name the first three and «y N más»; BlockNames keeps every one.
            var sheet = PickTowerSheetBuilder.Build(PickTowerExample.Create(), PickTowerViewSet.All);
            var names = new[] { "A", "B", "C", "D", "E", "F" };

            var inserted = PickTowerDoorRules.Inserted(3, names, null, false);
            Assert.StartsWith("AutoCAD insertó la torre en 6 bloques: «A», «B», «C» y 3 más. ", inserted.Message, StringComparison.Ordinal);
            Assert.Equal(names, inserted.BlockNames);
            Assert.StartsWith("AutoCAD insertó la torre en 6 bloques: «A», «B», «C» y 3 más, pero después falló: x.",
                PickTowerDoorRules.DrawnButFailed(3, names, "x", null, false).Message, StringComparison.Ordinal);
            Assert.Equal("RackCad: torre insertada en 6 bloques ('A', 'B', 'C' y 3 mas). 900 posiciones.",
                PickTowerDoorRules.ReportOf(sheet, names, true, null));
            Assert.Equal("RackCad: torre insertada en 4 bloques ('A', 'B', 'C', 'D'). 900 posiciones.",
                PickTowerDoorRules.ReportOf(sheet, names.Take(4).ToArray(), true, null));
        }

        [Fact]
        public void ThePointAskedIsTheOriginOfTheFirstViewOfTheSheet()
        {
            // Review of Lote 2: the prompt says what the point is in the first view inserted.
            var example = PickTowerExample.Create();
            Assert.Equal("\nPunto de insercion de la torre (esquina izquierda, al nivel de piso): ",
                PickTowerDoorRules.PointPromptOf(PickTowerSheetBuilder.Build(example, PickTowerViewSet.All)));
            Assert.Equal("\nPunto de insercion de la torre (esquina izquierda, al nivel de piso): ",
                PickTowerDoorRules.PointPromptOf(PickTowerSheetBuilder.Build(example, PickTowerViewSet.Faces)));
            Assert.Equal("\nPunto de insercion de la torre (esquina inferior izquierda de la planta): ",
                PickTowerDoorRules.PointPromptOf(PickTowerSheetBuilder.Build(example, PickTowerViewSet.Plans | PickTowerViewSet.Table)));
            Assert.Equal("\nPunto de insercion de la torre (esquina inferior izquierda de la tabla): ",
                PickTowerDoorRules.PointPromptOf(PickTowerSheetBuilder.Build(example, PickTowerViewSet.Table)));
        }

        [Fact]
        public void TheCardAndTheShortcutRunRackTorre()
        {
            Assert.Equal("RACKTORRE ", RackCadClassicCommands.TextOf(RackCadClassicAction.PickTower));
            Assert.Equal("RACKTORRE ", RackCadHelpCommands.TextOf("RACKTORRE"));
            Assert.Equal("RackCad: «Nuevo» › «Torre de picking» en la ventana RackCad.",
                RackCadShortcutRules.CommandLineText(new RackCadShortcutAsk(RackCadShortcutTarget.PickTower, null, null) { Taken = true }));
        }
    }
}
