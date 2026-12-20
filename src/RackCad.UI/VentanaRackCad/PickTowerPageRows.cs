using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.PickTower;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 7): one number of the page «Torre de picking»: its name, the text of its box, what is wrong with it and, for a measure, its
    /// unit («in») and its meters. A text that is not a number changes nothing in the tower: the page says it and waits. Lote 8 (ADR-0079): once the
    /// variables of the drawing are read, its box is the one of a linkable field (<see cref="Linked"/>), as in the other editors.
    /// </summary>
    public sealed class PickTowerField : ObservableObject
    {
        private readonly Action<PickTowerField> _changed;
        private readonly int? _most;
        private readonly int _least;
        private readonly bool _isOptional;
        private string _text = string.Empty;
        private string _problem = string.Empty;
        private bool _isEnabled = true;
        private double? _automatic;
        private string _placeholder = string.Empty;
        private string _note = string.Empty;
        private SelectiveLinkedFieldItem _linked;

        private PickTowerField(string name, int? most, bool isOptional, string tip, Action<PickTowerField> changed, int least = 1)
        {
            Name = name;
            Tip = tip;
            _most = most;
            _least = least;
            _isOptional = isOptional;
            _changed = changed;
        }

        /// <summary>A measure in inches.</summary>
        internal static PickTowerField Length(string name, Action<PickTowerField> changed, string tip = null, bool isOptional = false) =>
            new PickTowerField(name, null, isOptional, tip, changed);

        /// <summary>A whole number from <paramref name="least"/> to <paramref name="most"/>.</summary>
        internal static PickTowerField Count(string name, int most, Action<PickTowerField> changed, string tip = null, bool isOptional = false, int least = 1) =>
            new PickTowerField(name, most, isOptional, tip, changed, least);

        public string Name { get; private set; }

        public string Tip { get; }

        /// <summary>The unit a measure is typed in; empty for a count.</summary>
        public string Unit => _most.HasValue ? string.Empty : "in";

        /// <summary>The field of its variable or its formula, which is its box then; null while the variables of the drawing were not read.</summary>
        public SelectiveLinkedFieldItem Linked => _linked;

        public bool HasLink => _linked != null;

        /// <summary>The box is written by the user when it loses the focus or on Enter; nothing is read while a number is half typed.</summary>
        public string Text
        {
            get => _linked?.Text ?? _text;
            set
            {
                value = (value ?? string.Empty).Trim();
                if (_linked != null)
                {
                    _linked.Type(value);
                    _linked.CommitByEnter();
                    return;
                }

                if (_text == value) return;
                _text = value;
                Read();
                Raise();
                _changed?.Invoke(this);
            }
        }

        /// <summary>The number of the box; null when it is empty (an optional one) or it cannot be read.</summary>
        public double? Value { get; private set; }

        public int Whole => (int)(Value ?? 0);

        public string Problem => _problem;

        public bool HasProblem => _problem.Length > 0;

        /// <summary>«7.42 m» of a measure; empty for a count.</summary>
        public string MetersText => _most.HasValue || (Value ?? _automatic) is not double measure ? string.Empty : PickTowerNumbers.Plain(measure * 0.0254) + " m";

        /// <summary>What an empty box stands for: the number that is calculated, or that what is chosen has several.</summary>
        public string Placeholder => _placeholder;

        /// <summary>Where its number comes from, under its row; empty when there is nothing to say.</summary>
        public string Note
        {
            get => _note;
            internal set => SetProperty(ref _note, value ?? string.Empty);
        }

        /// <summary>What to know of its variable that its box does not say already.</summary>
        public string LinkHint => _linked == null || _linked.Hint == Varies || _linked.Hint == _note ? string.Empty : _linked.Hint;

        internal const string Varies = "Varía";

        /// <summary>What its empty box shows: the number of <paramref name="automatic"/>, or «Varía»; nothing with neither.</summary>
        internal void ShowEmptyAs(double? automatic, bool varies = false)
        {
            var placeholder = varies ? Varies : automatic.HasValue ? PickTowerNumbers.Plain(automatic.Value) : string.Empty;
            if (_automatic == automatic && _placeholder == placeholder) return;
            _automatic = automatic;
            _placeholder = placeholder;
            OnPropertyChanged(nameof(Placeholder));
            OnPropertyChanged(nameof(MetersText));
        }

        /// <summary>The field of its variable, or none: what its box is from now on.</summary>
        internal void Take(SelectiveLinkedFieldItem linked)
        {
            if (!ReferenceEquals(_linked, linked))
            {
                if (_linked != null) _linked.PropertyChanged -= OnLinkedChanged;
                _linked = linked;
                if (_linked != null) _linked.PropertyChanged += OnLinkedChanged;
                OnPropertyChanged(nameof(Linked));
                OnPropertyChanged(nameof(HasLink));
                OnPropertyChanged(nameof(Text));
            }

            OnPropertyChanged(nameof(LinkHint));
        }

        private void OnLinkedChanged(object sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(SelectiveLinkedFieldItem.Text)) OnPropertyChanged(nameof(Text));
            else if (args.PropertyName == nameof(SelectiveLinkedFieldItem.Hint)) OnPropertyChanged(nameof(LinkHint));
        }

        public bool IsEnabled
        {
            get => _isEnabled;
            internal set => SetProperty(ref _isEnabled, value);
        }

        /// <summary>
        /// Shows the number the tower has; a box that already says it keeps its text, and one that cannot be read keeps it too, so the user
        /// corrects it, unless <paramref name="force"/> (another tower, another cell).
        /// </summary>
        internal void Show(double? value, bool force = false)
        {
            if (_problem.Length > 0 && !force && _linked == null) return;
            if (_problem.Length == 0 && Value.HasValue == value.HasValue
                && (!value.HasValue || PickTowerNumbers.Plain(Value.Value) == PickTowerNumbers.Plain(value.Value)))
            {
                Value = value;
                return;
            }

            _text = value.HasValue ? PickTowerNumbers.Plain(value.Value) : string.Empty;
            _problem = string.Empty;
            Value = value;
            Raise();
        }

        /// <summary>Its row has another number now.</summary>
        internal void Rename(string name)
        {
            Name = name;
            OnPropertyChanged(nameof(Name));
        }

        /// <summary>What was written in the box of the same piece, which could not be read, goes on here: it is corrected, not lost.</summary>
        internal void Keep(string unread)
        {
            _text = unread;
            Read();
            Raise();
        }

        private void Read()
        {
            Value = null;
            _problem = string.Empty;
            if (_text.Length == 0 && _isOptional) return;
            if (_most.HasValue)
            {
                if (PickTowerNumbers.TryParseCount(_text, out var count) && count >= _least && count <= _most.Value) Value = count;
                else if (ProjectVariableUnits.WritesAUnit(_text)) _problem = LinkedPropertyEditSession.NoUnitMessage;
                else _problem = "escribe un número entero de " + _least.ToString(CultureInfo.InvariantCulture) + " a " + _most.Value.ToString(CultureInfo.InvariantCulture) + ".";
            }
            else if (PickTowerNumbers.TryParseLength(_text, out var length)) Value = length;
            else if (ProjectVariableUnits.TryNumberWithUnit(_text, out _, out var inches)) (Value, _text) = (inches, PickTowerNumbers.Plain(inches)); // Lote 10: «3[m]», as in a linkable box
            else _problem = ProjectVariableUnits.WritesAUnit(_text) ? ProjectVariableUnits.Describe(_text) : "escribe una medida en pulgadas.";
        }

        private void Raise()
        {
            OnPropertyChanged(nameof(Text));
            OnPropertyChanged(nameof(Problem));
            OnPropertyChanged(nameof(HasProblem));
            OnPropertyChanged(nameof(MetersText));
        }
    }

    /// <summary>One choice of a list of the page: its value and its name. The lists never change; a choice that does not apply is off.</summary>
    public sealed class PickTowerOption<T> : ObservableObject
    {
        private bool _isEnabled = true;

        internal PickTowerOption(T value, string label)
        {
            Value = value;
            Label = label;
        }

        public T Value { get; }

        public string Label { get; }

        public bool IsEnabled
        {
            get => _isEnabled;
            internal set => SetProperty(ref _isEnabled, value);
        }

        public override string ToString() => Label;
    }

    /// <summary>One level over the floor: its name, its elevation and the one of the floor its aisles have there (Lote 11).</summary>
    public sealed class PickTowerLevelRow : ObservableObject
    {
        private string _errorText = string.Empty;

        internal PickTowerLevelRow(int level, Action<PickTowerLevelRow> changed, Action<PickTowerLevelRow> floorChanged)
        {
            Elevation = PickTowerField.Length(string.Empty, _ => changed(this));
            Floor = PickTowerField.Length(string.Empty, _ => floorChanged(this), "Donde se cuelgan sus largueros, en el troquel más cercano. Vacía, a la elevación del nivel.", isOptional: true);
            Number(level);
        }

        public int Level { get; private set; }

        public string Name { get; private set; }

        /// <summary>The level it is now: one below it was taken away.</summary>
        internal void Number(int level)
        {
            Level = level;
            Name = PickTowerRules.LevelName(level);
            Elevation.Rename("Elevación del " + Name.ToLowerInvariant());
            Floor.Rename("Piso del " + Name.ToLowerInvariant());
            OnPropertyChanged(nameof(Level));
            OnPropertyChanged(nameof(Name));
        }

        public PickTowerField Elevation { get; }

        public PickTowerField Floor { get; }

        /// <summary>What the rules say is wrong in this level.</summary>
        public string ErrorText
        {
            get => _errorText;
            internal set => SetProperty(ref _errorText, value ?? string.Empty);
        }
    }

    /// <summary>One tunnel across the tower: its side and its fronts.</summary>
    public sealed class PickTowerTunnelRow : ObservableObject
    {
        private readonly Action<PickTowerTunnelRow> _changed;
        private PickTowerOption<PickTowerSide> _side;

        internal PickTowerTunnelRow(int index, Action<PickTowerTunnelRow> changed)
        {
            _changed = changed;
            From = PickTowerField.Count(string.Empty, PickTowerRules.MaxFronts, _ => changed(this));
            To = PickTowerField.Count(string.Empty, PickTowerRules.MaxFronts, _ => changed(this));
            Number(index);
        }

        internal int Index { get; private set; }

        public string Name { get; private set; }

        /// <summary>The place it has now: one before it was taken away.</summary>
        internal void Number(int index)
        {
            Index = index;
            Name = "Túnel transversal " + (index + 1).ToString(CultureInfo.InvariantCulture);
            From.Rename(Name + ", del frente");
            To.Rename(Name + ", al frente");
            OnPropertyChanged(nameof(Name));
        }

        public IReadOnlyList<PickTowerOption<PickTowerSide>> Sides { get; } = new[]
        {
            new PickTowerOption<PickTowerSide>(PickTowerSide.A, "Lado A"),
            new PickTowerOption<PickTowerSide>(PickTowerSide.B, "Lado B"),
        };

        public PickTowerOption<PickTowerSide> Side
        {
            get => _side;
            set
            {
                if (value == null || ReferenceEquals(_side, value)) return;
                _side = value;
                OnPropertyChanged();
                _changed(this);
            }
        }

        public PickTowerField From { get; }

        public PickTowerField To { get; }

        internal void Show(PickTowerCrossTunnel tunnel)
        {
            _side = Sides[tunnel.Side == PickTowerSide.B ? 1 : 0];
            OnPropertyChanged(nameof(Side));
            From.Show(tunnel.From);
            To.Show(tunnel.To);
        }
    }

    /// <summary>One row of «Avanzado»: a header or a separator, what it stands on, where it starts and its depth.</summary>
    public sealed class PickTowerModuleRow : ObservableObject
    {
        internal PickTowerModuleRow(int index, Action<PickTowerModuleRow> changed)
        {
            Index = index;
            Depth = PickTowerField.Length("Fondo de la pieza " + NumberText, _ => changed(this),
                "Su fondo, en pulgadas. Bórralo para volver al calculado.", isOptional: true);
        }

        internal int Index { get; }

        /// <summary>Which piece of the tower it shows, whatever its number: its zone, what it is and its place from the face of its side.</summary>
        internal (PickTowerZone Zone, bool IsHeader, int Place, int Count) Piece { get; private set; }

        public string NumberText => (Index + 1).ToString(CultureInfo.InvariantCulture);

        /// <summary>«Cabecera 2», «Separador 1».</summary>
        public string Name { get; private set; } = string.Empty;

        /// <summary>What it stands on: «Piso, lado A», «Viga del túnel»…</summary>
        public string StandsOn { get; private set; } = string.Empty;

        public string StartText { get; private set; } = string.Empty;

        /// <summary>The depth it would have with nothing written in «Avanzado», when it has its own; empty otherwise.</summary>
        public string CalculatedText { get; private set; } = string.Empty;

        public bool IsOwn { get; private set; }

        public bool IsOverTunnel { get; private set; }

        public PickTowerField Depth { get; }

        /// <summary>Which piece a module is; over the tunnel the modules are one set, so with another number of them none is the one it was.</summary>
        internal static (PickTowerZone Zone, bool IsHeader, int Place, int Count) PieceOf(IReadOnlyList<PickTowerModule> modules, PickTowerModule module) =>
            (module.Zone, module.IsHeader, PickTowerEditing.Place(modules, module), module.Zone == PickTowerZone.Tunnel ? modules.Count(m => m.Zone == module.Zone) : 0);

        internal void Show(IReadOnlyList<PickTowerModule> modules, PickTowerModule module, string name)
        {
            Piece = PieceOf(modules, module);
            Name = name;
            StandsOn = module.Zone switch
            {
                PickTowerZone.SideA => "Piso, lado A",
                PickTowerZone.SideB => "Piso, lado B",
                PickTowerZone.Tunnel => "Viga del túnel",
                _ => "Piso",
            };
            StartText = PickTowerNumbers.Inches(module.Start);
            CalculatedText = module.IsOwn ? "calculado: " + PickTowerNumbers.Inches(module.Calculated) : string.Empty;
            IsOwn = module.IsOwn;
            IsOverTunnel = module.Zone == PickTowerZone.Tunnel;
            Depth.Show(module.Depth);
            OnPropertyChanged(string.Empty);
        }
    }

    /// <summary>How a cell of the matrix looks.</summary>
    public enum PickTowerCellLook
    {
        /// <summary>It carries nothing.</summary>
        Empty,
        PushBack,
        Dynamic,
        Through,
        Floor,

        /// <summary>A tunnel across passes there.</summary>
        Tunnel,

        /// <summary>Its front is an aisle or is blank.</summary>
        Off,
    }

    /// <summary>One cell of the matrix as the page shows it.</summary>
    public sealed record PickTowerMatrixCell(string Text, PickTowerCellLook Look, bool IsSelected, string Name, bool HasGuide = false);

    /// <summary>Which side the matrix shows and writes.</summary>
    public enum PickTowerSideMode
    {
        A,
        B,
        Both,
    }

    /// <summary>One choice of the list of the second preview: a view of the tower and its name, compared by value.</summary>
    public sealed record PickTowerViewOption(PickTowerViewKey Key, string Caption)
    {
        public static PickTowerViewOption Of(PickTowerViewKey key) => new PickTowerViewOption(key, PickTowerViews.CaptionOf(key));

        public override string ToString() => Caption;
    }
}
