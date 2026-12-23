using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.PickTower;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.Systems.PushBack;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>What a preview drew: its pieces, its texts and the paths that hold them.</summary>
    internal sealed record PickTowerPainted(int Pieces, int Texts, int Paths);

    /// <summary>
    /// I-79 (Lote 7, ADR-0076): draws one view of a tower on a canvas in its own inches, which the view box of the page fits. The pieces come
    /// from the plan AutoCAD draws, read by <see cref="PushBackPreviewModel"/>, the same interpreter the editor of Push Back uses; the texts,
    /// the dimensions and the lines of a table are added here. One path per look of line: a shape per piece would slow the page.
    /// A plan is shown lying down, the first front at the left, because its fronts go up in the drawing and a long tower would not be seen.
    /// </summary>
    internal static class PickTowerPreviewPainter
    {
        /// <summary>The depth a beam seen end-on takes when its instance does not say it (inches).</summary>
        private const double BeamDepth = 4;

        internal static PickTowerPainted Paint(Canvas canvas, PickTowerView view, RackCatalog catalog, Func<string, Brush> token)
        {
            canvas.Children.Clear();
            if (view == null)
            {
                canvas.Width = canvas.Height = 0;
                return null;
            }

            var lying = IsLying(view);
            canvas.Width = lying ? view.MaxY - view.MinY : view.MaxX - view.MinX;
            canvas.Height = lying ? view.MaxX - view.MinX : view.MaxY - view.MinY;
            // Y goes up in the drawing and down on the canvas; lying down is a quarter of a turn, not a mirror.
            Point At(double x, double y) => lying ? new Point(y - view.MinY, x - view.MinX) : new Point(x - view.MinX, view.MaxY - y);
            // The lines keep their look whatever the size of the view.
            var unit = Math.Max(0.5, canvas.Width / 900);

            var primary = token("ShellTextPrimaryBrush");
            var secondary = token("ShellTextSecondaryBrush");
            var beams = token("ShellStatusWarningBrush");
            var beds = token("ShellStatusInfoBrush");
            var safety = token("ShellStatusSuccessBrush"); // the colour of what a post has in «Extremos y seguridad»

            var looks = new List<(Brush Stroke, double Thickness, bool IsDashed, StreamGeometry Geometry, StreamGeometryContext Context)>();
            // Lote 16: what of the steel of the tunnels is behind something is dashed, as in the drawing.
            StreamGeometryContext In(Brush stroke, double thickness, bool isDashed = false)
            {
                foreach (var look in looks)
                    if (ReferenceEquals(look.Stroke, stroke) && look.Thickness == thickness && look.IsDashed == isDashed) return look.Context;
                var geometry = new StreamGeometry();
                looks.Add((stroke, thickness, isDashed, geometry, geometry.Open()));
                return looks[looks.Count - 1].Context;
            }

            void Line(StreamGeometryContext context, double x1, double y1, double x2, double y2)
            {
                context.BeginFigure(At(x1, y1), false, false);
                context.LineTo(At(x2, y2), true, false);
            }

            // Two pieces the interpreter does not read whole: a rear stop seen end-on, which carries the length of its beam though only its depth
            // is seen, and a diagonal, which says its length and its angle from the hole it starts at.
            static double Of(HeaderBlockInstance piece, string name) => piece.DynamicParameters.TryGetValue(name, out var value) ? value : 0;
            static bool IsEndOn(HeaderBlockInstance piece) => piece.Role == HeaderBlockRole.Tope && string.Equals(piece.View, "LATERAL", StringComparison.OrdinalIgnoreCase);
            static bool IsDiagonal(HeaderBlockInstance piece) => piece.Role == HeaderBlockRole.Diagonal && Of(piece, SelectiveRackDefaults.LengthParam) > 0;
            static bool IsPanel(HeaderBlockInstance piece) => piece.Role == HeaderBlockRole.FloorPanel; // Lote 12: as the mezzanine shows them
            var pieces = view.Plan.Flatten().Instances;
            var rest = pieces.Where(piece => !IsEndOn(piece) && !IsDiagonal(piece) && !IsPanel(piece)).ToList();
            var model = PushBackPreviewModel.Build(new HeaderRunPlan(Array.Empty<HeaderGroup>(), rest), catalog, null, BeamDepth);
            foreach (var stop in pieces.Where(IsEndOn))
            {
                var deep = Of(stop, SelectiveSafetyDefaults.SaqueParam) is var saque && saque > 0 ? saque : 3;
                Line(In(beams, 2.4), stop.Insertion.X, stop.Insertion.Y, stop.Insertion.X + (stop.MirroredX ? -deep : deep), stop.Insertion.Y);
            }

            foreach (var diagonal in pieces.Where(IsDiagonal))
            {
                // In a mirrored header the whole diagonal is mirrored, its angle included: it goes the other way and still up.
                var (from, length, angle) = (diagonal.ConnectionAnchor, Of(diagonal, SelectiveRackDefaults.LengthParam), diagonal.RotationRadians);
                var across = length * Math.Cos(angle) * (diagonal.MirroredX ? -1 : 1);
                Line(In(secondary, 0.8), from.X, from.Y, from.X + across, from.Y + length * Math.Sin(angle));
            }

            foreach (var piece in model.Primitives)
            {
                var (stroke, thickness) = piece.Role switch
                {
                    HeaderBlockRole.Post => (primary, 1.8),
                    HeaderBlockRole.BasePlate => (primary, 1.8),
                    HeaderBlockRole.Separator => (secondary, 1.2),
                    HeaderBlockRole.Beam or HeaderBlockRole.Tope => (beams, 2.4),
                    HeaderBlockRole.Rail => (beds, 2.0),
                    HeaderBlockRole.Roller or HeaderBlockRole.Brake or HeaderBlockRole.Stop => (beds, 0.6),
                    HeaderBlockRole.Pallet => (secondary, 0.8),
                    HeaderBlockRole.Safety => (safety, 2.4),
                    _ => (primary, 0.8),
                };
                var context = In(stroke, thickness);
                switch (piece.Kind)
                {
                    // The block of a pallet is inserted at the middle of its base: the interpreter gives the box from that point.
                    case PushBackPreviewKind.Box when piece.Role == HeaderBlockRole.Pallet:
                        var half = (piece.X2 - piece.X1) / 2;
                        Box(context, At(piece.X1 - half, piece.Y1), At(piece.X2 - half, piece.Y2));
                        break;
                    case PushBackPreviewKind.Line:
                        Line(context, piece.X1, piece.Y1, piece.X2, piece.Y2);
                        break;
                    case PushBackPreviewKind.Box:
                        Box(context, At(piece.X1, piece.Y1), At(piece.X2, piece.Y2));
                        break;
                    // A guard of a post, an entrance guide or a defense seen end-on: a box on the point it is inserted at.
                    case PushBackPreviewKind.Marker when piece.Role == HeaderBlockRole.Safety:
                        Box(context, At(piece.X1 - 3, piece.Y1 - (lying ? 3 : 0)), At(piece.X1 + 3, piece.Y1 + (lying ? 3 : 6)));
                        break;
                    default:
                        Box(context, At(piece.X1 - 0.9, piece.Y1 - 0.9), At(piece.X1 + 0.9, piece.Y1 + 0.9));
                        break;
                }
            }

            // The cover of the floor of an aisle has no block (Lote 11): the color of the beds. The steel of the tunnels (Lote 16), the color of the posts.
            foreach (var line in view.Lines)
                Line(line.Kind switch
                {
                    PickTowerLineKind.Deck => In(token("ShellStatusInfoBrush"), 1.0),
                    PickTowerLineKind.Steel => In(primary, 1.2),
                    PickTowerLineKind.SteelHidden => In(secondary, 0.6, isDashed: true),
                    _ => In(primary, 0.8),
                }, line.X1, line.Y1, line.X2, line.Y2);

            // Its entrepaños (Lote 12), as the mezzanine shows them: a line in a plan, its C under the top of the larguero in a cut, and its end in a face.
            var soft = In(token("ShellTextSecondaryBrush"), 0.8);
            foreach (var panel in pieces.Where(IsPanel))
            {
                var (from, length) = (panel.ConnectionAnchor, Of(panel, SelectiveRackDefaults.LengthParam));
                if (string.Equals(panel.View, "PLANTA", StringComparison.OrdinalIgnoreCase)) Line(soft, from.X, from.Y, from.X + length, from.Y);
                else if (length > 0) Box(soft, At(from.X, from.Y - 1.5), At(from.X + length, from.Y));
                else Box(soft, At(from.X - 1.5, from.Y - 1.5), At(from.X + 1.5, from.Y));
            }

            var texts = new List<(string Text, double X, double Y, double Height, Brush Brush)>();
            foreach (var instance in view.Plan.LooseInstances)
            {
                if (instance.Role == HeaderBlockRole.Annotation) texts.Add((instance.Text, instance.Insertion.X, instance.Insertion.Y, instance.TextHeight, primary));
                else if (instance.Role == HeaderBlockRole.Dimension)
                {
                    // As AutoCAD draws it: the line at its distance, its two ends back to what it measures, and the number over it.
                    var context = In(secondary, 0.6);
                    var (a, b, off) = (instance.Insertion, instance.ConnectionAnchor, instance.DimensionOffset);
                    var upright = Math.Abs(b.X - a.X) < Math.Abs(b.Y - a.Y);
                    var number = PickTowerNumbers.Plain(upright ? Math.Abs(b.Y - a.Y) : Math.Abs(b.X - a.X));
                    if (upright)
                    {
                        Line(context, a.X + off, a.Y, a.X + off, b.Y);
                        Line(context, a.X, a.Y, a.X + off, a.Y);
                        Line(context, b.X, b.Y, b.X + off, b.Y);
                        texts.Add((number, a.X + off - instance.TextHeight * 2, (a.Y + b.Y) / 2, instance.TextHeight, secondary));
                    }
                    else
                    {
                        Line(context, a.X, a.Y + off, b.X, b.Y + off);
                        Line(context, a.X, a.Y, a.X, a.Y + off);
                        Line(context, b.X, b.Y, b.X, b.Y + off);
                        texts.Add((number, (a.X + b.X) / 2, a.Y + off + instance.TextHeight, instance.TextHeight, secondary));
                    }
                }
            }

            foreach (var look in looks)
            {
                look.Context.Close();
                look.Geometry.Freeze();
                var path = new Path { Data = look.Geometry, Stroke = look.Stroke, StrokeThickness = look.Thickness * unit };
                if (look.IsDashed) path.StrokeDashArray = new DoubleCollection { 6, 4 };
                canvas.Children.Add(path);
            }

            foreach (var text in texts)
            {
                // AutoCAD's height is the height of the capitals: about 0.7 of the size of a WPF font.
                var block = new TextBlock { Text = text.Text, FontSize = Math.Max(1, text.Height / 0.7), Foreground = text.Brush };
                block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                // Lying down, the title of the view would end at its side: it goes over it, as in the other views.
                var isTitle = lying && text.Height >= PickTowerViews.TitleHeight && text.Text.Length > 1;
                var at = isTitle ? new Point(canvas.Width / 2, block.DesiredSize.Height) : At(text.X, text.Y);
                Canvas.SetLeft(block, at.X - block.DesiredSize.Width / 2);
                Canvas.SetTop(block, at.Y - block.DesiredSize.Height / 2);
                canvas.Children.Add(block);
            }

            return new PickTowerPainted(model.Primitives.Count + pieces.Count - rest.Count, texts.Count, canvas.Children.OfType<Path>().Count());
        }

        /// <summary>The plan of a level is shown lying down.</summary>
        internal static bool IsLying(PickTowerView view) => view != null && view.Key.Kind == PickTowerViewKind.LevelPlan;

        private static void Box(StreamGeometryContext context, Point a, Point b)
        {
            context.BeginFigure(a, false, true);
            context.PolyLineTo(new[] { new Point(b.X, a.Y), b, new Point(a.X, b.Y) }, true, false);
        }
    }
}
