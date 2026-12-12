using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// The one table of how a linkable property of the Selectivo is named (I-74 Lote 02, Proposal V3 §§2, 4.5): its title, its form
    /// with article, its possessive form and its order in an enumeration. It replaces the three tables there were (the reconciler, the
    /// door of the window and the page «Variables»). It is data: no rule, no AutoCAD, no WPF.
    /// </summary>
    public static class SelectiveLinkedPropertyLabels
    {
        private sealed record Entry(string Title, string WithArticle, string Possessive, string Indefinite, bool Feminine, int Order);

        private static readonly IReadOnlyDictionary<PropertyId, Entry> Entries = new Dictionary<PropertyId, Entry>
        {
            [ProjectPropertyIds.SelectiveVerticalClearance] =
                new Entry("Holgura vertical", "la holgura vertical", "su holgura vertical", "una holgura vertical", true, 0),
            [ProjectPropertyIds.SelectivePalletTolerance] =
                new Entry("Holgura horizontal", "la holgura horizontal", "su holgura horizontal", "una holgura horizontal", true, 1),
            [ProjectPropertyIds.SelectivePostPeralte] =
                new Entry("Peralte del poste", "el peralte del poste", "su peralte", "un peralte", false, 2),
        };

        /// <summary>The order given to a property that is not in the table: after every known one.</summary>
        public const int OtherOrder = 3;

        /// <summary>The properties the table names, in its order.</summary>
        public static IReadOnlyList<PropertyId> Known
            => Entries.OrderBy(pair => pair.Value.Order).Select(pair => pair.Key).ToList().AsReadOnly();

        /// <summary>The fields of the window that edit a linkable property, in the order of the window (I-74 Lote 03, Proposal V3 §2.1).</summary>
        public static IReadOnlyList<SelectiveLinkedField> Fields { get; } = Array.Empty<SelectiveLinkedField>();

        /// <summary>True when the table names <paramref name="propertyId"/>.</summary>
        public static bool IsKnown(PropertyId propertyId) => Entries.ContainsKey(propertyId);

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
                .ThenBy(property => property.ToString(), StringComparer.Ordinal);

        private static Entry Find(PropertyId propertyId) => Entries.TryGetValue(propertyId, out var entry) ? entry : null;
    }
}
