using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace RackCad.StructuralSections.Visor
{
    /// <summary>The three conditions of the rule (§5.3 of the design). A role passes only when it breaks none of them.</summary>
    public enum RuleCondition
    {
        /// <summary>Every straight piece of the engine lies whole on one line of the table.</summary>
        NothingExtra = 1,

        /// <summary>The pieces of the engine cover every stroke of the table from end to end.</summary>
        NothingMissing = 2,

        /// <summary>As many strokes as the table, no repeated length, and every contour closed and walked once.</summary>
        NothingRepeatedOrSplit = 3
    }

    public sealed class RuleBreach
    {
        public RuleBreach(RuleCondition condition, string message)
        {
            Condition = condition;
            Message = message;
        }

        public RuleCondition Condition { get; }

        public string Message { get; }

        public override string ToString() => Message;
    }

    /// <summary>What the rule says about one role of one drawing.</summary>
    public sealed class RoleComparison
    {
        public RoleComparison(
            StrokeRole role, int tableCount, int engineCount, double repeatedLength, double? difference, IReadOnlyList<RuleBreach> breaches)
        {
            Role = role;
            TableCount = tableCount;
            EngineCount = engineCount;
            RepeatedLength = repeatedLength;
            Difference = difference;
            Breaches = breaches;
        }

        public StrokeRole Role { get; }

        public int TableCount { get; }

        public int EngineCount { get; }

        /// <summary>Delivered length minus covered length, in inches. The distance cannot see it.</summary>
        public double RepeatedLength { get; }

        /// <summary>
        /// The figure that is SHOWN: how far apart the two drawings get, in inches. Null when one of the two lacks the role. It does not
        /// decide anything: a repeated line gives 0 and still does not match.
        /// </summary>
        public double? Difference { get; }

        public IReadOnlyList<RuleBreach> Breaches { get; }

        public bool Matches => Breaches.Count == 0;
    }

    public sealed class ViewComparison
    {
        public ViewComparison(DrawingView view, IReadOnlyList<RoleComparison> roles)
        {
            View = view;
            Roles = roles;
        }

        public DrawingView View { get; }

        public IReadOnlyList<RoleComparison> Roles { get; }

        public bool Matches => Roles.Count > 0 && Roles.All(role => role.Matches);
    }

    /// <summary>
    /// Compares a drawing of the engine with the table. It only measures: it neither cleans, sorts nor removes anything from what the
    /// engine delivers, and there are no exceptions (§5.3). It does not know the engine, only neutral strokes.
    /// </summary>
    public static class ComparisonRule
    {
        /// <summary>How far a point may be from its line. The same value the engine uses for lengths.</summary>
        public const double PointTolerance = 1e-9;

        /// <summary>How far a straight piece may be from the arc it approximates. The same value the engine draws arcs with.</summary>
        public const double ChordTolerance = 0.001;

        /// <summary>How much repeated length is still rounding. The same value the engine merges lines with.</summary>
        public const double RepeatedLengthTolerance = 1e-7;

        public static ViewComparison Compare(DrawingView view, IReadOnlyList<ReferenceStroke> table, IReadOnlyList<DrawnStroke> engine)
        {
            if (table == null || table.Count == 0)
            {
                throw new VisorException("No hay tabla para la vista «" + VisorNames.Of(view) + "»: sin tabla no hay veredicto.");
            }

            if (engine == null)
            {
                throw new ArgumentNullException(nameof(engine));
            }

            return new ViewComparison(view, VisorNames.AllRoles
                .Where(role => table.Any(stroke => stroke.Role == role) || engine.Any(stroke => stroke.Role == role))
                .Select(role => CompareRole(
                    role,
                    table.Where(stroke => stroke.Role == role).ToArray(),
                    engine.Where(stroke => stroke.Role == role).ToArray()))
                .ToArray());
        }

        private static RoleComparison CompareRole(StrokeRole role, ReferenceStroke[] table, DrawnStroke[] engine)
        {
            var breaches = new List<RuleBreach>();
            var isContour = table.Any(stroke => stroke.IsClosed);
            var sides = table.SelectMany(stroke => stroke.Sides).ToArray();
            var covered = sides.ToDictionary(side => side, side => new List<Span>());

            var extra = 0;

            foreach (var (from, to) in engine.SelectMany(stroke => stroke.Segments()))
            {
                var isOnTheTable = false;

                foreach (var side in sides)
                {
                    if (TryPlace(side, from, to, out var span))
                    {
                        covered[side].Add(span);
                        isOnTheTable = true;
                    }
                }

                extra += isOnTheTable ? 0 : 1;
            }

            // ---- 1. nothing extra
            if (extra > 0)
            {
                breaches.Add(new RuleBreach(RuleCondition.NothingExtra, "sobran " + Count(extra) + " tramos que no caen sobre la tabla"));
            }

            // ---- 2. nothing missing
            var missing = sides.Count(side => !CoversWhole(side, covered[side]));

            if (missing > 0)
            {
                breaches.Add(new RuleBreach(RuleCondition.NothingMissing, "faltan " + Count(missing) + " lados de la tabla, enteros o en parte"));
            }

            // ---- 3. nothing repeated or split
            if (engine.Length != table.Length)
            {
                breaches.Add(new RuleBreach(RuleCondition.NothingRepeatedOrSplit,
                    "la tabla tiene " + Count(table.Length) + " trazos y el motor entrega " + Count(engine.Length)));
            }

            // A contour is measured on the section, where an arc is an arc; a line, on what the engine delivers.
            var repeated = isContour
                ? covered.Sum(pair => RepeatedOnSide(pair.Key, pair.Value))
                : RepeatedLength(engine);

            if (Math.Abs(repeated) > RepeatedLengthTolerance)
            {
                breaches.Add(new RuleBreach(RuleCondition.NothingRepeatedOrSplit,
                    "hay " + repeated.ToString("0.0000", CultureInfo.InvariantCulture) + " in de largo repetido"));
            }

            if (isContour)
            {
                var open = engine.Count(stroke => !stroke.IsClosed);

                if (open > 0)
                {
                    breaches.Add(new RuleBreach(RuleCondition.NothingRepeatedOrSplit, Count(open) + " contornos llegan sin marcar como cerrados"));
                }

                var notWalkedOnce = table.Count(contour => engine.Count(stroke => stroke.IsClosed && WalksOnce(contour, stroke)) != 1);

                if (notWalkedOnce > 0)
                {
                    breaches.Add(new RuleBreach(RuleCondition.NothingRepeatedOrSplit,
                        Count(notWalkedOnce) + " contornos de la tabla no tienen uno del motor que los recorra una sola vez"));
                }
            }

            return new RoleComparison(role, table.Length, engine.Length, repeated, StrokeDistance.Between(table, engine), breaches);
        }

        /// <summary>
        /// The repeated length of some strokes on their own, with no table: what they deliver minus what they cover. Each piece only
        /// counts the part that an earlier one already drew on the same line, so the order does not matter.
        /// </summary>
        public static double RepeatedLength(IEnumerable<DrawnStroke> strokes)
        {
            var segments = strokes.SelectMany(stroke => stroke.Segments()).ToArray();
            var total = 0.0;

            for (var i = 0; i < segments.Length; i++)
            {
                var drawn = new List<Span>();

                for (var j = 0; j < i; j++)
                {
                    if (TryOverlap(segments[i], segments[j], out var overlap))
                    {
                        drawn.Add(overlap);
                    }
                }

                total += Covered(drawn);
            }

            return total;
        }

        /// <summary>
        /// Which part of a straight piece another one already drew, in inches from its start. The longer of the two is the one that sets
        /// the line: the tilt of a short piece, however small, grows along a long one and would hide that they overlap.
        /// </summary>
        private static bool TryOverlap((DrawingPoint From, DrawingPoint To) piece, (DrawingPoint From, DrawingPoint To) other, out Span overlap)
        {
            overlap = default;

            var length = Distance(piece.From, piece.To);
            var otherLength = Distance(other.From, other.To);
            var pieceSetsTheLine = length >= otherLength;
            var (line, lineLength, near) = pieceSetsTheLine ? (piece, length, other) : (other, otherLength, piece);

            if (Math.Min(length, otherLength) <= PointTolerance)
            {
                return false;
            }

            var side = new ReferenceSide(line.From, line.To, 0.0);
            var from = Along(side, lineLength, near.From, out var fromOffset);
            var to = Along(side, lineLength, near.To, out var toOffset);
            var common = new Span(Math.Max(0.0, Math.Min(from, to)), Math.Min(lineLength, Math.Max(from, to)));

            // On the same line as far as the engine is concerned: it merges lines this close to each other.
            if (fromOffset > RepeatedLengthTolerance || toOffset > RepeatedLengthTolerance || common.To <= common.From)
            {
                return false;
            }

            if (pieceSetsTheLine)
            {
                overlap = common;
                return true;
            }

            // Measured on the other one: taken back to this piece.
            var start = (common.From - from) / (to - from) * length;
            var end = (common.To - from) / (to - from) * length;
            overlap = new Span(Math.Min(start, end), Math.Max(start, end));
            return true;
        }

        /// <summary>Whether a contour of the engine goes once, and only once, round every side of a contour of the table.</summary>
        private static bool WalksOnce(ReferenceStroke contour, DrawnStroke stroke)
        {
            var walked = contour.Sides.ToDictionary(side => side, side => new List<Span>());

            foreach (var (from, to) in stroke.Segments())
            {
                var side = contour.Sides.FirstOrDefault(candidate => TryPlace(candidate, from, to, out _));

                if (side == null)
                {
                    return false;
                }

                TryPlace(side, from, to, out var span);
                walked[side].Add(span);
            }

            return walked.All(pair => CoversWhole(pair.Key, pair.Value) && RepeatedOnSide(pair.Key, pair.Value) <= RepeatedLengthTolerance);
        }

        /// <summary>Whether a straight piece lies whole on a side of the table and, if it does, which part of it, in inches from its start.</summary>
        private static bool TryPlace(ReferenceSide side, DrawingPoint from, DrawingPoint to, out Span span)
        {
            double start, end;
            var length = LengthOf(side);

            if (side.Arc == null)
            {
                start = Along(side, length, from, out var fromOffset);
                end = Along(side, length, to, out var toOffset);
                span = new Span(Math.Min(start, end), Math.Max(start, end));

                return IsOn(length, start, fromOffset) && IsOn(length, end, toOffset);
            }

            start = AlongArc(side.Arc, from, out var fromError);
            end = AlongArc(side.Arc, to, out var toError);
            span = new Span(Math.Min(start, end), Math.Max(start, end));

            // The chord is furthest from its arc in the middle.
            var separation = side.Arc.Radius * (1.0 - Math.Cos((span.To - span.From) / side.Arc.Radius / 2.0));

            return IsOn(length, start, fromError) && IsOn(length, end, toError) && separation <= ChordTolerance;
        }

        /// <summary>Whether a point is on a side: what it strays sideways and what it goes past the end count together.</summary>
        private static bool IsOn(double length, double along, double offset)
        {
            var past = Math.Max(0.0, Math.Max(-along, along - length));
            return Math.Sqrt((past * past) + (offset * offset)) <= PointTolerance;
        }

        /// <summary>How far along a straight side a point falls, and how far from its line it is.</summary>
        private static double Along(ReferenceSide side, double length, DrawingPoint point, out double offset)
        {
            var dh = (side.To.H - side.From.H) / length;
            var dv = (side.To.V - side.From.V) / length;
            var h = point.H - side.From.H;
            var v = point.V - side.From.V;

            offset = Math.Abs((dh * v) - (dv * h));
            return (dh * h) + (dv * v);
        }

        /// <summary>The same on an arc: the projection is undone first, so it is measured where the arc is a circle.</summary>
        private static double AlongArc(ReferenceArc arc, DrawingPoint point, out double offset)
        {
            var section = arc.Plane.ToSection(point);
            var x = section.H - arc.Center.H;
            var y = section.V - arc.Center.V;

            offset = Math.Abs(Math.Sqrt((x * x) + (y * y)) - arc.Radius);

            // Between -180 and 180 degrees from the start, in the direction of the arc. No arc of the table reaches 180.
            var angle = Math.Sign(arc.Sweep) * (Math.Atan2(y, x) - arc.StartAngle);
            return Math.IEEERemainder(angle, 2.0 * Math.PI) * arc.Radius;
        }

        /// <summary>What is measured along the side: inches of drawing on a line, angle times radius on an arc.</summary>
        private static double LengthOf(ReferenceSide side) => side.Arc == null ? Distance(side.From, side.To) : side.Arc.Length;

        private static bool CoversWhole(ReferenceSide side, IEnumerable<Span> spans)
        {
            var reached = 0.0;

            foreach (var span in spans.OrderBy(span => span.From))
            {
                if (span.From > reached + PointTolerance)
                {
                    return false;
                }

                reached = Math.Max(reached, span.To);
            }

            return reached >= LengthOf(side) - PointTolerance;
        }

        /// <summary>The repeated length on one side, taken to the plane of the section.</summary>
        private static double RepeatedOnSide(ReferenceSide side, IReadOnlyList<Span> spans) =>
            (spans.Sum(span => span.To - span.From) - Covered(spans)) * side.SectionLength / LengthOf(side);

        private static double Covered(IEnumerable<Span> spans)
        {
            var total = 0.0;
            var reached = double.NegativeInfinity;

            foreach (var span in spans.OrderBy(span => span.From))
            {
                total += Math.Max(0.0, span.To - Math.Max(span.From, reached));
                reached = Math.Max(reached, span.To);
            }

            return total;
        }

        private static double Distance(DrawingPoint a, DrawingPoint b) =>
            Math.Sqrt(((b.H - a.H) * (b.H - a.H)) + ((b.V - a.V) * (b.V - a.V)));

        private static string Count(int value) => value.ToString(CultureInfo.InvariantCulture);

        private readonly struct Span
        {
            public Span(double from, double to)
            {
                From = from;
                To = to;
            }

            public double From { get; }

            public double To { get; }
        }
    }
}
