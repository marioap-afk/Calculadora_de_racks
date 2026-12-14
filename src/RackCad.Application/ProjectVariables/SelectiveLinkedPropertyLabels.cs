using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// How a linkable property of the Selectivo is named (I-74 Lote 02, Proposal V3 §§2, 4.5) and which field of the window edits it:
    /// a read-only view of the rows of <see cref="SelectiveLinkedProperties"/>, which declare it (Lote 03, Proposal V3 §2.1). It is the
    /// one authority of those words for the reconciler, the door of the window and the page «Variables», and it holds no data of its own.
    /// </summary>
    public static class SelectiveLinkedPropertyLabels
    {
        private static readonly IReadOnlyDictionary<PropertyId, SelectiveLinkedText> Entries =
            SelectiveLinkedProperties.All.Ordered().Concat(SelectiveLinkedProperties.All.OfElements())
                .Where(row => row.Text != null).ToDictionary(row => row.PropertyId, row => row.Text);

        /// <summary>The order given to a property that is not in the table: after every known one.</summary>
        public const int OtherOrder = int.MaxValue;

        /// <summary>The measures the table names, in its order; the one of an element with no place.</summary>
        public static IReadOnlyList<PropertyId> Known
            => Entries.OrderBy(pair => pair.Value.Order).Select(pair => pair.Key).ToList().AsReadOnly();

        /// <summary>The fields of the window that edit a linkable property, in the order of the window (I-74 Lote 03, Proposal V3 §2.1).</summary>
        public static IReadOnlyList<SelectiveLinkedField> Fields { get; } =
            SelectiveLinkedProperties.All.Ordered().Where(row => row.Field != null).Select(row => row.Field).OrderBy(field => field.Order).ToList().AsReadOnly();

        /// <summary>True when the table names <paramref name="propertyId"/>.</summary>
        public static bool IsKnown(PropertyId propertyId) => Find(propertyId) != null;

        /// <summary>«Holgura vertical», «Holgura horizontal», «Peralte del poste»; null for a property the table does not name.</summary>
        public static string Title(PropertyId propertyId) => Find(propertyId)?.Title;

        /// <summary>«la holgura vertical», «la holgura horizontal», «el peralte del poste»; null for another property.</summary>
        public static string WithArticle(PropertyId propertyId) => Find(propertyId)?.WithArticle;

        /// <summary>«su holgura vertical», «su holgura horizontal», «su peralte»; null for another property.</summary>
        public static string Possessive(PropertyId propertyId) => Find(propertyId)?.Possessive;

        /// <summary>«una holgura vertical», «una holgura horizontal», «un peralte»; null for another property.</summary>
        public static string Indefinite(PropertyId propertyId) => Find(propertyId)?.Indefinite;

        /// <summary>True when the noun of the property is feminine («holgura»).</summary>
        public static bool IsFeminine(PropertyId propertyId) => Find(propertyId)?.Feminine == true;

        /// <summary>The position of the property in an enumeration: vertical, horizontal, peralte, then any other.</summary>
        public static int Order(PropertyId propertyId) => Find(propertyId)?.Order ?? OtherOrder;

        /// <summary><paramref name="properties"/> in the order of the table; the others after them, by token (Ordinal).</summary>
        public static IEnumerable<PropertyId> Ordered(IEnumerable<PropertyId> properties)
            => (properties ?? Enumerable.Empty<PropertyId>())
                .OrderBy(Order)
                .ThenBy(property => SelectivePlace.BaseOf(property).ToString(), StringComparer.Ordinal)
                .ThenBy(property => PlaceOf(property) ?? default, SelectivePlace.ByPosition);

        /// <summary>The element of the rack <paramref name="property"/> is about; null when it is of the whole rack or of a family.</summary>
        public static SelectivePlace? PlaceOf(PropertyId property)
            => SelectiveLinkedProperties.All.TryGetDescriptor(property, out var row) ? row.Place : null;

        /// <summary>A yes/no of the catalogue (I-74 Lote 06, ADR-0058).</summary>
        public static bool IsYesNo(PropertyId property)
            => SelectiveLinkedProperties.All.TryGetDescriptor(property, out var row) && row.Domain == LinkedPropertyDomain.YesNo;

        /// <summary>A choice of a list of the catalogue (I-74 Lote 07, ADR-0059).</summary>
        public static bool IsChoice(PropertyId property)
            => SelectiveLinkedProperties.All.TryGetDescriptor(property, out var row) && row.Domain == LinkedPropertyDomain.Choice;

        /// <summary>The list of a choice («Larguero», «Variante de tope»); null for a property that is not one.</summary>
        public static string ListName(PropertyId property)
            => SelectiveLinkedProperties.All.TryGetDescriptor(property, out var row) && row.Domain == LinkedPropertyDomain.Choice
                ? VariableTypes.ListName(row.VariableType)
                : null;

        /// <summary>
        /// A value of <paramref name="property"/> as a text says it: «Sí» or «No» for a yes/no, the option for a choice, else «3.5 in».
        /// </summary>
        public static string ValueText(PropertyId property, double value)
            => LinkedPropertyDomains.Text(SelectiveLinkedProperties.All.TryGetDescriptor(property, out var row) ? row.Domain : (LinkedPropertyDomain?)null, value);

        /// <summary>
        /// <paramref name="properties"/> as a text lists them, in the order they come (I-74 Lote 04, ADR-0056): each one by its
        /// <paramref name="name"/>, and the elements of one measure counted when there are more than two («Ancho de tarima (24 celdas)»).
        /// </summary>
        public static IReadOnlyList<string> Grouped(IEnumerable<PropertyId> properties, Func<PropertyId, string> name)
        {
            var names = new List<string>();
            foreach (var measure in (properties ?? Enumerable.Empty<PropertyId>()).Distinct().GroupBy(SelectivePlace.BaseOf))
            {
                var all = Ordered(measure).ToList();
                if (all.Count > 2 && PlaceOf(all[0]) is { } place) names.Add(name(measure.Key) + " (" + SelectivePlace.CountText(place.Kind, all.Count) + ")");
                else names.AddRange(all.Select(name));
            }

            return names;
        }

        // The texts of an element carry its place; those of its measure alone are the ones of the row.
        private static SelectiveLinkedText Find(PropertyId propertyId)
            => propertyId.IsEmpty ? null
                : Entries.TryGetValue(propertyId, out var entry) ? entry
                : SelectiveLinkedProperties.All.TryGetDescriptor(propertyId, out var row) ? row.Text : null;
    }
}
