using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.Shared;

namespace RackCad.Application.Renaming
{
    /// <summary>In which order a batch takes its identifiers (I-81 §2.5).</summary>
    public enum RackRenameOrder
    {
        Clicks,
        LeftToRight,
        RightToLeft,
        TopToBottom,
        BottomToTop,

        /// <summary>The order the user left in the table.</summary>
        Manual,
    }

    /// <summary>
    /// One reference of a rack as it was selected. The point is the centre of its geometry in the UCS that was active when it was selected, so
    /// neither the insertion point nor a mirror of the block counts. <see cref="Turn"/> is the moment it was picked: every click has its own, and
    /// what one window picked shares one. <see cref="Created"/> is the place of the reference among those of the drawing, in the order they were made.
    /// </summary>
    public sealed record RackRenamePick(string RackId, DimensionViewKind View, double X, double Y, int Turn, bool IsClick, long Created);

    /// <summary>The racks in order, and what has to be said about how they were ordered (null when nothing).</summary>
    public sealed record RackRenameOrdered(IReadOnlyList<string> RackIds, string Notice);

    /// <summary>The order of a selection (I-81 §2.5). Pure and stable: the same picks always give the same order.</summary>
    public static class RackRenameOrdering
    {
        /// <summary>Two centres closer than this, in drawing units, are in the same row or column.</summary>
        public const double Tolerance = 0.01;

        private static readonly DimensionViewKind[] ViewPreference = { DimensionViewKind.Planta, DimensionViewKind.Frontal, DimensionViewKind.Lateral };

        /// <summary>The order a selection opens with: the one of the clicks when every rack was picked by one, and from left to right otherwise.</summary>
        public static RackRenameOrder Initial(IReadOnlyList<RackRenamePick> picks)
            => picks != null && picks.Count > 0 && FirstTurns(picks).All(first => first.IsClick) ? RackRenameOrder.Clicks : RackRenameOrder.LeftToRight;

        public static RackRenameOrdered Order(IReadOnlyList<RackRenamePick> picks, RackRenameOrder order)
        {
            if (picks == null) throw new ArgumentNullException(nameof(picks));
            if (order == RackRenameOrder.Manual) throw new ArgumentException("El orden manual es el de la tabla: no se calcula.", nameof(order));
            // One class of view for all of them, whatever part of them is put in order: a window among the clicks too.
            var racks = ByRack(picks);
            DimensionViewKind? common = null;
            foreach (var view in ViewPreference)
            {
                if (common == null && racks.All(rack => rack.Any(pick => pick.View == view))) common = view;
            }

            return order == RackRenameOrder.Clicks ? ByClicks(picks, common) : ByDirection(picks, order, common);
        }

        private static RackRenameOrdered ByClicks(IReadOnlyList<RackRenamePick> picks, DimensionViewKind? common)
        {
            var first = FirstTurns(picks);
            var notices = new List<string>();
            if (!first.All(pick => pick.IsClick)) notices.Add("Lo que se eligió con una ventana o antes de la orden no tiene orden de clic: ocupa su turno de izquierda a derecha.");
            var ids = new List<string>();
            foreach (var turn in first.GroupBy(pick => pick.Turn).OrderBy(turn => turn.Key))
            {
                // What one window picked has no order of its own: it goes from left to right, in the place of that window.
                var members = new HashSet<string>(turn.Select(pick => pick.RackId), StringComparer.OrdinalIgnoreCase);
                if (members.Count == 1)
                {
                    ids.Add(turn.First().RackId);
                    continue;
                }

                var inside = ByDirection(picks.Where(pick => members.Contains(pick.RackId)).ToList(), RackRenameOrder.LeftToRight, common);
                ids.AddRange(inside.RackIds);
                if (inside.Notice != null && !notices.Contains(inside.Notice)) notices.Add(inside.Notice);
            }

            return new RackRenameOrdered(ids, notices.Count == 0 ? null : string.Join(" ", notices));
        }

        private static RackRenameOrdered ByDirection(IReadOnlyList<RackRenamePick> picks, RackRenameOrder order, DimensionViewKind? common)
        {
            var horizontal = order == RackRenameOrder.LeftToRight || order == RackRenameOrder.RightToLeft;
            var sign = order == RackRenameOrder.RightToLeft || order == RackRenameOrder.TopToBottom ? -1.0 : 1.0;
            double Along(RackRenamePick pick) => sign * (horizontal ? pick.X : pick.Y);
            double Across(RackRenamePick pick) => horizontal ? -pick.Y : pick.X; // ties read naturally: downwards, or to the right

            var racks = ByRack(picks);
            var places = racks
                .Select(rack =>
                {
                    var view = common ?? ViewPreference.First(candidate => rack.Any(pick => pick.View == candidate));
                    return Level(rack.Where(pick => pick.View == view).ToList()).First();
                })
                .ToList();

            // What is still level goes by the moment it was picked and, inside one window, by its age: never by the order AutoCAD lists it.
            IEnumerable<RackRenamePick> Level(IReadOnlyList<RackRenamePick> some)
                => Grouped(some, Along).SelectMany(row => Grouped(row, Across).SelectMany(same => same.OrderBy(pick => pick.Turn).ThenBy(pick => pick.Created)));

            return new RackRenameOrdered(Level(places).Select(pick => pick.RackId).ToList(), common == null && racks.Count > 1
                ? "Los racks elegidos no comparten una misma clase de vista: cada uno se ordena por la suya (planta, frontal o lateral)."
                : null);
        }

        /// <summary>Ordered by that value and split where it jumps that much, so rows do not depend on which rack is looked at first.</summary>
        private static IEnumerable<IReadOnlyList<RackRenamePick>> Grouped(IReadOnlyList<RackRenamePick> picks, Func<RackRenamePick, double> value)
        {
            var group = new List<RackRenamePick>();
            foreach (var pick in picks.OrderBy(value))
            {
                if (group.Count > 0 && value(pick) - value(group[group.Count - 1]) >= Tolerance - NoiseOf(value(pick), value(group[group.Count - 1])))
                {
                    yield return group;
                    group = new List<RackRenamePick>();
                }

                group.Add(pick);
            }

            if (group.Count > 0) yield return group;
        }

        // A centre that was moved or turned is off by some of the last bits of its coordinates, so a jump of just the tolerance may come back a little
        // short. It is what those two values may have lost, and nothing else: with the other coordinate, or another rack, two that are level would not
        // be apart from a third one by the same jump, and the order would depend on which of them was listed last.
        private static double NoiseOf(double one, double other)
        {
            var largest = Math.Max(Math.Abs(one), Math.Abs(other));
            return Math.Min(8 * (Math.BitIncrement(largest) - largest), Tolerance / 2);
        }

        private static List<RackRenamePick> FirstTurns(IReadOnlyList<RackRenamePick> picks)
            => ByRack(picks).Select(rack => rack.OrderBy(pick => pick.Turn).ThenBy(pick => pick.Created).First()).ToList();

        private static List<List<RackRenamePick>> ByRack(IReadOnlyList<RackRenamePick> picks)
            => picks.GroupBy(pick => pick.RackId, StringComparer.OrdinalIgnoreCase).Select(rack => rack.ToList()).ToList();
    }
}
