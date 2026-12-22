using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Systems.Mezzanine;

namespace RackCad.Application.Systems.SteelBeams
{
    /// <summary>
    /// I-88: how a measure of a beam is written and read. A shop reads fractions, so one that is a whole number of thirty-seconds is written as one («1 1/4», «5/32»)
    /// and any other with up to four decimals, those of a gauge («0.0747»).
    /// </summary>
    public static class SteelBeamNumbers
    {
        private const double Tolerance = 1e-6;

        public static string Plain(double value)
        {
            if (value < 0) return "-" + Plain(-value);
            var parts = Math.Round(value * 32);
            if (Math.Abs(value * 32 - parts) > Tolerance * 32) return Math.Round(value, 4).ToString("0.####", CultureInfo.InvariantCulture);
            var (whole, rest, of) = ((long)(parts / 32), (long)parts % 32, 32L);
            if (rest == 0) return whole.ToString(CultureInfo.InvariantCulture);
            for (; rest % 2 == 0; rest /= 2) of /= 2;
            return (whole > 0 ? whole.ToString(CultureInfo.InvariantCulture) + " " : string.Empty) + rest.ToString(CultureInfo.InvariantCulture) + "/" + of.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>The same with the mark of inches: «3/8"».</summary>
        public static string Inches(double value) => Plain(value) + "\"";

        /// <summary>Reads a measure as the rest of the window does: «92.5», «92,5», «36 5/16», with or without its unit; false for anything else, a negative one included.</summary>
        public static bool TryParse(string text, out double value)
        {
            if (!MezzanineNumbers.TryParse(text, out value)) return false;
            value = Math.Round(value, 6);
            return true;
        }

        /// <summary>«1», «1 y 2», «1, 3 y 4», and «1 a 6» when there is no gap.</summary>
        internal static string Listed(IReadOnlyList<int> numbers)
        {
            if (numbers.Count > 2 && numbers.Last() - numbers[0] == numbers.Count - 1) return numbers[0] + " a " + numbers.Last();
            return Listed(numbers.Select(number => number.ToString(CultureInfo.InvariantCulture)).ToArray());
        }

        internal static string Listed(IReadOnlyList<string> texts) => texts.Count < 2 ? string.Concat(texts) : string.Join(", ", texts.Take(texts.Count - 1)) + " y " + texts[^1];
    }

    /// <summary>One thickness or one diameter a list offers.</summary>
    public sealed record SteelBeamSize(double Value, string Label);

    /// <summary>I-88 (D-12): the thicknesses and the diameters a page offers. Any other is written by hand; what is stored is always the measure, never the name.</summary>
    public static class SteelBeamSizes
    {
        /// <summary>The usual gauges of plain steel sheet (Manufacturers' Standard Gauge) and the plates sold by fraction.</summary>
        public static IReadOnlyList<SteelBeamSize> Thicknesses { get; } = new[]
        {
            Gauge(18, 0.0478), Gauge(16, 0.0598), Gauge(14, 0.0747), Gauge(12, 0.1046), Gauge(11, 0.1196), Gauge(10, 0.1345), Gauge(7, 0.1793),
        }.Concat(new[] { 0.1875, 0.25, 0.3125, 0.375, 0.5, 0.625, 0.75, 0.875, 1, 1.25, 1.5, 2 }.Select(value => new SteelBeamSize(value, SteelBeamNumbers.Inches(value)))).ToArray();

        /// <summary>The standard holes: a sixteenth over the bolt up to 7/8", an eighth from 1".</summary>
        public static IReadOnlyList<SteelBeamSize> HoleDiameters { get; } = new[]
        {
            Hole(0.5625, "1/2"), Hole(0.6875, "5/8"), Hole(0.8125, "3/4"), Hole(0.9375, "7/8"), Hole(1.125, "1"), Hole(1.375, "1 1/4"),
        };

        /// <summary>The name of that value in the list, or null when it is not one of it.</summary>
        public static SteelBeamSize Find(IReadOnlyList<SteelBeamSize> sizes, double value) => sizes.FirstOrDefault(size => Math.Abs(size.Value - value) < 1e-6);

        /// <summary>How a thickness is written: «Calibre 12», «3/8"» or the measure typed.</summary>
        public static string ThicknessText(double value) => Find(Thicknesses, value)?.Label ?? SteelBeamNumbers.Inches(value);

        private static SteelBeamSize Gauge(int gauge, double value) => new SteelBeamSize(value, "Calibre " + gauge.ToString(CultureInfo.InvariantCulture));

        private static SteelBeamSize Hole(double value, string bolt) => new SteelBeamSize(value, SteelBeamNumbers.Inches(value) + " (tornillo de " + bolt + "\")");
    }
}
