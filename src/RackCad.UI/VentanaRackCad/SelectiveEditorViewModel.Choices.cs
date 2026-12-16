using System.Collections.Generic;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The choices of the Selectivo that a variable of their list can govern (I-74 Lote 07, ADR-0059). Each one is still its list; beside it,
    /// when the read carried the variables, the field of its variable: «=» and the name of a variable of that list. While a variable governs
    /// it, the list shows what the variable says and cannot be changed by hand.
    /// </summary>
    public sealed partial class SelectiveEditorViewModel
    {
        /// <summary>The label of the field of the variable of a choice, beside its list.</summary>
        public const string ChoiceLinkLabel = "Variable de lista";

        /// <summary>Why a list is read only: a variable of its list governs it (the same words for «el larguero», «el poste» and «las cotas»).</summary>
        public const string GovernedListText = "Lo decide su variable de lista: cámbiala, o desvincula su campo.";

        /// <summary>Why the list of the peralte of the larguero is read only: a variable governs it (I-74 Lote 13).</summary>
        public const string GovernedPeralteText = "Lo decide su variable: cámbiala, o desvincula su campo.";

        /// <summary>The label of the field of the variable of the peralte of the larguero, beside its list (I-74 Lote 13).</summary>
        public const string PeralteLinkLabel = "Variable del peralte";

        /// <summary>Why the field of the post is read only in a structural rack: there the post gives the peralte (ADR-0059 §5).</summary>
        public const string StructuralPostText = "En una cabecera estructural el poste no se vincula: de él sale el peralte.";

        /// <summary>What a new rack says of a name that is not of one of the variables of that list.</summary>
        internal const string UnknownChoiceText = "No es una de las variables de esa lista que había al abrir este borrador. Si la acabas de crear, pulsa Esc y después «Volver a abrir». Si no, elige una de la lista.";

        // The same for a choice: its list has only the variables of that list.
        private string UnknownChoiceVariableText()
        {
            if (!_isNewRack) return null;
            OfferReopen();
            return UnknownChoiceText;
        }

        // How the field of the variable of «property» is called, what it says of a name it does not know, and the words of an option.
        private string LinkLabelOf(PropertyId property, string shortLabel)
            => _editor.IsYesNo(property) ? YesNoLinkLabel : _editor.IsChoice(property) ? ChoiceLinkLabel : shortLabel;

        private System.Func<string> UnknownTextOf(PropertyId property)
            => _editor.IsYesNo(property) ? UnknownYesNoVariableText : _editor.IsChoice(property) ? UnknownChoiceVariableText : UnknownVariableText;

        private System.Func<string, string> OptionLabelOf(PropertyId property)
            => _editor.VariableTypeOf(property) == VariableType.ChoiceSide ? text => SideLabel(property, text) // the words of each family (I-74 Lote 18)
                : _editor.VariableTypeOf(property) is { } type && VariableTypes.IsChoice(type)
                ? text => SelectiveChoiceOffers.Label(type, text, _editor.Catalog)
                : (System.Func<string, string>)null;

        // The field of the variable of a choice of the rack, refreshed, right after its list (the item with «listKey»); nothing when the
        // read carried no variables. While it governs, the list is read only.
        private void PlaceRackChoiceLink(List<object> list, string listKey, PropertyId property)
        {
            var at = list.FindIndex(item => KeyOf(item) == listKey);
            if (at >= 0 && list[at] is SelectiveChoiceItem choice && _editor.IsLinked(property)) choice.SetGoverned(GovernedListText);
            if (!_linkedItems.TryGetValue(property, out var link)) return;
            var structural = property == SelectiveChoiceProperties.Post && _editor.HeaderConstruction == FrameConstruction.StructuralBolted && !_editor.IsLinked(property);
            link.Refresh(LinkedState(property), _editor.ValueOf(property), null, !CanEdit ? BlockedEditText : structural ? StructuralPostText : null);
            list.Insert(at < 0 ? list.Count : at + 1, link);
        }

        // The field of the variable of the larguero of those cells in those fondos, built where the other fields of the cells are; null when
        // there is nothing to link (no variables read, no cell).
        private DynamicFieldItem BeamLink(string key, IReadOnlyList<SelectiveMatrixPosition> cells, IEnumerable<int> fondos, bool whole)
        {
            var placeholder = new DynamicFieldItem(key, ChoiceLinkLabel, string.Empty, string.Empty, string.Empty, _ => null, !CanEdit);
            var field = Linkable(placeholder, SelectiveChoiceProperties.Beam, CellPlaces(cells, fondos), whole);
            return ReferenceEquals(field, placeholder) ? null : field;
        }

        // I-74 Lote 12: the field of the variable of the back larguero of those cells, beside its list; null when there is nothing to link.
        private DynamicFieldItem BackBeamLink(string key, IReadOnlyList<SelectiveMatrixPosition> cells, IEnumerable<int> fondos)
        {
            var placeholder = new DynamicFieldItem(key, ChoiceLinkLabel, string.Empty, string.Empty, string.Empty, _ => null, !CanEdit);
            var field = Linkable(placeholder, SelectiveChoiceProperties.BackBeam, CellPlaces(cells, fondos), false);
            return ReferenceEquals(field, placeholder) ? null : field;
        }

        // I-74 Lote 13: the field of the variable of the peralte of the larguero of those cells, beside its list; null when there is nothing to link.
        private DynamicFieldItem PeralteLink(string key, IReadOnlyList<SelectiveMatrixPosition> cells, IEnumerable<int> fondos, bool whole)
        {
            var placeholder = new DynamicFieldItem(key, PeralteLinkLabel, "in", string.Empty, string.Empty, _ => null, !CanEdit);
            var field = Linkable(placeholder, SelectiveElementMeasures.BeamPeralte, CellPlaces(cells, fondos), whole);
            return ReferenceEquals(field, placeholder) ? null : field;
        }

        // A list of choices with the field of the variable of the larguero right after the list «listKey», when there is one.
        private static IReadOnlyList<object> WithLink(IEnumerable<object> items, string listKey, object link)
        {
            var list = items.ToList();
            if (link == null) return list;
            var at = list.FindIndex(item => KeyOf(item) == listKey);
            list.Insert(at < 0 ? list.Count : at + 1, link);
            return list;
        }
    }
}
