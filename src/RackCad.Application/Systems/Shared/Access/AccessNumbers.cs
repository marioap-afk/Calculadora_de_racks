using System;
using System.Globalization;

namespace RackCad.Application.Systems.Shared.Access
{
    /// <summary>
    /// I-78 Lote 2: how the pages of the accesses (mezzanine, and the picking tower when it takes these pieces) read and write their numbers,
    /// pure so a page, its list of pieces and its drawing say them alike. A length is in inches: «196», «196.5», «196,5» (with no point),
    /// «36 5/16», «5/16», with or without a final «"» or «in». A count is a whole number.
    /// </summary>
    public static class AccessNumbers
    {
        private const double SquareInchesPerSquareMetre = 1550.0031;
        private const double InchesPerMetre = 39.37007874;

        /// <summary>A length in inches as a page and a drawing say it: up to two decimals and the inch mark, «196.5"».</summary>
        public static string Inches(double value) => Plain(value) + "\"";

        /// <summary>A length in inches without the mark, as the fields of a page show it: «196.5».</summary>
        public static string Plain(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "?";
            var rounded = Math.Round(value, 2, MidpointRounding.AwayFromZero);
            if (rounded == 0) rounded = 0; // never «-0»
            return rounded.ToString("0.##", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// I-78 Lote 3: a length as a field of a page writes it so it reads back EXACTLY (<see cref="TryParseLength"/>): as
        /// <see cref="Plain"/> when that is exact («196.5»), else as a fraction of up to 1/64 («240 1/16»), else with every digit it needs.
        /// A design brought from the drawing and updated untouched keeps its numbers.
        /// </summary>
        public static string Field(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "?";
            var plain = Plain(value);
            if (TryParseLength(plain, out var back) && back.Equals(value + 0.0)) return plain;

            var sign = value < 0 ? "-" : string.Empty;
            var magnitude = Math.Abs(value);
            var whole = Math.Floor(magnitude);
            for (var denominator = 2; denominator <= 64; denominator *= 2)
            {
                var numerator = (magnitude - whole) * denominator;
                if (numerator != Math.Floor(numerator)) continue;
                var text = sign + (whole > 0 ? whole.ToString("0", CultureInfo.InvariantCulture) + " " : string.Empty)
                           + ((long)numerator).ToString(CultureInfo.InvariantCulture) + "/" + denominator.ToString(CultureInfo.InvariantCulture);
                if (TryParseLength(text, out back) && back == value) return text;
            }

            var digits = value.ToString("R", CultureInfo.InvariantCulture);
            return TryParseLength(digits, out back) && back == value ? digits : plain;
        }

        /// <summary>A length in inches said in metres with two decimals: «5.00 m».</summary>
        public static string Metres(double inches) =>
            (Math.Round(inches / InchesPerMetre, 2, MidpointRounding.AwayFromZero) + 0.0).ToString("0.00", CultureInfo.InvariantCulture) + " m";

        /// <summary>An area in square inches said in square metres with two decimals: «95.13 m²».</summary>
        public static string SquareMetres(double squareInches) =>
            (Math.Round(squareInches / SquareInchesPerSquareMetre, 2, MidpointRounding.AwayFromZero) + 0.0).ToString("N2", CultureInfo.InvariantCulture) + " m²";

        /// <summary>An area in square inches said in square feet, whole: «1,024 ft²».</summary>
        public static string SquareFeet(double squareInches) =>
            Math.Round(squareInches / 144.0, 0, MidpointRounding.AwayFromZero).ToString("N0", CultureInfo.InvariantCulture) + " ft²";

        /// <summary>A count with the separator of thousands: «1,234».</summary>
        public static string Count(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

        /// <summary>Reads a length in inches; false for anything else (an empty text included).</summary>
        public static bool TryParseLength(string text, out double value)
        {
            value = 0;
            var s = (text ?? string.Empty).Trim();
            if (s.EndsWith("\"", StringComparison.Ordinal)) s = s.Substring(0, s.Length - 1).TrimEnd();
            else if (s.EndsWith("in", StringComparison.OrdinalIgnoreCase)) s = s.Substring(0, s.Length - 2).TrimEnd();
            if (s.Length == 0) return false;

            var slash = s.IndexOf('/');
            if (slash < 0) return TryParseDecimal(s, out value);

            // «36 5/16» or «5/16», with one sign in front of all of it.
            var sign = 1;
            if (s.StartsWith("-", StringComparison.Ordinal))
            {
                sign = -1;
                s = s.Substring(1).TrimStart();
                slash = s.IndexOf('/');
                if (slash < 0) return false;
            }

            var space = s.LastIndexOf(' ', slash);
            var whole = 0.0;
            if (space >= 0 && (!TryParseDecimal(s.Substring(0, space), out whole) || whole < 0 || s.Substring(0, space).Contains("-"))) return false;
            var parts = s.Substring(space + 1).Split('/');
            if (parts.Length != 2) return false;
            if (!int.TryParse(parts[0].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var numerator)) return false;
            if (!int.TryParse(parts[1].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var denominator) || denominator == 0) return false;
            value = sign * (whole + (double)numerator / denominator);
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        /// <summary>Reads a whole count, with its sign; false for anything else (an empty text or a decimal included).</summary>
        public static bool TryParseCount(string text, out int value) =>
            int.TryParse((text ?? string.Empty).Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);

        private static bool TryParseDecimal(string text, out double value)
        {
            var s = text.Trim();
            if (s.IndexOf('.') < 0 && s.IndexOf(',') >= 0 && s.IndexOf(',') == s.LastIndexOf(',')) s = s.Replace(',', '.');
            return double.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)
                   && !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
