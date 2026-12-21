using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.Systems.PushBack;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>What a preview drew: its pieces, its shapes, its texts and the paths that hold them.</summary>
    internal sealed record MezzaninePainted(int Pieces, int Shapes, int Texts, int Paths);

    /// <summary>
    /// I-78 (Lote 5): draws one view of a mezzanine on a canvas in its own inches, which the view box of the page fits. The pieces come from the plan AutoCAD
    /// draws, read by <see cref="PushBackPreviewModel"/>, the interpreter of the previews of the editor of Push Back; the shapes, the texts and the dimensions are
    /// added here. One path for each look: a shape for each piece would slow the page.
    /// </summary>
    internal static class MezzaninePreviewPainter
    {
        private static readonly Brush Post = MezzaninePalette.Of(0xE8EEF5);
        private static readonly Brush Soft = MezzaninePalette.Of(0xA9B9C9);
        private static readonly Brush Brace = MezzaninePalette.Of(0x6C8197);
        private static readonly Brush Cover = MezzaninePalette.Of(0x2B4A6B);
        private static readonly Brush Joist = MezzaninePalette.Of(0x6F93B8);
        private static readonly Brush AisleBeam = MezzaninePalette.Of(0xE58AC0);
        private static readonly Brush Yellow = MezzaninePalette.Of(0xFFD166);
        private static readonly Brush Shelf = MezzaninePalette.Of(0xB98B5E);
        private static readonly Brush Net = MezzaninePalette.Of(0x7BC96F);

        private static readonly Dictionary<MezzanineBeam, Brush> Beams = new Dictionary<MezzanineBeam, Brush>
        {
            [MezzanineBeam.Step] = MezzaninePalette.Of(0xFF8A5B),
            [MezzanineBeam.Inverted] = MezzaninePalette.Of(0xA79FFF),
            [MezzanineBeam.WithAngle] = MezzaninePalette.Of(0x35C49A),
            [MezzanineBeam.Tube] = MezzaninePalette.Of(0xE3E8EE),
        };

        /// <summary>What the colours of the drawing mean.</summary>
        internal static IReadOnlyList<(Brush Brush, string Text)> Legend => new[]
        {
            (Beams[MezzanineBeam.Step], "Escalón"), (Beams[MezzanineBeam.Inverted], "Escalón invertido"), (Beams[MezzanineBeam.WithAngle], "Escalón con ángulo"), (Beams[MezzanineBeam.Tube], "Tubo"),
            (Cover, "Piso"), (Joist, "Entrepaños del piso"), (AisleBeam, "Viga IPR"), (Yellow, "Barandal o acceso"), (Shelf, "Entrepaño"), (Net, "Red"),
        };

        internal static MezzaninePainted Paint(Canvas canvas, MezzanineView view, RackCatalog catalog)
        {
            canvas.Children.Clear();
            canvas.Width = view == null ? 0 : view.MaxX - view.MinX;
            canvas.Height = view == null ? 0 : view.MaxY - view.MinY;
            if (view == null) return null;

            // Y goes up in the drawing and down on the canvas.
            Point At(double x, double y) => new Point(x - view.MinX, view.MaxY - y);
            // The lines keep their look whatever the size of the view.
            var unit = Math.Max(0.35, Math.Max(canvas.Width / 1000, canvas.Height / 420));

            var looks = new List<(Brush Stroke, Brush Fill, double Thickness, StreamGeometry Geometry, StreamGeometryContext Context)>();
            StreamGeometryContext In(Brush stroke, double thickness, Brush fill = null)
            {
                foreach (var look in looks)
                    if (ReferenceEquals(look.Stroke, stroke) && ReferenceEquals(look.Fill, fill) && look.Thickness == thickness) return look.Context;
                var geometry = new StreamGeometry { FillRule = FillRule.Nonzero };
                looks.Add((stroke, fill, thickness, geometry, geometry.Open()));
                return looks[looks.Count - 1].Context;
            }

            void Line(StreamGeometryContext context, double x1, double y1, double x2, double y2)
            {
                context.BeginFigure(At(x1, y1), false, false);
                context.LineTo(At(x2, y2), true, false);
            }

            void Box(StreamGeometryContext context, double x1, double y1, double x2, double y2, bool isFilled)
            {
                var (a, b) = (At(x1, y1), At(x2, y2));
                context.BeginFigure(a, isFilled, true);
                context.PolyLineTo(new[] { new Point(b.X, a.Y), b, new Point(a.X, b.Y) }, true, false);
            }

            // The shapes first: the floors go under the racks.
            foreach (var shape in view.Shapes.OrderBy(shape => shape.Kind))
            {
                var (brush, thickness) = shape.Kind switch
                {
                    MezzanineShapeKind.Floor or MezzanineShapeKind.NextFloor => (Cover, 1.0),
                    MezzanineShapeKind.Joist => (Joist, 1.0),
                    MezzanineShapeKind.AisleBeam => (AisleBeam, 1.4),
                    MezzanineShapeKind.Access or MezzanineShapeKind.AisleEnd => (Yellow, 1.2),
                    MezzanineShapeKind.Shelf => (Shelf, 1.0),
                    MezzanineShapeKind.Net => (Net, 1.2),
                    _ => (Yellow, 2.4),
                };
                if (shape.IsArea)
                {
                    var isFilled = shape.Kind is MezzanineShapeKind.Floor or MezzanineShapeKind.Railing or MezzanineShapeKind.AisleBeam or MezzanineShapeKind.Shelf;
                    Box(In(brush, isFilled ? 0.4 : thickness, isFilled ? brush : null), shape.X1, shape.Y1, shape.X2, shape.Y2, isFilled);
                }
                else Line(In(brush, thickness), shape.X1, shape.Y1, shape.X2, shape.Y2);
            }

            // Two pieces the interpreter does not read whole: a diagonal, which says its length and its angle from the hole it starts at, and a larguero of a plan,
            // whose block is drawn along its Y.
            static double Of(HeaderBlockInstance piece, string name) => piece.DynamicParameters.TryGetValue(name, out var value) ? value : 0;
            static bool IsDiagonal(HeaderBlockInstance piece) => piece.Role == HeaderBlockRole.Diagonal && Of(piece, SelectiveRackDefaults.LengthParam) > 0;
            var pieces = view.Plan.Flatten().Instances;
            static bool IsPlanBeam(HeaderBlockInstance piece) => piece.Role == HeaderBlockRole.Beam && string.Equals(piece.View, "PLANTA", StringComparison.OrdinalIgnoreCase);
            static bool IsPanel(HeaderBlockInstance piece) => piece.Role == HeaderBlockRole.FloorPanel;
            var rest = pieces.Where(piece => !IsDiagonal(piece) && !IsPlanBeam(piece) && !IsPanel(piece)).ToList();
            var model = PushBackPreviewModel.Build(new HeaderRunPlan(Array.Empty<HeaderGroup>(), rest), catalog, null, 4);
            foreach (var diagonal in pieces.Where(IsDiagonal))
            {
                var (from, length, angle) = (diagonal.ConnectionAnchor, Of(diagonal, SelectiveRackDefaults.LengthParam), diagonal.RotationRadians);
                Line(In(Brace, 0.8), from.X, from.Y, from.X + length * Math.Cos(angle) * (diagonal.MirroredX ? -1 : 1), from.Y + length * Math.Sin(angle));
            }

            // An entrepaño: a line in a plan, its C under the top of the larguero in a cut, and its end in a front.
            foreach (var panel in pieces.Where(IsPanel))
            {
                var (from, length) = (panel.Insertion, Of(panel, SelectiveRackDefaults.LengthParam));
                if (string.Equals(panel.View, "PLANTA", StringComparison.OrdinalIgnoreCase)) Line(In(Joist, 1.0), from.X, from.Y, from.X + length * Math.Cos(panel.RotationRadians), from.Y + length * Math.Sin(panel.RotationRadians));
                else if (length > 0) Box(In(Joist, 0.8), from.X, from.Y - 1.5, from.X + length, from.Y, false);
                else Box(In(Joist, 0.8), from.X - 1.5, from.Y - 1.5, from.X + 1.5, from.Y, false);
            }

            static Brush BeamBrush(string id) => Beams.TryGetValue(MezzanineCatalog.BeamOf(id), out var brush) ? brush : Soft;
            foreach (var beam in pieces.Where(IsPlanBeam))
            {
                var (from, length, angle) = (beam.Insertion, Of(beam, SelectiveRackDefaults.LengthParam), beam.RotationRadians);
                Line(In(BeamBrush(beam.PieceId), 2.6), from.X, from.Y, from.X - length * Math.Sin(angle), from.Y + length * Math.Cos(angle));
            }

            foreach (var piece in model.Primitives)
            {
                var (stroke, thickness) = piece.Role switch
                {
                    HeaderBlockRole.Post or HeaderBlockRole.BasePlate => (Post, 1.8),
                    HeaderBlockRole.Separator => (Soft, 1.4),
                    HeaderBlockRole.Beam => (BeamBrush(piece.PieceId), 2.6),
                    _ => (Brace, 0.8),
                };
                var context = In(stroke, thickness);
                if (piece.Kind == PushBackPreviewKind.Line) Line(context, piece.X1, piece.Y1, piece.X2, piece.Y2);
                else if (piece.Kind == PushBackPreviewKind.Box) Box(context, piece.X1, piece.Y1, piece.X2, piece.Y2, false);
                else Box(context, piece.X1 - 1.5, piece.Y1 - 1.5, piece.X1 + 1.5, piece.Y1 + 1.5, false);
            }

            var texts = new List<(string Text, double X, double Y, double Height, Brush Brush)>();
            foreach (var instance in view.Plan.LooseInstances)
            {
                if (instance.Role == HeaderBlockRole.Annotation) texts.Add((instance.Text, instance.Insertion.X, instance.Insertion.Y, instance.TextHeight, Post));
                else if (instance.Role == HeaderBlockRole.Dimension)
                {
                    // As AutoCAD draws it: the line at its distance, its two ends back to what it measures, and the number over it.
                    var context = In(Soft, 0.6);
                    var (a, b, off) = (instance.Insertion, instance.ConnectionAnchor, instance.DimensionOffset);
                    var isUpright = Math.Abs(b.X - a.X) < Math.Abs(b.Y - a.Y);
                    var number = MezzanineNumbers.Plain(isUpright ? Math.Abs(b.Y - a.Y) : Math.Abs(b.X - a.X));
                    if (isUpright)
                    {
                        Line(context, a.X + off, a.Y, a.X + off, b.Y);
                        Line(context, a.X, a.Y, a.X + off, a.Y);
                        Line(context, b.X, b.Y, b.X + off, b.Y);
                        texts.Add((number, a.X + off - instance.TextHeight * 2, (a.Y + b.Y) / 2, instance.TextHeight, Soft));
                    }
                    else
                    {
                        Line(context, a.X, a.Y + off, b.X, b.Y + off);
                        Line(context, a.X, a.Y, a.X, a.Y + off);
                        Line(context, b.X, b.Y, b.X, b.Y + off);
                        texts.Add((number, (a.X + b.X) / 2, a.Y + off + instance.TextHeight, instance.TextHeight, Soft));
                    }
                }
            }

            foreach (var look in looks)
            {
                look.Context.Close();
                look.Geometry.Freeze();
                canvas.Children.Add(new Path { Data = look.Geometry, Stroke = look.Stroke, Fill = look.Fill, StrokeThickness = look.Thickness * unit });
            }

            foreach (var text in texts)
            {
                // AutoCAD's height is the height of the capitals: about 0.7 of the size of a WPF font.
                var block = new TextBlock { Text = text.Text, FontSize = Math.Max(1, text.Height / 0.7), Foreground = text.Brush };
                block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var at = At(text.X, text.Y);
                Canvas.SetLeft(block, at.X - block.DesiredSize.Width / 2);
                Canvas.SetTop(block, at.Y - block.DesiredSize.Height / 2);
                canvas.Children.Add(block);
            }

            return new MezzaninePainted(model.Primitives.Count + pieces.Count - rest.Count, view.Shapes.Count, texts.Count, looks.Count);
        }
    }
}
