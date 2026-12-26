using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.StructuralSections.Visor
{
    /// <summary>Where a drawing is looked at from: one of the four views, or a step of the turn.</summary>
    public readonly record struct Camera
    {
        private Camera(DrawingView? view, int step)
        {
            View = view;
            Step = step;
        }

        /// <summary>Null in the turn.</summary>
        public DrawingView? View { get; }

        /// <summary>It only means something in the turn.</summary>
        public int Step { get; }

        public static Camera Of(DrawingView view) => new Camera(view, 0);

        public static Camera OfTurn(int step) => new Camera(null, step);
    }

    /// <summary>Turned and mirrored how much. They are absolute values, not something added to the posture the piece has.</summary>
    public readonly record struct Posture(int Rotation, bool Mirrored)
    {
        public static IReadOnlyList<Posture> All { get; } =
            new[] { 0, 90, 180, 270 }.SelectMany(rotation => new[] { new Posture(rotation, false), new Posture(rotation, true) }).ToArray();

        /// <summary>The posture the design gives the piece: the only one with a table and with a turn of the camera.</summary>
        public static Posture OwnOf(PieceSpec spec) =>
            All.Single(posture => posture.Rotation == spec.RotationDegrees && posture.Mirrored == spec.Mirrored);
    }

    /// <summary>One drawing of the page.</summary>
    public sealed record ReportDrawing
    {
        public Posture Posture { get; init; }

        public Camera Camera { get; init; }

        public IReadOnlyList<DrawnStroke> Strokes { get; init; }

        /// <summary>Where each corner falls, in the order of the corners of the piece.</summary>
        public IReadOnlyList<(DrawingPoint Start, DrawingPoint End)> Corners { get; init; }

        /// <summary>What the rule says. Null when the drawing has no table, and then there is no verdict of any kind.</summary>
        public ViewComparison Comparison { get; init; }

        /// <summary>The table of this drawing. Null when it has none.</summary>
        public IReadOnlyList<ReferenceStroke> Table { get; init; }

        /// <summary>
        /// Delivered length minus covered length (§5.3 of the design), measured role by role and added up. It needs no table. The notice
        /// about the known defect comes from this number and from nothing else.
        /// </summary>
        public double RepeatedLength => VisorNames.AllRoles.Sum(role => ComparisonRule.RepeatedLength(Strokes.Where(stroke => stroke.Role == role)));
    }

    /// <summary>A piece turned and mirrored, to read its corners and its distances.</summary>
    public sealed record ReportPosture(Posture Posture, DrawnPiece Piece);

    public sealed record ReportPiece
    {
        public PieceSpec Spec { get; init; }

        /// <summary>The piece in its own posture: the one that was compared.</summary>
        public DrawnPiece Piece { get; init; }

        public ReferenceTable Table { get; init; }

        public bool IsControl { get; init; }

        public Posture Own { get; init; }

        public IReadOnlyList<ReportPosture> Postures { get; init; }

        public IReadOnlyList<ReportDrawing> Drawings { get; init; }
    }

    /// <summary>
    /// Everything a page shows, already worked out: 336 drawings of the six cases, 24 of them with a table, and the four of the control.
    /// The page is written from here and works nothing out.
    /// </summary>
    public sealed record VisorReport
    {
        public Provenance Provenance { get; init; }

        public IReadOnlyList<ReportPiece> Cases { get; init; }

        public ReportPiece Control { get; init; }

        /// <summary>What is not as foreseen in the control. Empty when it does its job.</summary>
        public IReadOnlyList<string> ControlProblems { get; init; }

        /// <summary>The comparisons of the six cases. The control is not one of them.</summary>
        public IReadOnlyList<ViewComparison> Comparisons =>
            Cases.SelectMany(piece => piece.Drawings).Select(drawing => drawing.Comparison).Where(comparison => comparison != null).ToArray();

        public int Compared => Comparisons.Count;

        public int Matching => Comparisons.Count(comparison => comparison.Matches);

        /// <summary>There is nothing to object to. It does NOT approve any piece: that is for a person to do.</summary>
        public bool IsClean => Compared > 0 && Matching == Compared && ControlProblems.Count == 0;

        /// <summary>Draws the other postures and the turn of the pieces that were already compared.</summary>
        public static VisorReport Build(ReferenceComparison comparison, IReadOnlyList<PieceSpec> cases, PieceSpec control, Provenance provenance)
        {
            return new VisorReport
            {
                Provenance = provenance,
                Cases = comparison.Cases.Zip(cases, Case).ToArray(),
                Control = Controlled(comparison.Control, control),
                ControlProblems = comparison.Control.Problems
            };
        }

        private static ReportPiece Case(CaseComparison comparison, PieceSpec spec)
        {
            var own = Posture.OwnOf(spec);

            // The posture that was compared is not drawn again: what the page shows is what the rule saw.
            var postures = Posture.All
                .Select(posture => new ReportPosture(posture, posture == own
                    ? comparison.Piece
                    : RackCadAdapter.Draw(spec with { RotationDegrees = posture.Rotation, Mirrored = posture.Mirrored })))
                .ToArray();

            return new ReportPiece
            {
                Spec = spec,
                Piece = comparison.Piece,
                Table = comparison.Table,
                Own = own,
                Postures = postures,
                Drawings = postures
                    .SelectMany(one => one.Posture == own
                        ? WithTable(own, one.Piece, comparison.Table, comparison.Views)
                        : VisorNames.AllViews.Select(view => Of(one.Posture, one.Piece, view)))
                    .Concat(RackCadAdapter.Turn(spec).Select(step => new ReportDrawing
                    {
                        Posture = own, Camera = Camera.OfTurn(step.Step), Strokes = step.Strokes, Corners = step.Corners
                    }))
                    .ToArray()
            };
        }

        private static ReportPiece Controlled(ControlComparison comparison, PieceSpec spec)
        {
            var own = Posture.OwnOf(spec);

            return new ReportPiece
            {
                Spec = spec,
                Piece = comparison.Piece,
                Table = comparison.Table,
                IsControl = true,
                Own = own,
                Postures = new[] { new ReportPosture(own, comparison.Piece) },
                Drawings = WithTable(own, comparison.Piece, comparison.Table, comparison.Views).ToArray()
            };
        }

        private static IEnumerable<ReportDrawing> WithTable(
            Posture own, DrawnPiece piece, ReferenceTable table, IReadOnlyList<ViewComparison> comparisons) =>
            comparisons.Select(comparison => Of(own, piece, comparison.View) with
            {
                Comparison = comparison, Table = table.In(comparison.View)
            });

        private static ReportDrawing Of(Posture posture, DrawnPiece piece, DrawingView view) => new ReportDrawing
        {
            Posture = posture,
            Camera = Camera.Of(view),
            Strokes = piece.Drawing(view),
            Corners = piece.Corners.Select(corner => corner.In(view)).ToArray()
        };
    }
}
