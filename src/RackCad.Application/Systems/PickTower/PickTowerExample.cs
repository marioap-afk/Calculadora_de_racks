using System;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 7): the tower the page starts with, the one of the sample the Owner approved: 34 fronts, a central tunnel, two tunnels across
    /// on side B, two aisles with their floors (Lote 11), two levels of Push Back from each face and one that crosses the tower.
    /// </summary>
    public static class PickTowerExample
    {
        public const string Name = "Torre 1";

        private static readonly int[] FloorFronts = { 1, 3, 4, 6, 8, 9, 11, 12, 14, 15, 17, 18, 20, 22, 23, 25, 26, 28, 29, 31, 32, 34 };

        /// <summary>The same tower with the safety of a new rack (Lote 9).</summary>
        public static PickTowerRack Create(RackCatalog catalog) => Create() with { Safety = PickTowerSafetyRules.Defaults(catalog) };

        public static PickTowerRack Create()
        {
            var pushBack = new PickTowerBed(PickTowerBedKind.PushBack, 9);
            var floor = new PickTowerBed(PickTowerBedKind.Floor, 5);
            var fronts = Enumerable.Range(1, 34).Select(number =>
            {
                var onFloor = FloorFronts.Contains(number) ? floor : PickTowerBed.Empty;
                return new PickTowerFront(number == 7 || number == 21 ? PickTowerFrontUse.Aisle : PickTowerFrontUse.Loaded, null, new[]
                {
                    new PickTowerCell(onFloor, onFloor, null),
                    new PickTowerCell(pushBack, pushBack, null),
                    new PickTowerCell(pushBack, pushBack, null),
                    PickTowerCell.Crossing(18, loadedAtB: false),
                });
            }).ToArray();

            return new PickTowerRack
            {
                Name = Name,
                Construction = FrameConstruction.StructuralBolted,
                Height = 324,
                IsHeightCalculated = true,
                HeadersA = 3,
                HeadersB = 3,
                HeaderDepth = 40,
                SeparatorDepth = 40,
                HasTunnel = true,
                TunnelWidth = 292,
                TunnelClear = 86.6,
                TunnelBeam = 21,
                CrossTunnelBeam = 18,
                UpperHeaderDepth = 48,
                PalletFront = 40,
                PalletDepth = 38,
                PalletHeight = 48,
                FrontWidth = PickTowerRack.DefaultFrontWidth,
                IsFrontWidthCalculated = true, // Lote 15: 40 in of pallet and 8 in
                Levels = new double[] { 109, 189, 269 },
                Fronts = fronts,
                CrossTunnels = new[] { new PickTowerCrossTunnel(PickTowerSide.B, 9, 13), new PickTowerCrossTunnel(PickTowerSide.B, 23, 27) },
                Floors = new PickTowerFloors { IsOn = true },
            };
        }
    }
}
