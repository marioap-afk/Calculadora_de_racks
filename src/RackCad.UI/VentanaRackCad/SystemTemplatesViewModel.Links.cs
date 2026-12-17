using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The fields of a frente or level template that a project variable or a formula can govern (I-74 Lote 21, ADR-0066): the section «Variables y
    /// fórmulas» of its detail, with the same linkable field as the systems (<see cref="DraftLinkFields"/>) over the level that is chosen, or over
    /// all of them at once. The table of levels stays as it is, and what a variable gives is read only in it.
    /// </summary>
    public sealed partial class SystemTemplatesViewModel : IDraftLinkHost
    {
        private const string AllLevels = "TODOS";
        private const string WaitText = "Espera a que termine la petición a AutoCAD.";
        private const string AutomaticHint = "Vacío: automático.";

        private SystemTemplateDraftEditor _editor;
        private DraftLinkFields _links;
        private SelectiveChoiceItem _linkLevel;
        private string _linkLevelKey = AllLevels;
        private IReadOnlyList<object> _frenteLinkFields = Array.Empty<object>();
        private IReadOnlyList<object> _levelLinkFields = Array.Empty<object>();

        // ------------------------------------------------------------------ the draft of the template that is shown

        private TemplateLinks LinksOf(string id)
            => id == null ? TemplateLinks.None : _drafts.TryGetValue(id, out var draft) ? draft.Links : Entry(id)?.Links ?? TemplateLinks.None;

        // One for the template that is shown, over its draft or over the one of the drawing; every change of the template goes through it.
        private SystemTemplateDraftEditor Editor
        {
            get
            {
                if (_editor != null) return _editor;
                _editor = new SystemTemplateDraftEditor(Selected, LinksOf(_selectedId), _catalog());
                _links = new DraftLinkFields(this);
                _links.SetOptions(LinkedPropertyOptions.ForSystemTemplate(_snapshot?.Variables, out _));
                return _editor;
            }
        }

        // Another template, or the same one read again: what was written in a field and not confirmed was for the other one.
        private void ForgetEditor()
        {
            _editor = null;
            _links = null;
        }

        private bool LinkPending => _links?.Pending == true;

        private bool IsGoverned(PropertyId measure, int? level = null)
            => Selected != null && Editor.IsLinked(level is int at ? SystemTemplateLinkedProperties.At(measure, at) : measure);

        private bool LevelsAreGoverned => IsFrente && IsGoverned(SystemTemplateLinkedProperties.Levels);

        // ------------------------------------------------------------------ what the table and the boxes of always show

        public bool CanEditFloorBeam => CanEditTemplate && IsFrente && !IsGoverned(SystemTemplateLinkedProperties.FloorBeam);

        public bool CanEditFloorBeamRise => CanEditTemplate && IsFrente && !IsGoverned(SystemTemplateLinkedProperties.FloorBeamRise);

        /// <summary>What of the frente a variable gives, and why no level is added or taken away by hand; empty when there is nothing.</summary>
        public string FrenteGovernedText
        {
            get
            {
                if (!IsFrente) return string.Empty;
                var governed = SystemTemplateLinkedProperties.OfFrente.Where(measure => IsGoverned(measure)).Select(NameOf).ToList();
                return governed.Count == 0 ? string.Empty : "Con variable: " + UpdateAllText.List(governed) + ". Se cambia en «Variables y fórmulas».";
            }
        }

        /// <summary>What is to say of its variables: they give no value, or not the one the template has; empty when there is nothing.</summary>
        public string LinksNotice => Selected == null ? string.Empty
            : (_drafts.ContainsKey(Selected.Id) ? DrawingTemplatesRules.LinksNotice(Selected, LinksOf(Selected.Id), _snapshot?.Variables, _catalog())
                : Entry(Selected.Id)?.LinksNotice) ?? string.Empty;

        /// <summary>«ancho de tarima», as a sentence says it.</summary>
        internal static string NameOf(PropertyId measure)
            => SelectiveLinkedPropertyLabels.Title(measure) is { Length: > 0 } title ? char.ToLower(title[0], CultureInfo.CurrentCulture) + title.Substring(1) : measure.Value;

        // The lists of a level are read only while a variable gives them. The fields of the level that one gives, in the order of the page.
        private IReadOnlyList<PropertyId> Govern(int level, params (SelectiveChoiceItem List, PropertyId Measure)[] lists)
        {
            var governed = SystemTemplateLinkedProperties.OfLevels.Where(measure => IsGoverned(measure, level)).ToList();
            foreach (var (list, _) in lists.Where(list => governed.Contains(list.Measure))) list.SetGoverned(SelectiveEditorViewModel.GovernedListText);
            return governed;
        }

        // ------------------------------------------------------------------ «Variables y fórmulas»

        /// <summary>The section is shown: the variables of the drawing were read.</summary>
        public bool OffersLinks => _levelLinkFields.Count > 0;

        /// <summary>The level whose fields are shown, or all of them; null in a level template.</summary>
        public SelectiveChoiceItem LinkLevel => _linkLevel;

        public bool HasLinkLevels => _linkLevel != null;

        /// <summary>The fields of the frente: its levels, and its larguero a piso.</summary>
        public IReadOnlyList<object> FrenteLinkFields => _frenteLinkFields;

        /// <summary>The fields of the level that is chosen, or of all of them at once.</summary>
        public IReadOnlyList<object> LevelLinkFields => _levelLinkFields;

        private void PlaceLinkFields()
        {
            var (frente, level) = (new List<object>(), new List<object>());
            PlaceLinkLevels();
            if (Selected is { } template)
            {
                _ = Editor; // with its fields
                var places = LinkPlaces();
                if (template.Kind == DrawingSystemTemplateKind.Frente)
                {
                    Add(frente, Number("levels", "Niveles", SystemTemplateLinkedProperties.Levels, null, string.Empty));
                    Add(frente, _links.LinkBeside("floorBeam", "Larguero a piso: variable Sí/No", SystemTemplateLinkedProperties.FloorBeam));
                    Add(frente, Number("floorBeamRise", "Elevación del larguero a piso", SystemTemplateLinkedProperties.FloorBeamRise, null, "in"));
                }

                Add(level, Number("front", "Frente de tarima", SystemTemplateLinkedProperties.PalletFront, places, "in"));
                Add(level, Number("height", "Alto de tarima", SystemTemplateLinkedProperties.PalletHeight, places, "in"));
                Add(level, Number("count", "Tarimas por nivel", SystemTemplateLinkedProperties.PalletCount, places, string.Empty));
                Add(level, _links.LinkBeside("beam", "Larguero: variable de lista", SystemTemplateLinkedProperties.Beam, places));
                Add(level, _links.LinkBeside("backBeam", "Larguero trasero: variable de lista", SystemTemplateLinkedProperties.BackBeam, places));
                Add(level, Number("peralte", "Peralte del larguero", SystemTemplateLinkedProperties.BeamPeralte, places, "in"));
                Add(level, Number("length", "Largo de larguero", SystemTemplateLinkedProperties.BeamLength, places, "in", AutomaticHint));
                Add(level, Number("clear", "Claro debajo", SystemTemplateLinkedProperties.Clear, places, "in", AutomaticHint));
                Add(level, Safety("parrilla", "Parrilla: variable Sí/No", SystemTemplateLinkedProperties.Parrilla, places));
                Add(level, Safety("tope", "Tope: variable Sí/No", SystemTemplateLinkedProperties.Tope, places));
            }

            // The lists change only with what there is to link, never with what is written in one of their fields.
            if (!frente.SequenceEqual(_frenteLinkFields)) SetProperty(ref _frenteLinkFields, frente, nameof(FrenteLinkFields));
            if (!level.SequenceEqual(_levelLinkFields)) SetProperty(ref _levelLinkFields, level, nameof(LevelLinkFields));
            OnPropertyChanged(nameof(OffersLinks));
        }

        // Without the variables of the drawing there is no linkable field, and the section is not shown.
        private static void Add(ICollection<object> target, DynamicFieldItem item)
        {
            if (item is SelectiveElementFieldItem) target.Add(item);
        }

        private DynamicFieldItem Number(string key, string label, PropertyId measure, IReadOnlyList<SelectivePlace> places, string unit, string hint = null)
            => _links.Linkable(new DynamicFieldItem(key, label, unit, string.Empty, hint ?? string.Empty, null, !CanEdit), measure, places);

        // N1 of a frente with no «larguero a piso» rests on the floor: it has no larguero for a parrilla nor a tope, as its row says.
        private DynamicFieldItem Safety(string key, string label, PropertyId measure, IReadOnlyList<SelectivePlace> places)
        {
            var onFloor = IsFrente && !Selected.FloorBeam && places.Count == 1 && places[0].A == 0 && !IsGoverned(measure, 0);
            return _links.LinkBeside(key, label, measure, places, locked: onFloor ? "Sin larguero: el nivel va en el piso." : null);
        }

        private IReadOnlyList<SelectivePlace> LinkPlaces()
            => int.TryParse(_linkLevelKey, NumberStyles.Integer, CultureInfo.InvariantCulture, out var level) && level < Selected.Levels.Count
                ? new[] { SelectivePlace.TemplateLevel(level) }
                : Enumerable.Range(0, Selected.Levels.Count).Select(SelectivePlace.TemplateLevel).ToArray();

        // «Todos los niveles», and each one from the top, as the table. A level that left takes the choice to all of them.
        private void PlaceLinkLevels()
        {
            SelectiveChoiceItem next = null;
            if (IsFrente)
            {
                var options = new List<SelectiveChoiceOption> { new SelectiveChoiceOption(AllLevels, "Todos los niveles") };
                options.AddRange(Enumerable.Range(0, Selected.Levels.Count).Reverse().Select(i => new SelectiveChoiceOption(i.ToString(CultureInfo.InvariantCulture), Label(i))));
                if (options.All(option => option.Value != _linkLevelKey)) _linkLevelKey = AllLevels;
                next = new SelectiveChoiceItem("linkLevel", "Nivel", options, _linkLevelKey, string.Empty, TakeLinkLevel);
            }

            if (next != null && _linkLevel != null)
            {
                _linkLevel.Refresh(next);
                return;
            }

            if (next == null && _linkLevel == null) return;
            _linkLevel = next;
            OnPropertyChanged(nameof(LinkLevel));
            OnPropertyChanged(nameof(HasLinkLevels));
        }

        private string TakeLinkLevel(string key)
        {
            _linkLevelKey = key;
            PlaceLinkFields();
            if (_links?.TakeDropped() is { Length: > 0 } dropped) _page.Say(dropped, false);
            return null;
        }

        /// <summary>A field of the section failed: it is said, and the page goes on.</summary>
        internal void FailLink(Exception ex) => _page.Say("El campo tuvo un fallo contenido: " + ex.Message, true);

        // ------------------------------------------------------------------ what the fields ask

        LinkedDraftEditor IDraftLinkHost.LinkDraft => Editor;

        RackCatalog IDraftLinkHost.LinkCatalog => _catalog();

        bool IDraftLinkHost.CanEditLinks => CanEdit;

        string IDraftLinkHost.LinkWaitText => WaitText;

        bool IDraftLinkHost.IsDraftOfNewRack => false; // the page reads the variables again with the templates

        void IDraftLinkHost.OfferReopen()
        {
        }

        bool IDraftLinkHost.OffersReopen => false;

        string IDraftLinkHost.ReopenBlockedText() => null;

        void IDraftLinkHost.TakeVariables(ProjectVariablesReadResult registry)
        {
        }

        string IDraftLinkHost.Message => _page.Message;

        bool IDraftLinkHost.MessageIsError => _page.MessageIsError;

        void IDraftLinkHost.Say(string text, bool error) => _page.Say(text, error);

        string IDraftLinkHost.WriteLink(Action change)
        {
            if (!CanEdit || Selected == null) return WaitText;
            if (Change(_ => change()) is { } refused) return refused;
            if (_links?.TakeDropped() is { Length: > 0 } dropped) _page.Say(dropped, false);
            return null;
        }

        void IDraftLinkHost.LinkChanged()
        {
            OnPropertyChanged(nameof(IsDirty));
            RefreshConflicts();
            _page.SystemDirtyChanged();
        }

        void IDraftLinkHost.LinkPlaced(string name) => OnPropertyChanged(name);

        string IDraftLinkHost.SideLabel(PropertyId measure, string text) => text;
    }
}
