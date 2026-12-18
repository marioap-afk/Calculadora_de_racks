using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.PickTower;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 (Lote 3): the structure of the tower in the lateral: how many headers fit in each block and over the beam, where every piece goes,
    /// the names of their blocks, their provisional geometry, the table of pieces and the new rules.
    /// </summary>
    public class PickTowerStructureTests
    {
        private const double Tolerance = 1e-9;

        private static PickTowerLane Lane(PickTowerLaneType type, int positions) => new PickTowerLane(type, positions);

        private static PickTowerLevel Level(double elevation, PickTowerLane left, PickTowerLane right, double depth = 49) =>
            new PickTowerLevel(elevation, depth, left, right);

        // Two blocks of 196", a tunnel of 292" (87" clear, beam of 14": top at 101"), 20 fronts of 45", a load of 60".
        private static PickTowerSection Tower(params PickTowerLevel[] levels) =>
            new PickTowerSection("Torre", 20, 60, 196, 292, 87, 14, 196, levels);

        private static List<PickTowerPiece> Of(PickTowerStructure structure, PickTowerPieceKind kind) =>
            structure.Pieces.Where(p => p.Kind == kind).ToList();

        private static List<string> Issues(PickTowerSection section, bool errors) =>
            PickTowerRules.Check(section).Where(i => i.IsError == errors).Select(i => i.Text).ToList();

        // ================================================================ how many headers

        [Theory]
        [InlineData(196, 50, 2, 46)] // the example: 50 + 46 + 50 + 46 + the post of 4
        [InlineData(66, 50, 1, 12)] // the shallowest block with a header: its separator of 12"
        [InlineData(65.9, 50, 0, 0)] // a hair less: no header
        [InlineData(0, 50, 0, 0)]
        [InlineData(1000, 50, 10, 49.6)] // ten headers leave 49.6", closer to 47" than eleven (40.5")
        public void TheBlockTakesTheHeadersWhoseSeparatorIsClosestToTheDrawings(double depth, double header, int headers, double separator)
        {
            var frames = PickTowerStructure.FramesOf(depth, header);

            Assert.Equal(headers, frames.Headers);
            Assert.Equal(separator, frames.Separator, 6);
        }

        [Fact]
        public void OverTheBeamGoHeadersOnlyWhenThereIsABeamALevelAboveItAndRoom()
        {
            var example = PickTowerExample.Create();
            var (headers, separator) = PickTowerStructure.BeamFramesOf(example);
            Assert.Equal(3, headers); // 3 × 42 and four separators of 41.5 in 292"
            Assert.Equal(41.5, separator, 6);

            Assert.Equal((0, 0.0), PickTowerStructure.BeamFramesOf(example with { TunnelBeamDepth = 0 }));
            var floorOnly = Tower(Level(6, Lane(PickTowerLaneType.Dynamic, 4), Lane(PickTowerLaneType.Dynamic, 4)));
            Assert.Equal((0, 0.0), PickTowerStructure.BeamFramesOf(floorOnly));
            Assert.Equal((0, 0.0), PickTowerStructure.BeamFramesOf(example with { TunnelWidth = 65.9 }));
            Assert.Equal(1, PickTowerStructure.BeamFramesOf(example with { TunnelWidth = 66 }).Headers);
        }

        // ================================================================ where every piece goes

        [Fact]
        public void EachBlockGoesHeaderSeparatorHeaderSeparatorPostFromItsFaceToTheTunnel()
        {
            var section = PickTowerExample.Create();
            var structure = PickTowerStructure.Of(section);

            Assert.Equal(new PickTowerBlockFrames(2, 46), structure.Left);
            Assert.Equal(new PickTowerBlockFrames(2, 46), structure.Right);
            Assert.Equal(305, structure.Height);
            Assert.Equal(21, structure.Lines);

            var headers = Of(structure, PickTowerPieceKind.PickHeader);
            Assert.Equal(new double[] { 0, 96, 634, 538 }, headers.Select(h => h.Corner.X).ToArray());
            Assert.All(headers, h => Assert.Equal((50.0, 305.0, 0.0), (h.Width, h.Height, h.Corner.Y)));

            var posts = Of(structure, PickTowerPieceKind.EdgePost);
            Assert.Equal(new[] { (192.0, 4.0), (488.0, 4.0) }, posts.Select(p => (p.Corner.X, p.Width)).ToArray());

            // The separators of a level of the blocks, at the four gaps: each one closes its gap exactly, so the block is tiled from its face to
            // the tunnel (0..196 and 488..684) with no hole and no overlap.
            var blockSeparators = Of(structure, PickTowerPieceKind.Separator).Where(s => Math.Abs(s.Width - 46) < Tolerance).ToList();
            Assert.Equal(4 * 4, blockSeparators.Count);
            Assert.Equal(new double[] { 50, 146, 492, 588 }, blockSeparators.Select(s => s.Corner.X).Distinct().OrderBy(x => x).ToArray());
            foreach (var (from, to) in new[] { (0.0, 196.0), (488.0, 684.0) })
            {
                var row = headers.Concat(posts).Concat(blockSeparators.Where(s => s.Corner.Y == 4))
                    .Where(p => p.Corner.X >= from - Tolerance && p.Corner.X + p.Width <= to + Tolerance)
                    .OrderBy(p => p.Corner.X).ToList();
                Assert.Equal(from, row[0].Corner.X, 9);
                for (var i = 1; i < row.Count; i++) Assert.Equal(row[i - 1].Corner.X + row[i - 1].Width, row[i].Corner.X, 9);
                Assert.Equal(to, row[row.Count - 1].Corner.X + row[row.Count - 1].Width, 9);
            }

            // A separator just under every level: its top at the elevation of the level.
            Assert.Equal(new double[] { 4, 103, 173, 243 }, blockSeparators.Select(s => s.Corner.Y).Distinct().OrderBy(y => y).ToArray());
            Assert.All(blockSeparators, s => Assert.Equal(PickTowerStructure.SeparatorHeight, s.Height));
        }

        [Fact]
        public void OverTheTunnelGoTheBeamAndTheHeadersWithTheirSeparatorsUnderTheLevelsAboveIt()
        {
            var structure = PickTowerStructure.Of(PickTowerExample.Create());

            var beam = Assert.Single(Of(structure, PickTowerPieceKind.TunnelBeam));
            Assert.Equal((196.0, 87.0, 292.0, 14.0), (beam.Corner.X, beam.Corner.Y, beam.Width, beam.Height));

            var headers = Of(structure, PickTowerPieceKind.BeamHeader);
            Assert.Equal(new[] { 237.5, 321, 404.5 }, headers.Select(h => h.Corner.X).ToArray());
            Assert.All(headers, h => Assert.Equal((42.0, 204.0, 101.0), (h.Width, h.Height, h.Corner.Y))); // from the top of the beam (101") to 305"

            // Four gaps of 41.5 (edge, between, edge) × the three levels above the beam (105, 175, 245); none for the level at 6".
            var separators = Of(structure, PickTowerPieceKind.Separator).Where(s => Math.Abs(s.Width - 41.5) < Tolerance).ToList();
            Assert.Equal(4 * 3, separators.Count);
            Assert.Equal(new[] { 196, 279.5, 363, 446.5 }, separators.Select(s => s.Corner.X).Distinct().OrderBy(x => x).ToArray());
            Assert.Equal(new double[] { 103, 173, 243 }, separators.Select(s => s.Corner.Y).Distinct().OrderBy(y => y).ToArray());
            Assert.Equal(488, separators.Max(s => s.Corner.X + s.Width), 9); // the last one meets the post of the right edge

            Assert.Equal(4 + 16 + 2 + 1 + 3 + 12, structure.Pieces.Count);
        }

        [Fact]
        public void EveryPieceStaysInsideTheTowerAndUnderTheTopOfItsPosts()
        {
            foreach (var section in new[]
            {
                PickTowerExample.Create(),
                Tower(Level(105, Lane(PickTowerLaneType.Dynamic, 1), PickTowerLane.Empty)) with { LeftBlockDepth = 2, RightBlockDepth = 0 },
                PickTowerExample.Create() with { LeftBlockDepth = 1000, HeaderDepth = 30, BeamHeaderDepth = 20 },
                Tower(Level(6, Lane(PickTowerLaneType.Dynamic, 4), PickTowerLane.Empty)) with { RightBlockDepth = 0 },
            })
            {
                var structure = PickTowerStructure.Of(section);
                Assert.All(structure.Pieces, p =>
                {
                    Assert.True(p.Corner.X >= -Tolerance && p.Corner.X + p.Width <= section.TotalDepth + Tolerance, p.BlockName);
                    Assert.True(p.Corner.Y >= -Tolerance && p.Corner.Y + p.Height <= structure.Height + Tolerance, p.BlockName);
                    Assert.True(p.Width > 0 && p.Height > 0, p.BlockName);
                });
            }
        }

        // ================================================================ review of Lote 3

        private static IEnumerable<PickTowerSection> Awkward()
        {
            var example = PickTowerExample.Create();
            yield return example;
            // A level on the floor and one 1" above it, a level on the top of the beam (101") and one 1" above it.
            yield return Tower(Level(0, Lane(PickTowerLaneType.Dynamic, 4), Lane(PickTowerLaneType.Dynamic, 4)),
                Level(101, Lane(PickTowerLaneType.Dynamic, 4), Lane(PickTowerLaneType.Dynamic, 4)),
                Level(171, Lane(PickTowerLaneType.Dynamic, 4), Lane(PickTowerLaneType.Dynamic, 4)));
            yield return Tower(Level(1, Lane(PickTowerLaneType.Dynamic, 4), Lane(PickTowerLaneType.Dynamic, 4)),
                Level(102, Lane(PickTowerLaneType.Dynamic, 4), Lane(PickTowerLaneType.Dynamic, 4)));
            // One block only, each side, with levels above the beam.
            yield return LeftOnly();
            yield return RightOnly();
            // Narrow blocks, a narrow tunnel, deep and shallow headers.
            yield return Tower(Level(105, Lane(PickTowerLaneType.Dynamic, 1), Lane(PickTowerLaneType.Dynamic, 1))) with { LeftBlockDepth = 2, RightBlockDepth = 70, TunnelWidth = 70 };
            yield return Tower(Level(105, Lane(PickTowerLaneType.Dynamic, 1), PickTowerLane.Empty)) with { RightBlockDepth = 0, TunnelWidth = 3 };
            yield return Tower(Level(6, Lane(PickTowerLaneType.Dynamic, 1), Lane(PickTowerLaneType.Dynamic, 1)),
                Level(105, Lane(PickTowerLaneType.Dynamic, 1), Lane(PickTowerLaneType.Dynamic, 1))) with { HeaderDepth = 30, BeamHeaderDepth = 20, LeftBlockDepth = 1000 };
        }

        // Lanes on one side only, under and above the beam.
        private static PickTowerSection LeftOnly() =>
            Tower(Level(6, Lane(PickTowerLaneType.Dynamic, 4), PickTowerLane.Empty), Level(105, Lane(PickTowerLaneType.Dynamic, 4), PickTowerLane.Empty)) with { RightBlockDepth = 0 };

        private static PickTowerSection RightOnly() =>
            Tower(Level(6, PickTowerLane.Empty, Lane(PickTowerLaneType.Dynamic, 4)), Level(105, PickTowerLane.Empty, Lane(PickTowerLaneType.Dynamic, 4))) with { LeftBlockDepth = 0 };

        private static bool Overlap(PickTowerPiece a, PickTowerPiece b) =>
            a.Corner.X < b.Corner.X + b.Width - 1e-6 && b.Corner.X < a.Corner.X + a.Width - 1e-6
            && a.Corner.Y < b.Corner.Y + b.Height - 1e-6 && b.Corner.Y < a.Corner.Y + a.Height - 1e-6;

        [Fact]
        public void NoTwoPiecesOverlapAndNoneLeavesTheTowerOrGoesUnderTheFloor()
        {
            foreach (var section in Awkward())
            {
                Assert.True(PickTowerRules.IsValid(section), string.Join(" | ", Issues(section, errors: true)));
                var structure = PickTowerStructure.Of(section);
                var pieces = structure.Pieces;
                Assert.All(pieces, p =>
                {
                    Assert.True(p.Corner.X >= -Tolerance && p.Corner.X + p.Width <= section.TotalDepth + Tolerance, p.BlockName);
                    Assert.True(p.Corner.Y >= -Tolerance && p.Corner.Y + p.Height <= structure.Height + Tolerance, p.BlockName);
                });
                for (var i = 0; i < pieces.Count; i++)
                    for (var j = i + 1; j < pieces.Count; j++)
                        Assert.False(Overlap(pieces[i], pieces[j]), pieces[i] + " / " + pieces[j]);
            }
        }

        [Fact]
        public void ALevelWithNoRoomUnderItTakesNoSeparator()
        {
            // Levels at 0, 101 (the top of the beam) and 171: the one on the floor rests on it and takes none in the blocks; the one on the beam
            // takes the separators of the blocks but none over the tunnel.
            var section = Tower(Level(0, Lane(PickTowerLaneType.Dynamic, 4), Lane(PickTowerLaneType.Dynamic, 4)),
                Level(101, Lane(PickTowerLaneType.Dynamic, 4), Lane(PickTowerLaneType.Dynamic, 4)),
                Level(171, Lane(PickTowerLaneType.Dynamic, 4), Lane(PickTowerLaneType.Dynamic, 4)));
            var structure = PickTowerStructure.Of(section);
            var separators = Of(structure, PickTowerPieceKind.Separator);

            Assert.Equal(new double[] { 99, 169 }, separators.Where(s => Math.Abs(s.Width - 46) < Tolerance).Select(s => s.Corner.Y).Distinct().OrderBy(y => y).ToArray());
            Assert.Equal(new double[] { 169 }, separators.Where(s => Math.Abs(s.Width - 41.5) < Tolerance).Select(s => s.Corner.Y).Distinct().ToArray());
            Assert.Equal(4, Assert.Single(structure.Counts, c => c.Size == "41.5\"").PerLine); // four gaps over the tunnel, one level
        }

        [Fact]
        public void WithOneBlockTheBeamAndItsHeadersStopAtThePostInsideTheTunnel()
        {
            var section = LeftOnly();
            var structure = PickTowerStructure.Of(section);

            // The post of the side with no block stands inside the tunnel, at 484..488; the beam and the headers over it end there.
            Assert.Equal((196.0, 288.0), PickTowerStructure.TunnelSpanOf(section));
            var beam = Assert.Single(Of(structure, PickTowerPieceKind.TunnelBeam));
            Assert.Equal((196.0, 288.0), (beam.Corner.X, beam.Width));
            Assert.Equal(PickTowerStructure.TunnelFramesOf(288, 42), PickTowerStructure.BeamFramesOf(section));
            Assert.Equal(484, Of(structure, PickTowerPieceKind.Separator).Max(s => s.Corner.X + s.Width), 9);

            var mirror = RightOnly();
            Assert.Equal((4.0, 288.0), PickTowerStructure.TunnelSpanOf(mirror));
        }

        [Fact]
        public void TheWarningOverTheTunnelSaysExactlyWhenTheDrawingHasNoHeaderThere()
        {
            foreach (var width in new[] { 60, 65.9, 65.9999995, 66, 66.0000005, 69.9, 70, 292 })
                foreach (var right in new[] { 196.0, 0 })
                {
                    var section = Tower(Level(105, Lane(PickTowerLaneType.Dynamic, 1), Lane(PickTowerLaneType.Dynamic, 1))) with { TunnelWidth = width, RightBlockDepth = right };
                    var warned = Issues(section, errors: false).Any(t => t.StartsWith("Sobre el túnel: en ", StringComparison.Ordinal));
                    Assert.True(warned == (PickTowerStructure.BeamFramesOf(section).Headers == 0), width + " " + right);
                }

            // The width the warning gives is the stretch between the posts: 66" less the post of the side with no block.
            Assert.Contains("Sobre el túnel: en 62\" no cabe una cabecera de 42\" con un separador de 12\" a cada lado; se dibuja sin cabeceras sobre la viga.",
                Issues(Tower(Level(105, Lane(PickTowerLaneType.Dynamic, 1), PickTowerLane.Empty)) with { TunnelWidth = 66, RightBlockDepth = 0 }, errors: false));
        }

        [Fact]
        public void ThePiecesOfTheRightBlockAreMirroredAndTheRestAreNot()
        {
            var section = PickTowerExample.Create();
            var structure = PickTowerStructure.Of(section);
            var middle = section.LeftBlockDepth + section.TunnelWidth / 2;

            foreach (var piece in structure.Pieces)
            {
                var inRightBlock = piece.Corner.X >= section.LeftBlockDepth + section.TunnelWidth - Tolerance;
                Assert.True(piece.Mirrored == inRightBlock, piece.ToString());
            }

            // A mirrored piece has the same block as its twin on the left: one drawing serves both sides.
            Assert.Equal(2, structure.Pieces.Count(p => p.Kind == PickTowerPieceKind.EdgePost && p.BlockName == "TORRE_POSTE_DE_ORILLA_DE_TUNEL_4_X_305_LATERAL"));
            Assert.Equal(new[] { false, true }, structure.Pieces.Where(p => p.Kind == PickTowerPieceKind.EdgePost).Select(p => p.Mirrored).ToArray());
            Assert.All(structure.Pieces.Where(p => p.Kind == PickTowerPieceKind.BeamHeader || p.Kind == PickTowerPieceKind.TunnelBeam), p => Assert.False(p.Mirrored));
            Assert.True(middle > 0);
        }

        [Fact]
        public void TheCountsCapTheHeadersTellSizesToTheHundredthAndPostsOfTwoWidthsApart()
        {
            Assert.Equal(PickTowerStructure.MaxHeaders, PickTowerStructure.FramesOf(1_000_000, 1).Headers);
            Assert.Equal(PickTowerStructure.MaxHeaders, PickTowerStructure.TunnelFramesOf(1_000_000, 1).Headers);

            Assert.Equal("TORRE_SEPARADOR_DE_CABECERA_41.67_LATERAL", PickTowerProvisionalBlocks.NameOf(PickTowerPieceKind.Separator, 125 / 3.0, 2));
            Assert.Equal("TORRE_VIGA_DE_TUNEL_14_X_291.33_LATERAL", PickTowerProvisionalBlocks.NameOf(PickTowerPieceKind.TunnelBeam, 291.333, 14));

            // A left block of 2": its post is 2" wide, the right one 4": two rows, each with its width.
            var narrow = Tower(Level(105, Lane(PickTowerLaneType.Dynamic, 1), PickTowerLane.Empty)) with { LeftBlockDepth = 2 };
            var posts = PickTowerStructure.Of(narrow).Counts.Where(c => c.Kind == PickTowerPieceKind.EdgePost).Select(c => (c.Size, c.PerLine)).ToArray();
            Assert.Equal(new[] { ("2\" × 165\"", 1), ("4\" × 165\"", 1) }, posts); // as tall as the load of the level at 105"

            // A piece smaller than a hundredth is not drawn: its block would be named «0». A level on the top of the beam with a load of 0.004"
            // leaves headers over the beam 0.004" tall.
            var flat = Tower(Level(101, Lane(PickTowerLaneType.Dynamic, 1), Lane(PickTowerLaneType.Dynamic, 1))) with { LoadHeight = 0.004 };
            Assert.True(PickTowerStructure.BeamFramesOf(flat).Headers > 0);
            Assert.All(PickTowerStructure.Of(flat).Pieces, p => Assert.DoesNotContain("_0_", p.BlockName, StringComparison.Ordinal));
            Assert.DoesNotContain(PickTowerStructure.Of(flat).Pieces, p => p.Kind == PickTowerPieceKind.BeamHeader);
        }

        // ================================================================ the names and the provisional blocks

        [Fact]
        public void EachPieceHasTheNameOfItsBlockWithItsSize()
        {
            var structure = PickTowerStructure.Of(PickTowerExample.Create());

            Assert.Equal(new[]
            {
                "TORRE_CABECERA_PARA_PICKEO_50_X_305_LATERAL",
                "TORRE_POSTE_DE_ORILLA_DE_TUNEL_4_X_305_LATERAL",
                "TORRE_VIGA_DE_TUNEL_14_X_292_LATERAL",
                "TORRE_CABECERA_SOBRE_VIGA_42_X_204_LATERAL",
                "TORRE_SEPARADOR_DE_CABECERA_41.5_LATERAL",
                "TORRE_SEPARADOR_DE_CABECERA_46_LATERAL",
            }, structure.Counts.Select(c => PickTowerProvisionalBlocks.NameOf(c.Kind, structure.Pieces.First(p => p.Kind == c.Kind && PickTowerStructure.SizeOf(p) == c.Size).Width,
                structure.Pieces.First(p => p.Kind == c.Kind && PickTowerStructure.SizeOf(p) == c.Size).Height)).ToArray());
            Assert.All(structure.Pieces, p => Assert.Matches("^TORRE_[A-Z_]+[0-9_X.]+_LATERAL$", p.BlockName));
        }

        [Fact]
        public void TheProvisionalGeometryOfEachPieceStaysInItsBox()
        {
            var header = PickTowerProvisionalBlocks.CurvesOf(PickTowerPieceKind.PickHeader, 50, 305);
            // Two posts, a horizontal at 8" and one at 297", and seven diagonals (289" of lattice over 44" of clear width).
            Assert.Equal(2 + 2 + 7, header.Count);
            Assert.Equal(2, header.Count(c => c.IsClosed));

            foreach (var kind in Enum.GetValues<PickTowerPieceKind>())
                foreach (var (width, height) in new[] { (50.0, 305.0), (4.0, 305.0), (292.0, 14.0), (46.0, 2.0), (0.5, 0.5), (50.0, 20000.0) })
                {
                    var curves = PickTowerProvisionalBlocks.CurvesOf(kind, width, height);
                    Assert.NotEmpty(curves);
                    Assert.All(curves.SelectMany(c => c.Points), p =>
                        Assert.True(p.X >= -Tolerance && p.X <= width + Tolerance && p.Y >= -Tolerance && p.Y <= height + Tolerance, kind + " " + width + "×" + height));
                    Assert.All(curves, c => Assert.True(c.Role == PickTowerSchematicRole.Post || c.Role == PickTowerSchematicRole.Beam, kind.ToString()));
                    Assert.True(curves.Count <= 4 + PickTowerProvisionalBlocks.MaxPanels, kind.ToString());
                }

            Assert.Empty(PickTowerProvisionalBlocks.CurvesOf(PickTowerPieceKind.PickHeader, 0, 305));
            Assert.Empty(PickTowerProvisionalBlocks.CurvesOf(PickTowerPieceKind.Separator, double.NaN, 2));
        }

        // ================================================================ the lateral and the table of pieces

        [Fact]
        public void TheLateralPlacesThePiecesAndItsBoxHoldsThem()
        {
            var section = PickTowerExample.Create();
            var lateral = PickTowerSchematicBuilder.Build(section);

            Assert.Equal(PickTowerStructure.Of(section).Pieces, lateral.Pieces);
            var (minX, minY, maxX, maxY) = lateral.Bounds();
            Assert.All(lateral.Pieces, p => Assert.True(p.Corner.X >= minX && p.Corner.Y >= minY && p.Corner.X + p.Width <= maxX && p.Corner.Y + p.Height <= maxY));

            // The other views place no pieces.
            Assert.All(PickTowerSheetBuilder.Views(section).Skip(1), v => Assert.Empty(v.Pieces));
        }

        [Fact]
        public void TheTableOfPiecesCountsEachPieceByLineAndForTheTower()
        {
            var section = PickTowerExample.Create();
            var structure = PickTowerStructure.Of(section);

            Assert.Equal(new[] { "Pieza", "Medida", "Por línea", "Líneas", "Total" }, PickTowerPiecesTableBuilder.Heads);
            var rows = PickTowerPiecesTableBuilder.Rows(structure);
            Assert.Equal(new[]
            {
                new[] { "Cabecera para pickeo", "50\" × 305\"", "4", "21", "84" },
                new[] { "Poste de orilla del túnel", "4\" × 305\"", "2", "21", "42" },
                new[] { "Viga del túnel", "14\" × 292\"", "1", "21", "21" },
                new[] { "Cabecera sobre viga", "42\" × 204\"", "3", "21", "63" },
                new[] { "Separador de cabecera", "41.5\"", "12", "21", "252" },
                new[] { "Separador de cabecera", "46\"", "16", "21", "336" },
            }, rows.Select(r => r.ToArray()).ToArray());

            var table = PickTowerPiecesTableBuilder.Build(section);
            Assert.Equal(PickTowerViewKind.Pieces, table.View);
            Assert.Equal("Piezas de la estructura", table.Caption);
            Assert.Equal("_ESTRUCTURA", table.BlockSuffix);
            Assert.Equal("Torre 1: piezas de la estructura · 21 líneas de cabeceras", table.Title);
            Assert.Equal(5 + 6 * 5 + 1, table.Texts.Count);
            Assert.Empty(table.Pieces);
            Assert.All(table.Curves, c => Assert.Equal(PickTowerSchematicRole.Table, c.Role));
        }

        [Fact]
        public void TheSheetOffersThePiecesAsAGroupOfItsOwn()
        {
            var example = PickTowerExample.Create();

            Assert.Equal(PickTowerViewSet.Pieces, PickTowerSheetBuilder.SetOf(PickTowerViewKind.Pieces));
            var only = PickTowerSheetBuilder.Build(example, PickTowerViewSet.Pieces);
            Assert.Equal(PickTowerViewKind.Pieces, Assert.Single(only.Views).Schematic.View);
            Assert.Equal("\nPunto de insercion de la torre (esquina inferior izquierda de la tabla): ", PickTowerDoorRules.PointPromptOf(only));
            Assert.Equal(PickTowerViewKind.Pieces, PickTowerSheetBuilder.Build(example, PickTowerViewSet.All).Views.Last().Schematic.View);
            Assert.EndsWith("_ESTRUCTURA", PickTowerBlockNames.Suggest(only.Views[0].Schematic), StringComparison.Ordinal);
        }

        // ================================================================ the rules

        [Fact]
        public void TheDepthsOfTheHeadersMustBePositive()
        {
            var example = PickTowerExample.Create();

            Assert.Contains("Fondo de cabecera: debe ser mayor que 0.", Issues(example with { HeaderDepth = 0 }, errors: true));
            Assert.Contains("Fondo de cabecera sobre viga: debe ser mayor que 0.", Issues(example with { BeamHeaderDepth = double.NaN }, errors: true));
            Assert.Contains("Fondo de cabecera: como máximo 20000\".", Issues(example with { HeaderDepth = 20001 }, errors: true));
            Assert.Empty(Issues(example, errors: true));
            Assert.Empty(Issues(example, errors: false));
        }

        [Fact]
        public void WhereNoHeaderFitsThePageWarnsAndThatPartGoesWithoutHeaders()
        {
            var example = PickTowerExample.Create();

            var above = Tower(Level(105, Lane(PickTowerLaneType.Dynamic, 1), PickTowerLane.Empty)); // one level, over the beam
            var narrow = above with { LeftBlockDepth = 60 };
            Assert.Contains("Bloque izquierdo: en 60\" no cabe una cabecera de 50\" con un separador de 12\" y el poste de orilla de 4\"; se dibuja sin cabeceras.",
                Issues(narrow, errors: false));
            Assert.Empty(Issues(narrow, errors: true));
            Assert.Empty(Of(PickTowerStructure.Of(narrow), PickTowerPieceKind.PickHeader).Where(h => h.Corner.X < 60));

            Assert.Contains("Bloque derecho: en 196\" no cabe una cabecera de 200\" con un separador de 12\" y el poste de orilla de 4\"; se dibuja sin cabeceras.",
                Issues(example with { HeaderDepth = 200 }, errors: false));

            var tight = above with { TunnelWidth = 60 };
            Assert.Contains("Sobre el túnel: en 60\" no cabe una cabecera de 42\" con un separador de 12\" a cada lado; se dibuja sin cabeceras sobre la viga.",
                Issues(tight, errors: false));
            Assert.Empty(Of(PickTowerStructure.Of(tight), PickTowerPieceKind.BeamHeader));

            Assert.Contains("Sobre el túnel: sin viga (peralte 0) no hay dónde apoyar cabeceras; los niveles de arriba se dibujan sin ellas.",
                Issues(example with { TunnelBeamDepth = 0 }, errors: false));

            // No level above the beam: nothing to warn over the tunnel.
            var floorOnly = Tower(Level(6, Lane(PickTowerLaneType.Dynamic, 4), Lane(PickTowerLaneType.Dynamic, 4))) with { TunnelWidth = 60 };
            Assert.DoesNotContain(Issues(floorOnly, errors: false), t => t.StartsWith("Sobre el túnel", StringComparison.Ordinal));
        }

        [Fact]
        public void TheStructureRefusesASectionWithErrors()
        {
            Assert.Throws<ArgumentException>(() => PickTowerStructure.Of(PickTowerExample.Create() with { HeaderDepth = -1 }));
            Assert.Throws<ArgumentNullException>(() => PickTowerStructure.Of(null));
            Assert.Throws<ArgumentException>(() => PickTowerPiecesTableBuilder.Build(PickTowerExample.Create() with { Fronts = 0 }));
        }
    }
}
