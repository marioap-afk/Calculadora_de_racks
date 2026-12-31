using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows.Media;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>One template in the list of the page.</summary>
    public sealed record TemplateRowItem(string Id, string Name, string What, string Uses, string State, bool IsPending);

    /// <summary>One rack in «Dónde se usa».</summary>
    public sealed record TemplateUseItem(string RackId, string Rack, string Where, string State, bool IsOld)
    {
        public string OpenName => "Abrir " + Rack;
    }

    /// <summary>The questions of the page; one at a time, inside the page (no modal window).</summary>
    public enum TemplateQuestion
    {
        None,
        New,
        Rename,
        Delete,
        Update,
    }

    /// <summary>One rack in the question of «Actualizar N racks…»: what happens to it, and the way out when the template is too low there.</summary>
    public sealed class TemplateUpdateRow : ObservableObject
    {
        private readonly Action _changed;
        private bool _keepsOwn;

        internal TemplateUpdateRow(TemplateRackUse use, string problem, Action changed)
        {
            RackId = use.RackId;
            Rack = use.RackName;
            Where = use.Where;
            Problem = problem ?? string.Empty;
            _changed = changed;
        }

        public string RackId { get; }

        public string Rack { get; }

        public string Where { get; }

        /// <summary>Why the rack cannot take the template; empty when it can.</summary>
        public string Problem { get; }

        public bool HasProblem => Problem.Length > 0;

        public string Result => !HasProblem ? "Se actualiza" : _keepsOwn ? "Se queda como está, con una cabecera propia" : "No se puede actualizar";

        /// <summary>«Dejarlo como está, con una cabecera propia».</summary>
        public bool KeepsOwn
        {
            get => _keepsOwn;
            set
            {
                if (!SetProperty(ref _keepsOwn, value)) return;
                OnPropertyChanged(nameof(Result));
                _changed?.Invoke();
            }
        }

        public string KeepName => "Dejar " + Rack + " como está, con una cabecera propia";
    }

    /// <summary>
    /// I-76: the page «Plantillas de dibujo» of one drawing: the list of its cabecera templates, what each one carries and where it is used.
    /// A change goes to the draft of the template (the drawing does not change) and «Actualizar N racks…» writes the template and every rack
    /// that uses it, all or none, with one Undo. The page never writes AutoCAD: it hands the window one <see cref="TemplatesDoorWrite"/>.
    /// The drafts are whole templates, so reading the drawing again never loses one.
    /// </summary>
    public sealed class TemplatesPageViewModel : ObservableObject
    {
        private const string StandardFormed = "std:formada";
        private const string StandardStructural = "std:estructural";
        private const string FromTemplate = "tpl:";

        private readonly Func<RackCatalog> _catalog;
        private readonly Func<IReadOnlyList<string>, IReadOnlyList<(string RackId, string Name)>> _conflictsOf;
        private readonly Dictionary<string, (DrawingCabeceraTemplate Template, TemplateLinks Links)> _drafts = new(StringComparer.OrdinalIgnoreCase);
        private DrawingTemplatesSnapshot _snapshot;
        private string _readError = string.Empty;
        private bool _needsRead = true;
        private bool _drawingChanged;
        private bool _reading;
        private bool _writing;
        private bool _writeTaken;
        private bool _otherWaiting;
        private TemplatesDoorWrite _pending;
        private string _settledId;
        private string _selectedId;
        private string _search = string.Empty;
        private CabeceraEditorViewModel _cabecera;
        private TemplateQuestion _question;
        private string _questionName = string.Empty;
        private string _questionError = string.Empty;
        private SelectiveChoiceItem _from;
        private string _fromKey = StandardFormed;
        private SelectiveChoiceItem _replacement;
        private string _replacementKey;
        private bool _deleteReplaces;
        private IReadOnlyList<TemplateUpdateRow> _updateRows = Array.Empty<TemplateUpdateRow>();
        private string _message = string.Empty;
        private bool _messageIsError;
        private bool _messageIsOfRead; // the message says why the page could not be read

        /// <param name="session">The drawing of the page.</param>
        /// <param name="catalog">The catalog of the window.</param>
        /// <param name="conflictsOf">Of those racks, the ones with changes not written in their editor of the window.</param>
        public TemplatesPageViewModel(SessionId session, Func<RackCatalog> catalog, Func<IReadOnlyList<string>, IReadOnlyList<(string RackId, string Name)>> conflictsOf)
        {
            Session = session;
            _catalog = catalog ?? (() => new RackCatalog());
            _conflictsOf = conflictsOf ?? (_ => Array.Empty<(string, string)>());
            _systems = new SystemTemplatesViewModel(this, _catalog, _conflictsOf);
        }

        private readonly SystemTemplatesViewModel _systems;

        /// <summary>I-76: the frente and level templates of the drawing (their lists, their detail and their questions).</summary>
        public SystemTemplatesViewModel Systems => _systems;

        /// <summary>Another request of the window waits for AutoCAD.</summary>
        internal bool OtherWaiting => _otherWaiting;

        /// <summary>The detail of a cabecera template or of a frente or level template is shown.</summary>
        public bool IsAnyDetail => IsDetail || _systems.IsDetail;

        public SessionId Session { get; }

        /// <summary>What is wrong with the catalog of the window, asked with each read of the drawing (H04).</summary>
        internal Func<CatalogLoadProblem> CatalogProblem { get; set; } = () => CatalogLoadProblem.None;

        /// <summary>What was wrong with the catalog when the page was read; empty when its lists can be used.</summary>
        public string CatalogNotice { get; private set; } = string.Empty;

        public bool HasCatalogNotice => CatalogNotice.Length > 0;

        public event Action<TemplatesPageViewModel> ReadRequested;

        /// <summary>The page has a write to hand over (<see cref="BuildWrite"/>).</summary>
        public event Action<TemplatesPageViewModel> WriteRequested;

        public event Action<string> OpenRackRequested;

        /// <summary>I-88: a beam template opens in the page «Viga», where it is changed.</summary>
        public event Action<string, IReadOnlyList<SteelBeamTemplateEntry>> OpenBeamRequested;

        /// <summary>I-88: what a beam template has, in one line; the window gives it, which has the catalog of sections.</summary>
        internal Func<SteelBeamContent, string> BeamText { get; set; } = _ => string.Empty;

        /// <summary>I-88: the beam templates of the drawing; the search applies to them too.</summary>
        public IReadOnlyList<TemplateRowItem> BeamRows => (_snapshot?.Beams ?? Array.Empty<SteelBeamTemplateEntry>())
            .Where(entry => Search.Trim() is var search && (search.Length == 0 || entry.Template.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)))
            .Select(entry => new TemplateRowItem(entry.Template.Id, entry.Template.Name, BeamText(entry.Template.Content), char.ToUpperInvariant(entry.UsesText[0]) + entry.UsesText.Substring(1), "Al día", false)).ToList();

        public string BeamEmptyText => !IsLoaded || BeamRows.Count > 0 ? string.Empty
            : _snapshot.Beams.Count > 0 ? "Ninguna coincide con la búsqueda." : "Ninguna todavía. En «Nuevo» › «Viga», describe una y pulsa «Guardar como plantilla…».";

        public void OpenBeam(string id)
        {
            if (id != null && _snapshot != null) OpenBeamRequested?.Invoke(id, _snapshot.Beams);
        }

        /// <summary>I-88: a column template opens in the page «Columna», where it is changed.</summary>
        public event Action<string, DrawingTemplatesSnapshot> OpenColumnRequested;

        /// <summary>I-88: what a column template has, in one line; the window gives it, which has the catalog of sections.</summary>
        internal Func<SteelColumnContent, string> ColumnText { get; set; } = _ => string.Empty;

        /// <summary>I-88: the column templates of the drawing; the search applies to them too.</summary>
        public IReadOnlyList<TemplateRowItem> ColumnRows => (_snapshot?.Columns ?? Array.Empty<SteelColumnTemplateEntry>())
            .Where(entry => Search.Trim() is var search && (search.Length == 0 || entry.Template.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)))
            .Select(entry => new TemplateRowItem(entry.Template.Id, entry.Template.Name, ColumnText(entry.Template.Content), char.ToUpperInvariant(entry.UsesText[0]) + entry.UsesText.Substring(1), "Al día", false)).ToList();

        public string ColumnEmptyText => !IsLoaded || ColumnRows.Count > 0 ? string.Empty
            : _snapshot.Columns.Count > 0 ? "Ninguna coincide con la búsqueda." : "Ninguna todavía. En «Nuevo» › «Columna», describe una y pulsa «Guardar como plantilla…».";

        public void OpenColumn(string id)
        {
            if (id != null && _snapshot != null) OpenColumnRequested?.Invoke(id, _snapshot); // the beams of the drawing go with it, for the ones the column receives
        }

        /// <summary>I-88: a frame template opens in the page «Marco rígido», where it is changed.</summary>
        public event Action<string, DrawingTemplatesSnapshot> OpenFrameRequested;

        /// <summary>I-88: what a frame template has, in one line; the window gives it, which has the catalog of sections.</summary>
        internal Func<SteelFrameContent, string> FrameText { get; set; } = _ => string.Empty;

        /// <summary>I-88: the frame templates of the drawing; the search applies to them too.</summary>
        public IReadOnlyList<TemplateRowItem> FrameRows => (_snapshot?.Frames ?? Array.Empty<SteelFrameTemplateEntry>())
            .Where(entry => Search.Trim() is var search && (search.Length == 0 || entry.Template.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)))
            .Select(entry => new TemplateRowItem(entry.Template.Id, entry.Template.Name, FrameText(entry.Template.Content), char.ToUpperInvariant(entry.UsesText[0]) + entry.UsesText.Substring(1), "Al día", false)).ToList();

        public string FrameEmptyText => !IsLoaded || FrameRows.Count > 0 ? string.Empty
            : _snapshot.Frames.Count > 0 ? "Ninguna coincide con la búsqueda." : "Ninguna todavía. En «Nuevo» › «Marco rígido», describe uno y pulsa «Guardar como plantilla…».";

        public void OpenFrame(string id)
        {
            if (id != null && _snapshot != null) OpenFrameRequested?.Invoke(id, _snapshot); // the columns and the beams of the drawing go with it, for the ones of the frame
        }

        // ------------------------------------------------------------------ the state of the page

        public bool IsLoaded => _snapshot != null;

        public bool IsReading => _reading;

        public bool IsWriting => _writing;

        /// <summary>What the page shows is not what the drawing has now (a write just ended): nothing is changed until it is read again.</summary>
        public bool NeedsRead => _needsRead;

        public bool CanRead => !_reading && !_writing;

        public string ReadText => _reading ? "Leyendo las plantillas del dibujo…"
            : _readError.Length > 0 ? _readError
            : _drawingChanged ? "El dibujo cambió desde que se leyó esta página." : string.Empty;

        public bool ShowReadButton => !_reading && !_writing && (_needsRead || _drawingChanged || _readError.Length > 0);

        /// <summary>Templates with changes not written, or a cabecera open with changes not applied: work not written of the drawing.</summary>
        public bool IsDirty => _drafts.Count > 0 || _cabecera?.IsDirty == true || _systems.IsDirty;

        public bool CanEdit => IsLoaded && !_writing && !_needsRead;

        public string Notice => _snapshot?.Notice ?? string.Empty;

        public string WritingText => !_writing ? string.Empty
            : _writeTaken ? "AutoCAD ya está escribiendo: espera a que termine, o termina o cancela la orden en AutoCAD."
            : "Esperando a que AutoCAD escriba la plantilla y sus racks.";

        public string Message { get => _message; private set => SetProperty(ref _message, value ?? string.Empty); }

        public bool MessageIsError { get => _messageIsError; private set => SetProperty(ref _messageIsError, value); }

        public void Say(string text, bool error)
        {
            _messageIsOfRead = false;
            MessageIsError = error;
            Message = text;
        }

        // ------------------------------------------------------------------ the list

        public bool IsList => IsLoaded && !IsDetail && !_systems.IsDetail;

        public string Search
        {
            get => _search;
            set
            {
                if (!SetProperty(ref _search, value ?? string.Empty)) return;
                OnPropertyChanged(nameof(Rows));
                OnPropertyChanged(nameof(EmptyText));
                OnPropertyChanged(nameof(BeamRows)); // I-88
                OnPropertyChanged(nameof(BeamEmptyText));
                OnPropertyChanged(nameof(ColumnRows)); // I-88
                OnPropertyChanged(nameof(ColumnEmptyText));
                OnPropertyChanged(nameof(FrameRows));
                OnPropertyChanged(nameof(FrameEmptyText));
                _systems.RaiseAll();
            }
        }

        public IReadOnlyList<TemplateRowItem> Rows => Templates()
            .Where(t => _search.Trim().Length == 0 || t.Name.Contains(_search.Trim(), StringComparison.CurrentCultureIgnoreCase))
            .Select(t => new TemplateRowItem(t.Id, t.Name, DrawingTemplateFacts.Summary(t), UsesText(t.Id), StateOf(t), IsPending(t))).ToList();

        public string EmptyText => !IsLoaded || Rows.Count > 0 ? string.Empty
            : Templates().Count == 0
                ? "El dibujo todavía no tiene plantillas. Crea una con «Nueva cabecera…», o abre un Selectivo y pulsa «Hacer plantilla…» en uno de sus postes."
                : "Ninguna plantilla coincide con la búsqueda.";

        private IReadOnlyList<DrawingCabeceraTemplate> Templates()
            => (_snapshot?.Templates ?? Array.Empty<DrawingTemplateEntry>()).Select(e => Shown(e.Template.Id))
                .Concat(_drafts.Values.Select(d => d.Template).Where(d => Entry(d.Id) == null))
                .OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(t => t.Id, StringComparer.OrdinalIgnoreCase).ToList();

        private DrawingTemplateEntry Entry(string id) => _snapshot?.Find(id);

        // The template as the page shows it: its draft, or the one of the drawing.
        private DrawingCabeceraTemplate Shown(string id) => id == null ? null : _drafts.TryGetValue(id, out var draft) ? draft.Template : Entry(id)?.Template;

        // The variables and formulas of its fields (I-74 Lote 21, ADR-0066), the ones of the draft when it has one.
        private TemplateLinks LinksOf(string id)
            => id == null ? TemplateLinks.None : _drafts.TryGetValue(id, out var draft) ? draft.Links : Entry(id)?.Links ?? TemplateLinks.None;

        private IReadOnlyList<TemplateRackUse> UsesOf(string id) => Entry(id)?.Uses ?? Array.Empty<TemplateRackUse>();

        // The racks that would change with the template as the page shows it.
        private IReadOnlyList<TemplateRackUse> Outdated(DrawingCabeceraTemplate template)
            => UsesOf(template?.Id).Where(u => !DrawingCabeceraTemplates.SameVersion(u.Version, template)).ToList();

        private string UsesText(string id)
        {
            var count = UsesOf(id).Count;
            return count == 0 ? "Sin usar" : DrawingTemplatesText.Racks(count);
        }

        private string StateOf(DrawingCabeceraTemplate template)
            => Entry(template.Id) == null ? "Nueva"
                : _drafts.ContainsKey(template.Id) ? "Modificada"
                : GivesOthers(template) ? "Sus variables dan otros valores"
                : Outdated(template).Count is var old && old > 0 ? DrawingTemplatesText.Racks(old) + " con otra versión"
                : "Al día";

        private bool IsPending(DrawingCabeceraTemplate template) => _drafts.ContainsKey(template.Id) || Outdated(template).Count > 0 || GivesOthers(template);

        // I-74 Lote 21: a build before this one changed the variables or the template, so they give other values than the ones it has.
        private bool GivesOthers(DrawingCabeceraTemplate template) => !_drafts.ContainsKey(template.Id) && Entry(template.Id)?.GivesOthers == true;

        // «Guardar» of such a template puts them, as the notice says: from here it is a draft with the values of now.
        private void TakeValuesOfNow()
        {
            if (Selected is not { } template || !GivesOthers(template)) return;
            var values = TemplateEffectiveDesign.Resolve(template, LinksOf(template.Id), _snapshot?.Variables, _catalog(), out var left);
            if (values.IsSuccess) Keep(values.Design, left);
        }

        // ------------------------------------------------------------------ one template

        public bool IsDetail => Selected != null;

        private DrawingCabeceraTemplate Selected => Shown(_selectedId);

        public string SelectedId => Selected?.Id;

        public string Name => Selected?.Name ?? string.Empty;

        public string State => Selected == null ? string.Empty : StateOf(Selected);

        public bool SelectedIsPending => Selected != null && IsPending(Selected);

        public string Caption => Selected == null ? string.Empty : "Cabecera · " + UsesText(Selected.Id).ToLower(CultureInfo.CurrentCulture);

        public IReadOnlyList<DrawingTemplateFact> Facts => DrawingTemplateFacts.Of(Selected, _catalog());

        public string FactsNote => Selected?.Cabecera == null ? string.Empty
            : (Selected.Cabecera.Construction == FrameConstruction.StructuralBolted
                  ? "El fondo y el poste los pone cada rack; con poste de 4 in, la celosía es de ángulo de 2 in. Lo demás viene de la plantilla."
                  : IsOwnPostPeralte
                      ? "El fondo lo pone cada rack. El peralte de los postes y lo demás, refuerzo y paneles incluidos, vienen de la plantilla."
                      : "El fondo y el peralte los pone cada rack. Lo demás, refuerzo y paneles incluidos, viene de la plantilla.")
              + (Selected.EachPostHeight
                  ? " Los paneles que ves son los de " + CabeceraDraftEditor.Inches(Selected.Cabecera.Height) + "; en cada poste se ajustan a su alto."
                  : string.Empty);

        public TemplatePreview Preview => TemplatePreview.Of(Selected?.Cabecera);

        /// <summary>The fields of the template that a variable or a formula gives, each one with what gives it (I-74 Lote 21).</summary>
        public IReadOnlyList<DrawingTemplateFact> LinkFacts => TemplateLinkFacts.Of(LinksOf(Selected?.Id), _snapshot?.Variables);

        public bool HasLinks => Selected != null && !LinksOf(Selected.Id).IsEmpty;

        /// <summary>What is to say of those variables: they give no value, or not the one the template has; empty when there is nothing.</summary>
        public string LinksNotice => Selected == null ? string.Empty
            : (_drafts.ContainsKey(Selected.Id) ? DrawingTemplatesRules.LinksNotice(Selected, LinksOf(Selected.Id), _snapshot?.Variables, _catalog()) : Entry(Selected.Id)?.LinksNotice) ?? string.Empty;

        /// <summary>The template puts its own height in every post; off, each post keeps the height it calculates.</summary>
        public bool IsFixedHeight
        {
            get => Selected != null && !Selected.EachPostHeight;
            set
            {
                if (value) SetEachPostHeight(false);
            }
        }

        public bool IsEachPostHeight
        {
            get => Selected?.EachPostHeight == true;
            set
            {
                if (value) SetEachPostHeight(true);
            }
        }

        /// <summary>
        /// I-74 Lote 25 (ADR-0078): the posts that use the template take its peralte; off, the default, the one of each rack, which a variable of
        /// the rack may give. A structural template has no peralte of its own: it is the channel of each rack.
        /// </summary>
        public bool IsRackPostPeralte
        {
            get => Selected != null && !DrawingCabeceraTemplates.GivenPostPeralte(Selected).HasValue;
            set
            {
                if (value) SetOwnPostPeralte(false);
            }
        }

        public bool IsOwnPostPeralte
        {
            // I-74 Lote 25: what the template gives, as the racks take it; one that says its own with no peralte (a document edited by hand)
            // gives the one of each rack, and says so.
            get => Selected != null && DrawingCabeceraTemplates.GivenPostPeralte(Selected).HasValue;
            set
            {
                if (value) SetOwnPostPeralte(true);
            }
        }

        /// <summary>Whether «El de la plantilla» can be chosen: a formed template.</summary>
        public bool CanChoosePostPeralte => CanEdit && DrawingCabeceraTemplates.CanOwnPostPeralte(Selected);

        public string OwnPostPeralteLabel => "El de la plantilla" + (Selected?.Cabecera == null ? string.Empty
            : ": " + CabeceraDraftEditor.Inches(DrawingCabeceraTemplates.PeralteOfRecipe(Selected.Cabecera, _catalog())));

        public string FixedHeightLabel => "El mismo en todos los postes" + (Selected?.Cabecera == null ? string.Empty : ": " + CabeceraDraftEditor.Inches(Selected.Cabecera.Height));

        public string ChangesText
        {
            get
            {
                if (Selected == null || !_drafts.ContainsKey(Selected.Id)) return string.Empty;
                var drawn = Entry(Selected.Id)?.Template;
                return drawn == null ? "Esta plantilla todavía no está en el dibujo."
                    : "El dibujo todavía no cambia. Cambios: " + string.Join("; ", DrawingTemplateFacts.Changes(drawn, Selected, _catalog())
                        .Concat(TemplateLinkFacts.Changes(Entry(Selected.Id).Links, LinksOf(Selected.Id), _snapshot?.Variables))) + ".";
            }
        }

        public IReadOnlyList<TemplateUseItem> Uses
        {
            get
            {
                var entry = Entry(_selectedId);
                return entry == null ? Array.Empty<TemplateUseItem>()
                    : entry.Uses.Select(u => UseItemOf(entry, u, Selected)).ToList();
            }
        }

        // A level added to the rack after the template was chosen can leave its post short: the list of racks says it. With changes of the
        // template not written, a rack that has the version of the drawing is not «Al día» next to «Actualizar N racks…».
        private static TemplateUseItem UseItemOf(DrawingTemplateEntry entry, TemplateRackUse use, DrawingCabeceraTemplate shown)
        {
            var low = use.TooLow(use.Version);
            var state = !entry.IsCurrent(use) ? "Con otra versión"
                : low.Count > 0 ? "No llega al último nivel en " + use.PlacesOf(low)
                : !DrawingCabeceraTemplates.SameVersion(use.Version, shown) ? "Por actualizar"
                : "Al día";
            return new TemplateUseItem(use.RackId, use.RackName, use.Where, state, state != "Al día");
        }

        public string UnusedText => Selected == null || UsesOf(Selected.Id).Count > 0 ? string.Empty
            : "Ningún rack la usa todavía. " + (Entry(Selected.Id) == null ? "Guárdala, abre" : "Abre") + " un rack en «Racks del dibujo» y elígela: en un Selectivo, en sus postes («Avanzado»); en un Dinámico o un Push Back, en «Plantilla de cabecera» (pestaña «Rack»).";

        public string UpdateLabel => Outdated(Selected).Count is var count && count > 0 ? "Actualizar " + DrawingTemplatesText.Racks(count) + "…" : "Guardar en el dibujo";

        public bool CanUpdate => CanEdit && SelectedIsPending && UpdateBlockedText.Length == 0;

        /// <summary>Why the template cannot be written now; empty when it can.</summary>
        public string UpdateBlockedText
        {
            get
            {
                if (Selected == null || _writing || _needsRead || !SelectedIsPending) return string.Empty;
                if (_otherWaiting) return "Hay otra petición esperando a AutoCAD: espera a que termine o pulsa «Dejar de esperar».";
                return ConflictText(Outdated(Selected));
            }
        }

        public bool CanDiscard => CanEdit && Selected != null && _drafts.ContainsKey(Selected.Id);

        private string ConflictText(IEnumerable<TemplateRackUse> uses)
        {
            var names = _conflictsOf(uses.Select(u => u.RackId).ToList()).Select(c => c.Name).ToList();
            return names.Count == 0 ? string.Empty
                : string.Join(", ", names) + (names.Count == 1 ? " tiene" : " tienen") + " cambios sin escribir en su editor: actualízalo o descártalo primero.";
        }

        public void Open(string id)
        {
            if (Shown(id) == null)
            {
                Say("Esa plantilla ya no está en el dibujo.", true);
                return;
            }

            _selectedId = id;
            _systems.Close();
            Say(string.Empty, false);
            Ask(TemplateQuestion.None);
        }

        /// <summary>I-76: the detail of a frente or level template of the list.</summary>
        public void OpenSystem(string id)
        {
            if (!_systems.Has(id))
            {
                Say("Esa plantilla ya no está en el dibujo.", true);
                return;
            }

            Say(string.Empty, false);
            ShowSystem(id);
        }

        internal void ShowSystem(string id)
        {
            _selectedId = null;
            _systems.Open(id);
            Ask(TemplateQuestion.None);
        }

        /// <summary>«Nueva de frente…» / «Nueva de nivel…».</summary>
        public void AskNewSystem(RackCad.Domain.Systems.Selective.DrawingSystemTemplateKind kind)
        {
            Ask(TemplateQuestion.None);
            _systems.AskNew(kind);
        }

        /// <summary>«Ver plantilla» of a rack: the page on that template, read or still to read. A cabecera open here keeps its place.</summary>
        internal void Show(string id)
        {
            if (_cabecera != null) return;
            if (_systems.Has(id))
            {
                ShowSystem(id);
                return;
            }

            _systems.Close();
            _selectedId = id;
            Ask(TemplateQuestion.None);
        }

        /// <summary>«‹ Plantillas de dibujo»: the list; the drafts stay.</summary>
        public void ShowList()
        {
            _selectedId = null;
            _systems.Close();
            Say(string.Empty, false);
            Ask(TemplateQuestion.None);
        }

        public void OpenRack(string rackId) => OpenRackRequested?.Invoke(rackId);

        public void Discard()
        {
            if (!CanDiscard) return;
            _drafts.Remove(_selectedId);
            if (Entry(_selectedId) == null) _selectedId = null;
            Say("Cambios descartados.", false);
            Ask(TemplateQuestion.None);
        }

        private void SetEachPostHeight(bool each)
        {
            if (!CanEdit || Selected == null || Selected.EachPostHeight == each) return;
            var governed = LinksOf(Selected.Id).Has(CabeceraLinkedProperties.Height);
            Change(t => t.EachPostHeight = each);
            if (each && governed) Say("El alto deja de seguir su variable: con el alto de cada poste, la plantilla no tiene uno propio.", false); // I-74 Lote 21
        }

        private void SetOwnPostPeralte(bool own)
        {
            if (!CanEdit || Selected == null || IsOwnPostPeralte == own) return;
            if (own && !DrawingCabeceraTemplates.CanOwnPostPeralte(Selected))
            {
                Say("Una plantilla estructural no tiene peralte propio: es el del canal que pone cada rack.", true);
                return;
            }

            var governed = LinksOf(Selected.Id).Has(CabeceraLinkedProperties.PostPeralte);
            Change(t =>
            {
                t.OwnPostPeralte = own;
                // A recipe that says 0 takes the width of its post: the template gives a number, the one the label shows (it is not of the
                // version while each rack gives the peralte).
                if (own) t.Cabecera.PostPeralte = DrawingCabeceraTemplates.PeralteOfRecipe(t.Cabecera, _catalog());
            });
            if (!own && governed) Say("El peralte deja de seguir su variable: con el de cada rack, la plantilla no tiene uno propio.", false); // as the height
        }

        // The one write of a draft: a copy with the change; a template that is again as in the drawing has no draft.
        private void Change(Action<DrawingCabeceraTemplate> change, TemplateLinks links = null)
        {
            var next = DrawingCabeceraTemplates.CopyOf(Selected);
            change(next);
            Keep(next, CabeceraTemplateLinks.For(next, links ?? LinksOf(next.Id)));
            Say(string.Empty, false); // what the last write said is not about this change
            RaiseAll();
        }

        private void Keep(DrawingCabeceraTemplate template, TemplateLinks links)
        {
            if (IsAsDrawn(template, links)) _drafts.Remove(template.Id);
            else _drafts[template.Id] = (template, links);
        }

        private bool IsAsDrawn(DrawingCabeceraTemplate template, TemplateLinks links)
            => Entry(template.Id) is { } drawn && DrawingCabeceraTemplates.SameVersion(drawn.Template, template)
               && string.Equals(drawn.Template.Name, template.Name, StringComparison.Ordinal) && drawn.Links.SameAs(links);

        // ------------------------------------------------------------------ «Modificar»: the editor of cabeceras over the recipe

        public CabeceraEditorViewModel Cabecera => _cabecera;

        public bool HasCabecera => _cabecera != null;

        public void Modify()
        {
            var template = Selected;
            if (!CanEdit || template == null) return;
            CabeceraDraftEditor draft;
            try
            {
                // I-74 Lote 21 (ADR-0066): the recipe is edited with the links of the template in it, as a cabecera of its own.
                var recipe = DrawingCabeceraTemplates.CopyOf(template).Cabecera;
                LinksOf(template.Id).PutIn(recipe);
                draft = new CabeceraDraftEditor(recipe, _catalog(), CabeceraTemplates.Load(), new CabeceraDraftContext(
                    Embedded: true,
                    LockedDepth: template.Cabecera.Depth,
                    DepthOrigin: "La pone cada rack: la de su fondo. Aquí solo sirve para dibujar la plantilla.",
                    // I-74 Lote 25 (ADR-0078): a template with a peralte of its own gives it, with a number or a variable.
                    LockedPostPeralte: DrawingCabeceraTemplates.GivenPostPeralte(template).HasValue ? null : template.Cabecera.PostPeralte,
                    PostPeralteOrigin: !DrawingCabeceraTemplates.CanOwnPostPeralte(template) ? "Lo pone cada rack: el de cada poste."
                        : DrawingCabeceraTemplates.GivenPostPeralte(template).HasValue ? "El de la plantilla: lo llevan los postes que la usan, en cada rack. Vacío = el ancho del poste."
                        : "Lo pone cada rack: el de cada poste. Para darle uno de la plantilla, con un número o con una variable, elige en la plantilla «El de la plantilla».",
                    HeightReview: height => HeightNoteOf(template, height),
                    Where: "«" + template.Name + "»",
                    RackConstruction: template.Cabecera.Construction,
                    Links: property => CabeceraTemplateLinks.Takes(template, property),
                    HeightOrigin: template.EachPostHeight ? "Esta plantilla usa el alto que calcula cada poste: este solo sirve para verla. Para fijarlo, con un número o con una "
                        + "variable, elige en la plantilla «El mismo en todos los postes»." : null));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                Say("No se pudo abrir la cabecera de la plantilla: " + ex.Message, true);
                return;
            }

            Ask(TemplateQuestion.None);
            var editor = CabeceraEditorViewModel.Embedded(draft, new TemplateHost(this, template.Name), wasCustom: false);
            editor.TakeVariables(_snapshot?.Variables);
            SetCabecera(editor);
        }

        private CabeceraHeightNote HeightNoteOf(DrawingCabeceraTemplate template, double height)
        {
            if (template.EachPostHeight) return CabeceraHeightNote.None;
            var low = UsesOf(template.Id).Select(u => (Use: u, Posts: u.Posts.Where(p => SelectiveCabeceraHeightReview.IsBelowTopLoad(height, p.TopLoadLevel)).ToList()))
                .Where(u => u.Posts.Count > 0).Select(u => u.Use.RackName + " (" + u.Use.PlacesOf(u.Posts) + ")").ToList();
            return low.Count == 0 ? CabeceraHeightNote.None : new CabeceraHeightNote(CabeceraHeightSeverity.Severe, "No llega al último nivel en " + string.Join(", ", low) + ".");
        }

        private void SetCabecera(CabeceraEditorViewModel cabecera)
        {
            if (_cabecera != null) _cabecera.PropertyChanged -= OnCabeceraChanged;
            _cabecera = cabecera;
            if (_cabecera != null) _cabecera.PropertyChanged += OnCabeceraChanged;
            RaiseAll();
        }

        private void OnCabeceraChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(CabeceraEditorViewModel.IsDirty)) OnPropertyChanged(nameof(IsDirty));
        }

        private CabeceraHostAnswer TakeRecipe(RackFrameConfiguration cabecera)
        {
            if (!CanEdit || Selected == null) return CabeceraHostAnswer.Refuse("Espera a que termine la petición a AutoCAD para aplicar los cambios.");
            if (_cabecera?.Editor.OutputBlockedReason is string blocked) return CabeceraHostAnswer.Refuse("La plantilla no se puede usar así: " + blocked);
            SetCabecera(null);
            var links = TemplateLinks.OfRecipe(cabecera);
            cabecera.ValueLinks.Clear(); // the template is its numbers, and its links go beside them
            if (DrawingCabeceraTemplates.GivenPostPeralte(Selected).HasValue) cabecera.PostPeralte = DrawingCabeceraTemplates.PeralteOfRecipe(cabecera, _catalog()); // I-74 Lote 25: never 0
            Change(t => t.Cabecera = cabecera, links);
            Say(_drafts.ContainsKey(_selectedId) ? "Cambios aplicados a la plantilla. El dibujo cambia con «" + UpdateLabel + "»." : "La plantilla queda como está en el dibujo.", false);
            return CabeceraHostAnswer.Done(Message);
        }

        /// <summary>The template that holds the cabecera open in the page.</summary>
        private sealed class TemplateHost : ICabeceraEditorHost
        {
            private readonly TemplatesPageViewModel _owner;

            public TemplateHost(TemplatesPageViewModel owner, string name)
            {
                _owner = owner;
                HostName = name;
            }

            public bool IsTemplate => true;

            public string HostName { get; }

            public string Title => "Cabecera de la plantilla";

            public string CopyLabel => string.Empty;

            public IReadOnlyList<CabeceraCopyTarget> CopyTargets => Array.Empty<CabeceraCopyTarget>();

            public CabeceraHostAnswer Apply(RackFrameConfiguration cabecera, bool force) => _owner.TakeRecipe(cabecera);

            public CabeceraHostAnswer Copy(RackFrameConfiguration cabecera, IReadOnlyList<CabeceraCopyTarget> targets, bool force)
                => CabeceraHostAnswer.Refuse("La cabecera de una plantilla no se copia a postes: cada rack la elige en los suyos.");

            public void Back() => _owner.SetCabecera(null);
        }

        // ------------------------------------------------------------------ the questions

        public TemplateQuestion Question => _question;

        public bool IsAskingNew => _question == TemplateQuestion.New;

        public bool IsAskingName => _question == TemplateQuestion.New || _question == TemplateQuestion.Rename;

        public bool IsAskingRename => _question == TemplateQuestion.Rename;

        public bool IsAskingDelete => _question == TemplateQuestion.Delete;

        public bool IsAskingUpdate => _question == TemplateQuestion.Update;

        public bool IsAsking => _question != TemplateQuestion.None;

        public string QuestionTitle => _question switch
        {
            TemplateQuestion.New => "Nueva plantilla de cabecera",
            TemplateQuestion.Rename => "Renombrar «" + Name + "»",
            TemplateQuestion.Delete => "¿Eliminar «" + Name + "»?",
            TemplateQuestion.Update => "Actualizar los racks que usan «" + Name + "»",
            _ => string.Empty,
        };

        public string QuestionName
        {
            get => _questionName;
            set
            {
                if (SetProperty(ref _questionName, value ?? string.Empty)) QuestionError = string.Empty;
            }
        }

        public string QuestionError { get => _questionError; private set => SetProperty(ref _questionError, value ?? string.Empty); }

        public SelectiveChoiceItem From => _from;

        public SelectiveChoiceItem Replacement => _replacement;

        public IReadOnlyList<TemplateUpdateRow> UpdateRows => _updateRows;

        public string ConfirmLabel => _question switch
        {
            TemplateQuestion.New => "Crear plantilla",
            TemplateQuestion.Rename => "Renombrar",
            TemplateQuestion.Delete => "Eliminar",
            TemplateQuestion.Update => "Actualizar " + DrawingTemplatesText.Racks(_updateRows.Count),
            _ => string.Empty,
        };

        public bool CanConfirm => CanEdit && (_question != TemplateQuestion.Update || _updateRows.All(r => !r.HasProblem || r.KeepsOwn));

        public string DeleteText => UsesOf(_selectedId).Count is var count && count == 0
            ? "Ningún rack la usa."
            : "La " + (count == 1 ? "usa " : "usan ") + DrawingTemplatesText.Racks(count) + ". ¿Qué hacemos con " + (count == 1 ? "él?" : "ellos?");

        public bool DeleteIsInUse => UsesOf(_selectedId).Count > 0;

        public bool CanReplace => _replacement != null && _replacement.Options.Count > 0;

        /// <summary>«Cambiarla por otra plantilla y actualizar esos racks»; off, each rack keeps its own copy.</summary>
        public bool DeleteReplaces
        {
            get => _deleteReplaces;
            set
            {
                if (SetProperty(ref _deleteReplaces, value)) OnPropertyChanged(nameof(DeleteKeepsCopies));
            }
        }

        public bool DeleteKeepsCopies { get => !_deleteReplaces; set => DeleteReplaces = !value; }

        public void AskNew() => AskNew(StandardFormed, string.Empty);

        /// <summary>«Duplicar»: the question of a new one, from this one.</summary>
        public void AskDuplicate()
        {
            if (Selected != null) AskNew(FromTemplate + Selected.Id.ToUpperInvariant(), Selected.Name + " (copia)");
        }

        private void AskNew(string from, string name)
        {
            if (!CanEdit) return;
            _systems.Close(); // one question at a time: a «Nueva de frente…» asked before is dropped
            _fromKey = from;
            var options = new List<SelectiveChoiceOption>
            {
                new SelectiveChoiceOption(StandardFormed, "Cabecera estándar formada"),
                new SelectiveChoiceOption(StandardStructural, "Cabecera estándar estructural atornillada"),
            };
            options.AddRange(Templates().Select(t => new SelectiveChoiceOption(FromTemplate + t.Id.ToUpperInvariant(), t.Name)));
            _from = new SelectiveChoiceItem("from", "Partir de", options, _fromKey, string.Empty, key =>
            {
                _fromKey = key;
                return null;
            });
            Ask(TemplateQuestion.New, name);
        }

        public void AskRename()
        {
            if (CanEdit && Selected != null) Ask(TemplateQuestion.Rename, Selected.Name);
        }

        public void AskDelete()
        {
            if (!CanEdit || Selected == null) return;
            var others = (_snapshot?.Templates ?? Array.Empty<DrawingTemplateEntry>()).Select(e => e.Template)
                .Where(t => !DrawingCabeceraTemplates.SameId(t.Id, _selectedId) && t.Cabecera.Construction == Selected.Cabecera.Construction)
                .Select(t => new SelectiveChoiceOption(t.Id, t.Name)).ToList();
            _replacementKey = others.FirstOrDefault()?.Value;
            _replacement = new SelectiveChoiceItem("other", "Plantilla que la sustituye", others, _replacementKey, string.Empty, key =>
            {
                _replacementKey = key;
                return null;
            });
            _deleteReplaces = false;
            Ask(TemplateQuestion.Delete);
        }

        /// <summary>«Actualizar N racks…» asks first; with no rack to change, the template is written at once.</summary>
        public void AskUpdate()
        {
            if (!CanUpdate) return;
            TakeValuesOfNow();
            if (!CanUpdate) return; // the racks it reaches now have a draft
            var template = Selected;
            var uses = Outdated(template);
            if (uses.Count == 0)
            {
                Send(new TemplatesDoorWrite(0, Session, _snapshot.Fingerprint, DrawingCabeceraTemplates.CopyOf(template)) { Links = LinksOf(template.Id) });
                return;
            }

            _updateRows = uses.Select(u => new TemplateUpdateRow(u, TooLowText(u, template), () => OnPropertyChanged(nameof(CanConfirm)))).ToList();
            Ask(TemplateQuestion.Update);
        }

        private static string TooLowText(TemplateRackUse use, DrawingCabeceraTemplate template)
        {
            var low = use.TooLow(template);
            return low.Count == 0 ? null
                : "La plantilla mide " + CabeceraDraftEditor.Inches(template.Cabecera.Height) + " y no llega al último nivel en " + use.PlacesOf(low)
                  + " (" + CabeceraDraftEditor.Inches(Math.Round(low.Max(p => p.TopLoadLevel), 3)) + ").";
        }

        public void CancelQuestion() => Ask(TemplateQuestion.None);

        public void Confirm()
        {
            if (!CanConfirm) return;
            switch (_question)
            {
                case TemplateQuestion.New: ConfirmNew(); break;
                case TemplateQuestion.Rename: ConfirmRename(); break;
                case TemplateQuestion.Delete: ConfirmDelete(); break;
                case TemplateQuestion.Update:
                    Send(new TemplatesDoorWrite(0, Session, _snapshot.Fingerprint, DrawingCabeceraTemplates.CopyOf(Selected),
                        _updateRows.Where(r => r.KeepsOwn).Select(r => r.RackId).ToList()) { Links = LinksOf(_selectedId) });
                    break;
            }
        }

        private void ConfirmNew()
        {
            var id = Guid.NewGuid().ToString("N");
            var problem = DrawingTemplatesRules.NameProblem(QuestionName, id, Templates());
            DrawingCabeceraTemplate template = null;
            if (problem == null)
            {
                try
                {
                    template = Seed(_fromKey);
                }
                catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
                {
                    problem = "No se pudo crear la cabecera: " + ex.Message;
                }
            }

            if (problem != null || template == null)
            {
                QuestionError = problem ?? "Esa plantilla ya no está en el dibujo.";
                return;
            }

            template.Id = id;
            template.Name = QuestionName.Trim();
            template.Cabecera.Name = string.Empty;
            _drafts[id] = (template, _fromKey.StartsWith(FromTemplate, StringComparison.Ordinal) ? LinksOf(_fromKey.Substring(FromTemplate.Length)) : TemplateLinks.None);
            _selectedId = id;
            Ask(TemplateQuestion.None);
            Say("Plantilla nueva. Modifícala y guárdala en el dibujo.", false);
        }

        // A standard cabecera starts with the height of each post, as the calculated one it replaces; a copy, as its original.
        private DrawingCabeceraTemplate Seed(string key)
        {
            if (key.StartsWith(FromTemplate, StringComparison.Ordinal)) return DrawingCabeceraTemplates.CopyOf(Shown(key.Substring(FromTemplate.Length)));
            var cabecera = new HardcodedStandardRackFrameService(_catalog()).CreateDefault();
            if (key == StandardStructural)
            {
                var draft = new CabeceraDraftEditor(cabecera, _catalog(), CabeceraTemplates.Load(), CabeceraDraftContext.Standalone);
                var edit = draft.SetConstruction(FrameConstruction.StructuralBolted);
                if (!edit.Applied) throw new InvalidOperationException(edit.Error);
                cabecera = draft.Snapshot();
            }

            return new DrawingCabeceraTemplate { EachPostHeight = true, Cabecera = cabecera };
        }

        private void ConfirmRename()
        {
            var problem = DrawingTemplatesRules.NameProblem(QuestionName, _selectedId, Templates());
            if (problem != null)
            {
                QuestionError = problem;
                return;
            }

            var name = QuestionName.Trim();
            Ask(TemplateQuestion.None);
            Change(t => t.Name = name);
        }

        private void ConfirmDelete()
        {
            if (Entry(_selectedId) == null)
            {
                Discard();
                return;
            }

            var blocked = _otherWaiting ? "Hay otra petición esperando a AutoCAD: espera a que termine o pulsa «Dejar de esperar»." : ConflictText(UsesOf(_selectedId));
            if (blocked.Length > 0)
            {
                QuestionError = blocked;
                return;
            }

            var other = DeleteIsInUse && DeleteReplaces && CanReplace ? Entry(_replacementKey)?.Template : null;
            var low = other == null ? Array.Empty<string>() : UsesOf(_selectedId).Where(u => u.TooLow(other).Count > 0)
                .Select(u => u.RackName + " (" + u.PlacesOf(u.TooLow(other)) + ")").ToArray();
            if (low.Length > 0)
            {
                QuestionError = "«" + other.Name + "» mide " + CabeceraDraftEditor.Inches(other.Cabecera.Height) + " y no llega al último nivel en " + string.Join(", ", low)
                                + ". Elige otra, o deja en cada rack su propia copia.";
                return;
            }

            Send(new TemplatesDoorWrite(0, Session, _snapshot.Fingerprint, null, DeleteId: _selectedId, ReplacementId: other?.Id));
        }

        private void Ask(TemplateQuestion question, string name = "")
        {
            _question = question;
            _questionName = name;
            _questionError = string.Empty;
            if (question != TemplateQuestion.Update) _updateRows = Array.Empty<TemplateUpdateRow>();
            RaiseAll();
        }

        // ------------------------------------------------------------------ the read and the write (by the window)

        public void RequestRead()
        {
            if (!CanRead) return;
            Say(string.Empty, false); // the drawing read again is another one: what the last write said of it may be undone
            ReadRequested?.Invoke(this);
        }

        internal void SendSystem(TemplatesDoorWrite write) => Send(write);

        /// <summary>A text of a linkable field of a frente or level template changed and is not confirmed (I-74 Lote 21): work not written.</summary>
        internal void SystemDirtyChanged() => OnPropertyChanged(nameof(IsDirty));

        private void Send(TemplatesDoorWrite write)
        {
            _pending = write;
            WriteRequested?.Invoke(this);
        }

        /// <summary>What the page asked to write, with the number of the window; null when nothing waits to be written.</summary>
        internal TemplatesDoorWrite BuildWrite(long requestId) => _pending == null ? null : _pending with { RequestId = requestId };

        internal void BeginReading()
        {
            _reading = true;
            RaiseAll();
        }

        /// <summary>The read did not reach AutoCAD (or the window stopped waiting); null = with no word, the page reads again when it can.</summary>
        internal void EndReading(string failure)
        {
            _reading = false;
            if (failure != null)
            {
                Say(failure, true);
                _messageIsOfRead = true;
            }

            RaiseAll();
        }

        internal void Load(DrawingTemplatesSnapshot snapshot)
        {
            _reading = false;
            _needsRead = false;
            _drawingChanged = false;
            if (_messageIsOfRead) Say(string.Empty, false); // why the page could not read: it just did
            _readError = snapshot == null ? "No se pudieron leer las plantillas." : snapshot.Error ?? string.Empty;
            if (_readError.Length > 0)
            {
                _snapshot = null;
                _systems.Load(null, null);
                RaiseAll();
                return;
            }

            _snapshot = snapshot;
            CatalogNotice = CatalogNotices.Of(CatalogProblem(), "sal de esta página y vuelve a entrar"); // H04: the page reads each time it is shown
            var settled = _settledId;
            if (settled != null) _drafts.Remove(settled);
            _settledId = null;
            foreach (var (template, links) in _drafts.Values.ToList())
            {
                // I-74 Lote 21: what its variables give may have changed with the drawing; one that gives no value keeps the number, and is said.
                var values = TemplateEffectiveDesign.Resolve(template, links, snapshot.Variables, _catalog(), out var left);
                if (values.IsSuccess && values.Changed) Keep(values.Design, left);
                else Keep(template, links);
            }

            if (!HasCatalogNotice) _cabecera?.TakeCatalog(_catalog()); // H04-R1: one opened with a catalog that failed; a bad one never replaces a good one
            _cabecera?.TakeVariables(snapshot.Variables);

            _systems.Load(snapshot, settled); // I-76: before the question of the page, which raises it all
            if (_selectedId != null && Selected == null)
            {
                // I-76: «Ver plantilla» of a rack before the page was read: the id may be of a frente or a level template.
                var shown = snapshot.FindSystem(_selectedId) != null ? _selectedId : null;
                if (shown == null && !DrawingCabeceraTemplates.SameId(_selectedId, settled)) Say("Esa plantilla ya no está en el dibujo.", true);
                _selectedId = null;
                SetCabecera(null);
                if (shown != null) _systems.Open(shown);
            }

            Ask(TemplateQuestion.None); // what a question showed may have changed with the drawing
        }

        internal void BeginWriting()
        {
            _writing = true;
            _writeTaken = false;
            _systems.CancelQuestion();
            Ask(TemplateQuestion.None);
        }

        internal void WriteTaken()
        {
            _writeTaken = true;
            OnPropertyChanged(nameof(WritingText));
        }

        /// <summary>
        /// The answer of RACKPLANTILLASAPLICAR. Either way the page reads the drawing again: written, what it shows is the past; not written,
        /// the drawing may be another than the one it showed. The draft goes only when it was written, once the drawing is read.
        /// </summary>
        internal void EndWriting(TemplatesDoorWritten written)
        {
            var done = written?.Written == true;
            if (done) _settledId = _pending?.DeleteId ?? _pending?.Template?.Id ?? _pending?.SystemTemplate?.Id;
            _systems.EndWriting(written, _pending); // I-76: the racks that could not take it are asked about after the read
            _writing = false;
            _writeTaken = false;
            _pending = null;
            _needsRead = true;
            Say(string.IsNullOrWhiteSpace(written?.Message) ? "AutoCAD no escribió la plantilla." : written.Message.Trim(), !done);
            RaiseAll();
        }

        /// <summary>The write never reached AutoCAD (it was busy, or the window stopped waiting): the drafts stay as they were.</summary>
        internal void WriteNotSent(string why)
        {
            _writing = false;
            _writeTaken = false;
            _pending = null;
            Say(why, true);
            RaiseAll();
        }

        /// <summary>Something that is not this page changed the drawing: the page says so; the write still compares what it showed.</summary>
        internal void DrawingChanged()
        {
            if (_drawingChanged || _snapshot == null || _needsRead) return;
            _drawingChanged = true;
            OnPropertyChanged(nameof(ReadText));
            OnPropertyChanged(nameof(ShowReadButton));
        }

        internal void SetOtherRequestWaiting(bool waiting)
        {
            if (_otherWaiting == waiting) return;
            _otherWaiting = waiting;
            RefreshConflicts();
        }

        /// <summary>An editor of the window changed: whether «Actualizar N racks…» can be pressed may have changed.</summary>
        internal void RefreshConflicts()
        {
            OnPropertyChanged(nameof(CanUpdate));
            OnPropertyChanged(nameof(UpdateBlockedText));
            _systems.RefreshConflicts();
        }

        private void RaiseAll()
        {
            OnPropertyChanged(string.Empty);
            _systems.RaiseAll(); // its CanEdit is the page's
        }
    }

    /// <summary>The elevation of a cabecera as the page shows it: three drawings in one box, with their own lines (they do not scale).</summary>
    public sealed record TemplatePreview(Geometry Posts, Geometry Reinforcement, Geometry Bracing, double Width, double Height)
    {
        private const double BoxHeight = 260.0;

        public static TemplatePreview Of(RackFrameConfiguration cabecera)
        {
            if (cabecera == null || !(cabecera.Height > 0.0) || !(cabecera.Depth > 0.0)) return null;
            var scale = BoxHeight / cabecera.Height;
            var width = cabecera.Depth * scale;
            string At(double x, double elevation) => FormattableString.Invariant($"{x:0.##},{BoxHeight - (elevation * scale):0.##}");
            string Line(double x1, double y1, double x2, double y2) => "M" + At(x1, y1) + " L" + At(x2, y2) + " ";

            var posts = Line(0, 0, 0, cabecera.Height) + Line(width, 0, width, cabecera.Height);
            var reinforcement = (cabecera.LeftPost?.HasReinforcement == true ? Line(0, 0, 0, cabecera.LeftPost.ReinforcementHeight) : string.Empty)
                                + (cabecera.RightPost?.HasReinforcement == true ? Line(width, 0, width, cabecera.RightPost.ReinforcementHeight) : string.Empty);
            var bracing = string.Concat(cabecera.Horizontals.Select(h => Line(0, h.Elevation, width, h.Elevation)));
            // I-76: a panel is where its horizontals are (BracingPanelSpan): its own elevations are derived, and a template seeded from the
            // standard cabecera, read back from the drawing or structural has not derived them (0..0: every diagonal drawn flat at the bottom).
            var horizontals = BracingPanelSpan.HorizontalsById(cabecera);
            var structural = cabecera.Construction == FrameConstruction.StructuralBolted;
            foreach (var panel in cabecera.BracingPanels)
            {
                if (!BracingPanelSpan.TryGet(panel, horizontals, out var bottom, out var top)) continue;
                double low = bottom.Elevation, high = top.Elevation, middle = (low + high) / 2.0;
                // ONE rule per construction, as the editor: the structural first panel starts at the RIGHT post.
                var right = (structural ? StructuralDiagonalRule.Direction(panel) : panel.ResolveDiagonalDirection()) != DiagonalDirection.UpLeft;
                double from = right ? 0 : width, to = right ? width : 0;
                bracing += panel.Arrangement switch
                {
                    BracingPattern.SingleDiagonal => Line(from, low, to, high),
                    BracingPattern.DoubleDiagonal => Line(from, low, to, high - ((high - low) * 0.12)) + Line(from, low + ((high - low) * 0.12), to, high),
                    BracingPattern.XBracing => Line(0, low, width, high) + Line(width, low, 0, high),
                    BracingPattern.KBracing => BracingPanelSpan.KBracing(cabecera, bottom, top).Fits
                        ? Line(from, low, to, middle) + Line(to, middle, from, high) // I-76: the node on the post the lower one rises to
                        : Line(from, low, to, high),                                  // too short for the K: its single diagonal
                    _ => string.Empty,
                };
            }

            return new TemplatePreview(Frozen(posts), Frozen(reinforcement), Frozen(bracing), width, BoxHeight);
        }

        private static Geometry Frozen(string data)
        {
            var geometry = Geometry.Parse(data.Length == 0 ? "M0,0" : data);
            geometry.Freeze();
            return geometry;
        }
    }
}
