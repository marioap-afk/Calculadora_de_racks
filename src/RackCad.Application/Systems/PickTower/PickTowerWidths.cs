using RackCad.Application.Systems.Dynamic;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 15): the length of the beams of a tower, by the rule of the Dinámico and the Push Back for a front of one pallet: the front of the
    /// pallet and 8 in (<see cref="DynamicFrontGeometry.AutoBeamLength"/>: 2 in of play and 6 in of the beams at their ends). It follows the pallet
    /// until somebody writes it; a front may still have its own.
    /// </summary>
    public static class PickTowerWidths
    {
        /// <summary>
        /// The tower with its width calculated, when it follows its pallet; one written by hand stays. Every change of a tower goes through here, as
        /// through <see cref="PickTowerHeights.Settled"/>.
        /// </summary>
        public static PickTowerRack Settled(PickTowerRack rack)
        {
            if (rack == null || !rack.IsFrontWidthCalculated) return rack;
            var width = Calculated(rack);
            return width.Equals(rack.FrontWidth) ? rack : rack with { FrontWidth = width };
        }

        /// <summary>The width written by hand, or null to go back to the calculated one.</summary>
        public static PickTowerRack With(PickTowerRack rack, double? width) =>
            Settled(width.HasValue ? rack with { FrontWidth = width.Value, IsFrontWidthCalculated = false } : rack with { IsFrontWidthCalculated = true });

        /// <summary>What the front of the pallet of the tower asks for: one pallet in each front.</summary>
        public static double Calculated(PickTowerRack rack) => DynamicFrontGeometry.AutoBeamLength(rack.PalletFront, 1, 0);
    }
}
