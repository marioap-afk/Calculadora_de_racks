using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Systems.Mezzanine;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-78 (Lote 5): one thing of the page «Mezzanine» with a value or an action. It reads what it shows from the mezzanine of the page and writes it there, so
    /// after any change <see cref="Refresh"/> is all it takes to be right. <see cref="Name"/> is its accessible name, and no two of a tab share one.
    /// </summary>
    public abstract class MezzanineCell : ObservableObject
    {
        private readonly Func<bool> _enabled;

        private protected MezzanineCell(string name, Func<bool> enabled)
        {
            Name = name ?? string.Empty;
            _enabled = enabled;
        }

        public string Name { get; }

        /// <summary>What a field says over it; empty in a table, whose column says it.</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Its width, the one of its column in a table.</summary>
        public double Width { get; set; } = 150;

        public bool IsEnabled => _enabled?.Invoke() ?? true;

        internal virtual void Refresh() => OnPropertyChanged(string.Empty);
    }

    /// <summary>A text that is only read.</summary>
    public sealed class MezzanineText : MezzanineCell
    {
        private readonly Func<string> _text;
        private readonly Func<bool> _isError;

        internal MezzanineText(string text, bool isStrong = false, bool isSoft = false) : this(() => text, isStrong, isSoft)
        {
        }

        internal MezzanineText(Func<string> text, bool isStrong = false, bool isSoft = false, bool isNumber = false, Func<bool> isError = null) : base(string.Empty, null)
        {
            _text = text;
            _isError = isError;
            IsStrong = isStrong;
            IsSoft = isSoft;
            IsNumber = isNumber;
        }

        public string Text => _text() ?? string.Empty;

        public bool IsStrong { get; }

        public bool IsSoft { get; }

        public bool IsNumber { get; }

        public bool IsError => _isError?.Invoke() ?? false;
    }

    /// <summary>
    /// A box. A text that cannot be read changes nothing in the mezzanine: the box keeps it and says what is expected until it is corrected, or emptied, which
    /// brings back what the mezzanine has. One that stands for several places with different values is empty and says «varía».
    /// </summary>
    public sealed class MezzanineBox : MezzanineCell
    {
        private readonly Func<string> _get;
        private readonly Func<string, string> _set;
        private readonly bool _isOptional;
        private string _unread;

        private MezzanineBox(string name, bool isNumber, bool isOptional, Func<string> get, Func<string, string> set, Func<bool> enabled) : base(name, enabled)
        {
            IsNumber = isNumber;
            _isOptional = isOptional;
            _get = get;
            _set = set;
        }

        /// <summary>A measure in inches, or a whole number; null is «varía».</summary>
        internal static MezzanineBox Number(string name, Func<double?> get, Action<double> set, double least = 0, double most = double.MaxValue, bool isWhole = false, Func<bool> enabled = null) =>
            new MezzanineBox(name, true, false, () => get() is double value ? MezzanineNumbers.Plain(value) : null, text =>
            {
                if (!MezzanineNumbers.TryParse(text, out var value) || (isWhole && value != Math.Floor(value)) || value < least || value > most)
                    return "Escribe " + (isWhole ? "un número entero" : "una medida en pulgadas") + (most < double.MaxValue
                        ? " de " + MezzanineNumbers.Plain(least) + " a " + MezzanineNumbers.Plain(most) : least > 0 ? " desde " + MezzanineNumbers.Plain(least) : string.Empty) + ".";
                set(Math.Round(value, 4));
                return null;
            }, enabled) { Width = 110 };

        /// <summary>Some words. Unless it <paramref name="isOptional"/>, an empty box brings back the ones there were.</summary>
        internal static MezzanineBox Words(string name, Func<string> get, Action<string> set, int most = 80, bool isOptional = false) => new MezzanineBox(name, false, isOptional, get, text =>
        {
            set(text.Length > most ? text.Substring(0, most) : text);
            return null;
        }, null);

        /// <summary>Some cells, counted from 0 and written from 1 as they are read everywhere: «3, 7 a 9». All of them are null, and «todos».</summary>
        internal static MezzanineBox Cells(string name, Func<IReadOnlyList<int>> get, Action<IReadOnlyList<int>> set, Func<int> count) =>
            new MezzanineBox(name, false, true, () => get() is { } cells ? MezzanineRules.CellsText(cells) : AllCells, text =>
            {
                var isAll = text.Length == 0 || string.Equals(text, AllCells, StringComparison.OrdinalIgnoreCase);
                var cells = isAll ? null : MezzanineRules.CellsOf(text, count());
                if (!isAll && cells == null) return "Escribe frentes de 1 a " + count().ToString(CultureInfo.InvariantCulture) + ", como «3, 7 a 9», o «" + AllCells + "».";
                set(cells);
                return null;
            }, null) { IsOfView = true };

        private const string AllCells = "todos";

        public bool IsNumber { get; }

        public string Text
        {
            get => _unread ?? _get() ?? string.Empty;
            set
            {
                value = (value ?? string.Empty).Trim();
                if (value == Text) return;
                _unread = null;
                Problem = string.Empty;
                if (value != (_get() ?? string.Empty) && (value.Length > 0 || _isOptional)) Read(value);
                Refresh();
                WasRead?.Invoke();
            }
        }

        /// <summary>What is said in the empty box: that its places differ.</summary>
        public string Hint => _unread == null && _get() == null ? "varía" : string.Empty;

        public string Problem { get; private set; } = string.Empty;

        internal string Unread => _unread;

        /// <summary>Whether it only says what the page shows, so a text that cannot be read does not keep the mezzanine from being drawn.</summary>
        internal bool IsOfView { get; private init; }

        /// <summary>Told when the box was read, or could not be.</summary>
        internal Action WasRead { get; set; }

        /// <summary>The text that could not be read of the box that was here goes on being corrected.</summary>
        internal void Keep(string unread)
        {
            if (IsEnabled) Read(unread);
        }

        // One that can no longer be written has nothing to correct.
        internal override void Refresh()
        {
            if (_unread != null && !IsEnabled)
            {
                _unread = null;
                Problem = string.Empty;
            }

            base.Refresh();
        }

        private void Read(string text)
        {
            var problem = _set(text);
            if (problem == null) return;
            _unread = text;
            Problem = problem;
        }
    }

    /// <summary>One choice of a list; its label may change with the mezzanine.</summary>
    public sealed class MezzanineOption : ObservableObject
    {
        private readonly Func<string> _label;

        internal MezzanineOption(object value, Func<string> label)
        {
            Value = value;
            _label = label;
        }

        public object Value { get; }

        public string Label => _label();

        internal void Refresh() => OnPropertyChanged(nameof(Label));

        public override string ToString() => Label;
    }

    /// <summary>A list; its options never change while it is shown. With nothing chosen, its places differ: «varía».</summary>
    public sealed class MezzanineList : MezzanineCell
    {
        private readonly Func<object> _get;
        private readonly Func<bool> _hasNone;
        private readonly Action<object> _set;

        private MezzanineList(string name, IReadOnlyList<MezzanineOption> options, Func<object> get, Func<bool> hasNone, Action<object> set, Func<bool> enabled) : base(name, enabled)
        {
            Options = options;
            _get = get;
            _hasNone = hasNone;
            _set = set;
        }

        /// <param name="get">The value of every place it stands for; it is chosen when all are the same.</param>
        internal static MezzanineList Of<T>(string name, IEnumerable<(T Value, string Label)> options, Func<IEnumerable<T>> get, Action<T> set, Func<bool> enabled = null) =>
            OfLabels(name, options.Select(option => (option.Value, (Func<string>)(() => option.Label))), get, set, enabled);

        internal static MezzanineList OfLabels<T>(string name, IEnumerable<(T Value, Func<string> Label)> options, Func<IEnumerable<T>> get, Action<T> set, Func<bool> enabled = null) =>
            new MezzanineList(name, options.Select(option => new MezzanineOption(option.Value, option.Label)).ToList(), () =>
            {
                var values = get().Distinct().Take(2).ToList();
                return values.Count == 1 ? values[0] : (object)null;
            }, () => !get().Any(), value => set((T)value), enabled);

        public IReadOnlyList<MezzanineOption> Options { get; }

        public MezzanineOption Selected
        {
            get => _get() is object value ? Options.FirstOrDefault(option => option.Value.Equals(value)) : null;
            set
            {
                if (value == null || value.Value.Equals(_get())) return;
                _set(value.Value);
                Refresh();
            }
        }

        /// <summary>What is said where nothing is chosen: that its places differ, or that there is none.</summary>
        public string Hint => Selected != null ? string.Empty : _hasNone() ? "no hay" : "varía";

        internal override void Refresh()
        {
            foreach (var option in Options) option.Refresh();
            base.Refresh();
        }
    }

    /// <summary>A mark; one whose places differ is half marked, and a click marks them all.</summary>
    public sealed class MezzanineCheck : MezzanineCell
    {
        private readonly Func<IEnumerable<bool>> _get;
        private readonly Action<bool> _set;

        internal MezzanineCheck(string name, string text, Func<IEnumerable<bool>> get, Action<bool> set, Func<bool> enabled = null) : base(name, enabled)
        {
            Text = text ?? string.Empty;
            _get = get;
            _set = set;
        }

        public string Text { get; }

        public bool? IsChecked
        {
            get
            {
                var values = _get().Distinct().Take(2).ToList();
                return values.Count == 1 ? values[0] : (bool?)null;
            }
            set
            {
                var now = IsChecked;
                var wanted = now == null || value == true;
                if (now == wanted) return;
                _set(wanted);
                Refresh();
            }
        }
    }

    /// <summary>A button; a pressed one is the choice that rules among its neighbours.</summary>
    public sealed class MezzanineButton : MezzanineCell
    {
        private readonly Func<string> _text;
        private readonly Action _action;
        private readonly Func<bool> _isPressed;

        internal MezzanineButton(string name, string text, Action action, Func<bool> enabled = null, Func<bool> isPressed = null) : this(name, () => text, action, enabled, isPressed)
        {
        }

        internal MezzanineButton(string name, Func<string> text, Action action, Func<bool> enabled = null, Func<bool> isPressed = null) : base(name, enabled)
        {
            _text = text;
            _action = action;
            _isPressed = isPressed;
        }

        public string Text => _text();

        /// <summary>What it says at its right, smaller; empty for nothing.</summary>
        public string Side => SideText?.Invoke() ?? string.Empty;

        internal Func<string> SideText { get; init; }

        /// <summary>The number of the colour it shows (<see cref="MezzaninePalette"/>); null for none.</summary>
        public int? Color { get; init; }

        /// <summary>The width of what it says, for the ones that go one over another.</summary>
        public double LeastWidth { get; init; }

        public bool IsPressed => _isPressed?.Invoke() ?? false;

        internal void Press()
        {
            if (IsEnabled) _action();
        }
    }

    /// <summary>Some buttons side by side, or one over another, as one cell.</summary>
    public sealed class MezzanineButtons : MezzanineCell
    {
        internal MezzanineButtons(params MezzanineButton[] buttons) : base(string.Empty, null)
        {
            Buttons = buttons;
            Width = double.NaN;
        }

        public IReadOnlyList<MezzanineButton> Buttons { get; }

        public bool IsColumn { get; init; }

        internal override void Refresh()
        {
            foreach (var button in Buttons) button.Refresh();
        }
    }

    // ------------------------------------------------------------------ what a tab is made of, from top to bottom

    /// <summary>A part of a tab.</summary>
    public abstract class MezzanineBlock
    {
        internal virtual IEnumerable<MezzanineCell> Cells => Array.Empty<MezzanineCell>();
    }

    public sealed class MezzanineTitle : MezzanineBlock
    {
        internal MezzanineTitle(string text, bool isMain = true)
        {
            Text = text;
            IsMain = isMain;
        }

        public string Text { get; }

        public bool IsMain { get; }
    }

    public sealed class MezzanineNote : MezzanineBlock
    {
        internal MezzanineNote(string text) : this(() => text)
        {
        }

        internal MezzanineNote(Func<string> text) => Text = new MezzanineText(text, isSoft: true);

        public MezzanineText Text { get; }

        internal override IEnumerable<MezzanineCell> Cells => new[] { Text };
    }

    /// <summary>Fields one after another, each with its label over it.</summary>
    public sealed class MezzanineFields : MezzanineBlock
    {
        internal MezzanineFields(params MezzanineCell[] fields) => Fields = fields;

        public IReadOnlyList<MezzanineCell> Fields { get; }

        internal override IEnumerable<MezzanineCell> Cells => Fields;
    }

    /// <summary>A table: the width of each column is the one of its cells.</summary>
    public sealed class MezzanineTable : MezzanineBlock
    {
        internal MezzanineTable(IReadOnlyList<(string Title, double Width)> columns, IEnumerable<MezzanineTableRow> rows)
        {
            Heads = columns.Select(column => new MezzanineText(column.Title, isSoft: true) { Width = column.Width }).ToList();
            HasHeads = columns.Any(column => column.Title.Length > 0);
            Rows = rows.ToList();
            foreach (var row in Rows)
                for (var at = 0; at < row.Cells.Count; at++)
                    // The last cell of a short row takes the columns that are left.
                    row.Cells[at].Width = at == row.Cells.Count - 1 ? columns.Skip(at).Sum(column => column.Width) : columns[at].Width;
        }

        public IReadOnlyList<MezzanineText> Heads { get; }

        public bool HasHeads { get; }

        public IReadOnlyList<MezzanineTableRow> Rows { get; }

        internal override IEnumerable<MezzanineCell> Cells => Rows.SelectMany(row => row.Cells);
    }

    public sealed class MezzanineTableRow
    {
        internal MezzanineTableRow(params MezzanineCell[] cells) => Cells = cells;

        public IReadOnlyList<MezzanineCell> Cells { get; }

        /// <summary>A floor among levels, or the head of a group: it stands out.</summary>
        public bool StandsOut { get; init; }
    }

    /// <summary>One view to insert, with its mark.</summary>
    public sealed class MezzanineViewChoice : ObservableObject
    {
        private readonly Action<MezzanineViewChoice> _changed;
        private bool _isChecked;

        internal MezzanineViewChoice(MezzanineViewKey key, string text, string name, bool isChecked, Action<MezzanineViewChoice> changed,
            bool isDrawn = false, bool canMark = true)
        {
            Key = key;
            Text = text;
            Name = name;
            _isChecked = isChecked;
            _changed = changed;
            IsDrawn = isDrawn;
            CanMark = canMark;
        }

        /// <summary>I-90 (V10): the mezzanine of the drawing already has this view (by the words of its envelope).</summary>
        public bool IsDrawn { get; }

        /// <summary>I-90: false for a view the drawing has while «Solo las que faltan» is on.</summary>
        public bool CanMark { get; }

        /// <summary>«ya en el dibujo» for a view the drawing has; its item status for UI Automation.</summary>
        public string Status => IsDrawn ? "ya en el dibujo" : string.Empty;

        public MezzanineViewKey Key { get; }

        public string Text { get; }

        public string Name { get; }

        public bool IsChecked
        {
            get => _isChecked;
            set
            {
                if (value && !CanMark)
                {
                    OnPropertyChanged(nameof(IsChecked)); // I-90: the box that is off goes back as it was
                    return;
                }

                if (SetProperty(ref _isChecked, value)) _changed(this);
            }
        }
    }

    /// <summary>The views to insert of the whole mezzanine, or of one line.</summary>
    public sealed record MezzanineViewGroup(string Title, IReadOnlyList<MezzanineViewChoice> Views);
}
