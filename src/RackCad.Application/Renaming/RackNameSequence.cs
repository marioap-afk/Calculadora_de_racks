using System;
using System.Globalization;
using System.Linq;

namespace RackCad.Application.Renaming
{
    /// <summary>How the identifiers of a renaming are written (I-81).</summary>
    public enum RackNameNumbering
    {
        Numeric,

        /// <summary>The columns of a spreadsheet: A…Z, AA…ZZ, AAA…, without Ñ.</summary>
        Alphabetic,
    }

    /// <summary>
    /// What the user writes to name a batch of racks (I-81 §2.1). The numbers travel as they were written, so what is wrong with one is said in
    /// one place, <see cref="RackNameSequence.TryCreate"/>, and not by whoever shows the field. Prefix, suffix and separator are literal.
    /// </summary>
    public sealed record RackNameOptions
    {
        public const string DefaultSeparator = " - ";

        public RackNameNumbering Numbering { get; init; } = RackNameNumbering.Numeric;

        public string Start { get; init; } = "1";

        public string Increment { get; init; } = "1";

        /// <summary>Only for <see cref="RackNameNumbering.Numeric"/>.</summary>
        public string MinimumDigits { get; init; } = "1";

        public string Prefix { get; init; } = string.Empty;

        public string Suffix { get; init; } = string.Empty;

        public string Separator { get; init; } = DefaultSeparator;

        /// <summary>«Considerar fondos de Selectivo»: a Selectivo takes one identifier per fondo of its design.</summary>
        public bool PerFondo { get; init; }
    }

    /// <summary>
    /// The sequence of names of a batch (I-81 §2.2). Pure: it knows identifiers and text, never racks. Identifiers are taken by position, so the
    /// same position always gives the same text, and one that does not fit in the limit gives none: nothing is cut or wrapped around.
    /// </summary>
    public sealed class RackNameSequence
    {
        /// <summary>The digits of the largest whole number the sequence counts with (64 bits).</summary>
        public const int MaximumDigits = 19;

        private const int Alphabet = 26;

        private readonly RackNameOptions _options;
        private readonly long _start;
        private readonly long _increment;
        private readonly int _digits;

        private RackNameSequence(RackNameOptions options, long start, long increment, int digits)
        {
            _options = options;
            _start = start;
            _increment = increment;
            _digits = digits;
        }

        /// <summary>The sequence of those options, or why there is none.</summary>
        public static bool TryCreate(RackNameOptions options, out RackNameSequence sequence, out string error)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            sequence = null;
            error = NotOneLine("prefijo", options.Prefix) ?? NotOneLine("sufijo", options.Suffix) ?? NotOneLine("separador", options.Separator);
            if (error != null) return false;

            var start = 0L;
            error = options.Numbering == RackNameNumbering.Alphabetic ? ReadLetters(options.Start, out start) : ReadNumber(options.Start, out start);
            if (error != null) return false;

            if (!TryReadInteger(options.Increment, 1, long.MaxValue, out var increment))
            {
                error = "El incremento tiene que ser un número entero de 1 en adelante.";
                return false;
            }

            var digits = 1L;
            if (options.Numbering == RackNameNumbering.Numeric && !TryReadInteger(options.MinimumDigits, 1, MaximumDigits, out digits))
            {
                error = "Los dígitos mínimos tienen que ser un número entero de 1 a " + MaximumDigits.ToString(CultureInfo.InvariantCulture) + ".";
                return false;
            }

            // The first identifier is what was written: «001» goes on with «002», whatever the minimum says.
            if (options.Numbering == RackNameNumbering.Numeric) digits = Math.Max(digits, options.Start.Trim().Length);
            sequence = new RackNameSequence(options, start, increment, (int)digits);
            return true;
        }

        /// <summary>
        /// The full name that takes <paramref name="count"/> identifiers from the position <paramref name="first"/> on, or null when one of them
        /// passes the limit of the sequence.
        /// </summary>
        public string NameAt(long first, int count)
        {
            if (first < 0) throw new ArgumentOutOfRangeException(nameof(first));
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));

            var identifiers = new string[count];
            for (var i = 0; i < count; i++)
            {
                identifiers[i] = IdentifierAt(first + i);
                if (identifiers[i] == null) return null;
            }

            return _options.Prefix + string.Join(_options.Separator, identifiers) + _options.Suffix;
        }

        /// <summary>The identifier of that position, or null when it passes the limit.</summary>
        public string IdentifierAt(long position)
        {
            if (position > (long.MaxValue - _start) / _increment) return null;
            var value = _start + position * _increment;
            return _options.Numbering == RackNameNumbering.Alphabetic ? Letters(value) : value.ToString("D" + _digits.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        }

        /// <summary>What the limit is, for the message of a batch that passes it.</summary>
        public string LimitText => "La secuencia pasa de " + (_options.Numbering == RackNameNumbering.Alphabetic ? Letters(long.MaxValue) : long.MaxValue.ToString(CultureInfo.InvariantCulture))
            + ", el último identificador posible. Usa un inicio o un incremento menor.";

        /// <summary>The letters of a value, A being 1: there is no zero, so Z is followed by AA.</summary>
        private static string Letters(long value)
        {
            var text = string.Empty;
            while (value > 0)
            {
                value--;
                text = (char)('A' + value % Alphabet) + text;
                value /= Alphabet;
            }

            return text;
        }

        private static string ReadLetters(string text, out long value)
        {
            value = 0;
            var letters = (text ?? string.Empty).Trim().ToUpperInvariant();
            if (letters.Length == 0 || letters.Any(letter => letter < 'A' || letter > 'Z')) return "El inicio tiene que ser una o varias letras de la A a la Z, sin Ñ.";
            foreach (var letter in letters)
            {
                var digit = letter - 'A' + 1;
                if (value > (long.MaxValue - digit) / Alphabet) return "El inicio pasa de " + Letters(long.MaxValue) + ", el último identificador posible.";
                value = value * Alphabet + digit;
            }

            return null;
        }

        private static string ReadNumber(string text, out long value)
            => TryReadInteger(text, 0, long.MaxValue, out value) ? null
                : "El inicio tiene que ser un número entero de 0 a " + long.MaxValue.ToString(CultureInfo.InvariantCulture) + ".";

        private static bool TryReadInteger(string text, long minimum, long maximum, out long value)
            => long.TryParse((text ?? string.Empty).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value) && value >= minimum && value <= maximum;

        /// <summary>
        /// Why that text cannot be part of a name, or null: the name is one line of text, in the drawing and in its data, so a line break, any other
        /// control character or half of a character cannot be drawn or would be kept as something else.
        /// </summary>
        private static string NotOneLine(string field, string text)
        {
            text ??= string.Empty;
            for (var i = 0; i < text.Length; i++)
            {
                var category = CharUnicodeInfo.GetUnicodeCategory(text, i);
                if (category == UnicodeCategory.Control || category == UnicodeCategory.LineSeparator || category == UnicodeCategory.ParagraphSeparator || category == UnicodeCategory.Surrogate)
                    return "El " + field + " tiene un carácter que un nombre de una línea no admite (un salto de línea, un tabulador u otro de control).";
                if (char.IsHighSurrogate(text[i])) i++;
            }

            return null;
        }
    }
}
