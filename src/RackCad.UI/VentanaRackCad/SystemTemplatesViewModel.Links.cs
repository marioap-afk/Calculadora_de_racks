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
    /// The fields of a frente or level template that a project variable or a formula can govern (I-74 Lote 21, ADR-0066), with the same linkable field
    /// as the systems (<see cref="DraftLinkFields"/>). Since the Lote 24 (ADR-0070) they are the cells of its table and the boxes above it
    /// (<c>SystemTemplatesViewModel.Table.cs</c>): there is no section of its own.
    /// </summary>
    public sealed partial class SystemTemplatesViewModel : IDraftLinkHost
    {
        private const string WaitText = "Espera a que termine la petición a AutoCAD.";
        private const string NoVariablesText = "Aquí no se cambia: no se pudieron leer las variables del dibujo.";

        private SystemTemplateDraftEditor _editor;
        private DraftLinkFields _links;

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

        // ------------------------------------------------------------------ what the boxes of always show

        /// <summary>«Larguero a piso» is checked by hand: no variable gives it (its own field, under it, says which one does).</summary>
        public bool CanEditFloorBeam => CanEditTemplate && IsFrente && !IsGoverned(SystemTemplateLinkedProperties.FloorBeam);

        /// <summary>
        /// What of the frente a variable gives, when the variables of the drawing could not be read and it is not changed here; empty otherwise (with
        /// the variables, each field says its own one).
        /// </summary>
        public string FrenteGovernedText
        {
            get
            {
                if (!IsFrente || ReadsVariables) return string.Empty;
                var governed = SystemTemplateLinkedProperties.OfFrente.Where(measure => IsGoverned(measure)).Select(NameOf).ToList();
                return governed.Count == 0 ? string.Empty : "Con variable: " + UpdateAllText.List(governed) + ". " + NoVariablesText;
            }
        }

        /// <summary>What is to say of its variables: they give no value, or not the one the template has; empty when there is nothing.</summary>
        public string LinksNotice => Selected == null ? string.Empty
            : (_drafts.ContainsKey(Selected.Id) ? DrawingTemplatesRules.LinksNotice(Selected, LinksOf(Selected.Id), _snapshot?.Variables, _catalog())
                : Entry(Selected.Id)?.LinksNotice) ?? string.Empty;

        /// <summary>«ancho de tarima», as a sentence says it.</summary>
        internal static string NameOf(PropertyId measure)
            => SelectiveLinkedPropertyLabels.Title(measure) is { Length: > 0 } title ? char.ToLower(title[0], CultureInfo.CurrentCulture) + title.Substring(1) : measure.Value;

        /// <summary>A field of the table, or one above it, failed: it is said, and the page goes on.</summary>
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
