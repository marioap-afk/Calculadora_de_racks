using System.Linq;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>
    /// I-88: a column turned around its axis, with all it has: a frame stands its columns with a flange towards the beam. What goes in a place of the section, like a gusset in its
    /// flanges, turns with it; what is said by a side, like a beam that arrives, goes to the side it ends at.
    /// </summary>
    public static class SteelColumnTurns
    {
        /// <summary>The same turned that many quarters: what was at its front goes to its right.</summary>
        public static SteelColumnContent Turned(SteelColumnContent content, int quarters)
        {
            for (var at = (quarters % 4 + 4) % 4; at > 0; at--) content = Quarter(content);
            return content;
        }

        /// <summary>The base plate turned half around, as the one of the other column of a frame.</summary>
        internal static SteelColumnBasePlate Turned(SteelColumnBasePlate plate, int quarters)
        {
            for (var at = (quarters % 4 + 4) % 4; at > 0; at--) plate = Quarter(plate);
            return plate;
        }

        private static SteelColumnContent Quarter(SteelColumnContent content) => content with
        {
            Rotation = (content.Rotation + 90) % 360,
            Base = Quarter(content.Base),
            Cap = content.Cap is not { } cap ? null : cap with
            {
                Width = cap.Depth, Depth = cap.Width, MoveX = cap.MoveZ, MoveZ = Minus(cap.MoveX), BeamRunsDeep = !cap.BeamRunsDeep,
                Holes = cap.Holes is not { } holes ? null : holes with { Across = holes.Deep, Deep = holes.Across, SpacingX = holes.SpacingZ, SpacingZ = holes.SpacingX },
            },
            Arrivals = content.Arrivals.Select(arrival => arrival with { Face = Quarter(arrival.Face) }).ToArray(),
        };

        private static SteelColumnBasePlate Quarter(SteelColumnBasePlate plate) => plate == null ? null : plate with
        {
            Width = plate.Depth, Depth = plate.Width, MoveX = plate.MoveZ, MoveZ = Minus(plate.MoveX), AnchorsAcross = plate.AnchorsDeep, AnchorsDeep = plate.AnchorsAcross, EdgeX = plate.EdgeZ, EdgeZ = plate.EdgeX,
            GroutHole = plate.GroutHole is not { } hole ? null : hole with { X = hole.Z, Z = Minus(hole.X) },
        };

        private static SteelColumnFace Quarter(SteelColumnFace face) => face switch
        {
            SteelColumnFace.Front => SteelColumnFace.Right,
            SteelColumnFace.Right => SteelColumnFace.Back,
            SteelColumnFace.Back => SteelColumnFace.Left,
            _ => SteelColumnFace.Front,
        };

        private static double Minus(double value) => value == 0 ? 0 : -value; // never «-0»
    }
}
