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

        /// <summary>The fields of the column, or of the one of the left, when it follows no template.</summary>
        ColumnA,

        /// <summary>The ones of the column of the right, when it is another one.</summary>
        ColumnB,

        Beam,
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
        private bool _isSame = true; // both columns are the same, and a change of one is of both

        private bool _isViewsOpen;

        /// <summary>What «Deshacer» brings back: the frame and, where another one took its place, which one was opened and how it was written.</summary>
        private sealed record PastSteelFrame(SteelFrame Frame, bool WasSame, bool WasReplaced = false, OpenedSteelFrame Opened = null, SteelFrame Clean = null, bool IsStale = false);

        internal SteelFramePageViewModel(ISteelFramePageHost host, Func<StructuralSectionCatalog> loadCatalog)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _loadCatalog = loadCatalog ?? throw new ArgumentNullException(nameof(loadCatalog));
            RefreshTabs();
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
        public bool IsValid => HasFrame && _errors.Count == 0 && !HasUnreadPiece && AllCells.OfType<SteelBeamMeasure>().All(box => box.Unread == null);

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
            Remember(new PastSteelFrame(_frame, _isSame));
            _done = null;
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
            (_isSame, _done) = (last.WasSame, null);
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
            if (!CanLetGo || !HasFrame) return;
            Replace(SteelFrameEditing.Start(_catalog));
            Tab = SteelFramePageTab.Frame; // a new one starts with its pieces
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
            var had = new PastSteelFrame(_frame, _isSame, true, _opened, _clean, _isFrameStale);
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
            (_isSame, _isRight, _done, _open, _naming) = (true, false, null, null, null); // Show says whether they are the same
            CloseQuestion();
            ViewsChanged();
            Show(frame);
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
        private void SettlePast(Func<SteelFrame, SteelFrame> settle, bool onlyTheOneShown = false, SessionId? session = null, bool isOnlyOfPage = false)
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
                _past[at] = past with { Frame = settle(past.Frame), Clean = past.Clean == null || (isOnlyOfPage && past.Opened != null) ? past.Clean : settle(past.Clean) }; // the drawing does not have what is only of the page
            }
        }

        private void Show(SteelFrame frame)
        {
            if (_frame == null || !_frame.Content.Equals(frame.Content)) ForgetFix(); // the proposals were for the pieces it had
            _frame = frame;
            _parts = SteelFrameParts.Of(frame, _catalog);
            _errors = SteelFrameRules.ErrorsOf(frame, _catalog);
            _check = _parts == null || HasErrors ? null : new SteelFrameCheck(_parts);
            _isSame &= Equals(frame.Content.Left, frame.Content.Right);
            if (_asked != null && !SteelFrameTemplates.SameId(_asked.Id, frame.TemplateId)) CloseQuestion(); // the question was about the template it had
            Refresh();
            RefreshTemplates();
            foreach (var name in new[] { nameof(Frame), nameof(HasFrame), nameof(NameText), nameof(Errors), nameof(HasErrors), nameof(ErrorsTitle), nameof(TwoPointsText), nameof(OpenJointsText) }) OnPropertyChanged(name);
        }

        // ------------------------------------------------------------------ what is wrong

        public IReadOnlyList<string> Errors => _errors;

        public bool HasErrors => _errors.Count > 0;

        public string ErrorsTitle => _errors.Count == 1 ? "1 error: el marco no se puede dibujar así" : _errors.Count + " errores: el marco no se puede dibujar así";

        /// <summary>What is worth a look of what a tab describes; none while the frame has errors.</summary>
        internal IReadOnlyList<string> NoticesOf(SteelFramePageTab tab)
        {
            if (_check == null) return Array.Empty<string>();
            return tab switch
            {
                SteelFramePageTab.Frame => SteelFrameRules.FrameNoticesOf(_check).Concat(SteelFrameRules.BothOf("Columna", "Columnas", isRight => SteelFrameRules.ColumnNoticesOf(_parts, _parts.SideAt(isRight))))
                    .Concat(SteelFrameRules.BeamNoticesOf(_parts).Select(notice => "Viga: " + Lower(notice))).ToArray(),
                // The ones of a proposal are of what it would leave.
                SteelFramePageTab.Joints => SteelFrameRules.JointNoticesOf(JointShown.Fits ? JointShown : AfterNow?.At(IsRightShown) ?? JointShown),
                _ => Array.Empty<string>(),
            };
        }

        /// <summary>That the frame can be inserted although a joint does not agree (D-86); empty when they do.</summary>
        public string OpenJointsText => _check is not { Fits: false } ? string.Empty
            : (_check.OpenCount == 1 && !_check.AreEqual ? "Hay una unión sin arreglar" : "Hay dos uniones sin arreglar") + ": se puede insertar, y se dibuja lo que traen hoy las piezas.";

        /// <summary>The notices of the tab shown, or that it has none.</summary>
        public IReadOnlyList<string> Notices { get; private set; } = Array.Empty<string>();

        public bool HasNotices => Notices.Count > 0;

        /// <summary>That what the tab describes fits; empty with notices, with errors, and in a tab with nothing to say.</summary>
        public string NoNoticesText => HasNotices || _check == null || _tab != SteelFramePageTab.Joints || PieceShown != null || (!JointShown.Fits && AfterNow == null) ? string.Empty
            : JointShown.Fits ? "Sin avisos: entra la tuerca y nada choca." : "Con la propuesta no queda ningún aviso: entra la tuerca y nada choca.";

        /// <summary>What the tab draws.</summary>
        internal IReadOnlyList<SteelBeamPicture> BuildPictures() => PieceShown != null || _tab == SteelFramePageTab.Bom ? Array.Empty<SteelBeamPicture>()
            : _tab == SteelFramePageTab.Frame ? SteelFramePictures.Whole(_parts)
            : _check == null ? Array.Empty<SteelBeamPicture>()
            : JointShown.Fits || AfterNow is not { } after ? SteelFramePictures.Joint(JointShown)
            : SteelFramePictures.BeforeAndAfter(JointShown, after.At(IsRightShown));

        // ------------------------------------------------------------------ the tabs

        /// <summary>The tabs of the page; the ones of a piece are there while it follows no template.</summary>
        public MezzanineButtons Tabs { get; private set; }

        private string _tabsShape;

        private void RefreshTabs()
        {
            var tabs = new List<(SteelFramePageTab Tab, string Text)> { (SteelFramePageTab.Frame, "Marco"), (SteelFramePageTab.Joints, "Uniones") };
            if (HasFrame)
            {
                if (Content.Left.ColumnTemplateId == null) tabs.Add((SteelFramePageTab.ColumnA, _isSame ? "Columna" : "Columna A"));
                if (!_isSame && Content.Right.ColumnTemplateId == null) tabs.Add((SteelFramePageTab.ColumnB, "Columna B"));
                if (Content.BeamTemplateId == null) tabs.Add((SteelFramePageTab.Beam, "Viga"));
            }

            tabs.Add((SteelFramePageTab.Bom, "BOM"));
            if (tabs.All(one => one.Tab != _tab))
            {
                _tab = SteelFramePageTab.Frame; // the piece follows a template now: its fields are not of the page
                OnPropertyChanged(nameof(Tab));
            }

            var shape = string.Join("|", tabs.Select(one => one.Text));
            if (shape == _tabsShape)
            {
                Tabs.Refresh();
                return;
            }

            _tabsShape = shape;
            Tabs = new MezzanineButtons(tabs.Select(one => new MezzanineButton("Marco, pestaña " + one.Text, () => one.Text + BadgeOf(one.Tab), () => Tab = one.Tab, isPressed: () => _tab == one.Tab)).ToArray());
            OnPropertyChanged(nameof(Tabs));
        }

        // «Uniones (2 por arreglar)», «Marco (1 aviso)».
        private string BadgeOf(SteelFramePageTab tab)
        {
            if (_check == null || tab is not (SteelFramePageTab.Frame or SteelFramePageTab.Joints)) return string.Empty;
            if (tab == SteelFramePageTab.Joints && !_check.Fits) return " (" + _check.Open.Count + " por arreglar)";
            var count = tab == SteelFramePageTab.Frame ? NoticesOf(tab).Count : new[] { _check.Left, _check.Right }.SelectMany(SteelFrameRules.JointNoticesOf).Distinct().Count();
            return count > 0 ? " (" + count + (count == 1 ? " aviso)" : " avisos)") : tab == SteelFramePageTab.Joints ? " ✓" : string.Empty;
        }

        public SteelFramePageTab Tab
        {
            get => _tab;
            set
            {
                if (_tab == value && _open == null) return;
                (_tab, _open, _done, _naming) = (value, null, null, null);
                ForgetFix();
                OnPropertyChanged();
                Refresh();
                RaiseDoor(); // a box that could not be read went with its tab
            }
        }

        /// <summary>The parts of the tab.</summary>
        public IReadOnlyList<MezzanineBlock> Blocks { get; private set; } = Array.Empty<MezzanineBlock>();

        /// <summary>The parts over the pictures.</summary>
        public IReadOnlyList<MezzanineBlock> SideBlocks { get; private set; } = Array.Empty<MezzanineBlock>();

        private string PlaceOf() => _loaded + "/" + _tab + "/" + _open + "/" + (_tab == SteelFramePageTab.Joints && _isRight);

        private IEnumerable<MezzanineCell> AllCells => Blocks.Concat(SideBlocks).SelectMany(block => block.Cells);

        /// <summary>What the tab draws is to be drawn again.</summary>
        internal event Action Drawn;

        private void Refresh()
        {
            RefreshTabs();
            ShowPiece();
            Notices = PieceShown == null ? NoticesOf(_tab) : Array.Empty<string>();
            foreach (var name in new[] { nameof(Notices), nameof(HasNotices), nameof(NoNoticesText), nameof(IsProposing) }) OnPropertyChanged(name);
            if (HasFrame)
            {
                var place = PlaceOf();
                if (place != _place)
                {
                    (_place, _shape) = (place, null);
                    (Blocks, SideBlocks) = (Array.Empty<MezzanineBlock>(), Array.Empty<MezzanineBlock>()); // what could not be read was about the other place
                }

                var made = PieceShown == null ? BlocksOf() : Array.Empty<MezzanineBlock>();
                var side = PieceShown == null ? SideBlocksOf() : Array.Empty<MezzanineBlock>();
                foreach (var cell in made.SelectMany(block => block.Cells))
                    if (cell is SteelBeamMeasure box) box.WasRead = RaiseDoor;
                    else if (cell is SteelFrameNameBox name) name.Written = Refresh;
                var shape = ShapeOf(made) + "//" + ShapeOf(side);
                if (shape == _shape) foreach (var cell in AllCells) cell.Refresh();
                else
                {
                    _shape = shape;
                    // What could not be read goes on in the box of the same name: it is corrected, not lost.
                    foreach (var old in AllCells.OfType<SteelBeamMeasure>().Where(box => box.Unread != null).ToList())
                        made.SelectMany(block => block.Cells).OfType<SteelBeamMeasure>().FirstOrDefault(box => box.Name == old.Name)?.Keep(old.Unread);
                    (Blocks, SideBlocks) = (made, side);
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
