using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;

namespace RackCad.Application.BomItems
{
    /// <summary>
    /// A row of the tab «Partidas del BOM» (I-77, ADR-0063): what is written in it. <see cref="Kept"/> is the item it comes from; null in a new
    /// one. A row that still says what its item says leaves that item as it is, also when this build cannot read its formula. A custom item
    /// (ADR-0069) has <see cref="BomPieces.CustomId"/> as its piece and its <see cref="Description"/>, which no other row reads.
    /// </summary>
    public sealed record BomItemDraftRow(string Id, string PieceId, string Length, string Formula, BomItemDocument Kept = null, string Description = null)
    {
        public bool IsCustom => BomPieces.IsCustomId(PieceId);
    }

    /// <summary>
    /// What a row gives: the item to store, or what is wrong in each of its fields. <see cref="Notice"/> is said and stops nothing: the formula
    /// is right and has no count as the rack is now (the BOM says it too), or the item is one of the drawing that nobody changed.
    /// </summary>
    public sealed record BomItemDraftReading(BomItemDocument Item, int? Quantity, string PieceError, string LengthError, string FormulaError, string Notice)
    {
        public bool IsWrong => PieceError != null || LengthError != null || FormulaError != null;
    }

    /// <summary>
    /// What a write of the window leaves in the calculated items of the rack: those of the opening and those it puts. <paramref name="Over"/>: the
    /// user was told that the drawing changed and answered «Escribir encima», so they replace whatever the drawing has now.
    /// </summary>
    public sealed record RackBomItemsWrite(IReadOnlyList<BomItemDocument> Opened, IReadOnlyList<BomItemDocument> Items, bool Over = false);

    /// <summary>The rules of the tab «Partidas del BOM» and of its write (I-77, ADR-0063): no AutoCAD and no window.</summary>
    public static class BomItemsDraft
    {
        /// <summary>As the properties of a rack: a list, not a warehouse.</summary>
        public const int MostItems = 50;

        /// <summary>The rows of the stored items, with their formulas as they are written with the names of this drawing.</summary>
        public static IReadOnlyList<BomItemDraftRow> RowsOf(IReadOnlyList<BomItemDocument> items, BomItemContext context)
            => (items ?? Array.Empty<BomItemDocument>()).Where(item => item != null).Select(item => RowOf(item, context)).ToList();

        private static BomItemDraftRow RowOf(BomItemDocument item, BomItemContext context)
            => new BomItemDraftRow(string.IsNullOrWhiteSpace(item.Id) ? Guid.NewGuid().ToString("D") : item.Id,
                item.IsCustom ? BomPieces.CustomId : item.PieceId?.Trim() ?? string.Empty,
                item.Length is double length ? length.ToString("0.######", CultureInfo.InvariantCulture) : string.Empty,
                item.Quantity == null ? item.Formula ?? string.Empty : context?.Write(item.Quantity) ?? string.Empty, item,
                item.IsCustom ? item.Description : null);

        /// <summary>
        /// The row of an item with the variables of now, which may have another name. <paramref name="typed"/> is how it was written: what a row
        /// with something wrong keeps (no <paramref name="item"/>), and, in a rack that is not in the drawing, the formula of a variable that is
        /// gone, so it is corrected and not written from nothing.
        /// </summary>
        public static BomItemDraftRow Renewed(BomItemDraftRow typed, BomItemDocument item, BomItemContext context, bool isNewRack)
        {
            if (item == null) return typed;
            var row = RowOf(item, context);
            return isNewRack && row.Formula.Length == 0 ? row with { Formula = typed.Formula } : row;
        }

        /// <summary>
        /// What each row gives, with the variables and the measures of the rack. An item of the drawing that nobody changed is left as it is,
        /// also when it cannot be counted: it stops nothing. In a rack that is not in the drawing yet (<paramref name="isNewRack"/>) nothing is
        /// there to be left, and every row is judged whole (the independent review of I-77, M1).
        /// </summary>
        public static IReadOnlyList<BomItemDraftReading> Read(
            IReadOnlyList<BomItemDraftRow> rows, BomItemContext context, IReadOnlyList<BomPiece> pieces, bool isNewRack = false)
            => (rows ?? Array.Empty<BomItemDraftRow>()).Select(row => Read(row, context, pieces, isNewRack)).ToList();

        private static BomItemDraftReading Read(BomItemDraftRow row, BomItemContext context, IReadOnlyList<BomPiece> pieces, bool isNewRack)
        {
            var unchanged = row.Kept is { Quantity: not null } && Says(RowOf(row.Kept, context), row);
            if (unchanged && !isNewRack)
            {
                var kept = row.Kept;
                var now = context?.Count(kept.Quantity);
                var problem = RackBomItems.PieceProblem(kept, RackBomItems.PieceOf(kept, pieces)) ?? now?.Error;
                return new BomItemDraftReading(kept.Copy(), problem == null ? now?.Quantity : null, null, null, null, problem ?? ByHand(context, kept));
            }

            var piece = BomPieces.Find(pieces, row.PieceId);
            var description = BomItemDocument.Clean(row.Description);
            var pieceError = row.IsCustom
                ? description.Length == 0 ? "Escribe la descripción de la pieza."
                : description.Length > BomItemDocument.MostDescription ? "La descripción admite hasta " + BomItemDocument.MostDescription + " caracteres." : null
                : string.IsNullOrWhiteSpace(row.PieceId) ? "Elige la pieza."
                : piece == null ? "La pieza «" + row.PieceId.Trim() + "» no está en el catálogo: elige otra." : null;
            var lengthError = LengthOf(row.Length, out var length) ? null
                : IsThousands(row.Length) ? "Escribe la longitud sin coma de millares, en pulgadas."
                : "La longitud es un número mayor que cero, en pulgadas, o se deja vacía.";
            var count = unchanged && string.IsNullOrWhiteSpace(row.Formula) && context?.Count(row.Kept.Quantity) is { } cannotBeWritten
                ? new BomItemCount(null, null, cannotBeWritten.Error + " Escríbela de nuevo.")
                : context?.Type(row.Formula);
            var formulaError = count == null ? "No se pudieron leer las variables del dibujo." : count.Stored == null ? count.Error : null;
            if (pieceError != null || lengthError != null || formulaError != null)
                return new BomItemDraftReading(null, null, pieceError, lengthError, formulaError, null);

            var item = row.Kept?.Copy() ?? new BomItemDocument(); // what a later version wrote in the item stays
            item.Id = row.Id;
            item.PieceId = row.IsCustom ? null : piece.Id;
            item.Description = row.IsCustom ? description : null;
            item.Length = length;
            item.Quantity = count.Stored;
            item.Formula = null;
            return new BomItemDraftReading(item, count.Quantity, null, null, null, count.Error ?? ByHand(context, item));
        }

        // The same piece counted twice, by hand and here, is right when it is meant: it is said, so it is not an accident. A custom piece is not
        // one of the catalogue, so the rack never counts it by hand.
        private static string ByHand(BomItemContext context, BomItemDocument item)
            => !item.IsCustom && context?.CountedByHand(item.PieceId) is int quantity && quantity > 0
                ? "La seguridad del rack ya cuenta " + quantity.ToString(CultureInfo.InvariantCulture) + " de esta pieza, escritas a mano: se suman."
                : null;

        /// <summary>A row with something wrong, as it is written, for a copy of the draft: its formula stays text, so it counts nothing.</summary>
        public static BomItemDocument Unfinished(BomItemDraftRow row) => new BomItemDocument
        {
            Id = row.Id,
            PieceId = row.IsCustom ? null : row.PieceId,
            Description = row.IsCustom ? row.Description ?? string.Empty : null,
            Length = LengthOf(row.Length, out var length) ? length : null,
            Formula = row.Formula ?? string.Empty,
        };

        private static bool Says(BomItemDraftRow stored, BomItemDraftRow row)
            => string.Equals(stored.PieceId, row.PieceId?.Trim(), StringComparison.OrdinalIgnoreCase) && Same(stored.Length, row.Length) && Same(stored.Formula, row.Formula)
               && (!row.IsCustom || string.Equals(BomItemDocument.Clean(stored.Description), BomItemDocument.Clean(row.Description), StringComparison.Ordinal));

        private static bool Same(string left, string right) => string.Equals((left ?? string.Empty).Trim(), (right ?? string.Empty).Trim(), StringComparison.Ordinal);

        // «1,200» is twelve hundred for who writes it and 1.2 for a decimal comma: it is asked, never guessed. «48,5» and «0,125» are decimals.
        private static bool IsThousands(string text) => Regex.IsMatch((text ?? string.Empty).Trim(), @"^[1-9]\d{0,2}(,\d{3})+(\.\d+)?$");

        // Empty: the piece has no length, as a screw or a plate.
        private static bool LengthOf(string text, out double? length)
        {
            length = null;
            if (string.IsNullOrWhiteSpace(text)) return true;
            if (IsThousands(text)) return false;
            if (!double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !(value > 0.0 && value < 1e6)) return false;
            length = value;
            return true;
        }

        /// <summary>
        /// Why the items of a write do not go into a rack of the drawing, or null: those the drawing has now are not the ones the window opened (and
        /// the user did not say «Escribir encima»), or a formula names a variable that is not there any more.
        /// </summary>
        public static string Refusal(
            IReadOnlyList<BomItemDocument> now, RackBomItemsWrite write, ProjectVariablesReadResult variables, IReadOnlyList<BomPiece> pieces = null)
        {
            if (write == null) return null;
            return write.Over || BomItemDocument.Same(now, write.Opened) ? Missing(write.Items, variables, now, pieces)
                : "Las partidas del BOM cambiaron en el dibujo desde que se abrió el rack aquí.";
        }

        /// <summary>
        /// Why the items cannot go into this drawing: one has no piece of the catalogue (<paramref name="pieces"/>; none, it is not judged), or its
        /// formula names a variable the drawing does not have. The items that were already there are not judged.
        /// </summary>
        public static string Missing(IReadOnlyList<BomItemDocument> items, ProjectVariablesReadResult variables, IReadOnlyList<BomItemDocument> there = null,
            IReadOnlyList<BomPiece> pieces = null)
        {
            var written = (items ?? Array.Empty<BomItemDocument>()).Where(item => !(there ?? Array.Empty<BomItemDocument>()).Any(same => BomItemDocument.Same(new[] { item }, new[] { same }))).ToList();
            if (written.Count == 0) return null;
            var accreditation = UsableProjectVariablesRegistry.Accredit(variables);
            if (!accreditation.IsUsable) return "Las partidas del BOM no se pueden comprobar: " + accreditation.Error;
            foreach (var item in written)
            {
                if ((pieces is { Count: > 0 } || item.IsCustom) && RackBomItems.PieceProblem(item, RackBomItems.PieceOf(item, pieces)) is { } problem)
                    return "Una partida del BOM no se puede contar: " + char.ToLowerInvariant(problem[0]) + problem.Substring(1);
                if (item.Quantity == null) return "La fórmula de la partida «" + RackBomItems.NameOf(item) + "» no está escrita.";
                var expression = PersistedBoundExpressionJson.ReadBomItem(item.Quantity);
                if (expression == null) return "La fórmula de la partida «" + RackBomItems.NameOf(item) + "» no se puede leer.";
                foreach (var symbol in Expressions.BoundExpressionDependencies.DirectDependencies(expression))
                    if (symbol.Namespace != Expressions.SymbolNamespace.Rack && !(VariableId.TryParse(symbol.Key, out var id) && accreditation.Registry.TryGetTarget(id, out _)))
                        return "La fórmula de la partida «" + RackBomItems.NameOf(item) + "» usa una variable que ya no está en el dibujo.";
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
                    error = "la fórmula de la partida «" + RackBomItems.NameOf(item) + "» del BOM usa una variable que no se puede nombrar: corrígela en «Partidas del BOM».";
                    return null;
                }

                named.Add(copy);
            }

            return named;
        }

        /// <summary>
        /// The items of a design of the library in this drawing: each formula typed again with its variables. One that does not hold keeps its
        /// text, so the tab shows it with what is wrong, and the rack is not inserted until it is corrected; nor with a piece that the
        /// catalogue (<paramref name="pieces"/>; null, it is not judged) does not have.
        /// </summary>
        public static List<BomItemDocument> FromLibrary(
            IReadOnlyList<BomItemDocument> items, BomItemContext context, out string notice, IReadOnlyList<BomPiece> pieces = null)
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
                var wrongPiece = (pieces != null || item.IsCustom) && RackBomItems.PieceProblem(item, RackBomItems.PieceOf(item, pieces)) != null;
                if (context?.Type(item.Formula) is { Stored: { } stored })
                {
                    copy.Quantity = stored;
                    copy.Formula = null;
                    if (!wrongPiece) continue;
                }

                wrong.Add(RackBomItems.NameOf(item));
            }

            if (wrong.Count > 0)
                notice = (wrong.Count == 1 ? "La partida «" : "Las partidas «") + string.Join("», «", wrong)
                         + (wrong.Count == 1 ? "» del BOM necesita revisión: corrígela" : "» del BOM necesitan revisión: corrígelas")
                         + " en «Partidas del BOM» antes de insertar el rack.";
            return typed;
        }

        // ------------------------------------------------------------------ the classic editor (ADR-0052: it gains no functions)

        /// <summary>
        /// What the classic editor says instead of a BOM that would come out short (the independent review of I-77, B1): it does not know the
        /// calculated items of the rack. Null for a rack that has none.
        /// </summary>
        public static string ClassicBomNotice(IReadOnlyList<BomItemDocument> items)
            => CountOf(items) is var count && count == 0 ? null
                : "El rack tiene " + Many(count) + " del BOM que esta ventana no cuenta, y su BOM saldría incompleto: pídelo en la página «BOM» de la ventana RackCad o con RACKBOMTOTAL.";

        /// <summary>What it says when it opens a design of the library that has them: the rack it inserts is drawn without them.</summary>
        public static string ClassicLibraryNotice(IReadOnlyList<BomItemDocument> items)
            => CountOf(items) is var count && count == 0 ? null
                : "El diseño tiene " + Many(count) + " del BOM que esta ventana no conoce: el rack se insertaría sin ellas y su BOM saldría incompleto. Para conservarlas, ábrelo en la ventana RackCad.";

        private static int CountOf(IReadOnlyList<BomItemDocument> items) => items?.Count(item => item != null) ?? 0;

        private static string Many(int count) => count == 1 ? "1 partida calculada" : count.ToString(CultureInfo.InvariantCulture) + " partidas calculadas";
    }
}
