using System;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// What every linkable property declares, whatever its system (I-74 Lote 15, ADR-0064 §1): its identity, the type of variable it asks for,
    /// its domain, how the texts name it and the field of the window that edits it. It is DATA: where the value lives is of each system, in the
    /// row of its own catalogue (<see cref="SelectiveLinkedPropertyDescriptor"/>, <see cref="DynamicLinkedProperty"/>). The inspection of a
    /// link, its options, its authoring and its names need nothing else, so they are the same for every system.
    /// </summary>
    internal abstract class LinkedPropertyRow
    {
        private protected LinkedPropertyRow(
            PropertyId propertyId, VariableType variableType, LinkedPropertyDomain domain, SelectiveLinkedText text, SelectiveLinkedField field)
        {
            if (propertyId.IsEmpty)
            {
                throw new ArgumentException(
                    "Un descriptor de propiedad vinculable necesita un PropertyId.", nameof(propertyId));
            }

            PropertyId = propertyId;
            VariableType = variableType;
            Domain = domain;
            Text = text;
            Field = field;
        }

        /// <summary>The persisted identity of the property. Compared Ordinal, like <see cref="ProjectVariables.PropertyId"/>.</summary>
        internal PropertyId PropertyId { get; }

        /// <summary>The type this property REQUIRES of the variable that governs it.</summary>
        internal VariableType VariableType { get; }

        /// <summary>
        /// The domain of the value that governs this property (I-74 Lote 02, Proposal V3 §2; ADR-0043 D2). DATA, like the type: the
        /// judgement is <see cref="LinkedPropertyDomains.Accepts"/>, not this descriptor.
        /// </summary>
        internal LinkedPropertyDomain Domain { get; }

        /// <summary>How the texts name the property; null when the row does not declare it.</summary>
        internal SelectiveLinkedText Text { get; }

        /// <summary>The field of the window that edits it; null when the row does not declare it.</summary>
        internal SelectiveLinkedField Field { get; }

        /// <summary>True when the measure can be left empty, and then it is computed: its literal is <see cref="AutomaticValue"/>, which no link can give.</summary>
        internal abstract bool EmptyIsAutomatic { get; }

        /// <summary>The number that stands for the empty field of an optional measure: 0, or another one where 0 is a value (I-74 Lote 16).</summary>
        internal virtual double AutomaticValue => 0.0;

        /// <summary>
        /// «Desvincular» leaves an optional measure empty, computed again, and not with the number it had (ADR-0064, Q-3: the Dinámico). In the
        /// Selectivo it keeps the number (ADR-0056).
        /// </summary>
        internal virtual bool UnlinksToAutomatic => false;

        /// <summary>A number by hand may be written with decimal comma, «96,5», as the other fields of its editor (I-74 Lote 15).</summary>
        internal virtual bool ReadsDecimalComma => false;

        /// <summary>How its field writes a number: with the decimals its editor always showed.</summary>
        internal virtual string NumberFormat => DefaultNumberFormat;

        internal const string DefaultNumberFormat = "0.###";

        /// <summary>The element of the rack this row is about; null for a row of the whole rack, of a family, or with no place yet.</summary>
        internal abstract SelectivePlace? Place { get; }

        /// <summary>The kind of element this row lives in; null for a row of the whole rack or of a family.</summary>
        internal abstract SelectivePlaceKind? ElementKind { get; }

        /// <summary>Whether <paramref name="value"/> is a number a user may write: one of the domain, or the empty field of an optional measure.</summary>
        internal bool AdmitsLiteral(double value) => LinkedPropertyDomains.Accepts(Domain, value) || (EmptyIsAutomatic && value == AutomaticValue);

        /// <summary>How the texts name this row in <paramref name="place"/>: «Ancho de tarima de F3 · N2».</summary>
        private protected SelectiveLinkedText TextAt(SelectivePlace place)
            => Text == null ? null : Text with
            {
                Title = Text.Title + place.After,
                WithArticle = Text.WithArticle + place.After,
                Possessive = Text.Possessive + place.After,
                Indefinite = Text.Indefinite + place.After,
            };
    }
}
