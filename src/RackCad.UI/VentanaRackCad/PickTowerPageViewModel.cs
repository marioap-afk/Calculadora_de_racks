using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 1): what the page «Torre de picking» needs of the window: whether there is a door and a drawing, whether another request
    /// waits, the request of the insertion (it answers a refusal, or null when the request waits), going back to «Nuevo» and showing a failure.
    /// </summary>
    internal interface IPickTowerPageHost
    {
        bool HasInsertDoor { get; }

        bool HasDrawing { get; }

        bool OtherRequestWaiting { get; }

        string RequestInsert(PickTowerSection section, PickTowerSheet sheet);

        /// <summary>Lote 5 (D-38): «Actualizar en el dibujo» of the tower opened; a refusal, or null when the request waits.</summary>
        string RequestTowerUpdate(SessionId session, string rackId, PickTowerSection section);

        /// <summary>Lote 5: whether the drawing of a tower opened is the one the window presents (only there it is written).</summary>
        bool IsPresented(SessionId session);

        void GoHome();

        void ShowError(Exception exception);
    }

    /// <summary>Lote 5: what the one request of the page waits for: an insertion, the read of a tower of the drawing, or its update.</summary>
    internal enum PickTowerOperation
    {
        Insert,
        Read,
        Update,
    }

    /// <summary>
    /// I-79 (Lote 2): one choice of the list of the preview: a view of the tower by its kind and level, compared by value, so the list built
    /// again after a change of the page still holds the choice.
    /// </summary>
    public sealed record PickTowerViewOption(PickTowerViewKind View, int Level, string Caption)
    {
        public static PickTowerViewOption Lateral { get; } = new PickTowerViewOption(PickTowerViewKind.Lateral, 0, PickTowerSchematicBuilder.LateralCaption);

        public static PickTowerViewOption Of(PickTowerSchematic view) => new PickTowerViewOption(view.View, view.Level, view.Caption);

        public override string ToString() => Caption;
    }

    /// <summary>I-79 (Lote 1): one choice of the lists «Izquierda» and «Derecha» of a level: a type of lane and its name.</summary>
    public sealed record PickTowerLaneTypeOption(PickTowerLaneType Type, string Label)
    {
        public override string ToString() => Label;
    }

    /// <summary>
    /// I-79 (Lote 1): one row of the table of levels: the texts of its fields, its two lists and what is wrong in it. Every change goes back
    /// to the page, which reads the whole cross-section again.
    /// </summary>
    public sealed class PickTowerLevelRow : ObservableObject
    {
        private readonly Action _changed;
        private int _number;
        private string _elevationText;
        private string _positionDepthText;
        private PickTowerLaneTypeOption _leftType;
        private string _leftPositionsText;
        private PickTowerLaneTypeOption _rightType;
        private string _rightPositionsText;
        private string _leftSavedPositions;
        private string _rightSavedPositions;
        private string _errorText = string.Empty;

        internal PickTowerLevelRow(PickTowerLevel level, Action changed)
        {
            _changed = changed;
            level ??= new PickTowerLevel(0, 49, PickTowerLane.Empty, PickTowerLane.Empty);
            _elevationText = PickTowerNumbers.Plain(level.Elevation);
            _positionDepthText = PickTowerNumbers.Plain(level.PositionDepth);
            _leftType = PickTowerPageViewModel.OptionOf((level.Left ?? PickTowerLane.Empty).Type);
            _leftPositionsText = (level.Left ?? PickTowerLane.Empty).Positions.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _rightType = PickTowerPageViewModel.OptionOf((level.Right ?? PickTowerLane.Empty).Type);
            _rightPositionsText = (level.Right ?? PickTowerLane.Empty).Positions.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>The number of the level, 1 at the floor.</summary>
        public int Number
        {
            get => _number;
            internal set
            {
                if (SetProperty(ref _number, value)) OnPropertyChanged(nameof(NumberText));
            }
        }

        public string NumberText => "N" + _number;

        public IReadOnlyList<PickTowerLaneTypeOption> LaneTypes => PickTowerPageViewModel.LaneTypes;

        public string ElevationText
        {
            get => _elevationText;
            set => Set(ref _elevationText, value ?? string.Empty);
        }

        public string PositionDepthText
        {
            get => _positionDepthText;
            set => Set(ref _positionDepthText, value ?? string.Empty);
        }

        public PickTowerLaneTypeOption LeftType
        {
            get => _leftType;
            set
            {
                if (value == null || Equals(_leftType, value)) return;
                _leftType = value;
                OnPropertyChanged();
                // An empty side carries no positions, and keeps what it had; a side that gets a lane again gets those positions back, or one,
                // so the count moves at once.
                if (value.Type == PickTowerLaneType.None)
                {
                    if (_leftPositionsText.Trim() != "0") _leftSavedPositions = _leftPositionsText;
                    SetText(ref _leftPositionsText, "0", nameof(LeftPositionsText));
                }
                else if (_leftPositionsText.Trim() == "0") SetText(ref _leftPositionsText, _leftSavedPositions ?? "1", nameof(LeftPositionsText));
                _changed?.Invoke();
            }
        }

        public string LeftPositionsText
        {
            get => _leftPositionsText;
            set => Set(ref _leftPositionsText, value ?? string.Empty);
        }

        public PickTowerLaneTypeOption RightType
        {
            get => _rightType;
            set
            {
                if (value == null || Equals(_rightType, value)) return;
                _rightType = value;
                OnPropertyChanged();
                if (value.Type == PickTowerLaneType.None)
                {
                    if (_rightPositionsText.Trim() != "0") _rightSavedPositions = _rightPositionsText;
                    SetText(ref _rightPositionsText, "0", nameof(RightPositionsText));
                }
                else if (_rightPositionsText.Trim() == "0") SetText(ref _rightPositionsText, _rightSavedPositions ?? "1", nameof(RightPositionsText));
                _changed?.Invoke();
            }
        }

        public string RightPositionsText
        {
            get => _rightPositionsText;
            set => Set(ref _rightPositionsText, value ?? string.Empty);
        }

        /// <summary>What is wrong in this row (the fields that are not numbers, then the errors of the rules about this level).</summary>
        public string ErrorText
        {
            get => _errorText;
            internal set
            {
                if (SetProperty(ref _errorText, value ?? string.Empty)) OnPropertyChanged(nameof(HasError));
            }
        }

        public bool HasError => _errorText.Length > 0;

        /// <summary>The level of this row, or null with the reason when a field is not a number.</summary>
        internal PickTowerLevel Read(out string problem)
        {
            var problems = new List<string>();
            if (!PickTowerNumbers.TryParseLength(_elevationText, out var elevation)) problems.Add("la elevación no es un número");
            if (!PickTowerNumbers.TryParseLength(_positionDepthText, out var depth)) problems.Add("el fondo por posición no es un número");
            if (!PickTowerNumbers.TryParseCount(_leftPositionsText, out var left)) problems.Add("las posiciones de la izquierda no son un número entero");
            if (!PickTowerNumbers.TryParseCount(_rightPositionsText, out var right)) problems.Add("las posiciones de la derecha no son un número entero");
            if (problems.Count > 0)
            {
                problem = "Nivel " + _number + ": " + string.Join("; ", problems) + ".";
                return null;
            }

            problem = null;
            return new PickTowerLevel(elevation, depth, new PickTowerLane(_leftType?.Type ?? PickTowerLaneType.None, left),
                new PickTowerLane(_rightType?.Type ?? PickTowerLaneType.None, right));
        }

        private void Set(ref string field, string value, [System.Runtime.CompilerServices.CallerMemberName] string name = null)
        {
            if (field == value) return;
            field = value;
            OnPropertyChanged(name);
            _changed?.Invoke();
        }

        private void SetText(ref string field, string value, string name)
        {
            if (field == value) return;
            field = value;
            OnPropertyChanged(name);
        }
    }

    /// <summary>
    /// I-79 (Lote 1): «Nuevo › Torre de picking», the page of the window that describes the cross-section of a picking tower: its fields and
    /// its table of levels as texts, read on every change into a <see cref="PickTowerSection"/>; the findings of <see cref="PickTowerRules"/>;
    /// the count of positions per level, per type and in total; and, when the section has no error, its views (Lote 2: the lateral, the two
    /// faces, the plan of each level and the table of positions), one of which the preview draws; «Insertar en el dibujo…» hands the views
    /// chosen in «Vistas a insertar» to AutoCAD (RACKTORREINSERTAR), each as a block; since Lote 4 (ADR-0073) the views are saved as one tower,
    /// a rack of the drawing. The page itself keeps nothing.
    /// </summary>
    public sealed class PickTowerPageViewModel : ObservableObject
    {
        public const string IntroText =
            "Describe el corte de una torre de picking: un bloque de carriles a cada lado y el túnel en medio, con la viga encima. Cada nivel lleva "
            + "un carril por lado (Dinámico, Push Back o Célula de picking) con sus posiciones de fondo; la página cuenta las posiciones por nivel y "
            + "en total. «Insertar en el dibujo…» pide el punto en AutoCAD y dibuja, de izquierda a derecha, las vistas que elijas (la lateral, las "
            + "caras, la planta de cada nivel, la tabla de posiciones y la de piezas de la estructura), cada una como un bloque; juntas son una "
            + "torre del dibujo, con su nombre, que sale en la lista de la ventana y en el BOM; un «U» las deshace. La lateral dibuja la estructura (cabeceras, separadores, postes y viga) con bloques provisionales hasta que "
            + "dibujes los tuyos con el mismo nombre. Las medidas van en pulgadas.";

        public const string NoDoorText = "Aquí no se puede escribir el dibujo.";

        public const string NoDrawingText = "Abre o crea un dibujo para insertar la torre.";

        public const string FixFirstText = "Corrige lo marcado en rojo para poder insertar la torre.";

        public const string OtherRequestText =
            "La ventana espera otra respuesta de AutoCAD: cuando termine, vuelve a pulsar «Insertar en el dibujo…».";

        public const string NoLevelsText = "La torre no tiene niveles: pulsa «Agregar nivel».";

        /// <summary>Lote 5: the section has an error and the tower opened cannot be written.</summary>
        public const string FixFirstUpdateText = "Corrige lo marcado en rojo para poder escribir la torre.";

        /// <summary>Lote 5 (D-37): the page has a section typed and not inserted: a tower of the drawing does not open over it.</summary>
        public const string UnsavedNewText =
            "La página «Torre de picking» tiene un corte sin insertar: insértalo o pulsa «Volver al ejemplo» antes de abrir una torre del dibujo.";

        /// <summary>The choices of the lists of a level, in the order of the enum.</summary>
        public static IReadOnlyList<PickTowerLaneTypeOption> LaneTypes { get; } = new[]
        {
            new PickTowerLaneTypeOption(PickTowerLaneType.None, "—"),
            new PickTowerLaneTypeOption(PickTowerLaneType.Dynamic, PickTowerNumbers.LaneTypeText(PickTowerLaneType.Dynamic)),
            new PickTowerLaneTypeOption(PickTowerLaneType.PushBack, PickTowerNumbers.LaneTypeText(PickTowerLaneType.PushBack)),
            new PickTowerLaneTypeOption(PickTowerLaneType.PickCell, PickTowerNumbers.LaneTypeText(PickTowerLaneType.PickCell)),
        };

        private readonly IPickTowerPageHost _host;
        private string _nameText;
        private string _frontsText;
        private string _frontWidthText;
        private string _loadHeightText;
        private string _leftBlockText;
        private string _tunnelWidthText;
        private string _tunnelClearText;
        private string _tunnelBeamText;
        private string _rightBlockText;
        private string _headerDepthText;
        private string _beamHeaderDepthText;
        private bool _loading;

        private PickTowerSection _section;
        private PickTowerSchematic _schematic;
        private IReadOnlyList<PickTowerSchematic> _views = Array.Empty<PickTowerSchematic>();
        private IReadOnlyList<PickTowerViewOption> _previewViews = Array.Empty<PickTowerViewOption>();
        private PickTowerViewOption _previewView = PickTowerViewOption.Lateral;
        private bool _includeLateral = true;
        private bool _includeFaces = true;
        private bool _includePlans = true;
        private bool _includeTable = true;
        private bool _includePieces = true;
        private IReadOnlyList<string> _errors = Array.Empty<string>();
        private IReadOnlyList<string> _warnings = Array.Empty<string>();
        private IReadOnlyList<string> _countLines = Array.Empty<string>();
        private string _totalText = string.Empty;
        private string _byTypeText = string.Empty;

        private long? _request;
        private PickTowerOperation _operation;
        private bool _taken;

        // Lote 5 (D-37): the tower of the drawing opened in the page, its drawing and its name; whether the page changed since it was loaded,
        // inserted or written, and a count of the changes (an update answered keeps the changes typed while it was written).
        private string _openedRackId;
        private SessionId? _openedSession;
        private string _openedName;
        private bool _dirty;
        private long _edits;
        private long _editsAtRequest;
        private PickTowerDesignRead _lastRead;
        private string _status = string.Empty;
        private bool _statusFailed;
        private string _report = string.Empty;
        private bool _unitsWarned;

        internal PickTowerPageViewModel(IPickTowerPageHost host)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            Levels = new ObservableCollection<PickTowerLevelRow>();
            Load(PickTowerExample.Create());
        }

        /// <summary>The choice of a list for a type of lane.</summary>
        public static PickTowerLaneTypeOption OptionOf(PickTowerLaneType type) => LaneTypes.FirstOrDefault(o => o.Type == type) ?? LaneTypes[0];

        // ------------------------------------------------------------------ the fields of the tower

        public string NameText
        {
            get => _nameText;
            set => SetField(ref _nameText, value);
        }

        public string FrontsText
        {
            get => _frontsText;
            set => SetField(ref _frontsText, value);
        }

        /// <summary>Lote 2: the width of one front along the tower (inches).</summary>
        public string FrontWidthText
        {
            get => _frontWidthText;
            set => SetField(ref _frontWidthText, value);
        }

        public string LoadHeightText
        {
            get => _loadHeightText;
            set => SetField(ref _loadHeightText, value);
        }

        public string LeftBlockText
        {
            get => _leftBlockText;
            set => SetField(ref _leftBlockText, value);
        }

        public string TunnelWidthText
        {
            get => _tunnelWidthText;
            set => SetField(ref _tunnelWidthText, value);
        }

        public string TunnelClearText
        {
            get => _tunnelClearText;
            set => SetField(ref _tunnelClearText, value);
        }

        public string TunnelBeamText
        {
            get => _tunnelBeamText;
            set => SetField(ref _tunnelBeamText, value);
        }

        public string RightBlockText
        {
            get => _rightBlockText;
            set => SetField(ref _rightBlockText, value);
        }

        /// <summary>Lote 3: the depth of the pick headers of the blocks (inches).</summary>
        public string HeaderDepthText
        {
            get => _headerDepthText;
            set => SetField(ref _headerDepthText, value);
        }

        /// <summary>Lote 3: the depth of the headers over the beam of the tunnel (inches).</summary>
        public string BeamHeaderDepthText
        {
            get => _beamHeaderDepthText;
            set => SetField(ref _beamHeaderDepthText, value);
        }

        /// <summary>The levels, from the floor up.</summary>
        public ObservableCollection<PickTowerLevelRow> Levels { get; }

        /// <summary>«Agregar nivel»: a new level on top, 70" above the last one, with its depth per position and no lanes.</summary>
        public void AddLevel()
        {
            var last = Levels.Count > 0 ? Levels[Levels.Count - 1].Read(out _) : null;
            var elevation = last == null ? 6 : last.Elevation + 70;
            var depth = last == null ? 49 : last.PositionDepth;
            Levels.Add(new PickTowerLevelRow(new PickTowerLevel(elevation, depth, PickTowerLane.Empty, PickTowerLane.Empty), Changed));
            Changed();
        }

        /// <summary>«Quitar» of a row.</summary>
        public void RemoveLevel(PickTowerLevelRow row)
        {
            if (row == null || !Levels.Remove(row)) return;
            Changed();
        }

        /// <summary>
        /// «Volver al ejemplo»: the generic tower the page starts with, and what the page had is discarded; a tower opened is let go (Lote 5).
        /// Not while a request waits (review of Lote 5): its answer is about the page as it was sent.
        /// </summary>
        public void ResetExample()
        {
            if (_request.HasValue) return;
            Load(PickTowerExample.Create());
            if (IsEditingTower) LetGo();
            RaiseInsert();
        }

        // ------------------------------------------------------------------ what the page reads

        /// <summary>The cross-section the fields describe; null while a field is not a number.</summary>
        public PickTowerSection Section => _section;

        /// <summary>The view the preview draws (the one chosen in its list; the lateral by default); null while the section has an error.</summary>
        public PickTowerSchematic Schematic => _schematic;

        public bool HasSchematic => _schematic != null;

        /// <summary>Lote 2: every view of the section, in the order of the sheet; empty while it has an error.</summary>
        public IReadOnlyList<PickTowerSchematic> Views => _views;

        /// <summary>The list of the preview: one choice per view. Built again only when the views change, so a choice stays chosen.</summary>
        public IReadOnlyList<PickTowerViewOption> PreviewViews => _previewViews;

        /// <summary>The view the preview draws. A choice that is not in the list (or null, from a list that changed) is ignored.</summary>
        public PickTowerViewOption PreviewView
        {
            get => _previewView;
            set
            {
                if (value == null || Equals(value, _previewView) || !_previewViews.Contains(value)) return;
                _previewView = value;
                OnPropertyChanged();
                _schematic = ViewOf(_previewView);
                OnPropertyChanged(nameof(Schematic));
                OnPropertyChanged(nameof(HasSchematic));
            }
        }

        // ------------------------------------------------------------------ «Vistas a insertar»

        public bool IncludeLateral
        {
            get => _includeLateral;
            set => SetInclude(ref _includeLateral, value);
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

        public bool IncludeTable
        {
            get => _includeTable;
            set => SetInclude(ref _includeTable, value);
        }

        /// <summary>Lote 3: the table of the pieces of the structure.</summary>
        public bool IncludePieces
        {
            get => _includePieces;
            set => SetInclude(ref _includePieces, value);
        }

        /// <summary>The groups of views «Insertar en el dibujo…» draws.</summary>
        public PickTowerViewSet IncludedViews =>
            (_includeLateral ? PickTowerViewSet.Lateral : PickTowerViewSet.None) | (_includeFaces ? PickTowerViewSet.Faces : PickTowerViewSet.None)
            | (_includePlans ? PickTowerViewSet.Plans : PickTowerViewSet.None) | (_includeTable ? PickTowerViewSet.Table : PickTowerViewSet.None)
            | (_includePieces ? PickTowerViewSet.Pieces : PickTowerViewSet.None);

        /// <summary>The sheet «Insertar en el dibujo…» hands to AutoCAD: the views chosen, the very objects of <see cref="Views"/>; null while the section has an error.</summary>
        public PickTowerSheet SheetToInsert
        {
            get
            {
                if (_section == null || _views.Count == 0) return null;
                var set = IncludedViews;
                return PickTowerSheetBuilder.Arrange(_section, _views.Where(v => (set & PickTowerSheetBuilder.SetOf(v.View)) != 0));
            }
        }

        private void SetInclude(ref bool field, bool value, [System.Runtime.CompilerServices.CallerMemberName] string name = null)
        {
            if (field == value) return;
            field = value;
            OnPropertyChanged(name);
            OnPropertyChanged(nameof(IncludedViews));
            RaiseInsert();
        }

        private PickTowerSchematic ViewOf(PickTowerViewOption option)
        {
            foreach (var view in _views)
                if (option != null && view.View == option.View && view.Level == option.Level) return view;
            return _views.Count > 0 ? _views[0] : null;
        }

        // The list of the preview follows the views; the choice stays if its view is still there, else it goes back to the lateral.
        private void UpdatePreview()
        {
            if (_views.Count > 0)
            {
                var options = _views.Select(PickTowerViewOption.Of).ToArray();
                if (!options.SequenceEqual(_previewViews))
                {
                    _previewViews = options;
                    OnPropertyChanged(nameof(PreviewViews));
                }

                if (!_previewViews.Contains(_previewView))
                {
                    _previewView = _previewViews[0];
                }

                // Raised every time: a list built again may have dropped the choice of the combo, and this gives it back.
                OnPropertyChanged(nameof(PreviewView));
            }

            _schematic = _views.Count == 0 ? null : ViewOf(_previewView);
        }

        /// <summary>What stops the insertion: the fields that are not numbers and the errors of the rules.</summary>
        public IReadOnlyList<string> Errors => _errors;

        public bool HasErrors => _errors.Count > 0;

        /// <summary>What the rules only say.</summary>
        public IReadOnlyList<string> Warnings => _warnings;

        public bool HasWarnings => _warnings.Count > 0;

        /// <summary>One line per level: «Nivel 1 (6"): Dinámico 4 a la izquierda + … = 160 posiciones.»</summary>
        public IReadOnlyList<string> CountLines => _countLines;

        public string TotalText => _totalText;

        public string ByTypeText => _byTypeText;

        public bool HasCount => _countLines.Count > 0;

        // Every change of a field or a row: read the section, check it, count it and draw it when it has no error.
        internal void Recompute()
        {
            if (_loading) return;
            var errors = new List<string>();
            var warnings = new List<string>();
            for (var i = 0; i < Levels.Count; i++) Levels[i].Number = i + 1;

            var tower = new List<string>();
            var name = (_nameText ?? string.Empty).Trim();
            var fronts = 0;
            if (!PickTowerNumbers.TryParseCount(_frontsText, out fronts)) tower.Add("Frentes: escribe un número entero.");
            var frontWidth = Length(_frontWidthText, "Ancho de frente", tower);
            var load = Length(_loadHeightText, "Alto de la carga", tower);
            var leftBlock = Length(_leftBlockText, "Fondo del bloque izquierdo", tower);
            var tunnelWidth = Length(_tunnelWidthText, "Ancho del túnel", tower);
            var tunnelClear = Length(_tunnelClearText, "Alto libre del túnel", tower);
            var tunnelBeam = Length(_tunnelBeamText, "Peralte de la viga del túnel", tower);
            var rightBlock = Length(_rightBlockText, "Fondo del bloque derecho", tower);
            var headerDepth = Length(_headerDepthText, "Fondo de cabecera", tower);
            var beamHeaderDepth = Length(_beamHeaderDepthText, "Fondo de cabecera sobre viga", tower);
            errors.AddRange(tower);

            var levels = new List<PickTowerLevel>();
            var rowProblems = new Dictionary<int, List<string>>();
            foreach (var row in Levels)
            {
                var level = row.Read(out var problem);
                if (level == null)
                {
                    errors.Add(problem);
                    rowProblems[row.Number] = new List<string> { problem };
                }
                else levels.Add(level);
            }

            PickTowerSection section = null;
            if (errors.Count == 0)
            {
                section = new PickTowerSection(name, fronts, load, leftBlock, tunnelWidth, tunnelClear, tunnelBeam, rightBlock, levels)
                {
                    FrontWidth = frontWidth,
                    HeaderDepth = headerDepth,
                    BeamHeaderDepth = beamHeaderDepth,
                };
                foreach (var issue in PickTowerRules.Check(section))
                {
                    (issue.IsError ? errors : warnings).Add(issue.Text);
                    if (!issue.IsError || !issue.Level.HasValue) continue;
                    if (!rowProblems.TryGetValue(issue.Level.Value, out var list)) rowProblems[issue.Level.Value] = list = new List<string>();
                    list.Add(issue.Text);
                }
            }

            foreach (var row in Levels)
                row.ErrorText = rowProblems.TryGetValue(row.Number, out var list) ? string.Join(" ", list) : string.Empty;

            _section = section;
            _errors = errors;
            _warnings = warnings;
            _views = section != null && errors.Count == 0 ? PickTowerSheetBuilder.Views(section) : Array.Empty<PickTowerSchematic>();
            UpdatePreview();

            var count = section == null ? null : PickTowerCount.Of(section);
            _countLines = count == null ? Array.Empty<string>() : count.Levels.Select(l => l.Text(count.Fronts)).ToArray();
            _totalText = count == null ? string.Empty : count.TotalText;
            _byTypeText = count == null ? string.Empty : count.ByTypeText;

            OnPropertyChanged(nameof(Section));
            OnPropertyChanged(nameof(Views));
            OnPropertyChanged(nameof(Schematic));
            OnPropertyChanged(nameof(HasSchematic));
            OnPropertyChanged(nameof(SheetToInsert));
            OnPropertyChanged(nameof(Errors));
            OnPropertyChanged(nameof(HasErrors));
            OnPropertyChanged(nameof(Warnings));
            OnPropertyChanged(nameof(HasWarnings));
            OnPropertyChanged(nameof(CountLines));
            OnPropertyChanged(nameof(HasCount));
            OnPropertyChanged(nameof(TotalText));
            OnPropertyChanged(nameof(ByTypeText));
            RaiseInsert();
        }

        private void Load(PickTowerSection section)
        {
            _loading = true;
            try
            {
                SetText(ref _nameText, section.Name, nameof(NameText));
                SetText(ref _frontsText, section.Fronts.ToString(System.Globalization.CultureInfo.InvariantCulture), nameof(FrontsText));
                SetText(ref _frontWidthText, PickTowerNumbers.Plain(section.FrontWidth), nameof(FrontWidthText));
                SetText(ref _loadHeightText, PickTowerNumbers.Plain(section.LoadHeight), nameof(LoadHeightText));
                SetText(ref _leftBlockText, PickTowerNumbers.Plain(section.LeftBlockDepth), nameof(LeftBlockText));
                SetText(ref _tunnelWidthText, PickTowerNumbers.Plain(section.TunnelWidth), nameof(TunnelWidthText));
                SetText(ref _tunnelClearText, PickTowerNumbers.Plain(section.TunnelClearHeight), nameof(TunnelClearText));
                SetText(ref _tunnelBeamText, PickTowerNumbers.Plain(section.TunnelBeamDepth), nameof(TunnelBeamText));
                SetText(ref _rightBlockText, PickTowerNumbers.Plain(section.RightBlockDepth), nameof(RightBlockText));
                SetText(ref _headerDepthText, PickTowerNumbers.Plain(section.HeaderDepth), nameof(HeaderDepthText));
                SetText(ref _beamHeaderDepthText, PickTowerNumbers.Plain(section.BeamHeaderDepth), nameof(BeamHeaderDepthText));
                Levels.Clear();
                foreach (var level in section.LevelsOrEmpty) Levels.Add(new PickTowerLevelRow(level, Changed));
            }
            finally
            {
                _loading = false;
            }

            _dirty = false; // Lote 5: what was loaded is what the page compares against
            Recompute();
            RaiseEditing();
        }

        // Lote 5: a change typed in the page (a field, a level): the tower of the page is no longer what was loaded, inserted or written.
        private void Changed()
        {
            if (_loading) return;
            _edits++;
            if (!_dirty)
            {
                _dirty = true;
                OnPropertyChanged(nameof(IsDirty));
            }

            Recompute();
        }

        private static double Length(string text, string what, List<string> problems)
        {
            if (PickTowerNumbers.TryParseLength(text, out var value)) return value;
            problems.Add(what + ": escribe una medida en pulgadas.");
            return 0;
        }

        private void SetField(ref string field, string value, [System.Runtime.CompilerServices.CallerMemberName] string name = null)
        {
            value ??= string.Empty;
            if (field == value) return;
            field = value;
            OnPropertyChanged(name);
            Changed();
        }

        private void SetText(ref string field, string value, string name)
        {
            field = value ?? string.Empty;
            OnPropertyChanged(name);
        }

        // ------------------------------------------------------------------ «Insertar en el dibujo…»

        public bool CanInsert => InsertRefusal == null;

        public string InsertReason => InsertRefusal ?? string.Empty;

        public bool HasInsertReason => InsertReason.Length > 0;

        private string InsertRefusal
        {
            get
            {
                if (!_host.HasInsertDoor) return NoDoorText;
                if (_request.HasValue) return WaitingText;
                if (Levels.Count == 0) return NoLevelsText;
                if (_views.Count == 0) return FixFirstText;
                if (IncludedViews == PickTowerViewSet.None) return PickTowerDoorRules.NoViewsText;
                if (_host.OtherRequestWaiting) return OtherRequestText;
                if (!_host.HasDrawing) return NoDrawingText;
                return null;
            }
        }

        public bool IsWaiting => _request.HasValue;

        /// <summary>
        /// «Insertar en el dibujo…»: the section and the sheet of the views chosen, the very views the preview shows, go to the door. With a
        /// tower of the drawing opened (Lote 5, D-40) it inserts ANOTHER tower: if the page keeps the name of the one opened, the new one gets the
        /// automatic name, so two towers never share it.
        /// </summary>
        public void Insert()
        {
            if (!CanInsert) return;
            var section = _section;
            var sheet = SheetToInsert;
            if (IsEditingTower && string.Equals((section.Name ?? string.Empty).Trim(), (_openedName ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase))
            {
                section = section with { Name = string.Empty };
                var set = IncludedViews;
                sheet = PickTowerSheetBuilder.Arrange(section, PickTowerSheetBuilder.Views(section).Where(v => (set & PickTowerSheetBuilder.SetOf(v.View)) != 0));
            }

            var refusal = _host.RequestInsert(section, sheet);
            if (refusal != null) SetStatus(refusal, failed: true, report: string.Empty, unitsWarned: false);
            RaiseInsert();
        }

        // ------------------------------------------------------------------ Lote 5: a tower of the drawing opened in the page

        /// <summary>A tower of the drawing is opened in the page (D-37).</summary>
        public bool IsEditingTower => _openedRackId != null;

        /// <summary>The band of the page while a tower is opened.</summary>
        public string EditingText => IsEditingTower ? PickTowerEditRules.EditingText(_openedName) : string.Empty;

        /// <summary>The identity of the tower opened, or null.</summary>
        public string OpenedRackId => _openedRackId;

        /// <summary>The name of the tower opened, as the drawing has it, or null.</summary>
        public string OpenedName => _openedName;

        internal SessionId? OpenedSession => _openedSession;

        /// <summary>The page changed since it was loaded, inserted or written.</summary>
        public bool IsDirty => _dirty;

        /// <summary>
        /// Why a tower of the drawing does not open in the page now (D-37), or null: a request waits, or the page has changes not written (of the
        /// tower opened, or a section not inserted). Opening the same tower again with no change only reads it again.
        /// </summary>
        internal string OpenRefusal()
        {
            if (_request.HasValue) return WaitingText;
            if (!_dirty) return null;
            return IsEditingTower ? PickTowerEditRules.UnwrittenText(_openedName) : UnsavedNewText;
        }

        public bool CanUpdate => IsEditingTower && UpdateRefusal == null;

        public string UpdateReason => IsEditingTower ? UpdateRefusal ?? string.Empty : string.Empty;

        public bool HasUpdateReason => UpdateReason.Length > 0;

        private string UpdateRefusal
        {
            get
            {
                if (!IsEditingTower) return null;
                if (!_host.HasInsertDoor) return NoDoorText;
                if (_request.HasValue) return WaitingText;
                if (Levels.Count == 0) return NoLevelsText;
                if (_views.Count == 0) return FixFirstUpdateText;
                if (_host.OtherRequestWaiting) return OtherRequestText;
                if (!_openedSession.HasValue || !_host.IsPresented(_openedSession.Value)) return PickTowerEditRules.OtherDrawingOfText(_openedName);
                return null;
            }
        }

        /// <summary>«Actualizar en el dibujo» (D-38): the section of the page goes to the door, for the tower opened.</summary>
        public void UpdateTower()
        {
            if (!CanUpdate) return;
            var refusal = _host.RequestTowerUpdate(_openedSession.Value, _openedRackId, _section);
            if (refusal != null) SetStatus(refusal, failed: true, report: string.Empty, unitsWarned: false);
            RaiseInsert();
        }

        /// <summary>
        /// «Dejar de editarla»: the page lets the tower go and keeps the section, as a new tower; the drawing does not change. Its changes stay
        /// not written (review of Lote 5): another tower still does not open over them until they are inserted or «Volver al ejemplo».
        /// </summary>
        public void StopEditing()
        {
            if (!IsEditingTower || _request.HasValue) return;
            LetGo();
            SetStatus(string.Empty, failed: false, report: string.Empty, unitsWarned: false);
            RaiseInsert();
        }

        /// <summary>«Dejar de editarla» and «Volver al ejemplo» are off while a request waits (review of Lote 5).</summary>
        public bool CanLetGo => !_request.HasValue;

        /// <summary>The answer of the last read of a tower (for RACKEDITAR, which says what the read did); null while a read waits.</summary>
        internal PickTowerDesignRead LastRead => _lastRead;

        private void LetGo()
        {
            _openedRackId = null;
            _openedSession = null;
            _openedName = null;
            RaiseEditing();
        }

        /// <summary>What the page and the window say while the one request of the page waits.</summary>
        internal string WaitingText =>
            _operation == PickTowerOperation.Read ? PickTowerEditRules.ReadingText
            : _operation == PickTowerOperation.Update ? (_taken ? PickTowerEditRules.UpdateTakenText : PickTowerEditRules.UpdateWaitingText)
            : _taken ? PickTowerDoorRules.TakenText : PickTowerDoorRules.WaitingText;

        /// <summary>What the page says when its request stops waiting («Dejar de esperar») or its drawing is closed.</summary>
        internal string StoppedText(bool drawingClosed) =>
            _operation == PickTowerOperation.Read
                ? (drawingClosed ? "Se cerró el dibujo de la torre: no se abrió." : "Se dejó de esperar a AutoCAD: la torre no se abrió.")
            : _operation == PickTowerOperation.Update
                ? (drawingClosed ? "Se cerró el dibujo de la torre: no se escribió." : "Se dejó de esperar a AutoCAD: si la orden llega a correr, no escribirá nada. La página sigue con sus cambios.")
            : drawingClosed ? PickTowerDoorRules.DrawingClosedText : PickTowerDoorRules.StoppedText;

        /// <summary>The drawing of the tower opened was closed: the page lets it go and keeps the section, as a new tower.</summary>
        internal void OpenedDrawingClosed()
        {
            if (!IsEditingTower) return;
            LetGo();
            SetStatus("Se cerró el dibujo de la torre que estaba abierta: la página sigue con su corte, como una torre nueva.", failed: false,
                report: string.Empty, unitsWarned: false);
            RaiseEditing();
            RaiseInsert();
        }

        public void GoHome() => _host.GoHome();

        /// <summary>Shown: the page keeps what was typed; it only says again whether «Insertar en el dibujo…» can go.</summary>
        public void Shown() => RaiseInsert();

        internal void HostChanged() => RaiseInsert();

        /// <summary>Runs a gesture of the view; a failure is said by the window and the page keeps working.</summary>
        public void Contained(Action interaction)
        {
            try
            {
                interaction?.Invoke();
            }
            catch (Exception ex)
            {
                _host.ShowError(ex);
            }
        }

        // ------------------------------------------------------------------ what the window tells the page

        internal void InsertWaiting(long requestId) => RequestWaiting(requestId, PickTowerOperation.Insert);

        /// <summary>Lote 5: the one request of the page waits (an insertion, a read or an update).</summary>
        internal void RequestWaiting(long requestId, PickTowerOperation operation)
        {
            _request = requestId;
            _operation = operation;
            _taken = false;
            _editsAtRequest = _edits; // review of Lote 5: what is typed while it waits is not what was sent
            if (operation == PickTowerOperation.Read) _lastRead = null;
            SetStatus(string.Empty, failed: false, report: string.Empty, unitsWarned: false);
            RaiseInsert();
        }

        internal void InsertTaken(long requestId)
        {
            if (_request != requestId) return;
            _taken = true;
            RaiseInsert();
        }

        internal void InsertAnswered(PickTowerInserted answer)
        {
            if (answer == null || _request != answer.RequestId || _operation != PickTowerOperation.Insert) return;
            _request = null;
            _taken = false;
            // Lote 5: a section inserted is written; with a tower opened, what is not written is still its own change; and what was typed
            // while AutoCAD inserted is not written either (review of Lote 5).
            if (answer.Inserted && !IsEditingTower && _dirty && _edits == _editsAtRequest)
            {
                _dirty = false;
                OnPropertyChanged(nameof(IsDirty));
            }

            SetStatus(answer.Message ?? string.Empty, answer.Failed, answer.Report ?? string.Empty, answer.UnitsWarned);
            RaiseInsert();
        }

        /// <summary>Lote 5 (D-37): the read of a tower answered: it opens in the page with its section and name, or the page says why not.</summary>
        internal void ReadAnswered(PickTowerDesignRead read, SessionId session)
        {
            if (read == null || _request != read.RequestId || _operation != PickTowerOperation.Read) return;
            _request = null;
            _taken = false;
            _lastRead = read;
            if (read.Opens && read.Section != null && _edits != _editsAtRequest)
            {
                // Review of Lote 5: the page changed while AutoCAD read: the tower is not loaded over those changes.
                _lastRead = PickTowerDesignRead.Refused(read.RequestId, read.RackId, read.Name, PickTowerEditRules.ChangedWhileReadingText);
                SetStatus(PickTowerEditRules.ChangedWhileReadingText, failed: true, report: string.Empty, unitsWarned: false);
            }
            else if (read.Opens && read.Section != null)
            {
                _openedRackId = read.RackId;
                _openedSession = session;
                _openedName = read.Name;
                Load(read.Section);
                SetStatus(string.Empty, failed: false, report: string.Empty, unitsWarned: false);
            }
            else
            {
                // Review of Lote 5: the tower opened is no longer a tower of the drawing: the page lets it go (its section stays, not written).
                if (IsEditingTower && string.Equals(read.RackId, _openedRackId, StringComparison.OrdinalIgnoreCase) && session == _openedSession
                    && (read.Reason == PickTowerEditRules.GoneText || read.Reason == PickTowerEditRules.NotATowerText))
                    LetGo();
                SetStatus(read.Reason ?? string.Empty, failed: true, report: string.Empty, unitsWarned: false);
            }

            RaiseEditing();
            RaiseInsert();
        }

        /// <summary>
        /// Lote 5 (D-38): the update answered. Written: the tower has the name it was written with, and the page is written unless it was
        /// changed while AutoCAD wrote it (that change stays to write). Not written: the page keeps its changes and says why.
        /// </summary>
        internal void UpdateAnswered(PickTowerUpdated answer)
        {
            if (answer == null || _request != answer.RequestId || _operation != PickTowerOperation.Update) return;
            _request = null;
            _taken = false;
            if (answer.Written)
            {
                if (!string.IsNullOrWhiteSpace(answer.RackName)) _openedName = answer.RackName.Trim();
                if (_edits == _editsAtRequest)
                {
                    if (!string.Equals(_nameText, _openedName, StringComparison.Ordinal))
                    {
                        _nameText = _openedName ?? string.Empty;
                        OnPropertyChanged(nameof(NameText));
                        Recompute();
                    }

                    _dirty = false;
                    OnPropertyChanged(nameof(IsDirty));
                }
            }

            SetStatus(answer.Message ?? string.Empty, failed: !answer.Written, report: string.Empty, unitsWarned: false);
            RaiseEditing();
            RaiseInsert();
        }

        internal void InsertStopped(string text)
        {
            _request = null;
            _taken = false;
            if (!string.IsNullOrEmpty(text)) SetStatus(text, failed: false, report: string.Empty, unitsWarned: false);
            RaiseInsert();
        }

        // ------------------------------------------------------------------ the answer, as the page shows it

        public string StatusText => _status;

        public bool HasStatus => _status.Length > 0;

        public bool StatusFailed => _statusFailed;

        public string ReportText => _report;

        public bool HasReport => _report.Length > 0;

        public string UnitsText => _unitsWarned ? PickTowerDoorRules.UnitsText : string.Empty;

        public bool HasUnitsNotice => _unitsWarned;

        private void SetStatus(string status, bool failed, string report, bool unitsWarned)
        {
            _status = (status ?? string.Empty).Trim();
            _statusFailed = failed && _status.Length > 0;
            _report = (report ?? string.Empty).Trim();
            _unitsWarned = unitsWarned;
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(HasStatus));
            OnPropertyChanged(nameof(StatusFailed));
            OnPropertyChanged(nameof(ReportText));
            OnPropertyChanged(nameof(HasReport));
            OnPropertyChanged(nameof(UnitsText));
            OnPropertyChanged(nameof(HasUnitsNotice));
        }

        private void RaiseInsert()
        {
            OnPropertyChanged(nameof(CanInsert));
            OnPropertyChanged(nameof(InsertReason));
            OnPropertyChanged(nameof(HasInsertReason));
            OnPropertyChanged(nameof(IsWaiting));
            OnPropertyChanged(nameof(CanUpdate));
            OnPropertyChanged(nameof(UpdateReason));
            OnPropertyChanged(nameof(HasUpdateReason));
            OnPropertyChanged(nameof(CanLetGo));
        }

        private void RaiseEditing()
        {
            OnPropertyChanged(nameof(IsEditingTower));
            OnPropertyChanged(nameof(EditingText));
            OnPropertyChanged(nameof(OpenedRackId));
            OnPropertyChanged(nameof(OpenedName));
            OnPropertyChanged(nameof(IsDirty));
        }
    }
}
