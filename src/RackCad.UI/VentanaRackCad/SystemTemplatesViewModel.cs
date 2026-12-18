using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>The questions of the frente and level templates of the page; one at a time, inside the detail.</summary>
    public enum SystemTemplateQuestion
    {
        None,
        New,
        Rename,
        Duplicate,
        Delete,
        Update,
    }

    /// <summary>One rack in the question of «Actualizar N racks…» of a frente or level template, with the way out when it cannot take it.</summary>
    public sealed class SystemUpdateRow : ObservableObject
    {
        private readonly Action _changed;
        private readonly string _ownWords;
        private bool _keepsOwn;

        internal SystemUpdateRow(TemplateSystemUse use, string problem, bool frente, Action changed)
        {
            RackId = use.RackId;
            Rack = use.RackName;
            Where = use.Where;
            Problem = problem ?? string.Empty;
            _ownWords = frente ? "con esos frentes como propios" : "con esas celdas como propias";
            _changed = changed;
        }

        public string RackId { get; }

        public string Rack { get; }

        public string Where { get; }

        /// <summary>Why the rack could not take the template (said by AutoCAD after a write that wrote nothing); empty when it can.</summary>
        public string Problem { get; }

        public bool HasProblem => Problem.Length > 0;

        public string Result => !HasProblem ? "Se actualiza" : _keepsOwn ? "Se queda como está, " + _ownWords : "No se puede actualizar";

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

        public string KeepLabel => "Dejarlo como está, " + _ownWords;

        public string KeepName => "Dejar " + Rack + " como está, " + _ownWords;
    }

    /// <summary>
    /// One level of a frente or level template in the page: what it carries, each value written in the draft of the template when it is
    /// valid (a value that is not is said in the row, and the draft keeps the last one).
    /// </summary>
    public sealed class SystemLevelRow : ObservableObject
    {
        private readonly SystemTemplatesViewModel _owner;
        private string _error = string.Empty;
        private IReadOnlyList<PropertyId> _governed = Array.Empty<PropertyId>();

        internal SystemLevelRow(SystemTemplatesViewModel owner, int index, SelectiveCell level, bool canRemove, bool canEdit,
            SelectiveChoiceItem beam, SelectiveChoiceItem back, SelectiveChoiceItem peralte, SelectiveChoiceItem parrilla, SelectiveChoiceItem tope)
        {
            _owner = owner;
            Index = index;
            Level = level;
            CanRemove = canRemove;
            CanEdit = canEdit;
            Beam = beam;
            Back = back;
            Peralte = peralte;
            Parrilla = parrilla;
            Tope = tope;
        }

        /// <summary>The fields of this level that a variable or a formula gives (I-74 Lote 21): they are read only here.</summary>
        internal IReadOnlyList<PropertyId> Governed { get => _governed; init => _governed = value ?? Array.Empty<PropertyId>(); }

        public bool CanEditFrente => ByHand(SystemTemplateLinkedProperties.PalletFront);

        public bool CanEditAlto => ByHand(SystemTemplateLinkedProperties.PalletHeight);

        public bool CanEditCount => ByHand(SystemTemplateLinkedProperties.PalletCount);

        public bool CanEditLength => ByHand(SystemTemplateLinkedProperties.BeamLength);

        public bool CanEditClear => ByHand(SystemTemplateLinkedProperties.Clear);

        /// <summary>«Con variable: ancho de tarima y tope.»; empty when nothing of the level is governed.</summary>
        public string GovernedText => _governed.Count == 0 ? string.Empty
            : "Con variable: " + UpdateAllText.List(_governed.Select(SystemTemplatesViewModel.NameOf).ToList()) + ". Se cambia en «Variables y fórmulas».";

        private bool ByHand(PropertyId measure) => CanEdit && !_governed.Contains(measure);

        public int Index { get; }

        internal SelectiveCell Level { get; private set; }

        public string Label => "N" + (Index + 1).ToString(CultureInfo.InvariantCulture);

        public bool CanRemove { get; private set; }

        public bool CanEdit { get; private set; }

        // In place: a list that commits its value is refreshed while it is still changing its selection, so it must not be taken away.
        internal void Refresh(SystemLevelRow next)
        {
            Level = next.Level;
            CanRemove = next.CanRemove;
            CanEdit = next.CanEdit;
            _governed = next._governed;
            Beam.Refresh(next.Beam);
            Back.Refresh(next.Back);
            Peralte.Refresh(next.Peralte);
            Parrilla.Refresh(next.Parrilla);
            Tope.Refresh(next.Tope);
            Error = string.Empty;
            foreach (var name in new[]
                     {
                         nameof(Frente), nameof(Alto), nameof(Count), nameof(Length), nameof(Clear), nameof(CanRemove), nameof(CanEdit), nameof(CanEditFrente),
                         nameof(CanEditAlto), nameof(CanEditCount), nameof(CanEditLength), nameof(CanEditClear), nameof(GovernedText),
                     })
                OnPropertyChanged(name);
        }

        public SelectiveChoiceItem Beam { get; }

        public SelectiveChoiceItem Back { get; }

        public SelectiveChoiceItem Peralte { get; }

        /// <summary>Whether the larguero of the level carries a parrilla: «Cada rack», «Con» or «Sin» (I-76).</summary>
        public SelectiveChoiceItem Parrilla { get; }

        /// <summary>Whether the larguero of the level carries a tope: «Cada rack», «Con» or «Sin» (I-76).</summary>
        public SelectiveChoiceItem Tope { get; }

        public string Frente { get => Num(Level.Pallet?.Frente ?? 0); set => Write(value, positive: true, v => _owner.SetLevel(Index, l => l.Pallet.Frente = v.Value), "Frente de tarima inválido."); }

        public string Alto { get => Num(Level.Pallet?.Alto ?? 0); set => Write(value, positive: true, v => _owner.SetLevel(Index, l => l.Pallet.Alto = v.Value), "Alto de tarima inválido."); }

        public string Count
        {
            get => Level.PalletCount.ToString(CultureInfo.InvariantCulture);
            set
            {
                if (int.TryParse(value?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) && count >= 1) Commit(() => _owner.SetLevel(Index, l => l.PalletCount = count));
                else Error = "Tarimas por nivel inválido (mínimo 1).";
            }
        }

        public string Length { get => Level.BeamLengthOverride.HasValue ? Num(Level.BeamLengthOverride.Value) : string.Empty; set => Write(value, positive: true, v => _owner.SetLevel(Index, l => l.BeamLengthOverride = v), "Largo de larguero inválido (vacío = auto).", blank: true); }

        public string Clear { get => Level.ClearOverride.HasValue ? Num(Level.ClearOverride.Value) : string.Empty; set => Write(value, positive: true, v => _owner.SetLevel(Index, l => l.ClearOverride = v), "Claro inválido (vacío = auto).", blank: true); }

        public string Error { get => _error; private set => SetProperty(ref _error, value ?? string.Empty); }

        public string RemoveName => "Quitar el nivel " + Label;

        private void Write(string text, bool positive, Func<double?, string> write, string invalid, bool blank = false)
        {
            if (blank && string.IsNullOrWhiteSpace(text))
            {
                Commit(() => write(null));
                return;
            }

            if (!double.TryParse(text?.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || double.IsInfinity(value) || (positive && !(value > 0.0)))
            {
                Error = invalid;
                return;
            }

            Commit(() => write(value));
        }

        private void Commit(Func<string> write)
        {
            if (!CanEdit) return;
            Error = write() ?? string.Empty;
        }

        private static string Num(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// I-76: the frente and level templates in the page «Plantillas de dibujo» (the Owner, 2026-12-14): the lists «Frentes» and «Niveles», and
    /// the detail of one template, whose levels are edited in a draft of the template (the drawing does not change) and written with every rack
    /// that uses it by «Actualizar N racks…», all or none, with one Undo. A rack that cannot take it is said after the write, and the question
    /// offers to leave it as it is, with its frentes or cells as its own. The page reads and writes; this part keeps the drafts.
    /// </summary>
    public sealed partial class SystemTemplatesViewModel : ObservableObject
    {
        private const string OtherWaitingText = "Hay otra petición esperando a AutoCAD: espera a que termine o pulsa «Dejar de esperar».";
        private const string SameAsFront = "same";

        private readonly TemplatesPageViewModel _page;
        private readonly Func<RackCatalog> _catalog;
        private readonly Func<IReadOnlyList<string>, IReadOnlyList<(string RackId, string Name)>> _conflictsOf;
        private readonly Dictionary<string, (DrawingSystemTemplate Template, TemplateLinks Links)> _drafts = new(StringComparer.OrdinalIgnoreCase);
        private DrawingTemplatesSnapshot _snapshot;
        private string _selectedId;
        private SystemTemplateQuestion _question;
        private DrawingSystemTemplateKind _newKind;
        private string _questionName = string.Empty;
        private string _questionError = string.Empty;
        private SelectiveChoiceItem _replacement;
        private string _replacementKey;
        private bool _deleteReplaces;
        private IReadOnlyList<SystemUpdateRow> _updateRows = Array.Empty<SystemUpdateRow>();
        private IReadOnlyList<TemplateRackProblem> _problems;
        private string _problemsOf;
        private string _problemsReplacement; // the other template of a delete that could not be written; null for an update
        private IReadOnlyList<SystemLevelRow> _levelRows = Array.Empty<SystemLevelRow>();
        private string _rowsOf;

        internal SystemTemplatesViewModel(TemplatesPageViewModel page, Func<RackCatalog> catalog, Func<IReadOnlyList<string>, IReadOnlyList<(string RackId, string Name)>> conflictsOf)
        {
            _page = page;
            _catalog = catalog;
            _conflictsOf = conflictsOf;
        }

        private bool CanEdit => _page.CanEdit;

        /// <summary>The template can be changed now (the page is read and does not write).</summary>
        public bool CanEditTemplate => CanEdit && Selected != null;

        /// <summary>Templates with changes not written: work not written of the drawing.</summary>
        public bool IsDirty => _drafts.Count > 0 || LinkPending;

        // ------------------------------------------------------------------ the lists

        public IReadOnlyList<TemplateRowItem> FrenteRows => RowsOf(DrawingSystemTemplateKind.Frente);

        public IReadOnlyList<TemplateRowItem> NivelRows => RowsOf(DrawingSystemTemplateKind.Nivel);

        public string FrenteEmptyText => FrenteRows.Count > 0 ? string.Empty
            : "Ninguna todavía. Abre un Selectivo y, en «Matriz», elige un frente y pulsa «Hacer plantilla con este frente…»; o crea una con «Nueva de frente…».";

        public string NivelEmptyText => NivelRows.Count > 0 ? string.Empty
            : "Ninguna todavía. En «Matriz» de un Selectivo, elige una celda y pulsa «Hacer plantilla con esta celda…»; o crea una con «Nueva de nivel…».";

        private IReadOnlyList<TemplateRowItem> RowsOf(DrawingSystemTemplateKind kind)
        {
            var search = _page.Search.Trim();
            return Templates().Where(t => t.Kind == kind && (search.Length == 0 || t.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)))
                .Select(t => new TemplateRowItem(t.Id, t.Name, DrawingSystemTemplateFacts.Summary(t), UsesText(t.Id), StateOf(t), IsPending(t))).ToList();
        }

        private IReadOnlyList<DrawingSystemTemplate> Templates()
            => (_snapshot?.Systems ?? Array.Empty<DrawingSystemTemplateEntry>()).Select(e => Shown(e.Template.Id))
                .Concat(_drafts.Values.Select(d => d.Template).Where(d => Entry(d.Id) == null))
                .OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(t => t.Id, StringComparer.OrdinalIgnoreCase).ToList();

        internal bool Has(string id) => Shown(id) != null;

        private DrawingSystemTemplateEntry Entry(string id) => id == null ? null : _snapshot?.FindSystem(id);

        private DrawingSystemTemplate Shown(string id) => id == null ? null : _drafts.TryGetValue(id, out var draft) ? draft.Template : Entry(id)?.Template;

        private IReadOnlyList<TemplateSystemUse> UsesOf(string id) => Entry(id)?.Uses ?? Array.Empty<TemplateSystemUse>();

        private IReadOnlyList<TemplateSystemUse> Outdated(DrawingSystemTemplate template)
            => UsesOf(template?.Id).Where(u => !SelectiveSystemTemplates.SameVersion(u.Version, template)).ToList();

        private string UsesText(string id) => UsesOf(id).Count is var count && count == 0 ? "Sin usar" : DrawingTemplatesText.Racks(count);

        private string StateOf(DrawingSystemTemplate template)
            => Entry(template.Id) == null ? "Nueva"
                : _drafts.ContainsKey(template.Id) ? "Modificada"
                : GivesOthers(template) ? "Sus variables dan otros valores"
                : Outdated(template).Count is var old && old > 0 ? DrawingTemplatesText.Racks(old) + " con otra versión"
                : "Al día";

        private bool IsPending(DrawingSystemTemplate template) => _drafts.ContainsKey(template.Id) || Outdated(template).Count > 0 || GivesOthers(template);

        // I-74 Lote 21: a build before this one changed the variables or the template, so they give other values than the ones it has.
        private bool GivesOthers(DrawingSystemTemplate template) => !_drafts.ContainsKey(template.Id) && Entry(template.Id)?.GivesOthers == true;

        // «Guardar» of such a template puts them, as the notice says: from here it is a draft with the values of now.
        private void TakeValuesOfNow()
        {
            if (Selected is not { } template || !GivesOthers(template)) return;
            var values = TemplateEffectiveDesign.Resolve(template, LinksOf(template.Id), _snapshot?.Variables, _catalog(), out var left);
            if (!values.IsSuccess) return;
            ForgetEditor();
            Keep(values.Design, left);
        }

        // ------------------------------------------------------------------ one template

        public bool IsDetail => Selected != null;

        private DrawingSystemTemplate Selected => Shown(_selectedId);

        public string SelectedId => Selected?.Id;

        public bool IsFrente => Selected?.Kind == DrawingSystemTemplateKind.Frente;

        public string Name => Selected?.Name ?? string.Empty;

        public string State => Selected == null ? string.Empty : StateOf(Selected);

        public bool SelectedIsPending => Selected != null && IsPending(Selected);

        public string Caption => Selected == null ? string.Empty
            : (IsFrente ? "Frente · " + DrawingSystemTemplateFacts.Levels(Selected.Levels.Count) : "Nivel") + " · " + UsesText(Selected.Id).ToLower(CultureInfo.CurrentCulture);

        public string WhatText => Selected == null ? string.Empty
            : IsFrente
                ? "Da a cada frente que la usa sus niveles: la tarima, las tarimas por nivel y los largueros de cada uno, si llevan parrilla y tope, y el larguero a piso con su elevación. La pieza de parrilla y de tope es la que eligió cada rack. El fondo, el poste, las cabeceras, las holguras, la altura manual y el medio frente siguen siendo de cada rack."
                : "Da a cada celda que la usa la tarima, las tarimas por nivel, los largueros y si llevan parrilla y tope (con la pieza que eligió cada rack). Una celda de un frente con plantilla de frente la da su frente.";

        public IReadOnlyList<SystemLevelRow> LevelRows => _levelRows;

        public bool FloorBeam
        {
            get => Selected?.FloorBeam == true;
            set
            {
                if (CanEditFloorBeam && Selected.FloorBeam != value) ChangeOrSay(t => t.FloorBeam = value);
            }
        }

        public string FloorBeamRise
        {
            get => Selected == null ? string.Empty : DrawingSystemTemplateFacts.Num(Selected.FloorBeamRise);
            set
            {
                if (!CanEditFloorBeamRise) return;
                if (!double.TryParse(value?.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var rise) || !(rise >= 0.0) || double.IsInfinity(rise))
                {
                    FloorBeamRiseError = "Elevación inválida (número ≥ 0).";
                    OnPropertyChanged(nameof(FloorBeamRiseError));
                    return;
                }

                FloorBeamRiseError = string.Empty;
                OnPropertyChanged(nameof(FloorBeamRiseError));
                if (!rise.Equals(Selected.FloorBeamRise)) ChangeOrSay(t => t.FloorBeamRise = rise);
            }
        }

        public string FloorBeamRiseError { get; private set; } = string.Empty;

        public string ChangesText
        {
            get
            {
                if (Selected == null || !_drafts.ContainsKey(Selected.Id)) return string.Empty;
                var drawn = Entry(Selected.Id)?.Template;
                return drawn == null ? "Esta plantilla todavía no está en el dibujo."
                    : "El dibujo todavía no cambia. Cambios: " + string.Join("; ", DrawingSystemTemplateFacts.Changes(drawn, Selected)
                        .Concat(TemplateLinkFacts.Changes(Entry(Selected.Id).Links, LinksOf(Selected.Id), _snapshot?.Variables))) + ".";
            }
        }

        public IReadOnlyList<TemplateUseItem> Uses
        {
            get
            {
                var entry = Entry(_selectedId);
                if (entry == null) return Array.Empty<TemplateUseItem>();
                return entry.Uses.Select(u =>
                {
                    var state = !entry.IsCurrent(u) ? "Con otra versión" : !SelectiveSystemTemplates.SameVersion(u.Version, Selected) ? "Por actualizar" : "Al día";
                    return new TemplateUseItem(u.RackId, u.RackName, u.Where, state, state != "Al día");
                }).ToList();
            }
        }

        public string UnusedText => Selected == null || UsesOf(Selected.Id).Count > 0 ? string.Empty
            : "Ningún rack la usa todavía. " + (Entry(Selected.Id) == null ? "Guárdala, abre" : "Abre")
              + " un Selectivo en «Racks del dibujo» y, en «Matriz», elige " + (IsFrente ? "un frente" : "una celda") + " y esta plantilla en la sección «Plantilla» del inspector.";

        public string UpdateLabel => Outdated(Selected).Count is var count && count > 0 ? "Actualizar " + DrawingTemplatesText.Racks(count) + "…" : "Guardar en el dibujo";

        public bool CanUpdate => CanEdit && SelectedIsPending && UpdateBlockedText.Length == 0;

        public string UpdateBlockedText
        {
            get
            {
                if (Selected == null || _page.IsWriting || _page.NeedsRead || !SelectedIsPending) return string.Empty;
                if (_page.OtherWaiting) return OtherWaitingText;
                if (_links?.PendingText is { } pending) return pending; // I-74 Lote 21: the text of a linkable field is not confirmed
                return ConflictText(Outdated(Selected));
            }
        }

        public bool CanDiscard => CanEdit && Selected != null && _drafts.ContainsKey(Selected.Id);

        public bool CanAddLevel => CanEdit && IsFrente && !LevelsAreGoverned;

        private string ConflictText(IEnumerable<TemplateSystemUse> uses)
        {
            var names = _conflictsOf(uses.Select(u => u.RackId).ToList()).Select(c => c.Name).ToList();
            return names.Count == 0 ? string.Empty
                : string.Join(", ", names) + (names.Count == 1 ? " tiene" : " tienen") + " cambios sin escribir en su editor: actualízalo o descártalo primero.";
        }

        /// <summary>The detail of that template; false when the page does not have it.</summary>
        internal bool Open(string id)
        {
            if (Shown(id) == null) return false;
            ForgetEditor();
            _selectedId = id;
            Ask(SystemTemplateQuestion.None);
            return true;
        }

        /// <summary>Back to the list; the drafts stay.</summary>
        /// <summary>No template of the list is open, and no question is asked («Nueva de frente…» of the list is one).</summary>
        internal void Close()
        {
            if (_selectedId == null && _question == SystemTemplateQuestion.None) return;
            ForgetEditor();
            _selectedId = null;
            Ask(SystemTemplateQuestion.None);
        }

        public void Discard()
        {
            if (!CanDiscard) return;
            _drafts.Remove(_selectedId);
            ForgetEditor();
            if (Entry(_selectedId) == null) _page.ShowList();
            _page.Say("Cambios descartados.", false);
            Ask(SystemTemplateQuestion.None);
        }

        public void AddLevel()
        {
            if (CanAddLevel) ChangeOrSay(_ => Editor.AddLevel());
        }

        public void RemoveLevel(int index)
        {
            if (!CanEdit || !IsFrente || LevelsAreGoverned || Selected.Levels.Count <= 1 || index < 0 || index >= Selected.Levels.Count) return;
            ChangeOrSay(_ => Editor.RemoveLevel(index));
        }

        // The parrilla or the tope of one level, from its row (I-76).
        private string SetSafety(int index, bool parrilla, string key)
        {
            if (!CanEdit || Selected == null || index < 0 || index >= Selected.Levels.Count) return "Espera a que termine la petición a AutoCAD.";
            var value = key == SafetyWith ? true : key == SafetyWithout ? false : (bool?)null;
            return Change(t =>
            {
                var now = SelectiveSystemTemplates.SafetyAt(t, index);
                SelectiveSystemTemplates.SetSafety(t, index, parrilla ? value : now.Parrilla, parrilla ? now.Tope : value);
            });
        }

        // A value of one level, from its row: null when it went to the draft.
        internal string SetLevel(int index, Action<SelectiveCell> write)
        {
            if (!CanEdit || Selected == null || index < 0 || index >= Selected.Levels.Count) return "Espera a que termine la petición a AutoCAD.";
            return Change(t => write(t.Levels[index]));
        }

        // The one write of a draft: a copy with the change; a template that is again as in the drawing has no draft. Why, when it was not done: what
        // a variable gives is not changed by hand (I-74 Lote 21), and the draft stays as it was.
        private string Change(Action<DrawingSystemTemplate> change)
        {
            if (Editor.Change(change) is { } refused) return refused;
            Keep(Editor.Template, Editor.Links);
            _page.Say(string.Empty, false);
            RaiseAll();
            return null;
        }

        private void ChangeOrSay(Action<DrawingSystemTemplate> change)
        {
            if (Change(change) is not { } refused) return;
            _page.Say(refused, true);
            RaiseAll(); // the control shows what the draft has
        }

        private void Keep(DrawingSystemTemplate template, TemplateLinks links)
        {
            if (Entry(template.Id) is { } drawn && SelectiveSystemTemplates.SameVersion(drawn.Template, template)
                && string.Equals(drawn.Template.Name, template.Name, StringComparison.Ordinal) && drawn.Links.SameAs(links)) _drafts.Remove(template.Id);
            else _drafts[template.Id] = (template, links);
        }

        // ------------------------------------------------------------------ the rows of the levels

        private IReadOnlyList<SystemLevelRow> BuildRows()
        {
            var template = Selected;
            if (template == null) return Array.Empty<SystemLevelRow>();
            var catalog = _catalog();
            var beams = (catalog.BeamProfiles ?? Enumerable.Empty<BeamProfileCatalogEntry>()).Where(b => !string.IsNullOrWhiteSpace(b?.Id)).Select(b => b.Id.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var rows = new List<SystemLevelRow>();
            for (var i = 0; i < template.Levels.Count; i++)
            {
                var index = i;
                var level = template.Levels[i];
                var beamOptions = beams.Select(b => new SelectiveChoiceOption(b.ToUpperInvariant(), b)).ToList();
                if (!beams.Any(b => string.Equals(b, level.BeamId?.Trim(), StringComparison.OrdinalIgnoreCase)) && !string.IsNullOrWhiteSpace(level.BeamId))
                    beamOptions.Insert(0, new SelectiveChoiceOption(level.BeamId.Trim().ToUpperInvariant(), level.BeamId.Trim() + " (no está en el catálogo)"));
                var beam = new SelectiveChoiceItem("beam" + index, "Larguero de " + Label(index), beamOptions, level.BeamId?.Trim().ToUpperInvariant(), string.Empty,
                    key => SetBeam(index, beams.FirstOrDefault(b => string.Equals(b, key, StringComparison.OrdinalIgnoreCase)) ?? key), !CanEdit);

                var backOptions = new[] { new SelectiveChoiceOption(SameAsFront, "Igual que el delantero") }.Concat(beamOptions.Where(o => o.Value != level.BeamId?.Trim().ToUpperInvariant())).ToList();
                var back = new SelectiveChoiceItem("back" + index, "Larguero trasero de " + Label(index), backOptions,
                    string.IsNullOrWhiteSpace(level.BackBeamId) ? SameAsFront : level.BackBeamId.Trim().ToUpperInvariant(), string.Empty,
                    key => SetBack(index, key == SameAsFront ? null : beams.FirstOrDefault(b => string.Equals(b, key, StringComparison.OrdinalIgnoreCase)) ?? key), !CanEdit);

                var allowed = Peraltes(catalog, level.BeamId);
                var peralteOptions = allowed.Select(p => new SelectiveChoiceOption(DrawingSystemTemplateFacts.Num(p), DrawingSystemTemplateFacts.Num(p) + " in")).ToList();
                if (!allowed.Any(p => DrawingSystemTemplateFacts.Num(p) == DrawingSystemTemplateFacts.Num(level.BeamPeralte)))
                    peralteOptions.Insert(0, new SelectiveChoiceOption(DrawingSystemTemplateFacts.Num(level.BeamPeralte), DrawingSystemTemplateFacts.Num(level.BeamPeralte) + " in"));
                var peralte = new SelectiveChoiceItem("peralte" + index, "Peralte de " + Label(index), peralteOptions, DrawingSystemTemplateFacts.Num(level.BeamPeralte), string.Empty,
                    key => SetPeralte(index, double.Parse(key, CultureInfo.InvariantCulture)), !CanEdit);

                // A level of a frente without «larguero a piso» rests on the floor at N1: no larguero, so no parrilla nor tope there.
                var safety = SelectiveSystemTemplates.SafetyAt(template, index);
                var noBeam = template.Kind == DrawingSystemTemplateKind.Frente && !template.FloorBeam && index == 0;
                var parrilla = SafetyChoice("parrilla" + index, "Parrilla de " + Label(index), safety.Parrilla, noBeam, key => SetSafety(index, true, key));
                var tope = SafetyChoice("tope" + index, "Tope de " + Label(index), safety.Tope, noBeam, key => SetSafety(index, false, key));

                rows.Add(new SystemLevelRow(this, index, level,
                    CanEdit && template.Kind == DrawingSystemTemplateKind.Frente && template.Levels.Count > 1 && !LevelsAreGoverned, CanEdit, beam, back, peralte, parrilla, tope)
                {
                    Governed = Govern(index, (beam, SystemTemplateLinkedProperties.Beam), (back, SystemTemplateLinkedProperties.BackBeam),
                        (peralte, SystemTemplateLinkedProperties.BeamPeralte), (parrilla, SystemTemplateLinkedProperties.Parrilla), (tope, SystemTemplateLinkedProperties.Tope)),
                });
            }

            rows.Reverse(); // the top level first, as the matrix of the rack
            return rows;
        }

        private static string Label(int index) => "N" + (index + 1).ToString(CultureInfo.InvariantCulture);

        private const string SafetyOfRack = "RACK";

        private const string SafetyWith = "CON";

        private const string SafetyWithout = "SIN";

        // «Cada rack», «Con», «Sin»; a level with no larguero shows «Sin larguero» and is not chosen.
        private SelectiveChoiceItem SafetyChoice(string key, string label, bool? value, bool noBeam, Func<string, string> commit)
        {
            if (noBeam)
                return new SelectiveChoiceItem(key, label, new[] { new SelectiveChoiceOption(SafetyOfRack, "Sin larguero") }, SafetyOfRack, string.Empty, commit, isReadOnly: true);
            var options = new[]
            {
                new SelectiveChoiceOption(SafetyOfRack, "Cada rack"),
                new SelectiveChoiceOption(SafetyWith, "Con"),
                new SelectiveChoiceOption(SafetyWithout, "Sin"),
            };
            return new SelectiveChoiceItem(key, label, options, value == true ? SafetyWith : value == false ? SafetyWithout : SafetyOfRack, string.Empty, commit, !CanEdit);
        }

        private static IReadOnlyList<double> Peraltes(RackCatalog catalog, string beamId)
            => PeralteList.Parse(catalog.BeamProfiles?.FirstOrDefault(b => string.Equals(b?.Id?.Trim(), beamId?.Trim(), StringComparison.OrdinalIgnoreCase))?.Peraltes);

        // As the cell of a rack (SelectiveDraftEditor.SetBeam): a peralte the new larguero does not allow becomes its first allowed one, and
        // a back larguero equal to the new front one goes back to «igual que el delantero».
        private string SetBeam(int index, string beamId)
        {
            var catalog = _catalog();
            var level = Selected?.Levels.ElementAtOrDefault(index);
            if (level == null) return null;
            var allowed = Peraltes(catalog, beamId);
            var peralte = allowed.Count > 0 && !allowed.Any(p => p.Equals(level.BeamPeralte)) ? allowed[0] : level.BeamPeralte;
            var back = string.Equals(level.BackBeamId?.Trim(), beamId, StringComparison.OrdinalIgnoreCase) ? null : level.BackBeamId;

            // What a variable gives to the back larguero or to the peralte is judged by the draft, with the value it gives (I-74 Lote 21).
            var governed = IsGoverned(SystemTemplateLinkedProperties.BackBeam, index) || IsGoverned(SystemTemplateLinkedProperties.BeamPeralte, index);
            var refusal = governed ? null : SelectiveBackBeam.Refusal(catalog, back, beamId, peralte);
            return refusal ?? SetLevel(index, _ => Editor.PutBeam(index, beamId));
        }

        private string SetBack(int index, string backId)
        {
            var level = Selected?.Levels.ElementAtOrDefault(index);
            if (level == null) return null;
            var refusal = SelectiveBackBeam.Refusal(_catalog(), backId, level.BeamId, level.BeamPeralte);
            return refusal ?? SetLevel(index, l => l.BackBeamId = backId);
        }

        private string SetPeralte(int index, double peralte)
        {
            var level = Selected?.Levels.ElementAtOrDefault(index);
            if (level == null) return null;
            var refusal = SelectiveBackBeam.Refusal(_catalog(), level.BackBeamId, level.BeamId, peralte);
            return refusal ?? SetLevel(index, l => l.BeamPeralte = peralte);
        }

        // ------------------------------------------------------------------ the questions

        public SystemTemplateQuestion Question => _question;

        public bool IsAsking => _question != SystemTemplateQuestion.None;

        public bool IsAskingName => _question == SystemTemplateQuestion.New || _question == SystemTemplateQuestion.Rename || _question == SystemTemplateQuestion.Duplicate;

        public bool IsAskingRename => _question == SystemTemplateQuestion.Rename;

        public bool IsAskingDelete => _question == SystemTemplateQuestion.Delete;

        public bool IsAskingUpdate => _question == SystemTemplateQuestion.Update;

        public string QuestionTitle => _question switch
        {
            SystemTemplateQuestion.New => _newKind == DrawingSystemTemplateKind.Frente ? "Nueva plantilla de frente" : "Nueva plantilla de nivel",
            SystemTemplateQuestion.Rename => "Renombrar «" + Name + "»",
            SystemTemplateQuestion.Duplicate => "Duplicar «" + Name + "»",
            SystemTemplateQuestion.Delete => "¿Eliminar «" + Name + "»?",
            SystemTemplateQuestion.Update => "Actualizar los racks que usan «" + Name + "»",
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

        public SelectiveChoiceItem Replacement => _replacement;

        public IReadOnlyList<SystemUpdateRow> UpdateRows => _updateRows;

        public string ConfirmLabel => _question switch
        {
            SystemTemplateQuestion.New or SystemTemplateQuestion.Duplicate => "Crear plantilla",
            SystemTemplateQuestion.Rename => "Renombrar",
            SystemTemplateQuestion.Delete => "Eliminar",
            SystemTemplateQuestion.Update => "Actualizar " + DrawingTemplatesText.Racks(_updateRows.Count(r => !r.KeepsOwn))
                                             + (_updateRows.Any(r => r.KeepsOwn) ? " y dejar " + _updateRows.Count(r => r.KeepsOwn).ToString(CultureInfo.InvariantCulture) + " como están" : string.Empty),
            _ => string.Empty,
        };

        public bool CanConfirm => CanEdit && (!ShowsUpdateRows || _updateRows.All(r => !r.HasProblem || r.KeepsOwn));

        public string DeleteText => UsesOf(_selectedId).Count is var count && count == 0
            ? "Ningún rack la usa."
            : "La " + (count == 1 ? "usa " : "usan ") + DrawingTemplatesText.Racks(count) + ". ¿Qué hacemos con " + (count == 1 ? "él?" : "ellos?");

        public bool DeleteIsInUse => UsesOf(_selectedId).Count > 0;

        public string DeleteKeepText => "Dejar en cada rack lo que tiene, " + (IsFrente ? "con esos frentes como propios" : "con esas celdas como propias") + ". El dibujo no cambia.";

        public bool CanReplace => _replacement != null && _replacement.Options.Count > 0;

        public bool DeleteReplaces
        {
            get => _deleteReplaces;
            set
            {
                if (!SetProperty(ref _deleteReplaces, value)) return;
                OnPropertyChanged(nameof(DeleteKeepsCopies));
                OnPropertyChanged(nameof(ShowsUpdateRows));
                OnPropertyChanged(nameof(CanConfirm));
            }
        }

        public bool DeleteKeepsCopies { get => !_deleteReplaces; set => DeleteReplaces = !value; }

        /// <summary>
        /// The racks of the question, each one with what happens to it: those that take the new version («Actualizar N racks…»), or those
        /// that could not take the other template of a delete, which may be left as they are.
        /// </summary>
        public bool ShowsUpdateRows => _updateRows.Count > 0 && (IsAskingUpdate || IsAskingDelete && DeleteReplaces);

        /// <summary>«Nueva de frente…» / «Nueva de nivel…» of the list.</summary>
        internal void AskNew(DrawingSystemTemplateKind kind)
        {
            if (!CanEdit) return;
            _newKind = kind;
            Ask(SystemTemplateQuestion.New);
        }

        public void AskRename()
        {
            if (CanEdit && Selected != null) Ask(SystemTemplateQuestion.Rename, Selected.Name);
        }

        public void AskDuplicate()
        {
            if (CanEdit && Selected != null) Ask(SystemTemplateQuestion.Duplicate, Selected.Name + " (copia)");
        }

        public void AskDelete() => AskDelete(null, null);

        // After a delete that could not be written: the same other template, and the racks that could not take it.
        private void AskDelete(string replacementId, IReadOnlyList<TemplateRackProblem> problems)
        {
            if (!CanEdit || Selected == null) return;
            var others = (_snapshot?.Systems ?? Array.Empty<DrawingSystemTemplateEntry>()).Select(e => e.Template)
                .Where(t => !SelectiveSystemTemplates.SameId(t.Id, _selectedId) && t.Kind == Selected.Kind)
                .Select(t => new SelectiveChoiceOption(t.Id, t.Name)).ToList();
            _replacementKey = others.FirstOrDefault(o => SelectiveSystemTemplates.SameId(o.Value, replacementId))?.Value ?? others.FirstOrDefault()?.Value;
            _replacement = new SelectiveChoiceItem("otherSystem", "Plantilla que la sustituye", others, _replacementKey, string.Empty, key =>
            {
                _replacementKey = key;
                // What the racks could not take was the other template: with another one, the write says it again.
                if (_updateRows.Count > 0 && _question == SystemTemplateQuestion.Delete)
                {
                    _updateRows = Array.Empty<SystemUpdateRow>();
                    OnPropertyChanged(nameof(UpdateRows));
                    OnPropertyChanged(nameof(ShowsUpdateRows));
                    OnPropertyChanged(nameof(CanConfirm));
                }

                return null;
            });
            _deleteReplaces = problems != null && SelectiveSystemTemplates.SameId(_replacementKey, replacementId);
            Ask(SystemTemplateQuestion.Delete);
            if (!_deleteReplaces) return;
            _updateRows = Rows(UsesOf(_selectedId), problems);
            RaiseAll();
        }

        /// <summary>«Actualizar N racks…» asks first; with no rack to change, the template is written at once.</summary>
        public void AskUpdate()
        {
            if (!CanUpdate) return;
            TakeValuesOfNow();
            if (!CanUpdate) return; // the racks it reaches now have a draft
            var uses = Outdated(Selected);
            if (uses.Count == 0)
            {
                Send(new TemplatesDoorWrite(0, _page.Session, _snapshot.Fingerprint, null, SystemTemplate: SelectiveSystemTemplates.CopyOf(Selected)) { Links = LinksOf(_selectedId) });
                return;
            }

            AskUpdate(uses, null);
        }

        private void AskUpdate(IReadOnlyList<TemplateSystemUse> uses, IReadOnlyList<TemplateRackProblem> problems)
        {
            _updateRows = Rows(uses, problems);
            Ask(SystemTemplateQuestion.Update);
        }

        private IReadOnlyList<SystemUpdateRow> Rows(IReadOnlyList<TemplateSystemUse> uses, IReadOnlyList<TemplateRackProblem> problems)
            => uses.Select(u => new SystemUpdateRow(u, problems?.FirstOrDefault(p => string.Equals(p.RackId, u.RackId, StringComparison.OrdinalIgnoreCase))?.Reason,
                IsFrente, () =>
                {
                    OnPropertyChanged(nameof(CanConfirm));
                    OnPropertyChanged(nameof(ConfirmLabel));
                })).ToList();

        public void CancelQuestion() => Ask(SystemTemplateQuestion.None);

        public void Confirm()
        {
            if (!CanConfirm) return;
            switch (_question)
            {
                case SystemTemplateQuestion.New: ConfirmNew(); break;
                case SystemTemplateQuestion.Duplicate: ConfirmDuplicate(); break;
                case SystemTemplateQuestion.Rename: ConfirmRename(); break;
                case SystemTemplateQuestion.Delete: ConfirmDelete(); break;
                case SystemTemplateQuestion.Update:
                    if (_page.OtherWaiting)
                    {
                        QuestionError = OtherWaitingText;
                        return;
                    }

                    Send(new TemplatesDoorWrite(0, _page.Session, _snapshot.Fingerprint, null, _updateRows.Where(r => r.KeepsOwn).Select(r => r.RackId).ToList(),
                        SystemTemplate: SelectiveSystemTemplates.CopyOf(Selected)) { Links = LinksOf(_selectedId) });
                    break;
            }
        }

        private void ConfirmNew()
        {
            var id = Guid.NewGuid().ToString("N");
            var problem = DrawingTemplatesRules.SystemNameProblem(QuestionName, id, Templates());
            if (problem != null)
            {
                QuestionError = problem;
                return;
            }

            var template = Seed(_newKind);
            if (template == null)
            {
                QuestionError = "El catálogo no tiene largueros: no se puede crear la plantilla.";
                return;
            }

            template.Id = id;
            template.Name = QuestionName.Trim();
            _drafts[id] = (template, TemplateLinks.None);
            _page.ShowSystem(id);
            _page.Say("Plantilla nueva. Ajusta sus niveles y guárdala en el dibujo.", false);
        }

        // A new frente starts with three levels of the first larguero of the catalog and the pallet of a new Selectivo; a level, with one.
        private DrawingSystemTemplate Seed(DrawingSystemTemplateKind kind)
        {
            var catalog = _catalog();
            var beam = catalog.BeamProfiles?.FirstOrDefault(b => !string.IsNullOrWhiteSpace(b?.Id));
            if (beam == null) return null;
            var peraltes = PeralteList.Parse(beam.Peraltes);
            var template = new DrawingSystemTemplate { Kind = kind };
            for (var i = 0; i < (kind == DrawingSystemTemplateKind.Frente ? 3 : 1); i++)
            {
                template.Levels.Add(new SelectiveCell
                {
                    Pallet = new Tarima { Frente = 42.0, Alto = 60.0 },
                    PalletCount = 2,
                    BeamId = beam.Id.Trim(),
                    BeamPeralte = peraltes.Count > 0 ? peraltes[0] : SelectiveRackDefaults.DefaultBeamPeralte,
                });
            }

            return template;
        }

        private void ConfirmDuplicate()
        {
            var id = Guid.NewGuid().ToString("N");
            var problem = DrawingTemplatesRules.SystemNameProblem(QuestionName, id, Templates());
            if (problem != null)
            {
                QuestionError = problem;
                return;
            }

            var copy = SelectiveSystemTemplates.CopyOf(Selected);
            copy.Id = id;
            copy.Name = QuestionName.Trim();
            _drafts[id] = (copy, LinksOf(_selectedId)); // I-74 Lote 21: it follows the same variables
            _page.ShowSystem(id);
            _page.Say("Copia creada. Guárdala en el dibujo para usarla en los racks.", false);
        }

        private void ConfirmRename()
        {
            var problem = DrawingTemplatesRules.SystemNameProblem(QuestionName, _selectedId, Templates());
            if (problem != null)
            {
                QuestionError = problem;
                return;
            }

            var name = QuestionName.Trim();
            Ask(SystemTemplateQuestion.None);
            ChangeOrSay(t => t.Name = name);
        }

        private void ConfirmDelete()
        {
            if (Entry(_selectedId) == null)
            {
                _drafts.Remove(_selectedId);
                _page.ShowList();
                _page.Say("Plantilla descartada.", false);
                return;
            }

            var blocked = _page.OtherWaiting ? OtherWaitingText : ConflictText(UsesOf(_selectedId));
            if (blocked.Length > 0)
            {
                QuestionError = blocked;
                return;
            }

            var other = DeleteIsInUse && DeleteReplaces && CanReplace ? Entry(_replacementKey)?.Template : null;
            var keep = other != null ? _updateRows.Where(r => r.KeepsOwn).Select(r => r.RackId).ToList() : new List<string>();
            Send(new TemplatesDoorWrite(0, _page.Session, _snapshot.Fingerprint, null, keep, DeleteId: _selectedId, ReplacementId: other?.Id));
        }

        private void Ask(SystemTemplateQuestion question, string name = "")
        {
            _question = question;
            _questionName = name;
            _questionError = string.Empty;
            if (question != SystemTemplateQuestion.Update) _updateRows = Array.Empty<SystemUpdateRow>();
            RaiseAll();
        }

        private void Send(TemplatesDoorWrite write)
        {
            _problems = null;
            _problemsOf = null;
            _problemsReplacement = null;
            _page.SendSystem(write);
        }

        // ------------------------------------------------------------------ the read and the write (by the page)

        internal void Load(DrawingTemplatesSnapshot snapshot, string settled)
        {
            _snapshot = snapshot;
            ForgetEditor();
            if (snapshot == null)
            {
                RaiseAll();
                return;
            }

            if (settled != null) _drafts.Remove(settled);
            foreach (var (template, links) in _drafts.Values.ToList())
            {
                // I-74 Lote 21: what its variables give may have changed with the drawing; one that gives no value keeps the number, and is said.
                var values = TemplateEffectiveDesign.Resolve(template, links, snapshot.Variables, _catalog(), out var left);
                if (values.IsSuccess && values.Changed) Keep(values.Design, left);
                else Keep(template, links);
            }

            if (_selectedId != null && Selected == null)
            {
                if (!SelectiveSystemTemplates.SameId(_selectedId, settled)) _page.Say("Esa plantilla ya no está en el dibujo.", true);
                _selectedId = null;
            }

            // The racks that could not take the last write: the question again, offering to leave them as they are.
            var problems = _problems;
            var of = _problemsOf;
            var replacement = _problemsReplacement;
            _problems = null;
            _problemsOf = null;
            _problemsReplacement = null;
            if (problems != null && replacement != null && SelectiveSystemTemplates.SameId(of, _selectedId) && Entry(_selectedId) != null
                && Entry(replacement) != null && UsesOf(_selectedId).Count > 0)
            {
                AskDelete(replacement, problems);
                return;
            }

            if (problems != null && replacement == null && SelectiveSystemTemplates.SameId(of, _selectedId) && Selected != null && Outdated(Selected) is var uses && uses.Count > 0)
            {
                AskUpdate(uses, problems);
                return;
            }

            Ask(SystemTemplateQuestion.None);
        }

        internal void EndWriting(TemplatesDoorWritten written, TemplatesDoorWrite pending)
        {
            if (written?.Written != true && written?.Problems?.Count > 0 && pending != null)
            {
                if (pending.SystemTemplate != null)
                {
                    _problems = written.Problems;
                    _problemsOf = pending.SystemTemplate.Id;
                }
                else if (pending.DeleteId != null && pending.ReplacementId != null)
                {
                    _problems = written.Problems;
                    _problemsOf = pending.DeleteId;
                    _problemsReplacement = pending.ReplacementId;
                }
            }

            Ask(SystemTemplateQuestion.None);
        }

        internal void RefreshConflicts()
        {
            OnPropertyChanged(nameof(CanUpdate));
            OnPropertyChanged(nameof(UpdateBlockedText));
        }

        internal void RaiseAll()
        {
            PlaceLinkFields();
            var next = BuildRows();
            if (next.Count > 0 && next.Count == _levelRows.Count && SelectiveSystemTemplates.SameId(_rowsOf, _selectedId))
            {
                for (var i = 0; i < next.Count; i++) _levelRows[i].Refresh(next[i]);
            }
            else
            {
                _levelRows = next;
                _rowsOf = _selectedId;
                OnPropertyChanged(nameof(LevelRows));
            }

            foreach (var name in new[]
                     {
                         nameof(FrenteRows), nameof(NivelRows), nameof(FrenteEmptyText), nameof(NivelEmptyText), nameof(IsDetail), nameof(SelectedId), nameof(IsFrente),
                         nameof(Name), nameof(State), nameof(SelectedIsPending), nameof(Caption), nameof(WhatText), nameof(FloorBeam), nameof(FloorBeamRise),
                         nameof(FloorBeamRiseError), nameof(ChangesText), nameof(Uses), nameof(UnusedText), nameof(UpdateLabel), nameof(CanUpdate), nameof(UpdateBlockedText),
                         nameof(CanDiscard), nameof(CanAddLevel), nameof(CanEditTemplate), nameof(IsDirty), nameof(Question), nameof(IsAsking), nameof(IsAskingName),
                         nameof(IsAskingRename), nameof(IsAskingDelete), nameof(IsAskingUpdate), nameof(QuestionTitle), nameof(QuestionName), nameof(QuestionError),
                         nameof(Replacement), nameof(UpdateRows), nameof(ConfirmLabel), nameof(CanConfirm), nameof(DeleteText), nameof(DeleteIsInUse), nameof(DeleteKeepText),
                         nameof(CanReplace), nameof(DeleteReplaces), nameof(DeleteKeepsCopies), nameof(ShowsUpdateRows), nameof(CanEditFloorBeam),
                         nameof(CanEditFloorBeamRise), nameof(LinksNotice), nameof(FrenteGovernedText),
                     })
                OnPropertyChanged(name);
        }
    }
}
