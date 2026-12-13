using System;

namespace RackCad.Domain.RackFrames
{
    /// <summary>
    /// The ONE rule for a double-diagonal panel's two parallel diagonals, shared by the preview/BOM member builder and
    /// the lateral drawer so they can never drift apart. The diagonals span the full depth and are offset VERTICALLY by
    /// <paramref name="doubleSpacing"/> (a V-style celosía), each set back <paramref name="startOffset"/> from the panel's
    /// lower edge and <paramref name="endOffset"/> from its upper edge. Pure — no snapping (the caller snaps its own
    /// base elevations to the troquel grid before calling, if it can).
    /// </summary>
    public static class BracingDiagonalGeometry
    {
        public static DoubleDiagonalElevations DoubleDiagonal(
            double bottomElevation, double topElevation, double startOffset, double endOffset, double doubleSpacing)
        {
            return new DoubleDiagonalElevations(
                lowerStart: bottomElevation + startOffset,
                lowerEnd: topElevation - (endOffset + doubleSpacing),
                upperStart: bottomElevation + startOffset + doubleSpacing,
                upperEnd: topElevation - endOffset);
        }

        /// <summary>
        /// The ONE rule for a «Celosía en K» panel (I-76, decided by the Owner on 2026-12-13): two diagonals leave the ends of one post,
        /// set back <paramref name="startOffset"/> and <paramref name="endOffset"/> from the panel's horizontals, and meet at mid-height
        /// of the other post, <paramref name="nodeSpacing"/> apart as the two diagonals of a double diagonal are. The node is a whole
        /// number of <paramref name="paso"/> above the bottom, so it lands on a troquel when the bottom does. Which post takes the node
        /// is the caller's: the one the lower diagonal rises to. <see cref="KBracingElevations.Fits"/> is false when the panel is too
        /// short for the two diagonals to rise; the caller then draws the panel's single diagonal.
        /// </summary>
        public static KBracingElevations KBracing(
            double bottomElevation, double topElevation, double startOffset, double endOffset, double nodeSpacing, double paso)
        {
            var spacing = Math.Max(0.0, nodeSpacing);
            var half = ((topElevation - bottomElevation) - spacing) / 2.0;
            var nodeLow = bottomElevation + (paso > 0.0 ? Math.Round(half / paso, MidpointRounding.AwayFromZero) * paso : half);
            return new KBracingElevations(
                lowerStart: bottomElevation + startOffset,
                lowerEnd: nodeLow,
                upperStart: nodeLow + spacing,
                upperEnd: topElevation - endOffset);
        }
    }

    /// <summary>The two diagonals of a «Celosía en K» panel: the lower one rises from the far post to the node, the upper one from
    /// the node to the far post. Every elevation is absolute.</summary>
    public readonly struct KBracingElevations
    {
        private const double Tolerance = 1e-6;

        public KBracingElevations(double lowerStart, double lowerEnd, double upperStart, double upperEnd)
        {
            LowerStart = lowerStart;
            LowerEnd = lowerEnd;
            UpperStart = upperStart;
            UpperEnd = upperEnd;
        }

        public double LowerStart { get; }
        public double LowerEnd { get; }
        public double UpperStart { get; }
        public double UpperEnd { get; }

        /// <summary>Both diagonals rise: the node is above the lower start and below the upper end.</summary>
        public bool Fits => LowerEnd - LowerStart > Tolerance && UpperEnd - UpperStart > Tolerance;
    }

    /// <summary>The start/end elevations of the two parallel diagonals of a double-diagonal panel (lower + upper).</summary>
    public readonly struct DoubleDiagonalElevations
    {
        public DoubleDiagonalElevations(double lowerStart, double lowerEnd, double upperStart, double upperEnd)
        {
            LowerStart = lowerStart;
            LowerEnd = lowerEnd;
            UpperStart = upperStart;
            UpperEnd = upperEnd;
        }

        public double LowerStart { get; }
        public double LowerEnd { get; }
        public double UpperStart { get; }
        public double UpperEnd { get; }
    }
}
