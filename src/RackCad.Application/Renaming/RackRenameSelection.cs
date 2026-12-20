using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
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

    /// <summary>One thing the user picked, as the drawing has it now. Only a rack has a RackId, a view, a place and the definition it draws.</summary>
    public sealed record RackRenamePicked(
        string ReferenceKey, RackRenamePickedKind Kind, string RackId = null, DimensionViewKind View = default, BigInteger X = default, BigInteger Y = default, long Created = 0,
        string DefinitionKey = null);

    /// <summary>What is picked to rename: the references of racks, each with its turn, and how many things were left out.</summary>
    public sealed class RackRenameSelection
    {
        public static readonly RackRenameSelection Empty = new RackRenameSelection(Array.Empty<Reference>(), Array.Empty<RackRenamePickedKind>());

        private readonly IReadOnlyList<Reference> _references;
        private readonly IReadOnlyList<RackRenamePickedKind> _ignored;
        private readonly HashSet<string> _lost;

        private RackRenameSelection(IReadOnlyList<Reference> references, IReadOnlyList<RackRenamePickedKind> ignored)
        {
            _references = references;
            _ignored = ignored;
            _lost = new HashSet<string>(references.Select(reference => reference.Pick.RackId), StringComparer.OrdinalIgnoreCase);
            _lost.ExceptWith(references.Where(reference => reference.IsHere).Select(reference => reference.Pick.RackId));
            Picks = references.Where(reference => reference.IsHere || _lost.Contains(reference.Pick.RackId)).Select(reference => reference.Pick).ToList();
        }

        // IsHere: the last time the drawing was looked at, that reference was in it and drew the rack it was picked for.
        private sealed record Reference(string Key, RackRenamePick Pick, bool IsHere);

        /// <summary>The references that count for the order: those that still draw their rack and, of a rack that lost them all, where they were.</summary>
        public IReadOnlyList<RackRenamePick> Picks { get; }

        public IReadOnlyList<string> ReferenceKeys => _references.Select(reference => reference.Key).Distinct(StringComparer.Ordinal).ToList();

        /// <summary>The racks picked, each one once.</summary>
        public IReadOnlyList<string> RackIds => Picks.Select(pick => pick.RackId).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        /// <summary>The turn for what is picked after all of this.</summary>
        public int NextTurn => _references.Count == 0 ? 1 : _references.Max(reference => reference.Pick.Turn) + 1; // also after the ones that do not count now: they may come back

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
            var references = new List<Reference>();
            foreach (var one in picked.Where(one => one.Kind == RackRenamePickedKind.Rack))
            {
                var (turn, isClick) = turns.Of(one.ReferenceKey);
                references.Add(new Reference(one.ReferenceKey, new RackRenamePick(one.RackId, one.View, one.X, one.Y, turn, isClick, one.Created), true));
            }

            return new RackRenameSelection(references, picked.Where(one => one.Kind != RackRenamePickedKind.Rack).Select(one => one.Kind).ToList());
        }

        /// <summary>«Agregar…»: this and what was picked after it. What was already here keeps its place and its turn.</summary>
        public RackRenameSelection With(RackRenameSelection later)
        {
            if (later == null) throw new ArgumentNullException(nameof(later));
            var known = new HashSet<string>(_references.Where(reference => reference.IsHere).Select(reference => reference.Key), StringComparer.Ordinal);
            // One that drew another rack when it was picked before counts for the one it draws now: the user has just picked it.
            return new RackRenameSelection(_references.Concat(later._references.Where(reference => !known.Contains(reference.Key))).ToList(), _ignored.Concat(later._ignored).ToList());
        }

        /// <summary>
        /// The same selection on what the drawing has now of its references (I-81 §2.8): each one where it is, with its turn. One that is gone, or that
        /// draws another rack, does not count: nobody picked that other rack.
        /// </summary>
        public RackRenameSelection Now(IReadOnlyList<RackRenamePicked> found)
        {
            if (found == null) throw new ArgumentNullException(nameof(found));
            var racks = found.Where(one => one.Kind == RackRenamePickedKind.Rack).ToDictionary(one => one.ReferenceKey, StringComparer.Ordinal);
            return new RackRenameSelection(
                _references.Select(reference => racks.TryGetValue(reference.Key, out var one) && string.Equals(one.RackId, reference.Pick.RackId, StringComparison.OrdinalIgnoreCase)
                    ? new Reference(reference.Key, reference.Pick with { View = one.View, X = one.X, Y = one.Y, Created = one.Created }, true)
                    : reference with { IsHere = false }).ToList(),
                _ignored);
        }

        /// <summary>Whether nothing of what was picked of that rack draws it any more: then nobody can say that it is the one the user wants.</summary>
        public bool IsLost(string rackId) => _lost.Contains(rackId);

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
