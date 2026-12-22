using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>The tabs of the page, in their order.</summary>
    public enum SteelFramePageTab
    {
        Frame,
        Joints,
        Columns,
        Beam,
        Bases,
        Bom,
    }

    /// <summary>One view to insert, with its mark.</summary>
    public sealed class SteelFrameViewChoice : ObservableObject
    {
        private readonly Action _changed;
        private bool _isChecked;

        internal SteelFrameViewChoice(SteelColumnViewKind kind, bool isChecked, Action changed)
        {
            Kind = kind;
            _isChecked = isChecked;
            _changed = changed;
        }

        public SteelColumnViewKind Kind { get; }

        public string Text => SteelColumnViews.LabelOf(Kind);

        public string Name => "Insertar la vista " + Text.ToLowerInvariant() + " del marco";

        public bool IsChecked
        {
            get => _isChecked;
            set
            {
                if (SetProperty(ref _isChecked, value)) _changed();
            }
        }
    }

    /// <summary>
    /// The frame of the page: one immutable value that <see cref="Change"/> replaces, with the ones before for «Deshacer», which of its two sides are the same, and the views to insert.
    /// What a tab has is made again only when its parts are others (<see cref="ShapeOf"/>); any other change is read again by the same fields, so the one being used stays where it is.
    /// </summary>
    public sealed partial class SteelFramePageViewModel
    {
        /// <summary>How many changes «Deshacer» goes back.</summary>
        internal const int MaxPast = 60;

        private readonly Func<StructuralSectionCatalog> _loadCatalog;
        private readonly List<PastSteelFrame> _past = new List<PastSteelFrame>();
        private StructuralSectionCatalog _catalog;
        private SteelFrame _frame;
        private SteelFrame _clean; // as it was loaded or written; null when what the page has was never written
        private SteelFrameParts _parts;
        private IReadOnlyList<string> _errors = Array.Empty<string>();

        private SteelFramePageTab _tab;
        private string _shape;
        private string _place; // what the cells of the tab are about: another one has other cells, although they are called the same
        private int _loaded; // how many frames the page has had
        private bool _isRight; // the side the tabs show: column A, or column B
        private SameSides _same = SameSides.All;

        private bool _isViewsOpen;

        /// <summary>What the two sides have the same, so a change of one is of both: their columns with how they end, their joints and their bases.</summary>
        private readonly record struct SameSides(bool Columns, bool Joints, bool Bases)
        {
            public static SameSides All { get; } = new SameSides(true, true, true);

            public bool AreAll => Columns && Joints && Bases;

            public SameSides And(SameSides other) => new SameSides(Columns && other.Columns, Joints && other.Joints, Bases && other.Bases);
        }

        /// <summary>What «Deshacer» brings back: the frame and, where another one took its place, which one was opened and how it was written.</summary>
        private sealed record PastSteelFrame(SteelFrame Frame, SameSides Same, bool WasReplaced = false, OpenedSteelFrame Opened = null, SteelFrame Clean = null, bool IsStale = false);

        internal SteelFramePageViewModel(ISteelFramePageHost host, Func<StructuralSectionCatalog> loadCatalog)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _loadCatalog = loadCatalog ?? throw new ArgumentNullException(nameof(loadCatalog));
            MezzanineButton Tab(SteelFramePageTab tab, string text) => new MezzanineButton("Marco, pestaña " + text, () => text + (NoticesOf(tab).Count is var count && count > 0 ? " (" + count + (count == 1 ? " aviso)" : " avisos)") : string.Empty),
                () => this.Tab = tab, isPressed: () => _tab == tab);
            Tabs = new MezzanineButtons(Tab(SteelFramePageTab.Frame, "Marco"), Tab(SteelFramePageTab.Joints, "Uniones"), Tab(SteelFramePageTab.Columns, "Columnas"), Tab(SteelFramePageTab.Beam, "Viga"),
                Tab(SteelFramePageTab.Bases, "Bases"), Tab(SteelFramePageTab.Bom, "BOM"));
            ViewChoices = SteelColumnViews.Kinds.Select(kind => new SteelFrameViewChoice(kind, false, () =>
            {
                RaiseDoor();
                OnPropertyChanged(nameof(InsertText)); // the point is of the first view
            })).ToList();
            ViewsChanged();
        }

        // ------------------------------------------------------------------ the catalog

        /// <summary>Why there is no frame to describe: the catalog of sections could not be read (fail closed).</summary>
        public string CatalogNotice { get; private set; } = string.Empty;

        public bool HasCatalogNotice => CatalogNotice.Length > 0;

        /// <summary>The page has a frame: the catalog was read once.</summary>
        public bool HasFrame => _frame != null;

        /// <summary>The catalog of the page; null while it was never read.</summary>
        internal StructuralSectionCatalog Catalog => _catalog;

        // One that cannot be read leaves the page with the one it had, and says it; with none, there is nothing to describe.
        private void ReadCatalog()
        {
            StructuralSectionCatalogLoad load = null;
            try
            {
                load = StructuralSectionCatalogSource.TryLoad(_loadCatalog);
            }
            finally
            {
                CatalogNotice = load?.Loaded == true ? string.Empty : load?.PageText ?? string.Empty;
                OnPropertyChanged(nameof(CatalogNotice));
                OnPropertyChanged(nameof(HasCatalogNotice));
            }

            if (!load.Loaded || ReferenceEquals(load.Catalog, _catalog)) return;
            _catalog = load.Catalog;
            _shape = null;
            if (_frame == null) Load(SteelFrameEditing.Start(_catalog));
            else Show(_frame);
        }

        /// <summary>What a content is, in one line, for the list of templates; empty when the catalog cannot say it.</summary>
        internal string TextOf(SteelFrameContent content)
        {
            if (_catalog == null) ReadCatalog();
            return _catalog != null && SteelFrameParts.Of(SteelFrameEditing.Start(_catalog) with { Content = content }, _catalog) is { } parts ? SteelFrameBom.DescriptionOf(parts) : string.Empty;
        }

        // ------------------------------------------------------------------ the frame

        /// <summary>Another number is another frame in the page, not a change of the one it had.</summary>
        internal int Loaded => _loaded;

        /// <summary>The frame the page shows.</summary>
        public SteelFrame Frame => _frame;

        /// <summary>Its pieces in their place; null when the catalog does not have one of its sections.</summary>
        internal SteelFrameParts Parts => _parts;

        /// <summary>The frame can be drawn: it has no errors and every box of the tab was read.</summary>
        public bool IsValid => HasFrame && _errors.Count == 0 && AllCells.OfType<SteelBeamMeasure>().All(box => box.Unread == null);

        /// <summary>The name of the frame; in blank, RackCad gives it the next one of the drawing.</summary>
        public string NameText
        {
            get => _frame?.Name ?? string.Empty;
            set
            {
                var name = (value ?? string.Empty).Trim();
                if (HasFrame && name != _frame.Name) Change(frame => frame with { Name = name });
            }
        }

        /// <summary>One change of the user: «Deshacer» brings back what was.</summary>
        internal void Change(Func<SteelFrame, SteelFrame> change)
        {
            if (!HasFrame) return;
            var changed = change(_frame);
            if (Equals(changed, _frame)) return;
            Remember(new PastSteelFrame(_frame, _same));
            Show(changed);
        }

        /// <summary>A change of what the frame is, not of its span, its height or its name.</summary>
        internal void ChangeContent(Func<SteelFrameContent, SteelFrameContent> change) => Change(frame => frame with { Content = change(frame.Content) });

        private void Remember(PastSteelFrame past)
        {
            _past.Add(past);
            if (_past.Count > MaxPast) _past.RemoveAt(0);
        }

        /// <summary>There is something to bring back. While a request waits, its answer is about the frame of the page: another one does not take its place.</summary>
        public bool CanUndo => _past.Count > 0 && (CanLetGo || !_past[_past.Count - 1].WasReplaced);

        public void Undo()
        {
            if (!CanUndo) return;
            var last = _past[_past.Count - 1];
            _past.RemoveAt(_past.Count - 1);
            StartAgain(); // what was remembered was of what is undone
            _same = last.Same;
            if (last.WasReplaced)
            {
                (_opened, _clean, _isFrameStale) = (last.Opened, last.Clean, last.IsStale);
                _loaded++;
                ViewsChanged();
            }

            Show(last.Frame);
        }

        /// <summary>«Marco nuevo»: the frame the page starts with, as a new one; «Deshacer» brings back what the page had.</summary>
        public void Reset()
        {
            if (CanLetGo && HasFrame) Replace(SteelFrameEditing.Start(_catalog));
        }

        /// <summary>A frame of the library, as a new one; the reason when the page has something else to write.</summary>
        internal string OpenNew(SteelFrame frame)
        {
            // Only the catalog: the templates are asked for when the page is shown, and a request that waits would refuse this very frame.
            if (_catalog == null) ReadCatalog();
            if (!HasFrame) return CatalogNotice;
            if (OpenRefusal() is string refusal) return refusal;
            Replace(frame);
            return null;
        }

        private void Replace(SteelFrame frame)
        {
            var had = new PastSteelFrame(_frame, _same, true, _opened, _clean, _isFrameStale);
            (_opened, _isFrameStale) = (null, false);
            Load(frame);
            Remember(had);
            Say(string.Empty, failed: false);
        }

        // Another frame: nothing of the one before stays.
        private void Load(SteelFrame frame)
        {
            _past.Clear();
            _clean = frame;
            _loaded++;
            StartAgain();
            _isRight = false;
            CloseQuestion();
            ViewsChanged();
            Show(frame);
        }

        // What the page keeps of the frame there was is not of another one: what it had before something was taken away, the sizes being written, and which of its sides were the same.
        private void StartAgain()
        {
            _remembered.Clear();
            _customSizes.Clear();
            _same = SameSides.All; // Show says which ones are
        }

        // The frame opened, as the drawing has it now. The changes the page wrote of it are not to undo any more; the frames there were before it are.
        private void LoadAgain(SteelFrame frame)
        {
            var before = _past.Take(_past.FindLastIndex(past => past.WasReplaced) + 1).ToList();
            Load(frame);
            _past.AddRange(before);
            RaiseDoor();
        }

        // What the drawing did to the frames it has is done to the ones «Deshacer» would bring back too: one that was as the drawing had it still is.
        private void SettlePast(Func<SteelFrame, SteelFrame> settle, bool onlyTheOneShown = false, SessionId? session = null)
        {
            // The changes of a frame come before the mark that another one took its place, which says which one it was.
            var of = _opened;
            for (var at = _past.Count - 1; at >= 0; at--)
            {
                var past = _past[at];
                if (past.WasReplaced)
                {
                    if (onlyTheOneShown) return;
                    of = past.Opened;
                }

                if (session != null && of != null && of.Session != session) continue; // of another drawing
                _past[at] = past with { Frame = settle(past.Frame), Clean = past.Clean == null ? null : settle(past.Clean) };
            }
        }

        private void Show(SteelFrame frame)
        {
            _frame = frame;
            _parts = SteelFrameParts.Of(frame, _catalog);
            _errors = SteelFrameRules.ErrorsOf(frame, _catalog);
            _same = _same.And(SameOf(frame.Content));
            if (_asked != null && !SteelFrameTemplates.SameId(_asked.Id, frame.TemplateId)) CloseQuestion(); // the question was about the template it had
            Refresh();
            RefreshTemplates();
            foreach (var name in new[] { nameof(Frame), nameof(HasFrame), nameof(NameText), nameof(Errors), nameof(HasErrors), nameof(ErrorsTitle), nameof(TwoPointsText) }) OnPropertyChanged(name);
        }

        // Two bases that follow their columns are the same when their columns have the same one.
        private SameSides SameOf(SteelFrameContent content)
        {
            var (left, right) = (content.Left, content.Right);
            var isColumn = Equals(left.Column, right.Column) && left.ColumnTemplateId == right.ColumnTemplateId;
            return new SameSides(isColumn && Equals(left.Top, right.Top), Equals(left.Joint, right.Joint), Equals(left.Base, right.Base) && (left.Base != null || isColumn || Equals(BaseOf(left), BaseOf(right))));
        }

        // ------------------------------------------------------------------ what is wrong

        public IReadOnlyList<string> Errors => _errors;

        public bool HasErrors => _errors.Count > 0;

        public string ErrorsTitle => _errors.Count == 1 ? "1 error: el marco no se puede dibujar así" : _errors.Count + " errores: el marco no se puede dibujar así";

        /// <summary>What is worth a look of what a tab describes; none while the frame has errors.</summary>
        internal IReadOnlyList<string> NoticesOf(SteelFramePageTab tab)
        {
            if (_parts == null || HasErrors) return Array.Empty<string>();
            return tab switch
            {
                SteelFramePageTab.Frame => SteelFrameRules.FrameNoticesOf(_parts),
                SteelFramePageTab.Joints => SteelFrameRules.BothOf(_parts, "Unión", side => SteelFrameRules.JointNoticesOf(_parts, side)),
                SteelFramePageTab.Columns => SteelFrameRules.BothOf(_parts, "Columna", SteelFrameRules.ColumnNoticesOf),
                SteelFramePageTab.Beam => SteelFrameRules.BeamNoticesOf(_parts),
                SteelFramePageTab.Bases => SteelFrameRules.BothOf(_parts, "Base", SteelFrameRules.BaseNoticesOf),
                _ => Array.Empty<string>(),
            };
        }

        /// <summary>The notices of the tab shown, or that it has none.</summary>
        public IReadOnlyList<string> Notices { get; private set; } = Array.Empty<string>();

        public bool HasNotices => Notices.Count > 0;

        /// <summary>That what the tab describes fits; empty with notices, with errors, and in a tab with nothing to say.</summary>
        public string NoNoticesText => HasNotices || _parts == null || HasErrors ? string.Empty : _tab switch
        {
            SteelFramePageTab.Joints => "Sin avisos: los barrenos de la viga y de la columna coinciden, y entra la tuerca.",
            SteelFramePageTab.Beam => "Sin avisos: con " + Near(_parts.SpanOfFaces) + " de claro, la regla de claro entre 24 da " + Near(_parts.SpanOfFaces / 24) + " y la viga tiene " + Near(_parts.Beam.Section.Height) + ".",
            SteelFramePageTab.Bases => "Sin avisos: caben las rondanas y nada choca.",
            _ => string.Empty,
        };

        /// <summary>What the tab draws.</summary>
        internal IReadOnlyList<SteelBeamPicture> BuildPictures() => SteelFramePictures.Of(_parts, _tab, _isRight);

        // ------------------------------------------------------------------ the tabs

        public MezzanineButtons Tabs { get; }

        public SteelFramePageTab Tab
        {
            get => _tab;
            set
            {
                if (_tab == value) return;
                _tab = value;
                OnPropertyChanged();
                Refresh();
                RaiseDoor(); // a box that could not be read went with its tab
            }
        }

        /// <summary>The parts of the tab.</summary>
        public IReadOnlyList<MezzanineBlock> Blocks { get; private set; } = Array.Empty<MezzanineBlock>();

        private string PlaceOf() => _loaded + "/" + _tab + "/" + _tab switch
        {
            SteelFramePageTab.Joints => _isRight + "/" + Side.Joint.Kind,
            SteelFramePageTab.Bases => _isRight.ToString(),
            _ => string.Empty,
        };

        private IEnumerable<MezzanineCell> AllCells => Blocks.SelectMany(block => block.Cells);

        /// <summary>What the tab draws is to be drawn again.</summary>
        internal event Action Drawn;

        private void Refresh()
        {
            Tabs.Refresh();
            Notices = NoticesOf(_tab);
            OnPropertyChanged(nameof(Notices));
            OnPropertyChanged(nameof(HasNotices));
            OnPropertyChanged(nameof(NoNoticesText));
            if (HasFrame)
            {
                var place = PlaceOf();
                if (place != _place)
                {
                    (_place, _shape) = (place, null);
                    Blocks = Array.Empty<MezzanineBlock>(); // what could not be read was about the other place
                }

                var made = BlocksOf();
                var shape = ShapeOf(made);
                if (shape == _shape) foreach (var cell in AllCells) cell.Refresh();
                else
                {
                    _shape = shape;
                    // What could not be read goes on in the box of the same name: it is corrected, not lost.
                    foreach (var old in AllCells.OfType<SteelBeamMeasure>().Where(box => box.Unread != null).ToList())
                        made.SelectMany(block => block.Cells).OfType<SteelBeamMeasure>().FirstOrDefault(box => box.Name == old.Name)?.Keep(old.Unread);
                    Blocks = made;
                    OnPropertyChanged(nameof(Blocks));
                }
            }

            Drawn?.Invoke();
        }

        // ------------------------------------------------------------------ the views to insert

        /// <summary>The panel of «Insertar vista…».</summary>
        public bool IsViewsOpen
        {
            get => _isViewsOpen;
            set => SetProperty(ref _isViewsOpen, value);
        }

        public IReadOnlyList<SteelFrameViewChoice> ViewChoices { get; }

        internal IReadOnlyList<SteelColumnViewKind> ChosenViews => ViewChoices.Where(choice => choice.IsChecked).Select(choice => choice.Kind).ToList();

        private bool _isByTwoPoints;

        /// <summary>A new frame goes from a point to another one, and its span comes out of them; if not, from one point with the span of the page.</summary>
        public bool IsByTwoPoints
        {
            get => _isByTwoPoints;
            set
            {
                if (!SetProperty(ref _isByTwoPoints, value)) return;
                OnPropertyChanged(nameof(IsByOnePoint));
                OnPropertyChanged(nameof(InsertText));
            }
        }

        public bool IsByOnePoint
        {
            get => !_isByTwoPoints;
            set => IsByTwoPoints = !value;
        }

        /// <summary>The frame of the drawing has its span: its new views only ask for their place.</summary>
        public bool AsksHow => !IsEditing;

        /// <summary>«Dos puntos: los centros de las columnas; el claro sale de ellos».</summary>
        public string TwoPointsText => "Dos puntos: " + (_frame?.SpanMode == SteelFrameSpanMode.Faces ? "las caras de adentro de las columnas" : "los centros de las columnas") + "; el claro sale de ellos";

        // A new frame starts with its three views; one of the drawing has its own, and what is marked is added.
        private void ViewsChanged()
        {
            foreach (var choice in ViewChoices) choice.IsChecked = !IsEditing;
            OnPropertyChanged(nameof(AsksHow));
            OnPropertyChanged(nameof(InsertText));
        }

        /// <summary>What AutoCAD asks for when it inserts.</summary>
        public string InsertText => (!IsEditing && IsByTwoPoints ? "AutoCAD pide los dos puntos; la columna A queda a la izquierda."
            : "AutoCAD pide un punto: el centro de la columna A" + (ChosenViews.All(view => view == SteelColumnViewKind.Planta) ? "." : ", abajo de su placa base.")) + (ChosenViews.Count > 1 ? " Las vistas quedan una junto a otra." : string.Empty);

        // With the views inserted the panel closes, and the next time it starts with none.
        private void CloseViews()
        {
            ViewsChanged();
            IsViewsOpen = false;
        }
    }
}
