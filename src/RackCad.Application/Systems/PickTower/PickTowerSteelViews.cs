using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 16, ADR-0088): the steel of the tunnels in the views of the tower, as lines. Every piece is seen as the pages of I-88 see it, with what is behind something hidden
    /// (<see cref="SteelColumnViews"/>), and placed where the plan put it. The cut shows the frame of its line, the separators it cuts and the beams across it; the face of a side, the
    /// outer frame of each tunnel across of that side, with what is behind it hidden; the plan of the floor, everything from above, dashed, as it is over the cut, but the columns and
    /// their bases. The holes, which are circles, are not drawn here: each piece has them in its own drawing and in the BOM.
    /// </summary>
    internal static class PickTowerSteelViews
    {
        private static readonly IReadOnlyList<PickTowerLine> None = Array.Empty<PickTowerLine>();

        // How each piece is looked at, in its own coordinates: X along it, Y up, Z its front.
        private static readonly SteelEye FromFront = SteelEye.Front;
        private static readonly SteelEye FromBack = new SteelEye(new SteelPoint(0, 0, -1), new SteelPoint(1, 0, 0), new SteelPoint(0, 1, 0));
        private static readonly SteelEye AcrossFromTop = new SteelEye(new SteelPoint(0, 1, 0), new SteelPoint(1, 0, 0), new SteelPoint(0, 0, -1));
        private static readonly SteelEye AlongFromTop = new SteelEye(new SteelPoint(0, 1, 0), new SteelPoint(0, 0, 1), new SteelPoint(1, 0, 0));

        private static readonly HashSet<SteelColumnPieceKind> OfBase = new HashSet<SteelColumnPieceKind>
        {
            SteelColumnPieceKind.BasePlate, SteelColumnPieceKind.Grout, SteelColumnPieceKind.Washer, SteelColumnPieceKind.Nut, SteelColumnPieceKind.Rod, SteelColumnPieceKind.Gusset,
        };

        /// <summary>The steel in the cut of a front: the frame of the line it shows, the separators it cuts and the beams of a tunnel across it cuts.</summary>
        public static IEnumerable<PickTowerLine> Section(PickTowerPlans plans, int front)
        {
            var steel = plans.Steel;
            if (steel.Elements.Count == 0) return None;
            var line = plans.Layout.CutLineOf(front);
            // The cut is inside the front: the line after it is seen from its front, the one before it from its back.
            var eye = line == front ? FromFront : FromBack;
            var lines = new List<PickTowerLine>();
            var seen = new Dictionary<string, IReadOnlyList<SteelColumnShape>>(StringComparer.Ordinal);
            foreach (var element in steel.Elements.Where(one => !one.IsAlong && one.Kind is PickTowerSteelKind.Central or PickTowerSteelKind.Junction or PickTowerSteelKind.EdgeBeam && one.Line == line))
                lines.AddRange(Placed(Seen(seen, element, eye), point => new Point2D(element.OriginX + point.X, point.Y)));

            // The separators of a tunnel across that has this front are one behind the other along it: one of each row is seen, the same from any of its fronts, as the fronts
            // of a tunnel share their cut when nothing else tells them apart (the separators go at equal parts of the whole tunnel, not of each front).
            var tunnels = Enumerable.Range(0, plans.Rack.CrossTunnels?.Count ?? 0).Where(i => plans.Rack.CrossTunnels[i]?.Covers(front) == true).ToHashSet();
            foreach (var element in steel.Elements.Where(one => one.Kind == PickTowerSteelKind.CrossTie && tunnels.Contains(one.Cross)).GroupBy(one => (one.Cross, one.Row)).Select(rows => rows.First()))
                lines.AddRange(Placed(Seen(seen, element, eye), point => new Point2D(element.OriginX + point.X, point.Y)));

            // What runs along the tower is cut: the separators of the central tunnel in this front, and the frames of a tunnel across that has it.
            foreach (var element in steel.Elements.Where(one => one.IsAlong && (one.Kind == PickTowerSteelKind.CentralTie ? one.Line == front : tunnels.Contains(one.Cross))))
                foreach (var contour in element.Beam.Section.Contour())
                    lines.AddRange(Outline(contour.Select(point => new Point2D(element.OriginX + point.X, element.BeamTop + point.Y)).ToList(), true, PickTowerLineKind.Steel));
            return lines;
        }

        /// <summary>The steel in the face of a side: the outer frame of each tunnel across of that side, and what is behind it, hidden.</summary>
        public static IEnumerable<PickTowerLine> Face(PickTowerPlans plans, PickTowerSide side)
        {
            var steel = plans.Steel;
            if (steel.Elements.Count == 0) return None;
            var lines = new List<PickTowerLine>();
            var seen = new Dictionary<string, IReadOnlyList<SteelColumnShape>>(StringComparer.Ordinal);
            // The front of a frame along the tower is towards side B: from side A it is seen from its back.
            var eye = side == PickTowerSide.B ? FromFront : FromBack;
            for (var i = 0; i < (plans.Rack.CrossTunnels?.Count ?? 0); i++)
            {
                if (plans.Rack.CrossTunnels[i]?.Side != side) continue;
                var frames = steel.Elements.Where(one => one.Cross == i && one.Kind is PickTowerSteelKind.Cross or PickTowerSteelKind.Transfer).OrderBy(one => one.Row).ToList();
                if (frames.Count == 0) continue;
                var outer = frames[frames.Count - 1];
                lines.AddRange(Placed(Seen(seen, outer, eye), point => new Point2D(outer.OriginY + point.X, point.Y)));

                // Behind its beam: the separators, end on, and the bottom of a deeper beam.
                var bottom = outer.BeamTop - outer.Beam.Section.Height;
                foreach (var tie in steel.Elements.Where(one => one.Kind == PickTowerSteelKind.CrossTie && one.Cross == i).GroupBy(one => Math.Round(one.OriginY, 3)).Select(same => same.First()))
                    foreach (var contour in tie.Beam.Section.Contour())
                        lines.AddRange(Outline(contour.Select(point => new Point2D(tie.OriginY - point.X, tie.BeamTop + point.Y)).ToList(), true, PickTowerLineKind.SteelHidden));
                foreach (var deeper in frames.Where(one => one.BeamTop - one.Beam.Section.Height < bottom - 1e-6))
                {
                    var (start, end) = (deeper.OriginY + deeper.BeamStart, deeper.OriginY + deeper.BeamStart + deeper.Beam.Beam.Length);
                    var low = deeper.BeamTop - deeper.Beam.Section.Height;
                    lines.Add(new PickTowerLine(start, low, end, low, PickTowerLineKind.SteelHidden));
                    lines.Add(new PickTowerLine(start, bottom, start, low, PickTowerLineKind.SteelHidden));
                    lines.Add(new PickTowerLine(end, bottom, end, low, PickTowerLineKind.SteelHidden));
                }
            }

            return lines;
        }

        /// <summary>The steel in the plan of the floor: over the cut, dashed, but the columns, cut, and their bases on the floor.</summary>
        public static IEnumerable<PickTowerLine> Plan(PickTowerPlans plans, int level)
        {
            var steel = plans.Steel;
            if (level != 0 || steel.Elements.Count == 0) return None;
            var lines = new List<PickTowerLine>();
            var seen = new Dictionary<string, (IReadOnlyList<SteelColumnShape> Base, IReadOnlyList<SteelColumnShape> Over, IReadOnlyList<IReadOnlyList<Point2D>> Cut)>(StringComparer.Ordinal);
            foreach (var element in steel.Elements)
            {
                var key = element.Key + (element.IsAlong ? "|along" : "|across");
                if (!seen.TryGetValue(key, out var shapes)) seen[key] = shapes = FromTop(element);
                Point2D Map(Point2D point) => new Point2D(element.OriginX + point.X, element.OriginY + point.Y);
                lines.AddRange(Placed(shapes.Base, Map));
                lines.AddRange(Placed(shapes.Over, Map, hidden: true));
                foreach (var contour in shapes.Cut) lines.AddRange(Outline(contour.Select(Map).ToList(), true, PickTowerLineKind.Steel));
            }

            return lines;
        }

        // ------------------------------------------------------------------ helpers

        private static IReadOnlyList<SteelColumnShape> Seen(Dictionary<string, IReadOnlyList<SteelColumnShape>> seen, PickTowerSteelElement element, SteelEye eye)
        {
            var key = element.Key + (eye.Viewer.Z < 0 ? "|back" : "|front");
            return seen.TryGetValue(key, out var known) ? known : seen[key] = SteelColumnViews.Whole(eye, element.Pieces, Array.Empty<IReadOnlyList<Point2D>>());
        }

        // From the top, in the coordinates of the piece: what stands on the floor, what is over the cut, and the outline of each column, cut.
        private static (IReadOnlyList<SteelColumnShape> Base, IReadOnlyList<SteelColumnShape> Over, IReadOnlyList<IReadOnlyList<Point2D>> Cut) FromTop(PickTowerSteelElement element)
        {
            var eye = element.IsAlong ? AlongFromTop : AcrossFromTop;
            var sides = element.Frame == null ? Array.Empty<SteelFrames.SteelFramePlacedSide>()
                : element.Kind == PickTowerSteelKind.Junction ? (element.Kept is bool kept ? new[] { element.Frame.SideAt(kept) } : Array.Empty<SteelFrames.SteelFramePlacedSide>())
                : element.Frame.Sides.ToArray();
            var ofColumns = new HashSet<SteelColumnPiece>(sides.SelectMany(side => side.Pieces), ReferenceEqualityComparer.Instance);
            var onFloor = element.Pieces.Where(piece => ofColumns.Contains(piece) && OfBase.Contains(piece.Kind)).ToList();
            var over = element.Pieces.Where(piece => !ofColumns.Contains(piece) || !OfBase.Contains(piece.Kind) && piece.Kind != SteelColumnPieceKind.Profile).ToList();
            // A column is cut over its base: its real outline, at its axis, where the frame placed it.
            Point2D OnPlan(double x, double z) => element.IsAlong ? new Point2D(z, x) : new Point2D(x, -z);
            var cut = sides.SelectMany(side => side.Section.Contour().Select(contour => (IReadOnlyList<Point2D>)contour.Select(point => OnPlan(side.Axis + point.X, point.Y + side.Shift)).ToList())).ToList();
            return (onFloor.Count == 0 ? Array.Empty<SteelColumnShape>() : SteelColumnViews.Whole(eye, onFloor, Array.Empty<IReadOnlyList<Point2D>>()),
                over.Count == 0 ? Array.Empty<SteelColumnShape>() : SteelColumnViews.Whole(eye, over, Array.Empty<IReadOnlyList<Point2D>>()), cut);
        }

        private static IEnumerable<PickTowerLine> Placed(IEnumerable<SteelColumnShape> shapes, Func<Point2D, Point2D> map, bool hidden = false)
        {
            foreach (var shape in shapes)
            {
                if (shape.IsCircle || shape.Points.Count < 2) continue;
                foreach (var line in Outline(shape.Points.Select(map).ToList(), shape.IsClosed, hidden || shape.IsHidden ? PickTowerLineKind.SteelHidden : PickTowerLineKind.Steel)) yield return line;
            }
        }

        private static IEnumerable<PickTowerLine> Outline(IReadOnlyList<Point2D> points, bool isClosed, PickTowerLineKind kind)
        {
            for (var i = 0; i + 1 < points.Count; i++)
                if (Distinct(points[i], points[i + 1])) yield return new PickTowerLine(points[i].X, points[i].Y, points[i + 1].X, points[i + 1].Y, kind);
            if (isClosed && points.Count > 2 && Distinct(points[points.Count - 1], points[0]))
                yield return new PickTowerLine(points[points.Count - 1].X, points[points.Count - 1].Y, points[0].X, points[0].Y, kind);
        }

        private static bool Distinct(Point2D one, Point2D other) => Math.Abs(one.X - other.X) > 1e-6 || Math.Abs(one.Y - other.Y) > 1e-6;
    }
}
