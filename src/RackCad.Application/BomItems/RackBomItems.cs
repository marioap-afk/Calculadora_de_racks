using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.BomItems
{
    /// <summary>
    /// The BOM of a rack with its calculated items (I-77, ADR-0063 §5 and §6): what the rack draws, counted as always, and then each item as
    /// one more component with its one piece. The quantity is computed now and stored nowhere, so it is the one of the rack as it is; an item
    /// with no quantity leaves no BOM, as a broken link does, and it is never a zero in silence.
    /// </summary>
    public static class RackBomItems
    {
        /// <summary>The BOM of a Selectivo, or why one of its items has no quantity. With no items it is the BOM of always.</summary>
        public static BomBuildResult Build(string rackId, string rackName, SelectiveRackSystem system, RackCatalog catalog, IReadOnlyList<BomItemDocument> items,
            ProjectVariablesReadResult variables)
            => Build(rackId, rackName, RackItemSource.Of(system, catalog), catalog, items, variables);

        /// <summary>The same of a rack of any system, which can be counted as it is (I-77-L02).</summary>
        public static BomBuildResult Build(string rackId, string rackName, RackItemSource rack, RackCatalog catalog, IReadOnlyList<BomItemDocument> items,
            ProjectVariablesReadResult variables)
        {
            if (items == null || items.Count == 0) return BomBuildResult.Success(rack.Drawn);

            var context = BomItemContext.For(rackId, rack, variables, out var unread);
            if (context == null) return BomBuildResult.ItemNotComputable(rackId, rackName, "Sus partidas calculadas no se pueden contar: " + unread);
            return Add(rack.Drawn, items, context, BomPieces.Of(catalog), out var problem) is { } bom
                ? BomBuildResult.Success(bom)
                : BomBuildResult.ItemNotComputable(rackId, rackName, problem);
        }

        /// <summary>What the formulas of a Selectivo of the window read: its system, resolved for this (the BOM writes on what it reads).</summary>
        public static BomItemContext ContextOf(string rackId, Func<SelectiveRackSystem> resolve, RackCatalog catalog, ProjectVariablesReadResult variables, out string error)
            => ContextOf(rackId, RackEmbedDocument.KindSelective, () => RackItemSource.Of(resolve(), catalog), variables, out error);

        /// <summary>
        /// What the formulas of a rack of the window read, of any system. A draft that cannot be measured as it is gives no measures, and its
        /// formulas are typed all the same.
        /// </summary>
        public static BomItemContext ContextOf(string rackId, string kind, Func<RackItemSource> resolve, ProjectVariablesReadResult variables, out string error)
        {
            try
            {
                return BomItemContext.For(rackId, resolve() ?? RackItemSource.Without(kind), variables, out error);
            }
            catch (Exception)
            {
                return BomItemContext.For(rackId, RackItemSource.Without(kind), variables, out error);
            }
        }

        /// <summary>The same BOM with the items added, or null with the reason of every item that has no quantity.</summary>
        internal static BillOfMaterials Add(BillOfMaterials drawn, IReadOnlyList<BomItemDocument> items, BomItemContext context, IReadOnlyList<BomPiece> pieces,
            out string problem)
        {
            var problems = new List<string>();
            var components = drawn.Components.ToList();
            foreach (var item in items)
            {
                var piece = PieceOf(item, pieces);
                var count = context.Count(item.Quantity);
                var error = PieceProblem(item, piece) ?? count.Error;
                if (error != null) problems.Add("la partida «" + (piece?.Label ?? NameOf(item)) + "»: " + char.ToLowerInvariant(error[0]) + error.Substring(1));
                else if (count.Quantity > 0) Join(components, ComponentOf(piece, item.Length ?? 0.0, count.Quantity.Value));
            }

            problem = problems.Count == 0 ? null : "No se puede calcular " + string.Join(" Tampoco ", problems);
            return problem == null ? new BillOfMaterials(components) : null;
        }

        /// <summary>The piece an item counts: the one of the catalogue, or that of its description (ADR-0069); null when it has none.</summary>
        public static BomPiece PieceOf(BomItemDocument item, IReadOnlyList<BomPiece> pieces)
            => item == null ? null : item.IsCustom ? BomPieces.CustomOf(item.Description) : BomPieces.Find(pieces, item.PieceId);

        /// <summary>
        /// Why the piece or the length of an item cannot be counted, or null. Of a custom item only its description is asked for (ADR-0069 §2);
        /// <paramref name="piece"/> is not read.
        /// </summary>
        public static string PieceProblem(BomItemDocument item, BomPiece piece)
            => item.IsCustom ? (BomItemDocument.Clean(item.Description).Length == 0 ? "Falta escribir la descripción de la pieza personalizada." : LengthProblem(item))
                : string.IsNullOrWhiteSpace(item.PieceId) ? "Falta elegir la pieza."
                : piece == null ? "La pieza «" + item.PieceId.Trim() + "» no está en el catálogo."
                : LengthProblem(item);

        private static string LengthProblem(BomItemDocument item)
            => item.Length is double length && !(length > 0.0 && length < 1e6) ? "Su longitud debe ser un número mayor que cero, o vacía." : null;

        /// <summary>How a message names an item: its description, when it is custom, or the id of its piece.</summary>
        public static string NameOf(BomItemDocument item)
            => item.IsCustom ? (BomItemDocument.Clean(item.Description) is { Length: > 0 } clean ? clean : "personalizada sin descripción")
                : string.IsNullOrWhiteSpace(item.PieceId) ? "sin pieza" : item.PieceId.Trim();

        private static BomComponent ComponentOf(BomPiece piece, double length, int quantity) => new BomComponent
        {
            Category = piece.Category,
            ProfileId = piece.Id,
            Description = piece.Label,
            Length = length,
            Quantity = quantity,
            Calculated = quantity,
            Pieces = new List<BomLine> { new BomLine { Category = piece.Category, ProfileId = piece.Id, Description = piece.Label, Length = length, Quantity = 1 } },
        };

        // The same piece the rack draws, or another item with it, is one line, by category, length and recipe (ConsolidatedBomBuilder.KeyOf;
        // the total of the drawing also looks at profile and description since I-83). I-79 Lote 14: a piece a tower draws in two of its parts
        // (the same larguero in a Push Back and in the paso de gato) cannot say which part the item is of: the item is its own line, of «Otras
        // partidas», and another item of that piece joins it.
        private static void Join(List<BomComponent> components, BomComponent more)
        {
            var key = ConsolidatedBomBuilder.KeyOf(more);
            var matches = Enumerable.Range(0, components.Count).Where(index => ConsolidatedBomBuilder.KeyOf(components[index]) == key).ToList();
            if (matches.Select(index => components[index].Part?.Trim() ?? string.Empty).Distinct(StringComparer.Ordinal).Count() > 1)
                matches = matches.Where(index => string.IsNullOrWhiteSpace(components[index].Part)).ToList();
            if (matches.Count == 0)
            {
                components.Add(more);
                return;
            }

            var at = matches[0];
            var same = components[at];
            components[at] = new BomComponent
            {
                Category = same.Category,
                ProfileId = same.ProfileId,
                Description = same.Description,
                Length = same.Length,
                Quantity = same.Quantity + more.Quantity,
                Calculated = same.Calculated + more.Calculated,
                Pieces = same.Pieces,
                Part = same.Part, // I-79 Lote 14: an item of a piece the tower draws stays in the part of that piece
            };
        }
    }
}
