using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.Application.Systems.Shared.Access
{
    /// <summary>I-78 Lote 2: what a rule found: an error stops the drawing; a warning is only said.</summary>
    public sealed record AccessIssue(bool IsError, string Text, int? Row = null)
    {
        public static AccessIssue Error(string text, int? row = null) => new AccessIssue(true, text, row);

        public static AccessIssue Warning(string text, int? row = null) => new AccessIssue(false, text, row);
    }

    /// <summary>I-78 Lote 2: a gap in a straight run of barandal, measured along the run from its start: a stair, a gate, a ladder or a hole.</summary>
    public readonly record struct GuardrailGap(double Start, double Width)
    {
        public double End => Start + Width;
    }

    /// <summary>I-78 Lote 2: one continuous piece of a run of barandal, between two gaps or the ends of the run, measured along the run.</summary>
    public readonly record struct GuardrailSegment(double Start, double End)
    {
        public double Length => End - Start;
    }

    /// <summary>
    /// I-78 Lote 2: a straight run of barandal laid out: its pieces between the gaps, and where its posts go along it (a post at each end of
    /// each piece and the rest evenly spaced, none farther from the next than the spacing asked). The rails and the toeboard run the length
    /// of each piece; each span between two posts is a <i>tramo</i>, the unit a barandal is quoted and made in.
    /// </summary>
    public sealed record GuardrailRun(double Length, double PostSpacing, IReadOnlyList<GuardrailSegment> Segments, IReadOnlyList<double> Posts)
    {
        /// <summary>The length of rail of the run: the sum of its pieces (the gaps carry none).</summary>
        public double RailLength => Segments.Sum(s => s.Length);

        /// <summary>The spans between two posts of the same piece.</summary>
        public int Spans => Math.Max(0, Posts.Count - Segments.Count);
    }

    /// <summary>I-78 Lote 2 (ADR-0072): lays out a straight run of barandal. Pure; the page of a system places the run in the drawing.</summary>
    public static class GuardrailLayout
    {
        /// <summary>
        /// The run of <paramref name="length"/> with those <paramref name="gaps"/> (clipped to the run; gaps that touch or overlap count as one),
        /// and posts no farther apart than <paramref name="postSpacing"/>. A piece shorter than a millimetre is dropped.
        /// </summary>
        public static GuardrailRun Lay(double length, IEnumerable<GuardrailGap> gaps, double postSpacing)
        {
            if (!(length > 0)) return new GuardrailRun(Math.Max(0, length), postSpacing, Array.Empty<GuardrailSegment>(), Array.Empty<double>());
            if (!(postSpacing > 0)) throw new ArgumentOutOfRangeException(nameof(postSpacing), "La separación de postes debe ser mayor que cero.");

            var holes = (gaps ?? Enumerable.Empty<GuardrailGap>())
                .Select(g => (Start: Math.Max(0, g.Start), End: Math.Min(length, g.End)))
                .Where(g => g.End - g.Start > AccessStandards.Tolerance)
                .OrderBy(g => g.Start)
                .ToList();

            var segments = new List<GuardrailSegment>();
            var at = 0.0;
            foreach (var hole in holes)
            {
                if (hole.Start - at > AccessStandards.Tolerance) segments.Add(new GuardrailSegment(at, hole.Start));
                at = Math.Max(at, hole.End);
            }

            if (length - at > AccessStandards.Tolerance) segments.Add(new GuardrailSegment(at, length));

            var posts = new List<double>();
            foreach (var segment in segments)
            {
                var spans = Math.Max(1, (int)Math.Ceiling(segment.Length / postSpacing - 1e-9));
                for (var i = 0; i <= spans; i++) posts.Add(segment.Start + segment.Length * i / spans);
            }

            return new GuardrailRun(length, postSpacing, segments, posts);
        }

        /// <summary>The rules of a barandal: a spacing that is not a positive number stops it; past 96" between posts the rules warn.</summary>
        public static IEnumerable<AccessIssue> Check(double postSpacing)
        {
            if (!(postSpacing > 0)) yield return AccessIssue.Error("Separación de postes: escribe una medida mayor que cero.");
            else if (postSpacing > AccessStandards.GuardrailPostSpacingWarning)
                yield return AccessIssue.Warning("Separación de postes de " + AccessNumbers.Inches(postSpacing) + ": pasa de "
                                                 + AccessNumbers.Inches(AccessStandards.GuardrailPostSpacingWarning)
                                                 + ", lo más largo que se acostumbra entre postes de barandal.");
        }
    }
}
