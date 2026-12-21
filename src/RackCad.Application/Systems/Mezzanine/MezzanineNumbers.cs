using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>I-78 (Lote 5): how a measure of the mezzanine is written, at most two decimals with a point, and read.</summary>
    public static class MezzanineNumbers
    {
        public static string Plain(double value) => Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);

        /// <summary>The same with the separator of thousands.</summary>
        public static string Grouped(double value) => Math.Round(value, 2).ToString("#,0.##", CultureInfo.InvariantCulture);

        /// <summary>
        /// Reads a measure in inches: «92.5», «92,5», «36 5/16», with or without a final «"» or «in»; false for anything else, a negative one included.
        /// </summary>
        public static bool TryParse(string text, out double value)
        {
            value = 0.0;
            var match = Regex.Match(text ?? string.Empty, "^\\s*(?:([0-9]+(?:[.,][0-9]+)?|[.,][0-9]+)|(?:([0-9]+)\\s+)?([0-9]+)\\s*/\\s*([0-9]+))\\s*(?:\"|in)?\\s*$", RegexOptions.IgnoreCase);
            if (!match.Success) return false;
            double Of(int group) => match.Groups[group].Success ? double.Parse(match.Groups[group].Value.Replace(',', '.'), CultureInfo.InvariantCulture) : 0.0;
            value = match.Groups[1].Success ? Of(1) : Of(2) + Of(3) / Of(4);
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
