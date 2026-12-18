using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.Application.Systems.Shared.Access
{
    /// <summary>
    /// I-78 Lote 2: what a straight stair must climb and how: the rise from the floor to the top landing, its clear width, the highest riser
    /// allowed, the tread and the highest rise of one flight before a landing (all in inches).
    /// </summary>
    public sealed record StairSpec(double Rise, double Width, double MaxRiser, double Tread, double MaxFlightRise = AccessStandards.StairMaxFlightRise)
    {
        /// <summary>A stair with the defaults of <see cref="AccessStandards"/> for that rise and width.</summary>
        public static StairSpec Default(double rise, double width = AccessStandards.StairWidth) =>
            new StairSpec(rise, width, AccessStandards.StairMaxRiser, AccessStandards.StairTread);
    }

    /// <summary>I-78 Lote 2: one flight of a stair: its risers, its treads (one fewer: the top step is the landing) and its run and rise.</summary>
    public sealed record StairFlight(int Risers, double Riser, double Tread)
    {
        public int Treads => Math.Max(0, Risers - 1);

        /// <summary>The horizontal length of the flight.</summary>
        public double Run => Treads * Tread;

        public double Rise => Risers * Riser;

        /// <summary>The length of a stringer (a side of the flight), along the slope.</summary>
        public double StringerLength => Math.Sqrt(Run * Run + Rise * Rise);
    }

    /// <summary>
    /// I-78 Lote 2: a straight stair laid out: every riser the same, the flights split so none climbs more than the rise allowed (the first
    /// flights take the extra riser), a landing between two flights, and its footprint along the direction of travel.
    /// </summary>
    public sealed record StairLayout(StairSpec Spec, int Risers, double Riser, IReadOnlyList<StairFlight> Flights, double LandingDepth)
    {
        /// <summary>The landings between flights (the floor and the top landing are not counted).</summary>
        public int Landings => Math.Max(0, Flights.Count - 1);

        public int Treads => Flights.Sum(f => f.Treads);

        /// <summary>The horizontal length the stair takes from its first riser to the edge it climbs to.</summary>
        public double TotalRun => Flights.Sum(f => f.Run) + Landings * LandingDepth;

        /// <summary>The angle of the stair, from the riser and the tread.</summary>
        public double AngleDegrees => Spec.Tread > 0 ? Math.Atan(Riser / Spec.Tread) * 180.0 / Math.PI : 90.0;

        /// <summary>The stringers: two per flight.</summary>
        public int Stringers => 2 * Flights.Count;

        /// <summary>The handrail of the stair: one on each side of each flight, as long as its stringer.</summary>
        public double HandrailLength => 2 * Flights.Sum(f => f.StringerLength);
    }

    /// <summary>I-78 Lote 2 (ADR-0072): lays out a straight stair and checks it against the norm. Pure.</summary>
    public static class StairDesign
    {
        /// <summary>The layout of <paramref name="spec"/>; null when its numbers cannot make a stair (a rise, a riser or a tread that is not positive).</summary>
        public static StairLayout Lay(StairSpec spec)
        {
            if (spec == null || !(spec.Rise > 0) || !(spec.MaxRiser > 0) || !(spec.Tread > 0) || !(spec.Width > 0)) return null;

            var risers = Math.Max(1, (int)Math.Ceiling(spec.Rise / spec.MaxRiser - 1e-9));
            var riser = spec.Rise / risers;
            var flightRise = spec.MaxFlightRise > 0 ? spec.MaxFlightRise : AccessStandards.StairMaxFlightRise;
            // As many risers as fit under the highest rise of a flight, and as many flights as that needs: no flight climbs more than
            // 144" even when it takes an extra riser (review of I-78 L02: 287" in 2 flights put 147" in the first one).
            var perFlight = Math.Max(1, (int)Math.Floor(flightRise / riser + 1e-9));
            var flights = Math.Max(1, (risers + perFlight - 1) / perFlight);

            // The risers split as evenly as they can; the first flights take the extra ones.
            var list = new List<StairFlight>();
            for (var i = 0; i < flights; i++) list.Add(new StairFlight(risers / flights + (i < risers % flights ? 1 : 0), riser, spec.Tread));

            var landing = Math.Min(AccessStandards.LandingMaxDepth, Math.Max(AccessStandards.LandingMinDepth, spec.Width));
            return new StairLayout(spec, risers, riser, list, landing);
        }

        /// <summary>
        /// The rules of a stair: a width, a riser or a tread past the limits of OSHA stops it; a riser past the one asked, a stair narrower
        /// than the IBC asks or an angle out of 30° to 50° is only said. <paramref name="row"/> is the row of the page the stair comes from.
        /// </summary>
        public static IEnumerable<AccessIssue> Check(StairSpec spec, int? row = null, string name = "Escalera")
        {
            if (spec == null) return Array.Empty<AccessIssue>();
            return CheckSteps(spec.MaxRiser, spec.Tread, row).Concat(CheckWidth(spec.Width, row, name)).Concat(CheckAngle(spec, row, name)).ToList();
        }

        /// <summary>The rules of the steps alone (the highest riser and the tread), for a page that asks them once for all its stairs.</summary>
        public static IEnumerable<AccessIssue> CheckSteps(double maxRiser, double tread, int? row = null)
        {
            if (!(maxRiser > 0)) yield return AccessIssue.Error("Peralte máximo: escribe una medida mayor que cero.", row);
            else if (maxRiser > AccessStandards.StairRiserLimit)
                yield return AccessIssue.Error("Peralte máximo de " + AccessNumbers.Inches(maxRiser) + ": la norma no deja pasar de "
                                               + AccessNumbers.Inches(AccessStandards.StairRiserLimit) + " (OSHA 1910.25).", row);
            else if (maxRiser > AccessStandards.StairMaxRiser)
                yield return AccessIssue.Warning("Peralte máximo de " + AccessNumbers.Inches(maxRiser) + ": pasa de "
                                                 + AccessNumbers.Inches(AccessStandards.StairMaxRiser) + ", lo que pide el IBC si el piso lo usa gente que no es del almacén.", row);

            if (!(tread > 0)) yield return AccessIssue.Error("Huella: escribe una medida mayor que cero.", row);
            else if (tread < AccessStandards.StairTreadLimit)
                yield return AccessIssue.Error("Huella de " + AccessNumbers.Inches(tread) + ": la norma pide al menos "
                                               + AccessNumbers.Inches(AccessStandards.StairTreadLimit) + " (OSHA 1910.25).", row);
            else if (tread < AccessStandards.StairTread)
                yield return AccessIssue.Warning("Huella de " + AccessNumbers.Inches(tread) + ": el IBC pide "
                                                 + AccessNumbers.Inches(AccessStandards.StairTread) + " si el piso lo usa gente que no es del almacén.", row);
        }

        /// <summary>The rules of the width of a stair.</summary>
        public static IEnumerable<AccessIssue> CheckWidth(double width, int? row = null, string name = "Escalera")
        {
            if (!(width > 0)) yield return AccessIssue.Error(name + ": el ancho debe ser mayor que cero.", row);
            else if (width < AccessStandards.StairWidthLimit)
                yield return AccessIssue.Error(name + " de " + AccessNumbers.Inches(width) + " de ancho: la norma pide al menos "
                                               + AccessNumbers.Inches(AccessStandards.StairWidthLimit) + " (OSHA 1910.25; NOM-001-STPS: 56 cm).", row);
            else if (width < AccessStandards.StairWidth)
                yield return AccessIssue.Warning(name + " de " + AccessNumbers.Inches(width) + " de ancho: el IBC pide "
                                                 + AccessNumbers.Inches(AccessStandards.StairWidth) + " si la usa gente que no es del almacén.", row);
        }

        /// <summary>The rule of the angle: out of 30° to 50° is said.</summary>
        public static IEnumerable<AccessIssue> CheckAngle(StairSpec spec, int? row = null, string name = "Escalera")
        {
            var layout = Lay(spec);
            if (layout == null) yield break;
            if (layout.AngleDegrees < AccessStandards.StairMinAngle || layout.AngleDegrees > AccessStandards.StairMaxAngle)
                yield return AccessIssue.Warning(name + ": queda a " + AccessNumbers.Plain(layout.AngleDegrees) + "°; la norma pide de "
                                                 + AccessNumbers.Plain(AccessStandards.StairMinAngle) + "° a " + AccessNumbers.Plain(AccessStandards.StairMaxAngle)
                                                 + "° (OSHA 1910.25). Cambia el peralte o la huella.", row);
        }
    }
}
