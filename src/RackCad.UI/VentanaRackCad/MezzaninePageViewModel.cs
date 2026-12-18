using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Shared.Access;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-78 (Lote 2): what the page «Mezzanine» needs of the window: whether there is a door and a drawing, whether another request waits, the
    /// request of the insertion (it answers a refusal, or null when the request waits), going back to «Nuevo» and showing a failure.
    /// </summary>
    internal interface IMezzaninePageHost
    {
        bool HasInsertDoor { get; }

        bool HasDrawing { get; }

        bool OtherRequestWaiting { get; }

        /// <summary>I-78 Lote 3: the drawing the window presents (a block of the page belongs to one drawing).</summary>
        SessionId? PresentedSession { get; }

        /// <summary>
        /// A request of the door: «Insertar en el dibujo…», «Traer del dibujo…» (no drawing) or «Actualizar en el dibujo» (the drawing and
        /// the block the page is tied to). It answers a refusal, or null when the request waits.
        /// </summary>
        string Request(MezzanineDoorAction action, MezzanineDrawing drawing, string targetBlock, Guid targetDesign);

        void GoHome();

        void ShowError(Exception exception);
    }

    /// <summary>I-78 (Lote 2): one choice of a list of the page: its value and its name.</summary>
    public sealed record MezzanineOption<T>(T Value, string Label)
    {
        public override string ToString() => Label;
    }

    /// <summary>
    /// I-78 (Lote 2): one row of the table of accesses: its type, its side, its position and its width as texts, and what is wrong in it.
    /// Every change goes back to the page, which reads the whole floor again.
    /// </summary>
    public sealed class MezzanineAccessRow : ObservableObject
    {
        private readonly Action _changed;
        private int _number;
        private MezzanineOption<MezzanineAccessType> _type;
        private MezzanineOption<MezzanineSide> _side;
        private string _offsetText;
        private string _widthText;
        private string _errorText = string.Empty;

        internal MezzanineAccessRow(MezzanineAccess access, Action changed)
        {
            _changed = changed;
            access ??= MezzanineExample.NewAccess(MezzanineAccessType.Stair);
            _type = MezzaninePageViewModel.OptionOf(access.Type);
            _side = MezzaninePageViewModel.OptionOf(access.Side);
            _offsetText = AccessNumbers.Field(access.Offset);
            _widthText = AccessNumbers.Field(access.Width);
        }

        /// <summary>The number of the row, 1 for the first; the findings of the rules carry it.</summary>
        public int Number
        {
            get => _number;
            internal set
            {
                if (SetProperty(ref _number, value)) OnPropertyChanged(nameof(NumberText));
            }
        }

        public string NumberText => _number.ToString(System.Globalization.CultureInfo.InvariantCulture);

        public IReadOnlyList<MezzanineOption<MezzanineAccessType>> Types => MezzaninePageViewModel.AccessTypes;

        public IReadOnlyList<MezzanineOption<MezzanineSide>> Sides => MezzaninePageViewModel.Sides;

        public MezzanineOption<MezzanineAccessType> Type
        {
            get => _type;
            set
            {
                if (value == null || Equals(_type, value)) return;
                // A width still at the default of the old type takes the default of the new one; one the user typed stays.
                var oldDefault = AccessNumbers.Plain(MezzanineExample.NewAccess(_type?.Value ?? MezzanineAccessType.Stair).Width);
                _type = value;
                OnPropertyChanged();
                if ((_widthText ?? string.Empty).Trim() == oldDefault)
                {
                    _widthText = AccessNumbers.Plain(MezzanineExample.NewAccess(value.Value).Width);
                    OnPropertyChanged(nameof(WidthText));
                }

                _changed?.Invoke();
            }
        }

        public MezzanineOption<MezzanineSide> Side
        {
            get => _side;
            set
            {
                if (value == null || Equals(_side, value)) return;
                _side = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(OffsetHint));
                _changed?.Invoke();
            }
        }

        /// <summary>Where the position is measured from on its side: «desde la izquierda» or «desde el frente».</summary>
        public string OffsetHint => MezzanineText.OffsetFrom(_side?.Value ?? MezzanineSide.Front);

        public string OffsetText
        {
            get => _offsetText;
            set => Set(ref _offsetText, value ?? string.Empty);
        }

        public string WidthText
        {
            get => _widthText;
            set => Set(ref _widthText, value ?? string.Empty);
        }

        /// <summary>What is wrong in this row (the fields that are not numbers, then the errors of the rules about this access).</summary>
        public string ErrorText
        {
            get => _errorText;
            internal set
            {
                if (SetProperty(ref _errorText, value ?? string.Empty)) OnPropertyChanged(nameof(HasError));
            }
        }

        public bool HasError => _errorText.Length > 0;

        /// <summary>The access of this row, or null with the reason when a field is not a number.</summary>
        internal MezzanineAccess Read(out string problem)
        {
            var problems = new List<string>();
            if (!AccessNumbers.TryParseLength(_offsetText, out var offset)) problems.Add("la posición no es un número");
            if (!AccessNumbers.TryParseLength(_widthText, out var width)) problems.Add("el ancho no es un número");
            if (problems.Count > 0)
            {
                problem = "Acceso " + _number + ": " + string.Join("; ", problems) + ".";
                return null;
            }

            problem = null;
            return new MezzanineAccess(_type?.Value ?? MezzanineAccessType.Stair, _side?.Value ?? MezzanineSide.Front, offset, width);
        }

        private void Set(ref string field, string value, [System.Runtime.CompilerServices.CallerMemberName] string name = null)
        {
            if (field == value) return;
            field = value;
            OnPropertyChanged(name);
            _changed?.Invoke();
        }
    }

    /// <summary>
    /// I-78 (Lote 2): «Nuevo › Mezzanine», the page of the window that describes a rectangular mezzanine floor: its fields and its table of
    /// accesses as texts, read on every change into a <see cref="MezzanineFloor"/>; the findings of <see cref="MezzanineRules"/>; and, when
    /// the floor has no error, its drawing (<see cref="MezzanineDrawing"/>): the list of pieces and the plan, which the preview draws and
    /// «Insertar en el dibujo…» hands to AutoCAD (RACKMEZZANINEINSERTAR) as a loose block. I-78 Lote 3 (ADR-0074): that block keeps the
    /// design; «Traer del dibujo…» (RACKMEZZANINEABRIR) brings the design of a mezzanine of the drawing to the page, and the page stays tied
    /// to the block it inserted or brought, in its drawing, so «Actualizar en el dibujo» (RACKMEZZANINEACTUALIZAR) redraws it in place.
    /// I-78 Lote 4 (ADR-0075): the block is a mezzanine of the drawing, a rack with its name, in the list of the window and in the BOM.
    /// </summary>
    public sealed class MezzaninePageViewModel : ObservableObject
    {
        public const string IntroText =
            "Describe un piso de mezzanine rectangular: su tamaño y su altura, de qué es el piso, qué lo sostiene, qué lados llevan barandal y por "
            + "dónde se sube. La página revisa la norma (barandal, escalera y escala marina), cuenta las piezas y dibuja la planta. «Insertar en el "
            + "dibujo…» pide el punto en AutoCAD y dibuja la planta; el mezzanine queda como un rack del dibujo, con su nombre, en la lista de la "
            + "ventana y en el BOM; un «U» lo deshace. Las medidas van en "
            + "pulgadas. No se dimensionan perfiles ni se revisan cargas.";

        public const string NoDoorText = "Aquí no se puede escribir el dibujo.";

        public const string NoDrawingText = "Abre o crea un dibujo para insertar el mezzanine.";

        public const string FixFirstText = "Corrige lo marcado en rojo para poder insertar el mezzanine.";

        public const string OtherRequestText =
            "La ventana espera otra respuesta de AutoCAD: cuando termine, vuelve a pulsar «Insertar en el dibujo…».";

        public const string NotLinkedText = "Para actualizar, trae un mezzanine con «Traer del dibujo…» o inserta uno.";

        public const string FixFirstUpdateText = "Corrige lo marcado en rojo para poder actualizar el mezzanine.";

        public const string OtherRequestUpdateText =
            "La ventana espera otra respuesta de AutoCAD: cuando termine, vuelve a pulsar «Actualizar en el dibujo».";

        /// <summary>«Volver al ejemplo» while AutoCAD answered: the answer is said, but the page keeps the example and is tied to nothing.</summary>
        public const string ResetDuringRequestText =
            "Volviste al ejemplo mientras AutoCAD respondía: la página sigue con el ejemplo y no quedó ligada a ningún bloque.";

        public const string OtherDrawingLinkText = "La página está ligada a un mezzanine de otro dibujo: vuelve a ese dibujo, o trae uno de este.";

        public static IReadOnlyList<MezzanineOption<MezzanineAccessType>> AccessTypes { get; } =
            new[] { MezzanineAccessType.Stair, MezzanineAccessType.PalletGate, MezzanineAccessType.Ladder, MezzanineAccessType.Opening }
                .Select(t => new MezzanineOption<MezzanineAccessType>(t, MezzanineText.Access(t))).ToArray();

        public static IReadOnlyList<MezzanineOption<MezzanineSide>> Sides { get; } =
            MezzanineText.Sides.Select(s => new MezzanineOption<MezzanineSide>(s, MezzanineText.Side(s))).ToArray();

        public static IReadOnlyList<MezzanineOption<MezzanineDeckType>> Decks { get; } =
            new[] { MezzanineDeckType.Grating, MezzanineDeckType.SteelDeckBoard, MezzanineDeckType.Board }
                .Select(d => new MezzanineOption<MezzanineDeckType>(d, MezzanineText.Deck(d))).ToArray();

        public static IReadOnlyList<MezzanineOption<MezzanineSupport>> Supports { get; } =
            new[] { MezzanineSupport.OnRacks, MezzanineSupport.Structural }
                .Select(s => new MezzanineOption<MezzanineSupport>(s, MezzanineText.Support(s))).ToArray();

        public static MezzanineOption<MezzanineAccessType> OptionOf(MezzanineAccessType type) => AccessTypes.FirstOrDefault(o => o.Value == type) ?? AccessTypes[0];

        public static MezzanineOption<MezzanineSide> OptionOf(MezzanineSide side) => Sides.FirstOrDefault(o => o.Value == side) ?? Sides[0];

        public static MezzanineOption<MezzanineDeckType> OptionOf(MezzanineDeckType deck) => Decks.FirstOrDefault(o => o.Value == deck) ?? Decks[0];

        public static MezzanineOption<MezzanineSupport> OptionOf(MezzanineSupport support) => Supports.FirstOrDefault(o => o.Value == support) ?? Supports[0];

        private readonly IMezzaninePageHost _host;
        private string _nameText;
        private string _lengthText;
        private string _widthText;
        private string _elevationText;
        private MezzanineOption<MezzanineDeckType> _deck;
        private string _panelLengthText;
        private string _panelWidthText;
        private MezzanineOption<MezzanineSupport> _support;
        private string _columnSpanXText;
        private string _columnSpanYText;
        private string _joistSpacingText;
        private bool _guardrailFront;
        private bool _guardrailRight;
        private bool _guardrailBack;
        private bool _guardrailLeft;
        private string _postSpacingText;
        private string _maxRiserText;
        private string _treadText;
        private bool _loading;

        private MezzanineFloor _floor;
        private MezzanineDrawing _drawing;
        private IReadOnlyList<string> _errors = Array.Empty<string>();
        private IReadOnlyList<string> _warnings = Array.Empty<string>();

        private long? _request;
        private MezzanineDoorAction _requestAction;
        private bool _taken;
        private string _linkedBlock;
        private Guid _linkedDesign;
        private SessionId? _linkedSession;
        private bool _unlinkedDuringRequest;
        private string _status = string.Empty;
        private bool _statusFailed;
        private string _report = string.Empty;
        private bool _unitsWarned;

        internal MezzaninePageViewModel(IMezzaninePageHost host)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            Accesses = new ObservableCollection<MezzanineAccessRow>();
            Load(MezzanineExample.Create());
        }

        // ------------------------------------------------------------------ the fields of the floor

        public string NameText
        {
            get => _nameText;
            set => SetField(ref _nameText, value);
        }

        public string LengthText
        {
            get => _lengthText;
            set => SetField(ref _lengthText, value);
        }

        public string WidthText
        {
            get => _widthText;
            set => SetField(ref _widthText, value);
        }

        public string ElevationText
        {
            get => _elevationText;
            set => SetField(ref _elevationText, value);
        }

        public MezzanineOption<MezzanineDeckType> Deck
        {
            get => _deck;
            set => SetChoice(ref _deck, value);
        }

        public string PanelLengthText
        {
            get => _panelLengthText;
            set => SetField(ref _panelLengthText, value);
        }

        public string PanelWidthText
        {
            get => _panelWidthText;
            set => SetField(ref _panelWidthText, value);
        }

        public MezzanineOption<MezzanineSupport> Support
        {
            get => _support;
            set
            {
                if (SetChoice(ref _support, value)) OnPropertyChanged(nameof(IsStructural));
            }
        }

        /// <summary>The fields of the structure show only with «Estructura propia».</summary>
        public bool IsStructural => _support?.Value == MezzanineSupport.Structural;

        public string ColumnSpanXText
        {
            get => _columnSpanXText;
            set => SetField(ref _columnSpanXText, value);
        }

        public string ColumnSpanYText
        {
            get => _columnSpanYText;
            set => SetField(ref _columnSpanYText, value);
        }

        public string JoistSpacingText
        {
            get => _joistSpacingText;
            set => SetField(ref _joistSpacingText, value);
        }

        public bool GuardrailFront
        {
            get => _guardrailFront;
            set => SetFlag(ref _guardrailFront, value);
        }

        public bool GuardrailRight
        {
            get => _guardrailRight;
            set => SetFlag(ref _guardrailRight, value);
        }

        public bool GuardrailBack
        {
            get => _guardrailBack;
            set => SetFlag(ref _guardrailBack, value);
        }

        public bool GuardrailLeft
        {
            get => _guardrailLeft;
            set => SetFlag(ref _guardrailLeft, value);
        }

        public string PostSpacingText
        {
            get => _postSpacingText;
            set => SetField(ref _postSpacingText, value);
        }

        public string MaxRiserText
        {
            get => _maxRiserText;
            set => SetField(ref _maxRiserText, value);
        }

        public string TreadText
        {
            get => _treadText;
            set => SetField(ref _treadText, value);
        }

        public IReadOnlyList<MezzanineOption<MezzanineDeckType>> DeckOptions => Decks;

        public IReadOnlyList<MezzanineOption<MezzanineSupport>> SupportOptions => Supports;

        /// <summary>The accesses: stairs, pallet gates, ladders and openings, each on its side.</summary>
        public ObservableCollection<MezzanineAccessRow> Accesses { get; }

        /// <summary>«Agregar acceso»: a stair at the front, after the last access of the front (or at its start when it does not fit).</summary>
        public void AddAccess()
        {
            var access = MezzanineExample.NewAccess(MezzanineAccessType.Stair);
            var front = Accesses.Select(r => r.Read(out _)).Where(a => a != null && a.Side == MezzanineSide.Front).ToList();
            var after = front.Count == 0 ? 0 : front.Max(a => a.Offset + a.Width);
            var length = AccessNumbers.TryParseLength(_lengthText, out var l) ? l : 0;
            access = access with { Offset = after + access.Width <= length ? after : 0 };
            Accesses.Add(new MezzanineAccessRow(access, Recompute));
            Recompute();
        }

        /// <summary>«Quitar» of a row.</summary>
        public void RemoveAccess(MezzanineAccessRow row)
        {
            if (row == null || !Accesses.Remove(row)) return;
            Recompute();
        }

        /// <summary>«Volver al ejemplo»: the generic floor the page starts with; the page is no longer tied to a block.</summary>
        public void ResetExample()
        {
            Unlink();
            Load(MezzanineExample.Create());
        }

        // ------------------------------------------------------------------ what the page reads

        /// <summary>The floor the fields describe; null while a field is not a number.</summary>
        public MezzanineFloor Floor => _floor;

        /// <summary>The drawing of the floor (layout, list of pieces and plan); null while it has an error.</summary>
        public MezzanineDrawing Drawing => _drawing;

        public bool HasDrawing => _drawing != null;

        /// <summary>What stops the insertion: the fields that are not numbers and the errors of the rules.</summary>
        public IReadOnlyList<string> Errors => _errors;

        public bool HasErrors => _errors.Count > 0;

        /// <summary>What the rules only say.</summary>
        public IReadOnlyList<string> Warnings => _warnings;

        public bool HasWarnings => _warnings.Count > 0;

        /// <summary>The list of pieces, one line each: «Barandal · Postes: 24 (a no más de 72")».</summary>
        public IReadOnlyList<string> TakeoffLines => _drawing?.Takeoff.Select(l => l.Text).ToArray() ?? Array.Empty<string>();

        // Every change of a field or a row: read the floor, check it and lay it out when it has no error.
        internal void Recompute()
        {
            if (_loading) return;
            var errors = new List<string>();
            var warnings = new List<string>();
            for (var i = 0; i < Accesses.Count; i++) Accesses[i].Number = i + 1;

            var name = (_nameText ?? string.Empty).Trim();
            var length = Length(_lengthText, "Largo", errors);
            var width = Length(_widthText, "Ancho", errors);
            var elevation = Length(_elevationText, "Altura del piso", errors);
            var panelLength = Length(_panelLengthText, "Largo del panel", errors);
            var panelWidth = Length(_panelWidthText, "Ancho del panel", errors);
            var structural = _support?.Value == MezzanineSupport.Structural;
            // The fields of the structure are read only when they show: hidden, a wrong text in them stops nothing.
            var spanX = structural ? Length(_columnSpanXText, "Claro entre columnas a lo largo", errors) : 0;
            var spanY = structural ? Length(_columnSpanYText, "Claro entre columnas a lo ancho", errors) : 0;
            var joists = structural ? Length(_joistSpacingText, "Separación de vigas secundarias", errors) : 0;
            var posts = Length(_postSpacingText, "Separación de postes", errors);
            var riser = Length(_maxRiserText, "Peralte máximo", errors);
            var tread = Length(_treadText, "Huella", errors);

            var accesses = new List<MezzanineAccess>();
            var rowProblems = new Dictionary<int, List<string>>();
            foreach (var row in Accesses)
            {
                var access = row.Read(out var problem);
                if (access == null)
                {
                    errors.Add(problem);
                    rowProblems[row.Number] = new List<string> { problem };
                }
                else accesses.Add(access);
            }

            MezzanineFloor floor = null;
            if (errors.Count == 0)
            {
                floor = new MezzanineFloor(name, length, width, elevation, _deck?.Value ?? MezzanineDeckType.Grating, panelLength, panelWidth,
                    _support?.Value ?? MezzanineSupport.OnRacks, spanX, spanY, joists,
                    _guardrailFront, _guardrailRight, _guardrailBack, _guardrailLeft, posts, riser, tread, accesses);
                foreach (var issue in MezzanineRules.Check(floor))
                {
                    (issue.IsError ? errors : warnings).Add(issue.Text);
                    if (!issue.IsError || !issue.Row.HasValue) continue;
                    if (!rowProblems.TryGetValue(issue.Row.Value, out var list)) rowProblems[issue.Row.Value] = list = new List<string>();
                    list.Add(issue.Text);
                }
            }

            foreach (var row in Accesses)
                row.ErrorText = rowProblems.TryGetValue(row.Number, out var list) ? string.Join(" ", list) : string.Empty;

            _floor = floor;
            _errors = errors;
            _warnings = warnings;
            _drawing = floor != null && errors.Count == 0 ? MezzanineDrawing.Of(floor) : null;

            OnPropertyChanged(nameof(Floor));
            OnPropertyChanged(nameof(Drawing));
            OnPropertyChanged(nameof(HasDrawing));
            OnPropertyChanged(nameof(Errors));
            OnPropertyChanged(nameof(HasErrors));
            OnPropertyChanged(nameof(Warnings));
            OnPropertyChanged(nameof(HasWarnings));
            OnPropertyChanged(nameof(TakeoffLines));
            RaiseInsert();
        }

        private void Load(MezzanineFloor floor)
        {
            _loading = true;
            try
            {
                SetText(ref _nameText, floor.Name, nameof(NameText));
                SetText(ref _lengthText, AccessNumbers.Field(floor.Length), nameof(LengthText));
                SetText(ref _widthText, AccessNumbers.Field(floor.Width), nameof(WidthText));
                SetText(ref _elevationText, AccessNumbers.Field(floor.Elevation), nameof(ElevationText));
                _deck = OptionOf(floor.Deck);
                OnPropertyChanged(nameof(Deck));
                SetText(ref _panelLengthText, AccessNumbers.Field(floor.PanelLength), nameof(PanelLengthText));
                SetText(ref _panelWidthText, AccessNumbers.Field(floor.PanelWidth), nameof(PanelWidthText));
                _support = OptionOf(floor.Support);
                OnPropertyChanged(nameof(Support));
                OnPropertyChanged(nameof(IsStructural));
                SetText(ref _columnSpanXText, AccessNumbers.Field(floor.ColumnSpanX), nameof(ColumnSpanXText));
                SetText(ref _columnSpanYText, AccessNumbers.Field(floor.ColumnSpanY), nameof(ColumnSpanYText));
                SetText(ref _joistSpacingText, AccessNumbers.Field(floor.JoistSpacing), nameof(JoistSpacingText));
                _guardrailFront = floor.GuardrailFront;
                _guardrailRight = floor.GuardrailRight;
                _guardrailBack = floor.GuardrailBack;
                _guardrailLeft = floor.GuardrailLeft;
                OnPropertyChanged(nameof(GuardrailFront));
                OnPropertyChanged(nameof(GuardrailRight));
                OnPropertyChanged(nameof(GuardrailBack));
                OnPropertyChanged(nameof(GuardrailLeft));
                SetText(ref _postSpacingText, AccessNumbers.Field(floor.PostSpacing), nameof(PostSpacingText));
                SetText(ref _maxRiserText, AccessNumbers.Field(floor.StairMaxRiser), nameof(MaxRiserText));
                SetText(ref _treadText, AccessNumbers.Field(floor.StairTread), nameof(TreadText));
                Accesses.Clear();
                foreach (var access in floor.AccessesOrEmpty) Accesses.Add(new MezzanineAccessRow(access, Recompute));
            }
            finally
            {
                _loading = false;
            }

            Recompute();
        }

        private static double Length(string text, string what, List<string> problems)
        {
            if (AccessNumbers.TryParseLength(text, out var value)) return value;
            problems.Add(what + ": escribe una medida en pulgadas.");
            return 0;
        }

        private void SetField(ref string field, string value, [System.Runtime.CompilerServices.CallerMemberName] string name = null)
        {
            value ??= string.Empty;
            if (field == value) return;
            field = value;
            OnPropertyChanged(name);
            Recompute();
        }

        private bool SetChoice<T>(ref MezzanineOption<T> field, MezzanineOption<T> value, [System.Runtime.CompilerServices.CallerMemberName] string name = null)
        {
            if (value == null || Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(name);
            Recompute();
            return true;
        }

        private void SetFlag(ref bool field, bool value, [System.Runtime.CompilerServices.CallerMemberName] string name = null)
        {
            if (field == value) return;
            field = value;
            OnPropertyChanged(name);
            Recompute();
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
                if (_request.HasValue) return MezzanineDoorRules.WaitingTextOf(_requestAction, _taken);
                if (_drawing == null) return FixFirstText;
                if (_host.OtherRequestWaiting) return OtherRequestText;
                if (!_host.HasDrawing) return NoDrawingText;
                return null;
            }
        }

        public bool IsWaiting => _request.HasValue;

        /// <summary>«Insertar en el dibujo…»: the drawing the preview shows goes to the door.</summary>
        public void Insert()
        {
            if (!CanInsert) return;
            Ask(MezzanineDoorAction.Insert, _drawing, null);
        }

        // ------------------------------------------------------------------ I-78 Lote 3: «Traer del dibujo…» y «Actualizar en el dibujo»

        /// <summary>«Traer del dibujo…» can go: a door, a drawing, and nothing that waits. It needs no valid floor: it replaces it.</summary>
        public bool CanBring => _host.HasInsertDoor && !_request.HasValue && !_host.OtherRequestWaiting && _host.HasDrawing;

        /// <summary>«Traer del dibujo…»: AutoCAD asks to pick a mezzanine and its design comes to the page.</summary>
        public void Bring()
        {
            if (!CanBring) return;
            Ask(MezzanineDoorAction.Open, null, null);
        }

        /// <summary>The block the page is tied to: the one it inserted or brought last; empty when none.</summary>
        public string LinkedBlock => _linkedBlock ?? string.Empty;

        public bool IsLinked => !string.IsNullOrEmpty(_linkedBlock);

        /// <summary>What the page says of its block: «Ligada al bloque «X» del dibujo.».</summary>
        public string LinkText => IsLinked ? "Ligada al bloque «" + _linkedBlock + "» del dibujo." : string.Empty;

        public bool CanUpdate => UpdateRefusal == null;

        public string UpdateReason => IsLinked ? UpdateRefusal ?? string.Empty : string.Empty;

        public bool HasUpdateReason => UpdateReason.Length > 0;

        private string UpdateRefusal
        {
            get
            {
                if (!_host.HasInsertDoor) return NoDoorText;
                if (!IsLinked) return NotLinkedText;
                if (_request.HasValue) return MezzanineDoorRules.WaitingTextOf(_requestAction, _taken);
                if (_drawing == null) return FixFirstUpdateText;
                if (_host.OtherRequestWaiting) return OtherRequestUpdateText;
                if (!Equals(_host.PresentedSession, _linkedSession)) return OtherDrawingLinkText; // no drawing presented included
                return null;
            }
        }

        /// <summary>«Actualizar en el dibujo»: the floor of the page redraws, in place, the block the page is tied to.</summary>
        public void UpdateInDrawing()
        {
            if (!CanUpdate) return;
            Ask(MezzanineDoorAction.Update, _drawing, _linkedBlock, _linkedDesign);
        }

        private void Ask(MezzanineDoorAction action, MezzanineDrawing drawing, string target, Guid design = default)
        {
            var refusal = _host.Request(action, drawing, target, design);
            if (refusal != null) SetStatus(refusal, failed: true, report: string.Empty, unitsWarned: false);
            RaiseInsert();
        }

        // Ties the page to a block that keeps a design; an answer without its block, its design or its drawing ties nothing.
        private void Link(string blockName, Guid design, SessionId? session)
        {
            if (string.IsNullOrWhiteSpace(blockName) || design == Guid.Empty || !session.HasValue) return;
            _linkedBlock = blockName;
            _linkedDesign = design;
            _linkedSession = session;
        }

        private void Unlink()
        {
            if (_request.HasValue) _unlinkedDuringRequest = true; // the answer that comes must not tie the page again
            _linkedBlock = null;
            _linkedDesign = Guid.Empty;
            _linkedSession = null;
            RaiseInsert();
        }

        /// <summary>The drawing the page's block belongs to; null when the page is tied to nothing.</summary>
        internal SessionId? LinkedSession => _linkedSession;

        /// <summary>The drawing of the page's block was closed: the page is tied to nothing (that block cannot come back in this window).</summary>
        internal void LinkedDrawingClosed() => Unlink();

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

        internal void InsertWaiting(long requestId, MezzanineDoorAction action = MezzanineDoorAction.Insert)
        {
            _request = requestId;
            _requestAction = action;
            _taken = false;
            _unlinkedDuringRequest = false;
            SetStatus(string.Empty, failed: false, report: string.Empty, unitsWarned: false);
            RaiseInsert();
        }

        internal void InsertTaken(long requestId)
        {
            if (_request != requestId) return;
            _taken = true;
            RaiseInsert();
        }

        /// <summary>
        /// The answer of the request that waits. A design brought from the drawing replaces the fields; a block inserted, brought or updated
        /// ties the page to it, in <paramref name="session"/>, the drawing of the request.
        /// </summary>
        internal void InsertAnswered(MezzanineInserted answer, SessionId? session = null)
        {
            if (answer == null || _request != answer.RequestId) return;
            _request = null;
            _taken = false;
            var message = answer.Message ?? string.Empty;
            if (_unlinkedDuringRequest)
            {
                // «Volver al ejemplo» came after the request: the user left that block; the answer is said and nothing more.
                if (answer.Action == MezzanineDoorAction.Open ? answer.Floor != null : answer.Inserted) message += " " + ResetDuringRequestText;
            }
            else if (answer.Action == MezzanineDoorAction.Open && answer.Floor != null)
            {
                Load(answer.Floor);
                Link(answer.BlockName, answer.Design, session);
            }
            else if (answer.Inserted && answer.Action != MezzanineDoorAction.Open)
            {
                Link(answer.BlockName, answer.Design, session);
            }

            _unlinkedDuringRequest = false;
            SetStatus(message, answer.Failed, answer.Report ?? string.Empty, answer.UnitsWarned);
            RaiseInsert();
        }

        internal void InsertStopped(string text)
        {
            _request = null;
            _taken = false;
            _unlinkedDuringRequest = false;
            if (!string.IsNullOrEmpty(text)) SetStatus(text, failed: false, report: string.Empty, unitsWarned: false);
            RaiseInsert();
        }

        // ------------------------------------------------------------------ the answer, as the page shows it

        public string StatusText => _status;

        public bool HasStatus => _status.Length > 0;

        public bool StatusFailed => _statusFailed;

        public string ReportText => _report;

        public bool HasReport => _report.Length > 0;

        public string UnitsText => _unitsWarned ? MezzanineDoorRules.UnitsText : string.Empty;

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
            OnPropertyChanged(nameof(CanBring));
            OnPropertyChanged(nameof(LinkedBlock));
            OnPropertyChanged(nameof(IsLinked));
            OnPropertyChanged(nameof(LinkText));
            OnPropertyChanged(nameof(CanUpdate));
            OnPropertyChanged(nameof(UpdateReason));
            OnPropertyChanged(nameof(HasUpdateReason));
        }
    }
}
