using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.FlowBed;
using RackCad.Application.Systems.Larguero;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.BomItems
{
    /// <summary>One piece of the catalogue a calculated item of the BOM may count (I-77, ADR-0063 §2): its id, its name and its category.</summary>
    public sealed record BomPiece(string Id, string Label, string Category)
    {
        /// <summary>How the list offers it: the category first, because the list has every piece of the catalogue.</summary>
        public string Shown => Category + " · " + Label;
    }

    /// <summary>
    /// The pieces of the catalogue, by id (ADR-0063, P-2: only pieces of the catalogue, so the BOM joins them by id). The category of each one
    /// is the one its line already has in the BOM when the rack draws it, so the same piece is one line of the total of pieces.
    /// </summary>
    public static class BomPieces
    {
        public const string Truss = "Celosía";

        /// <summary>The category of the BOM of every custom item (ADR-0069 §3).</summary>
        public const string Custom = "Personalizada";

        /// <summary>
        /// The option of the list of pieces of the tab that makes an item custom (ADR-0069 §1). It is never stored: a custom item has no piece
        /// id, it has its description.
        /// </summary>
        public const string CustomId = "::personalizada";

        /// <summary>That option, as the list offers it: first, because the list has every piece of the catalogue.</summary>
        public static readonly BomPiece CustomOption = new BomPiece(CustomId, "escribe la descripción…", Custom);

        /// <summary>Whether that is the option of a custom item.</summary>
        public static bool IsCustomId(string id) => string.Equals(id?.Trim(), CustomId, StringComparison.Ordinal);

        /// <summary>
        /// The piece of the BOM of a custom item (ADR-0069 §3): its profile is the description in capitals, so the same piece written with other
        /// capitals or spaces is one line, and two descriptions are never joined. Null for an empty description.
        /// </summary>
        public static BomPiece CustomOf(string description)
            => BomItemDocument.Clean(description) is { Length: > 0 } clean ? new BomPiece(clean.ToUpperInvariant(), clean, Custom) : null;

        /// <summary>Every piece, in the order of the categories and then by name; an id that two lists have is the first one's.</summary>
        public static IReadOnlyList<BomPiece> Of(RackCatalog catalog)
        {
            if (catalog == null) return Array.Empty<BomPiece>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var pieces = new List<BomPiece>();
            void Add(IEnumerable<CatalogEntryBase> entries, Func<CatalogEntryBase, string> category)
                => pieces.AddRange((entries ?? Enumerable.Empty<CatalogEntryBase>())
                    .Where(entry => entry != null && !string.IsNullOrWhiteSpace(entry.Id) && seen.Add(entry.Id.Trim()))
                    .Select(entry => new BomPiece(entry.Id.Trim(), OneLine(entry.Label), category(entry)))
                    .OrderBy(piece => piece.Category, StringComparer.CurrentCultureIgnoreCase).ThenBy(piece => piece.Label, StringComparer.CurrentCultureIgnoreCase));

            Add(catalog.SafetyElements, entry => SafetyCategory(((SafetyElementCatalogEntry)entry).Type));
            Add(catalog.PostProfiles, _ => BomBuilder.Post);
            Add(catalog.StructuralPostProfiles, _ => BomBuilder.Post);
            Add(catalog.BasePlates, _ => BomBuilder.BasePlate);
            Add(catalog.StructuralBasePlates, _ => BomBuilder.BasePlate);
            Add(catalog.TrussProfiles, _ => Truss);
            Add(catalog.StructuralTrussProfiles, _ => Truss);
            Add(catalog.LatticePlates, _ => StructuralCabeceraBom.LatticePlate);
            Add(catalog.BeamProfiles, _ => LargueroBomBuilder.Perfil);
            Add(catalog.Mensulas, _ => LargueroBomBuilder.Mensula);
            Add(catalog.SpacerProfiles, _ => SelectiveBomBuilder.Separador);
            Add(catalog.StructuralSpacerProfiles, _ => SelectiveBomBuilder.Separador);
            Add(catalog.FloorPanelProfiles, _ => MezzanineBom.Floor);
            Add(catalog.FlowBedProfiles, entry => BedCategory(((FlowBedComponentCatalogEntry)entry).Role));
            return pieces;
        }

        /// <summary>The piece of that id, or null when the catalogue does not have it.</summary>
        public static BomPiece Find(IEnumerable<BomPiece> pieces, string id)
            => string.IsNullOrWhiteSpace(id) ? null : pieces?.FirstOrDefault(piece => string.Equals(piece.Id, id.Trim(), StringComparison.OrdinalIgnoreCase));

        private static string SafetyCategory(string type)
            => SelectiveSafetyDefaults.IsType(type, SelectiveSafetyPlacement.TopeType) ? SelectiveBomBuilder.Tope
                : SelectiveSafetyDefaults.IsType(type, SelectiveSafetyPlacement.ParrillaType) ? SelectiveBomBuilder.Parrilla
                : SelectiveBomBuilder.Safety;

        private static string BedCategory(string role)
            => (role ?? string.Empty).Trim().ToUpperInvariant() switch
            {
                "RIEL" => FlowBedBomBuilder.Rail,
                "RODILLO" => FlowBedBomBuilder.Roller,
                "FRENO" => FlowBedBomBuilder.Brake,
                _ => FlowBedBomBuilder.Stop,
            };

        // A name of the catalogue may have line breaks (a cell of Excel): a list shows one line.
        private static string OneLine(string label)
            => string.Join(" ", (label ?? string.Empty).Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries));
    }
}
