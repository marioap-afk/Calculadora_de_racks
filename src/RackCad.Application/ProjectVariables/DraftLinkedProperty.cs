using RackCad.Application.Catalogs;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// One linkable property of a system whose links travel in its design and whose values are put through the draft of its editor (I-74 Lote 17,
    /// ADR-0064): the Dinámico, the Push Back, the Cantilever and the loose cama. A value is put through the draft, and not in the design, because only the draft knows what it
    /// rebuilds. Everything here is mechanical: it moves one value.
    /// </summary>
    internal abstract class DraftLinkedProperty : LinkedPropertyRow
    {
        private protected DraftLinkedProperty(PropertyId propertyId, VariableType variableType, LinkedPropertyDomain domain, SelectiveLinkedText text)
            : base(propertyId, variableType, domain, text, null)
        {
        }

        /// <summary>
        /// The order in which the values of a rack are put: first what adds and takes the elements of the rest, and then the measures of the ones
        /// there are.
        /// </summary>
        internal abstract int PutOrder { get; }

        internal override bool UnlinksToAutomatic => true;

        /// <summary>The fields of these editors always took «96,5», and they still do.</summary>
        internal override bool ReadsDecimalComma => true;

        /// <summary>The number of the draft; not a number when what the element is made of differs, or is not in the rack.</summary>
        internal abstract double ReadDraft(LinkedDraftEditor draft);

        /// <summary>Puts the number in the draft, which is not recomposed.</summary>
        internal abstract void Put(LinkedDraftEditor draft, double value);

        /// <summary>Why this field never takes that value, whatever the rack is; or null. Asked before it is put.</summary>
        internal virtual string Refuses(double value, RackCatalog catalog) => null;

        /// <summary>
        /// Why the number this field has in the draft does not go with the rest of the rack («debe ser uno del catálogo: 3, 4 y 5 in.»), or null:
        /// what its field refuses by hand beyond its domain. Asked of a value written there and of every link.
        /// </summary>
        internal virtual string Misfit(LinkedDraftEditor draft) => null;

        /// <summary>Whether <see cref="Misfit"/> may say something of this field: the draft has to be asked.</summary>
        internal virtual bool Judges => false;

        /// <summary>True when the rack would not tell those two numbers apart: a whole number is written rounded, and it is compared as it is written.</summary>
        internal virtual bool Same(double now, double value) => LinkedPropertyDomains.IsWholeNumber(Domain) ? now == System.Math.Round(value) : now == value;
    }

    /// <summary>The linkable properties of every system whose links travel in its design, and those of the frente and level templates (Lote 21).</summary>
    internal static class DraftLinkedProperties
    {
        internal static bool TryGet(PropertyId property, out DraftLinkedProperty row)
        {
            row = DynamicLinkedProperties.TryGet(property, out var dynamic) ? dynamic
                : PushBackLinkedProperties.TryGet(property, out var pushBack) ? pushBack
                : CantileverLinkedProperties.TryGet(property, out var cantilever) ? cantilever
                : CamaLinkedProperties.TryGet(property, out var cama) ? cama
                : CabeceraLinkedProperties.TryGet(property, out var cabecera) ? cabecera
                : PickTowerLinkedProperties.TryGet(property, out var tower) ? tower
                : SystemTemplateLinkedProperties.TryGet(property, out var template) ? template : null;
            return row != null;
        }

        /// <summary>The row of a property with no place.</summary>
        internal static bool TryGetRow(PropertyId property, out DraftLinkedProperty row)
        {
            row = DynamicLinkedProperties.TryGetRow(property, out var dynamic) ? dynamic
                : PushBackLinkedProperties.TryGetRow(property, out var pushBack) ? pushBack
                : CantileverLinkedProperties.TryGetRow(property, out var cantilever) ? cantilever
                : CamaLinkedProperties.TryGet(property, out var cama) ? cama
                : CabeceraLinkedProperties.TryGet(property, out var cabecera) ? cabecera
                : PickTowerLinkedProperties.TryGetRow(property, out var tower) ? tower
                : SystemTemplateLinkedProperties.TryGetRow(property, out var template) ? template : null;
            return row != null;
        }
    }
}
