using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Shared;

namespace RackCad.Application.Renaming
{
    /// <summary>
    /// Which texts of the clone of a view say the name of its rack, and what they say in the copy. Only the texts it is given are answered for:
    /// the caller passes those of the clone, so the original is never one of them.
    /// </summary>
    public static class RackCopyLabels
    {
        /// <summary>
        /// The new text of each label, by its key; a text that is not here stays as it is. A name that could also be the number of a frente or of a
        /// level, or the letter of a side, is told from them by its height, as RACKRENOMBRAR does. When the design does not draw its name, or cannot
        /// be read, no number is touched: a copy with the old label is seen and corrected, and a frente with the name of a rack is a wrong drawing.
        /// </summary>
        /// <param name="embed">The envelope of the view; its design says how high the name is drawn.</param>
        /// <param name="variables">Asked for only when the height is needed, like <paramref name="catalog"/>.</param>
        public static IReadOnlyDictionary<string, string> Of(
            RackEmbedDocument embed, IEnumerable<RackRenameText> texts, string from, string to, Func<ProjectVariablesReadResult> variables, Func<RackCatalog> catalog)
        {
            if (texts == null) throw new ArgumentNullException(nameof(texts));
            var nameHeight = new Lazy<double?>(() => RackRenameReading.NameHeightOf(embed, variables(), catalog()));
            var labels = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var text in texts)
            {
                if (!(RackViewBaseName.RenamedDrawnName(text.Text, from, to) is { } renamed)) continue;
                if (RackRenameLabels.CouldBeANumber(text.Text) && !(nameHeight.Value is { } height && RackRenameLabels.IsAsHighAsAName(text.Height, height))) continue;
                labels.Add(text.Key, renamed);
            }

            return labels;
        }
    }
}
