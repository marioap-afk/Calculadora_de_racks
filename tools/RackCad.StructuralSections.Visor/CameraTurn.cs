using System;

namespace RackCad.StructuralSections.Visor
{
    /// <summary>
    /// The turn of the camera (§3 of the design): 24 steps of 15 degrees round the Z axis of the WORLD, whatever the placement of the
    /// piece, with the tilt of the isometric. The piece never moves. Step 3 looks from where the isometric does.
    /// </summary>
    public static class CameraTurn
    {
        public const int Steps = 24;

        public const int DegreesPerStep = 15;

        /// <summary>What points up in the picture.</summary>
        public static readonly WorldPoint Up = new WorldPoint(0, 0, 1);

        /// <summary>The angle of a step, counted from +X towards +Y.</summary>
        public static int Degrees(int step)
        {
            if (step < 0 || step >= Steps)
            {
                throw new ArgumentOutOfRangeException(nameof(step), step, "La vuelta tiene 24 pasos, del 0 al 23.");
            }

            return step * DegreesPerStep;
        }

        /// <summary>
        /// Where a step looks from. It is written exactly as the design writes it, because the engine repeats a line or not depending on
        /// the last decimal of this direction (EXP-08 of the Discovery).
        /// </summary>
        public static WorldPoint From(int step)
        {
            var angle = Degrees(step) * Math.PI / 180.0;
            var flat = Math.Sqrt(2.0 / 3.0);

            return new WorldPoint(Math.Cos(angle) * flat, Math.Sin(angle) * flat, 1.0 / Math.Sqrt(3.0));
        }
    }
}
