using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.FlowBed;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The six fields of a loose cama that a project variable or a formula can govern (I-74 Lote 20, ADR-0064). When the variables of the drawing
    /// were read, each measure is the linkable field of the other systems (<see cref="DraftLinkFields"/>) in the place of its box, and the two
    /// lists keep their control with the field of their variable beside it. Without them the editor is the one of always.
    /// </summary>
    public sealed partial class CamaEditorViewModel : IDraftLinkHost
    {
        private static readonly IReadOnlyDictionary<string, PropertyId> Measures = new Dictionary<string, PropertyId>(StringComparer.Ordinal)
        {
            [CamaDraftRules.LaneKey] = CamaLinkedProperties.Length,
            [CamaDraftRules.PalletKey] = CamaLinkedProperties.PalletDepth,
            [CamaDraftRules.PitchKey] = CamaLinkedProperties.RollerPitch,
            [CamaDraftRules.BrakesKey] = CamaLinkedProperties.Brakes,
        };

        private readonly DraftLinkFields _links;
        private IReadOnlyList<object> _essentials = Array.Empty<object>();
        private IReadOnlyList<object> _advancedFields = Array.Empty<object>();
        private bool _offersReopen;

        LinkedDraftEditor IDraftLinkHost.LinkDraft => _draft;

        RackCatalog IDraftLinkHost.LinkCatalog => _draft.Catalog;

        bool IDraftLinkHost.CanEditLinks => CanEdit;

        string IDraftLinkHost.LinkWaitText => WritingText;

        bool IDraftLinkHost.IsDraftOfNewRack => _isNewRack;

        void IDraftLinkHost.OfferReopen() => OfferReopen();

        string IDraftLinkHost.ReopenBlockedText() => ReopenBlockedText();

        void IDraftLinkHost.TakeVariables(ProjectVariablesReadResult registry) => TakeVariables(registry);

        string IDraftLinkHost.WriteLink(Action change) => WriteLink(change);

        void IDraftLinkHost.LinkChanged() => UpdateDirty();

        void IDraftLinkHost.LinkPlaced(string name) => OnPropertyChanged(name);

        string IDraftLinkHost.SideLabel(PropertyId measure, string text) => text;

        // ------------------------------------------------------------------ the fields

        // «Lo esencial» and «Avanzado»: the box of always, or the linkable field in its place. The lists change only when the variables are read
        // for the first time, never with what is written in one of their fields.
        private void PlaceFields()
        {
            var essentials = new List<object> { TypeField };
            Add(essentials, _links.LinkBeside("type.link", "Tipo de cama: variable de lista", CamaLinkedProperties.Type));
            essentials.Add(RollerField);
            Add(essentials, _links.LinkBeside("roller.link", "Rodillo: variable de lista", CamaLinkedProperties.Roller));
            essentials.Add(Placed(LaneField));
            essentials.Add(Placed(PalletField));
            if (!essentials.SequenceEqual(_essentials)) SetProperty(ref _essentials, essentials, nameof(Essentials));

            var advanced = new[] { Placed(PitchField), Placed(BrakesField) };
            if (!advanced.SequenceEqual(_advancedFields)) SetProperty(ref _advancedFields, advanced, nameof(AdvancedFields));
        }

        private static void Add(ICollection<object> target, DynamicFieldItem item)
        {
            if (item != null) target.Add(item);
        }

        // A problem of what was read (question 4) is said under the field: the linkable one marks only what is written in it.
        private object Placed(CamaFieldItem box)
        {
            var field = new DynamicFieldItem(box.Key, box.Label, box.Unit, box.Text, box.HasError ? box.Error : box.Hint, null, box.IsReadOnly);
            return _links.Linkable(field, Measures[box.Key]) is SelectiveElementFieldItem linkable ? linkable : box;
        }

        private bool IsGoverned(PropertyId measure) => _draft.IsLinked(measure);

        // What gives the value of a field that is not written by hand, for the texts that say where it comes from.
        private string SourceOf(PropertyId measure) => _draft.VariableOf(measure) is { Length: > 0 } name ? "la variable «" + name + "»" : "una variable";

        private string WriteLink(Action change)
        {
            if (!CanEdit) return WritingText;
            var refused = _draft.Change(change);
            if (refused != null) return refused;
            AfterChange(_draft.Notice);
            return null;
        }

        // What every change of the draft leaves: no mark of what does not apply any more, what the change says, and the fields of now.
        private void AfterChange(string notice)
        {
            if (notice != null) _refused.Remove(CamaDraftRules.PalletKey); // question 8: the pallet that was empty is now a value of the draft
            ForgetRefusalsThatDoNotApply(); // point 6 of the review
            _choiceErrors.Clear();
            Say(DraftLinkFields.Join(notice, _links.TakeDropped()), error: false);
            Rebuild();
            UpdateDirty();
        }

        // ------------------------------------------------------------------ what was written and is not confirmed

        private bool LinkPending => _links.Pending;

        private string LinkPendingText => _links.PendingText;

        /// <summary>The options of a field from the last read, for the names a design of the library writes its formulas with (ADR-0057).</summary>
        internal LinkedPropertyOptionsResult LinkedOptionsOf(PropertyId measure) => _links.OptionsOf(measure);

        // ------------------------------------------------------------------ the variables of the drawing

        /// <summary>
        /// The variables of the drawing were read again: the fields offer the ones of now, and a text that was not confirmed stays. A draft that is
        /// not in the drawing as it is (a new cama, or one with changes) takes the values they give now; an editor with no changes shows the
        /// drawing, and if that changed the window already says it.
        /// </summary>
        internal void TakeVariables(ProjectVariablesReadResult registry)
        {
            var options = LinkedPropertyOptions.ForCama(registry, out var unreadable);
            if (unreadable != null || !CanEdit) return;
            TakeOptions(options);
            SetOffersReopen(false);
            if ((_isNewRack || _dirty) && _draft.LinkedElements.Count > 0)
            {
                var values = CamaEffectiveDesign.Resolve(_draft.Snapshot(), registry, _draft.Catalog);
                if (!values.IsSuccess)
                    Say("Una variable de esta cama ya no da su valor: " + values.Error + " Cambia el valor en su campo, o elige otra variable.", error: true);
                else if (TakeValues(values)) return;
            }

            Rebuild();
            UpdateDirty();
        }

        // The boxes of always leave their place to the linkable fields: a text refused in one of them goes with it, and it is said.
        private void TakeOptions(IReadOnlyDictionary<PropertyId, LinkedPropertyOptionsResult> options)
        {
            _links.SetOptions(options);
            var gone = AllFields().Where(box => _links.Offers(Measures[box.Key]) && _refused.ContainsKey(box.Key)).ToList();
            if (gone.Count == 0) return;
            Say("Se descartó lo escrito sin confirmar en «" + string.Join("», «", gone.Select(box => box.Label)) + "».", error: false);
            foreach (var box in gone) _refused.Remove(box.Key);
        }

        /// <summary>
        /// The draft takes the values its variables give now, as an edit over what it was opened with: «Descartar» goes back to that. False when
        /// they are the ones it has.
        /// </summary>
        internal bool TakeValues(EffectiveDesignResult<FlowBedConfiguration> values)
        {
            if (values?.IsSuccess != true || !values.Changed) return false;
            _draft.LoadFrom(values.Design, _draft.Name, values.Variables);
            Say(RackDoorRules.ValuesTaken(values), error: false);
            Rebuild();
            UpdateDirty();
            return true;
        }

        // ------------------------------------------------------------------ «Volver a abrir»

        /// <summary>«Volver a abrir» makes sense for this draft: it was offered, and the cama is not in the drawing.</summary>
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
