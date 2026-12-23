using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>The tabs of the page, in their order.</summary>
    public enum SteelColumnPageTab
    {
        Column,
        Base,
        Gussets,
        Top,
        Arrivals,
        Stiffeners,
        Holes,
        Bom,
    }

    /// <summary>One view to insert, with its mark.</summary>
    public sealed class SteelColumnViewChoice : ObservableObject
    {
        private readonly Action _changed;
        private bool _isChecked;

        internal SteelColumnViewChoice(SteelColumnViewKind kind, bool isChecked, Action changed)
        {
            Kind = kind;
            _isChecked = isChecked;
            _changed = changed;
        }

        public SteelColumnViewKind Kind { get; }

        public string Text => SteelColumnViews.LabelOf(Kind);

        public string Name => "Insertar la vista " + Text.ToLowerInvariant() + " de la columna";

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
    /// The column of the page: one immutable value that <see cref="Change"/> replaces, with the ones before for «Deshacer», its section and the views to insert. What a tab has is made
    /// again only when its parts are others (<see cref="ShapeOf"/>); any other change is read again by the same fields, so the one being used stays where it is.
    /// </summary>
    public sealed partial class SteelColumnPageViewModel
    {
        /// <summary>How many changes «Deshacer» goes back.</summary>
        internal const int MaxPast = 60;

        private readonly Func<StructuralSectionCatalog> _loadCatalog;
        private readonly List<PastSteelColumn> _past = new List<PastSteelColumn>();
        private StructuralSectionCatalog _catalog;
        private SteelColumn _column;
        private SteelColumn _clean; // as it was loaded or written; null when what the page has was never written
        private SteelColumnParts _parts;
        private IReadOnlyList<string> _errors = Array.Empty<string>();

        private SteelColumnPageTab _tab;
        private string _shape;
        private string _place; // what the cells of the tab are about: another one has other cells, although they are called the same
        private int _loaded; // how many columns the page has had
        private int _gusset;
        private int _arrival;
        private int _stiffener;
        private int _group;

        private bool _isViewsOpen;

        /// <summary>What «Deshacer» brings back: the column and, where another one took its place, which one was opened and how it was written.</summary>
        private sealed record PastSteelColumn(SteelColumn Column, bool WasReplaced = false, OpenedSteelColumn Opened = null, SteelColumn Clean = null, bool IsStale = false);

        internal SteelColumnPageViewModel(ISteelColumnPageHost host, Func<StructuralSectionCatalog> loadCatalog, Action<SteelColumnContent> owner = null)
        {
            _owner = owner;
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _loadCatalog = loadCatalog ?? throw new ArgumentNullException(nameof(loadCatalog));
            MezzanineButton Tab(SteelColumnPageTab tab, string text) => new MezzanineButton("Columna, pestaña " + text, () => text + (NoticesOf(tab).Count is var count && count > 0 ? " (" + count + (count == 1 ? " aviso)" : " avisos)") : string.Empty),
                () => this.Tab = tab, isPressed: () => _tab == tab);
            var tabs = new List<MezzanineButton>
            {
                Tab(SteelColumnPageTab.Column, "Columna"), Tab(SteelColumnPageTab.Base, "Placa base"), Tab(SteelColumnPageTab.Gussets, "Cartabones"), Tab(SteelColumnPageTab.Top, "Punta"),
                Tab(SteelColumnPageTab.Arrivals, "Vigas que recibe"), Tab(SteelColumnPageTab.Stiffeners, "Atiesadores"), Tab(SteelColumnPageTab.Holes, "Troqueles"),
            };
            if (!IsPiece) tabs.Add(Tab(SteelColumnPageTab.Bom, "BOM")); // the one of the frame has it
            Tabs = new MezzanineButtons(tabs.ToArray());
            ViewChoices = SteelColumnViews.Kinds.Select(kind => new SteelColumnViewChoice(kind, false, RaiseDoor)).ToList();
            ViewsChanged();
        }

        // ------------------------------------------------------------------ the catalog

        /// <summary>Why there is no column to describe: the catalog of sections could not be read (fail closed).</summary>
        public string CatalogNotice { get; private set; } = string.Empty;

        public bool HasCatalogNotice => CatalogNotice.Length > 0;

        /// <summary>The page has a column: the catalog was read once.</summary>
        public bool HasColumn => _column != null;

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
            FindSections();
            if (_column == null) Load(SteelColumnEditing.Start(_catalog));
            else Show(_column);
        }

        /// <summary>What a content is, in one line, for the list of templates; empty when the catalog cannot say it.</summary>
        internal string TextOf(SteelColumnContent content)
        {
            if (_catalog == null) ReadCatalog();
            return _catalog != null && SteelColumnParts.Of(new SteelColumn { Height = SteelColumnEditing.StartHeight, Content = content }, _catalog) is { } parts ? SteelColumnBom.DescriptionOf(parts) : string.Empty;
        }

        // ------------------------------------------------------------------ the column

        /// <summary>Another number is another column in the page, not a change of the one it had.</summary>
        internal int Loaded => _loaded;

        /// <summary>The column the page shows.</summary>
        public SteelColumn Column => _column;

        /// <summary>Its pieces in their place; null when the catalog does not have its section.</summary>
        internal SteelColumnParts Parts => _parts;

        /// <summary>The column can be drawn: it has no errors and every box of the tab was read.</summary>
        public bool IsValid => HasColumn && _errors.Count == 0 && AllCells.OfType<SteelBeamMeasure>().All(box => box.Unread == null);

        /// <summary>The name of the column; in blank, RackCad gives it the next one of the drawing.</summary>
        public string NameText
        {
            get => _column?.Name ?? string.Empty;
            set
            {
                var name = (value ?? string.Empty).Trim();
                if (HasColumn && name != _column.Name) Change(column => column with { Name = name });
            }
        }

        /// <summary>One change of the user: «Deshacer» brings back what was.</summary>
        internal void Change(Func<SteelColumn, SteelColumn> change)
        {
            if (!HasColumn) return;
            var changed = change(_column);
            if (Equals(changed, _column)) return;
            if (IsPiece)
            {
                Tell(changed.Content);
                return;
            }

            Remember(new PastSteelColumn(_column));
            Show(changed);
        }

        /// <summary>A change of what the column is, not of its height or its name.</summary>
        internal void ChangeContent(Func<SteelColumnContent, SteelColumnContent> change) => Change(column => column with { Content = change(column.Content) });

        private void Remember(PastSteelColumn past)
        {
            _past.Add(past);
            if (_past.Count > MaxPast) _past.RemoveAt(0);
        }

        /// <summary>There is something to bring back. While a request waits, its answer is about the column of the page: another one does not take its place.</summary>
        public bool CanUndo => _past.Count > 0 && (CanLetGo || !_past[_past.Count - 1].WasReplaced);

        public void Undo()
        {
            if (!CanUndo) return;
            var last = _past[_past.Count - 1];
            _past.RemoveAt(_past.Count - 1);
            Forget(butGroutFor: last.WasReplaced ? null : SectionNow); // it was of what is undone
            _customSizes.Clear();
            if (last.WasReplaced)
            {
                (_opened, _clean, _isColumnStale) = (last.Opened, last.Clean, last.IsStale);
                _loaded++;
                ViewsChanged();
            }

            Show(last.Column);
        }

        /// <summary>«Columna nueva»: the column the page starts with, as a new one; «Deshacer» brings back what the page had.</summary>
        public void Reset()
        {
            if (CanLetGo && HasColumn) Replace(SteelColumnEditing.Start(_catalog));
        }

        /// <summary>A column of the library, as a new one; the reason when the page has something else to write.</summary>
        internal string OpenNew(SteelColumn column)
        {
            // Only the catalog: the templates are asked for when the page is shown, and a request that waits would refuse this very column.
            if (_catalog == null) ReadCatalog();
            if (!HasColumn) return CatalogNotice;
            if (OpenRefusal() is string refusal) return refusal;
            Replace(column);
            return null;
        }

        private void Replace(SteelColumn column)
        {
            var had = new PastSteelColumn(_column, true, _opened, _clean, _isColumnStale);
            (_opened, _isColumnStale) = (null, false);
            Load(column);
            Remember(had);
            Say(string.Empty, failed: false);
        }

        // Another column: nothing of the one before stays.
        private void Load(SteelColumn column)
        {
            _past.Clear();
            _clean = column;
            _loaded++;
            _remembered.Clear();
            _customSizes.Clear();
            (_gusset, _arrival, _stiffener, _group) = (0, 0, 0, 0);
            CloseQuestion();
            ViewsChanged();
            Show(column);
            ShowSection(); // also when it is the one of the column before: the search may not have it
        }

        // The column opened, as the drawing has it now. The changes the page wrote of it are not to undo any more; the columns there were before it are.
        private void LoadAgain(SteelColumn column)
        {
            var before = _past.Take(_past.FindLastIndex(past => past.WasReplaced) + 1).ToList();
            Load(column);
            _past.AddRange(before);
            RaiseDoor();
        }

        // What the drawing did to the columns it has is done to the ones «Deshacer» would bring back too: one that was as the drawing had it still is.
        private void SettlePast(Func<SteelColumn, SteelColumn> settle, bool onlyTheOneShown = false, SessionId? session = null)
        {
            // The changes of a column come before the mark that another one took its place, which says which one it was.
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
                _past[at] = past with { Column = settle(past.Column), Clean = past.Clean == null ? null : settle(past.Clean) };
            }
        }

        private void Show(SteelColumn column)
        {
            var isOther = _column?.Content.SectionId != column.Content.SectionId;
            if (_column != null && (_column.Content.SectionId, _column.Content.Rotation, _column.Content.Mirrored) != (column.Content.SectionId, column.Content.Rotation, column.Content.Mirrored)) Forget(butGroutFor: SteelColumnSection.Of(column.Content, _catalog)); // it was for the other section, or for how it stood
            _column = column;
            _parts = SteelColumnParts.Of(column, _catalog);
            _errors = SteelColumnRules.ErrorsOf(column, _catalog);
            _gusset = Math.Max(0, Math.Min(_gusset, column.Content.Gussets.Count - 1));
            _arrival = Math.Max(0, Math.Min(_arrival, column.Content.Arrivals.Count - 1));
            _stiffener = Math.Max(0, Math.Min(_stiffener, column.Content.Stiffeners.Count - 1));
            _group = Math.Max(0, Math.Min(_group, column.Content.HoleGroups.Count - 1));
            if (_asked != null && !SteelColumnTemplates.SameId(_asked.Id, column.TemplateId)) CloseQuestion(); // the question was about the template it had
            Refresh();
            if (isOther && Section == null) ShowSection(); // a template or «Deshacer» brought it: the list is of another family, or of another search
            RefreshTemplates();
            foreach (var name in new[] { nameof(Column), nameof(HasColumn), nameof(NameText), nameof(Errors), nameof(HasErrors), nameof(ErrorsTitle), nameof(SectionText) }) OnPropertyChanged(name);
        }

        // ------------------------------------------------------------------ what is wrong

        public IReadOnlyList<string> Errors => _errors;

        public bool HasErrors => _errors.Count > 0;

        public string ErrorsTitle => _errors.Count == 1 ? "1 error: la columna no se puede dibujar así" : _errors.Count + " errores: la columna no se puede dibujar así";

        /// <summary>What is worth a look of what a tab describes; none while the column has errors.</summary>
        internal IReadOnlyList<string> NoticesOf(SteelColumnPageTab tab)
        {
            if (_parts == null || HasErrors) return Array.Empty<string>();
            var content = _column.Content;
            IEnumerable<string> Of(int count, string what, Func<SteelColumnParts, int, IReadOnlyList<string>> notices) =>
                Enumerable.Range(0, count).SelectMany(at => notices(_parts, at).Select(notice => (count > 1 ? what + " " + (at + 1) + ": " : string.Empty) + notice));
            return (tab switch
            {
                SteelColumnPageTab.Base => SteelColumnRules.BaseNoticesOf(_parts).Select(notice => notice.Text),
                SteelColumnPageTab.Gussets => Of(content.Gussets.Count, "Grupo", SteelColumnRules.GussetNoticesOf),
                SteelColumnPageTab.Top => SteelColumnRules.CapNoticesOf(_parts).Select(notice => notice.Text),
                SteelColumnPageTab.Arrivals => Of(content.Arrivals.Count, "Viga", SteelColumnRules.ArrivalNoticesOf),
                SteelColumnPageTab.Stiffeners => Of(content.Stiffeners.Count, "Grupo", SteelColumnRules.StiffenerNoticesOf),
                SteelColumnPageTab.Holes => Of(content.HoleGroups.Count, "Grupo", SteelColumnRules.GroupNoticesOf),
                _ => Array.Empty<string>(),
            }).Select(notice => char.ToUpperInvariant(notice[0]) + notice.Substring(1)).ToList();
        }

        /// <summary>The notices of the tab shown, or that it has none.</summary>
        public IReadOnlyList<string> Notices { get; private set; } = Array.Empty<string>();

        public bool HasNotices => Notices.Count > 0;

        /// <summary>That what the tab describes fits; empty with notices, with errors, and in a tab with nothing to say.</summary>
        public string NoNoticesText => HasNotices || _parts == null || HasErrors ? string.Empty : _tab switch
        {
            SteelColumnPageTab.Base when _column.Content.Base != null => "Sin avisos: caben las rondanas y nada choca.",
            SteelColumnPageTab.Gussets when _parts.Gussets.Count > 0 => _column.Content.Gussets[_gusset].IsAtTop ? "Sin avisos: caben en la tapa y no estorban a sus barrenos." : "Sin avisos: caben en la placa y no estorban a las anclas.",
            SteelColumnPageTab.Top when _parts.CapHoles.Count > 0 => "Sin avisos: caben los barrenos y entra la tuerca.",
            SteelColumnPageTab.Arrivals when _parts.Arrivals.Count > 0 => "Sin avisos: cabe, entra la tuerca y no choca con nada de la columna.",
            SteelColumnPageTab.Stiffeners when _parts.Stiffeners.Count > 0 => "Sin avisos.",
            SteelColumnPageTab.Holes when _parts.GroupHoles.Count > 0 => "Sin avisos: caben y no estorban.",
            _ => string.Empty,
        };

        /// <summary>What the tab draws.</summary>
        internal IReadOnlyList<SteelBeamPicture> BuildPictures() =>
            SteelColumnPictures.Of(_parts, _tab, _tab switch { SteelColumnPageTab.Gussets => _gusset, SteelColumnPageTab.Arrivals => _arrival, SteelColumnPageTab.Stiffeners => _stiffener, _ => _group });

        // ------------------------------------------------------------------ the tabs

        public MezzanineButtons Tabs { get; }

        public SteelColumnPageTab Tab
        {
            get => _tab;
            set
            {
                if (_tab == value) return;
                _tab = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsColumnTab));
                Refresh();
                RaiseDoor(); // a box that could not be read went with its tab
            }
        }

        public bool IsColumnTab => _tab == SteelColumnPageTab.Column;

        /// <summary>The parts of the tab.</summary>
        public IReadOnlyList<MezzanineBlock> Blocks { get; private set; } = Array.Empty<MezzanineBlock>();

        private string PlaceOf() => _loaded + "/" + _tab + "/" + _tab switch
        {
            SteelColumnPageTab.Gussets => _gusset + " de " + _column.Content.Gussets.Count,
            SteelColumnPageTab.Arrivals => _arrival + " de " + _column.Content.Arrivals.Count,
            SteelColumnPageTab.Stiffeners => _stiffener + " de " + _column.Content.Stiffeners.Count,
            SteelColumnPageTab.Holes => _group + " de " + _column.Content.HoleGroups.Count,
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
            if (HasColumn)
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

        // ------------------------------------------------------------------ the section

        private string _sectionFilter = string.Empty;
        private StructuralSectionFamily? _sectionFamily = StructuralSectionFamily.W;
        private IReadOnlyList<StructuralSectionChoice> _sections = Array.Empty<StructuralSectionChoice>();

        /// <summary>The families of the filter, as «Perfil estructural» names them.</summary>
        public IReadOnlyList<MezzanineOption> SectionFamilies { get; } = StructuralSectionSearch.Families.Select(family => new MezzanineOption(family, () => family switch
        {
            StructuralSectionFamily.W => "IPR (W)",
            StructuralSectionFamily.Channel => "Canal (C)",
            StructuralSectionFamily.Angle => "Ángulo (L)",
            StructuralSectionFamily.HssRectangular => "HSS",
            _ => StructuralSectionSearch.Label(family),
        })).Prepend(new MezzanineOption("todas", () => "Todos")).ToList();

        public MezzanineOption SectionFamily
        {
            get => SectionFamilies.First(option => _sectionFamily == null ? option.Value is string : Equals(option.Value, _sectionFamily));
            set
            {
                if (value == null) return;
                _sectionFamily = value.Value as StructuralSectionFamily?;
                FindSections();
                OnPropertyChanged();
            }
        }

        public string SectionFilter
        {
            get => _sectionFilter;
            set
            {
                if (SetProperty(ref _sectionFilter, value ?? string.Empty)) FindSections();
            }
        }

        /// <summary>The sections of the catalog that match the search.</summary>
        public IReadOnlyList<StructuralSectionChoice> Sections => _sections;

        public string SectionsText => _sections.Count == 0 ? "Ningún perfil del catálogo coincide." : _sections.Count == 1 ? "1 perfil" : _sections.Count + " perfiles";

        private void FindSections()
        {
            _sections = _catalog == null ? Array.Empty<StructuralSectionChoice>() : StructuralSectionSearch.Filter(StructuralSectionSearch.Choices(_catalog), _sectionFilter, _sectionFamily);
            OnPropertyChanged(nameof(Sections));
            OnPropertyChanged(nameof(SectionsText));
            OnPropertyChanged(nameof(Section));
        }

        /// <summary>The section of the column, when the search shows it. Choosing one gives the column its section, with the plates that were offered for the other changed for those of this one.</summary>
        public StructuralSectionChoice Section
        {
            get => _sections.FirstOrDefault(choice => choice.Id.Value == _column?.Content.SectionId);
            set
            {
                if (value == null || value.Id.Value == _column?.Content.SectionId) return; // a list that changes says «none» while it does
                ChangeContent(content => SteelColumnEditing.WithSection(content, value.Id.Value, _catalog));
                OnPropertyChanged();
            }
        }

        // The search shows the section of the column that opened.
        private void ShowSection()
        {
            if (Section != null || _catalog == null || !_catalog.TryGetById(_column.Content.SectionId, out var section)) return;
            (_sectionFilter, _sectionFamily) = (string.Empty, section.Family);
            OnPropertyChanged(nameof(SectionFilter));
            OnPropertyChanged(nameof(SectionFamily));
            FindSections();
        }

        /// <summary>«W12X65: peralte 12.1", ancho 12", alma 3/8", patín 0.605"».</summary>
        public string SectionText => _parts?.Section is not { } section ? "El perfil de la columna no está en el catálogo: elige otro." : section.Designation + ": " + (section.IsAngle ? "alas de " + SteelBeamNumbers.Inches(section.Depth) + " y "
            + SteelBeamNumbers.Inches(section.FlangeWidth) + ", espesor " + SteelBeamNumbers.Inches(section.WebThickness) : "peralte " + SteelBeamNumbers.Inches(section.Depth) + ", ancho " + SteelBeamNumbers.Inches(section.FlangeWidth)
            + (section.TakesStiffeners ? ", alma " + SteelBeamNumbers.Inches(section.WebThickness) + ", patín " + SteelBeamNumbers.Inches(section.FlangeThickness) : ", pared " + SteelBeamNumbers.Inches(section.WebThickness))) + ".";

        // ------------------------------------------------------------------ the views to insert

        /// <summary>The panel of «Insertar vista…».</summary>
        public bool IsViewsOpen
        {
            get => _isViewsOpen;
            set => SetProperty(ref _isViewsOpen, value);
        }

        public IReadOnlyList<SteelColumnViewChoice> ViewChoices { get; }

        internal IReadOnlyList<SteelColumnViewKind> ChosenViews => ViewChoices.Where(choice => choice.IsChecked).Select(choice => choice.Kind).ToList();

        // A new column starts with its three views; one of the drawing has its own, and what is marked is added.
        private void ViewsChanged()
        {
            foreach (var choice in ViewChoices) choice.IsChecked = !IsEditing;
            OnPropertyChanged(nameof(InsertText));
        }

        /// <summary>What AutoCAD asks for when it inserts.</summary>
        public string InsertText => "AutoCAD pide un punto: el centro de la columna, abajo de su placa base" + (IsEditing ? "." : ". Las vistas quedan una junto a otra.");

        // With the views inserted the panel closes, and the next time it starts with none.
        private void CloseViews()
        {
            ViewsChanged();
            IsViewsOpen = false;
        }
    }
}
