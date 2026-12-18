using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.Shared.Access;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>
    /// I-78 Lote 2: a side of the floor as a line in plan: where it starts, which way it runs (+X or +Y, as its positions are measured) and
    /// which way is out of the floor. <see cref="At"/> gives a point at a position along it, moved into the floor by <c>inward</c>.
    /// </summary>
    public sealed record MezzanineSideLine(MezzanineSide Side, AccessPoint Start, double DirX, double DirY, double OutX, double OutY, double Length)
    {
        public AccessPoint At(double along, double inward = 0) =>
            new AccessPoint(Start.X + DirX * along - OutX * inward, Start.Y + DirY * along - OutY * inward);
    }

    /// <summary>I-78 Lote 2: the barandal of one side, laid along the line of the posts (a little inside the edge).</summary>
    public sealed record MezzanineGuardrailSide(MezzanineSide Side, MezzanineSideLine Line, GuardrailRun Run);

    /// <summary>I-78 Lote 2: an access of the page where it goes: its row (1 for the first), the access, and its stair or its ladder when it is one.</summary>
    public sealed record MezzaninePlacedAccess(int Row, MezzanineAccess Access, MezzanineSideLine Edge, StairLayout Stair = null, FixedLadderLayout Ladder = null);

    /// <summary>
    /// I-78 Lote 2: the structure of a floor with its own structure: the column lines along X and along Y (each column where two meet), the
    /// main beams along X on each column line of Y, and the secondary beams along Y, evenly spaced, resting on them. Nothing is sized.
    /// </summary>
    public sealed record MezzanineStructure(IReadOnlyList<double> ColumnXs, IReadOnlyList<double> ColumnYs, IReadOnlyList<double> JoistXs)
    {
        public int Columns => ColumnXs.Count * ColumnYs.Count;

        /// <summary>One main beam between two columns along X, on every column line of Y.</summary>
        public int MainBeams => ColumnYs.Count * Math.Max(0, ColumnXs.Count - 1);

        public double MainBeamLength => ColumnXs.Count > 1 ? ColumnXs[1] - ColumnXs[0] : 0;

        /// <summary>One secondary beam between two main beams, on every line of secondary beams.</summary>
        public int Joists => JoistXs.Count * Math.Max(0, ColumnYs.Count - 1);

        public double JoistLength => ColumnYs.Count > 1 ? ColumnYs[1] - ColumnYs[0] : 0;

        public double JoistSpacing => JoistXs.Count > 1 ? JoistXs[1] - JoistXs[0] : 0;
    }

    /// <summary>
    /// I-78 Lote 2: a floor laid out: its panels, its structure (null when it stands on racks), the barandal of each side, the posts of the
    /// whole barandal (a post at a corner of two sides counted once) and its accesses where they go. What the list of pieces counts and the
    /// plan draws.
    /// </summary>
    public sealed record MezzanineLayout(
        MezzanineFloor Floor,
        DeckPanelLayout Deck,
        MezzanineStructure Structure,
        IReadOnlyList<MezzanineGuardrailSide> Guardrails,
        IReadOnlyList<AccessPoint> Posts,
        IReadOnlyList<MezzaninePlacedAccess> Accesses)
    {
        public IEnumerable<MezzaninePlacedAccess> Of(MezzanineAccessType type) => Accesses.Where(a => a.Access.Type == type);

        /// <summary>The length of barandal of the floor (the gaps carry none).</summary>
        public double GuardrailLength => Guardrails.Sum(g => g.Run.RailLength);

        /// <summary>The spans between two posts, every side together.</summary>
        public int GuardrailSpans => Guardrails.Sum(g => g.Run.Spans);
    }

    /// <summary>I-78 Lote 2: lays out a mezzanine floor. Pure; the floor must pass <see cref="MezzanineRules"/>.</summary>
    public static class MezzanineLayoutBuilder
    {
        /// <summary>How far inside the edge the posts of the barandal stand (their center).</summary>
        public const double GuardrailInset = 2.0;

        /// <summary>The layout of <paramref name="floor"/>; null when it has an error.</summary>
        public static MezzanineLayout Build(MezzanineFloor floor)
        {
            if (!MezzanineRules.IsValid(floor)) return null;

            var deck = DeckPanelDesign.Lay(floor.Length, floor.Width, floor.PanelLength, floor.PanelWidth);
            var structure = floor.Support == MezzanineSupport.Structural ? StructureOf(floor) : null;

            var inset = Math.Min(GuardrailInset, Math.Min(floor.Length, floor.Width) / 4);
            var guardrails = new List<MezzanineGuardrailSide>();
            foreach (var side in MezzanineText.Sides.Where(floor.HasGuardrail))
            {
                var line = PostLine(floor, side, inset);
                // An access measured on the edge is the same gap on the line of the posts, moved back by the inset of its start.
                var gaps = floor.AccessesOrEmpty.Where(a => a != null && a.Side == side).Select(a => new GuardrailGap(a.Offset - inset, a.Width));
                guardrails.Add(new MezzanineGuardrailSide(side, line, GuardrailLayout.Lay(line.Length, gaps, floor.PostSpacing)));
            }

            // A post at a corner of two sides is one post: the same point, to the hundredth of an inch.
            var posts = new List<AccessPoint>();
            var seen = new HashSet<(long, long)>();
            foreach (var guardrail in guardrails)
                foreach (var post in guardrail.Run.Posts)
                {
                    var at = guardrail.Line.At(post);
                    if (seen.Add(((long)Math.Round(at.X * 100), (long)Math.Round(at.Y * 100)))) posts.Add(at);
                }

            var accesses = new List<MezzaninePlacedAccess>();
            var list = floor.AccessesOrEmpty;
            for (var i = 0; i < list.Count; i++)
            {
                var access = list[i];
                if (access == null) continue;
                var edge = Edge(floor, access.Side);
                accesses.Add(access.Type switch
                {
                    MezzanineAccessType.Stair => new MezzaninePlacedAccess(i + 1, access, edge,
                        Stair: StairDesign.Lay(new StairSpec(floor.Elevation, access.Width, floor.StairMaxRiser, floor.StairTread))),
                    MezzanineAccessType.Ladder => new MezzaninePlacedAccess(i + 1, access, edge, Ladder: FixedLadderDesign.Lay(floor.Elevation, access.Width)),
                    _ => new MezzaninePlacedAccess(i + 1, access, edge),
                });
            }

            return new MezzanineLayout(floor, deck, structure, guardrails, posts, accesses);
        }

        /// <summary>The edge of the floor on that side, where the positions of its accesses are measured.</summary>
        public static MezzanineSideLine Edge(MezzanineFloor floor, MezzanineSide side) => side switch
        {
            MezzanineSide.Front => new MezzanineSideLine(side, new AccessPoint(0, 0), 1, 0, 0, -1, floor.Length),
            MezzanineSide.Right => new MezzanineSideLine(side, new AccessPoint(floor.Length, 0), 0, 1, 1, 0, floor.Width),
            MezzanineSide.Back => new MezzanineSideLine(side, new AccessPoint(0, floor.Width), 1, 0, 0, 1, floor.Length),
            _ => new MezzanineSideLine(side, new AccessPoint(0, 0), 0, 1, -1, 0, floor.Width),
        };

        // The line of the posts of a side: the edge moved in by the inset, between the lines of the posts of the two sides next to it, so a
        // corner post of two sides is one point.
        private static MezzanineSideLine PostLine(MezzanineFloor floor, MezzanineSide side, double inset)
        {
            var edge = Edge(floor, side);
            var start = edge.At(inset, inset);
            return edge with { Start = start, Length = Math.Max(0, edge.Length - 2 * inset) };
        }

        /// <summary>
        /// The lines of columns (or of secondary beams) along <paramref name="total"/>: one at each end and as many between as keep every
        /// span at most <paramref name="span"/>, evenly spaced. The rules keep the count under <see cref="MezzanineRules.MaxPieces"/>.
        /// </summary>
        public static IReadOnlyList<double> ColumnLines(double total, double span)
        {
            var count = Math.Max(1, (int)Math.Ceiling(total / span - 1e-9));
            return Enumerable.Range(0, count + 1).Select(i => total * i / count).ToList();
        }

        private static MezzanineStructure StructureOf(MezzanineFloor floor) =>
            new MezzanineStructure(ColumnLines(floor.Length, floor.ColumnSpanX), ColumnLines(floor.Width, floor.ColumnSpanY),
                ColumnLines(floor.Length, floor.JoistSpacing));
    }
}
