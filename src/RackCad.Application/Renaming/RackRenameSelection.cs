using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Systems.Shared;

namespace RackCad.Application.Renaming
{
    /// <summary>
    /// The moment each reference of one selection was picked (I-81 §2.5). AutoCAD says what it adds and what it takes out while the user picks, and
    /// the selection it gives at the end has no order, so the order is only here. A reference taken out loses its turn; picked again, it gets a new one.
    /// </summary>
    public sealed class RackRenameTurns
    {
        private readonly Dictionary<string, (int Turn, bool IsClick)> _turns = new Dictionary<string, (int Turn, bool IsClick)>(StringComparer.Ordinal);
        private readonly int _first;
        private int _next;

        /// <param name="first">The turn of the first thing picked: one more than the last of what was already in the table.</param>
        public RackRenameTurns(int first) => _first = _next = first;

        /// <summary>What one gesture picked, all of it in one turn. One that was already picked keeps its own.</summary>
        public void Added(IReadOnlyCollection<string> referenceKeys, bool isClick)
        {
            if (referenceKeys == null) throw new ArgumentNullException(nameof(referenceKeys));
            foreach (var key in referenceKeys) _turns.TryAdd(key, (_next, isClick));
            _next++;
        }

        public void Removed(IEnumerable<string> referenceKeys)
        {
            foreach (var key in referenceKeys ?? throw new ArgumentNullException(nameof(referenceKeys))) _turns.Remove(key);
        }

        /// <summary>The turn of that reference; one nobody saw being picked (it was already selected) goes with the first turn and is no click.</summary>
        internal (int Turn, bool IsClick) Of(string referenceKey) => _turns.TryGetValue(referenceKey, out var turn) ? turn : (_first, false);
    }

    public enum RackRenamePickedKind
    {
        Rack,

        /// <summary>Anything that is not a rack of RackCad.</summary>
        NotARack,

        /// <summary>It comes from an external reference: it is not of this drawing.</summary>
        External,

        /// <summary>It has data of RackCad and no RackId.</summary>
        WithoutIdentity,

        PaperSpace,
    }

    /// <summary>One thing the user picked, as the drawing knows it. Only a rack has a RackId, a view and a place.</summary>
    public sealed record RackRenamePicked(string ReferenceKey, RackRenamePickedKind Kind, string RackId = null, DimensionViewKind View = default, double X = 0.0, double Y = 0.0, long Created = 0);

    /// <summary>What is picked to rename: the references of racks, each with its turn, and how many things were left out.</summary>
    public sealed class RackRenameSelection
    {
        public static readonly RackRenameSelection Empty = new RackRenameSelection(Array.Empty<KeyValuePair<string, RackRenamePick>>(), Array.Empty<RackRenamePickedKind>());

        private readonly IReadOnlyList<KeyValuePair<string, RackRenamePick>> _references;
        private readonly IReadOnlyList<RackRenamePickedKind> _ignored;

        private RackRenameSelection(IReadOnlyList<KeyValuePair<string, RackRenamePick>> references, IReadOnlyList<RackRenamePickedKind> ignored)
        {
            _references = references;
            _ignored = ignored;
            Picks = references.Select(reference => reference.Value).ToList();
        }

        public IReadOnlyList<RackRenamePick> Picks { get; }

        public IReadOnlyList<string> ReferenceKeys => _references.Select(reference => reference.Key).ToList();

        /// <summary>The racks picked, each one once.</summary>
        public IReadOnlyList<string> RackIds => Picks.Select(pick => pick.RackId).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        /// <summary>The turn for what is picked after all of this.</summary>
        public int NextTurn => Picks.Count == 0 ? 1 : Picks.Max(pick => pick.Turn) + 1;

        /// <summary>What was picked and left out, or null: nothing is ignored without saying so.</summary>
        public string Notice
        {
            get
            {
                if (_ignored.Count == 0) return null;
                var parts = _ignored.GroupBy(kind => kind).OrderBy(group => group.Key)
                    .Select(group => group.Count().ToString(CultureInfo.InvariantCulture) + " " + Why(group.Key, group.Count() == 1));
                return "De lo elegido se dejó fuera: " + string.Join("; ", parts) + ".";
            }
        }

        public static RackRenameSelection Of(IReadOnlyList<RackRenamePicked> picked, RackRenameTurns turns)
        {
            if (picked == null) throw new ArgumentNullException(nameof(picked));
            if (turns == null) throw new ArgumentNullException(nameof(turns));
            var references = new List<KeyValuePair<string, RackRenamePick>>();
            foreach (var one in picked.Where(one => one.Kind == RackRenamePickedKind.Rack))
            {
                var (turn, isClick) = turns.Of(one.ReferenceKey);
                references.Add(new KeyValuePair<string, RackRenamePick>(one.ReferenceKey, new RackRenamePick(one.RackId, one.View, one.X, one.Y, turn, isClick, one.Created)));
            }

            return new RackRenameSelection(references, picked.Where(one => one.Kind != RackRenamePickedKind.Rack).Select(one => one.Kind).ToList());
        }

        /// <summary>«Agregar…»: this and what was picked after it. What was already here keeps its place and its turn.</summary>
        public RackRenameSelection With(RackRenameSelection later)
        {
            if (later == null) throw new ArgumentNullException(nameof(later));
            var known = new HashSet<string>(ReferenceKeys, StringComparer.Ordinal);
            return new RackRenameSelection(_references.Concat(later._references.Where(reference => !known.Contains(reference.Key))).ToList(), _ignored.Concat(later._ignored).ToList());
        }

        private static string Why(RackRenamePickedKind kind, bool one)
            => kind switch
            {
                RackRenamePickedKind.External => one ? "de una referencia externa" : "de referencias externas",
                RackRenamePickedKind.WithoutIdentity => one ? "bloque de RackCad sin identidad" : "bloques de RackCad sin identidad",
                RackRenamePickedKind.PaperSpace => "en espacio papel",
                _ => one ? "objeto que no es un rack" : "objetos que no son racks",
            };
    }
}
