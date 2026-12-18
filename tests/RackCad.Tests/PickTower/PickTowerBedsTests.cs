using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.FlowBed;
using RackCad.Application.Systems.PickTower;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.FlowBed;
using RackCad.Domain.Systems.PickTower;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-79 (Lote 6, decisions D-45 to D-50): the bed of each lane of the tower, the cama of RackCad, and its place in the BOM.</summary>
    public sealed class PickTowerBedsTests
    {
        private static readonly Lazy<RackCatalog> LazyCatalog = new(() => JsonRackCatalogProvider.FromBaseDirectory().Load());

        private static RackCatalog Catalog => LazyCatalog.Value;

        [Fact]
        public void EachLaneIsABedOfItsTypeLevelByLevelAndTheLeftFirst()
        {
            var beds = PickTowerBeds.Of(PickTowerExample.Create());

            Assert.Equal(
                new[]
                {
                    (1, PickTowerSide.Left, PickTowerLaneType.Dynamic, 4, 192.0, 48.0),
                    (1, PickTowerSide.Right, PickTowerLaneType.Dynamic, 4, 192.0, 48.0),
                    (2, PickTowerSide.Left, PickTowerLaneType.PushBack, 6, 294.0, 0.0),
                    (2, PickTowerSide.Right, PickTowerLaneType.PushBack, 6, 294.0, 0.0),
                    (3, PickTowerSide.Left, PickTowerLaneType.PushBack, 6, 294.0, 0.0),
                    (3, PickTowerSide.Right, PickTowerLaneType.PushBack, 6, 294.0, 0.0),
                    (4, PickTowerSide.Left, PickTowerLaneType.Dynamic, 13, 633.0, 48.0),
                },
                beds.Select(bed => (bed.Level, bed.Side, bed.Type, bed.Positions, bed.Length, bed.PalletDepth)));
        }

        [Fact]
        public void TheBedIsTheCamaOfRackCadWithTheDefaultRoller()
        {
            var dynamic = new PickTowerBed(1, PickTowerSide.Left, PickTowerLaneType.Dynamic, 4, 192, 48).Configuration();
            Assert.Equal((FlowBedType.Dynamic, 192.0, 48.0, FlowBedDefaults.RollerId), (dynamic.BedType, dynamic.LaneDepth, dynamic.PalletDepth, dynamic.RollerId));
            Assert.Null(dynamic.RollerPitchOverride);
            Assert.Null(dynamic.BrakeEveryRollers);

            var pushBack = new PickTowerBed(2, PickTowerSide.Right, PickTowerLaneType.PushBack, 6, 294, 0).Configuration();
            Assert.Equal(FlowBedType.Pushback, pushBack.BedType);

            // A picking cell is a Push Back bed (with no slope): the same bed.
            var cell = new PickTowerBed(1, PickTowerSide.Left, PickTowerLaneType.PickCell, 4, 196, 0).Configuration();
            Assert.Equal(FlowBedType.Pushback, cell.BedType);
        }

        [Fact]
        public void TheLengthAndTheBrakeDepthFollowTheTypeOfTheLane()
        {
            // A Dinámico bed is its lane less 4", as the bed of a Dinámico is its span less 4"; a Push Back or a cell, its lane.
            Assert.Equal(192, PickTowerBeds.LengthOf(PickTowerLaneType.Dynamic, 196));
            Assert.Equal(196, PickTowerBeds.LengthOf(PickTowerLaneType.PushBack, 196));
            Assert.Equal(196, PickTowerBeds.LengthOf(PickTowerLaneType.PickCell, 196));
            Assert.Equal(4, PickTowerBeds.DynamicClearance);
            Assert.Equal(DynamicRackDefaults.FlowBedLengthClearance, PickTowerBeds.DynamicClearance);

            // A Dinámico brakes by the depth of a position less the 1" a brake clears the pallet by; the others have no brakes.
            Assert.Equal(48, PickTowerBeds.PalletDepthOf(PickTowerLaneType.Dynamic, 49));
            Assert.Equal(0, PickTowerBeds.PalletDepthOf(PickTowerLaneType.PushBack, 49));
            Assert.Equal(0, PickTowerBeds.PalletDepthOf(PickTowerLaneType.PickCell, 49));
            Assert.Equal(0, PickTowerBeds.PalletDepthOf(PickTowerLaneType.Dynamic, 0.5));

            // A Dinámico lane of 4" or less has no bed; an empty side has none.
            var level = new PickTowerLevel(6, 4, new PickTowerLane(PickTowerLaneType.Dynamic, 1), PickTowerLane.Empty);
            var section = PickTowerExample.Create() with { Levels = new[] { level } };
            Assert.Empty(PickTowerBeds.Of(section));
            Assert.Throws<ArgumentNullException>(() => PickTowerBeds.Of(null!));
        }

        [Theory]
        [InlineData(4, 3)]
        [InlineData(13, 12)]
        [InlineData(2, 1)]
        [InlineData(1, 0)]
        public void ADinamicoBedHasOneBrakeLessThanItsPositions(int positions, int brakes)
        {
            Assert.Equal(brakes, BrakesOf(positions, 49));
        }

        [Fact]
        public void WithWholeInchDepthsOf40To60AndUpTo20PositionsTheBrakesAreOneLessThanThePositions()
        {
            // Review of Lote 6 (D-47): the rule holds in the usual range of the towers.
            for (var depth = 40; depth <= 60; depth++)
                for (var positions = 1; positions <= 20; positions++)
                    Assert.True(BrakesOf(positions, depth) == positions - 1, depth + "\" x " + positions + ": " + BrakesOf(positions, depth) + " frenos");
        }

        [Fact]
        public void TheCamaNeverPutsMoreBrakesThanOneLessThanThePositionsAndWithAFractionItMayPutOneLess()
        {
            // The cama places a brake on its troqueles, so with a depth with a fraction its brakes drift and a long lane may lose the last one.
            for (var depth = 40.0; depth <= 60.0; depth += 0.25)
                for (var positions = 1; positions <= 20; positions++)
                {
                    var brakes = BrakesOf(positions, depth);
                    Assert.InRange(brakes, Math.Max(0, positions - 2), positions - 1);
                }

            Assert.Equal(17, BrakesOf(19, 41.25)); // one less than N−1: the drift of 41¼" over 19 positions
            Assert.Equal(34, BrakesOf(36, 48)); // a very long lane of whole inches loses one too
        }

        [Fact]
        public void AShortBedHasItsRailAndItsTopeEvenWithoutRollers()
        {
            var dynamic = new PickTowerBed(1, PickTowerSide.Left, PickTowerLaneType.Dynamic, 1, PickTowerBeds.LengthOf(PickTowerLaneType.Dynamic, 10), 9);
            var pieces = PickTowerBeds.PiecesOf(dynamic, Catalog);

            Assert.Equal(new[] { (FlowBedBomBuilder.Rail, 1), (FlowBedBomBuilder.Stop, 1) }, pieces.Select(piece => (piece.Category, piece.Quantity)));
            Assert.Equal(6, pieces[0].Length);
        }

        [Fact]
        public void TheBedHasThePiecesOfTheCama()
        {
            var bed = PickTowerBeds.Of(PickTowerExample.Create())[0];

            var pieces = PickTowerBeds.PiecesOf(bed, Catalog);

            // The same lines a loose cama of the same configuration has (CamaDraftRules.Bom, the BOM of its handler).
            var cama = FlowBedBomBuilder.Build(new FlowBedLateralBuilder().Build(bed.Configuration(), Catalog), Catalog).Lines;
            Assert.Equal(cama.Select(Key), pieces.Select(Key));
            Assert.Equal(new[] { FlowBedBomBuilder.Rail, FlowBedBomBuilder.Stop, FlowBedBomBuilder.Roller, FlowBedBomBuilder.Brake },
                pieces.Select(piece => piece.Category).Distinct());
            var rail = pieces.Single(piece => piece.Category == FlowBedBomBuilder.Rail);
            Assert.Equal((FlowBedDefaults.RailId, 192.0, 1), (rail.ProfileId, rail.Length, rail.Quantity));
            Assert.All(pieces.Where(piece => piece.Category == FlowBedBomBuilder.Roller), piece => Assert.Equal(FlowBedDefaults.RollerId, piece.ProfileId));
            Assert.True(pieces.Single(piece => piece.Category == FlowBedBomBuilder.Roller).Quantity > 40);

            // A Push Back bed and a cell of the same length have the same pieces, and no brakes.
            var pushBack = PickTowerBeds.PiecesOf(new PickTowerBed(2, PickTowerSide.Left, PickTowerLaneType.PushBack, 6, 294, 0), Catalog);
            var cell = PickTowerBeds.PiecesOf(new PickTowerBed(1, PickTowerSide.Left, PickTowerLaneType.PickCell, 6, 294, 0), Catalog);
            Assert.Equal(pushBack.Select(Key), cell.Select(Key));
            Assert.DoesNotContain(pushBack, piece => piece.Category == FlowBedBomBuilder.Brake);

            // Without a catalog, or without length, no pieces.
            Assert.Empty(PickTowerBeds.PiecesOf(bed, null!));
            Assert.Empty(PickTowerBeds.PiecesOf(bed with { Length = 0 }, Catalog));
            Assert.Empty(PickTowerBeds.PiecesOf(null!, Catalog));
        }

        [Fact]
        public void TheBomCountsEachKindOfBedOncePerFrontAndLaneAfterTheLineOfHeaders()
        {
            var section = PickTowerExample.Create();

            var bom = PickTowerBom.Build(section, Catalog);

            Assert.Equal(PickTowerBom.LineCategory, bom.Components[0].Category);
            var beds = bom.Components.Skip(1).ToList();
            Assert.All(beds, bed => Assert.Null(bed.ProfileId));
            Assert.Equal(
                new[]
                {
                    ("Cama de Dinámico", "Cama de Dinámico de 192\" (4 posiciones)", 192.0, 40),
                    ("Cama de Push Back", "Cama de Push Back de 294\"", 294.0, 80),
                    ("Cama de Dinámico", "Cama de Dinámico de 633\" (13 posiciones)", 633.0, 20),
                },
                beds.Select(bed => (bed.Category, bed.Description, bed.Length, bed.Quantity)));

            // Each one with the pieces of ONE bed; the flat total multiplies them by the beds.
            Assert.Equal(PickTowerBeds.PiecesOf(PickTowerBeds.Of(section)[0], Catalog).Select(Key), beds[0].Pieces.Select(Key));
            var rails = bom.Lines.Where(line => line.Category == FlowBedBomBuilder.Rail).Sum(line => line.Quantity);
            Assert.Equal(40 + 80 + 20, rails);
            var brakes = bom.Lines.Where(line => line.Category == FlowBedBomBuilder.Brake).Sum(line => line.Quantity);
            Assert.Equal(40 * 3 + 20 * 12, brakes);

            // Without a catalog the beds are counted alone, as the Dinámico and the Push Back count theirs.
            var alone = PickTowerBom.Build(section);
            Assert.Equal(beds.Select(bed => (bed.Description, bed.Quantity)), alone.Components.Skip(1).Select(bed => (bed.Description, bed.Quantity)));
            Assert.All(alone.Components.Skip(1), bed => Assert.Empty(bed.Pieces));
        }

        [Fact]
        public void AKindOfBedSaysWhatItIs()
        {
            Assert.Equal("Cama de Dinámico de 192\" (4 posiciones)", PickTowerBeds.DescriptionOf(new PickTowerBed(1, PickTowerSide.Left, PickTowerLaneType.Dynamic, 4, 192, 48)));
            Assert.Equal("Cama de Dinámico de 45\" (1 posición)", PickTowerBeds.DescriptionOf(new PickTowerBed(1, PickTowerSide.Left, PickTowerLaneType.Dynamic, 1, 45, 48)));
            Assert.Equal("Cama de Push Back de 294.5\"", PickTowerBeds.DescriptionOf(new PickTowerBed(2, PickTowerSide.Right, PickTowerLaneType.PushBack, 6, 294.5, 0)));
            Assert.Equal("Cama de célula de picking de 196\"", PickTowerBeds.DescriptionOf(new PickTowerBed(1, PickTowerSide.Left, PickTowerLaneType.PickCell, 4, 196, 0)));
            Assert.Equal(string.Empty, PickTowerBeds.DescriptionOf(null!));

            Assert.Equal("Cama de Dinámico", PickTowerBeds.NameOf(PickTowerLaneType.Dynamic));
            Assert.Equal("Cama de Push Back", PickTowerBeds.NameOf(PickTowerLaneType.PushBack));
            Assert.Equal("Cama de célula de picking", PickTowerBeds.NameOf(PickTowerLaneType.PickCell));
        }

        [Fact]
        public void TwoDinamicoBedsOfTheSameLengthButOtherPositionsAreTwoKinds()
        {
            // 4 × 49 and 5 × 39.2 are both 192" of bed, but they brake differently.
            var levels = new[]
            {
                new PickTowerLevel(6, 49, new PickTowerLane(PickTowerLaneType.Dynamic, 4), PickTowerLane.Empty),
                new PickTowerLevel(105, 39.2, new PickTowerLane(PickTowerLaneType.Dynamic, 5), PickTowerLane.Empty),
            };
            var section = PickTowerExample.Create() with { Levels = levels };

            var beds = PickTowerBeds.Components(section, Catalog);

            Assert.Equal(new[] { "Cama de Dinámico de 192\" (4 posiciones)", "Cama de Dinámico de 192\" (5 posiciones)" }, beds.Select(bed => bed.Description));
            Assert.Equal(new[] { 3, 4 }, beds.Select(bed => bed.Pieces.Where(piece => piece.Category == FlowBedBomBuilder.Brake).Sum(piece => piece.Quantity)));
            Assert.Throws<ArgumentException>(() => PickTowerBeds.Components(section with { Fronts = 0 }, Catalog));
            Assert.Throws<ArgumentNullException>(() => PickTowerBeds.Components(null!, Catalog));
        }

        [Fact]
        public void TheTotalOfTheDrawingKeepsACellApartFromAPushBackAndJoinsEqualBedsOfTwoTowers()
        {
            // Review of Lote 6 (D-52): the total joins components by category, length and pieces.
            var cellLevel = new PickTowerLevel(6, 49, new PickTowerLane(PickTowerLaneType.PickCell, 4), new PickTowerLane(PickTowerLaneType.PushBack, 4));
            var one = PickTowerExample.Create() with { Levels = new[] { cellLevel } };
            var two = PickTowerExample.Create() with { Fronts = 10 };

            var total = ConsolidatedBomBuilder.Build(new[]
            {
                new ConsolidatedRackBom { Name = "Torre 1", Kind = "Torre", Bom = PickTowerBom.Build(one, Catalog) },
                new ConsolidatedRackBom { Name = "Torre 2", Kind = "Torre", Bom = PickTowerBom.Build(two, Catalog) },
            }).GrandTotal;

            var beds = total.Components.Where(component => component.Category.StartsWith("Cama", StringComparison.Ordinal)).ToList();
            Assert.Equal(
                new[]
                {
                    ("Cama de célula de picking de 196\"", 20),
                    ("Cama de Push Back de 196\"", 20),
                    ("Cama de Dinámico de 192\" (4 posiciones)", 20),
                    ("Cama de Push Back de 294\"", 40),
                    ("Cama de Dinámico de 633\" (13 posiciones)", 10),
                },
                beds.Select(bed => (bed.Description, bed.Quantity)));
        }

        [Fact]
        public void ACellAndAPushBackOfTheSameLengthAreTwoKindsOfBed()
        {
            var level = new PickTowerLevel(6, 49, new PickTowerLane(PickTowerLaneType.PickCell, 4), new PickTowerLane(PickTowerLaneType.PushBack, 4));
            var section = PickTowerExample.Create() with { Levels = new[] { level } };

            var beds = PickTowerBom.Build(section, Catalog).Components.Skip(1).ToList();

            Assert.Equal(new[] { ("Cama de célula de picking", "Cama de célula de picking de 196\""), ("Cama de Push Back", "Cama de Push Back de 196\"") },
                beds.Select(bed => (bed.Category, bed.Description)));
            Assert.All(beds, bed => Assert.Equal(section.Fronts, bed.Quantity));
        }

        private static int BrakesOf(int positions, double depth)
        {
            var bed = new PickTowerBed(1, PickTowerSide.Left, PickTowerLaneType.Dynamic, positions,
                PickTowerBeds.LengthOf(PickTowerLaneType.Dynamic, positions * depth), PickTowerBeds.PalletDepthOf(PickTowerLaneType.Dynamic, depth));
            return PickTowerBeds.PiecesOf(bed, Catalog).Where(piece => piece.Category == FlowBedBomBuilder.Brake).Sum(piece => piece.Quantity);
        }

        private static (string, string, double, int) Key(BomLine line) => (line.Category, line.ProfileId, line.Length, line.Quantity);
    }
}
