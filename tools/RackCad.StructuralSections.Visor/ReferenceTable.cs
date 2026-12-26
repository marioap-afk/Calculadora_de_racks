using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.StructuralSections.Visor
{
    /// <summary>
    /// The plane in which an arc is a true circle, and how to go from there to the drawing and back.
    ///
    /// <para>The formulas are the ones the design writes (§3 and §5.3), NOT the ones of the engine: taking them from the engine would
    /// make the comparison agree with itself. They hold for a piece in its own posture, which is the only one with arcs.</para>
    /// </summary>
    public sealed class ArcPlane
    {
        private static readonly double Root2 = Math.Sqrt(2.0);
        private static readonly double Root6 = Math.Sqrt(6.0);

        private readonly bool _isIsometric;
        private readonly double _z;

        private ArcPlane(bool isIsometric, double z)
        {
            _isIsometric = isIsometric;
            _z = z;
        }

        /// <summary>In the cross section the drawing IS the section.</summary>
        public static ArcPlane Section { get; } = new ArcPlane(false, 0.0);

        /// <summary>The isometric of the end of the piece that sits at height <paramref name="z"/>.</summary>
        public static ArcPlane Isometric(double z) => new ArcPlane(true, z);

        public DrawingPoint ToSection(DrawingPoint point)
        {
            if (!_isIsometric)
            {
                return point;
            }

            var w = point.V - (2.0 * _z / Root6);
            return new DrawingPoint(-((Root2 * point.H) + (Root6 * w)) / 2.0, ((Root2 * point.H) - (Root6 * w)) / 2.0);
        }

        public DrawingPoint ToDrawing(double x, double y) =>
            _isIsometric ? new DrawingPoint((y - x) / Root2, ((2.0 * _z) - x - y) / Root6) : new DrawingPoint(x, y);
    }

    /// <summary>A circular side of a contour, written in the (x, y) of the section.</summary>
    public sealed class ReferenceArc
    {
        public ReferenceArc(DrawingPoint center, double radius, DrawingPoint start, double sweep, ArcPlane plane)
        {
            Center = center;
            Radius = radius;
            StartAngle = Math.Atan2(start.V - center.V, start.H - center.H);
            Sweep = sweep;
            Plane = plane ?? throw new ArgumentNullException(nameof(plane));
        }

        public DrawingPoint Center { get; }

        public double Radius { get; }

        public double StartAngle { get; }

        /// <summary>In radians; positive counter-clockwise in the section.</summary>
        public double Sweep { get; }

        public ArcPlane Plane { get; }

        public double Length => Radius * Math.Abs(Sweep);

        /// <summary>The point at an angle measured from the start, as the drawing shows it.</summary>
        public DrawingPoint At(double angle)
        {
            var absolute = StartAngle + (Math.Sign(Sweep) * angle);
            return Plane.ToDrawing(Center.H + (Radius * Math.Cos(absolute)), Center.V + (Radius * Math.Sin(absolute)));
        }
    }

    /// <summary>One side of a stroke of the table: a straight piece, or an arc when <see cref="Arc"/> is not null.</summary>
    public sealed class ReferenceSide
    {
        public ReferenceSide(DrawingPoint from, DrawingPoint to, double sectionLength, ReferenceArc arc = null)
        {
            From = from;
            To = to;
            SectionLength = arc == null ? sectionLength : arc.Length;
            Arc = arc;
        }

        public DrawingPoint From { get; }

        public DrawingPoint To { get; }

        public ReferenceArc Arc { get; }

        /// <summary>How long the side is on the piece and not on the drawing, which foreshortens it.</summary>
        public double SectionLength { get; }

        /// <summary>
        /// The points that draw the side after its first one. An arc is drawn with straight pieces that never get further from it than
        /// <paramref name="error"/>, in inches.
        /// </summary>
        public IEnumerable<DrawingPoint> Trace(double error)
        {
            if (Arc != null)
            {
                var sweep = Math.Abs(Arc.Sweep);
                var steps = Math.Max(1, (int)Math.Ceiling(sweep / (2.0 * Math.Acos(1.0 - Math.Min(1.0, error / Arc.Radius)))));

                for (var i = 1; i < steps; i++)
                {
                    yield return Arc.At(sweep * i / steps);
                }
            }

            yield return To;
        }
    }

    /// <summary>A line or a contour of the table.</summary>
    public sealed class ReferenceStroke
    {
        public ReferenceStroke(string id, StrokeRole role, bool isClosed, IEnumerable<ReferenceSide> sides)
        {
            Id = id;
            Role = role;
            IsClosed = isClosed;
            Sides = (sides ?? throw new ArgumentNullException(nameof(sides))).ToArray();
        }

        public string Id { get; }

        public StrokeRole Role { get; }

        public bool IsClosed { get; }

        public IReadOnlyList<ReferenceSide> Sides { get; }
    }

    public sealed class ReferenceCorner
    {
        public ReferenceCorner(string name, bool isHole, DrawingPoint section, WorldPoint start, WorldPoint end)
        {
            Name = name;
            IsHole = isHole;
            Section = section;
            Start = start;
            End = end;
        }

        public string Name { get; }

        public bool IsHole { get; }

        public DrawingPoint Section { get; }

        public WorldPoint Start { get; }

        public WorldPoint End { get; }
    }

    /// <summary>The reference of one case: it was written from the measures and the standards, never from the engine.</summary>
    public sealed class ReferenceTable
    {
        private readonly IReadOnlyDictionary<DrawingView, IReadOnlyList<ReferenceStroke>> _views;

        public ReferenceTable(
            int caseNumber,
            string pieceKey,
            string pieceFingerprint,
            string fileFingerprint,
            IReadOnlyList<ReferenceCorner> corners,
            IReadOnlyDictionary<DrawingView, IReadOnlyList<ReferenceStroke>> views)
        {
            CaseNumber = caseNumber;
            PieceKey = pieceKey;
            PieceFingerprint = pieceFingerprint;
            FileFingerprint = fileFingerprint;
            Corners = corners;
            _views = views;
        }

        public int CaseNumber { get; }

        public string PieceKey { get; }

        /// <summary>The piece this table was written for. Any other one is rejected.</summary>
        public string PieceFingerprint { get; }

        /// <summary>SHA-256 of the file with LF line ends, because Git may change them on Windows.</summary>
        public string FileFingerprint { get; }

        public IReadOnlyList<ReferenceCorner> Corners { get; }

        public IReadOnlyList<ReferenceStroke> In(DrawingView view) => _views[view];
    }
}
