using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>The tabs of the page, in their order.</summary>
    public enum MezzanineTab
    {
        Mezzanine,
        Matrix,
        Fronts,
        Floors,
        Frames,
        Ends,
        Bom,
    }

    /// <summary>
    /// The mezzanine of the page: one immutable value that <see cref="Change"/> replaces, with the ones before for «Deshacer», the drawing shown and the views
    /// to insert. What a tab has is made again only when its parts are others (<see cref="ShapeOf"/>); any other change is read again by the same fields, so
    /// the one being used stays where it is.
    /// </summary>
    public sealed partial class MezzaninePageViewModel
    {
        /// <summary>How many changes «Deshacer» goes back.</summary>
        internal const int MaxPast = 60;

        private readonly Func<RackCatalog> _loadCatalog;
        private readonly List<PastMezzanine> _past = new List<PastMezzanine>();
        private RackCatalog _catalog;
        private MezzanineRack _rack;
        private MezzanineRack _clean; // as it was loaded or written; null when what the page has was never written
        private MezzanineAssembly _assembly;
        private IReadOnlyList<string> _errors = Array.Empty<string>();
        private IReadOnlyList<string> _notices = Array.Empty<string>();
        private IReadOnlyList<MezzanineLevelSet> _sources = Array.Empty<MezzanineLevelSet>();
        private SessionId? _sourcesSession;

        private MezzanineTab _tab;
        private string _shape;
        private string _sideShape;

        private MezzanineViewKind _viewKind = MezzanineViewKind.Plan;
        private int _viewFloor;
        private int _viewCell;
        private int _viewLine; // the id of a line
        private bool _viewDown;
        private bool _isDrawingShown = true;
        private string _previewShape;

        private HashSet<MezzanineViewKey> _checkedViews; // null: the ones the mezzanine starts with
        private string _viewsShape;
        private bool _isViewsOpen;
        private MezzanineButtons _viewMarks;
        private (MezzanineRack Of, IReadOnlyList<IReadOnlyList<int>> Cells) _sameCuts; // which cuts are equal, when they were asked, and of what

        /// <summary>What «Deshacer» brings back: the mezzanine, and, where another one took its place, which one was opened and how it was written.</summary>
        private sealed record PastMezzanine(MezzanineRack Rack, bool WasReplaced = false, OpenedMezzanine Opened = null, MezzanineRack Clean = null);

        internal MezzaninePageViewModel(IMezzaninePageHost host, Func<RackCatalog> loadCatalog)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _loadCatalog = loadCatalog ?? throw new ArgumentNullException(nameof(loadCatalog));
            Tabs = new MezzanineButtons(new (MezzanineTab Tab, string Text)[]
            {
                (MezzanineTab.Mezzanine, "Mezzanine"), (MezzanineTab.Matrix, "Matriz"), (MezzanineTab.Fronts, "Frentes y niveles"), (MezzanineTab.Floors, "Pisos y pasillos"),
                (MezzanineTab.Frames, "Postes y cabeceras"), (MezzanineTab.Ends, "Extremos y accesos"), (MezzanineTab.Bom, "BOM"),
            }.Select(tab => new MezzanineButton("Pestaña " + tab.Text, tab.Text, () => Tab = tab.Tab, isPressed: () => _tab == tab.Tab)).ToArray());
            ReadCatalog();
            Load(MezzanineExample.Create(Catalog));
        }

        /// <summary>The catalog of the page: read when the page is shown or opens a mezzanine, as it may change while the window is open.</summary>
        internal RackCatalog Catalog => _catalog;

        // Whether it is another one now. One that could not be read has no posts: the page goes on with the one it had.
        private bool ReadCatalog()
        {
            var now = _loadCatalog();
            if (ReferenceEquals(now, _catalog) || (_catalog != null && (now?.PostProfiles.Count ?? 0) == 0)) return false;
            _catalog = now;
            return true;
        }

        /// <summary>The mezzanine the page shows.</summary>
        public MezzanineRack Rack => _rack;

        /// <summary>The mezzanine calculated: one for each value, made when someone asks.</summary>
        internal MezzanineAssembly Assembly => _assembly ??= new MezzanineAssembly(_rack, Catalog);

        private MezzanineGrid Grid => Assembly.Grid;

        /// <summary>The mezzanine can be drawn: it has no errors and every box of the tab was read.</summary>
        public bool IsValid => _errors.Count == 0 && AllCells.OfType<MezzanineBox>().All(box => box.Unread == null || box.IsOfView);

        /// <summary>The name of the mezzanine; in blank, RackCad gives it the next one of the drawing.</summary>
        public string NameText
        {
            get => _rack.Name;
            set
            {
                var name = (value ?? string.Empty).Trim();
                if (name != _rack.Name) Change(rack => rack with { Name = name });
            }
        }

        // ------------------------------------------------------------------ the changes

        /// <summary>One change of the user: «Deshacer» brings back what was.</summary>
        internal void Change(Func<MezzanineRack, MezzanineRack> change)
        {
            var changed = change(_rack);
            if (ReferenceEquals(changed, _rack)) return;
            Remember(new PastMezzanine(_rack));
            // Other floors cut the levels of a linked type in other places.
            Show(MezzanineRules.IsWhole(changed) ? MezzanineEditing.WithLinkedLevels(changed, MezzanineGrid.Of(changed, Catalog)) : changed);
        }

        private void Remember(PastMezzanine past)
        {
            _past.Add(past);
            if (_past.Count > MaxPast) _past.RemoveAt(0);
        }

        /// <summary>There is something to bring back. While a request waits, its answer is about the mezzanine of the page: another one does not take its place.</summary>
        public bool CanUndo => _past.Count > 0 && (CanLetGo || !_past[_past.Count - 1].WasReplaced);

        public void Undo()
        {
            if (!CanUndo) return;
            var last = _past[_past.Count - 1];
            _past.RemoveAt(_past.Count - 1);
            var rack = last.Rack;
            if (last.WasReplaced)
            {
                CloseCabecera();
                (_opened, _clean) = (last.Opened, last.Clean);
            }
            else if (rack.LastLineId < _rack.LastLineId)
            {
                // The lines added since are gone, but their numbers were given: their views may be in the drawing.
                rack = rack with { LastLineId = _rack.LastLineId };
                if (ReferenceEquals(last.Rack, _clean)) _clean = rack;
            }

            Show(rack);
        }

        /// <summary>«Volver al ejemplo»: the generic mezzanine the page starts with, as a new one; «Deshacer» brings back what the page had.</summary>
        public void Reset()
        {
            if (!CanLetGo) return;
            var had = new PastMezzanine(_rack, true, _opened, _clean);
            if (IsEditing) LetGo();
            Load(MezzanineExample.Create(Catalog));
            Remember(had);
            Say(string.Empty, failed: false);
        }

        // Another mezzanine: nothing of the one before stays.
        private void Load(MezzanineRack rack)
        {
            _past.Clear();
            _clean = rack;
            _selection.Clear();
            _typeId = null;
            _endsFloor = null;
            _railedFace = default;
            _railedCells = null;
            _shape = _sideShape = null;
            Blocks = SideBlocks = Array.Empty<MezzanineBlock>();
            _checkedViews = null;
            CloseCabecera();
            Show(rack);
        }

        // The mezzanine sent is the one of the drawing, with the name it has there.
        private void Written(MezzanineRack sent, string name)
        {
            _clean = sent with { Name = name ?? sent.Name };
            if (ReferenceEquals(_rack, sent)) Show(_clean);
            else if (_rack.Name == sent.Name) Show(_rack with { Name = _clean.Name });
        }

        private void Show(MezzanineRack rack)
        {
            _rack = rack;
            _assembly = null;
            _errors = MezzanineRules.ErrorsOf(rack, Catalog);
            _notices = _errors.Count == 0 ? MezzanineRules.NoticesOf(rack, Catalog) : MezzanineRules.NoticesOf(rack);
            _viewFloor = Math.Min(_viewFloor, rack.FloorCount);
            _viewCell = Math.Min(_viewCell, rack.CellCount - 1);
            if (MezzanineViews.LineOf(rack, _viewLine) < 0) _viewLine = rack.Lines[0].Id;
            if (MezzanineRules.TypeOf(rack, _typeId) == null) _typeId = rack.Types[0].Id;
            KeepSelectionInside();
            Refresh();
            PreviewChanged();
            ViewsChanged();
            OnPropertyChanged(nameof(Rack));
            OnPropertyChanged(nameof(NameText));
            OnPropertyChanged(nameof(Problems));
            OnPropertyChanged(nameof(HasProblems));
            OnPropertyChanged(nameof(ProblemsTitle));
            RaiseDoor();
        }

        // ------------------------------------------------------------------ what is wrong

        /// <summary>The errors and then the notices.</summary>
        public IReadOnlyList<string> Problems => _errors.Concat(_notices).ToList();

        public bool HasProblems => _errors.Count + _notices.Count > 0;

        public string ProblemsTitle
        {
            get
            {
                static string Count(int count, string one, string many) => count == 0 ? null : count == 1 ? "1 " + one : count + " " + many;
                return string.Join(" y ", new[] { Count(_errors.Count, "error", "errores"), Count(_notices.Count, "aviso", "avisos") }.Where(part => part != null));
            }
        }

        // ------------------------------------------------------------------ the tabs

        public MezzanineButtons Tabs { get; }

        public MezzanineTab Tab
        {
            get => _tab;
            set
            {
                if (_tab == value) return;
                _tab = value;
                _shape = _sideShape = null;
                Blocks = SideBlocks = Array.Empty<MezzanineBlock>();
                Tabs.Refresh();
                OnPropertyChanged();
                Refresh();
                RaiseDoor(); // a box that could not be read went with its tab
            }
        }

        /// <summary>The parts of the tab; none in the matrix, which the view draws.</summary>
        public IReadOnlyList<MezzanineBlock> Blocks { get; private set; } = Array.Empty<MezzanineBlock>();

        /// <summary>What goes beside them: what is selected in the matrix, or the list of types of front.</summary>
        public IReadOnlyList<MezzanineBlock> SideBlocks { get; private set; } = Array.Empty<MezzanineBlock>();

        private IEnumerable<MezzanineCell> AllCells => Blocks.Concat(SideBlocks).SelectMany(block => block.Cells);

        /// <summary>The matrix, or the elevation of the type of front, is to be drawn again.</summary>
        internal event Action Drawn;

        private void Refresh()
        {
            Blocks = Refreshed(Blocks, ShapeOf(_tab), ref _shape, () => BlocksOf(_tab), nameof(Blocks));
            SideBlocks = Refreshed(SideBlocks, SideShapeOf(_tab), ref _sideShape, () => SideBlocksOf(_tab), nameof(SideBlocks));
            Drawn?.Invoke();
        }

        private IReadOnlyList<MezzanineBlock> Refreshed(IReadOnlyList<MezzanineBlock> blocks, string shape, ref string shown, Func<IReadOnlyList<MezzanineBlock>> make, string property)
        {
            if (shape == shown)
            {
                foreach (var cell in blocks.SelectMany(block => block.Cells)) cell.Refresh();
                return blocks;
            }

            shown = shape;
            var made = make();
            // What could not be read goes on in the box of the same name: it is corrected, not lost.
            foreach (var old in blocks.SelectMany(block => block.Cells).OfType<MezzanineBox>().Where(box => box.Unread != null))
                made.SelectMany(block => block.Cells).OfType<MezzanineBox>().FirstOrDefault(box => box.Name == old.Name)?.Keep(old.Unread);
            if (property == nameof(Blocks)) Blocks = made;
            else SideBlocks = made;
            OnPropertyChanged(property);
            return made;
        }

        // ------------------------------------------------------------------ the levels of the drawing

        private void TakeSources(IReadOnlyList<MezzanineLevelSet> sources, SessionId? session)
        {
            _sources = sources ?? Array.Empty<MezzanineLevelSet>();
            _sourcesSession = session;
            Refresh();
        }

        // The linked types follow their sources; what changed is said, and it is a change like any other.
        private string Follow()
        {
            var (rack, changed) = MezzanineEditing.FollowSources(_rack, Grid, _sources);
            if (changed.Count == 0) return string.Empty;
            Change(_ => rack);
            return string.Join(", ", changed.Select(name => "«" + name + "»")) + (changed.Count == 1 ? " tomó" : " tomaron") + " los niveles que su origen tiene ahora en el dibujo."
                + (IsEditing ? " Pulsa «Actualizar» para dibujarlos." : string.Empty);
        }

        // ------------------------------------------------------------------ the drawing shown

        /// <summary>The view shown; null when the mezzanine does not have it.</summary>
        internal MezzanineViewKey? PreviewKey
        {
            get
            {
                var key = _viewKind switch
                {
                    MezzanineViewKind.Plan => new MezzanineViewKey(_viewKind, _viewFloor),
                    MezzanineViewKind.Section => new MezzanineViewKey(_viewKind, _viewCell + 1),
                    _ => new MezzanineViewKey(_viewDown && !IsPostsLine(_viewLine) ? MezzanineViewKind.FrontDown : MezzanineViewKind.FrontUp, _viewLine),
                };
                return MezzanineViews.Has(_rack, key) ? key : (MezzanineViewKey?)null;
            }
        }

        /// <summary>The very view AutoCAD would draw; null when there is none, and <see cref="PreviewNote"/> says why.</summary>
        internal MezzanineView BuildPreview() => _errors.Count == 0 && PreviewKey is MezzanineViewKey key ? MezzanineViews.Build(Assembly, key) : null;

        public string PreviewNote => _errors.Count > 0 ? "El dibujo vuelve cuando corrijas los errores." : PreviewKey == null ? "Ahí no hay frentes que dibujar." : string.Empty;

        public bool IsDrawingShown => _isDrawingShown;

        /// <summary>The choices over the drawing.</summary>
        public MezzanineFields PreviewBar { get; private set; }

        /// <summary>The drawing is to be made again.</summary>
        internal event Action PreviewStale;

        private void PreviewChanged()
        {
            var shape = string.Join("|", _rack.FloorCount, _rack.CellCount, _viewKind, IsPostsLine(_viewLine)) + LinesShape;
            if (shape != _previewShape)
            {
                _previewShape = shape;
                PreviewBar = PreviewBarNow();
                OnPropertyChanged(nameof(PreviewBar));
            }
            else foreach (var cell in PreviewBar.Fields) cell.Refresh();

            OnPropertyChanged(nameof(PreviewNote));
            OnPropertyChanged(nameof(IsDrawingShown));
            PreviewStale?.Invoke();
        }

        private bool IsPostsLine(int id) => MezzanineViews.LineOf(_rack, id) is var line && line >= 0 && _rack.Lines[line].Kind == MezzanineLineKind.Posts;

        private MezzanineFields PreviewBarNow()
        {
            MezzanineButton Choice(string group, string text, Func<bool> isChosen, Action choose) => new MezzanineButton(group + ": " + text, text, () =>
            {
                choose();
                PreviewChanged();
                ViewsChanged();
            }, isPressed: isChosen);

            var cells = new List<MezzanineCell>
            {
                new MezzanineButtons(
                    Choice("Dibujo", "Planta", () => _viewKind == MezzanineViewKind.Plan, () => _viewKind = MezzanineViewKind.Plan),
                    Choice("Dibujo", "Corte", () => _viewKind == MezzanineViewKind.Section, () => _viewKind = MezzanineViewKind.Section),
                    Choice("Dibujo", "Frontal de línea", () => _viewKind == MezzanineViewKind.FrontUp, () => _viewKind = MezzanineViewKind.FrontUp)),
            };
            if (_viewKind == MezzanineViewKind.Plan)
                cells.Add(new MezzanineButtons(Enumerable.Range(0, _rack.FloorCount + 1)
                    .Select(floor => Choice("Altura de la planta", floor == 0 ? "Suelo" : "Piso " + floor, () => _viewFloor == floor, () => _viewFloor = floor)).ToArray()));
            else if (_viewKind == MezzanineViewKind.Section)
                cells.Add(MezzanineList.Of("Celda del corte", Enumerable.Range(0, _rack.CellCount).Select(cell => (cell, "Por la celda " + (cell + 1))), () => new[] { _viewCell }, cell =>
                {
                    _viewCell = cell;
                    PreviewChanged();
                    ViewsChanged();
                }));
            else
            {
                cells.Add(MezzanineList.Of("Línea del frontal", _rack.Lines.Select(line => (line.Id, "Línea " + line.Name)), () => new[] { _viewLine }, line =>
                {
                    _viewLine = line;
                    PreviewChanged();
                }));
                if (!IsPostsLine(_viewLine))
                    cells.Add(new MezzanineButtons(Choice("Cara", "Cara de arriba", () => !_viewDown, () => _viewDown = false), Choice("Cara", "Cara de abajo", () => _viewDown, () => _viewDown = true)));
            }

            cells.Add(new MezzanineButtons(new MezzanineButton("Ocultar o mostrar el dibujo", () => _isDrawingShown ? "Ocultar dibujo" : "Mostrar dibujo", () =>
            {
                _isDrawingShown = !_isDrawingShown;
                PreviewChanged();
            })));
            return new MezzanineFields(cells.ToArray());
        }

        // ------------------------------------------------------------------ the views to insert

        /// <summary>The panel of «Insertar vista…».</summary>
        public bool IsViewsOpen
        {
            get => _isViewsOpen;
            set => SetProperty(ref _isViewsOpen, value);
        }

        public IReadOnlyList<MezzanineViewGroup> ViewGroups { get; private set; } = Array.Empty<MezzanineViewGroup>();

        /// <summary>What marks several views at once.</summary>
        public MezzanineButtons ViewMarks => _viewMarks ??= new MezzanineButtons(
            new MezzanineButton("Marcar todos los cortes", "Todos los cortes", () => Mark(Cuts(Enumerable.Range(0, _rack.CellCount)), MezzanineViewKind.Section)),
            new MezzanineButton("Marcar solo los cortes distintos", "Solo los cortes distintos", () =>
            {
                _sameCuts = (_rack, MezzanineViews.CutsOf(_rack));
                Mark(Cuts(_sameCuts.Cells.Select(cells => cells[0])), MezzanineViewKind.Section);
            }),
            new MezzanineButton("Marcar todas las plantas", "Todas las plantas", // I-90 (V03): the plan of every floor, and the one of the ground
                () => Mark(Enumerable.Range(0, _rack.FloorCount + 1).Select(floor => new MezzanineViewKey(MezzanineViewKind.Plan, floor)), MezzanineViewKind.Plan)),
            new MezzanineButton("Marcar todas las frontales", "Todas las frontales", () => Mark(OfLines(MezzanineViewKind.FrontUp, MezzanineViewKind.FrontDown), MezzanineViewKind.FrontUp, MezzanineViewKind.FrontDown)),
            new MezzanineButton("Marcar todas las laterales", "Todas las laterales", () => Mark(OfLines(MezzanineViewKind.Lateral), MezzanineViewKind.Lateral)),
            new MezzanineButton("Quitar todas las marcas", "Ninguna", () => Mark(Enumerable.Empty<MezzanineViewKey>(), Enum.GetValues<MezzanineViewKind>())));

        private static IEnumerable<MezzanineViewKey> Cuts(IEnumerable<int> cells) => cells.Select(cell => new MezzanineViewKey(MezzanineViewKind.Section, cell + 1));

        private IEnumerable<MezzanineViewKey> OfLines(params MezzanineViewKind[] kinds) => _rack.Lines.SelectMany(line => kinds.Select(kind => new MezzanineViewKey(kind, line.Id)));

        // The marks of those kinds are exactly the ones given; the others stay.
        private void Mark(IEnumerable<MezzanineViewKey> views, params MezzanineViewKind[] kinds)
        {
            _checkedViews.RemoveWhere(key => kinds.Contains(key.Kind));
            _checkedViews.UnionWith(views.Where(key => MezzanineViews.Has(_rack, key) && !IsHeldBack(key)));
            _viewsShape = null;
            ViewsChanged();
        }

        internal IReadOnlyList<MezzanineViewKey> ChosenViews => ViewGroups.SelectMany(group => group.Views).Where(view => view.IsChecked).Select(view => view.Key).ToList();

        // With the views inserted the panel closes, and the next time it starts with none.
        private void CloseViews()
        {
            _checkedViews = new HashSet<MezzanineViewKey>();
            _viewsShape = null;
            IsViewsOpen = false;
            ViewsChanged();
        }

        private void ViewsChanged()
        {
            if (_sameCuts.Cells != null && !ReferenceEquals(_sameCuts.Of, _rack))
            {
                _sameCuts = default; // another mezzanine: they are asked again
                _viewsShape = null;
            }

            var shape = string.Join("|", _rack.FloorCount, _viewCell, IsEditing) + DrawnShape + LinesShape + string.Join("|", _rack.Lines.Select(line => line.Cells.Any(cell => cell != null)))
                + string.Concat(Enumerable.Range(1, _rack.CellCount).Select(cell => MezzanineViews.Has(_rack, new MezzanineViewKey(MezzanineViewKind.Section, cell)) ? 'x' : '-'));
            if (shape == _viewsShape && _checkedViews != null) return;
            _viewsShape = shape;
            _checkedViews ??= IsEditing ? new HashSet<MezzanineViewKey>() : MezzanineViews.DefaultKeys(_rack).ToHashSet();
            _checkedViews.RemoveWhere(IsHeldBack); // I-90: «Solo las que faltan»

            MezzanineViewGroup Group(string title, IEnumerable<(MezzanineViewKey Key, string Text)> views) => new MezzanineViewGroup(title,
                views.Where(view => MezzanineViews.Has(_rack, view.Key)).Select(view => new MezzanineViewChoice(view.Key, view.Text, MezzanineViews.CaptionOf(_rack, view.Key), _checkedViews.Contains(view.Key), choice =>
                {
                    if (choice.IsChecked) _checkedViews.Add(choice.Key);
                    else _checkedViews.Remove(choice.Key);
                    RaiseDoor();
                    RaiseViews();
                }, IsDrawn(view.Key), !IsHeldBack(view.Key))).ToList());

            // The cut of the cell shown, and the ones already marked of other cells.
            var cuts = _checkedViews.Where(key => key.Kind == MezzanineViewKind.Section).Append(new MezzanineViewKey(MezzanineViewKind.Section, _viewCell + 1)).Distinct().OrderBy(key => key.Number);
            string CutText(MezzanineViewKey key)
            {
                var same = _sameCuts.Cells?.FirstOrDefault(cells => cells[0] == key.Number - 1);
                return MezzanineViews.CaptionOf(_rack, key) + (same?.Count > 1 ? " (igual en la " + MezzanineRules.CellsText(same.Skip(1).ToList()) + ")" : string.Empty);
            }

            var plans = Enumerable.Range(0, _rack.FloorCount + 1).Select(floor => new MezzanineViewKey(MezzanineViewKind.Plan, floor));
            ViewGroups = new[] { Group("Plantas", plans.Select(key => (key, MezzanineViews.CaptionOf(_rack, key)))), Group("Cortes", cuts.Select(key => (key, CutText(key)))) }
                .Concat(_rack.Lines.Select(line => Group("Línea " + line.Name, MezzanineViews.KindsOf(line.Kind).Select(kind => (new MezzanineViewKey(kind, line.Id), kind switch
                {
                    MezzanineViewKind.FrontUp => line.Kind == MezzanineLineKind.Posts ? "Frontal" : "Frontal, cara de arriba",
                    MezzanineViewKind.FrontDown => "Frontal, cara de abajo",
                    MezzanineViewKind.Lateral => "Lateral",
                    _ => "Planta",
                })))))
                .Where(group => group.Views.Count > 0).ToList();
            _checkedViews.IntersectWith(ViewGroups.SelectMany(group => group.Views).Select(view => view.Key));
            OnPropertyChanged(nameof(ViewGroups));
            RaiseDoor();
            RaiseViews();
        }

        private string LinesShape => string.Concat(_rack.Lines.Select(line => "|" + line.Id + (int)line.Kind + line.Name));
    }
}
