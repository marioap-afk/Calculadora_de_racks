using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;

namespace RackCad.Application.BomItems
{
    /// <summary>
    /// A row of the tab «Partidas del BOM» (I-77, ADR-0063): what is written in it. <see cref="Kept"/> is the item it comes from; null in a new
    /// one. A row that still says what its item says leaves that item as it is, also when this build cannot read its formula.
    /// </summary>
    public sealed record BomItemDraftRow(string Id, string PieceId, string Length, string Formula, BomItemDocument Kept = null);

    /// <summary>
    /// What a row gives: the item to store, or what is wrong in each of its fields. <see cref="Notice"/> is said and stops nothing: the formula
    /// is right and has no count as the rack is now (the BOM says it too), or the item is one of the drawing that nobody changed.
    /// </summary>
    public sealed record BomItemDraftReading(BomItemDocument Item, int? Quantity, string PieceError, string LengthError, string FormulaError, string Notice)
    {
        public bool IsWrong => PieceError != null || LengthError != null || FormulaError != null;
    }

    /// <summary>What a write of the window leaves in the calculated items of the rack: those of the opening and those it puts.</summary>
    public sealed record RackBomItemsWrite(IReadOnlyList<BomItemDocument> Opened, IReadOnlyList<BomItemDocument> Items);

    /// <summary>The rules of the tab «Partidas del BOM» and of its write (I-77, ADR-0063): no AutoCAD and no window.</summary>
    public static class BomItemsDraft
    {
        /// <summary>As the properties of a rack: a list, not a warehouse.</summary>
        public const int MostItems = 50;

        /// <summary>The rows of the stored items, with their formulas as they are written with the names of this drawing.</summary>
        public static IReadOnlyList<BomItemDraftRow> RowsOf(IReadOnlyList<BomItemDocument> items, BomItemContext context)
            => (items ?? Array.Empty<BomItemDocument>()).Where(item => item != null).Select(item => RowOf(item, context)).ToList();

        private static BomItemDraftRow RowOf(BomItemDocument item, BomItemContext context)
            => new BomItemDraftRow(string.IsNullOrWhiteSpace(item.Id) ? Guid.NewGuid().ToString("D") : item.Id, item.PieceId?.Trim() ?? string.Empty,
                item.Length is double length ? length.ToString("0.######", CultureInfo.InvariantCulture) : string.Empty,
                item.Quantity == null ? item.Formula ?? string.Empty : context?.Write(item.Quantity) ?? string.Empty, item);

        /// <summary>What each row gives, with the variables and the measures of the rack.</summary>
        public static IReadOnlyList<BomItemDraftReading> Read(IReadOnlyList<BomItemDraftRow> rows, BomItemContext context, IReadOnlyList<BomPiece> pieces)
            => (rows ?? Array.Empty<BomItemDraftRow>()).Select(row => Read(row, context, pieces)).ToList();

        private static BomItemDraftReading Read(BomItemDraftRow row, BomItemContext context, IReadOnlyList<BomPiece> pieces)
        {
            var piece = BomPieces.Find(pieces, row.PieceId);
            if (row.Kept is { Quantity: not null } kept && Says(RowOf(kept, context), row))
            {
                var now = context?.Count(kept.Quantity);
                var problem = RackBomItems.PieceProblem(kept, piece) ?? now?.Error;
                return new BomItemDraftReading(kept.Copy(), problem == null ? now?.Quantity : null, null, null, null, problem ?? ByHand(context, kept.PieceId));
            }

            var pieceError = string.IsNullOrWhiteSpace(row.PieceId) ? "Elige la pieza."
                : piece == null ? "La pieza «" + row.PieceId.Trim() + "» no está en el catálogo: elige otra." : null;
            var lengthError = LengthOf(row.Length, out var length) ? null : "La longitud es un número mayor que cero, en pulgadas, o se deja vacía.";
            var count = context?.Type(row.Formula);
            var formulaError = count == null ? "No se pudieron leer las variables del dibujo." : count.Stored == null ? count.Error : null;
            if (pieceError != null || lengthError != null || formulaError != null)
                return new BomItemDraftReading(null, null, pieceError, lengthError, formulaError, null);

            var item = row.Kept?.Copy() ?? new BomItemDocument(); // what a later version wrote in the item stays
            item.Id = row.Id;
            item.PieceId = piece.Id;
            item.Length = length;
            item.Quantity = count.Stored;
            item.Formula = null;
            return new BomItemDraftReading(item, count.Quantity, null, null, null, count.Error ?? ByHand(context, piece.Id));
        }

        // The same piece counted twice, by hand and here, is right when it is meant: it is said, so it is not an accident.
        private static string ByHand(BomItemContext context, string pieceId)
            => context?.CountedByHand(pieceId) is int quantity && quantity > 0
                ? "La seguridad del rack ya cuenta " + quantity.ToString(CultureInfo.InvariantCulture) + " de esta pieza, escritas a mano: se suman."
                : null;

        /// <summary>A row with something wrong, as it is written, for a copy of the draft: its formula stays text, so it counts nothing.</summary>
        public static BomItemDocument Unfinished(BomItemDraftRow row)
            => new BomItemDocument { Id = row.Id, PieceId = row.PieceId, Length = LengthOf(row.Length, out var length) ? length : null, Formula = row.Formula ?? string.Empty };

        private static bool Says(BomItemDraftRow stored, BomItemDraftRow row)
            => string.Equals(stored.PieceId, row.PieceId?.Trim(), StringComparison.OrdinalIgnoreCase) && Same(stored.Length, row.Length) && Same(stored.Formula, row.Formula);

        private static bool Same(string left, string right) => string.Equals((left ?? string.Empty).Trim(), (right ?? string.Empty).Trim(), StringComparison.Ordinal);

        // Empty: the piece has no length, as a screw or a plate.
        private static bool LengthOf(string text, out double? length)
        {
            length = null;
            if (string.IsNullOrWhiteSpace(text)) return true;
            if (!double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !(value > 0.0 && value < 1e6)) return false;
            length = value;
            return true;
        }

        /// <summary>
        /// Why the items of a write do not go into a rack of the drawing, or null: those the drawing has now are not the ones the window opened,
        /// or a formula names a variable that is not there any more.
        /// </summary>
        public static string Refusal(IReadOnlyList<BomItemDocument> now, RackBomItemsWrite write, ProjectVariablesReadResult variables)
        {
            if (write == null) return null;
            return BomItemDocument.Same(now, write.Opened) ? Missing(write.Items, variables, now)
                : "Las partidas del BOM cambiaron en el dibujo desde que se abrió el rack aquí.";
        }

        /// <summary>Why the formulas cannot go into this drawing: one names a variable it does not have. The items that were already there are not judged.</summary>
        public static string Missing(IReadOnlyList<BomItemDocument> items, ProjectVariablesReadResult variables, IReadOnlyList<BomItemDocument> there = null)
        {
            var written = (items ?? Array.Empty<BomItemDocument>()).Where(item => !(there ?? Array.Empty<BomItemDocument>()).Any(same => BomItemDocument.Same(new[] { item }, new[] { same }))).ToList();
            if (written.Count == 0) return null;
            var accreditation = UsableProjectVariablesRegistry.Accredit(variables);
            if (!accreditation.IsUsable) return "Las partidas del BOM no se pueden comprobar: " + accreditation.Error;
            foreach (var item in written)
            {
                if (item.Quantity == null) return "La fórmula de la partida «" + item.PieceId + "» no está escrita.";
                var expression = PersistedBoundExpressionJson.ReadBomItem(item.Quantity);
                if (expression == null) return "La fórmula de la partida «" + item.PieceId + "» no se puede leer.";
                foreach (var symbol in Expressions.BoundExpressionDependencies.DirectDependencies(expression))
                    if (symbol.Namespace != Expressions.SymbolNamespace.Rack && !(VariableId.TryParse(symbol.Key, out var id) && accreditation.Registry.TryGetTarget(id, out _)))
                        return "La fórmula de la partida «" + item.PieceId + "» usa una variable que ya no está en el dibujo.";
            }

            return null;
        }

        // ------------------------------------------------------------------ the library (ADR-0057, ADR-0063 §1)

        /// <summary>
        /// The items of a design that goes to the library: each formula with the names of its variables, because their identities are of this
        /// drawing. Null, with the reason, when one cannot be written that way.
        /// </summary>
        public static List<BomItemDocument> ForLibrary(IReadOnlyList<BomItemDocument> items, BomItemContext context, out string error)
        {
            error = null;
            if (items == null || items.Count == 0) return null;
            var named = new List<BomItemDocument>();
            foreach (var item in items)
            {
                var copy = item.Copy();
                copy.Formula = item.Quantity == null ? item.Formula : context?.Write(item.Quantity);
                copy.Quantity = null;
                if (string.IsNullOrWhiteSpace(copy.Formula))
                {
                    error = "la fórmula de la partida «" + item.PieceId + "» del BOM usa una variable que no se puede nombrar: corrígela en «Partidas del BOM».";
                    return null;
                }

                named.Add(copy);
            }

            return named;
        }

        /// <summary>
        /// The items of a design of the library in this drawing: each formula typed again with its variables. One that does not hold keeps its
        /// text, so the tab shows it with what is wrong, and the rack is not inserted until it is corrected.
        /// </summary>
        public static List<BomItemDocument> FromLibrary(IReadOnlyList<BomItemDocument> items, BomItemContext context, out string notice)
        {
            notice = null;
            if (items == null || items.Count == 0) return null;
            var typed = new List<BomItemDocument>();
            var wrong = new List<string>();
            foreach (var item in items)
            {
                var copy = item.Copy();
                copy.Id = Guid.NewGuid().ToString("D");
                typed.Add(copy);
                copy.Quantity = null; // identities of another drawing mean nothing here
                if (context?.Type(item.Formula) is { Stored: { } stored })
                {
                    copy.Quantity = stored;
                    copy.Formula = null;
                }
                else
                {
                    wrong.Add(item.PieceId);
                }
            }

            if (wrong.Count > 0)
                notice = (wrong.Count == 1 ? "La partida «" : "Las partidas «") + string.Join("», «", wrong)
                         + (wrong.Count == 1 ? "» del BOM necesita" : "» del BOM necesitan") + " revisión: corrige su fórmula en «Partidas del BOM» antes de insertar el rack.";
            return typed;
        }
    }
}
