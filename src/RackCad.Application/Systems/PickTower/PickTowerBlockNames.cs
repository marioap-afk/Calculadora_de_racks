using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 2, review): the names of the blocks of one insertion. Each view: the prefix, the name of the tower (cut so the suffix of its
    /// view always fits) and the suffix of the view. The views of one insertion share ONE number: when a
    /// name is taken, all of them take the first «_n» free for every one, so the blocks of an insertion are found together by their name.
    /// </summary>
    public static class PickTowerBlockNames
    {
        public const string Prefix = "RACKCAD_TORRE_";

        /// <summary>The longest the prefix and the name of the tower get; the suffix of a view and «_n» always fit in the 255 of AutoCAD.</summary>
        public const int HeadLength = 180;

        /// <summary>The name the block of a view of the tower would take when it is free.</summary>
        public static string Suggest(string towerName, PickTowerView view)
        {
            if (view == null) throw new ArgumentNullException(nameof(view));
            var name = string.IsNullOrWhiteSpace(towerName) ? "TORRE" : towerName.Trim();
            var head = Sanitize(Prefix + name);
            if (head.Length > HeadLength) head = head.Substring(0, HeadLength);
            return head + Sanitize(view.BlockSuffix ?? string.Empty);
        }

        /// <summary>
        /// The names of the views of one insertion, in their order: the suggested ones when none is taken, else every one with the first «_n»
        /// (from 2) that is free for all. <paramref name="taken"/> answers whether the drawing already has a block of that name.
        /// </summary>
        public static IReadOnlyList<string> Reserve(IReadOnlyList<string> baseNames, Func<string, bool> taken)
        {
            if (baseNames == null) throw new ArgumentNullException(nameof(baseNames));
            if (taken == null) throw new ArgumentNullException(nameof(taken));
            if (baseNames.Distinct(StringComparer.OrdinalIgnoreCase).Count() != baseNames.Count)
                throw new ArgumentException("Dos vistas de la misma inserción tienen el mismo nombre de bloque.", nameof(baseNames));

            if (!baseNames.Any(taken)) return baseNames.ToArray();
            for (var index = 2; index < int.MaxValue; index++)
            {
                var suffix = "_" + index.ToString(CultureInfo.InvariantCulture);
                var names = baseNames.Select(name => name + suffix).ToArray();
                if (!names.Any(taken)) return names;
            }

            throw new InvalidOperationException("No hay un nombre de bloque libre para la torre.");
        }

        /// <summary>Letters (accents folded), digits, «_» and «-»; anything else becomes «_»; at most 200 characters.</summary>
        public static string Sanitize(string name)
        {
            var folded = (name ?? string.Empty).Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(folded.Length);
            foreach (var ch in folded)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
                builder.Append((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_' || ch == '-' ? ch : '_');
            }

            var result = builder.ToString();
            return result.Length > 200 ? result.Substring(0, 200) : result;
        }
    }
}
