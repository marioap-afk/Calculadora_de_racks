using System;
using System.Globalization;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 1): how the page reads and writes the numbers of a tower, pure so the page, the count and the drawing say them alike. A
    /// length is in inches: «196», «196.5», «196,5» (with no point), «36 5/16», «5/16», with or without a final «"» or «in». A count is a
    /// whole number.
    /// </summary>
    public static class PickTowerNumbers
    {
        /// <summary>A length in inches as the page and the drawing say it: up to two decimals and the inch mark, «196.5"».</summary>
        public static string Inches(double value) => Plain(value) + "\"";

        /// <summary>A length in inches without the mark, as the fields of the page show it: «196.5».</summary>
        public static string Plain(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "?";
            var rounded = Math.Round(value, 2, MidpointRounding.AwayFromZero);
            if (rounded == 0) rounded = 0; // never «-0»
            return rounded.ToString("0.##", CultureInfo.InvariantCulture);
        }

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

            // «36 5/16» or «5/16», with one sign in front of all of it: «-5/16» and «-0 5/16» are the same length.
            var sign = 1;
            if (s.StartsWith("-", StringComparison.Ordinal))
            {
                sign = -1;
                s = s.Substring(1).TrimStart();
                slash = s.IndexOf('/');
                if (slash < 0) return false;
            }

            // A whole part (optional, with no sign), a space, and a fraction of two whole numbers.
            var space = s.LastIndexOf(' ', slash);
            var whole = 0.0;
            if (space >= 0 && (!TryParseDecimal(s.Substring(0, space), out whole) || whole < 0 || s.Substring(0, space).Contains("-"))) return false;
            var fraction = s.Substring(space + 1);
            var parts = fraction.Split('/');
            if (parts.Length != 2) return false;
            if (!int.TryParse(parts[0].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var numerator)) return false;
            if (!int.TryParse(parts[1].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var denominator) || denominator == 0) return false;
            value = sign * (whole + (double)numerator / denominator);
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        /// <summary>
        /// Reads a whole count, with its sign; false for anything else (an empty text or a decimal included). A negative count is read, so the
        /// rules say what is wrong with it («pon al menos 1 frente») instead of «no es un número».
        /// </summary>
        public static bool TryParseCount(string text, out int value) =>
            int.TryParse((text ?? string.Empty).Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);

        /// <summary>The name of a type of lane, as the page and the drawing say it.</summary>
        public static string LaneTypeText(PickTowerLaneType type)
        {
            switch (type)
            {
                case PickTowerLaneType.Dynamic: return "Dinámico";
                case PickTowerLaneType.PushBack: return "Push Back";
                case PickTowerLaneType.PickCell: return "Célula de picking";
                default: return "Sin carril";
            }
        }

        private static bool TryParseDecimal(string text, out double value)
        {
            var s = text.Trim();
            if (s.IndexOf('.') < 0 && s.IndexOf(',') >= 0 && s.IndexOf(',') == s.LastIndexOf(',')) s = s.Replace(',', '.');
            return double.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)
                   && !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
