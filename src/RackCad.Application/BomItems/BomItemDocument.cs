using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Application.Persistence;

namespace RackCad.Application.BomItems
{
    /// <summary>
    /// One calculated item of the BOM of a rack, as it is stored (I-77, ADR-0063): a piece of the catalogue and the formula of its quantity.
    /// Neither the quantity is stored (it would be old the moment the rack changes) nor is the formula judged here: an item this build cannot
    /// read stays as it is, and the BOM says so.
    /// </summary>
    public sealed class BomItemDocument
    {
        /// <summary>The identity of the item in its rack: two items may count the same piece.</summary>
        public string Id { get; set; }

        /// <summary>The id of the piece in the catalogue (<see cref="BomPieces"/>); none in a custom item (<see cref="Description"/>).</summary>
        public string PieceId { get; set; }

        /// <summary>
        /// The piece of a custom item, as it is written (I-77-L03, ADR-0069): one that is not in the catalogue. Only a custom item has it, and then
        /// it has no <see cref="PieceId"/>; an item of the catalogue is stored as it always was.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string Description { get; set; }

        /// <summary>The length of one piece, in inches, for what is sold by its length; null when it has none.</summary>
        public double? Length { get; set; }

        /// <summary>The formula of the quantity, as the tree every formula is stored with; raw, so one from a later build is kept.</summary>
        public JsonElement? Quantity { get; set; }

        /// <summary>
        /// The formula as it is typed, with the names of its variables. Only a file of the library has it, in place of <see cref="Quantity"/>:
        /// the identities of the variables of a drawing mean nothing in another one (ADR-0057).
        /// </summary>
        public string Formula { get; set; }

        [JsonExtensionData]
        public IDictionary<string, JsonElement> ExtensionData { get; set; }

        internal BomItemDocument Copy() => new BomItemDocument
        {
            Id = Id,
            PieceId = PieceId,
            Description = Description,
            Length = Length,
            Quantity = Quantity,
            Formula = Formula,
            ExtensionData = SelectivePalletDesignDocument.CopyExtensionData(ExtensionData),
        };

        /// <summary>
        /// A custom item: its piece is a description and not one of the catalogue (ADR-0069). With a piece of the catalogue too, that one counts,
        /// as a version before ADR-0069 counts it.
        /// </summary>
        [JsonIgnore]
        public bool IsCustom => Description != null && string.IsNullOrWhiteSpace(PieceId);

        /// <summary>The most a description has (ADR-0069 §2): a text pasted by mistake does not fill the BOM.</summary>
        public const int MostDescription = 250;

        /// <summary>The description as it goes to the BOM: every run of spaces, tabs and line breaks is one space, and none at its ends.</summary>
        public static string Clean(string description)
            => string.Join(" ", (description ?? string.Empty).Split((char[])null, StringSplitOptions.RemoveEmptyEntries));

        /// <summary>Another list with other items; null when there are none.</summary>
        internal static List<BomItemDocument> Copy(IEnumerable<BomItemDocument> items)
        {
            var copy = items?.Where(item => item != null).Select(item => item.Copy()).ToList();
            return copy == null || copy.Count == 0 ? null : copy;
        }

        /// <summary>The same copy, with an empty list for none.</summary>
        public static IReadOnlyList<BomItemDocument> CopyOf(IEnumerable<BomItemDocument> items) => Copy(items) ?? new List<BomItemDocument>();

        /// <summary>The same items, with the same formulas, in the same order: what a write compares with what the window opened.</summary>
        public static bool Same(IEnumerable<BomItemDocument> left, IEnumerable<BomItemDocument> right)
            => string.Equals(Text(left), Text(right), StringComparison.Ordinal);

        private static string Text(IEnumerable<BomItemDocument> items) => JsonSerializer.Serialize(Copy(items) ?? new List<BomItemDocument>());
    }
}
