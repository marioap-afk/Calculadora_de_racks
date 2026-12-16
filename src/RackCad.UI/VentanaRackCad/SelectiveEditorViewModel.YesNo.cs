using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;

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
            (SelectiveYesNoProperties.DimensionsFrontal, nameof(DimensionsFrontal)), // I-74 Lote 09 (ADR-0062 §6)
            (SelectiveYesNoProperties.DimensionsLateral, nameof(DimensionsLateral)),
            (SelectiveYesNoProperties.DimensionsPlanta, nameof(DimensionsPlanta)),
        };

        private DynamicFieldItem _floorBeamLink;
        private DynamicFieldItem _topeLink;
        private DynamicFieldItem _parrillaLink;

        public SelectiveLinkedFieldItem DrawBasePlateLink => YesNoLink(SelectiveYesNoProperties.DrawBasePlate);

        public SelectiveLinkedFieldItem NumberFrontsLink => YesNoLink(SelectiveYesNoProperties.NumberFronts);

        public SelectiveLinkedFieldItem NumberLevelsLink => YesNoLink(SelectiveYesNoProperties.NumberLevels);

        public SelectiveLinkedFieldItem DrawRackNameLink => YesNoLink(SelectiveYesNoProperties.DrawRackName);

        public SelectiveLinkedFieldItem DrawPalletsLink => YesNoLink(SelectiveYesNoProperties.DrawPallets);

        public bool DrawBasePlateEditable => YesNoEditable(SelectiveYesNoProperties.DrawBasePlate);

        public bool NumberFrontsEditable => YesNoEditable(SelectiveYesNoProperties.NumberFronts);

        public bool NumberLevelsEditable => YesNoEditable(SelectiveYesNoProperties.NumberLevels);

        public bool DrawRackNameEditable => YesNoEditable(SelectiveYesNoProperties.DrawRackName);

        public SelectiveLinkedFieldItem DimensionsFrontalLink => YesNoLink(SelectiveYesNoProperties.DimensionsFrontal);

        public SelectiveLinkedFieldItem DimensionsLateralLink => YesNoLink(SelectiveYesNoProperties.DimensionsLateral);

        public SelectiveLinkedFieldItem DimensionsPlantaLink => YesNoLink(SelectiveYesNoProperties.DimensionsPlanta);

        public bool DimensionsFrontalEditable => YesNoEditable(SelectiveYesNoProperties.DimensionsFrontal);

        public bool DimensionsLateralEditable => YesNoEditable(SelectiveYesNoProperties.DimensionsLateral);

        public bool DimensionsPlantaEditable => YesNoEditable(SelectiveYesNoProperties.DimensionsPlanta);

        public bool DrawPalletsEditable => YesNoEditable(SelectiveYesNoProperties.DrawPallets);

        /// <summary>The field of the variable of «Larguero a piso» of the fronts of the selection; null when the read carried no variables.</summary>
        public DynamicFieldItem FloorBeamLink => _floorBeamLink;

        /// <summary>The box «Larguero a piso» can be changed: no variable governs it in the fronts of the selection.</summary>
        public bool FloorBeamEditable => CanEdit && !FloorBeamGoverned();

        /// <summary>
        /// I-74 Lote 09 (ADR-0062): the field of the variable of the tope of the boxes the selected cells are (a front and a larguero, in every
        /// fondo); null when there is nothing to link (no variables read, no tope chosen, no larguero).
        /// </summary>
        public DynamicFieldItem TopeLink => _topeLink;

        /// <summary>The field of the variable of the parrilla of those boxes, as <see cref="TopeLink"/>.</summary>
        public DynamicFieldItem ParrillaLink => _parrillaLink;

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

        /// <summary>
        /// I-74 Lote 10: «Variables de los tramos», under the tramos of the front: for each tramo the front has in the fondos of the scope, the
        /// variable of its length (but in the calculated tramo, which is what is left of the front) and of «Con largueros». Empty when the front
        /// is whole, or the read carried no variables.
        /// </summary>
        public IReadOnlyList<DynamicFieldItem> SegmentLinkFields => _segmentLinkFields;

        public bool HasSegmentLinkFields => _segmentLinkFields.Count > 0;

        private IReadOnlyList<DynamicFieldItem> BuildSegmentLinks()
        {
            if (SegmentFront is not int front) return Array.Empty<DynamicFieldItem>();
            var split = _editor.ScopeFondos.Select(fondo => (Fondo: fondo, Segments: _editor.Front(fondo, front)?.Segments))
                .Where(at => at.Segments is { Count: >= 2 }).ToList();
            if (split.Count == 0) return Array.Empty<DynamicFieldItem>();

            var fields = new List<DynamicFieldItem>();
            for (var tramo = 0; tramo < split.Max(at => at.Segments.Count); tramo++)
            {
                var t = tramo;
                var name = "Tramo " + (t + 1).ToString(CultureInfo.InvariantCulture);
                var lengths = split.Where(at => t < at.Segments.Count && t != SelectiveMedioFrente.CalculatedIndex(at.Segments))
                    .Select(at => SelectivePlace.Segment(at.Fondo, front, t)).ToList();
                var loaded = split.Where(at => t < at.Segments.Count).Select(at => SelectivePlace.Segment(at.Fondo, front, t)).ToList();
                if (lengths.Count > 0) fields.Add(Linkable(new DynamicFieldItem("sLength" + t, name + " · longitud", "in", string.Empty, string.Empty, _ => null, !CanEdit),
                    SelectiveElementMeasures.SegmentLength, lengths));
                fields.Add(Linkable(new DynamicFieldItem("sLoaded" + t, name + " · con largueros: " + YesNoLinkLabel, string.Empty, string.Empty, string.Empty, _ => null, !CanEdit),
                    SelectiveElementMeasures.SegmentLoaded, loaded));
            }

            // Only the linkable ones: with no variables there is nothing here, the tramos are written in their table.
            return fields.Where(field => field is SelectiveElementFieldItem).ToList();
        }

        // The field of the variable of the tope or the parrilla of the boxes of the selection, built with the fields of the cells.
        private DynamicFieldItem BuildSafetyCellLink(string key, PropertyId measure)
        {
            var placeholder = new DynamicFieldItem(key, YesNoLinkLabel, string.Empty, string.Empty, string.Empty, _ => null, !CanEdit);
            var field = Linkable(placeholder, measure, SelectiveSafetyView.Boxes(_editor, SelectedPositions));
            return ReferenceEquals(field, placeholder) ? null : field;
        }

        // A variable governs the tope or the parrilla of a box of the selection: its box is not changed by hand (ADR-0062 §4).
        private bool SafetyCellGoverned(PropertyId measure)
            => SelectiveSafetyView.Boxes(_editor, SelectedPositions).Any(box => _editor.IsLinked(box.Of(measure)));

        private void RaiseSafetyCellLinks()
        {
            OnPropertyChanged(nameof(TopeLink));
            OnPropertyChanged(nameof(ParrillaLink));
            OnPropertyChanged(nameof(CanEditSelectionTope));
            OnPropertyChanged(nameof(CanEditSelectionParrilla));
        }

        private bool FloorBeamGoverned()
            => SelectedFronts.Any(front => _editor.ScopeFondos.Any(fondo => _editor.IsLinked(SelectivePlace.Front(fondo, front).Of(SelectiveElementMeasures.FloorBeam))));
    }
}
