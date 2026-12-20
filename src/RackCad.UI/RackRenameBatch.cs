using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using RackCad.Application.Diagnostics;
using RackCad.Application.Renaming;
using RackCad.UI.Shell;

namespace RackCad.UI
{
    /// <summary>One rack of the table. It stays the same object while its line changes, so the table keeps what is selected in it.</summary>
    public sealed class RackRenameItem : ObservableObject
    {
        private readonly RackRenameBatch _batch;
        private RackRenameRow _row;

        internal RackRenameItem(RackRenameBatch batch, RackRenameRow row)
        {
            _batch = batch;
            _row = row;
        }

        public RackRenameRow Row
        {
            get => _row;
            internal set
            {
                if (!SetProperty(ref _row, value)) return;
                OnPropertyChanged(nameof(IsIncluded));
                OnPropertyChanged(nameof(StateText));
                OnPropertyChanged(nameof(StateKind));
            }
        }

        public bool IsIncluded
        {
            get => _row.State != RackRenameRowState.Excluded;
            set => _batch.Include(new[] { _row.RackId }, value);
        }

        public string StateText
        {
            get
            {
                var state = _row.State switch
                {
                    RackRenameRowState.Unchanged => "Sin cambios",
                    RackRenameRowState.Excluded => "Quitado",
                    _ => null,
                };
                return state == null ? _row.Message ?? string.Empty : _row.Message == null ? state : state + ". " + _row.Message;
            }
        }

        /// <summary>How the line looks: «Error», «Warning», «Excluded» or nothing special.</summary>
        public string StateKind => _row.State switch
        {
            RackRenameRowState.Error => "Error",
            RackRenameRowState.Excluded => "Excluded",
            _ => _row.Message == null ? string.Empty : "Warning",
        };
    }

    /// <summary>An option of a list of the window, with its text.</summary>
    public sealed record RackRenameChoice<T>(T Value, string Text)
    {
        public override string ToString() => Text;
    }

    /// <summary>
    /// The table and the options of RACKRENOMBRAR (I-81 §2.1), alive while the command is: the window closes to pick in the drawing and opens again on
    /// the same batch. Every change makes the plan again in memory; the drawing is read only when something is picked, and by whoever applies.
    /// It knows neither AutoCAD nor the controls of the window.
    /// </summary>
    public sealed class RackRenameBatch : ObservableObject
    {
        private const string FirstNumber = "1";
        private const string FirstLetter = "A";

        private readonly HashSet<string> _excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private RackRenameReading _reading;
        private IReadOnlyDictionary<string, string> _drafts;
        private List<string> _rackIds = new List<string>();
        private RackRenameOrder _order = RackRenameOrder.LeftToRight;
        private string _orderNotice;
        private RackNameOptions _options = new RackNameOptions();
        private RackRenamePlan _plan;
        private EditorStatusMessage _status = EditorStatusMessage.None;

        public static IReadOnlyList<RackRenameChoice<RackRenameOrder>> Orders { get; } = new[]
        {
            new RackRenameChoice<RackRenameOrder>(RackRenameOrder.Clicks, "Orden de clics"),
            new RackRenameChoice<RackRenameOrder>(RackRenameOrder.LeftToRight, "De izquierda a derecha"),
            new RackRenameChoice<RackRenameOrder>(RackRenameOrder.RightToLeft, "De derecha a izquierda"),
            new RackRenameChoice<RackRenameOrder>(RackRenameOrder.TopToBottom, "De arriba abajo"),
            new RackRenameChoice<RackRenameOrder>(RackRenameOrder.BottomToTop, "De abajo arriba"),
            new RackRenameChoice<RackRenameOrder>(RackRenameOrder.Manual, "Manual (el de la tabla)"),
        };

        public static IReadOnlyList<RackRenameChoice<RackNameNumbering>> Numberings { get; } = new[]
        {
            new RackRenameChoice<RackNameNumbering>(RackNameNumbering.Numeric, "Números (1, 2, 3…)"),
            new RackRenameChoice<RackNameNumbering>(RackNameNumbering.Alphabetic, "Letras (A, B, C…)"),
        };

        public RackRenameSelection Selection { get; private set; } = RackRenameSelection.Empty;

        public ObservableCollection<RackRenameItem> Items { get; } = new ObservableCollection<RackRenameItem>();

        /// <summary>What is applied when the user says so; null until something is picked.</summary>
        public RackRenamePlan Plan => _plan;

        // ---------------------------------------------------------------- options

        public RackRenameOrder Order
        {
            get => _order;
            set
            {
                if (!SetProperty(ref _order, value)) return;
                Arrange();
                Recalculate();
            }
        }

        public RackNameNumbering Numbering
        {
            get => _options.Numbering;
            set
            {
                if (_options.Numbering == value) return;
                // Only the start the window opened with goes to the other sequence; what the user wrote is never replaced.
                var (former, first) = value == RackNameNumbering.Alphabetic ? (FirstNumber, FirstLetter) : (FirstLetter, FirstNumber);
                Change(_options with { Numbering = value, Start = _options.Start == former ? first : _options.Start }, nameof(Numbering));
                OnPropertyChanged(nameof(Start));
                OnPropertyChanged(nameof(UsesDigits));
            }
        }

        public string Start { get => _options.Start; set => Change(_options with { Start = value ?? string.Empty }); }

        public string Prefix { get => _options.Prefix; set => Change(_options with { Prefix = value ?? string.Empty }); }

        public string Suffix { get => _options.Suffix; set => Change(_options with { Suffix = value ?? string.Empty }); }

        public string Increment { get => _options.Increment; set => Change(_options with { Increment = value ?? string.Empty }); }

        public string MinimumDigits { get => _options.MinimumDigits; set => Change(_options with { MinimumDigits = value ?? string.Empty }); }

        public string Separator { get => _options.Separator; set => Change(_options with { Separator = value ?? string.Empty }); }

        public bool PerFondo { get => _options.PerFondo; set => Change(_options with { PerFondo = value }); }

        /// <summary>Letters have no minimum of digits.</summary>
        public bool UsesDigits => _options.Numbering == RackNameNumbering.Numeric;

        // ---------------------------------------------------------------- what the window says

        /// <summary>Why «Aplicar» cannot be pressed, or null when it can.</summary>
        public string ApplyBlockedReason => _plan == null || _rackIds.Count == 0 ? _reading?.Unreadable ?? "Elige en el dibujo los racks que quieres renombrar." : _plan.Errors.FirstOrDefault();

        public string SummaryText => _plan == null || _rackIds.Count == 0
            ? "Ningún rack elegido."
            : Counted(_plan.IncludedCount, "rack incluido", "racks incluidos") + " · " + Counted(_plan.IdentifierCount, "identificador usado", "identificadores usados")
              + " · " + Counted(_plan.UnchangedCount, "sin cambios", "sin cambios");

        /// <summary>The errors, one below another: each one stops the batch. Without racks, only what stops any rack of the drawing.</summary>
        public string ErrorsText => _rackIds.Count == 0 ? _reading?.Unreadable ?? string.Empty : string.Join("\n", _plan?.Errors ?? Array.Empty<string>());

        /// <summary>The warnings, one below another: none of them stops it.</summary>
        public string NoticesText => string.Join("\n", new[] { Selection.Notice, _orderNotice }.Concat(_plan?.Notices ?? Array.Empty<string>()).Where(notice => notice != null));

        /// <summary>What the last «Aplicar» did when it wrote nothing.</summary>
        public EditorStatusMessage Status { get => _status; private set => SetProperty(ref _status, value); }

        public bool HasErrorRows => _plan != null && _plan.Rows.Any(row => row.State == RackRenameRowState.Error);

        // ---------------------------------------------------------------- gestures

        /// <summary>
        /// What was picked and read. «Seleccionar racks…» starts the table again, with the order of that selection; «Agregar…» keeps the order, the
        /// racks taken out and, when the order is the one of the table, the place of each one. The options are never touched.
        /// </summary>
        public void Show(RackRenameSelection selection, RackRenameReading reading, IReadOnlyDictionary<string, string> drafts, bool isAddition)
        {
            Selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _reading = reading ?? throw new ArgumentNullException(nameof(reading));
            _drafts = drafts;
            if (!isAddition || _rackIds.Count == 0)
            {
                _excluded.Clear();
                _order = RackRenameOrdering.Initial(selection.Picks);
                OnPropertyChanged(nameof(Order));
            }

            Arrange();
            Recalculate();
        }

        public void Include(IReadOnlyCollection<string> rackIds, bool isIncluded)
        {
            foreach (var rackId in rackIds ?? throw new ArgumentNullException(nameof(rackIds)))
            {
                if (isIncluded) _excluded.Remove(rackId);
                else _excluded.Add(rackId);
            }

            Recalculate();
        }

        /// <summary>«Quitar los que tienen error»: the only way they leave the batch, besides by hand.</summary>
        public void RemoveWithErrors()
        {
            if (_plan != null) Include(_plan.Rows.Where(row => row.State == RackRenameRowState.Error).Select(row => row.RackId).ToList(), isIncluded: false);
        }

        /// <summary>Moves those racks one place up (-1) or down (1), together; the order is then the one of the table.</summary>
        public void Move(IReadOnlyCollection<string> rackIds, int step)
        {
            if (rackIds == null) throw new ArgumentNullException(nameof(rackIds));
            if (step != 1 && step != -1) throw new ArgumentOutOfRangeException(nameof(step));
            var moved = new HashSet<string>(rackIds, StringComparer.OrdinalIgnoreCase);
            var changed = false;
            for (var i = step < 0 ? 1 : _rackIds.Count - 2; i >= 0 && i < _rackIds.Count; i -= step)
            {
                if (!moved.Contains(_rackIds[i]) || moved.Contains(_rackIds[i + step])) continue; // the ones at the edge stay, and those behind them too
                (_rackIds[i], _rackIds[i + step]) = (_rackIds[i + step], _rackIds[i]);
                changed = true;
            }

            if (!changed) return;
            _order = RackRenameOrder.Manual;
            _orderNotice = null;
            OnPropertyChanged(nameof(Order));
            Recalculate();
        }

        /// <summary>
        /// Applies the plan on the table. True when the drawing has it, and the window can close. When the drawing is not the one of the table any more,
        /// or a write failed, nothing was written: the table shows the drawing as it is now, or what happened, and the user decides again.
        /// </summary>
        public bool Apply(Func<RackRenamePlan, RackRenameOutcome> apply)
        {
            if (apply == null) throw new ArgumentNullException(nameof(apply));
            if (ApplyBlockedReason != null) return false;
            RackRenameOutcome outcome;
            try
            {
                outcome = apply(_plan);
            }
            catch (Exception ex)
            {
                RackLog.Exception("RACKRENOMBRAR", ex);
                Status = EditorStatusMessage.Error("No se cambió nada en el dibujo: "
                    + (ex is InvalidOperationException ? ex.Message : "AutoCAD no dejó escribir los nombres (" + ex.Message + "). El detalle está en el registro de RackCad."));
                return false;
            }

            if (outcome.Kind != RackRenameOutcomeKind.Changed) return true;
            _reading = outcome.Reading;
            _drafts = outcome.Plan.Request.Drafts;
            Selection = outcome.Plan.Request.Selection;
            Arrange(); // a rack may be somewhere else now
            Recalculate();
            Status = EditorStatusMessage.Warning("El dibujo cambió desde que se calculó la tabla, así que no se escribió nada. Revísala y vuelve a aplicar.");
            return false;
        }

        // ---------------------------------------------------------------- internals

        private void Change(RackNameOptions options, [System.Runtime.CompilerServices.CallerMemberName] string property = null)
        {
            if (options == _options) return;
            _options = options;
            OnPropertyChanged(property);
            Recalculate();
        }

        // The racks of the selection in the order of the criterion. By hand, the ones already there stay and the new ones go behind.
        private void Arrange()
        {
            if (_order == RackRenameOrder.Manual)
            {
                var known = new HashSet<string>(_rackIds, StringComparer.OrdinalIgnoreCase);
                var later = Selection.Picks.Where(pick => !known.Contains(pick.RackId)).ToList();
                _rackIds = _rackIds.Concat(RackRenameOrdering.Order(later, RackRenameOrdering.Initial(later)).RackIds).ToList();
                _orderNotice = null;
                return;
            }

            var ordered = RackRenameOrdering.Order(Selection.Picks, _order);
            _rackIds = ordered.RackIds.ToList();
            _orderNotice = ordered.Notice;
        }

        private void Recalculate()
        {
            if (_reading == null) return;
            _plan = RackRenamePlan.Of(_reading, new RackRenameRequest(Selection, _order, _rackIds.Select(rackId => new RackRenameEntry(rackId, !_excluded.Contains(rackId))).ToList(), _options, _drafts));
            ShowRows(_plan.Rows);
            Status = EditorStatusMessage.None;
            foreach (var property in new[] { nameof(Plan), nameof(ApplyBlockedReason), nameof(SummaryText), nameof(ErrorsText), nameof(NoticesText), nameof(HasErrorRows) }) OnPropertyChanged(property);
        }

        // Each rack keeps its object, and only those that changed of place move: the table keeps its selection and its scroll.
        private void ShowRows(IReadOnlyList<RackRenameRow> rows)
        {
            var items = Items.ToDictionary(item => item.Row.RackId, StringComparer.OrdinalIgnoreCase);
            var wanted = new HashSet<string>(rows.Select(row => row.RackId), StringComparer.OrdinalIgnoreCase);
            for (var i = Items.Count - 1; i >= 0; i--)
            {
                if (!wanted.Contains(Items[i].Row.RackId)) Items.RemoveAt(i);
            }

            for (var i = 0; i < rows.Count; i++)
            {
                if (!items.TryGetValue(rows[i].RackId, out var item))
                {
                    Items.Insert(i, new RackRenameItem(this, rows[i]));
                    continue;
                }

                if (!ReferenceEquals(Items[i], item)) Items.Move(Items.IndexOf(item), i);
                item.Row = rows[i];
            }
        }

        private static string Counted(long count, string one, string several) => count.ToString(CultureInfo.CurrentCulture) + " " + (count == 1 ? one : several);
    }
}
