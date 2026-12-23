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
                OnPropertyChanged(nameof(IsBlocked));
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

        /// <summary>
        /// Whether the rack cannot take a name (H200): a line with an error, or one taken out that keeps its reason. «Solo con errores», «Siguiente
        /// error» and «Localizar en el dibujo» go by this.
        /// </summary>
        public bool IsBlocked => _row.State == RackRenameRowState.Error || (_row.State == RackRenameRowState.Excluded && _row.Message != null);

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
        private RackNameOptions _options = new RackNameOptions();
        private RackRenamePlan _plan;
        private EditorStatusMessage _status = EditorStatusMessage.None;
        private string _located;
        private bool _statusOfLocating;
        private bool _onlyBlocked;
        private string _search = string.Empty;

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
        public string NoticesText => string.Join("\n", new[] { Selection.Notice }.Concat(_plan?.Notices ?? Array.Empty<string>()).Where(notice => notice != null));

        /// <summary>What the last «Aplicar» did when it wrote nothing.</summary>
        public EditorStatusMessage Status { get => _status; private set => SetProperty(ref _status, value); }

        public bool HasErrorRows => _plan != null && _plan.RackIdsWithErrors.Count > 0;

        /// <summary>«Incluidos · Excluidos · Bloqueados», and how many lines are seen when a filter hides some. Empty without racks.</summary>
        public string CountersText
        {
            get
            {
                if (Items.Count == 0) return string.Empty;
                var excluded = Items.Count(item => item.Row.State == RackRenameRowState.Excluded);
                var text = "Incluidos: " + Number(Items.Count - excluded) + " · Excluidos: " + Number(excluded) + " · Bloqueados: " + Number(Items.Count(item => item.IsBlocked));
                return IsFiltered ? text + " · Se ven " + Number(Items.Count(Shows)) + " de " + Number(Items.Count) : text;
            }
        }

        // ---------------------------------------------------------------- what the table lets be seen (H200)
        // Only the eye: what is applied, its order and the plan are never touched by these. They live here, and not in the window, so that a window
        // opened again after picking or locating shows the table as it was.

        /// <summary>«Solo con errores»: only the lines of the racks that cannot take a name.</summary>
        public bool ShowOnlyBlocked
        {
            get => _onlyBlocked;
            set
            {
                if (SetProperty(ref _onlyBlocked, value)) Filtered();
            }
        }

        /// <summary>«Buscar»: the lines whose current or new name has that text, without looking at case or accents.</summary>
        public string SearchText
        {
            get => _search;
            set
            {
                if (SetProperty(ref _search, value ?? string.Empty)) Filtered();
            }
        }

        /// <summary>Whether some line may be hidden: then moving lines is closed, because whoever moves cannot see what they jump over.</summary>
        public bool IsFiltered => _onlyBlocked || _search.Trim().Length > 0;

        /// <summary>Whether that line is seen with the filters of now.</summary>
        public bool Shows(RackRenameItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (_onlyBlocked && !item.IsBlocked) return false;
            var search = _search.Trim();
            return search.Length == 0 || Contains(item.Row.CurrentName, search) || Contains(item.Row.NewName, search);
        }

        /// <summary>
        /// The next line that is seen and blocked, after that one in the order of the table, or from the start; it comes back to the first one after the
        /// last. Null when no line that is seen is blocked.
        /// </summary>
        public RackRenameItem NextBlocked(RackRenameItem after)
        {
            var start = after == null ? -1 : Items.IndexOf(after);
            for (var step = 1; step <= Items.Count; step++)
            {
                var item = Items[(start + step + Items.Count) % Items.Count];
                if (item.IsBlocked && Shows(item)) return item;
            }

            return null;
        }

        /// <summary>Why «Siguiente error» cannot be pressed, or null when it can.</summary>
        public string NextBlockedReason
            => !Items.Any(item => item.IsBlocked) ? "Ningún rack de la tabla está bloqueado."
                : NextBlocked(null) == null ? "Los racks bloqueados no se ven con la búsqueda de ahora." : null;

        /// <summary>Why «Localizar en el dibujo» cannot be pressed for those lines, or null when it can. Whether the view is still there is seen in the drawing.</summary>
        public string LocateBlockedReason(IReadOnlyCollection<RackRenameItem> selected)
        {
            if (selected == null || selected.Count == 0) return "Elige en la tabla la fila bloqueada que quieres ver en el dibujo.";
            if (selected.Count > 1) return "Elige una sola fila para verla en el dibujo.";
            var item = selected.First();
            if (!item.IsBlocked) return "Solo se localizan las filas bloqueadas, las que dicen su motivo en «Estado».";
            return Selection.IsLost(item.Row.RackId) ? "Ninguna de las vistas que elegiste de este rack sigue en el dibujo: no hay nada que enseñar." : null;
        }

        /// <summary>The line the window that opens next selects, after «Localizar en el dibujo»; it is given once.</summary>
        public string TakeLocated()
        {
            var rackId = _located;
            _located = null;
            if (rackId == null && _statusOfLocating) Status = EditorStatusMessage.None; // what locating said is for the window that came after it, only
            _statusOfLocating = rackId != null && !Status.IsEmpty;
            return rackId;
        }

        /// <summary>
        /// What «Localizar en el dibujo» did: the drawing showed that rack, or it says why not. It writes nothing and the table stays as it is: the same
        /// plan, the same options, the same filters.
        /// </summary>
        public void Located(string rackId, string failure)
        {
            _located = rackId ?? throw new ArgumentNullException(nameof(rackId));
            Status = failure == null ? EditorStatusMessage.None : EditorStatusMessage.Warning(failure);
            _statusOfLocating = failure != null;
        }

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
            if (_plan != null) Include(_plan.RackIdsWithErrors, isIncluded: false);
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
                    + (ex is RackRenameException ? ex.Message : "AutoCAD no dejó escribir los nombres. El detalle está en el registro de RackCad."));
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
                return;
            }

            _rackIds = RackRenameOrdering.Order(Selection.Picks, _order).RackIds.ToList();
        }

        private void Recalculate()
        {
            if (_reading == null) return;
            _plan = RackRenamePlan.Of(_reading, new RackRenameRequest(Selection, _order, _rackIds.Select(rackId => new RackRenameEntry(rackId, !_excluded.Contains(rackId))).ToList(), _options, _drafts));
            ShowRows(_plan.Rows);
            Status = EditorStatusMessage.None;
            _statusOfLocating = false;
            foreach (var property in new[] { nameof(Plan), nameof(ApplyBlockedReason), nameof(SummaryText), nameof(ErrorsText), nameof(NoticesText), nameof(HasErrorRows), nameof(CountersText), nameof(NextBlockedReason) })
                OnPropertyChanged(property);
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

        private void Filtered()
        {
            OnPropertyChanged(nameof(IsFiltered));
            OnPropertyChanged(nameof(CountersText));
            OnPropertyChanged(nameof(NextBlockedReason));
        }

        private static bool Contains(string text, string search)
            => text != null && CultureInfo.CurrentCulture.CompareInfo.IndexOf(text, search, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

        private static string Number(int count) => count.ToString(CultureInfo.CurrentCulture);

        private static string Counted(long count, string one, string several) => count.ToString(CultureInfo.CurrentCulture) + " " + (count == 1 ? one : several);
    }
}
