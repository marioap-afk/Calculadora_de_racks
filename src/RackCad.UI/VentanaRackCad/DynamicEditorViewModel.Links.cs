using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Dynamic;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The fields of a Dinámico that a project variable or a formula can govern (I-74 Lotes 15 and 16, ADR-0064): the measures of «Lo esencial»,
    /// of the inspector of «Matriz», of the bed and of «Avanzado»; its boxes and its lists are in the part «Boxes». Each builder gives its field as always and says which elements it writes
    /// (<see cref="Linkable"/>); what a linkable field does is the same in the Push Back (<see cref="DraftLinkFields"/>, Lote 17).
    /// </summary>
    public sealed partial class DynamicEditorViewModel : IDraftLinkHost
    {
        private readonly DraftLinkFields _links;
        private bool _offersReopen;

        LinkedDraftEditor IDraftLinkHost.LinkDraft => _editor;

        RackCatalog IDraftLinkHost.LinkCatalog => _editor.Catalog;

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

        // «byHand» is what a number typed in «Frentes» does: the new ones copy the selected front, as always, and not the last one, as with a variable.
        private DynamicFieldItem Linkable(DynamicFieldItem field, PropertyId measure, IEnumerable<SelectivePlace> places = null, Action<int> byHand = null, bool offered = true)
            => _links.Linkable(field, measure, places, byHand == null ? null : value => byHand((int)Math.Round(value)), offered);

        private static IEnumerable<SelectivePlace> PlacesOf(IEnumerable<(int Front, int Level)> cells)
            => cells.Select(cell => SelectivePlace.DynamicCell(cell.Front, cell.Level));

        private IEnumerable<SelectivePlace> PlacesOf(IEnumerable<DynamicEditorFront> fronts)
            => fronts.Select(front => SelectivePlace.DynamicFront(IndexOf(front)));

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
            var options = LinkedPropertyOptions.ForDynamic(registry, out var unreadable);
            if (unreadable != null || !CanEdit) return;
            _links.SetOptions(options);
            SetOffersReopen(false);
            if ((_isNewRack || _dirty) && _editor.Design != null && _editor.LinkedElements.Count > 0)
            {
                var values = DynamicEffectiveDesign.Resolve(_editor.Design, registry, _editor.Catalog);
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
        internal bool TakeValues(EffectiveDesignResult<DynamicRackDesign> values)
        {
            if (values?.IsSuccess != true || !values.Changed) return false;
            var selection = CaptureSelection();
            _editor.LoadFrom(values.Design, _editor.Name, values.Variables);
            RestoreSelection(selection);
            Rebuild();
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
