using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>The tabs of the page, in their order.</summary>
    public enum SteelBeamTab
    {
        Beam,
        Ends,
        Copes,
        Stiffeners,
        Gussets,
        Holes,
        Bom,
    }

    /// <summary>One view to insert, with its mark.</summary>
    public sealed class SteelBeamViewChoice : ObservableObject
    {
        private readonly Action _changed;
        private bool _isChecked;

        internal SteelBeamViewChoice(SteelBeamViewKind kind, bool isChecked, Action changed)
        {
            Kind = kind;
            _isChecked = isChecked;
            _changed = changed;
        }

        public SteelBeamViewKind Kind { get; }

        public string Text => SteelBeamViews.LabelOf(Kind);

        public string Name => "Insertar la vista " + Text.ToLowerInvariant();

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
    /// The beam of the page: one immutable value that <see cref="Change"/> replaces, with the ones before for «Deshacer», its section and the views to insert. What a tab has is made
    /// again only when its parts are others (<see cref="ShapeOf"/>); any other change is read again by the same fields, so the one being used stays where it is.
    /// </summary>
    public sealed partial class SteelBeamPageViewModel
    {
        /// <summary>How many changes «Deshacer» goes back.</summary>
        internal const int MaxPast = 60;

        private readonly Func<StructuralSectionCatalog> _loadCatalog;
        private readonly List<PastSteelBeam> _past = new List<PastSteelBeam>();
        private StructuralSectionCatalog _catalog;
        private SteelBeam _beam;
        private SteelBeam _clean; // as it was loaded or written; null when what the page has was never written
        private SteelBeamParts _parts;
        private IReadOnlyList<string> _errors = Array.Empty<string>();

        private SteelBeamTab _tab;
        private string _shape;
        private string _place; // what the cells of the tab are about: another one has other cells, although they are called the same
        private int _loaded; // how many beams the page has had
        private bool _isRight; // the end the tabs of the ends show
        private bool _endsTogether; // what is changed in an end is changed in the other: both are the same
        private int _stiffener;
        private int _gusset;
        private int _group;

        private bool _isViewsOpen;
        private bool _isByTwoPoints;

        /// <summary>What «Deshacer» brings back: the beam and, where another one took its place, which one was opened and how it was written.</summary>
        private sealed record PastSteelBeam(SteelBeam Beam, bool WasTogether, bool WasReplaced = false, OpenedSteelBeam Opened = null, SteelBeam Clean = null, bool IsStale = false);

        internal SteelBeamPageViewModel(ISteelBeamPageHost host, Func<StructuralSectionCatalog> loadCatalog, Action<SteelBeamContent> owner = null)
        {
            _owner = owner;
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _loadCatalog = loadCatalog ?? throw new ArgumentNullException(nameof(loadCatalog));
            MezzanineButton Tab(SteelBeamTab tab, string text) => new MezzanineButton("Viga, pestaña " + text, () => text + (NoticesOf(tab).Count is var count && count > 0 ? " (" + count + (count == 1 ? " aviso)" : " avisos)") : string.Empty),
                () => this.Tab = tab, isPressed: () => _tab == tab);
            var tabs = new List<MezzanineButton>
            {
                Tab(SteelBeamTab.Beam, "Viga"), Tab(SteelBeamTab.Ends, "Extremos"), Tab(SteelBeamTab.Copes, "Despatinado"), Tab(SteelBeamTab.Stiffeners, "Atiesadores"), Tab(SteelBeamTab.Gussets, "Cartabones"),
                Tab(SteelBeamTab.Holes, "Troqueles"),
            };
            if (!IsPiece) tabs.Add(Tab(SteelBeamTab.Bom, "BOM")); // the one of the frame has it
            Tabs = new MezzanineButtons(tabs.ToArray());
            ViewChoices = SteelBeamViews.Kinds.Select(kind => new SteelBeamViewChoice(kind, false, RaiseDoor)).ToList();
            ViewsChanged();
        }

        // ------------------------------------------------------------------ the catalog

        /// <summary>Why there is no beam to describe: the catalog of sections could not be read (fail closed).</summary>
        public string CatalogNotice { get; private set; } = string.Empty;

        public bool HasCatalogNotice => CatalogNotice.Length > 0;

        /// <summary>The page has a beam: the catalog was read once.</summary>
        public bool HasBeam => _beam != null;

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
            if (_beam == null) Load(SteelBeamEditing.Start(_catalog));
            else Show(_beam);
        }

        /// <summary>What a content is, in one line, for the list of templates; empty when the catalog cannot say it.</summary>
        internal string TextOf(SteelBeamContent content)
        {
            if (_catalog == null) ReadCatalog();
            return _catalog != null && SteelBeamParts.Of(new SteelBeam { Length = SteelBeamEditing.StartLength, Content = content }, _catalog) is { } parts ? SteelBeamBom.DescriptionOf(parts) : string.Empty;
        }

        // ------------------------------------------------------------------ the beam

        /// <summary>Another number is another beam in the page, not a change of the one it had.</summary>
        internal int Loaded => _loaded;

        /// <summary>The beam the page shows.</summary>
        public SteelBeam Beam => _beam;

        /// <summary>Its pieces in their place; null when the catalog does not have its section.</summary>
        internal SteelBeamParts Parts => _parts;

        /// <summary>The beam can be drawn: it has no errors and every box of the tab was read.</summary>
        public bool IsValid => HasBeam && _errors.Count == 0 && AllCells.OfType<SteelBeamMeasure>().All(box => box.Unread == null);

        /// <summary>The name of the beam; in blank, RackCad gives it the next one of the drawing.</summary>
        public string NameText
        {
            get => _beam?.Name ?? string.Empty;
            set
            {
                var name = (value ?? string.Empty).Trim();
                if (HasBeam && name != _beam.Name) Change(beam => beam with { Name = name });
            }
        }

        /// <summary>One change of the user: «Deshacer» brings back what was.</summary>
        internal void Change(Func<SteelBeam, SteelBeam> change)
        {
            if (!HasBeam) return;
            var changed = change(_beam);
            if (Equals(changed, _beam)) return;
            if (IsPiece)
            {
                Tell(changed.Content);
                return;
            }

            Remember(new PastSteelBeam(_beam, _endsTogether));
            Show(changed);
        }

        /// <summary>A change of what the beam is, not of its length or its name.</summary>
        internal void ChangeContent(Func<SteelBeamContent, SteelBeamContent> change) => Change(beam => beam with { Content = change(beam.Content) });

        private void Remember(PastSteelBeam past)
        {
            _past.Add(past);
            if (_past.Count > MaxPast) _past.RemoveAt(0);
        }

        /// <summary>There is something to bring back. While a request waits, its answer is about the beam of the page: another one does not take its place.</summary>
        public bool CanUndo => _past.Count > 0 && (CanLetGo || !_past[_past.Count - 1].WasReplaced);

        public void Undo()
        {
            if (!CanUndo) return;
            var last = _past[_past.Count - 1];
            _past.RemoveAt(_past.Count - 1);
            if (last.WasReplaced)
            {
                (_opened, _clean, _isBeamStale) = (last.Opened, last.Clean, last.IsStale);
                _loaded++;
                ViewsChanged();
            }

            _endsTogether = last.WasTogether;
            Show(last.Beam);
        }

        /// <summary>«Viga nueva»: the beam the page starts with, as a new one; «Deshacer» brings back what the page had.</summary>
        public void Reset()
        {
            if (CanLetGo && HasBeam) Replace(SteelBeamEditing.Start(_catalog));
        }

        /// <summary>A beam of the library, as a new one; the reason when the page has something else to write.</summary>
        internal string OpenNew(SteelBeam beam)
        {
            // Only the catalog: the templates are asked for when the page is shown, and a request that waits would refuse this very beam.
            if (_catalog == null) ReadCatalog();
            if (!HasBeam) return CatalogNotice;
            if (OpenRefusal() is string refusal) return refusal;
            Replace(beam);
            return null;
        }

        private void Replace(SteelBeam beam)
        {
            var had = new PastSteelBeam(_beam, _endsTogether, true, _opened, _clean, _isBeamStale);
            (_opened, _isBeamStale) = (null, false);
            Load(beam);
            Remember(had);
            Say(string.Empty, failed: false);
        }

        // Another beam: nothing of the one before stays.
        private void Load(SteelBeam beam)
        {
            _past.Clear();
            _clean = beam;
            _loaded++;
            _rememberedEnds.Clear();
            _customSizes.Clear();
            (_stiffener, _gusset, _group) = (0, 0, 0);
            _endsTogether = Equals(beam.Content.Left, beam.Content.Right);
            CloseQuestion();
            ViewsChanged();
            Show(beam);
            ShowSection(); // also when it is the one of the beam before: the search may not have it
        }

        // The beam opened, as the drawing has it now. The changes the page wrote of it are not to undo any more; the beams there were before it are.
        private void LoadAgain(SteelBeam beam)
        {
            var before = _past.Take(_past.FindLastIndex(past => past.WasReplaced) + 1).ToList();
            Load(beam);
            _past.AddRange(before);
            RaiseDoor();
        }

        // What the drawing did to the beams it has is done to the ones «Deshacer» would bring back too: one that was as the drawing had it still is.
        private void SettlePast(Func<SteelBeam, SteelBeam> settle, bool onlyTheOneShown = false, SessionId? session = null)
        {
            // The changes of a beam come before the mark that another one took its place, which says which one it was.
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
                _past[at] = past with { Beam = settle(past.Beam), Clean = past.Clean == null ? null : settle(past.Clean) };
            }
        }

        private void Show(SteelBeam beam)
        {
            var isOther = _beam?.Content.SectionId != beam.Content.SectionId;
            if (isOther) _rememberedEnds.Clear(); // they were for the other section
            _beam = beam;
            _endsTogether &= Equals(beam.Content.Left, beam.Content.Right);
            _parts = SteelBeamParts.Of(beam, _catalog);
            _errors = SteelBeamRules.ErrorsOf(beam, _catalog);
            _stiffener = Math.Max(0, Math.Min(_stiffener, beam.Content.Stiffeners.Count - 1));
            _gusset = Math.Max(0, Math.Min(_gusset, beam.Content.Gussets.Count - 1));
            _group = Math.Max(0, Math.Min(_group, beam.Content.HoleGroups.Count - 1));
            if (_asked != null && !SteelBeamTemplates.SameId(_asked.Id, beam.TemplateId)) CloseQuestion(); // the question was about the template it had
            Refresh();
            if (isOther && Section == null) ShowSection(); // a template or «Deshacer» brought it: the list is of another family, or of another search
            RefreshTemplates();
            foreach (var name in new[] { nameof(Beam), nameof(HasBeam), nameof(NameText), nameof(Errors), nameof(HasErrors), nameof(ErrorsTitle), nameof(SectionText) }) OnPropertyChanged(name);
        }

        // ------------------------------------------------------------------ what is wrong

        public IReadOnlyList<string> Errors => _errors;

        public bool HasErrors => _errors.Count > 0;

        public string ErrorsTitle => _errors.Count == 1 ? "1 error: la viga no se puede dibujar así" : _errors.Count + " errores: la viga no se puede dibujar así";

        /// <summary>What is worth a look of what a tab describes; none while the beam has errors.</summary>
        internal IReadOnlyList<string> NoticesOf(SteelBeamTab tab)
        {
            if (_parts == null || HasErrors) return Array.Empty<string>();
            var content = _beam.Content;
            IEnumerable<string> Of(int count, string what, Func<SteelBeamParts, int, IReadOnlyList<string>> notices) =>
                Enumerable.Range(0, count).SelectMany(at => notices(_parts, at).Select(notice => (count > 1 ? what + " " + (at + 1) + ": " : string.Empty) + notice));
            IEnumerable<string> Ends(Func<bool, IEnumerable<string>> notices) => new[] { false, true }.SelectMany(isRight => notices(isRight).Select(notice => SteelBeamRules.EndName(isRight) + ": " + notice));
            return (tab switch
            {
                SteelBeamTab.Ends => Ends(isRight => SteelBeamRules.HoleNoticesOf(_parts, _parts.PlateAt(isRight)).Select(notice => notice.Text).Concat(SteelBeamRules.AngleNoticesOf(_parts, isRight))),
                SteelBeamTab.Copes => Ends(isRight => SteelBeamRules.CopeNoticesOf(_parts, isRight)),
                SteelBeamTab.Stiffeners => Of(content.Stiffeners.Count, "Grupo", SteelBeamRules.StiffenerNoticesOf),
                SteelBeamTab.Gussets => Of(content.Gussets.Count, "Grupo", SteelBeamRules.GussetNoticesOf),
                SteelBeamTab.Holes => Of(content.HoleGroups.Count, "Grupo", SteelBeamRules.GroupNoticesOf),
                _ => Array.Empty<string>(),
            }).Select(notice => char.ToUpperInvariant(notice[0]) + notice.Substring(1)).ToList();
        }

        /// <summary>The notices of the tab shown, or that it has none.</summary>
        public IReadOnlyList<string> Notices { get; private set; } = Array.Empty<string>();

        public bool HasNotices => Notices.Count > 0;

        /// <summary>That what the tab describes fits; empty with notices, with errors, and in a tab with nothing to say.</summary>
        public string NoNoticesText => HasNotices || _parts == null || HasErrors ? string.Empty : _tab switch
        {
            SteelBeamTab.Ends when _parts.Plates.Any(plate => plate.Holes.Count > 0) || _parts.Angles.Count > 0 => "Sin avisos: los barrenos caben y no chocan con la viga.",
            SteelBeamTab.Copes when _parts.CopeAt(_isRight, true) != null || _parts.CopeAt(_isRight, false) != null => "Sin avisos" + (_parts.ReceiverAt(_isRight) == null ? "." : ": libra a la otra viga."),
            SteelBeamTab.Stiffeners when _parts.Stiffeners.Count > 0 => "Sin avisos.",
            SteelBeamTab.Gussets when _parts.Gussets.Count > 0 => "Sin avisos: la placa alcanza para el cartabón.",
            SteelBeamTab.Holes when _parts.GroupHoles.Count > 0 => "Sin avisos: caben y no estorban.",
            _ => string.Empty,
        };

        /// <summary>What the tab draws.</summary>
        internal IReadOnlyList<SteelBeamPicture> BuildPictures() =>
            SteelBeamPictures.Of(_parts, _tab, _isRight, _tab switch { SteelBeamTab.Stiffeners => _stiffener, SteelBeamTab.Gussets => _gusset, _ => _group });

        // ------------------------------------------------------------------ the tabs

        public MezzanineButtons Tabs { get; }

        public SteelBeamTab Tab
        {
            get => _tab;
            set
            {
                if (_tab == value) return;
                _tab = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsBeamTab));
                Refresh();
                RaiseDoor(); // a box that could not be read went with its tab
            }
        }

        public bool IsBeamTab => _tab == SteelBeamTab.Beam;

        /// <summary>The parts of the tab.</summary>
        public IReadOnlyList<MezzanineBlock> Blocks { get; private set; } = Array.Empty<MezzanineBlock>();

        private string PlaceOf() => _loaded + "/" + _tab + "/" + _tab switch
        {
            SteelBeamTab.Ends or SteelBeamTab.Copes => _isRight.ToString(),
            SteelBeamTab.Stiffeners => _stiffener + " de " + _beam.Content.Stiffeners.Count,
            SteelBeamTab.Gussets => _gusset + " de " + _beam.Content.Gussets.Count,
            SteelBeamTab.Holes => _group + " de " + _beam.Content.HoleGroups.Count,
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
            if (HasBeam)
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

        /// <summary>The section of the beam, when the search shows it. Choosing one gives the beam its section, with the plates that were offered for the other changed for those of this one.</summary>
        public StructuralSectionChoice Section
        {
            get => _sections.FirstOrDefault(choice => choice.Id.Value == _beam?.Content.SectionId);
            set
            {
                if (value == null || value.Id.Value == _beam?.Content.SectionId) return; // a list that changes says «none» while it does
                ChangeContent(content => SteelBeamEditing.WithSection(content, value.Id.Value, _catalog));
                OnPropertyChanged();
            }
        }

        // The search shows the section of the beam that opened.
        private void ShowSection()
        {
            if (Section != null || _catalog == null || !_catalog.TryGetById(_beam.Content.SectionId, out var section)) return;
            (_sectionFilter, _sectionFamily) = (string.Empty, section.Family);
            OnPropertyChanged(nameof(SectionFilter));
            OnPropertyChanged(nameof(SectionFamily));
            FindSections();
        }

        /// <summary>«W21X44: peralte 20.7", ancho 6 1/2", alma 0.35", patín 0.45"».</summary>
        public string SectionText => _parts?.Section is not { } section ? "El perfil de la viga no está en el catálogo: elige otro." : section.Designation + ": peralte " + SteelBeamNumbers.Inches(section.Depth)
            + ", ancho " + SteelBeamNumbers.Inches(section.FlangeWidth) + (section.TakesStiffeners ? ", alma " + SteelBeamNumbers.Inches(section.WebThickness) + ", patín " + SteelBeamNumbers.Inches(section.FlangeThickness)
                : ", pared " + SteelBeamNumbers.Inches(section.WebThickness)) + ".";

        // ------------------------------------------------------------------ the views to insert

        /// <summary>The panel of «Insertar vista…».</summary>
        public bool IsViewsOpen
        {
            get => _isViewsOpen;
            set => SetProperty(ref _isViewsOpen, value);
        }

        public IReadOnlyList<SteelBeamViewChoice> ViewChoices { get; }

        internal IReadOnlyList<SteelBeamViewKind> ChosenViews => ViewChoices.Where(choice => choice.IsChecked).Select(choice => choice.Kind).ToList();

        /// <summary>A new beam goes at a point with the length of the page, or between two, which give it.</summary>
        public bool IsByTwoPoints
        {
            get => _isByTwoPoints;
            set
            {
                if (!SetProperty(ref _isByTwoPoints, value)) return;
                OnPropertyChanged(nameof(IsByOnePoint));
            }
        }

        public bool IsByOnePoint
        {
            get => !_isByTwoPoints;
            set => IsByTwoPoints = !value;
        }

        public bool AsksHow => !IsEditing;

        // A new beam starts with all its views but the lateral of the right end; one of the drawing has its own, and what is marked is added.
        private void ViewsChanged()
        {
            foreach (var choice in ViewChoices) choice.IsChecked = !IsEditing && choice.Kind != SteelBeamViewKind.LateralRight;
            OnPropertyChanged(nameof(AsksHow));
        }

        // With the views inserted the panel closes, and the next time it starts with none.
        private void CloseViews()
        {
            ViewsChanged();
            IsViewsOpen = false;
        }
    }
}
