using System.Collections.Generic;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The boxes and the lists of a Push Back that a variable can govern (I-74 Lote 17, ADR-0064), as the ones of the Dinámico: each box is still
    /// its box, and beside it, when the variables of the drawing were read, the field of its variable; while a variable governs it, it shows what
    /// the variable says and is not changed by hand. A list has «Variable…» (Lote 23, ADR-0068).
    /// </summary>
    public sealed partial class PushBackEditorViewModel
    {
        private static readonly (PropertyId Property, string Name)[] RackBoxes =
        {
            (PushBackLinkedProperties.NumberFronts, nameof(NumberFronts)),
            (PushBackLinkedProperties.NumberLevels, nameof(NumberLevels)),
            (PushBackLinkedProperties.DrawRackName, nameof(DrawRackName)),
            (PushBackLinkedProperties.DimensionsFrontal, nameof(DimensionsFrontal)),
            (PushBackLinkedProperties.DimensionsLateral, nameof(DimensionsLateral)),
            (PushBackLinkedProperties.DimensionsPlanta, nameof(DimensionsPlanta)),
            (PushBackLinkedProperties.Reinforced, nameof(DerivedPostReinforced)),
        };

        public DynamicFieldItem NumberFrontsLink => _links.Beside(PushBackLinkedProperties.NumberFronts);

        public DynamicFieldItem NumberLevelsLink => _links.Beside(PushBackLinkedProperties.NumberLevels);

        public DynamicFieldItem DrawRackNameLink => _links.Beside(PushBackLinkedProperties.DrawRackName);

        public DynamicFieldItem DimensionsFrontalLink => _links.Beside(PushBackLinkedProperties.DimensionsFrontal);

        public DynamicFieldItem DimensionsLateralLink => _links.Beside(PushBackLinkedProperties.DimensionsLateral);

        public DynamicFieldItem DimensionsPlantaLink => _links.Beside(PushBackLinkedProperties.DimensionsPlanta);

        public DynamicFieldItem DerivedPostReinforcedLink => _links.Beside(PushBackLinkedProperties.Reinforced);

        /// <summary>The field of the variable of «Rack de dos sentidos (lado B)», beside its box; null when the read carried no variables.</summary>
        public DynamicFieldItem TwoWayLink => _links.Beside(PushBackLinkedProperties.TwoWay);

        /// <summary>The field of the variable of «Separador central», beside its box.</summary>
        public DynamicFieldItem CentralSeparatorLink => _links.Beside(PushBackLinkedProperties.CentralSeparator);

        /// <summary>The field of the variable of «Frente en blanco» of the front of the inspector, under its buttons.</summary>
        public DynamicFieldItem BlankLink => _links.Beside(PushBackLinkedProperties.Blank);

        /// <summary>The field of the variable of «Dibujar tarima» of the cells of the selection, under its box.</summary>
        public DynamicFieldItem DrawPalletLink => _links.Beside(PushBackLinkedProperties.DrawPallet);

        /// <summary>The field of the variable of «Tope posterior» of the cells of the selection, under its box.</summary>
        public DynamicFieldItem TopeLink => _links.Beside(PushBackLinkedProperties.RearTope);

        public bool NumberFrontsEditable => _links.ByHand(PushBackLinkedProperties.NumberFronts);

        public bool NumberLevelsEditable => _links.ByHand(PushBackLinkedProperties.NumberLevels);

        public bool DrawRackNameEditable => _links.ByHand(PushBackLinkedProperties.DrawRackName);

        public bool DimensionsFrontalEditable => _links.ByHand(PushBackLinkedProperties.DimensionsFrontal);

        public bool DimensionsLateralEditable => _links.ByHand(PushBackLinkedProperties.DimensionsLateral);

        public bool DimensionsPlantaEditable => _links.ByHand(PushBackLinkedProperties.DimensionsPlanta);

        public bool DerivedPostReinforcedEditable => _links.ByHand(PushBackLinkedProperties.Reinforced);

        public bool TwoWayEditable => _links.ByHand(PushBackLinkedProperties.TwoWay);

        public bool CentralSeparatorEditable => _links.ByHand(PushBackLinkedProperties.CentralSeparator);

        /// <summary>The box writes the cells of the selection: some of them has it by hand.</summary>
        public bool SelectionDrawPalletEditable => SomeByHand(PushBackLinkedProperties.DrawPallet);

        public bool SelectionTopeEditable => SomeByHand(PushBackLinkedProperties.RearTope);

        private bool SomeByHand(PropertyId property)
            => CanEdit && SelectedTargets().Any(cell => !_draft.IsLinked(SelectivePlace.SideCell((int)cell.Side, cell.Front, cell.Level).Of(property)));

        // With every rebuild: each field holds what the draft holds, and its box says whether it can be changed.
        private void RebuildBoxes()
        {
            foreach (var (property, name) in RackBoxes)
                _links.PlaceBeside(property, _links.LinkBeside("k" + name, SelectiveEditorViewModel.YesNoLinkLabel, property), name + "Link");
            _links.PlaceBeside(PushBackLinkedProperties.TwoWay, _links.LinkBeside("kTwoWay", SelectiveEditorViewModel.YesNoLinkLabel, PushBackLinkedProperties.TwoWay,
                hint: IsTwoSided && !_draft.HasSideB ? "El lado B está en blanco: todavía no es un rack de dos sentidos." : null), nameof(TwoWayLink));
            _links.PlaceBeside(PushBackLinkedProperties.CentralSeparator, _links.LinkBeside("kCentralSeparator", SelectiveEditorViewModel.YesNoLinkLabel,
                PushBackLinkedProperties.CentralSeparator, offered: _draft.HasSideB), nameof(CentralSeparatorLink));
            foreach (var (_, name) in RackBoxes) OnPropertyChanged(name + "Editable");
            OnPropertyChanged(nameof(TwoWayEditable));
            OnPropertyChanged(nameof(CentralSeparatorEditable));
        }

        // The ones of the selection of the matrix.
        private void RebuildSelectionLinks()
        {
            var cells = PlacesOf(SelectedTargets());
            _links.PlaceBeside(PushBackLinkedProperties.DrawPallet,
                _links.LinkBeside("cDrawPallet", SelectiveEditorViewModel.YesNoLinkLabel, PushBackLinkedProperties.DrawPallet, cells), nameof(DrawPalletLink));
            _links.PlaceBeside(PushBackLinkedProperties.RearTope,
                _links.LinkBeside("cTope", SelectiveEditorViewModel.YesNoLinkLabel, PushBackLinkedProperties.RearTope, cells), nameof(TopeLink));
            _links.PlaceBeside(PushBackLinkedProperties.Blank,
                _links.LinkBeside("fBlank", "Frente en blanco: variable Sí/No", PushBackLinkedProperties.Blank,
                    PlacesOf(FrontTargets(new[] { _primary.Front }, _draft.EditSides()))), nameof(BlankLink));
            OnPropertyChanged(nameof(SelectionDrawPalletEditable));
            OnPropertyChanged(nameof(SelectionTopeEditable));
        }

        // «Tipo de cabecera» and «Poste», each with the field of its variable.
        private SelectiveChoiceItem HeaderVariable(SelectiveChoiceItem list) => list.Key == "post"
            ? _links.WithVariable(list, "kPost", PushBackLinkedProperties.Post, locked: PostLocked())
            : _links.WithVariable(list, "kHeaderType", PushBackLinkedProperties.HeaderType, locked: TypeLocked());

        // The same for the type of cabecera: the template of the rack gives it (I-74 Lote 18).
        private string TypeLocked()
            => _draft.State.CabeceraTemplate is { } template && !_draft.IsLinked(PushBackLinkedProperties.HeaderType) ? "Lo da la plantilla «" + template.Name + "»." : null;

        // Why the post cannot be given to a variable now; null when it can, or when it has one.
        private string PostLocked()
            => _draft.IsLinked(PushBackLinkedProperties.Post) ? null
                : _draft.State.HeaderConstruction == FrameConstruction.StructuralBolted ? SelectiveEditorViewModel.StructuralPostText
                : RackCabeceraTemplateChoice.GivesPost(_draft.State.CabeceraTemplate) ? "Lo da la plantilla «" + _draft.State.CabeceraTemplate.Name + "»." : null;

        private static string SideLabel(PropertyId measure, string text)
            => SafetySides.Of(text) is not { } side ? SelectiveChoiceOffers.Label(VariableType.ChoiceSide, text, null)
                : measure == PushBackSafetyProperties.LateralPost ? RackCadSafetyWords.SideGuard(RackCadSafetySystem.PushBack, side)
                : RackCadSafetyWords.Side(RackCadSafetySystem.PushBack, side);
    }
}
