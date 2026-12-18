using System;
using System.Collections.Generic;

namespace RackCad.Application.Systems.Shared.Access
{
    /// <summary>
    /// I-78 Lote 2: a fixed ladder (escala marina) laid out for a rise: its rungs evenly spaced no more than 12" apart, the last one at the
    /// landing; its side rails up to 42" above the landing; and its cage from 2.00 m up to the top of the rails, with a hoop at each end and
    /// no two hoops more than 48" apart. All in inches.
    /// </summary>
    public sealed record FixedLadderLayout(double Rise, double Width, int Rungs, double RungSpacing, double RailLength, bool HasCage, int Hoops)
    {
        /// <summary>The two side rails.</summary>
        public int SideRails => 2;

        /// <summary>The height of the cage, from where it starts to the top of the rails; zero without a cage.</summary>
        public double CageHeight => HasCage ? Math.Max(0, Rise + AccessStandards.LadderRailExtension - AccessStandards.LadderCageStart) : 0;
    }

    /// <summary>I-78 Lote 2 (ADR-0072): lays out a fixed ladder and checks it against the norm. Pure.</summary>
    public static class FixedLadderDesign
    {
        /// <summary>The layout for that rise and width; null when they are not positive.</summary>
        public static FixedLadderLayout Lay(double rise, double width = AccessStandards.LadderWidth)
        {
            if (!(rise > 0) || !(width > 0)) return null;
            var rungs = Math.Max(1, (int)Math.Ceiling(rise / AccessStandards.LadderRungSpacing - 1e-9));
            var rails = rise + AccessStandards.LadderRailExtension;
            var cage = rise > AccessStandards.LadderCageStart;
            var hoops = cage ? 1 + Math.Max(1, (int)Math.Ceiling((rails - AccessStandards.LadderCageStart) / AccessStandards.LadderHoopSpacing - 1e-9)) : 0;
            return new FixedLadderLayout(rise, width, rungs, rise / rungs, rails, cage, hoops);
        }

        /// <summary>The rules of a fixed ladder: narrower than 16" stops it; above 6 m the norm asks for a fall arrest system, which is said.</summary>
        public static IEnumerable<AccessIssue> Check(double rise, double width, int? row = null)
        {
            if (!(width > 0)) yield return AccessIssue.Error("Escala marina: el ancho debe ser mayor que cero.", row);
            else if (width < AccessStandards.LadderWidthLimit)
                yield return AccessIssue.Error("Escala marina de " + AccessNumbers.Inches(width) + " de ancho: la norma pide al menos "
                                               + AccessNumbers.Inches(AccessStandards.LadderWidthLimit) + " (OSHA 1910.23; NOM-001-STPS: 40 cm).", row);

            // OSHA 1910.28(b)(9): a fixed ladder that climbs more than 24 ft needs a fall arrest system (a cage alone no longer suffices).
            if (rise > 288.0)
                yield return AccessIssue.Warning("Escala marina de " + AccessNumbers.Inches(rise) + ": sube más de 24 ft; la norma pide un sistema "
                                                 + "anticaídas además de la jaula (OSHA 1910.28).", row);
        }
    }
}
