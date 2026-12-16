using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// What a decision over linked properties is taken with: the rows and the product catalogue (I-74 Lote 03, Proposal V3 §2.2).
    ///
    /// <para>
    /// It is an immutable value that is PASSED: not a service, not a registry somebody asks. One decision uses one context, so a plan and
    /// its confirmation never mix two loads of the products. Production always carries <see cref="SelectiveLinkedProperties.All"/>; another
    /// set of rows only enters through the internal constructor, for tests.
    /// </para>
    /// </summary>
    public sealed class SelectiveLinkedContext
    {
        internal SelectiveLinkedContext(LinkedPropertyDescriptorSet properties, RackCatalog products)
        {
            Properties = properties ?? throw new ArgumentNullException(nameof(properties));
            Products = products;
            Fields = properties.Ordered().Where(row => row.Field != null).Select(row => row.Field).OrderBy(field => field.Order).ToList().AsReadOnly();
        }

        /// <summary>The production rows with no products: what a caller that has no catalogue at hand passes.</summary>
        public static SelectiveLinkedContext WithoutProducts { get; } = Of(null);

        /// <summary>The production rows with <paramref name="products"/>; null is the same as having none.</summary>
        public static SelectiveLinkedContext Of(RackCatalog products) => new SelectiveLinkedContext(SelectiveLinkedProperties.All, products);

        internal LinkedPropertyDescriptorSet Properties { get; }

        /// <summary>The fields of the window that edit a row, in the order of the window.</summary>
        public IReadOnlyList<SelectiveLinkedField> Fields { get; }

        /// <summary>The product catalogue of the decision; null when the caller had none.</summary>
        public RackCatalog Products { get; }

        /// <summary>
        /// The dimension styles of the drawing of the decision (I-74 Lote 18); null when the caller does not know them, and then no style is judged.
        /// </summary>
        public IReadOnlyList<string> DimensionStyles { get; private init; }

        /// <summary>The same context for a drawing with those styles. A drawing always has one, so an empty list is one that could not be read.</summary>
        public SelectiveLinkedContext WithDimensionStyles(IReadOnlyList<string> styles)
            => new SelectiveLinkedContext(Properties, Products) { DimensionStyles = styles != null && styles.Count > 0 ? styles.ToList() : null };

        /// <summary>
        /// True when the products bring some safety piece, of any type. A catalogue that could not be read arrives empty, so without any
        /// piece nothing can be said about a family: it is not the same as a rack that lacks the element.
        /// </summary>
        public bool HasProducts
            => Products?.SafetyElements?.Any(element => element != null && !string.IsNullOrWhiteSpace(element.Id)) == true;
    }
}
