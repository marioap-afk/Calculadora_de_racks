using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.StructuralSections;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// The list «Perfil estructural» for a variable (I-74 Lote 20): every profile of the catalogue of sections RackCad ships with
    /// (<see cref="StructuralSectionCatalogSource"/>), by its id and with its designation («W8X31»). It is one list for every piece: which
    /// families a column, a separator or an arm takes is what its field judges, as its list by hand offers only those.
    /// </summary>
    public static class StructuralProfiles
    {
        private static readonly object Gate = new object();
        private static StructuralSectionCatalog _read;
        private static IReadOnlyList<ChoiceOption> _options = Array.Empty<ChoiceOption>();

        /// <summary>The profiles in the order of the lists of the editors; empty when the catalogue of sections cannot be read.</summary>
        public static IReadOnlyList<ChoiceOption> Options
        {
            get
            {
                if (StructuralSectionCatalogSource.TryLoad().Catalog is not { } catalog) return Array.Empty<ChoiceOption>();
                lock (Gate)
                {
                    if (ReferenceEquals(_read, catalog)) return _options; // the provider gives the same one while its files do not change
                    _options = OptionsOf(catalog);
                    _read = catalog;
                    return _options;
                }
            }
        }

        private static IReadOnlyList<ChoiceOption> OptionsOf(StructuralSectionCatalog catalog)
            => StructuralSectionSearch.Choices(catalog).Select(section => new ChoiceOption(section.Id.Value, section.Designation)).ToList();

        /// <summary>The designation of a profile; null for a text that is not one.</summary>
        internal static string LabelOf(string id)
            => !string.IsNullOrWhiteSpace(id) && StructuralSectionCatalogSource.TryLoad().Catalog is { } catalog && catalog.TryGetById(id.Trim(), out var section) ? LabelOf(section) : null;

        /// <summary>Why that text is not a profile of the list; null when it is one.</summary>
        internal static string Refusal(string id)
        {
            var load = StructuralSectionCatalogSource.TryLoad();
            return load.Catalog == null ? "el catálogo de perfiles estructurales no se pudo leer, y no se puede comprobar «" + id + "»"
                : load.Catalog.TryGetById((id ?? string.Empty).Trim(), out _) ? null : "el perfil «" + id + "» no está en el catálogo";
        }

        private static string LabelOf(StructuralSectionDefinition section) => string.IsNullOrWhiteSpace(section.DisplayName) ? section.SectionId.Value : section.DisplayName;
    }
}
