using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 7, ADR-0076): the tower of the page «Torre de picking». One tower, <see cref="Draft"/>, is what everything shows, and every
    /// change makes another one with <see cref="PickTowerEditing"/>: the measures, the levels, the tunnels, the matrix (fronts by levels, one
    /// side or both, several cells at a time) and «Avanzado» (the depth of each header and separator). <see cref="PickTowerRules"/> says what
    /// is wrong; the two previews are the very views «Insertar en el dibujo…» draws, built only when somebody looks at them. Lote 8 (ADR-0079): the
    /// tower is the one of a draft with links, so a change that would leave a field of a variable with another number is refused and said; its
    /// height follows its levels until it is written.
    /// </summary>
    public sealed partial class PickTowerPageViewModel
    {
        private readonly Func<RackCatalog> _catalogLoader;

        private PickTowerRack Draft => _editor.Rack;

        // What the previews show: the tower, or the tower without the loads that do not fit; null when neither can be drawn.
        private PickTowerRack _shown;
        private PickTowerLayout _layout;
        private IReadOnlyList<PickTowerFront> _spare = Array.Empty<PickTowerFront>();
        private IReadOnlyList<PickTowerHeaderHeight> _spareHeights = Array.Empty<PickTowerHeaderHeight>(); // the ones of the lines that went with them

        private bool _isReadable;
        private bool _isValid;
        private bool _catalogRefuses;
        private IReadOnlyList<string> _errors = Array.Empty<string>();
        private IReadOnlyList<string> _warnings = Array.Empty<string>();
        private IReadOnlyList<string> _countLines = Array.Empty<string>();
        private string _totalText = string.Empty;

        private int _selectedTab = MatrixTabIndex;
        private PickTowerSideMode _sideMode = PickTowerSideMode.A;
        private readonly List<PickTowerCellKey> _chosen = new List<PickTowerCellKey>();
        private HashSet<PickTowerCellKey> _chosenSet = new HashSet<PickTowerCellKey>();
        private string _loadNote = string.Empty;
        private bool _bothSides = true;

        private bool _includeSections = true;
        private bool _includeFaces = true;
        private bool _includePlans = true;
        private bool _includePositions = true;
        private bool _includeStructure = true;

        private RackCatalog _catalog;
        private PickTowerPlans _plans;
        private PickTowerView _sectionView;
        private bool _sectionBuilt;
        private PickTowerView _otherView;
        private bool _otherBuilt;
        private string _previewProblem = string.Empty;
        private IReadOnlyList<PickTowerViewOption> _previewViews = Array.Empty<PickTowerViewOption>();
        private PickTowerViewOption _previewView = PickTowerViewOption.Of(new PickTowerViewKey(PickTowerViewKind.Face, 0));

        internal PickTowerPageViewModel(IPickTowerPageHost host, Func<RackCatalog> catalogLoader = null)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _catalogLoader = catalogLoader ?? UiSupport.LoadCatalogSafe;

            FrontCount = Linkable(PickTowerField.Count("Frentes", PickTowerRules.MaxFronts, field => Read(field, () => Edit(() => PutFrontCount(field.Whole))),
                "Cuántos frentes tiene la torre a lo largo."), PickTowerLinkedProperties.Fronts, count => PutFrontCount((int)Math.Round(count)));
            // Lote 15: as the height, it follows the front of the pallet until it is written.
            FrontWidth = Linkable(PickTowerField.Length("Largo de larguero", field =>
            {
                if (field.HasProblem) Changed();
                else Write(rack => PickTowerWidths.With(rack, field.Value));
            }, "El de todos los frentes. Vacío, es el frente de la tarima + 8 in; escrito, se queda fijo. Un frente puede llevar el suyo.", isOptional: true),
                PickTowerLinkedProperties.FrontWidth);
            PalletFront = Length("Frente de tarima", PickTowerLinkedProperties.PalletFront, (rack, v) => rack with { PalletFront = v });
            PalletDepth = Length("Fondo de tarima", PickTowerLinkedProperties.PalletDepth, (rack, v) => rack with { PalletDepth = v },
                "Lo que ocupa cada tarima a lo largo de la cama.");
            PalletHeight = Length("Alto de tarima", PickTowerLinkedProperties.PalletHeight, (rack, v) => rack with { PalletHeight = v });

            HeadersA = Whole("Cabeceras del lado A", PickTowerLinkedProperties.HeadersA, (rack, n) => PickTowerEditing.WithStructure(rack, old => old with { HeadersA = n }));
            HeadersB = Whole("Cabeceras del lado B", PickTowerLinkedProperties.HeadersB, (rack, n) => PickTowerEditing.WithStructure(rack, old => old with { HeadersB = n }));
            HeaderDepth = Length("Fondo de cabecera", PickTowerLinkedProperties.HeaderDepth, PickTowerEditing.WithHeaderDepth,
                "El de todas las que bajan al piso. En «Avanzado» cada una puede llevar el suyo.", takesOwnAway: true);
            SeparatorDepth = Length("Separador", PickTowerLinkedProperties.SeparatorDepth, PickTowerEditing.WithSeparatorDepth,
                "El de todos, menos los de arriba del túnel. En «Avanzado» cada uno puede llevar el suyo.", takesOwnAway: true);
            Height = Linkable(PickTowerField.Length("Altura de las cabeceras", field =>
            {
                if (field.HasProblem) Changed();
                else Write(rack => PickTowerHeights.With(rack, field.Value));
            }, "Vacía, la calculan los niveles; escrita, se queda fija.", isOptional: true), PickTowerLinkedProperties.Height);

            TunnelWidth = Length("Ancho del túnel", PickTowerLinkedProperties.TunnelWidth, PickTowerEditing.WithTunnelWidth,
                "De la última cabecera del lado A a la primera del lado B.", takesOwnAway: true);
            TunnelClear = Length("Alto libre del túnel", PickTowerLinkedProperties.TunnelClear, (rack, v) => rack with { TunnelClear = v },
                "El del túnel central y el de los transversales.");
            TunnelBeam = Length("Viga del túnel central", PickTowerLinkedProperties.TunnelBeam, (rack, v) => rack with { TunnelBeam = v },
                "Su alto: las cabeceras de arriba del túnel se apoyan en ella. Se le deja su lugar; la viga todavía no se dibuja.");
            CrossTunnelBeam = Length("Viga transversal", PickTowerLinkedProperties.CrossTunnelBeam, (rack, v) => rack with { CrossTunnelBeam = v },
                "El alto de la viga de los túneles transversales: los postes de esos frentes se apoyan en ella. Todavía no se dibuja.");
            UpperHeaderDepth = Length("Fondo de cabecera arriba", PickTowerLinkedProperties.UpperHeaderDepth, PickTowerEditing.WithUpperHeaderDepth,
                "El de las dos cabeceras que van sobre el túnel.", takesOwnAway: true);

            Pallets = PickTowerField.Count("Tarimas de fondo", PickTowerRules.MaxPallets, field =>
            {
                if (field.Value.HasValue) Write(rack => PickTowerEditing.WithPallets(rack, _chosen, field.Whole));
                else if (field.HasProblem) Changed();
                else Recompute(); // emptied: the number the cells have comes back, and nothing changed
            }, isOptional: true);
            Width = PickTowerField.Length("Largo de larguero del frente", field =>
            {
                if (field.HasProblem) Changed();
                else Write(rack => PickTowerEditing.WithWidth(rack, ChosenFronts, field.Value));
            }, "Déjalo vacío para usar el de la torre.", isOptional: true);
            HeaderHeight = PickTowerField.Length("Altura desde el piso", WriteHeaderHeight, "Bórrala para volver a la de la torre.", isOptional: true);

            FloorPeralte = FloorLength("Peralte del larguero del piso", PickTowerLinkedProperties.FloorPeralte, (floors, v) => floors with { BeamPeralte = v },
                "El de los largueros que cargan el piso; los travesaños del barandal son de 3 in.");
            FloorJoists = FloorCount("Entrepaños por frente", PickTowerLinkedProperties.FloorJoists, (floors, n) => floors with { Joists = n },
                "Van de larguero a larguero, colgados de sus apoyos y repartidos en el frente, como en el mezzanine. 0: ninguno."); // Lote 12
            FloorRails = FloorCount("Travesaños del barandal", PickTowerLinkedProperties.FloorRails, (floors, n) => floors with { Rails = n },
                "En cada orilla del piso, hacia las caras y hacia el túnel. 0: sin barandal.");
            FloorRailHeight = FloorLength("Altura del barandal", PickTowerLinkedProperties.FloorRailHeight, (floors, v) => floors with { RailHeight = v },
                "De donde se pisa a lo alto del barandal.");

            DrawingChange = new RackEditorDrawingChange(() => IsDirty, () => _request.HasValue, WriteTower, RaiseHead);
            LoadExample();
        }

        // <paramref name="takesOwnAway"/>: the number typed is of all of them, so what «Avanzado» changed goes; a variable leaves it.
        private PickTowerField Length(string name, PropertyId property, Func<PickTowerRack, double, PickTowerRack> change, string tip = null, bool takesOwnAway = false) =>
            Linkable(PickTowerField.Length(name, field => Read(field, () => Edit(rack => change(rack, field.Value.Value))), tip), property,
                takesOwnAway ? value => _editor.Put(rack => change(rack, value)) : null);

        private PickTowerField Whole(string name, PropertyId property, Func<PickTowerRack, int, PickTowerRack> change) =>
            Linkable(PickTowerField.Count(name, PickTowerRules.MaxHeaders, field => Read(field, () => Edit(rack => change(rack, field.Whole)))), property);

        // A box was written: its number goes to the tower; one that cannot be read changes only what the page says.
        private void Read(PickTowerField field, Func<string> change)
        {
            if (field.Value.HasValue) Write(change);
            else Changed();
        }

        // ------------------------------------------------------------------ the tabs (Lote 9, ADR-0081)

        public const int RackTabIndex = 0;

        public const int MatrixTabIndex = 1;

        public const int SafetyTabIndex = 2;

        public const int AdvancedTabIndex = 3;

        /// <summary>
        /// 0 = Rack, 1 = Matriz (the first one, as in the other editors), 2 = Extremos y seguridad, 3 = Avanzado, 4 = Túneles (Lote 16), 5 = Partidas del BOM, 6 = Propiedades.
        /// </summary>
        public int SelectedTab
        {
            get => _selectedTab;
            set
            {
                if (!SetProperty(ref _selectedTab, value)) return;
                ShowSafety();
                if (value == ItemsTabIndex) ItemsTab.Show(true); // I-77: the quantities are those of the tower when it is looked at
                else _itemsTab?.Show(false);
                if (value == TunnelsTabIndex && !_steelRead) _host.RequestSteelTemplates(quiet: true); // Lote 16: the templates it offers
            }
        }

        // ------------------------------------------------------------------ the tower

        /// <summary>The tower the page describes; null while a box cannot be read.</summary>
        public PickTowerRack Rack => _isReadable ? Draft : null;

        /// <summary>The row of headers and separators the page shows.</summary>
        internal PickTowerLayout Layout => _layout;

        /// <summary>Every box is read and the rules find no error: the tower can be drawn.</summary>
        public bool IsValid => _isValid;

        public string NameText
        {
            get => Draft.Name;
            set
            {
                value = (value ?? string.Empty).Trim();
                if (Draft.Name == value) return;
                _editor.Rename(value);
                OnPropertyChanged();
                Changed();
            }
        }

        // The name the drawing gave the tower: it is not a change of the user.
        private void ShowName(string name)
        {
            _editor.Rename(name);
            OnPropertyChanged(nameof(NameText));
            Recompute();
        }

        public PickTowerField FrontCount { get; }

        public PickTowerField FrontWidth { get; }

        public PickTowerField PalletFront { get; }

        public PickTowerField PalletDepth { get; }

        public PickTowerField PalletHeight { get; }

        public bool DrawPallets
        {
            get => Draft.DrawPallets;
            set
            {
                if (Draft.DrawPallets != value) Write(rack => rack with { DrawPallets = value });
            }
        }

        /// <summary>Lote 15, «Avanzado»: the derived posts go reinforced, as in the Dinámico and the Push Back; on in a new tower.</summary>
        public bool DerivedPostReinforced
        {
            get => Draft.DerivedPostReinforced;
            set
            {
                if (Draft.DerivedPostReinforced != value) Write(rack => rack with { DerivedPostReinforced = value });
            }
        }

        // The fronts taken away are kept: «34», then «3» by mistake, then «34» again gives the same tower.
        private void PutFrontCount(int count)
        {
            var had = Draft.Fronts.Count;
            if (count < had) _spare = Draft.Fronts.Skip(count).Concat(_spare).ToList();
            var heights = Draft.HeaderHeights.Concat(_spareHeights).ToList();
            _editor.Put(rack => PickTowerEditing.WithFrontCount(rack, count, _spare, _spareHeights));
            if (count > had) _spare = _spare.Skip(count - had).ToList();
            _spareHeights = heights.Where(own => own.Header.Line > count).ToList();
        }

        // ------------------------------------------------------------------ the headers and the tunnels

        public PickTowerField HeadersA { get; }

        public PickTowerField HeadersB { get; }

        public PickTowerField HeaderDepth { get; }

        public PickTowerField SeparatorDepth { get; }

        public PickTowerField Height { get; }

        public bool HasTunnel
        {
            get => Draft.HasTunnel;
            set
            {
                if (Draft.HasTunnel != value) Write(rack => PickTowerEditing.WithTunnel(rack, value));
            }
        }

        public PickTowerField TunnelWidth { get; }

        public PickTowerField TunnelClear { get; }

        public PickTowerField TunnelBeam { get; }

        /// <summary>Lote 8 (D-68): the beam of the tunnels across is not the one of the central tunnel.</summary>
        public PickTowerField CrossTunnelBeam { get; }

        public PickTowerField UpperHeaderDepth { get; }

        public ObservableCollection<PickTowerTunnelRow> Tunnels { get; } = new ObservableCollection<PickTowerTunnelRow>();

        public void AddTunnel() => Write(PickTowerEditing.WithTunnelAcrossAdded);

        public void RemoveTunnel(PickTowerTunnelRow row)
        {
            var index = row == null ? -1 : Tunnels.IndexOf(row);
            if (index < 0) return;
            Write(() =>
            {
                var refusal = Edit(rack => PickTowerEditing.WithTunnelAcrossRemoved(rack, index));
                if (refusal != null) return refusal;
                Tunnels.RemoveAt(index);
                for (var i = index; i < Tunnels.Count; i++) Tunnels[i].Number(i);
                return null;
            });
        }

        // ------------------------------------------------------------------ the levels

        public ObservableCollection<PickTowerLevelRow> Levels { get; } = new ObservableCollection<PickTowerLevelRow>();

        public bool CanAddLevel => Levels.Count < PickTowerRules.MaxLevels;

        public void AddLevel()
        {
            if (CanAddLevel) Write(() => Keeping(() => _editor.Change(WithTheFrontsTakenAway(PickTowerEditing.WithLevelAdded))));
        }

        public void RemoveLevel(PickTowerLevelRow row)
        {
            var index = row == null ? -1 : Levels.IndexOf(row);
            if (index < 0) return;
            Write(() =>
            {
                var refusal = Keeping(() => _editor.RemoveLevel(index + 1, WithTheFrontsTakenAway(rack => PickTowerEditing.WithLevelRemoved(rack, index + 1))));
                if (refusal != null) return refusal;
                Levels.RemoveAt(index);
                for (var i = index; i < Levels.Count; i++) Levels[i].Number(i + 1);
                DropLevelLinks();
                return null;
            });
        }

        // The fronts taken away change with the tower, so they come back with the levels it has now and what each one carried.
        private Func<PickTowerRack, PickTowerRack> WithTheFrontsTakenAway(Func<PickTowerRack, PickTowerRack> change) => rack =>
        {
            var count = rack.Fronts.Count;
            var whole = change(rack with { Fronts = rack.Fronts.Concat(_spare).ToList() });
            _spare = whole.Fronts.Skip(count).ToList();
            return whole with { Fronts = whole.Fronts.Take(count).ToList() };
        };

        // ------------------------------------------------------------------ the matrix

        /// <summary>The matrix has other contents, another choice or another size.</summary>
        public event Action MatrixChanged;

        public int MatrixFronts => Draft.Fronts.Count;

        /// <summary>The floor and the levels over it.</summary>
        public int MatrixLevels => Draft.LevelCount;

        /// <summary>Which side the matrix shows and writes; what was chosen stays chosen, on that side.</summary>
        public PickTowerSideMode SideMode
        {
            get => _sideMode;
            set
            {
                if (_sideMode == value) return;
                _sideMode = value;
                var cells = _chosen.Select(key => (key.Front, key.Level)).Distinct().ToList();
                Choose(cells.SelectMany(cell => KeysAt(cell.Front, cell.Level)), extend: false);
                // The front view follows the side.
                if (value != PickTowerSideMode.Both && _previewView.Key.Kind == PickTowerViewKind.Face)
                    PreviewView = PickTowerViewOption.Of(new PickTowerViewKey(PickTowerViewKind.Face, value == PickTowerSideMode.B ? 1 : 0));
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsSideA));
                OnPropertyChanged(nameof(IsSideB));
                OnPropertyChanged(nameof(IsBothSides));
            }
        }

        public bool IsSideA => _sideMode == PickTowerSideMode.A;

        public bool IsSideB => _sideMode == PickTowerSideMode.B;

        public bool IsBothSides => _sideMode == PickTowerSideMode.Both;

        private IReadOnlyList<PickTowerSide> Sides => _sideMode switch
        {
            PickTowerSideMode.A => new[] { PickTowerSide.A },
            PickTowerSideMode.B => new[] { PickTowerSide.B },
            _ => new[] { PickTowerSide.A, PickTowerSide.B },
        };

        private IEnumerable<PickTowerCellKey> KeysAt(int front, int level) => Sides.Select(side => new PickTowerCellKey(front, level, side));

        /// <summary>The cells chosen, the first one first: the cut the page previews is the one of its front.</summary>
        internal IReadOnlyList<PickTowerCellKey> Chosen => _chosen;

        private IReadOnlyList<int> ChosenFronts => _chosen.Select(key => key.Front).Distinct().ToList();

        public void ChooseCell(int front, int level, bool extend) => Choose(KeysAt(front, level), extend);

        public void ChooseFront(int front, bool extend) =>
            Choose(Enumerable.Range(0, MatrixLevels).SelectMany(level => KeysAt(front, level)), extend);

        public void ChooseLevel(int level, bool extend) =>
            Choose(Enumerable.Range(1, MatrixFronts).SelectMany(front => KeysAt(front, level)), extend);

        /// <summary>«Mayús+clic»: from the first cell chosen to this one, every front and every level between them.</summary>
        public void ChooseCellRange(int front, int level) => ChooseRange(Between(_chosen[0].Front, front), Between(_chosen[0].Level, level));

        public void ChooseFrontRange(int front) => ChooseRange(Between(_chosen[0].Front, front), Enumerable.Range(0, MatrixLevels));

        public void ChooseLevelRange(int level) => ChooseRange(Enumerable.Range(1, MatrixFronts), Between(_chosen[0].Level, level));

        private static IEnumerable<int> Between(int one, int other) => Enumerable.Range(Math.Min(one, other), Math.Abs(other - one) + 1);

        // The first cell stays the first one, so another «Mayús+clic» starts from it again.
        private void ChooseRange(IEnumerable<int> fronts, IEnumerable<int> levels)
        {
            var first = _chosen[0];
            Choose(fronts.SelectMany(front => levels.SelectMany(level => KeysAt(front, level)))
                .OrderBy(key => key.Front == first.Front && key.Level == first.Level ? 0 : 1).ToList(), extend: false);
        }

        public void ChooseAll() =>
            Choose(Enumerable.Range(1, MatrixFronts).SelectMany(front => Enumerable.Range(0, MatrixLevels).SelectMany(level => KeysAt(front, level))), extend: false);

        // Ctrl adds the cells, or takes them away when all of them were chosen; there is always one chosen.
        private void Choose(IEnumerable<PickTowerCellKey> cells, bool extend)
        {
            var keys = cells.ToList();
            var before = _chosen.Count == 0 ? 0 : _chosen[0].Front;
            if (!extend)
            {
                _chosen.Clear();
                _chosen.AddRange(keys);
            }
            else if (keys.All(_chosenSet.Contains))
            {
                if (_chosen.Count > keys.Count)
                {
                    var gone = new HashSet<PickTowerCellKey>(keys);
                    _chosen.RemoveAll(gone.Contains);
                }
            }
            else _chosen.AddRange(keys.Where(key => !_chosenSet.Contains(key)));

            _chosenSet = new HashSet<PickTowerCellKey>(_chosen);
            _loadNote = string.Empty;
            var hadProblem = Pallets.HasProblem || Width.HasProblem;
            ShowChosen(force: true);
            if (hadProblem) Recompute(); // the box that could not be read was about the cells of before
            else if (_chosen[0].Front != before) StaleSection();
            MatrixChanged?.Invoke();
        }

        // A front or a level the tower no longer has is not chosen. True when none of the cells is there any more: what could not be read in their
        // boxes goes with them, it was not about the cell chosen now.
        private bool KeepChosen()
        {
            _chosen.RemoveAll(key => key.Front > MatrixFronts || key.Level >= MatrixLevels);
            var gone = _chosen.Count == 0;
            if (gone) _chosen.AddRange(KeysAt(1, Math.Min(1, MatrixLevels - 1)));
            _chosenSet = new HashSet<PickTowerCellKey>(_chosen);
            return gone;
        }

        /// <summary>The head of a column: the number of the front and what it is when it is not one with pallets.</summary>
        public string FrontHead(int front)
        {
            var at = Draft.FrontAt(front);
            var number = front.ToString(CultureInfo.InvariantCulture);
            return at?.Use == PickTowerFrontUse.Aisle ? number + "\npasillo" : at?.Use == PickTowerFrontUse.Blank ? number + "\nblanco" : number;
        }

        /// <summary>One cell of the matrix, of the side it shows or of both.</summary>
        public PickTowerMatrixCell MatrixCell(int front, int level)
        {
            var shown = KeysAt(front, level).Select(key => (Key: key, Says: CellOf(key))).ToList();
            var same = shown.All(one => one.Says == shown[0].Says);
            var look = same
                ? shown[0].Says.Look
                : shown.Select(one => one.Says.Look).FirstOrDefault(l => l != PickTowerCellLook.Empty && l != PickTowerCellLook.Tunnel, shown[0].Says.Look);
            var where = "Frente " + front.ToString(CultureInfo.InvariantCulture) + ", " + PickTowerRules.LevelName(level).ToLowerInvariant();
            var guided = shown.Any(one => HasGuideAt(one.Key));
            return new PickTowerMatrixCell(
                same ? shown[0].Says.Text : string.Join("\n", shown.Select(one => one.Says.Text)), look, shown.Any(one => _chosenSet.Contains(one.Key)),
                where + ", " + string.Join("; ", shown.Select(one => "lado " + one.Key.Side + ": " + one.Says.Name)) + (guided ? ", con guía de entrada" : string.Empty), guided);
        }

        private (string Text, PickTowerCellLook Look, string Name) CellOf(PickTowerCellKey key)
        {
            var front = Draft.FrontAt(key.Front);
            if (Draft.HasFloorAt(key.Front, key.Level)) return ("piso", PickTowerCellLook.Off, "pasillo, con piso");
            if (front.Use != PickTowerFrontUse.Loaded) return (string.Empty, PickTowerCellLook.Off, front.Use == PickTowerFrontUse.Aisle ? "pasillo" : "en blanco");
            if (PickTowerLayout.IsTunnelCell(Draft, key.Front, key.Level, key.Side)) return ("túnel", PickTowerCellLook.Tunnel, "túnel transversal");
            var pallets = PickTowerEditing.PalletsOf(Draft, key).ToString(CultureInfo.InvariantCulture);
            switch (PickTowerEditing.LoadOf(Draft, key))
            {
                case PickTowerLoad.PushBack: return ("PB " + pallets, PickTowerCellLook.PushBack, "Push Back, " + pallets + " de fondo");
                case PickTowerLoad.Dynamic: return ("D " + pallets, PickTowerCellLook.Dynamic, "Dinámico, " + pallets + " de fondo");
                case PickTowerLoad.Floor: return ("P " + pallets, PickTowerCellLook.Floor, "picking a piso, " + pallets + " de fondo");
                case PickTowerLoad.Through:
                    var loadedAtB = front.At(key.Level).Through.LoadedAtB;
                    return ((loadedAtB ? "← " : "→ ") + pallets, PickTowerCellLook.Through, "Dinámico de lado a lado, de " + (loadedAtB ? "B hacia A, " : "A hacia B, ") + pallets + " de fondo");
                default: return ("–", PickTowerCellLook.Empty, "vacío");
            }
        }

        // ------------------------------------------------------------------ what is chosen

        /// <summary>«Frente 3, nivel 1, lado A» or «12 celdas elegidas, de los dos lados»: a cell is one square of the matrix.</summary>
        public string ChosenText
        {
            get
            {
                var cells = _chosen.Select(key => (key.Front, key.Level)).Distinct().Count();
                var first = _chosen[0];
                return cells == 1
                    ? "Frente " + first.Front.ToString(CultureInfo.InvariantCulture) + ", " + PickTowerRules.LevelName(first.Level).ToLowerInvariant() + ", "
                      + (_chosen.Count == 1 ? "lado " + first.Side : "los dos lados")
                    : PickTowerNumbers.Count(cells) + " celdas elegidas" + (_sideMode == PickTowerSideMode.Both ? ", de los dos lados" : string.Empty);
            }
        }

        public string ChosenFrontsText => PickTowerRules.FrontsText(ChosenFronts);

        /// <summary>Why what was chosen is not drawn, or what a change left out; empty when there is nothing to say.</summary>
        public string ChosenNote
        {
            get
            {
                if (_loadNote.Length > 0) return _loadNote;
                if (_chosen.All(key => Draft.FrontAt(key.Front).Use == PickTowerFrontUse.Aisle)) return ChosenFloorNote.Length > 0 ? "Es pasillo: sus cabeceras siguen y no lleva camas." : "Es pasillo: no lleva camas. «Piso en el pasillo» le pone el suyo en lo elegido.";
                if (_chosen.All(key => Draft.FrontAt(key.Front).Use == PickTowerFrontUse.Blank)) return "Está en blanco: no lleva camas.";
                return _chosen.All(key => PickTowerLayout.IsTunnelCell(Draft, key.Front, key.Level, key.Side))
                    ? "Aquí pasa un túnel transversal: el piso queda libre." : string.Empty;
            }
        }

        public bool HasChosenNote => ChosenNote.Length > 0;

        public IReadOnlyList<PickTowerOption<PickTowerLoad>> Loads { get; } = new[]
        {
            new PickTowerOption<PickTowerLoad>(PickTowerLoad.Nothing, "Vacío"),
            new PickTowerOption<PickTowerLoad>(PickTowerLoad.PushBack, "Push Back"),
            new PickTowerOption<PickTowerLoad>(PickTowerLoad.Dynamic, "Dinámico"),
            new PickTowerOption<PickTowerLoad>(PickTowerLoad.Through, "Dinámico de lado a lado"),
            new PickTowerOption<PickTowerLoad>(PickTowerLoad.Floor, "Picking a piso"),
        };

        /// <summary>What the cells chosen carry; null when they differ.</summary>
        public PickTowerOption<PickTowerLoad> CellLoad
        {
            get
            {
                var first = PickTowerEditing.LoadOf(Draft, _chosen[0]);
                return _chosen.All(key => PickTowerEditing.LoadOf(Draft, key) == first) ? Loads.First(option => option.Value == first) : null;
            }
            set
            {
                if (value == null || ReferenceEquals(value, CellLoad)) return;
                var left = _chosen.Count(key => !PickTowerEditing.Goes(value.Value, key.Level));
                _loadNote = left == 0 ? string.Empty
                    : value.Value == PickTowerLoad.Floor ? "«Picking a piso» solo va en el piso: los niveles de arriba quedaron como estaban."
                    : "El dinámico de lado a lado va en los niveles de arriba: el piso quedó como estaba.";
                Pallets.Show(null, force: true); // what was written there was about the load of before
                Write(() => Keeping(() => _editor.ChangeLoad(_chosen, value.Value)));
            }
        }

        public PickTowerField Pallets { get; }

        public IReadOnlyList<PickTowerOption<bool>> Directions { get; } = new[]
        {
            new PickTowerOption<bool>(false, "A hacia B"),
            new PickTowerOption<bool>(true, "B hacia A"),
        };

        private IEnumerable<PickTowerThroughBed> ChosenThrough => _chosen.Select(key => Draft.FrontAt(key.Front).At(key.Level).Through).Where(bed => bed != null);

        /// <summary>The way of the beds that cross the tower; null when they differ or there is none.</summary>
        public PickTowerOption<bool> Direction
        {
            get
            {
                var ways = ChosenThrough.Select(bed => bed.LoadedAtB).Distinct().ToList();
                return ways.Count == 1 ? Directions[ways[0] ? 1 : 0] : null;
            }
            set
            {
                if (value != null && !ReferenceEquals(value, Direction)) Write(rack => PickTowerEditing.WithDirection(rack, _chosen, value.Value));
            }
        }

        public bool CanChooseDirection => ChosenThrough.Any();

        public IReadOnlyList<PickTowerOption<PickTowerFrontUse>> FrontUses { get; } = new[]
        {
            new PickTowerOption<PickTowerFrontUse>(PickTowerFrontUse.Loaded, "Con tarimas"),
            new PickTowerOption<PickTowerFrontUse>(PickTowerFrontUse.Aisle, "Pasillo"),
            new PickTowerOption<PickTowerFrontUse>(PickTowerFrontUse.Blank, "En blanco"),
        };

        /// <summary>What the fronts chosen are; null when they differ.</summary>
        public PickTowerOption<PickTowerFrontUse> FrontUse
        {
            get
            {
                var uses = ChosenFronts.Select(front => Draft.FrontAt(front).Use).Distinct().ToList();
                return uses.Count == 1 ? FrontUses.First(option => option.Value == uses[0]) : null;
            }
            set
            {
                if (value != null && !ReferenceEquals(value, FrontUse)) Write(rack => PickTowerEditing.WithUse(rack, ChosenFronts, value.Value));
            }
        }

        /// <summary>The beam length of the fronts chosen; empty when it is the one of the tower, or they differ.</summary>
        public PickTowerField Width { get; }

        // The boxes and the lists of what is chosen.
        private void ShowChosen(bool force)
        {
            var loaded = _chosen.Where(key => PickTowerEditing.LoadOf(Draft, key) != PickTowerLoad.Nothing).ToList();
            var pallets = loaded.Select(key => PickTowerEditing.PalletsOf(Draft, key)).Distinct().ToList();
            Pallets.IsEnabled = pallets.Count > 0;
            Pallets.ShowEmptyAs(null, varies: pallets.Count > 1);
            LinkPallets(loaded);
            Pallets.Show(pallets.Count == 1 ? pallets[0] : null, force);
            var widths = ChosenFronts.Select(front => Draft.FrontAt(front).Width).Distinct().ToList();
            Width.ShowEmptyAs(widths.Count == 1 ? Draft.FrontWidth : null, varies: widths.Count > 1);
            LinkWidth();
            LinkGuide();
            Width.Show(widths.Count == 1 ? widths[0] : null, force);
            foreach (var option in Loads) option.IsEnabled = _chosen.Any(key => PickTowerEditing.Goes(option.Value, key.Level));
            OnPropertyChanged(nameof(ChosenText));
            OnPropertyChanged(nameof(ChosenFrontsText));
            OnPropertyChanged(nameof(ChosenNote));
            OnPropertyChanged(nameof(HasChosenNote));
            OnPropertyChanged(nameof(CellLoad));
            OnPropertyChanged(nameof(Direction));
            OnPropertyChanged(nameof(CanChooseDirection));
            OnPropertyChanged(nameof(FrontUse));
            RaiseGuide();
            RaiseChosenFloor();
        }

        // ------------------------------------------------------------------ «Avanzado»

        /// <summary>Every header and separator, from side A to side B.</summary>
        public ObservableCollection<PickTowerModuleRow> Modules { get; } = new ObservableCollection<PickTowerModuleRow>();

        /// <summary>«Cambiar igual los dos lados».</summary>
        public bool ChangeBothSides
        {
            get => _bothSides;
            set => SetProperty(ref _bothSides, value);
        }

        public bool HasOwnDepths => _layout.Modules.Any(module => module.IsOwn);

        public string TotalDepthText =>
            "Fondo total: " + PickTowerNumbers.Inches(_layout.TotalDepth) + " (" + PickTowerNumbers.Plain(_layout.TotalDepth * 0.0254) + " m).";

        /// <summary>«Restablecer fondos».</summary>
        public void ResetDepths()
        {
            Write(() =>
            {
                var refusal = Edit(rack => rack with { ModuleDepths = Array.Empty<PickTowerModuleDepth>() });
                if (refusal == null) Modules.Clear();
                return refusal;
            });
        }

        private void WriteModule(PickTowerModuleRow row)
        {
            // An emptied box shows the calculated depth again; when it was the calculated one, nothing changed.
            if (row.Depth.HasProblem)
            {
                Changed();
                return;
            }

            var was = Draft.ModuleDepths;
            if (Edit(rack => PickTowerEditing.WithModuleDepth(rack, row.Index, row.Depth.Value, _bothSides)) is { } refusal) Refused(refusal);
            else if (!Draft.ModuleDepths.SequenceEqual(was)) Changed();
            else Recompute();
        }

        private void ShowModules()
        {
            // With other headers or another tunnel the rows are other pieces: what could not be read goes with its piece, or away with it.
            var pieces = _layout.Modules.Select(module => PickTowerModuleRow.PieceOf(_layout.Modules, module)).ToList();
            if (!Modules.Select(row => row.Piece).SequenceEqual(pieces))
            {
                var unread = Modules.Where(row => row.Depth.HasProblem).ToDictionary(row => row.Piece, row => row.Depth.Text);
                Modules.Clear();
                for (var i = 0; i < pieces.Count; i++)
                {
                    Modules.Add(new PickTowerModuleRow(i, WriteModule));
                    if (unread.TryGetValue(pieces[i], out var text)) Modules[i].Depth.Keep(text);
                }
            }

            var headers = 0;
            var separators = 0;
            foreach (var module in _layout.Modules)
                Modules[module.Index].Show(_layout.Modules, module, module.IsHeader
                    ? "Cabecera " + (++headers).ToString(CultureInfo.InvariantCulture)
                    : "Separador " + (++separators).ToString(CultureInfo.InvariantCulture));
        }

        // ------------------------------------------------------------------ what the page says

        /// <summary>What stops the insertion: the boxes that cannot be read, or the errors of the rules.</summary>
        public IReadOnlyList<string> Errors => _errors;

        public bool HasErrors => _errors.Count > 0;

        /// <summary>What the rules only say.</summary>
        public IReadOnlyList<string> Warnings => _warnings;

        public bool HasWarnings => _warnings.Count > 0;

        /// <summary>One line per group of equal beds: «Nivel 1, lado A: Push Back, 32 frentes × 9 = 288.»</summary>
        public IReadOnlyList<string> CountLines => _countLines;

        public string TotalText => _totalText;

        /// <summary>«Calculado», as in the other editors: what the tower measures and has.</summary>
        public IReadOnlyList<DynamicCalcItem> Calculated
        {
            get
            {
                var lines = Enumerable.Range(0, MatrixFronts + 1).Count(line => PickTowerLayout.LineExists(Draft, line));
                var headers = _layout.Modules.Count(module => module.IsHeader);
                var items = new List<DynamicCalcItem>
                {
                    new DynamicCalcItem("Fondo total", Measure(_layout.TotalDepth)),
                    new DynamicCalcItem("Altura de las cabeceras", Measure(Draft.Height)),
                    new DynamicCalcItem("Líneas de postes", PickTowerNumbers.Count(lines)),
                    new DynamicCalcItem("Cabeceras por línea", PickTowerNumbers.Count(headers)),
                    new DynamicCalcItem("Separadores por línea", PickTowerNumbers.Count(_layout.Modules.Count - headers)),
                };
                var own = _layout.Lines.Sum(line => _layout.Modules.Count(module => _layout.OwnHeight(line.Line, module).HasValue));
                if (own > 0) items.Insert(2, new DynamicCalcItem("Cabeceras con altura propia", PickTowerNumbers.Count(own)));
                if (_shown != null) items.Add(new DynamicCalcItem("Cortes distintos", PickTowerNumbers.Count(PickTowerViews.CutsOf(_shown).Count)));
                if (_plans?.FloorArea is double floor && floor > 0) items.Add(new DynamicCalcItem("Piso de los pasillos", PickTowerNumbers.Plain(Math.Round(floor, 1)) + " m²"));
                return items;
            }
        }

        private static string Measure(double inches) => PickTowerNumbers.Plain(inches) + " in · " + PickTowerNumbers.Plain(Math.Round(inches * 0.0254, 2)) + " m";

        public bool HasCount => _countLines.Count > 0;

        // ------------------------------------------------------------------ the previews

        /// <summary>
        /// The cut of the front of the first cell chosen; null when that front is blank, or when something other than a load is wrong. The loads that
        /// do not fit are left out of it, and its caption says so.
        /// </summary>
        public PickTowerView SectionView
        {
            get
            {
                if (!_sectionBuilt)
                {
                    _sectionBuilt = true;
                    _sectionView = BuildView(new PickTowerViewKey(PickTowerViewKind.Section, _chosen[0].Front));
                }

                return _sectionView;
            }
        }

        public string SectionCaption => CaptionOfCut(_chosen[0].Front);

        private string CaptionOfCut(int front)
        {
            var name = "Corte del frente " + front.ToString(CultureInfo.InvariantCulture);
            if (Draft.FrontAt(front).Use == PickTowerFrontUse.Blank) return name + ": está en blanco y no tiene corte.";
            if (!_isValid) return name + (_shown == null ? string.Empty : _catalogRefuses ? ", sin el piso de los pasillos" : ", sin las tarimas que no caben") + ". " + TotalDepthText;
            var same = PickTowerViews.CutsOf(Draft).FirstOrDefault(group => group.Contains(front));
            return name + (same != null && same.Count > 1 ? ", igual en " + Lower(PickTowerRules.FrontsText(same)) : string.Empty) + ". " + TotalDepthText;
        }

        /// <summary>The list of the second preview: every view an insertion draws. Built again only when the views change, so the choice stays.</summary>
        public IReadOnlyList<PickTowerViewOption> PreviewViews => _previewViews;

        /// <summary>The view of the second preview. A choice that is not in the list (or null, from a list that changed) is ignored.</summary>
        public PickTowerViewOption PreviewView
        {
            get => _previewView;
            set
            {
                if (value == null || Equals(value, _previewView) || !_previewViews.Contains(value)) return;
                _previewView = value;
                _otherBuilt = false;
                OnPropertyChanged();
                OnPropertyChanged(nameof(OtherView));
            }
        }

        public PickTowerView OtherView
        {
            get
            {
                if (!_otherBuilt)
                {
                    _otherBuilt = true;
                    _otherView = BuildView(_previewView.Key);
                }

                return _otherView;
            }
        }

        /// <summary>Whether there is nothing to show until the errors are corrected.</summary>
        public bool HasNoPreview => _shown == null;

        /// <summary>Why a tower with no errors has no preview: the catalog or an engine failed.</summary>
        public string PreviewProblem => _previewProblem;

        public bool HasPreviewProblem => _previewProblem.Length > 0;

        /// <summary>The catalog the previews read, for the sizes of their pieces.</summary>
        internal RackCatalog PreviewCatalog => _catalog ??= _catalogLoader();

        // The tower placed: the previews and the table of the safety read the same one.
        private PickTowerPlans Plans => _shown == null ? null : _plans ??= new PickTowerPlans(_shown, PreviewCatalog);

        private PickTowerView BuildView(PickTowerViewKey key)
        {
            if (_shown == null || !PickTowerViews.Has(_shown, key)) return null;
            try
            {
                return PickTowerViews.Build(Plans, key);
            }
            catch (Exception ex)
            {
                SetPreviewProblem("No se pudo dibujar la vista previa: " + ex.Message);
                return null;
            }
        }

        private void SetPreviewProblem(string text)
        {
            if (_previewProblem == text) return;
            _previewProblem = text;
            OnPropertyChanged(nameof(PreviewProblem));
            OnPropertyChanged(nameof(HasPreviewProblem));
        }

        private void StaleSection()
        {
            _sectionBuilt = false;
            OnPropertyChanged(nameof(SectionView));
            OnPropertyChanged(nameof(SectionCaption));
            StaleAdvanced();
        }

        // The list of the second preview follows the tower; the choice stays if its view is still there, else it goes back to the front view.
        private void ShowPreviews()
        {
            _otherBuilt = false;
            SetPreviewProblem(string.Empty);
            if (_shown != null)
            {
                var options = PickTowerViews.KeysOf(Draft).Select(PickTowerViewOption.Of).ToArray();
                if (!options.SequenceEqual(_previewViews))
                {
                    _previewViews = options;
                    OnPropertyChanged(nameof(PreviewViews));
                }

                if (!_previewViews.Contains(_previewView))
                    _previewView = PickTowerViewOption.Of(new PickTowerViewKey(PickTowerViewKind.Face, _sideMode == PickTowerSideMode.B ? 1 : 0));

                // Raised every time: a list built again may have dropped the choice of the combo, and this gives it back.
                OnPropertyChanged(nameof(PreviewView));
            }

            StaleSection();
            OnPropertyChanged(nameof(OtherView));
        }

        // ------------------------------------------------------------------ «Vistas a insertar»

        public bool IncludeSections
        {
            get => _includeSections;
            set => SetInclude(ref _includeSections, value);
        }

        public bool IncludeFaces
        {
            get => _includeFaces;
            set => SetInclude(ref _includeFaces, value);
        }

        public bool IncludePlans
        {
            get => _includePlans;
            set => SetInclude(ref _includePlans, value);
        }

        public bool IncludePositions
        {
            get => _includePositions;
            set => SetInclude(ref _includePositions, value);
        }

        /// <summary>The table of the pieces of the structure.</summary>
        public bool IncludeStructure
        {
            get => _includeStructure;
            set => SetInclude(ref _includeStructure, value);
        }

        /// <summary>How many cuts the tower has, and of which fronts.</summary>
        public string CutsText
        {
            get
            {
                if (!_isValid) return string.Empty;
                var fronts = PickTowerViews.CutsOf(Draft).Select(group => group[0]).ToList();
                return fronts.Count == 1
                    ? "Todos los frentes tienen el mismo corte."
                    : "Se dibuja un corte por cada grupo de frentes iguales, " + fronts.Count.ToString(CultureInfo.InvariantCulture) + " en total: "
                      + Lower(PickTowerRules.FrontsText(fronts)) + ".";
            }
        }

        /// <summary>The groups of views «Insertar en el dibujo…» draws.</summary>
        public PickTowerViewSet IncludedViews =>
            (_includeSections ? PickTowerViewSet.Sections : PickTowerViewSet.None) | (_includeFaces ? PickTowerViewSet.Faces : PickTowerViewSet.None)
            | (_includePlans ? PickTowerViewSet.Plans : PickTowerViewSet.None) | (_includePositions ? PickTowerViewSet.Positions : PickTowerViewSet.None)
            | (_includeStructure ? PickTowerViewSet.Structure : PickTowerViewSet.None);

        private void SetInclude(ref bool field, bool value, [System.Runtime.CompilerServices.CallerMemberName] string name = null)
        {
            if (field == value) return;
            field = value;
            OnPropertyChanged(name);
            OnPropertyChanged(nameof(IncludedViews));
            RaiseHead();
        }

        // ------------------------------------------------------------------ every change

        private void Load(PickTowerRack rack, IReadOnlyDictionary<PropertyId, string> variables = null)
        {
            _catalog = null; // another tower reads the files of the catalog again
            _editor = DraftOf(rack, variables);
            ForgetLinks();
            _spare = Array.Empty<PickTowerFront>();
            _spareHeights = Array.Empty<PickTowerHeaderHeight>();
            Tunnels.Clear();
            Levels.Clear();
            Modules.Clear();
            _chosen.Clear();
            _headers.Clear();
            // The first front with pallets, on its first level.
            var front = Math.Max(1, rack.Fronts.ToList().FindIndex(one => one.Use == PickTowerFrontUse.Loaded) + 1);
            _chosen.AddRange(KeysAt(front, Math.Min(1, rack.LevelCount - 1)));
            _loadNote = string.Empty;
            foreach (var (field, value) in Boxes())
            {
                field.Take(null);
                field.Show(value, force: true);
            }

            Pallets.Take(null);
            Width.Take(null);
            HeaderHeight.Take(null);
            Pallets.Show(null, force: true);
            Width.Show(null, force: true);
            HeaderHeight.Show(null, force: true);
            _dirty = false; // Lote 5: what was loaded is what the page compares against
            OnPropertyChanged(nameof(NameText));
            Recompute();
        }

        // A change of the tower: null, or why it was not made and the tower stays as it was (Lote 8: a variable governs what it would move).
        private string Edit(Action change) => Keeping(() => _editor.Run(change));

        private string Edit(Func<PickTowerRack, PickTowerRack> change) => Keeping(() => _editor.Change(change));

        // The fronts taken away go back with the tower when a change is refused.
        private string Keeping(Func<string> change)
        {
            var (spare, heights) = (_spare, _spareHeights);
            var refusal = change();
            if (refusal != null) (_spare, _spareHeights) = (spare, heights);
            return refusal;
        }

        private void Write(Func<PickTowerRack, PickTowerRack> change) => Write(() => Edit(change));

        private void Write(Func<string> change)
        {
            if (change() is { } refusal) Refused(refusal);
            else Changed();
        }

        // What was refused is said at the top of the page, and every box shows the tower again.
        private void Refused(string refusal)
        {
            _loadNote = string.Empty;
            Recompute();
            SetStatus(refusal, failed: true);
            _statusIsOfAChange = true;
        }

        // Lote 5: a change typed in the page: the tower of the page is no longer what was loaded, inserted or written.
        private void Changed()
        {
            _edits++;
            _dirty = true;
            if (_statusIsOfAChange) SetStatus(string.Empty, failed: false); // what was refused before this change
            if (_hasBrokenLink) SayBroken(PickTowerEffectiveDesign.Resolve(Draft, _variables, PreviewCatalog));
            Recompute();
        }

        // Every box of the tower with the number it shows. The width of the tunnel is the real one, with what «Avanzado» changed over it.
        private IEnumerable<(PickTowerField Field, double? Value)> Boxes()
        {
            var rack = Draft;
            yield return (FrontCount, rack.Fronts.Count);
            yield return (FrontWidth, rack.IsFrontWidthCalculated ? null : rack.FrontWidth);
            yield return (PalletFront, rack.PalletFront);
            yield return (PalletDepth, rack.PalletDepth);
            yield return (PalletHeight, rack.PalletHeight);
            yield return (HeadersA, rack.HeadersA);
            yield return (HeadersB, rack.HeadersB);
            yield return (HeaderDepth, rack.HeaderDepth);
            yield return (SeparatorDepth, rack.SeparatorDepth);
            yield return (Height, rack.IsHeightCalculated ? null : rack.Height);
            yield return (TunnelWidth, rack.HasTunnel ? PickTowerLayout.Of(rack).TunnelWidth : rack.TunnelWidth);
            yield return (TunnelClear, rack.TunnelClear);
            yield return (TunnelBeam, rack.TunnelBeam);
            yield return (CrossTunnelBeam, rack.CrossTunnelBeam);
            yield return (UpperHeaderDepth, rack.UpperHeaderDepth);
            yield return (FloorPeralte, rack.Floors.BeamPeralte);
            yield return (FloorJoists, rack.Floors.Joists);
            yield return (FloorRails, rack.Floors.Rails);
            yield return (FloorRailHeight, rack.Floors.RailHeight);
            yield return (SteelInsideWidth, (rack.Steel ?? PickTowerSteel.Off).InsideWidth); // Lote 16
            yield return (SteelTies, (rack.Steel ?? PickTowerSteel.Off).Ties);
        }

        // Everything the page shows, again, from the tower.
        private void Recompute()
        {
            _layout = PickTowerLayout.Of(Draft);
            TunnelWidth.IsEnabled = UpperHeaderDepth.IsEnabled = TunnelBeam.IsEnabled = Draft.HasTunnel;
            CrossTunnelBeam.IsEnabled = Draft.CrossTunnels.Count > 0;
            TunnelClear.IsEnabled = TunnelBeam.IsEnabled || CrossTunnelBeam.IsEnabled;
            ShowHeight();
            ShowFrontWidth();
            EnableFloors();
            LinkFields();
            foreach (var (field, value) in Boxes()) field.Show(value);
            ShowTunnels();
            ShowLevels();
            ShowFloors();
            ShowSteel(); // Lote 16
            ShowModules();
            ShowHeaders();
            ShowChosen(force: KeepChosen());

            var unreadable = Boxes().Select(box => box.Field).Concat(Tunnels.SelectMany(row => new[] { row.From, row.To })).Concat(Levels.SelectMany(row => new[] { row.Elevation, row.Floor }))
                .Concat(Modules.Select(row => row.Depth)).Concat(SteelCross.Select(row => row.Ties)).Append(Pallets).Append(Width).Append(HeaderHeight)
                .Where(field => field.HasProblem && field.IsEnabled).Select(field => field.Name + ": " + field.Problem).ToList();
            var issues = unreadable.Count > 0 ? Array.Empty<PickTowerIssue>() : PickTowerRules.Check(Draft);
            _isReadable = unreadable.Count == 0;
            _plans = null;
            _catalogRefuses = false;
            if (_isReadable && !issues.Any(issue => issue.IsError))
            {
                var ofCatalog = CatalogIssues();
                _catalogRefuses = ofCatalog.Any(issue => issue.IsError);
                issues = issues.Concat(ofCatalog).ToList();
            }

            _errors = _isReadable ? issues.Where(issue => issue.IsError).Select(issue => issue.Text).ToArray() : unreadable.ToArray();
            _warnings = issues.Where(issue => !issue.IsError).Select(issue => issue.Text).ToArray();
            _isValid = _errors.Count == 0;
            if (!_isValid) _plans = null;
            _shown = _isValid ? Draft : _catalogRefuses ? Draft with { PostId = null, Floors = PickTowerFloors.Off } : _isReadable ? PickTowerRules.WithoutWhatDoesNotFit(Draft) : null;
            foreach (var row in Levels)
                row.ErrorText = string.Join(" ", issues.Where(issue => issue.IsError && issue.Level == row.Level).Select(issue => issue.Text));

            var positions = _isReadable ? PickTowerPositions.Of(Draft) : Array.Empty<PickTowerPositions.Group>();
            _countLines = positions.Select(group => PickTowerRules.LevelName(group.Level) + ", " + (group.What == PickTowerPositions.Through ? "de " : "lado ") + group.Side + ": "
                + group.What + ", " + PickTowerNumbers.Count(group.Fronts) + (group.Fronts == 1 ? " frente × " : " frentes × ") + PickTowerNumbers.Count(group.Pallets)
                + " = " + PickTowerNumbers.Count(group.Total) + ".").ToArray();
            _totalText = positions.Count == 0 ? string.Empty : "Total de la torre: " + PickTowerNumbers.Count(positions.Sum(group => group.Total)) + " posiciones.";

            foreach (var name in new[]
            {
                nameof(Rack), nameof(IsValid), nameof(DrawPallets), nameof(DerivedPostReinforced), nameof(HasTunnel), nameof(CanAddLevel), nameof(HasOwnDepths),
                nameof(TotalDepthText), nameof(Errors), nameof(HasErrors), nameof(HasNoPreview), nameof(Warnings), nameof(HasWarnings), nameof(CountLines), nameof(HasCount),
                nameof(TotalText), nameof(CutsText), nameof(Calculated), nameof(HasFloors),
            })
                OnPropertyChanged(name);
            RaiseDimensionBoxes(); // Lote 15
            SteelComputed(); // Lote 16
            ShowPreviews();
            StaleSafety();
            MatrixChanged?.Invoke();
            RaiseHead();
            SayDropped();
            SayBeamsTakenBack();
        }

        // What only the catalog tells of a tower with no errors (Lote 11): its post, its largueros and where they hang. The previews say it if they cannot
        // be drawn at all.
        private IReadOnlyList<PickTowerIssue> CatalogIssues()
        {
            try
            {
                return (_plans = new PickTowerPlans(Draft, PreviewCatalog)).Issues;
            }
            catch (Exception)
            {
                _plans = null;
                return Array.Empty<PickTowerIssue>();
            }
        }

        // Where the height of the headers comes from (Lote 8): the levels, a template of fixed height, or who wrote it. An empty box shows the
        // number it has.
        private void ShowHeight()
        {
            var template = PickTowerHeights.FixedBy(Draft);
            Height.IsEnabled = template == null;
            Height.ShowEmptyAs(Draft.IsHeightCalculated ? Draft.Height : null);
            Height.Note = template != null ? "La da la plantilla «" + template.Name + "»."
                : Draft.IsHeightCalculated ? "La calculan los niveles; escribe una medida para fijarla."
                : _editor.IsLinked(PickTowerLinkedProperties.Height) ? string.Empty
                : "Fijada a mano. Los niveles piden " + PickTowerNumbers.Inches(PickTowerHeights.Calculated(Draft)) + ": bórrala para que la calculen.";
        }

        // Lote 15: where the length of the beams comes from: the front of the pallet, or who wrote it. An empty box shows the number it has.
        private void ShowFrontWidth()
        {
            FrontWidth.ShowEmptyAs(Draft.IsFrontWidthCalculated ? Draft.FrontWidth : null);
            FrontWidth.Note = Draft.IsFrontWidthCalculated ? "Frente de tarima + 8 in; escribe una medida para fijarlo."
                : _editor.IsLinked(PickTowerLinkedProperties.FrontWidth) ? string.Empty
                : Math.Abs(PickTowerWidths.Calculated(Draft) - Draft.FrontWidth) < 1e-9 ? "Fijo, y es el de la tarima + 8 in: bórralo para que la siga."
                : "Fijo. La tarima pide " + PickTowerNumbers.Inches(PickTowerWidths.Calculated(Draft)) + ": bórralo para que se calcule.";
        }

        private void ShowTunnels()
        {
            while (Tunnels.Count > Draft.CrossTunnels.Count) Tunnels.RemoveAt(Tunnels.Count - 1);
            while (Tunnels.Count < Draft.CrossTunnels.Count) Tunnels.Add(new PickTowerTunnelRow(Tunnels.Count, WriteTunnel));

            for (var i = 0; i < Tunnels.Count; i++) Tunnels[i].Show(Draft.CrossTunnels[i]);
        }

        // Its two fronts are read one by one: the one that cannot be read stays as the tower has it, and the page says it.
        private void WriteTunnel(PickTowerTunnelRow row)
        {
            var old = Draft.CrossTunnels[row.Index];
            Write(rack => PickTowerEditing.WithTunnelAcross(rack, row.Index, new PickTowerCrossTunnel(row.Side.Value,
                row.From.Value.HasValue ? row.From.Whole : old.From, row.To.Value.HasValue ? row.To.Whole : old.To)));
        }

        private void ShowLevels()
        {
            while (Levels.Count > Draft.Levels.Count) Levels.RemoveAt(Levels.Count - 1);
            while (Levels.Count < Draft.Levels.Count) Levels.Add(new PickTowerLevelRow(Levels.Count + 1, WriteLevel, WriteFloorElevation) { Floor = { IsEnabled = Draft.Floors.IsOn } });

            foreach (var row in Levels)
            {
                LinkLevel(row);
                row.Elevation.Show(Draft.Levels[row.Level - 1]);
            }
        }

        private void WriteLevel(PickTowerLevelRow row) =>
            Read(row.Elevation, () => Edit(rack => PickTowerEditing.WithLevel(rack, row.Level, row.Elevation.Value.Value)));

        private static string Lower(string text) => text.Length == 0 ? text : char.ToLowerInvariant(text[0]) + text.Substring(1);
    }
}
