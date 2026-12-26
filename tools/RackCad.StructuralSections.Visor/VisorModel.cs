using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace RackCad.StructuralSections.Visor
{
    /// <summary>Raised whenever a piece or a table cannot be compared. Its message is written for the user, in Spanish.</summary>
    public sealed class VisorException : Exception
    {
        public VisorException(string message) : base(message)
        {
        }

        public VisorException(string message, Exception inner) : base(message, inner)
        {
        }
    }

    /// <summary>The four drawings that have a reference table.</summary>
    public enum DrawingView
    {
        Section = 0,
        LongitudinalX = 1,
        LongitudinalY = 2,
        Isometric = 3
    }

    /// <summary>What a stroke is. These are the names of the table; the adapter translates the ones of the engine.</summary>
    public enum StrokeRole
    {
        Contour = 0,
        Hole = 1,
        EndProfile = 2,
        EndProfileHole = 3,
        LongLine = 4,
        LongLineHole = 5
    }

    /// <summary>The Spanish names, which are also the words the table files use.</summary>
    public static class VisorNames
    {
        private static readonly string[] Views = { "Sección", "Longitudinal X", "Longitudinal Y", "Isométrica" };

        private static readonly string[] Roles =
        {
            "contorno", "hueco", "perfil del extremo", "perfil del extremo del hueco", "línea larga", "línea larga del hueco"
        };

        public static IReadOnlyList<DrawingView> AllViews { get; } = Enum.GetValues<DrawingView>();

        public static IReadOnlyList<StrokeRole> AllRoles { get; } = Enum.GetValues<StrokeRole>();

        public static string Of(DrawingView view) => Views[(int)view];

        public static string Of(StrokeRole role) => Roles[(int)role];

        public static bool TryParseView(string name, out DrawingView view)
        {
            var index = Array.IndexOf(Views, name);
            view = index < 0 ? default : (DrawingView)index;
            return index >= 0;
        }

        public static bool TryParseRole(string name, out StrokeRole role)
        {
            var index = Array.IndexOf(Roles, name);
            role = index < 0 ? default : (StrokeRole)index;
            return index >= 0;
        }
    }

    /// <summary>How a length is written, the same in every language.</summary>
    public static class VisorNumbers
    {
        /// <summary>Four decimals. Zero has no sign.</summary>
        public static string Inches(double value)
        {
            var text = value.ToString("0.0000", CultureInfo.InvariantCulture);
            return text == "-0.0000" ? "0.0000" : text;
        }

        /// <summary>Four decimals too, unless they would hide a length that is over the limit.</summary>
        public static string RepeatedInches(double value) =>
            Math.Abs(value) > ComparisonRule.RepeatedLengthTolerance && Math.Abs(value) < 0.0001 ? Short(value) : Inches(value);

        /// <summary>As many decimals as it needs, up to ten.</summary>
        public static string Short(double value) => value.ToString("0.##########", CultureInfo.InvariantCulture);
    }

    /// <summary>A point of a drawing, in inches: horizontal and vertical.</summary>
    public readonly struct DrawingPoint
    {
        public DrawingPoint(double h, double v)
        {
            H = h;
            V = v;
        }

        public double H { get; }

        public double V { get; }
    }

    /// <summary>A point of the world, in inches.</summary>
    public readonly struct WorldPoint
    {
        public WorldPoint(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public double X { get; }

        public double Y { get; }

        public double Z { get; }
    }

    /// <summary>One curve delivered by the engine, exactly as it arrives: not cleaned, not sorted and with nothing removed.</summary>
    public sealed class DrawnStroke
    {
        public DrawnStroke(StrokeRole role, bool isClosed, IEnumerable<DrawingPoint> points)
        {
            Role = role;
            IsClosed = isClosed;
            Points = (points ?? throw new ArgumentNullException(nameof(points))).ToArray();

            // Every comparison with NaN is false, so it has to stop here and not halfway through a measurement.
            if (Points.Any(point => !double.IsFinite(point.H) || !double.IsFinite(point.V)))
            {
                throw new VisorException("Un trazo con papel «" + VisorNames.Of(role) + "» tiene una coordenada que no es un número.");
            }
        }

        public StrokeRole Role { get; }

        public bool IsClosed { get; }

        public IReadOnlyList<DrawingPoint> Points { get; }

        /// <summary>The straight pieces, including the one that comes back to the start when the stroke is marked as closed.</summary>
        public IEnumerable<(DrawingPoint From, DrawingPoint To)> Segments()
        {
            for (var i = 1; i < Points.Count; i++)
            {
                yield return (Points[i - 1], Points[i]);
            }

            if (IsClosed && Points.Count > 1)
            {
                yield return (Points[Points.Count - 1], Points[0]);
            }
        }
    }

    /// <summary>A named corner of the section, with its two ends in the world and where each drawing puts them.</summary>
    public sealed class DrawnCorner
    {
        private readonly IReadOnlyDictionary<DrawingView, (DrawingPoint Start, DrawingPoint End)> _projected;

        public DrawnCorner(
            string name,
            bool isHole,
            bool isArcEnd,
            DrawingPoint section,
            WorldPoint start,
            WorldPoint end,
            IReadOnlyDictionary<DrawingView, (DrawingPoint Start, DrawingPoint End)> projected)
        {
            Name = name;
            IsHole = isHole;
            IsArcEnd = isArcEnd;
            Section = section;
            Start = start;
            End = end;
            _projected = projected;
        }

        /// <summary>E1, E2… on the outer contour; H1, H2… on the hole. It survives mirror, rotation and placement.</summary>
        public string Name { get; }

        public bool IsHole { get; }

        /// <summary>Where a rounding starts or ends: there is no vertex here, only the end of an arc.</summary>
        public bool IsArcEnd { get; }

        /// <summary>(x, y) in the section, in the starting posture.</summary>
        public DrawingPoint Section { get; }

        /// <summary>The corner at z = 0.</summary>
        public WorldPoint Start { get; }

        /// <summary>The corner at z = length.</summary>
        public WorldPoint End { get; }

        public (DrawingPoint Start, DrawingPoint End) In(DrawingView view) => _projected[view];
    }

    /// <summary>Something the engine says about a piece, with its own words.</summary>
    public sealed class EngineNotice
    {
        public EngineNotice(string code, string message)
        {
            Code = code;
            Message = message;
        }

        public string Code { get; }

        public string Message { get; }
    }

    /// <summary>The three axes of a camera, in the world: where the picture goes right, where it goes up, and where it is looked at from.</summary>
    public sealed class CameraAxes
    {
        public CameraAxes(WorldPoint right, WorldPoint up, WorldPoint from)
        {
            Right = right;
            Up = up;
            From = from;
        }

        public WorldPoint Right { get; }

        public WorldPoint Up { get; }

        public WorldPoint From { get; }
    }

    /// <summary>One step of the turn of the camera: what the engine draws and where it puts each corner, in the order of the piece.</summary>
    public sealed class TurnDrawing
    {
        public TurnDrawing(int step, IReadOnlyList<DrawnStroke> strokes, IReadOnlyList<(DrawingPoint Start, DrawingPoint End)> corners)
        {
            Step = step;
            Strokes = strokes;
            Corners = corners;
        }

        public int Step { get; }

        public IReadOnlyList<DrawnStroke> Strokes { get; }

        public IReadOnlyList<(DrawingPoint Start, DrawingPoint End)> Corners { get; }
    }

    /// <summary>A piece as the engine draws it, already without any type of the engine.</summary>
    public sealed class DrawnPiece
    {
        private readonly IReadOnlyDictionary<DrawingView, IReadOnlyList<DrawnStroke>> _drawings;

        public DrawnPiece(
            string key,
            string sectionId,
            double length,
            string fingerprintText,
            string fingerprint,
            string detail,
            IReadOnlyList<EngineNotice> notices,
            IReadOnlyList<DrawnCorner> corners,
            IReadOnlyDictionary<DrawingView, IReadOnlyList<DrawnStroke>> drawings)
        {
            Key = key;
            SectionId = sectionId;
            Length = length;
            FingerprintText = fingerprintText;
            Fingerprint = fingerprint;
            Detail = detail;
            Notices = notices;
            Corners = corners;
            _drawings = drawings;
        }

        public string Key { get; }

        public string SectionId { get; }

        public double Length { get; }

        /// <summary>The text whose SHA-256 is <see cref="Fingerprint"/>. It is written from the very data the engine receives.</summary>
        public string FingerprintText { get; }

        public string Fingerprint { get; }

        /// <summary>The level of detail the engine was asked for, with the name the engine gives it.</summary>
        public string Detail { get; }

        public IReadOnlyList<EngineNotice> Notices { get; }

        public IReadOnlyList<DrawnCorner> Corners { get; }

        public IReadOnlyList<DrawnStroke> Drawing(DrawingView view) => _drawings[view];
    }
}
