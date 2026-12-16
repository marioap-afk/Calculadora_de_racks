using System;
using System.Collections.Generic;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// The number each option of a list travels with while RackCad is open (I-74 Lote 07, ADR-0059 §2).
    ///
    /// <para>
    /// Everything after the register (links, propagation, the comparison before and after) moves a value as a number. A variable of a list
    /// holds a TEXT: the id of a larguero of the catalog, the name of a level of dimensions. Rather than teach every one of those paths a second
    /// kind of value, each text gets a number of its own the first time it is seen, and keeps it until RackCad closes. The register stores the
    /// text and never this number (<see cref="Persistence.ProjectVariableDefinitionDocument"/>); a rack stores only the reference to its
    /// variable. So the number never leaves the process, and two texts never share one.
    /// </para>
    /// <para>
    /// Texts are compared as the catalog compares its ids: trimmed and without regard to case. The first spelling seen is the one given back.
    /// The numbers are whole and start at 1; 0 and anything that is not a whole number are never a code.
    /// </para>
    /// </summary>
    public static class ChoiceCodes
    {
        private static readonly object Gate = new object();
        private static readonly Dictionary<string, double> CodeOfText = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, double> CodeOfSpelling = new Dictionary<string, double>(StringComparer.Ordinal);
        private static readonly List<string> TextOfCode = new List<string> { null };

        /// <summary>The number of <paramref name="text"/>, given it the first time. Throws for an empty text: no option is empty.</summary>
        public static double Of(string text)
        {
            var key = (text ?? string.Empty).Trim();
            if (key.Length == 0)
            {
                throw new ArgumentException("Una opción de una lista no puede estar vacía.", nameof(text));
            }

            lock (Gate)
            {
                if (CodeOfText.TryGetValue(key, out var code))
                {
                    return code;
                }

                code = TextOfCode.Count;
                TextOfCode.Add(key);
                CodeOfText.Add(key, code);
                return code;
            }
        }

        /// <summary>
        /// The number of <paramref name="text"/> with that very spelling (I-74 Lote 18): the name of a dimension style is written back in the rack
        /// as it was read, so two spellings of one name have two numbers. The number is the one of <see cref="Of(string)"/> when the spelling is
        /// the first seen.
        /// </summary>
        public static double Exact(string text)
        {
            var code = Of(text);
            var key = text.Trim();
            lock (Gate)
            {
                if (string.Equals(TextOfCode[(int)code], key, StringComparison.Ordinal)) return code;
                if (CodeOfSpelling.TryGetValue(key, out var own)) return own;
                own = TextOfCode.Count;
                TextOfCode.Add(key);
                CodeOfSpelling.Add(key, own);
                return own;
            }
        }

        /// <summary>The number the variable of a list of <paramref name="type"/>, or of a text, carries for <paramref name="text"/>.</summary>
        public static double Of(VariableType type, string text)
            => type == VariableType.ChoiceDimensionStyle || type == VariableType.Text ? Exact(text) : Of(text); // a text is the one written (I-74 Lote 19)

        /// <summary>The number of <paramref name="text"/>, or null for an empty one.</summary>
        public static double? OfOrNull(string text) => string.IsNullOrWhiteSpace(text) ? (double?)null : Of(text);

        /// <summary>The text of <paramref name="code"/>; false for a number no text was given.</summary>
        public static bool TryText(double code, out string text)
        {
            text = null;
            if (double.IsNaN(code) || double.IsInfinity(code) || code < 1.0 || code != Math.Floor(code) || code > int.MaxValue)
            {
                return false;
            }

            lock (Gate)
            {
                var index = (int)code;
                if (index >= TextOfCode.Count)
                {
                    return false;
                }

                text = TextOfCode[index];
                return true;
            }
        }

        /// <summary>The text of <paramref name="code"/>, or null.</summary>
        public static string TextOf(double code) => TryText(code, out var text) ? text : null;

        /// <summary>The text of <paramref name="code"/>, or null for null.</summary>
        public static string TextOf(double? code) => code.HasValue ? TextOf(code.Value) : null;

        /// <summary>True when two texts are the same option (trimmed, without regard to case).</summary>
        public static bool Same(string left, string right)
            => string.Equals((left ?? string.Empty).Trim(), (right ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
