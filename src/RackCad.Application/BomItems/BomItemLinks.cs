using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;

namespace RackCad.Application.BomItems
{
    /// <summary>A rack whose calculated items of the BOM read a variable (I-77, ADR-0063), and the names of the pieces of those items.</summary>
    public sealed record BomItemUse(string RackId, string RackName, IReadOnlyList<string> Pieces);

    /// <summary>
    /// The variables the calculated items of the racks read (I-77, ADR-0063 §3). PURE, over the sweep of the drawing. A variable an item reads is
    /// neither deleted nor unlinked: an item has no number to keep, only its formula, so the user changes it or takes it out first.
    /// </summary>
    public static class BomItemLinks
    {
        /// <summary>
        /// Whether the formula of the item names the variable. By its stored text and not by its tree: an identity is written one way only, and a
        /// formula of a later version, which this one cannot read, names it too.
        /// </summary>
        public static bool Reads(BomItemDocument item, VariableId variable)
            => item?.Quantity is { } stored && stored.GetRawText().Contains(variable.Value, StringComparison.OrdinalIgnoreCase);

        /// <summary>The racks with items that read the variable, in the order of the sweep, with the names of the catalogue when it is known.</summary>
        internal static IReadOnlyList<BomItemUse> UsesOf(IReadOnlyList<ProjectVariableScanEntry> entries, VariableId variable, RackCatalog catalog)
        {
            var uses = new List<(string RackId, string Name, List<string> Pieces)>();
            IReadOnlyList<BomPiece> pieces = null;
            foreach (var entry in entries ?? Array.Empty<ProjectVariableScanEntry>())
            {
                if (entry?.BomItems is not { Count: > 0 } items) continue;
                foreach (var item in items.Where(item => Reads(item, variable)))
                {
                    pieces ??= BomPieces.Of(catalog);
                    var at = uses.FindIndex(use => string.Equals(use.RackId, entry.RackId, StringComparison.OrdinalIgnoreCase));
                    if (at < 0)
                    {
                        at = uses.Count;
                        uses.Add((entry.RackId, entry.Authored != null ? entry.Authored.Name : entry.RackName, new List<string>()));
                    }

                    var name = BomPieces.Find(pieces, item.PieceId)?.Label ?? (string.IsNullOrWhiteSpace(item.PieceId) ? "sin pieza" : item.PieceId.Trim());
                    if (!uses[at].Pieces.Contains(name, StringComparer.Ordinal)) uses[at].Pieces.Add(name);
                }
            }

            return uses.Select(use => new BomItemUse(use.RackId, use.Name, use.Pieces)).ToList();
        }

        /// <summary>The same list of users of a variable, each rack with its items too; one that only has items is added at the end.</summary>
        internal static IReadOnlyList<VariableConsumerSummary> With(IReadOnlyList<VariableConsumerSummary> users, IReadOnlyList<BomItemUse> uses)
            => uses.Count == 0 ? users
                : users.Select(user => uses.FirstOrDefault(use => Same(use.RackId, user.RackId)) is { } use ? user.WithBomItems(use.Pieces) : user)
                    .Concat(uses.Where(use => !users.Any(user => Same(use.RackId, user.RackId)))
                        .Select(use => new VariableConsumerSummary(use.RackId, use.RackName, Array.Empty<string>()).WithBomItems(use.Pieces)))
                    .ToList();

        /// <summary>«la partida «Ancla» del BOM de «S»», as a refusal names it.</summary>
        internal static string Named(BomItemUse use)
            => (use.Pieces.Count == 1 ? "la partida «" : "las partidas «") + string.Join("», «", use.Pieces) + "» del BOM de "
               + (string.IsNullOrWhiteSpace(use.RackName) ? "un rack sin nombre" : "«" + use.RackName.Trim() + "»");

        /// <summary>Why a variable that items read does not go away; null when none reads it.</summary>
        internal static string RemovalRefusal(IReadOnlyList<BomItemUse> uses)
            => uses.Count == 0 ? null
                : (uses.Count == 1 && uses[0].Pieces.Count == 1 ? "La usa " : "La usan ") + ProjectVariablesBatch.List(uses.Select(Named))
                  + ": cambia su fórmula, o quítala, antes de eliminar esta variable.";

        private static bool Same(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
    }
}
