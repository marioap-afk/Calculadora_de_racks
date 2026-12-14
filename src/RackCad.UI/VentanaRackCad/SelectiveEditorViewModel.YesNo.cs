using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The yes/no of the Selectivo that a variable Sí/No can govern (I-74 Lote 06, ADR-0058). Each one is still its box; beside it, when the
    /// read carried the variables, the field of its variable: «Sí», «No» or «=» and the name of a variable Sí/No. While a variable governs
    /// it, the box shows what the variable says and cannot be changed by hand.
    /// </summary>
    public sealed partial class SelectiveEditorViewModel
    {
        /// <summary>The label of the field of the variable of a yes/no, beside its box.</summary>
        public const string YesNoLinkLabel = "Variable Sí/No";

        private static readonly (PropertyId Property, string Flag)[] RackYesNo =
        {
            (SelectiveYesNoProperties.DrawBasePlate, nameof(DrawBasePlate)),
            (SelectiveYesNoProperties.NumberFronts, nameof(NumberFronts)),
            (SelectiveYesNoProperties.NumberLevels, nameof(NumberLevels)),
            (SelectiveYesNoProperties.DrawRackName, nameof(DrawRackName)),
            (SelectiveYesNoProperties.DrawPallets, nameof(DrawPallets)),
        };

        private DynamicFieldItem _floorBeamLink;

        public SelectiveLinkedFieldItem DrawBasePlateLink => YesNoLink(SelectiveYesNoProperties.DrawBasePlate);

        public SelectiveLinkedFieldItem NumberFrontsLink => YesNoLink(SelectiveYesNoProperties.NumberFronts);

        public SelectiveLinkedFieldItem NumberLevelsLink => YesNoLink(SelectiveYesNoProperties.NumberLevels);

        public SelectiveLinkedFieldItem DrawRackNameLink => YesNoLink(SelectiveYesNoProperties.DrawRackName);

        public SelectiveLinkedFieldItem DrawPalletsLink => YesNoLink(SelectiveYesNoProperties.DrawPallets);

        public bool DrawBasePlateEditable => YesNoEditable(SelectiveYesNoProperties.DrawBasePlate);

        public bool NumberFrontsEditable => YesNoEditable(SelectiveYesNoProperties.NumberFronts);

        public bool NumberLevelsEditable => YesNoEditable(SelectiveYesNoProperties.NumberLevels);

        public bool DrawRackNameEditable => YesNoEditable(SelectiveYesNoProperties.DrawRackName);

        public bool DrawPalletsEditable => YesNoEditable(SelectiveYesNoProperties.DrawPallets);

        /// <summary>The field of the variable of «Larguero a piso» of the fronts of the selection; null when the read carried no variables.</summary>
        public DynamicFieldItem FloorBeamLink => _floorBeamLink;

        /// <summary>The box «Larguero a piso» can be changed: no variable governs it in the fronts of the selection.</summary>
        public bool FloorBeamEditable => CanEdit && !FloorBeamGoverned();

        private SelectiveLinkedFieldItem YesNoLink(PropertyId property)
            => _linkedItems.TryGetValue(property, out var item) ? item : null;

        private bool YesNoEditable(PropertyId property) => CanEdit && !_editor.IsLinked(property);

        // A box of the rack: by hand only while no variable governs it (the draft would say the two disagree).
        private void SetYesNo(PropertyId property, Action change, string propertyName)
        {
            if (_editor.IsLinked(property))
            {
                Say(_editor.LinkedReadOnlyReason(property), error: true);
                OnPropertyChanged(propertyName);
                return;
            }

            SetFlag(change, propertyName);
        }

        // After every rebuild: each field of a yes/no of the rack holds what the draft holds, and its box says whether it can be changed.
        private void RefreshYesNo()
        {
            foreach (var (property, _) in RackYesNo)
            {
                if (!_linkedItems.TryGetValue(property, out var item)) continue;
                item.Refresh(LinkedState(property), _editor.ValueOf(property), null, !CanEdit ? BlockedEditText : null);
            }

            RaiseYesNoEditable();
        }

        private void RaiseYesNoEditable()
        {
            foreach (var (_, flag) in RackYesNo) OnPropertyChanged(flag + "Editable");
            OnPropertyChanged(nameof(FloorBeamEditable));
        }

        // The field of the variable of «Larguero a piso» for those fronts in the fondos of the scope, built where the other fields of the fronts
        // are; null when there is nothing to link (no variables read, no front).
        private DynamicFieldItem BuildFloorBeamLink(IReadOnlyList<int> fronts)
        {
            var places = fronts.SelectMany(front => _editor.ScopeFondos.Select(fondo => SelectivePlace.Front(fondo, front))).ToList();
            var placeholder = new DynamicFieldItem("fFloorBeamLink", YesNoLinkLabel, string.Empty, string.Empty, string.Empty, _ => null, !CanEdit);
            var field = Linkable(placeholder, SelectiveElementMeasures.FloorBeam, places);
            return ReferenceEquals(field, placeholder) ? null : field;
        }

        private bool FloorBeamGoverned()
            => SelectedFronts.Any(front => _editor.ScopeFondos.Any(fondo => _editor.IsLinked(SelectivePlace.Front(fondo, front).Of(SelectiveElementMeasures.FloorBeam))));
    }
}
