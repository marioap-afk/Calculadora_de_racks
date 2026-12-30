using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.PushBack;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The fields of a Push Back that a project variable or a formula can govern (I-74 Lote 17, ADR-0064): every measure, count, box and list of
    /// its tabs, each side with its own link (Q-2). Each builder gives its field as always and says which elements it writes
    /// (<see cref="Linkable"/>); what a linkable field does is the same as in the Dinámico (<see cref="DraftLinkFields"/>).
    /// </summary>
    public sealed partial class PushBackEditorViewModel : IDraftLinkHost
    {
        private readonly DraftLinkFields _links;
        private bool _offersReopen;

        LinkedDraftEditor IDraftLinkHost.LinkDraft => _draft;

        RackCatalog IDraftLinkHost.LinkCatalog => _draft.Catalog;

        bool IDraftLinkHost.CanEditLinks => CanEdit;

        string IDraftLinkHost.LinkWaitText => WritingText;

        bool IDraftLinkHost.IsDraftOfNewRack => _isNewRack;

        void IDraftLinkHost.OfferReopen() => OfferReopen();

        string IDraftLinkHost.ReopenBlockedText() => ReopenBlockedText();

        void IDraftLinkHost.TakeVariables(ProjectVariablesReadResult registry) => TakeVariables(registry);

        string IDraftLinkHost.WriteLink(Action change) => SayingTheRule(() => Apply(change, null));

        void IDraftLinkHost.LinkChanged() => LinkChanged();

        void IDraftLinkHost.LinkPlaced(string name) => OnPropertyChanged(name);

        string IDraftLinkHost.SideLabel(PropertyId measure, string text) => SideLabel(measure, text);

        private DynamicFieldItem Linkable(DynamicFieldItem field, PropertyId measure, IEnumerable<SelectivePlace> places = null, Action<double> byHand = null, bool offered = true)
            => _links.Linkable(field, measure, places, byHand, offered);

        // A side B with every front in blank is not a side of the rack yet, and its design does not keep it: its links would have nowhere to be.
        private bool HoldsLinks(PushBackSide side) => side == PushBackSide.A || _draft.HasSideB;

        private IReadOnlyList<SelectivePlace> PlacesOf(IEnumerable<CellTarget> cells)
            => cells.Where(cell => HoldsLinks(cell.Side)).Select(cell => SelectivePlace.SideCell((int)cell.Side, cell.Front, cell.Level)).ToList();

        private IReadOnlyList<SelectivePlace> PlacesOf(IEnumerable<FrontTarget> fronts)
            => fronts.Where(front => HoldsLinks(front.Side)).Select(front => SelectivePlace.SideFront((int)front.Side, front.Front)).ToList();

        // The cells of the rack, the same for its two sides: their beds.
        private IReadOnlyList<SelectivePlace> RackPlacesOf(IEnumerable<(int Front, int Level)> cells)
            => _draft.HasSideB ? cells.Select(cell => SelectivePlace.DynamicCell(cell.Front, cell.Level)).ToList() : new List<SelectivePlace>();

        /// <summary>The options of a field from the last read, for the names a design of the library writes its formulas with (ADR-0057).</summary>
        internal LinkedPropertyOptionsResult LinkedOptionsOf(PropertyId measure) => _links.OptionsOf(measure);

        private bool LinkPending => _links.Pending;

        private string LinkPendingText => _links.PendingText;

        // The text or the state of a linkable field changed: «Modificado» and the reasons of the boundaries follow it.
        private void LinkChanged()
        {
            RefreshDirty();
            RaiseState();
        }

        private string TakeDropped() => _links.TakeDropped();

        private static string Join(params string[] texts) => DraftLinkFields.Join(texts);

        // ------------------------------------------------------------------ the variables of the drawing

        /// <summary>
        /// The variables of the drawing were read again: the fields offer the ones of now, and a text that was not confirmed stays. A draft that is
        /// not in the drawing as it is (a new rack, or one with changes) takes the values they give now; an editor with no changes shows the
        /// drawing, and if that changed the window already says it.
        /// </summary>
        internal void TakeVariables(ProjectVariablesReadResult registry)
        {
            var options = LinkedPropertyOptions.ForPushBack(registry, out var unreadable);
            if (unreadable != null || !CanEdit) return;
            _links.SetOptions(options);
            SetOffersReopen(false);
            if ((_isNewRack || _dirty) && _draft.Design != null && _draft.LinkedElements.Count > 0)
            {
                var values = PushBackEffectiveDesign.Resolve(_draft.Design, registry, _draft.Catalog);
                if (!values.IsSuccess)
                {
                    Say("Una variable de este rack ya no da su valor: " + values.Error + " Cambia el valor en su campo, o elige otra variable.", error: true);
                }
                else if (TakeValues(values))
                {
                    return;
                }
            }

            Rebuild();
            UpdateDirty();
        }

        /// <summary>
        /// The draft takes the values its variables give now, as an edit over what it was opened with: «Descartar» goes back to that. False when
        /// they are the ones it has.
        /// </summary>
        internal bool TakeValues(EffectiveDesignResult<PushBackDesign> values)
        {
            if (values?.IsSuccess != true || !values.Changed) return false;
            var sides = _draft.Composite.ActiveSelection;
            _draft.LoadFrom(values.Design, _draft.Name, values.Variables);
            if (IsTwoSided) _draft.SetSelection(sides);
            NormalizeSelection();
            Rebuild();
            RaiseSides();
            UpdateDirty();
            Say(Join(RackDoorRules.ValuesTaken(values), TakeDropped()), error: false);
            return true;
        }

        // ------------------------------------------------------------------ «Volver a abrir»

        /// <summary>«Volver a abrir» makes sense for this draft: it was offered, and the rack is not in the drawing.</summary>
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
        internal string ReopenBlockedText() => !CanEdit ? WritingText : CabeceraPending ? CabeceraPendingText : null;

        /// <summary>AutoCAD did not write the draft: the reason, and its way out when its variables changed.</summary>
        internal void WriteRefused(RackDesignWritten written)
        {
            if (written.StaleDraft) OfferReopen();
            Say(written.Message, error: true);
        }
    }
}
