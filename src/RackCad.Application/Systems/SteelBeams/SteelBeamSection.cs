using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;
using RackCad.Application.StructuralSections;
using RackCad.Application.StructuralSections.Geometry;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.Application.Systems.SteelBeams
{
    /// <summary>What a piece of the section is; an <see cref="Bore"/> is the inside of a tube, which has no steel but no room for a nut either.</summary>
    public enum SteelBeamSectionPart
    {
        Web,
        Flange,
        Leg,
        Wall,
        Bore,
    }

    /// <summary>A rectangle of the cross-section, as it is placed in the beam: Z to the front and Y up, with zero at its top.</summary>
    public sealed record SteelBeamSectionBox(SteelBeamSectionPart Part, double MinZ, double MinY, double MaxZ, double MaxY);

    /// <summary>One line along the beam: where it is in the view, and whether something is in front of it.</summary>
    public readonly record struct SteelBeamEdge(double At, bool IsHidden);

    /// <summary>
    /// I-88 (ADR-0085 §3 and §4): the section of a beam as it is placed: its measures from the AISC catalog, turned and mirrored. The coordinates of a beam are X along it from
    /// the outer face of its left end, Y up with zero at the top of the section, and Z to the front, with zero in the middle of the section. Its flanges and web are
    /// rectangles, without the fillets nor the slope of an S; <see cref="Contour"/> is the real contour.
    /// </summary>
    public sealed class SteelBeamSection
    {
        private readonly Transform2D _place;

        private SteelBeamSection(StructuralSectionDefinition definition, SteelBeamContent content)
        {
            Definition = definition;
            var (depth, width, web, flange) = MeasuresOf(definition);
            (WebThickness, FlangeThickness) = (web, flange);

            // As StructuralSectionPlanBuilder does with an instance: first the mirror, then the turn.
            var turn = content.Mirrored ? Transform2D.MirrorAboutY.Then(Transform2D.RotationDegrees(content.Rotation)) : Transform2D.RotationDegrees(content.Rotation);
            var lies = content.Rotation % 180 != 0;
            (Height, Width) = lies ? (width, depth) : (depth, width);
            _place = turn.Then(Transform2D.Translation(0, -Height / 2));
            Boxes = BoxesOf(definition.Family, depth, width).Select(box => Placed(box.Part, box.MinU, box.MinV, box.MaxU, box.MaxV)).ToArray();
            _lies = lies;

            // The walls of a tube and the legs of an angle are called by where they are; the web and the flanges of the others are the same ones however they are turned.
            IsUpright = !lies || definition.Family is StructuralSectionFamily.HssRectangular or StructuralSectionFamily.Angle;
            (Depth, FlangeWidth) = IsUpright ? (Height, Width) : (depth, width);
            var (up, across) = (Place(0, 1), Place(1, 0));
            var middle = Place(0, 0);
            IsTurnedOver = IsUpright ? up.Y < middle.Y : up.X < middle.X;
            AcrossSide = (IsUpright ? across.X - middle.X : across.Y - middle.Y) < 0 ? -1 : 1;
        }

        private readonly bool _lies;

        /// <summary>The section of that content, or null when the catalog does not have it or does not give its measures.</summary>
        public static SteelBeamSection Of(SteelBeamContent content, StructuralSectionCatalog catalog)
        {
            if (content == null || catalog == null || string.IsNullOrWhiteSpace(content.SectionId) || !catalog.TryGetById(content.SectionId, out var definition)) return null;
            var (depth, width, web, flange) = MeasuresOf(definition);
            return depth > 0 && width > 0 && web > 0 && flange > 0 ? new SteelBeamSection(definition, content) : null;
        }

        public StructuralSectionDefinition Definition { get; }

        public string Designation => Definition.DisplayName;

        /// <summary>From one flange to the other, both included: up and down, or across a section that lies down. In a tube and in an angle, always up and down.</summary>
        public double Depth { get; }

        /// <summary>What a flange measures from edge to edge, or the horizontal walls of a tube, or the horizontal leg of an angle.</summary>
        public double FlangeWidth { get; }

        public double WebThickness { get; }

        public double FlangeThickness { get; }

        /// <summary>What it measures in the beam, from its top to its bottom.</summary>
        public double Height { get; }

        /// <summary>What it measures in the beam, from its back to its front.</summary>
        public double Width { get; }

        public IReadOnlyList<SteelBeamSectionBox> Boxes { get; }

        /// <summary>Its web is upright, not lying down.</summary>
        public bool IsUpright { get; }

        /// <summary>The flange that is the top one in the table is not the first one in the beam: the top one, or the front one of a section that lies down.</summary>
        internal bool IsTurnedOver { get; }

        /// <summary>Whether what is at the right of the table is towards the front (up, in one that lies down), or -1 when it is not.</summary>
        public int AcrossSide { get; }

        /// <summary>How its first flange is called in the beam, or its second one.</summary>
        public string FlangeName(bool isFirst) => IsUpright ? isFirst ? "patín de arriba" : "patín de abajo" : isFirst ? "patín del frente" : "patín de atrás";

        /// <summary>It has flanges over and under an upright web: what a cope and the web angles need.</summary>
        public bool TakesCopes => TakesStiffeners && IsUpright;

        /// <summary>What a hole of a group goes through: the web, or the upright leg or the two upright walls that take its place.</summary>
        internal IReadOnlyList<SteelBeamSectionBox> WebBoxes => Definition.Family switch
        {
            StructuralSectionFamily.HssRectangular => _lies ? new[] { Boxes[0], Boxes[1] } : new[] { Boxes[2], Boxes[3] },
            StructuralSectionFamily.Angle => new[] { Boxes[_lies ? 1 : 0] },
            _ => new[] { Boxes[0] },
        };

        /// <summary>The first flange as the section is placed (<see cref="FlangeName"/>), or the second one; null in an angle, which has none.</summary>
        internal SteelBeamSectionBox FlangeBox(bool isFirst) => Definition.Family switch
        {
            StructuralSectionFamily.Angle => null,
            StructuralSectionFamily.HssRectangular => (_lies ? new[] { Boxes[2], Boxes[3] } : new[] { Boxes[0], Boxes[1] }).OrderByDescending(box => box.MaxY).ElementAt(isFirst ? 0 : 1),
            _ => Boxes[isFirst != IsTurnedOver ? 1 : 2],
        };

        /// <summary>What is free of flanges for the holes of the web, measured as <see cref="SteelBeamPlacedGroupHole.Across"/>. In an angle, its other leg is at one of the two ends.</summary>
        public (double From, double To) WebRoom => Definition.Family != StructuralSectionFamily.Angle ? (FlangeThickness, Depth - FlangeThickness)
            : Boxes[_lies ? 0 : 1].MaxY > -1e-6 ? (FlangeThickness, Depth) : (0, Depth - FlangeThickness);

        /// <summary>
        /// Where a hole is, from how far across it is: in the web, from the top of the beam, or from its front when it lies down; in a flange, from its middle to the front, or up. It
        /// is its Y when it goes from the back to the front, and its Z when it goes up.
        /// </summary>
        internal double MiddleOf(bool isInWeb, double across) => IsUpright ? isInWeb ? -across : across : isInWeb ? Width / 2 - across : across - Height / 2;

        private bool IsChannel => Definition.Family == StructuralSectionFamily.Channel;

        /// <summary>It has a web between two flanges, where a stiffener goes.</summary>
        public bool TakesStiffeners => IsChannel || Definition.Family == StructuralSectionFamily.W || Definition.Family == StructuralSectionFamily.S;

        /// <summary>The sides of the web that are open: a channel only has the one of its flanges.</summary>
        internal IReadOnlyList<int> SidesOf(SteelBeamStiffenerSides sides)
        {
            if (IsChannel) return new[] { 1 };
            if (sides == SteelBeamStiffenerSides.Both) return new[] { -1, 1 };
            // Lying down, «front» is the side of the web that ends on top: there is no front one.
            var front = Place(1, 0).X - Place(0, 0).X + (Place(1, 0).Y - Place(0, 0).Y) > 0 ? 1 : -1;
            return new[] { sides == SteelBeamStiffenerSides.Front ? front : -front };
        }

        /// <summary>From the face of the web on that side to the edge of the flange.</summary>
        internal double Outstand => IsChannel ? FlangeWidth - WebThickness : (FlangeWidth - WebThickness) / 2;

        /// <summary>From one flange to the other.</summary>
        internal double Clear => Depth - 2 * FlangeThickness;

        /// <summary>The face of the web on that side, across the section.</summary>
        internal double WebFace(int side) => IsChannel ? -FlangeWidth / 2 + WebThickness : side * WebThickness / 2;

        /// <summary>A point of the section before it is turned (across and up from its middle), as Z (X here) and Y of the beam.</summary>
        internal Point2D Place(double across, double up) => _place.Apply(new Point2D(across, up));

        /// <summary>The real contours of the section (the outer one first), as Z and Y of the beam.</summary>
        public IReadOnlyList<IReadOnlyList<Point2D>> Contour()
        {
            var geometry = StructuralSectionGeometryFactory.Build(Definition, SectionDetailLevel.Tabulated);
            var middle = geometry.OuterContour.Bounds.Center;
            return geometry.AllContours().Select(contour => (IReadOnlyList<Point2D>)contour.Flatten(SectionRepresentationOptions.DefaultChordTolerance)
                .Select(point => Place(point.X - middle.X, point.Y - middle.Y)).ToArray()).ToArray();
        }

        /// <summary>The section without what the copes took of its top and its bottom; whole with zero and zero.</summary>
        internal IReadOnlyList<SteelBeamSectionBox> BoxesWithout(double top, double bottom) => top <= 0 && bottom <= 0 ? Boxes
            : Boxes.Select(box => box with { MinY = Math.Max(box.MinY, -Height + bottom), MaxY = Math.Min(box.MaxY, -top) }).Where(box => box.MaxY - box.MinY > 1e-6).ToArray();

        /// <summary>The lines along the beam seen from its front, by their Y.</summary>
        public IReadOnlyList<SteelBeamEdge> FrontEdges() => FrontEdges(Boxes);

        internal static IReadOnlyList<SteelBeamEdge> FrontEdges(IEnumerable<SteelBeamSectionBox> boxes) => Edges(boxes, box => (box.MinY, box.MaxY, box.MinZ, box.MaxZ));

        /// <summary>The lines along the beam seen from its top, by their Z.</summary>
        public IReadOnlyList<SteelBeamEdge> TopEdges() => TopEdges(Boxes);

        internal static IReadOnlyList<SteelBeamEdge> TopEdges(IEnumerable<SteelBeamSectionBox> boxes) => Edges(boxes, box => (box.MinZ, box.MaxZ, box.MinY, box.MaxY));

        // A line is where what is seen just before it and just after it is not at the same depth. If it is, but behind it the section changes, the line is hidden.
        private static IReadOnlyList<SteelBeamEdge> Edges(IEnumerable<SteelBeamSectionBox> section, Func<SteelBeamSectionBox, (double Min, double Max, double Back, double Front)> seen)
        {
            const double Step = 1e-4;
            var boxes = section.Where(box => box.Part != SteelBeamSectionPart.Bore).Select(seen).ToArray();
            (double Front, string Behind) At(double at)
            {
                var spans = boxes.Where(box => box.Min < at && at < box.Max).OrderBy(box => box.Back).ToArray();
                if (spans.Length == 0) return (double.NegativeInfinity, string.Empty);
                var joined = new List<(double Back, double Front)>();
                foreach (var span in spans)
                {
                    if (joined.Count > 0 && span.Back <= joined[^1].Front + Step) joined[^1] = (joined[^1].Back, Math.Max(joined[^1].Front, span.Front));
                    else joined.Add((span.Back, span.Front));
                }

                return (joined.Max(one => one.Front), string.Join("|", joined.Select(one => Math.Round(one.Back, 4) + ":" + Math.Round(one.Front, 4))));
            }

            var edges = new List<SteelBeamEdge>();
            foreach (var at in boxes.SelectMany(box => new[] { box.Min, box.Max }).Select(at => Math.Round(at, 6)).Distinct().OrderBy(at => at))
            {
                var (before, after) = (At(at - Step), At(at + Step));
                if (Math.Abs(before.Front - after.Front) > Step || double.IsInfinity(before.Front) != double.IsInfinity(after.Front)) edges.Add(new SteelBeamEdge(at, false));
                else if (before.Behind != after.Behind) edges.Add(new SteelBeamEdge(at, true));
            }

            return edges;
        }

        private SteelBeamSectionBox Placed(SteelBeamSectionPart part, double minU, double minV, double maxU, double maxV)
        {
            var (one, other) = (Place(minU, minV), Place(maxU, maxV));
            return new SteelBeamSectionBox(part, Math.Min(one.X, other.X), Math.Min(one.Y, other.Y), Math.Max(one.X, other.X), Math.Max(one.Y, other.Y));
        }

        // Before the turn: the web of a channel and the corner of an angle at the back, as the engine of sections has them.
        private IReadOnlyList<(SteelBeamSectionPart Part, double MinU, double MinV, double MaxU, double MaxV)> BoxesOf(StructuralSectionFamily family, double depth, double width)
        {
            var (b, d, w, f) = (width / 2, depth / 2, WebThickness, FlangeThickness);
            switch (family)
            {
                case StructuralSectionFamily.HssRectangular:
                    return new[]
                    {
                        (SteelBeamSectionPart.Wall, -b, d - f, b, d), (SteelBeamSectionPart.Wall, -b, -d, b, -d + f), (SteelBeamSectionPart.Wall, -b, -d, -b + w, d),
                        (SteelBeamSectionPart.Wall, b - w, -d, b, d), (SteelBeamSectionPart.Bore, -b + w, -d + f, b - w, d - f),
                    };
                case StructuralSectionFamily.Angle:
                    return new[] { (SteelBeamSectionPart.Leg, -b, -d, -b + w, d), (SteelBeamSectionPart.Leg, -b, -d, b, -d + f) };
                case StructuralSectionFamily.Channel:
                    return new[] { (SteelBeamSectionPart.Web, -b, -d, -b + w, d), (SteelBeamSectionPart.Flange, -b, d - f, b, d), (SteelBeamSectionPart.Flange, -b, -d, b, -d + f) };
                default:
                    return new[] { (SteelBeamSectionPart.Web, -w / 2, -d + f, w / 2, d - f), (SteelBeamSectionPart.Flange, -b, d - f, b, d), (SteelBeamSectionPart.Flange, -b, -d, b, -d + f) };
            }
        }

        // The depth, the width, the web and the flange; zero for one the source does not give.
        private static (double Depth, double Width, double Web, double Flange) MeasuresOf(StructuralSectionDefinition definition) => definition?.Dimensions switch
        {
            WSectionDimensions w => (w.Depth ?? 0, w.FlangeWidth ?? 0, w.WebThickness ?? 0, w.FlangeThickness ?? 0),
            SSectionDimensions s => (s.Depth ?? 0, s.FlangeWidth ?? 0, s.WebThickness ?? 0, s.FlangeThickness ?? 0),
            ChannelSectionDimensions c => (c.Depth ?? 0, c.FlangeWidth ?? 0, c.WebThickness ?? 0, c.FlangeThickness ?? 0),
            HssRectangularSectionDimensions h => (h.OverallDepth ?? 0, h.OverallWidth ?? 0, h.NominalThickness ?? h.DesignThickness ?? 0, h.NominalThickness ?? h.DesignThickness ?? 0),
            AngleSectionDimensions l => (l.LongLeg ?? 0, l.ShortLeg ?? 0, l.Thickness ?? 0, l.Thickness ?? 0),
            _ => (0, 0, 0, 0),
        };
    }
}
