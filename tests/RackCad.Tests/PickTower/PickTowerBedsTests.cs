using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.FlowBed;
using RackCad.Application.Systems.PickTower;
using RackCad.Domain.Systems.FlowBed;
using RackCad.Domain.Systems.PickTower;
using Xunit;

namespace RackCad.Tests.PickTower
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
            Assert.Equal(PickTowerBeds.DynamicClearance, 4);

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
        public void ADinamicoBedHasOneBrakeLessThanItsPositions(int positions, int brakes)
        {
            var bed = new PickTowerBed(1, PickTowerSide.Left, PickTowerLaneType.Dynamic, positions,
                PickTowerBeds.LengthOf(PickTowerLaneType.Dynamic, positions * 49.0), PickTowerBeds.PalletDepthOf(PickTowerLaneType.Dynamic, 49));

            var pieces = PickTowerBeds.PiecesOf(bed, Catalog);

            Assert.Equal(brakes, pieces.Where(piece => piece.Category == FlowBedBomBuilder.Brake).Sum(piece => piece.Quantity));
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
            Assert.All(beds, bed => Assert.Equal(SystemBomBuilder.Cama, bed.Category));
            Assert.All(beds, bed => Assert.Null(bed.ProfileId));
            Assert.Equal(
                new[]
                {
                    ("Cama de Dinámico de 192\" (nivel 1, los dos lados)", 192.0, 40),
                    ("Cama de Push Back de 294\" (niveles 2 y 3, los dos lados)", 294.0, 80),
                    ("Cama de Dinámico de 633\" (nivel 4, izquierda)", 633.0, 20),
                },
                beds.Select(bed => (bed.Description, bed.Length, bed.Quantity)));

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
        public void AKindOfBedSaysWhereItGoes()
        {
            PickTowerBed At(int level, PickTowerSide side) => new(level, side, PickTowerLaneType.PushBack, 6, 294, 0);

            Assert.Equal("nivel 1, los dos lados", PickTowerBeds.WhereText(new[] { At(1, PickTowerSide.Left), At(1, PickTowerSide.Right) }));
            Assert.Equal("niveles 1, 2 y 5, derecha", PickTowerBeds.WhereText(new[] { At(1, PickTowerSide.Right), At(2, PickTowerSide.Right), At(5, PickTowerSide.Right) }));
            Assert.Equal("nivel 1, izquierda; nivel 2, los dos lados",
                PickTowerBeds.WhereText(new[] { At(1, PickTowerSide.Left), At(2, PickTowerSide.Left), At(2, PickTowerSide.Right) }));
            Assert.Equal(string.Empty, PickTowerBeds.WhereText(Array.Empty<PickTowerBed>()));

            Assert.Equal("Cama de Dinámico", PickTowerBeds.NameOf(PickTowerLaneType.Dynamic));
            Assert.Equal("Cama de Push Back", PickTowerBeds.NameOf(PickTowerLaneType.PushBack));
            Assert.Equal("Cama de célula de picking", PickTowerBeds.NameOf(PickTowerLaneType.PickCell));
        }

        [Fact]
        public void ACellAndAPushBackOfTheSameLengthAreTwoKindsOfBed()
        {
            var level = new PickTowerLevel(6, 49, new PickTowerLane(PickTowerLaneType.PickCell, 4), new PickTowerLane(PickTowerLaneType.PushBack, 4));
            var section = PickTowerExample.Create() with { Levels = new[] { level } };

            var beds = PickTowerBom.Build(section, Catalog).Components.Skip(1).ToList();

            Assert.Equal(new[] { "Cama de célula de picking de 196\" (nivel 1, izquierda)", "Cama de Push Back de 196\" (nivel 1, derecha)" },
                beds.Select(bed => bed.Description));
            Assert.All(beds, bed => Assert.Equal(section.Fronts, bed.Quantity));
        }

        private static (string, string, double, int) Key(BomLine line) => (line.Category, line.ProfileId, line.Length, line.Quantity);
    }
}
