using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.Renaming
{
    /// <summary>
    /// Which of the texts of a view is the name of its rack (I-81 §2.7). The drawing does not mark it, so it is told by the text the view draws for
    /// the name it has and, when that text could also be the number of a frente or of a level or the letter of a side, by its height too: the name
    /// is drawn half as high again as them. Two texts that could be it are none: a note of the user is not renamed by chance.
    /// </summary>
    internal static class RackRenameLabels
    {
        /// <summary>How much taller the name is drawn than the numbers of the same view, in every system that draws it.</summary>
        public const double NameFactor = 1.5;

        private const double HeightTolerance = 0.01;

        /// <summary>The label of that view, or null when it draws none or it cannot be told which one it is.</summary>
        public static RackRenameText Of(RackRenameDefinition definition, DecodedRackView address, RackRenameFacts facts, string innerName)
        {
            if (!facts.DrawsName) return null;
            var name = string.IsNullOrWhiteSpace(definition.Embed.Name) ? innerName : definition.Embed.Name; // an envelope without it was drawn with the one inside
            if (string.IsNullOrWhiteSpace(name)) return null;
            var expected = Drawn(address, name);
            var found = definition.Texts
                .Where(text => text.Text != null && string.Equals(text.Text.Trim(), expected, StringComparison.Ordinal))
                .Where(text => !CouldBeANumber(text.Text) || IsAsHighAsAName(text.Height, facts.NameHeight))
                .Take(2)
                .ToList();
            return found.Count == 1 ? found[0] : null;
        }

        /// <summary>What that view draws for a rack with that name, as its builder does: without the outer spaces, and with its side in the frontal of the right one.</summary>
        public static string Drawn(DecodedRackView address, string name)
            => address.SystemKind == RackSystemKind.SelectiveRack && address.Address.Kind == DimensionViewKind.Frontal
                ? RackViewBaseName.DrawnSelectiveFrontal(name, address.Address.Variant.FondoSide)
                : name.Trim();

        /// <summary>Whether a text of that height is the name of a rack whose name is drawn with <paramref name="nameHeight"/>.</summary>
        public static bool IsAsHighAsAName(double height, double nameHeight) => Math.Abs(height - nameHeight) <= nameHeight * HeightTolerance;

        /// <summary>Whether that text could also be the number of a frente or of a level, or the letter of a side.</summary>
        public static bool CouldBeANumber(string text)
        {
            var written = text.Trim();
            return written == "A" || written == "B" || written.All(char.IsDigit);
        }
    }
}
