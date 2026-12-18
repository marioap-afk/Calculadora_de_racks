using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Cantilever;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Cantilever;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The fields of a Cantilever that a project variable or a formula can govern (I-74 Lote 20, ADR-0064): every field of its tabs but the
    /// tramos of the advanced sequence, and the arm of each cell with its own link. What a linkable field does is the same as in the Dinámico and
    /// the Push Back (<see cref="DraftLinkFields"/>); a choice, a box or a profile keeps its control, with the field of its variable beside it,
    /// and is not changed by hand while a variable gives it.
    /// </summary>
    public sealed partial class CantileverEditorViewModel : IDraftLinkHost
    {
        private static readonly IReadOnlyDictionary<CantileverLineField, PropertyId> Measures = new Dictionary<CantileverLineField, PropertyId>
        {
            [CantileverLineField.StationCount] = CantileverLinkedProperties.Stations,
            [CantileverLineField.Spacing] = CantileverLinkedProperties.Spacing,
            [CantileverLineField.LevelCount] = CantileverLinkedProperties.Levels,
            [CantileverLineField.FaceMode] = CantileverLinkedProperties.DoubleFace,
            [CantileverLineField.SingleSide] = CantileverLinkedProperties.Side,
            [CantileverLineField.HeightMode] = CantileverLinkedProperties.ManualHeight,
            [CantileverLineField.ManualHeight] = CantileverLinkedProperties.ManualHeight,
            [CantileverLineField.FirstLevelPunch] = CantileverLinkedProperties.FirstPunch,
            [CantileverLineField.ClearHeight] = CantileverLinkedProperties.Clear,
            [CantileverLineField.TopClearFactor] = CantileverLinkedProperties.TopClearFactor,
            [CantileverLineField.PlantaArms] = CantileverLinkedProperties.PlantaArms,
            [CantileverLineField.PlantaBraces] = CantileverLinkedProperties.PlantaBraces,
            [CantileverLineField.ColumnSection] = CantileverLinkedProperties.ColumnSection,
            [CantileverLineField.ColumnBottomPlate] = CantileverLinkedProperties.ColumnBottomPlate,
            [CantileverLineField.BaseFollowsColumn] = CantileverLinkedProperties.BaseFollows,
            [CantileverLineField.BaseSection] = CantileverLinkedProperties.BaseSection,
            [CantileverLineField.BaseLength] = CantileverLinkedProperties.BaseLength,
            [CantileverLineField.BaseFrontPlate] = CantileverLinkedProperties.BaseFrontPlate,
            [CantileverLineField.BaseRearPlate] = CantileverLinkedProperties.BaseRearPlate,
            [CantileverLineField.BaseGusset] = CantileverLinkedProperties.BaseGusset,
            [CantileverLineField.PunchDiameter] = CantileverLinkedProperties.PunchDiameter,
            [CantileverLineField.PunchHorizontalEndOffset] = CantileverLinkedProperties.PunchEndOffset,
            [CantileverLineField.ConnectionPitch] = CantileverLinkedProperties.ConnectionPitch,
            [CantileverLineField.ConnectionPunchesAboveBase] = CantileverLinkedProperties.ConnectionAboveBase,
            [CantileverLineField.RearPlateVerticalEndOffset] = CantileverLinkedProperties.RearPlateEndOffset,
            [CantileverLineField.RegularColumnPitch] = CantileverLinkedProperties.ColumnPitch,
            [CantileverLineField.ColumnBottomPlatePitch] = CantileverLinkedProperties.BottomPlatePitch,
            [CantileverLineField.SeparatorSection] = CantileverLinkedProperties.SeparatorSection,
            [CantileverLineField.BraceKind] = CantileverLinkedProperties.BraceKind,
            [CantileverLineField.BraceDiameter] = CantileverLinkedProperties.BraceDiameter,
            [CantileverLineField.BraceSection] = CantileverLinkedProperties.BraceSection,
            [CantileverLineField.PanelCountMode] = CantileverLinkedProperties.PanelCount,
            [CantileverLineField.ManualPanelCount] = CantileverLinkedProperties.PanelCount,
            [CantileverLineField.PanelHeight] = CantileverLinkedProperties.PanelHeight,
            [CantileverLineField.CentralGapHeight] = CantileverLinkedProperties.CentralGap,
        };

        private readonly DraftLinkFields _links;
        private bool _offersReopen;

        LinkedDraftEditor IDraftLinkHost.LinkDraft => _draft;

        // The profiles are of the catalogue of sections, which the lists of the variables read by themselves.
        RackCatalog IDraftLinkHost.LinkCatalog => null;

        bool IDraftLinkHost.CanEditLinks => CanEdit;

        string IDraftLinkHost.LinkWaitText => WritingText;

        bool IDraftLinkHost.IsDraftOfNewRack => _isNewRack;

        void IDraftLinkHost.OfferReopen() => OfferReopen();

        string IDraftLinkHost.ReopenBlockedText() => ReopenBlockedText();

        void IDraftLinkHost.TakeVariables(ProjectVariablesReadResult registry) => TakeVariables(registry);

        string IDraftLinkHost.WriteLink(Action change) => Commit(() => _draft.Change(change));

        void IDraftLinkHost.LinkChanged() => LinkChanged();

        void IDraftLinkHost.LinkPlaced(string name) => OnPropertyChanged(name);

        string IDraftLinkHost.SideLabel(PropertyId measure, string text) => text;

        // ------------------------------------------------------------------ what each field writes

        private static PropertyId MeasureOf(IReadOnlyCollection<CantileverLineCell> cells, CantileverArmField field)
            => CantileverLinkedProperties.ArmOf(field, ofCell: cells != null);

        // Null for the default arm, which is one for the whole line.
        private static IReadOnlyList<SelectivePlace> PlacesOf(IReadOnlyCollection<CantileverLineCell> cells)
            => cells?.Select(CantileverLinkedProperties.PlaceOf).ToList();

        // A variable gives it, in every arm of the selection when it is of the cells: by hand it is not changed.
        private bool IsGoverned(PropertyId measure, IReadOnlyList<SelectivePlace> places = null)
            => places == null ? _draft.IsLinked(measure) : places.Count > 0 && places.All(place => _draft.IsLinked(place.Of(measure)));

        private static string GovernedHint(bool governed, string hint) => governed ? SelectiveEditorViewModel.GovernedListText : hint;

        // ------------------------------------------------------------------ what was written and is not confirmed

        private bool LinkPending => _links.Pending;

        private string LinkPendingText => _links.PendingText;

        // The text or the state of a linkable field changed: «Modificado» and the reasons of the boundaries follow it.
        private void LinkChanged()
        {
            RefreshDirty();
            RaiseState();
        }

        private void RefreshDirty() => _dirty = _draft.IsDirty || PropertiesDirty || ItemsDirty || SegmentsPending || LinkPending;

        // What was written in a field that is of other arms now, or that the line no longer shows.
        private void SayDropped()
        {
            var dropped = _links.TakeDropped();
            if (dropped.Length > 0) Say(DraftLinkFields.Join(_draft.Notice, dropped), error: false);
        }

        /// <summary>The options of a field from the last read, for the names a design of the library writes its formulas with (ADR-0057).</summary>
        internal LinkedPropertyOptionsResult LinkedOptionsOf(PropertyId measure) => _links.OptionsOf(measure);

        // ------------------------------------------------------------------ the variables of the drawing

        /// <summary>
        /// The variables of the drawing were read again: the fields offer the ones of now, and a text that was not confirmed stays. A draft that is
        /// not in the drawing as it is (a new line, or one with changes) takes the values they give now; an editor with no changes shows the
        /// drawing, and if that changed the window already says it.
        /// </summary>
        internal void TakeVariables(ProjectVariablesReadResult registry)
        {
            var options = LinkedPropertyOptions.ForCantilever(registry, out var unreadable);
            if (unreadable != null || !CanEdit) return;
            _links.SetOptions(options);
            SetOffersReopen(false);
            if ((_isNewRack || _dirty) && _draft.LinkedElements.Count > 0)
            {
                var values = CantileverEffectiveDesign.Resolve(_draft.Design, registry);
                if (!values.IsSuccess)
                    Say("Una variable de esta línea ya no da su valor: " + values.Error + " Cambia el valor en su campo, o elige otra variable.", error: true);
                else if (TakeValues(values)) return;
            }

            Rebuild();
        }

        /// <summary>
        /// The draft takes the values its variables give now, as an edit over what it was opened with: «Descartar» goes back to that. False when
        /// they are the ones it has.
        /// </summary>
        internal bool TakeValues(EffectiveDesignResult<CantileverLineDesign> values)
        {
            if (values?.IsSuccess != true || !values.Changed || !_draft.TakeAsEdit(values.Design, values.Variables)) return false;
            Say(RackDoorRules.ValuesTaken(values), error: false);
            Rebuild();
            return true;
        }

        // ------------------------------------------------------------------ «Volver a abrir»

        /// <summary>«Volver a abrir» makes sense for this draft: it was offered, and the line is not in the drawing.</summary>
        public bool OffersReopen => _offersReopen && _isNewRack;

        /// <summary>Offers «Volver a abrir», which reads the variables again, until they are read.</summary>
        internal void OfferReopen() => SetOffersReopen(true);

        private void SetOffersReopen(bool value)
        {
            if (_offersReopen == value) return;
            _offersReopen = value;
            OnPropertyChanged(nameof(OffersReopen));
        }

        /// <summary>Why «Volver a abrir» has to wait; null when it can.</summary>
        internal string ReopenBlockedText() => CanEdit ? null : WritingText;

        /// <summary>AutoCAD did not write the draft: the reason, and its way out when its variables changed.</summary>
        internal void WriteRefused(RackDesignWritten written)
        {
            if (written.StaleDraft) OfferReopen();
            Say(written.Message, error: true);
        }
    }
}
