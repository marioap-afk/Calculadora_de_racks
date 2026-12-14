using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-76: the frente and level templates of the drawing in the editor of a Selectivo (the Owner, 2026-12-14). In «Matriz» a cell a template
    /// gives says so («F» or «N»), the head of a frente names its template, and the section «Plantilla» of the inspector chooses the template of
    /// the selected frentes or cells, takes it away (the frente or the cell keeps what it has, as its own) or makes one with what they have.
    /// Everything is the draft of this rack; a template is changed for every rack in the page «Plantillas de dibujo».
    /// </summary>
    public sealed partial class SelectiveEditorViewModel
    {
        private const string OwnSystemKey = "own";
        private const string SystemKeyPrefix = "sys:";

        private IReadOnlyList<DrawingSystemTemplate> _drawingSystems = Array.Empty<DrawingSystemTemplate>();
        private SelectiveChoiceItem _frenteTemplateChoice;
        private SelectiveChoiceItem _nivelTemplateChoice;
        private DrawingSystemTemplateKind? _makingSystem;
        private IReadOnlyList<SelectiveMatrixPosition> _makingCells = Array.Empty<SelectiveMatrixPosition>();
        private string _newSystemName = string.Empty;
        private string _newSystemError = string.Empty;

        /// <summary>The frente and level templates of the drawing, as the window last read them; the rack keeps its own version of the ones it uses.</summary>
        public void SetDrawingSystemTemplates(IReadOnlyList<DrawingSystemTemplate> templates)
        {
            _drawingSystems = (templates ?? Array.Empty<DrawingSystemTemplate>()).Where(SelectiveSystemTemplates.IsUsable).ToList();
            RefreshSystemChoices();
        }

        /// <summary>The frente and level templates this rack uses: after a write of the rack, they are of the drawing.</summary>
        internal IReadOnlyList<DrawingSystemTemplate> RackSystemTemplates => _editor.SystemTemplates;

        // The ones of the drawing and the ones only this rack has (made here and not written yet), of one kind, by name.
        private IReadOnlyList<DrawingSystemTemplate> OfferedSystems(DrawingSystemTemplateKind? kind = null)
            => _drawingSystems
                .Concat(_editor.SystemTemplates.Where(t => SelectiveSystemTemplates.Find(_drawingSystems, t.Id) == null))
                .Where(t => kind == null || t.Kind == kind)
                .OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(t => t.Id, StringComparer.OrdinalIgnoreCase).ToList();

        private static string SystemKeyOf(DrawingSystemTemplate template) => SystemKeyPrefix + template.Id.Trim().ToUpperInvariant();

        // ------------------------------------------------------------------ the marks of «Matriz»

        // What gives a cell of the matrix over the fondos of the view: one template in all of them, or «varía».
        private (DrawingSystemTemplateKind? Kind, string Name, bool Varies) SystemMarkOf(int front, int level)
        {
            var given = new List<DrawingSystemTemplate>();
            foreach (var fondo in _editor.ScopeFondos)
            {
                if (front >= _editor.FrontCount(fondo) || level >= _editor.LevelCount(fondo, front)) continue;
                given.Add(_editor.SystemTemplateGiving(fondo, front, level));
            }

            var first = given.FirstOrDefault(t => t != null);
            if (first == null) return (null, null, false);
            var varies = given.Any(t => t == null || !SelectiveSystemTemplates.SameId(t.Id, first.Id));
            return (first.Kind, first.Name, varies);
        }

        // The words of a screen reader for the template of a cell.
        private IEnumerable<string> SystemStates(int front, int level)
        {
            var mark = SystemMarkOf(front, level);
            if (mark.Kind == null) yield break;
            yield return (mark.Kind == DrawingSystemTemplateKind.Frente ? "de la plantilla de frente «" : "de la plantilla de nivel «") + mark.Name + "»"
                         + (mark.Varies ? " en parte de los fondos" : string.Empty);
        }

        // The frente template of a column, over the fondos of the view; null when none, «varía» when they differ.
        private string FrenteTemplateNameOf(int front)
        {
            var used = _editor.ScopeFondos.Where(k => front < _editor.FrontCount(k)).Select(k => _editor.FrenteTemplateAt(k, front)).ToList();
            var first = used.FirstOrDefault(t => t != null);
            if (first == null) return null;
            return used.Any(t => t == null || !SelectiveSystemTemplates.SameId(t.Id, first.Id)) ? "varía" : first.Name;
        }

        // ------------------------------------------------------------------ the section «Plantilla» of the inspector

        /// <summary>The frente template of the selected frentes, in every fondo of the view: «Propio» or one of the drawing.</summary>
        public SelectiveChoiceItem FrenteTemplateChoice => _frenteTemplateChoice;

        /// <summary>The level template of the selected cells; read only when a frente template gives them all.</summary>
        public SelectiveChoiceItem NivelTemplateChoice => _nivelTemplateChoice;

        /// <summary>What a template of the selection gives, and how to change it; empty when none gives anything.</summary>
        public string SystemTemplateNote { get; private set; } = string.Empty;

        public bool HasSystemTemplateNote => SystemTemplateNote.Length > 0;

        public bool CanMakeFrenteTemplate => CanEdit && SelectedFronts.Count > 0 && !SelectedFronts.Any(f => FrenteTemplateNameOf(f) != null);

        public bool CanMakeNivelTemplate => CanEdit && _selection.Count > 0 && _selection.All(p => SystemMarkOf(p.FrontIndex, p.LevelIndex).Kind == null);

        /// <summary>«Ver plantilla»: the primary cell has a template.</summary>
        public bool CanSeeSystemTemplate => _selection.Count > 0 && SystemMarkOf(_primary.FrontIndex, _primary.LevelIndex).Kind != null;

        private SelectiveChoiceItem BuildFrenteChoice()
        {
            var fronts = SelectedFronts;
            var offered = OfferedSystems(DrawingSystemTemplateKind.Frente);
            var options = new[] { new SelectiveChoiceOption(OwnSystemKey, "Propio, de este rack") }
                .Concat(offered.Select(t => new SelectiveChoiceOption(SystemKeyOf(t), t.Name))).ToList();
            var used = fronts.SelectMany(f => _editor.ScopeFondos.Where(k => f < _editor.FrontCount(k)).Select(k => _editor.FrenteTemplateAt(k, f))).ToList();
            var first = used.FirstOrDefault(t => t != null);
            var varies = first != null && used.Any(t => t == null || !SelectiveSystemTemplates.SameId(t.Id, first.Id));
            var value = varies ? null : first == null ? OwnSystemKey : SystemKeyOf(first);
            var hint = fronts.Count == 0 ? "Elige un frente en la matriz."
                : varies ? "Varía: los frentes elegidos no usan la misma."
                : offered.Count == 0 && first == null ? "El dibujo aún no tiene plantillas de frente: «Hacer plantilla con este frente…» crea una."
                : string.Empty;
            return new SelectiveChoiceItem("frenteTemplate", "Plantilla del frente", options, value, hint, key =>
            {
                if (key == OwnSystemKey) return Apply(() => _editor.UseFrenteTemplate(SelectedFronts, null));
                var chosen = OfferedSystems(DrawingSystemTemplateKind.Frente).FirstOrDefault(t => SystemKeyOf(t) == key);
                return chosen == null ? "Esa plantilla ya no está en la lista." : Apply(() => _editor.UseFrenteTemplate(SelectedFronts, chosen));
            }, !CanEdit || fronts.Count == 0);
        }

        private SelectiveChoiceItem BuildNivelChoice()
        {
            var cells = _selection.ToList();
            var offered = OfferedSystems(DrawingSystemTemplateKind.Nivel);
            var options = new[] { new SelectiveChoiceOption(OwnSystemKey, "Propia, de este rack") }
                .Concat(offered.Select(t => new SelectiveChoiceOption(SystemKeyOf(t), t.Name))).ToList();
            var marks = cells.Select(p => SystemMarkOf(p.FrontIndex, p.LevelIndex)).ToList();
            var byFrente = cells.Count > 0 && marks.All(m => m.Kind == DrawingSystemTemplateKind.Frente && !m.Varies);
            var levels = new List<DrawingSystemTemplate>();
            foreach (var p in cells)
            {
                foreach (var k in _editor.ScopeFondos)
                {
                    if (p.FrontIndex < _editor.FrontCount(k) && p.LevelIndex < _editor.LevelCount(k, p.FrontIndex) && _editor.FrenteTemplateAt(k, p.FrontIndex) == null)
                        levels.Add(_editor.NivelTemplateAt(k, p.FrontIndex, p.LevelIndex));
                }
            }

            var first = levels.FirstOrDefault(t => t != null);
            var varies = first != null && levels.Any(t => t == null || !SelectiveSystemTemplates.SameId(t.Id, first.Id));
            var value = byFrente ? OwnSystemKey : varies ? null : first == null ? OwnSystemKey : SystemKeyOf(first);
            var hint = cells.Count == 0 ? "Elige una celda en la matriz."
                : byFrente ? "La plantilla del frente da estos niveles."
                : varies ? "Varía: las celdas elegidas no usan la misma."
                : string.Empty;
            return new SelectiveChoiceItem("nivelTemplate", "Plantilla de nivel", options, value, hint, key =>
            {
                if (key == OwnSystemKey) return Apply(() => _editor.UseNivelTemplate(_selection.ToList(), null));
                var chosen = OfferedSystems(DrawingSystemTemplateKind.Nivel).FirstOrDefault(t => SystemKeyOf(t) == key);
                return chosen == null ? "Esa plantilla ya no está en la lista." : Apply(() => _editor.UseNivelTemplate(_selection.ToList(), chosen));
            }, !CanEdit || cells.Count == 0 || byFrente);
        }

        private string BuildSystemNote()
        {
            if (_selection.Count == 0) return string.Empty;
            var marks = _selection.Select(p => SystemMarkOf(p.FrontIndex, p.LevelIndex)).Where(m => m.Kind != null).ToList();
            if (marks.Count == 0) return string.Empty;
            var frentes = marks.Where(m => m.Kind == DrawingSystemTemplateKind.Frente).Select(m => m.Name).Distinct().ToList();
            var niveles = marks.Where(m => m.Kind == DrawingSystemTemplateKind.Nivel).Select(m => m.Name).Distinct().ToList();
            var parts = new List<string>();
            if (frentes.Count > 0)
                parts.Add("La plantilla de frente " + string.Join(", ", frentes.Select(n => "«" + n + "»")) + " da los niveles, las tarimas, los largueros, el larguero a piso y su elevación, y la parrilla y el tope que diga.");
            if (niveles.Count > 0)
                parts.Add("La plantilla de nivel " + string.Join(", ", niveles.Select(n => "«" + n + "»")) + " da la tarima, las tarimas por nivel, los largueros y la parrilla y el tope que diga, en esas celdas.");
            parts.Add("Para cambiarlo solo en este rack, elige «Propio»; para todos los racks, en «Plantillas de dibujo». La altura manual, el medio frente y la pieza de parrilla y de tope siguen siendo del rack.");
            if (_editor.TemplateSafetyNotice is string notice) parts.Add(notice);
            return string.Join(" ", parts);
        }

        // ------------------------------------------------------------------ «Hacer plantilla con…»

        public bool IsMakingSystemTemplate => _makingSystem.HasValue;

        public string MakeSystemTitle => _makingSystem switch
        {
            DrawingSystemTemplateKind.Frente => "Nueva plantilla de frente con " + FrontsWords(_makingCells.Select(p => p.FrontIndex).Distinct().OrderBy(f => f).ToList()),
            DrawingSystemTemplateKind.Nivel => "Nueva plantilla de nivel con " + CellsWords(_makingCells),
            _ => string.Empty,
        };

        public string NewSystemName
        {
            get => _newSystemName;
            set
            {
                if (SetProperty(ref _newSystemName, value ?? string.Empty)) NewSystemError = string.Empty;
            }
        }

        public string NewSystemError
        {
            get => _newSystemError;
            private set => SetProperty(ref _newSystemError, value ?? string.Empty);
        }

        /// <summary>«Hacer plantilla con este frente…» or «… con esta celda…»: the question with the name, in the inspector.</summary>
        public void AskMakeSystemTemplate(DrawingSystemTemplateKind kind)
        {
            if (!CanEdit)
            {
                Say(BlockedEditText, error: true);
                return;
            }

            if (_selection.Count == 0)
            {
                Say(kind == DrawingSystemTemplateKind.Frente ? "Elige primero un frente en la matriz." : "Elige primero una celda en la matriz.", error: true);
                return;
            }

            SetMakingSystem(kind, _selection.ToList());
        }

        public void CancelMakeSystemTemplate() => SetMakingSystem(null, Array.Empty<SelectiveMatrixPosition>());

        public void ConfirmMakeSystemTemplate()
        {
            if (!(_makingSystem is DrawingSystemTemplateKind kind)) return;
            var name = NewSystemName.Trim();
            var id = Guid.NewGuid().ToString("N");
            var cells = _makingCells;
            var problem = DrawingTemplatesRules.SystemNameProblem(name, id, OfferedSystems());
            if (problem == null)
            {
                problem = Apply(() => kind == DrawingSystemTemplateKind.Frente
                    ? _editor.MakeFrenteTemplate(cells.Select(p => p.FrontIndex).Distinct(), id, name, out _)
                    : _editor.MakeNivelTemplate(cells, id, name, out _));
            }

            if (problem != null)
            {
                NewSystemError = problem;
                return;
            }

            SetMakingSystem(null, Array.Empty<SelectiveMatrixPosition>());
            Say((kind == DrawingSystemTemplateKind.Frente ? "El frente" : "La celda") + " es ahora la plantilla «" + name + "». Al escribir este rack " + WriteWords
                + " queda en «Plantillas de dibujo», para usarla en los demás.", error: false);
        }

        private void SetMakingSystem(DrawingSystemTemplateKind? kind, IReadOnlyList<SelectiveMatrixPosition> cells)
        {
            _makingSystem = kind;
            _makingCells = cells;
            NewSystemName = string.Empty;
            NewSystemError = string.Empty;
            OnPropertyChanged(nameof(IsMakingSystemTemplate));
            OnPropertyChanged(nameof(MakeSystemTitle));
        }

        /// <summary>«Ver plantilla» of the primary cell.</summary>
        public void SeeSystemTemplate()
        {
            var template = _editor.ScopeFondos.Select(k => _editor.SystemTemplateGiving(k, _primary.FrontIndex, _primary.LevelIndex)).FirstOrDefault(t => t != null);
            if (template == null) return;
            if (SelectiveSystemTemplates.Find(_drawingSystems, template.Id) == null)
                Say("Esa plantilla todavía no está en el dibujo: aparece en «Plantillas de dibujo» cuando escribas este rack " + WriteWords + ".", error: false);
            else
                TemplateRequested?.Invoke(template.Id);
        }

        private static string FrontsWords(IReadOnlyList<int> fronts)
            => fronts.Count == 1 ? "el frente F" + (fronts[0] + 1).ToString(CultureInfo.InvariantCulture)
                : "los frentes " + string.Join(", ", fronts.Select(f => "F" + (f + 1).ToString(CultureInfo.InvariantCulture)));

        private static string CellsWords(IReadOnlyList<SelectiveMatrixPosition> cells)
            => cells.Count == 1
                ? "la celda F" + (cells[0].FrontIndex + 1).ToString(CultureInfo.InvariantCulture) + " · N" + (cells[0].LevelIndex + 1).ToString(CultureInfo.InvariantCulture)
                : cells.Count.ToString(CultureInfo.InvariantCulture) + " celdas iguales";

        // ------------------------------------------------------------------ the refresh (RebuildSelection)

        private void RefreshSystemChoices()
        {
            var frente = BuildFrenteChoice();
            if (_frenteTemplateChoice == null) _frenteTemplateChoice = frente;
            else _frenteTemplateChoice.Refresh(frente);
            var nivel = BuildNivelChoice();
            if (_nivelTemplateChoice == null) _nivelTemplateChoice = nivel;
            else _nivelTemplateChoice.Refresh(nivel);
            SystemTemplateNote = BuildSystemNote();

            // The cells of the question that are no longer there cannot become a template.
            if (_makingSystem.HasValue && _makingCells.Any(p => !Exists(p.FrontIndex, p.LevelIndex))) SetMakingSystem(null, Array.Empty<SelectiveMatrixPosition>());
            OnPropertyChanged(nameof(FrenteTemplateChoice));
            OnPropertyChanged(nameof(NivelTemplateChoice));
            OnPropertyChanged(nameof(SystemTemplateNote));
            OnPropertyChanged(nameof(HasSystemTemplateNote));
            OnPropertyChanged(nameof(CanMakeFrenteTemplate));
            OnPropertyChanged(nameof(CanMakeNivelTemplate));
            OnPropertyChanged(nameof(CanSeeSystemTemplate));
            OnPropertyChanged(nameof(MakeSystemTitle));
        }
    }

    /// <summary>I-76: the mark of a frente or level template in a cell of «Matriz» (top center): «F» or «N», in italics when the fondos differ.</summary>
    public sealed partial class SelectiveCellItem
    {
        private string _templateBadge = string.Empty;
        private bool _templateVaries;
        private string _templateTip = string.Empty;

        public string TemplateBadge { get => _templateBadge; private set => SetProperty(ref _templateBadge, value ?? string.Empty); }

        public bool ShowsTemplate => _templateBadge.Length > 0;

        public bool TemplateVaries { get => _templateVaries; private set => SetProperty(ref _templateVaries, value); }

        public string TemplateTip { get => _templateTip; private set => SetProperty(ref _templateTip, value ?? string.Empty); }

        internal void SetTemplate(DrawingSystemTemplateKind? kind, string name, bool varies)
        {
            var had = ShowsTemplate;
            TemplateBadge = kind == DrawingSystemTemplateKind.Frente ? "F" : kind == DrawingSystemTemplateKind.Nivel ? "N" : string.Empty;
            if (had != ShowsTemplate) OnPropertyChanged(nameof(ShowsTemplate));
            TemplateVaries = varies;
            TemplateTip = kind == null ? string.Empty
                : (kind == DrawingSystemTemplateKind.Frente ? "Plantilla de frente «" : "Plantilla de nivel «") + name + "»" + (varies ? ": no en todos los fondos de la vista" : string.Empty);
        }
    }

    /// <summary>I-76: the frente template of a column of «Matriz», under its name.</summary>
    public sealed partial class SelectiveColumnHead
    {
        private string _templateName = string.Empty;

        public string TemplateName { get => _templateName; private set => SetProperty(ref _templateName, value ?? string.Empty); }

        public bool HasTemplate => _templateName.Length > 0;

        internal void SetTemplate(string name)
        {
            var had = HasTemplate;
            TemplateName = name;
            if (had != HasTemplate) OnPropertyChanged(nameof(HasTemplate));
        }
    }
}
