using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The boxes and the lists of a Dinámico that a variable can govern (I-74 Lote 16, ADR-0064), as the ones of the Selectivo (ADR-0058 and
    /// ADR-0059): each one is still its box or its list, and beside it, when the variables of the drawing were read, the field of its variable.
    /// While a variable governs it, it shows what the variable says and is not changed by hand.
    /// </summary>
    public sealed partial class DynamicEditorViewModel
    {
        private static readonly (PropertyId Property, string Name)[] RackBoxes =
        {
            (DynamicLinkedProperties.NumberFronts, nameof(NumberFronts)),
            (DynamicLinkedProperties.NumberLevels, nameof(NumberLevels)),
            (DynamicLinkedProperties.DrawRackName, nameof(DrawRackName)),
            (DynamicLinkedProperties.DimensionsFrontal, nameof(DimensionsFrontal)),
            (DynamicLinkedProperties.DimensionsLateral, nameof(DimensionsLateral)),
            (DynamicLinkedProperties.DimensionsPlanta, nameof(DimensionsPlanta)),
            (DynamicLinkedProperties.Reinforced, nameof(DerivedPostReinforced)),
        };

        private readonly Dictionary<PropertyId, DynamicFieldItem> _besideLinks = new Dictionary<PropertyId, DynamicFieldItem>();

        public DynamicFieldItem NumberFrontsLink => Beside(DynamicLinkedProperties.NumberFronts);

        public DynamicFieldItem NumberLevelsLink => Beside(DynamicLinkedProperties.NumberLevels);

        public DynamicFieldItem DrawRackNameLink => Beside(DynamicLinkedProperties.DrawRackName);

        public DynamicFieldItem DimensionsFrontalLink => Beside(DynamicLinkedProperties.DimensionsFrontal);

        public DynamicFieldItem DimensionsLateralLink => Beside(DynamicLinkedProperties.DimensionsLateral);

        public DynamicFieldItem DimensionsPlantaLink => Beside(DynamicLinkedProperties.DimensionsPlanta);

        public DynamicFieldItem DerivedPostReinforcedLink => Beside(DynamicLinkedProperties.Reinforced);

        /// <summary>The field of the variable of the post of the rack, under its list; null when the read carried no variables.</summary>
        public DynamicFieldItem PostLink => Beside(DynamicLinkedProperties.Post);

        /// <summary>The field of the variable of the detail of the dimensions, beside its list.</summary>
        public DynamicFieldItem DimensionsLink => Beside(DynamicLinkedProperties.Dimensions);

        /// <summary>The field of the variable of «Frente en blanco» of the fronts of the selection, under its buttons.</summary>
        public DynamicFieldItem BlankLink => Beside(DynamicLinkedProperties.Blank);

        /// <summary>The field of the variable of the guide of the cells of the selection, under its box; null when the rack has no guide.</summary>
        public DynamicFieldItem GuideLink => Beside(DynamicSafetyProperties.Guide);

        public bool NumberFrontsEditable => ByHand(DynamicLinkedProperties.NumberFronts);

        public bool NumberLevelsEditable => ByHand(DynamicLinkedProperties.NumberLevels);

        public bool DrawRackNameEditable => ByHand(DynamicLinkedProperties.DrawRackName);

        public bool DimensionsFrontalEditable => ByHand(DynamicLinkedProperties.DimensionsFrontal);

        public bool DimensionsLateralEditable => ByHand(DynamicLinkedProperties.DimensionsLateral);

        public bool DimensionsPlantaEditable => ByHand(DynamicLinkedProperties.DimensionsPlanta);

        public bool DerivedPostReinforcedEditable => ByHand(DynamicLinkedProperties.Reinforced);

        private DynamicFieldItem Beside(PropertyId property) => _besideLinks.TryGetValue(property, out var item) ? item : null;

        private bool ByHand(PropertyId property) => CanEdit && !_editor.IsLinked(property);

        // The field of the variable of a box or a list; null when there is nothing to link. «locked» says what decides it now, when it is not a
        // variable and cannot be one.
        private DynamicFieldItem LinkBeside(string key, string label, PropertyId property, IEnumerable<SelectivePlace> places = null, string locked = null)
            => Linkable(new DynamicFieldItem(key, label, string.Empty, string.Empty, locked ?? string.Empty, null, locked != null || !CanEdit), property, places) as SelectiveElementFieldItem;

        private void PlaceBeside(PropertyId property, DynamicFieldItem item, string name)
        {
            if (ReferenceEquals(Beside(property), item)) return;
            _besideLinks[property] = item;
            OnPropertyChanged(name);
        }

        // With every rebuild: each field holds what the draft holds, and its box says whether it can be changed.
        private void RebuildBoxes()
        {
            foreach (var (property, name) in RackBoxes)
                PlaceBeside(property, LinkBeside("k" + name, SelectiveEditorViewModel.YesNoLinkLabel, property), name + "Link");
            PlaceBeside(DynamicLinkedProperties.Post, LinkBeside("kPost", "Poste: variable de lista", DynamicLinkedProperties.Post, locked: PostLocked()), nameof(PostLink));
            PlaceBeside(DynamicLinkedProperties.Dimensions, LinkBeside("kDimensions", SelectiveEditorViewModel.ChoiceLinkLabel, DynamicLinkedProperties.Dimensions), nameof(DimensionsLink));
            RaiseBoxes();
        }

        private void RaiseBoxes()
        {
            foreach (var (_, name) in RackBoxes) OnPropertyChanged(name + "Editable");
        }

        private void RebuildBlankLink()
        {
            PlaceBeside(DynamicLinkedProperties.Blank,
                LinkBeside("fBlank", "Frente en blanco: variable Sí/No", DynamicLinkedProperties.Blank, PlacesOf(SelectedFronts())), nameof(BlankLink));
            PlaceBeside(DynamicSafetyProperties.Guide,
                LinkBeside("cGuide", "Guía de entrada: variable Sí/No", DynamicSafetyProperties.Guide, PlacesOf(SelectedActiveCells())), nameof(GuideLink));
        }

        // Why the post cannot be given to a variable now; null when it can, or when it has one.
        private string PostLocked()
            => _editor.IsLinked(DynamicLinkedProperties.Post) ? null
                : _editor.HeaderConstruction == FrameConstruction.StructuralBolted ? SelectiveEditorViewModel.StructuralPostText
                : RackCabeceraTemplateChoice.GivesPost(_editor.CabeceraTemplate) ? "Lo da la plantilla «" + _editor.CabeceraTemplate.Name + "»." : null;

        // The list of the post and of the dimensions, read only while a variable gives them.
        private SelectiveChoiceItem Governed(SelectiveChoiceItem list, PropertyId property)
        {
            if (_editor.IsLinked(property)) list.SetGoverned(SelectiveEditorViewModel.GovernedListText);
            return list;
        }

        // ------------------------------------------------------------------ the words of a Sí/No and of a list

        private Func<string> UnknownTextOf(PropertyId measure)
        {
            var type = DynamicDraftEditor.VariableTypeOf(measure);
            if (type != VariableType.Boolean && !VariableTypes.IsChoice(type)) return UnknownVariableText;
            return () =>
            {
                if (!_isNewRack) return null;
                OfferReopen();
                return type == VariableType.Boolean ? SelectiveEditorViewModel.UnknownYesNoText : SelectiveEditorViewModel.UnknownChoiceText;
            };
        }

        private Func<string, string> OptionLabelOf(PropertyId measure)
        {
            var type = DynamicDraftEditor.VariableTypeOf(measure);
            if (type == VariableType.ChoiceSide) return text => SideLabel(measure, text); // the words of this system
            return VariableTypes.IsChoice(type) ? text => SelectiveChoiceOffers.Label(type, text, _editor.Catalog) : null;
        }

        private static string SideLabel(PropertyId measure, string text)
            => SafetySides.Of(text) is not { } side ? SelectiveChoiceOffers.Label(VariableType.ChoiceSide, text, null)
                : measure == DynamicSafetyProperties.LateralPost ? RackCadSafetyWords.SideGuard(RackCadSafetySystem.Dynamic, side)
                : RackCadSafetyWords.Side(RackCadSafetySystem.Dynamic, side);
    }
}
