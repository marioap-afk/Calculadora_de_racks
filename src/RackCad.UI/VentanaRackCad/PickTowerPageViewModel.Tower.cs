using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.PickTower;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 7, ADR-0076): the tower of the page «Torre de picking». One tower, <see cref="_draft"/>, is what everything shows, and every
    /// change makes another one with <see cref="PickTowerEditing"/>: the measures, the levels, the tunnels, the matrix (fronts by levels, one
    /// side or both, several cells at a time) and «Avanzado» (the depth of each header and separator). <see cref="PickTowerRules"/> says what
    /// is wrong; the two previews are the very views «Insertar en el dibujo…» draws, built only when somebody looks at them.
    /// </summary>
    public sealed partial class PickTowerPageViewModel
    {
        private readonly Func<RackCatalog> _catalogLoader;

        private PickTowerRack _draft;

        // What the previews show: the tower, or the tower without the loads that do not fit; null when neither can be drawn.
        private PickTowerRack _shown;
        private PickTowerLayout _layout;
        private IReadOnlyList<PickTowerFront> _spare = Array.Empty<PickTowerFront>();

        private bool _isReadable;
        private bool _isValid;
        private IReadOnlyList<string> _errors = Array.Empty<string>();
        private IReadOnlyList<string> _warnings = Array.Empty<string>();
        private IReadOnlyList<string> _countLines = Array.Empty<string>();
        private string _totalText = string.Empty;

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

            FrontCount = PickTowerField.Count("Frentes", PickTowerRules.MaxFronts, WriteFrontCount, "Cuántos frentes tiene la torre a lo largo.");
            FrontWidth = Length("Largo de larguero", (rack, v) => rack with { FrontWidth = v }, "El de todos los frentes; un frente puede llevar el suyo.");
            PalletFront = Length("Frente de tarima", (rack, v) => rack with { PalletFront = v });
            PalletDepth = Length("Fondo de tarima", (rack, v) => rack with { PalletDepth = v }, "Lo que ocupa cada tarima a lo largo de la cama.");
            PalletHeight = Length("Alto de tarima", (rack, v) => rack with { PalletHeight = v });

            HeadersA = Whole("Cabeceras del lado A", (rack, n) => PickTowerEditing.WithStructure(rack, old => old with { HeadersA = n }));
            HeadersB = Whole("Cabeceras del lado B", (rack, n) => PickTowerEditing.WithStructure(rack, old => old with { HeadersB = n }));
            HeaderDepth = Length("Fondo de cabecera", PickTowerEditing.WithHeaderDepth, "El de todas las que bajan al piso. En «Avanzado» cada una puede llevar el suyo.");
            SeparatorDepth = Length("Separador", PickTowerEditing.WithSeparatorDepth, "El de todos, menos los de arriba del túnel. En «Avanzado» cada uno puede llevar el suyo.");
            Height = Length("Altura", (rack, v) => rack with { Height = v });

            TunnelWidth = Length("Ancho del túnel", PickTowerEditing.WithTunnelWidth, "De la última cabecera del lado A a la primera del lado B.");
            TunnelClear = Length("Alto libre del túnel", (rack, v) => rack with { TunnelClear = v }, "El del túnel central y el de los transversales.");
            TunnelBeam = Length("Alto de la viga", (rack, v) => rack with { TunnelBeam = v }, "Se le deja su lugar; la viga todavía no se dibuja.");
            UpperHeaderDepth = Length("Fondo de cabecera arriba", PickTowerEditing.WithUpperHeaderDepth, "El de las dos cabeceras que van sobre el túnel.");

            Pallets = PickTowerField.Count("Tarimas de fondo", PickTowerRules.MaxPallets, field =>
            {
                if (field.Value.HasValue) _draft = PickTowerEditing.WithPallets(_draft, _chosen, field.Whole);
                if (field.Value.HasValue || field.HasProblem) Changed();
                else Recompute(); // emptied: the number the cells have comes back, and nothing changed
            }, isOptional: true);
            Width = PickTowerField.Length("Largo de larguero del frente", field =>
            {
                if (!field.HasProblem) _draft = PickTowerEditing.WithWidth(_draft, ChosenFronts, field.Value);
                Changed();
            }, "Déjalo vacío para usar el de la torre.", isOptional: true);

            Load(PickTowerExample.Create());
        }

        private PickTowerField Length(string name, Func<PickTowerRack, double, PickTowerRack> change, string tip = null) =>
            PickTowerField.Length(name, field =>
            {
                if (field.Value.HasValue) _draft = change(_draft, field.Value.Value);
                Changed();
            }, tip);

        private PickTowerField Whole(string name, Func<PickTowerRack, int, PickTowerRack> change) =>
            PickTowerField.Count(name, PickTowerRules.MaxHeaders, field =>
            {
                if (field.Value.HasValue) _draft = change(_draft, field.Whole);
                Changed();
            });

        // ------------------------------------------------------------------ the tower

        /// <summary>The tower the page describes; null while a box cannot be read.</summary>
        public PickTowerRack Rack => _isReadable ? _draft : null;

        /// <summary>The row of headers and separators the page shows.</summary>
        internal PickTowerLayout Layout => _layout;

        /// <summary>Every box is read and the rules find no error: the tower can be drawn.</summary>
        public bool IsValid => _isValid;

        public string NameText
        {
            get => _draft.Name;
            set
            {
                value = (value ?? string.Empty).Trim();
                if (_draft.Name == value) return;
                _draft = _draft with { Name = value };
                OnPropertyChanged();
                Changed();
            }
        }

        // The name the drawing gave the tower: it is not a change of the user.
        private void ShowName(string name)
        {
            _draft = _draft with { Name = name ?? string.Empty };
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
            get => _draft.DrawPallets;
            set
            {
                if (_draft.DrawPallets != value) Write(_draft with { DrawPallets = value });
            }
        }

        // The fronts taken away are kept: «34», then «3» by mistake, then «34» again gives the same tower.
        private void WriteFrontCount(PickTowerField field)
        {
            if (field.Value.HasValue)
            {
                var had = _draft.Fronts.Count;
                if (field.Whole < had) _spare = _draft.Fronts.Skip(field.Whole).Concat(_spare).ToList();
                _draft = PickTowerEditing.WithFrontCount(_draft, field.Whole, _spare);
                if (field.Whole > had) _spare = _spare.Skip(field.Whole - had).ToList();
            }

            Changed();
        }

        // ------------------------------------------------------------------ the headers and the tunnels

        public IReadOnlyList<PickTowerOption<FrameConstruction>> Constructions { get; } = new[]
        {
            new PickTowerOption<FrameConstruction>(FrameConstruction.StructuralBolted, "Estructural"),
            new PickTowerOption<FrameConstruction>(FrameConstruction.Formed, "Formada"),
        };

        public PickTowerOption<FrameConstruction> Construction
        {
            get => Constructions.First(option => option.Value == _draft.Construction);
            set
            {
                if (value != null && value.Value != _draft.Construction) Write(_draft with { Construction = value.Value });
            }
        }

        public PickTowerField HeadersA { get; }

        public PickTowerField HeadersB { get; }

        public PickTowerField HeaderDepth { get; }

        public PickTowerField SeparatorDepth { get; }

        public PickTowerField Height { get; }

        public bool HasTunnel
        {
            get => _draft.HasTunnel;
            set
            {
                if (_draft.HasTunnel != value) Write(PickTowerEditing.WithTunnel(_draft, value));
            }
        }

        public PickTowerField TunnelWidth { get; }

        public PickTowerField TunnelClear { get; }

        public PickTowerField TunnelBeam { get; }

        public PickTowerField UpperHeaderDepth { get; }

        public ObservableCollection<PickTowerTunnelRow> Tunnels { get; } = new ObservableCollection<PickTowerTunnelRow>();

        public void AddTunnel() => Write(PickTowerEditing.WithTunnelAcrossAdded(_draft));

        public void RemoveTunnel(PickTowerTunnelRow row)
        {
            var index = row == null ? -1 : Tunnels.IndexOf(row);
            if (index < 0) return;
            Tunnels.RemoveAt(index);
            for (var i = index; i < Tunnels.Count; i++) Tunnels[i].Number(i);
            Write(PickTowerEditing.WithTunnelAcrossRemoved(_draft, index));
        }

        // ------------------------------------------------------------------ the levels

        public ObservableCollection<PickTowerLevelRow> Levels { get; } = new ObservableCollection<PickTowerLevelRow>();

        public bool CanAddLevel => Levels.Count < PickTowerRules.MaxLevels;

        public void AddLevel()
        {
            if (CanAddLevel) WriteLevels(PickTowerEditing.WithLevelAdded);
        }

        public void RemoveLevel(PickTowerLevelRow row)
        {
            var index = row == null ? -1 : Levels.IndexOf(row);
            if (index < 0) return;
            Levels.RemoveAt(index);
            for (var i = index; i < Levels.Count; i++) Levels[i].Number(i + 1);
            WriteLevels(rack => PickTowerEditing.WithLevelRemoved(rack, index + 1));
        }

        // The fronts taken away change with the tower, so they come back with the levels it has now and what each one carried.
        private void WriteLevels(Func<PickTowerRack, PickTowerRack> change)
        {
            var count = _draft.Fronts.Count;
            var whole = change(_draft with { Fronts = _draft.Fronts.Concat(_spare).ToList() });
            _spare = whole.Fronts.Skip(count).ToList();
            Write(whole with { Fronts = whole.Fronts.Take(count).ToList() });
        }

        // ------------------------------------------------------------------ the matrix

        /// <summary>The matrix has other contents, another choice or another size.</summary>
        public event Action MatrixChanged;

        public int MatrixFronts => _draft.Fronts.Count;

        /// <summary>The floor and the levels over it.</summary>
        public int MatrixLevels => _draft.LevelCount;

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
            var at = _draft.FrontAt(front);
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
            return new PickTowerMatrixCell(
                same ? shown[0].Says.Text : string.Join("\n", shown.Select(one => one.Says.Text)), look, shown.Any(one => _chosenSet.Contains(one.Key)),
                where + ", " + string.Join("; ", shown.Select(one => "lado " + one.Key.Side + ": " + one.Says.Name)));
        }

        private (string Text, PickTowerCellLook Look, string Name) CellOf(PickTowerCellKey key)
        {
            var front = _draft.FrontAt(key.Front);
            if (front.Use != PickTowerFrontUse.Loaded) return (string.Empty, PickTowerCellLook.Off, front.Use == PickTowerFrontUse.Aisle ? "pasillo" : "en blanco");
            if (PickTowerLayout.IsTunnelCell(_draft, key.Front, key.Level, key.Side)) return ("túnel", PickTowerCellLook.Tunnel, "túnel transversal");
            var pallets = PickTowerEditing.PalletsOf(_draft, key).ToString(CultureInfo.InvariantCulture);
            switch (PickTowerEditing.LoadOf(_draft, key))
            {
                case PickTowerLoad.PushBack: return ("PB " + pallets, PickTowerCellLook.PushBack, "Push Back, " + pallets + " de fondo");
                case PickTowerLoad.Dynamic: return ("D " + pallets, PickTowerCellLook.Dynamic, "Dinámico, " + pallets + " de fondo");
                case PickTowerLoad.Floor: return ("P " + pallets, PickTowerCellLook.Floor, "picking a piso, " + pallets + " de fondo");
                case PickTowerLoad.Through:
                    var loadedAtB = front.At(key.Level).Through.LoadedAtB;
                    return ((loadedAtB ? "← " : "→ ") + pallets, PickTowerCellLook.Through, "cama corrida de " + (loadedAtB ? "B hacia A, " : "A hacia B, ") + pallets + " de fondo");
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
                if (_chosen.All(key => _draft.FrontAt(key.Front).Use == PickTowerFrontUse.Aisle)) return "Es pasillo: sus cabeceras siguen y no lleva camas.";
                if (_chosen.All(key => _draft.FrontAt(key.Front).Use == PickTowerFrontUse.Blank)) return "Está en blanco: no lleva camas.";
                return _chosen.All(key => PickTowerLayout.IsTunnelCell(_draft, key.Front, key.Level, key.Side))
                    ? "Aquí pasa un túnel transversal: el piso queda libre." : string.Empty;
            }
        }

        public bool HasChosenNote => ChosenNote.Length > 0;

        public IReadOnlyList<PickTowerOption<PickTowerLoad>> Loads { get; } = new[]
        {
            new PickTowerOption<PickTowerLoad>(PickTowerLoad.Nothing, "Vacío"),
            new PickTowerOption<PickTowerLoad>(PickTowerLoad.PushBack, "Push Back"),
            new PickTowerOption<PickTowerLoad>(PickTowerLoad.Dynamic, "Dinámico"),
            new PickTowerOption<PickTowerLoad>(PickTowerLoad.Through, "Cama corrida"),
            new PickTowerOption<PickTowerLoad>(PickTowerLoad.Floor, "Picking a piso"),
        };

        /// <summary>What the cells chosen carry; null when they differ.</summary>
        public PickTowerOption<PickTowerLoad> CellLoad
        {
            get
            {
                var first = PickTowerEditing.LoadOf(_draft, _chosen[0]);
                return _chosen.All(key => PickTowerEditing.LoadOf(_draft, key) == first) ? Loads.First(option => option.Value == first) : null;
            }
            set
            {
                if (value == null || ReferenceEquals(value, CellLoad)) return;
                var left = _chosen.Count(key => !PickTowerEditing.Goes(value.Value, key.Level));
                _loadNote = left == 0 ? string.Empty
                    : value.Value == PickTowerLoad.Floor ? "«Picking a piso» solo va en el piso: los niveles de arriba quedaron como estaban."
                    : "La cama corrida va en los niveles de arriba: el piso quedó como estaba.";
                Pallets.Show(null, force: true); // what was written there was about the load of before
                Write(PickTowerEditing.WithLoad(_draft, _chosen, value.Value));
            }
        }

        public PickTowerField Pallets { get; }

        public IReadOnlyList<PickTowerOption<bool>> Directions { get; } = new[]
        {
            new PickTowerOption<bool>(false, "A hacia B"),
            new PickTowerOption<bool>(true, "B hacia A"),
        };

        private IEnumerable<PickTowerThroughBed> ChosenThrough => _chosen.Select(key => _draft.FrontAt(key.Front).At(key.Level).Through).Where(bed => bed != null);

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
                if (value != null && !ReferenceEquals(value, Direction)) Write(PickTowerEditing.WithDirection(_draft, _chosen, value.Value));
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
                var uses = ChosenFronts.Select(front => _draft.FrontAt(front).Use).Distinct().ToList();
                return uses.Count == 1 ? FrontUses.First(option => option.Value == uses[0]) : null;
            }
            set
            {
                if (value != null && !ReferenceEquals(value, FrontUse)) Write(PickTowerEditing.WithUse(_draft, ChosenFronts, value.Value));
            }
        }

        /// <summary>The beam length of the fronts chosen; empty when it is the one of the tower, or they differ.</summary>
        public PickTowerField Width { get; }

        // The boxes and the lists of what is chosen.
        private void ShowChosen(bool force)
        {
            var pallets = _chosen.Where(key => PickTowerEditing.LoadOf(_draft, key) != PickTowerLoad.Nothing)
                .Select(key => PickTowerEditing.PalletsOf(_draft, key)).Distinct().ToList();
            Pallets.Show(pallets.Count == 1 ? pallets[0] : null, force);
            Pallets.IsEnabled = pallets.Count > 0;
            var widths = ChosenFronts.Select(front => _draft.FrontAt(front).Width).Distinct().ToList();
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
            Modules.Clear();
            Write(_draft with { ModuleDepths = Array.Empty<PickTowerModuleDepth>() });
        }

        private void WriteModule(PickTowerModuleRow row)
        {
            // An emptied box shows the calculated depth again; when it was the calculated one, nothing changed.
            var was = _draft.ModuleDepths;
            if (!row.Depth.HasProblem) _draft = PickTowerEditing.WithModuleDepth(_draft, row.Index, row.Depth.Value, _bothSides);
            if (row.Depth.HasProblem || !_draft.ModuleDepths.SequenceEqual(was)) Changed();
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

        public string SectionCaption
        {
            get
            {
                var front = _chosen[0].Front;
                var name = "Corte del frente " + front.ToString(CultureInfo.InvariantCulture);
                if (_draft.FrontAt(front).Use == PickTowerFrontUse.Blank) return name + ": está en blanco y no tiene corte.";
                if (!_isValid) return name + (_shown == null ? string.Empty : ", sin las tarimas que no caben") + ". " + TotalDepthText;
                var same = PickTowerViews.CutsOf(_draft).FirstOrDefault(group => group.Contains(front));
                return name + (same != null && same.Count > 1 ? ", igual en " + Lower(PickTowerRules.FrontsText(same)) : string.Empty) + ". " + TotalDepthText;
            }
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

        private PickTowerView BuildView(PickTowerViewKey key)
        {
            if (_shown == null || !PickTowerViews.Has(_shown, key)) return null;
            try
            {
                _plans ??= new PickTowerPlans(_shown, PreviewCatalog);
                return PickTowerViews.Build(_plans, key);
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
        }

        // The list of the second preview follows the tower; the choice stays if its view is still there, else it goes back to the front view.
        private void ShowPreviews()
        {
            _plans = null;
            _otherBuilt = false;
            SetPreviewProblem(string.Empty);
            if (_shown != null)
            {
                var options = PickTowerViews.KeysOf(_draft).Select(PickTowerViewOption.Of).ToArray();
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
                var fronts = PickTowerViews.CutsOf(_draft).Select(group => group[0]).ToList();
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
            RaiseInsert();
        }

        // ------------------------------------------------------------------ every change

        private void Load(PickTowerRack rack)
        {
            _draft = rack;
            _spare = Array.Empty<PickTowerFront>();
            Tunnels.Clear();
            Levels.Clear();
            Modules.Clear();
            _chosen.Clear();
            // The first front with pallets, on its first level.
            var front = Math.Max(1, rack.Fronts.ToList().FindIndex(one => one.Use == PickTowerFrontUse.Loaded) + 1);
            _chosen.AddRange(KeysAt(front, Math.Min(1, rack.LevelCount - 1)));
            _loadNote = string.Empty;
            _catalog = null; // another tower reads the files of the catalog again
            foreach (var (field, value) in Boxes()) field.Show(value, force: true);
            Pallets.Show(null, force: true);
            Width.Show(null, force: true);
            _dirty = false; // Lote 5: what was loaded is what the page compares against
            OnPropertyChanged(nameof(NameText));
            Recompute();
            RaiseEditing();
        }

        private void Write(PickTowerRack rack)
        {
            _draft = rack;
            Changed();
        }

        // Lote 5: a change typed in the page: the tower of the page is no longer what was loaded, inserted or written.
        private void Changed()
        {
            _edits++;
            if (!_dirty)
            {
                _dirty = true;
                OnPropertyChanged(nameof(IsDirty));
            }

            Recompute();
        }

        // Every box of the tower with the number it shows. The width of the tunnel is the real one, with what «Avanzado» changed over it.
        private IEnumerable<(PickTowerField Field, double? Value)> Boxes()
        {
            var rack = _draft;
            yield return (FrontCount, rack.Fronts.Count);
            yield return (FrontWidth, rack.FrontWidth);
            yield return (PalletFront, rack.PalletFront);
            yield return (PalletDepth, rack.PalletDepth);
            yield return (PalletHeight, rack.PalletHeight);
            yield return (HeadersA, rack.HeadersA);
            yield return (HeadersB, rack.HeadersB);
            yield return (HeaderDepth, rack.HeaderDepth);
            yield return (SeparatorDepth, rack.SeparatorDepth);
            yield return (Height, rack.Height);
            yield return (TunnelWidth, rack.HasTunnel ? PickTowerLayout.Of(rack).TunnelWidth : rack.TunnelWidth);
            yield return (TunnelClear, rack.TunnelClear);
            yield return (TunnelBeam, rack.TunnelBeam);
            yield return (UpperHeaderDepth, rack.UpperHeaderDepth);
        }

        // Everything the page shows, again, from the tower.
        private void Recompute()
        {
            _layout = PickTowerLayout.Of(_draft);
            foreach (var (field, value) in Boxes()) field.Show(value);
            TunnelWidth.IsEnabled = UpperHeaderDepth.IsEnabled = _draft.HasTunnel;
            TunnelClear.IsEnabled = TunnelBeam.IsEnabled = _draft.HasTunnel || _draft.CrossTunnels.Count > 0;
            ShowTunnels();
            ShowLevels();
            ShowModules();
            ShowChosen(force: KeepChosen());

            var unreadable = Boxes().Select(box => box.Field).Concat(Tunnels.SelectMany(row => new[] { row.From, row.To })).Concat(Levels.Select(row => row.Elevation))
                .Concat(Modules.Select(row => row.Depth)).Append(Pallets).Append(Width)
                .Where(field => field.HasProblem && field.IsEnabled).Select(field => field.Name + ": " + field.Problem).ToList();
            var issues = unreadable.Count > 0 ? Array.Empty<PickTowerIssue>() : PickTowerRules.Check(_draft);
            _isReadable = unreadable.Count == 0;
            _errors = _isReadable ? issues.Where(issue => issue.IsError).Select(issue => issue.Text).ToArray() : unreadable.ToArray();
            _warnings = issues.Where(issue => !issue.IsError).Select(issue => issue.Text).ToArray();
            _isValid = _errors.Count == 0;
            _shown = _isValid ? _draft : _isReadable ? PickTowerRules.WithoutWhatDoesNotFit(_draft) : null;
            foreach (var row in Levels)
                row.ErrorText = string.Join(" ", issues.Where(issue => issue.IsError && issue.Level == row.Level).Select(issue => issue.Text));

            var positions = _isReadable ? PickTowerPositions.Of(_draft) : Array.Empty<PickTowerPositions.Group>();
            _countLines = positions.Select(group => PickTowerRules.LevelName(group.Level) + ", " + (group.What == PickTowerPositions.Through ? "de " : "lado ") + group.Side + ": "
                + group.What + ", " + PickTowerNumbers.Count(group.Fronts) + (group.Fronts == 1 ? " frente × " : " frentes × ") + PickTowerNumbers.Count(group.Pallets)
                + " = " + PickTowerNumbers.Count(group.Total) + ".").ToArray();
            _totalText = positions.Count == 0 ? string.Empty : "Total de la torre: " + PickTowerNumbers.Count(positions.Sum(group => group.Total)) + " posiciones.";

            foreach (var name in new[]
            {
                nameof(Rack), nameof(IsValid), nameof(DrawPallets), nameof(Construction), nameof(HasTunnel), nameof(CanAddLevel), nameof(HasOwnDepths),
                nameof(TotalDepthText), nameof(Errors), nameof(HasErrors), nameof(HasNoPreview), nameof(Warnings), nameof(HasWarnings), nameof(CountLines), nameof(HasCount),
                nameof(TotalText), nameof(CutsText),
            })
                OnPropertyChanged(name);
            ShowPreviews();
            MatrixChanged?.Invoke();
            RaiseInsert();
        }

        private void ShowTunnels()
        {
            while (Tunnels.Count > _draft.CrossTunnels.Count) Tunnels.RemoveAt(Tunnels.Count - 1);
            while (Tunnels.Count < _draft.CrossTunnels.Count) Tunnels.Add(new PickTowerTunnelRow(Tunnels.Count, WriteTunnel));

            for (var i = 0; i < Tunnels.Count; i++) Tunnels[i].Show(_draft.CrossTunnels[i]);
        }

        // Its two fronts are read one by one: the one that cannot be read stays as the tower has it, and the page says it.
        private void WriteTunnel(PickTowerTunnelRow row)
        {
            var old = _draft.CrossTunnels[row.Index];
            Write(PickTowerEditing.WithTunnelAcross(_draft, row.Index, new PickTowerCrossTunnel(row.Side.Value,
                row.From.Value.HasValue ? row.From.Whole : old.From, row.To.Value.HasValue ? row.To.Whole : old.To)));
        }

        private void ShowLevels()
        {
            while (Levels.Count > _draft.Levels.Count) Levels.RemoveAt(Levels.Count - 1);
            while (Levels.Count < _draft.Levels.Count) Levels.Add(new PickTowerLevelRow(Levels.Count + 1, WriteLevel));

            foreach (var row in Levels) row.Elevation.Show(_draft.Levels[row.Level - 1]);
        }

        private void WriteLevel(PickTowerLevelRow row)
        {
            if (row.Elevation.Value is double elevation) _draft = PickTowerEditing.WithLevel(_draft, row.Level, elevation);
            Changed();
        }

        private static string Lower(string text) => text.Length == 0 ? text : char.ToLowerInvariant(text[0]) + text.Substring(1);
    }
}
