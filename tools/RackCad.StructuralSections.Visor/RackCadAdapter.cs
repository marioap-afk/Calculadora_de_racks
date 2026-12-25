using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RackCad.Application.Geometry;
using RackCad.Application.StructuralSections;
using RackCad.Application.StructuralSections.Geometry;

namespace RackCad.StructuralSections.Visor
{
    /// <summary>
    /// The ONLY file of the visor that knows the types of RackCad (INV-16). It hands the engine a piece and returns what the engine
    /// draws as neutral data.
    ///
    /// <para>It computes no geometry of its own: contours, mirror, rotation, placement, projection and distances all come from public
    /// functions of the product (ADR-0022 §7). Curves are passed on exactly as they arrive, so a defect of the engine stays
    /// visible.</para>
    /// </summary>
    public static class RackCadAdapter
    {
        /// <summary>The namespace of the ids. It keeps an invented piece from ever being taken for a catalogue one.</summary>
        private const string IdNamespace = "PRUEBA";

        public static DrawnPiece Draw(PieceSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var input = EngineInput.From(spec);
            var geometry = StructuralSectionGeometryFactory.Build(input.Section, input.Detail);
            var instance = PrismaticSectionInstance.Create(
                input.Section.SectionId, input.Length, input.Frame, input.RotationDegrees, input.Mirrored);
            var text = input.FingerprintText(spec.Key);

            return new DrawnPiece(
                spec.Key,
                input.Section.SectionId.Value,
                input.Length,
                text,
                Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant(),
                Corners(geometry, instance),
                VisorNames.AllViews.ToDictionary(view => view, view => Strokes(geometry, instance, input.Detail, view)));
        }

        /// <summary>The distance in the world, measured by RackCad in 3D and never on a drawing.</summary>
        public static double RealDistance(WorldPoint a, WorldPoint b) =>
            (new Point3D(b.X, b.Y, b.Z) - new Point3D(a.X, a.Y, a.Z)).Length;

        /// <summary>The distance on a drawing. In general it is NOT the real one.</summary>
        public static double DrawingDistance(DrawingPoint a, DrawingPoint b) =>
            Vector2D.Between(new Point2D(a.H, a.V), new Point2D(b.H, b.V)).Length;

        private static IReadOnlyList<DrawnStroke> Strokes(
            StructuralSectionGeometry geometry, PrismaticSectionInstance instance, SectionDetailLevel detail, DrawingView view)
        {
            var plan = StructuralSectionPlanBuilder.Build(
                geometry, instance, new SectionRepresentationOptions { Viewpoint = Viewpoint(view), Detail = detail });

            return plan.Curves
                .Select(curve => new DrawnStroke(Role(curve.Role), curve.IsClosed, curve.Points.Select(Neutral)))
                .ToArray();
        }

        /// <summary>
        /// The corners in the order the engine walks each contour: E1 is where the outer one starts and H1 where the hole starts.
        /// Where there is a rounding the engine has no vertex, so the two ends of the arc get a name each.
        /// </summary>
        private static IReadOnlyList<DrawnCorner> Corners(StructuralSectionGeometry geometry, PrismaticSectionInstance instance)
        {
            var corners = new List<DrawnCorner>();
            var posture = instance.SectionTransform();
            var contours = geometry.AllContours().ToArray();

            for (var contour = 0; contour < contours.Length; contour++)
            {
                var number = 0;

                foreach (var point in contours[contour].Segments.Select(segment => segment.Start))
                {
                    number++;
                    var oriented = posture.Apply(point);
                    var start = instance.Frame.ToWorld(oriented, 0.0);
                    var end = instance.Frame.ToWorld(oriented, instance.Length);

                    corners.Add(new DrawnCorner(
                        (contour == 0 ? "E" : "H") + number.ToString(CultureInfo.InvariantCulture),
                        contour > 0,
                        Neutral(point),
                        Neutral(start),
                        Neutral(end),
                        VisorNames.AllViews.ToDictionary(
                            view => view,
                            view => (Neutral(Viewpoint(view).Project(start)), Neutral(Viewpoint(view).Project(end))))));
                }
            }

            return corners;
        }

        private static SectionViewpoint Viewpoint(DrawingView view)
        {
            switch (view)
            {
                case DrawingView.Section: return SectionViewpoint.CrossSection;
                case DrawingView.LongitudinalX: return SectionViewpoint.LongitudinalX;
                case DrawingView.LongitudinalY: return SectionViewpoint.LongitudinalY;
                case DrawingView.Isometric: return SectionViewpoint.Isometric;
                default: throw new ArgumentOutOfRangeException(nameof(view), view, "Vista desconocida.");
            }
        }

        private static StrokeRole Role(SectionCurveRole role)
        {
            switch (role)
            {
                case SectionCurveRole.OuterContour: return StrokeRole.Contour;
                case SectionCurveRole.Hole: return StrokeRole.Hole;
                case SectionCurveRole.EndProfile: return StrokeRole.EndProfile;
                case SectionCurveRole.EndProfileHole: return StrokeRole.EndProfileHole;
                case SectionCurveRole.Generatrix: return StrokeRole.LongLine;
                case SectionCurveRole.InteriorGeneratrix: return StrokeRole.LongLineHole;
                default: throw new VisorException("El motor entregó una curva con un papel que el visor no conoce: " + role + ".");
            }
        }

        private static DrawingPoint Neutral(Point2D point) => new DrawingPoint(point.X, point.Y);

        private static WorldPoint Neutral(Point3D point) => new WorldPoint(point.X, point.Y, point.Z);

        private static Point3D Point(WorldPoint point) => new Point3D(point.X, point.Y, point.Z);

        private static Vector3D Axis(WorldPoint axis) => new Vector3D(axis.X, axis.Y, axis.Z);

        /// <summary>
        /// What the engine receives. The fingerprint is written from HERE and not from the spec, so a measure that lands in the wrong
        /// field changes the fingerprint and the piece is rejected.
        /// </summary>
        private sealed class EngineInput
        {
            public StructuralSectionDefinition Section { get; private init; }

            public SectionDetailLevel Detail { get; private init; }

            public double Length { get; private init; }

            public bool Mirrored { get; private init; }

            public double RotationDegrees { get; private init; }

            public LocalFrame3D Frame { get; private init; }

            public static EngineInput From(PieceSpec spec)
            {
                var family = Family(spec.Family);

                return new EngineInput
                {
                    Section = new StructuralSectionDefinition
                    {
                        Identity = new StructuralSectionIdentity
                        {
                            SectionId = StructuralSectionId.Create(IdNamespace, family, spec.Designation),
                            Family = family,
                            EdiDesignation = spec.Designation,
                            ManualLabel = spec.Designation,
                            SourceId = IdNamespace,
                            SourceRevision = "1"
                        },
                        Dimensions = Dimensions(spec),
                        Properties = StructuralSectionProperties.Empty
                    },
                    Detail = spec.Detail == PieceDetail.Simplified ? SectionDetailLevel.Simplified : SectionDetailLevel.Tabulated,
                    Length = spec.Length,
                    Mirrored = spec.Mirrored,
                    RotationDegrees = spec.RotationDegrees,
                    Frame = LocalFrame3D.FromAxes(
                        Point(spec.Placement.Origin), Axis(spec.Placement.AxisX), Axis(spec.Placement.AxisY), Axis(spec.Placement.AxisZ))
                };
            }

            /// <summary>One <c>key=value</c> line per datum, in the order fixed by the design (§6), with LF line ends.</summary>
            public string FingerprintText(string key)
            {
                var (measures, centroid) = Measures(Section.Dimensions);
                var text = new StringBuilder();

                void Line(string name, string value) => text.Append(name).Append('=').Append(value).Append('\n');

                Line("pieza", key);
                Line("seccion", Section.SectionId.Value);
                Line("familia", Section.Family.ToString());
                Line("detalle", Detail.ToString());
                Line("medidas", measures);
                Line("centroide", centroid);
                Line("largo", Number(Length));
                Line("espejo", Mirrored ? "si" : "no");
                Line("giro", Number(RotationDegrees));
                Line("origen", Triple(Frame.Origin.X, Frame.Origin.Y, Frame.Origin.Z));
                Line("eje_x", Triple(Frame.AxisX.X, Frame.AxisX.Y, Frame.AxisX.Z));
                Line("eje_y", Triple(Frame.AxisY.X, Frame.AxisY.Y, Frame.AxisY.Z));
                Line("eje_z", Triple(Frame.AxisZ.X, Frame.AxisZ.Y, Frame.AxisZ.Z));

                return text.ToString();
            }

            private static StructuralSectionFamily Family(PieceFamily family)
            {
                switch (family)
                {
                    case PieceFamily.W: return StructuralSectionFamily.W;
                    case PieceFamily.Channel: return StructuralSectionFamily.Channel;
                    case PieceFamily.Angle: return StructuralSectionFamily.Angle;
                    case PieceFamily.HssRectangular: return StructuralSectionFamily.HssRectangular;
                    default: throw new ArgumentOutOfRangeException(nameof(family), family, "Familia desconocida.");
                }
            }

            private static IStructuralSectionDimensions Dimensions(PieceSpec spec)
            {
                switch (spec.Family)
                {
                    case PieceFamily.W:
                        return new WSectionDimensions
                        {
                            Depth = spec.Height, FlangeWidth = spec.Width, WebThickness = spec.Thickness,
                            FlangeThickness = spec.FlangeThickness, KDesign = spec.KDesign
                        };

                    case PieceFamily.Channel:
                        return new ChannelSectionDimensions
                        {
                            Depth = spec.Height, FlangeWidth = spec.Width, WebThickness = spec.Thickness,
                            FlangeThickness = spec.FlangeThickness, KDesign = spec.KDesign, CentroidX = spec.CentroidX
                        };

                    case PieceFamily.Angle:
                        return new AngleSectionDimensions
                        {
                            ShortLeg = spec.Width, LongLeg = spec.Height, Thickness = spec.Thickness, KDesign = spec.KDesign,
                            CentroidX = spec.CentroidX, CentroidY = spec.CentroidY
                        };

                    case PieceFamily.HssRectangular:
                        return new HssRectangularSectionDimensions
                        {
                            OverallDepth = spec.Height, OverallWidth = spec.Width, FlatDepth = spec.FlatHeight,
                            FlatWidth = spec.FlatWidth, NominalThickness = spec.Thickness, DesignThickness = spec.DesignWall
                        };

                    default:
                        throw new ArgumentOutOfRangeException(nameof(spec), spec.Family, "Familia desconocida.");
                }
            }

            private static (string Measures, string Centroid) Measures(IStructuralSectionDimensions dimensions)
            {
                switch (dimensions)
                {
                    case WSectionDimensions w:
                        return ("alto=" + Number(w.Depth) + ";patin=" + Number(w.FlangeWidth) + ";alma=" + Number(w.WebThickness) +
                            ";espesor_patin=" + Number(w.FlangeThickness) + ";k=" + Number(w.KDesign), "simetria");

                    case ChannelSectionDimensions c:
                        // The channel is centred at half its depth: only x is declared.
                        return ("alto=" + Number(c.Depth) + ";patin=" + Number(c.FlangeWidth) + ";alma=" + Number(c.WebThickness) +
                            ";espesor_patin=" + Number(c.FlangeThickness) + ";k=" + Number(c.KDesign), Number(c.CentroidX) + ";0");

                    case AngleSectionDimensions l:
                        return ("ala_corta=" + Number(l.ShortLeg) + ";ala_larga=" + Number(l.LongLeg) + ";espesor=" + Number(l.Thickness) +
                            ";k=" + Number(l.KDesign), Number(l.CentroidX) + ";" + Number(l.CentroidY));

                    case HssRectangularSectionDimensions t:
                        return ("alto=" + Number(t.OverallDepth) + ";ancho=" + Number(t.OverallWidth) + ";plano_alto=" + Number(t.FlatDepth) +
                            ";plano_ancho=" + Number(t.FlatWidth) + ";pared_nominal=" + Number(t.NominalThickness) +
                            ";pared_diseno=" + Number(t.DesignThickness), "simetria");

                    default:
                        throw new ArgumentOutOfRangeException(nameof(dimensions), dimensions, "Medidas desconocidas.");
                }
            }

            private static string Triple(double x, double y, double z) => Number(x) + ";" + Number(y) + ";" + Number(z);

            private static string Number(double? value) =>
                value.HasValue ? value.Value.ToString("R", CultureInfo.InvariantCulture) : string.Empty;
        }
    }
}
