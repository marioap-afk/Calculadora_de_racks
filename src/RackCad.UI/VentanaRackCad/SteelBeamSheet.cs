using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using RackCad.Application.Geometry;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>How a line and what it encloses look.</summary>
    internal sealed record SteelBeamLook(Brush Stroke, Brush Fill = null, double Thickness = 1, DoubleCollection Dash = null, FillRule Rule = FillRule.Nonzero);

    /// <summary>The looks of the pictures of a beam, on the dark background of the previews.</summary>
    internal static class SteelBeamLooks
    {
        private static readonly Brush SteelLine = Of(0xC9D3DC);
        private static readonly Brush PlateLine = Of(0xF0A27F);
        private static readonly Brush HoleFill = Of(0x16202B);

        // A tube is two outlines of one shape: what the inner one encloses is empty.
        internal static readonly SteelBeamLook Steel = new SteelBeamLook(SteelLine, Of(0x5F6C79), 1, Rule: FillRule.EvenOdd);
        internal static readonly SteelBeamLook SteelHidden = new SteelBeamLook(Of(0x9FADBA), null, 0.9, Dashes(4, 3));
        internal static readonly SteelBeamLook Plate = new SteelBeamLook(PlateLine, Of(0xB5542E, 0.88), 1.2);
        internal static readonly SteelBeamLook PlateHidden = new SteelBeamLook(PlateLine, null, 0.9, Dashes(4, 3));
        internal static readonly SteelBeamLook Hole = new SteelBeamLook(PlateLine, HoleFill);
        internal static readonly SteelBeamLook HoleHidden = new SteelBeamLook(PlateLine, null, 0.7, Dashes(2.5, 2));
        internal static readonly SteelBeamLook BadHole = new SteelBeamLook(Of(0xFF6B6B), HoleFill, 2.2);
        internal static readonly SteelBeamLook Stiffener = new SteelBeamLook(Of(0xF2C27B), Of(0x8F6420, 0.9), 1);
        internal static readonly SteelBeamLook StiffenerHidden = new SteelBeamLook(Of(0xF2C27B), null, 0.9, Dashes(4, 3));
        internal static readonly SteelBeamLook Gusset = new SteelBeamLook(Of(0x8FD3FF), Of(0x2E6C99, 0.9), 1.1);
        internal static readonly SteelBeamLook GussetHidden = new SteelBeamLook(Of(0x8FD3FF), null, 0.9, Dashes(4, 3));
        internal static readonly SteelBeamLook Marked = new SteelBeamLook(Brushes.White, Of(0x378ADD), 1.1);
        internal static readonly SteelBeamLook Other = new SteelBeamLook(Of(0x9FADBA), Of(0x3A4652, 0.8), 1, Rule: FillRule.EvenOdd);
        internal static readonly SteelBeamLook New = new SteelBeamLook(Of(0xB5F0C2), Of(0x2F9150), 1.2);
        internal static readonly SteelBeamLook NewHole = new SteelBeamLook(Of(0x7CE79A), HoleFill, 2);
        internal static readonly SteelBeamLook Gone = new SteelBeamLook(Of(0xFFC2BC), Of(0xB23A32), 1.2);
        internal static readonly SteelBeamLook GoneHole = new SteelBeamLook(Of(0xFF7A70), HoleFill, 2);
        internal static readonly SteelBeamLook NewHidden = new SteelBeamLook(Of(0x7CE79A), null, 0.9, Dashes(4, 3));
        internal static readonly SteelBeamLook GoneHidden = new SteelBeamLook(Of(0xFF7A70), null, 0.9, Dashes(4, 3));
        internal static readonly SteelBeamLook Dimension = new SteelBeamLook(Of(0x85B7EB), null, 0.8);
        internal static readonly SteelBeamLook Level = new SteelBeamLook(Of(0x85B7EB), null, 0.8, Dashes(3, 2));

        internal static readonly Brush Title = Of(0xEFEFEF);
        internal static readonly Brush Soft = Of(0xB4BFCA);
        internal static readonly Brush Measure = Of(0x85B7EB);
        internal static readonly Brush Bad = Of(0xFF8C8C);

        /// <summary>The same look, that much darker: a face that is not the front one.</summary>
        internal static SteelBeamLook Shaded(SteelBeamLook look, double shade)
        {
            if (shade <= 0 || look.Fill is not SolidColorBrush fill) return look;
            byte Down(byte value) => (byte)(value * (1 - shade));
            var brush = new SolidColorBrush(Color.FromRgb(Down(fill.Color.R), Down(fill.Color.G), Down(fill.Color.B)));
            brush.Freeze();
            return look with { Fill = brush };
        }

        /// <summary>The same look, seen through: what is drawn over it is what matters.</summary>
        internal static SteelBeamLook Faded(SteelBeamLook look)
        {
            if (look.Fill is not SolidColorBrush fill) return look;
            var brush = new SolidColorBrush(fill.Color) { Opacity = 0.35 };
            brush.Freeze();
            return look with { Fill = brush, Thickness = 0.8 };
        }

        private static Brush Of(int rgb, double opacity = 1)
        {
            var brush = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb)) { Opacity = opacity };
            brush.Freeze();
            return brush;
        }

        private static DoubleCollection Dashes(params double[] lengths)
        {
            var dashes = new DoubleCollection(lengths);
            dashes.Freeze();
            return dashes;
        }
    }

    /// <summary>How the inches of a beam go on a sheet: Y goes up in the beam and down on the sheet.</summary>
    internal readonly record struct SteelBeamFrame(double Scale, double OriginX, double OriginY)
    {
        /// <summary>What fits that part of the beam in the middle of a sheet, with that room around it.</summary>
        internal static SteelBeamFrame Fit(double minX, double maxX, double minY, double maxY, double width, double height, double left, double top, double right, double bottom)
        {
            var scale = Math.Min(60, Math.Min((width - left - right) / Math.Max(maxX - minX, 0.1), (height - top - bottom) / Math.Max(maxY - minY, 0.1)));
            return new SteelBeamFrame(scale, left + (width - left - right) / 2 - (minX + maxX) / 2 * scale, top + (height - top - bottom) / 2 + (minY + maxY) / 2 * scale);
        }

        internal double X(double x) => OriginX + x * Scale;

        internal double Y(double y) => OriginY - y * Scale;

        internal Point At(Point2D point) => new Point(X(point.X), Y(point.Y));
    }

    /// <summary>
    /// I-88: a picture of a beam, in the units of the screen, which the page fits to its room. What is drawn one after another with the same look is one path: a shape for each hole
    /// would slow the page.
    /// </summary>
    internal sealed class SteelBeamSheet
    {
        private readonly Canvas _canvas;
        private readonly List<(SteelBeamLook Look, StreamGeometry Geometry, StreamGeometryContext Context, Canvas On)> _open = new List<(SteelBeamLook, StreamGeometry, StreamGeometryContext, Canvas)>();
        private Canvas _on;

        internal SteelBeamSheet(string name, double width, double height)
        {
            Name = name;
            _canvas = _on = new Canvas { Width = width, Height = height, SnapsToDevicePixels = false };
            AutomationProperties.SetName(_canvas, name);
        }

        internal string Name { get; }

        internal double Width => _canvas.Width;

        internal double Height => _canvas.Height;

        /// <summary>How many shapes it was asked to draw, and its texts.</summary>
        internal int Shapes { get; private set; }

        internal List<string> Texts { get; } = new List<string>();

        /// <summary>What it draws only shows inside of that part of the sheet.</summary>
        internal void Clipped(Rect clip, Action draw)
        {
            Close();
            var inside = new Canvas { Width = Width, Height = Height, Clip = new RectangleGeometry(clip) };
            _canvas.Children.Add(inside);
            _on = inside;
            draw();
            Close();
            _on = _canvas;
        }

        internal void Figure(SteelBeamLook look, IReadOnlyList<Point> points, bool isClosed)
        {
            if (points.Count < 2) return;
            Shapes++;
            var context = In(look);
            context.BeginFigure(points[0], isClosed && look.Fill != null, isClosed);
            context.PolyLineTo(points.Skip(1).ToList(), true, true);
        }

        internal void Line(SteelBeamLook look, double x1, double y1, double x2, double y2) => Figure(look, new[] { new Point(x1, y1), new Point(x2, y2) }, false);

        internal void Box(SteelBeamLook look, double x1, double y1, double x2, double y2) => Figure(look, new[] { new Point(x1, y1), new Point(x2, y1), new Point(x2, y2), new Point(x1, y2) }, true);

        internal void Circle(SteelBeamLook look, double x, double y, double radius)
        {
            Shapes++;
            var context = In(look);
            context.BeginFigure(new Point(x - radius, y), look.Fill != null, true);
            context.ArcTo(new Point(x + radius, y), new Size(radius, radius), 0, false, SweepDirection.Clockwise, true, true);
            context.ArcTo(new Point(x - radius, y), new Size(radius, radius), 0, false, SweepDirection.Clockwise, true, true);
        }

        /// <param name="align">Where the text is of its point: 0 after it, 0.5 in its middle, 1 before it.</param>
        internal void Text(string text, double x, double y, Brush brush, double align = 0.5, double size = 11, bool isStrong = false)
        {
            if (text.Length == 0) return;
            Close(); // over what was drawn before
            Texts.Add(text);
            var block = new TextBlock { Text = text, Foreground = brush, FontSize = size, FontWeight = isStrong ? FontWeights.SemiBold : FontWeights.Normal };
            block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(block, Math.Max(2, Math.Min(Width - block.DesiredSize.Width - 2, x - block.DesiredSize.Width * align)));
            Canvas.SetTop(block, y - block.DesiredSize.Height / 2);
            _on.Children.Add(block);
        }

        /// <summary>A measure from side to side, with its text under the line, or over it.</summary>
        internal void Across(double x1, double x2, double y, string text, bool isOver = false)
        {
            if (Math.Abs(x2 - x1) < 1) return;
            Line(SteelBeamLooks.Dimension, x1, y, x2, y);
            Line(SteelBeamLooks.Dimension, x1, y - 4, x1, y + 4);
            Line(SteelBeamLooks.Dimension, x2, y - 4, x2, y + 4);
            Text(text, (x1 + x2) / 2, isOver ? y - 9 : y + 10, SteelBeamLooks.Measure);
        }

        /// <summary>A measure up and down, with its text at the right of the line, or at its left.</summary>
        internal void Down(double y1, double y2, double x, string text, bool isLeft = false)
        {
            if (Math.Abs(y2 - y1) < 1) return;
            Line(SteelBeamLooks.Dimension, x, y1, x, y2);
            Line(SteelBeamLooks.Dimension, x - 4, y1, x + 4, y1);
            Line(SteelBeamLooks.Dimension, x - 4, y2, x + 4, y2);
            Text(text, isLeft ? x - 6 : x + 6, (y1 + y2) / 2, SteelBeamLooks.Measure, isLeft ? 1 : 0);
        }

        internal void Title(string text) => Text(text, Width / 2, 12, SteelBeamLooks.Title, size: 12, isStrong: true);

        internal Canvas Done()
        {
            Close();
            return _canvas;
        }

        private StreamGeometryContext In(SteelBeamLook look)
        {
            if (_open.Count > 0 && Equals(_open[0].Look, look)) return _open[0].Context;
            Close();
            var geometry = new StreamGeometry { FillRule = look.Rule };
            _open.Add((look, geometry, geometry.Open(), _on));
            return _open[0].Context;
        }

        private void Close()
        {
            foreach (var (look, geometry, context, on) in _open)
            {
                context.Close();
                geometry.Freeze();
                on.Children.Add(new Path { Data = geometry, Stroke = look.Stroke, Fill = look.Fill, StrokeThickness = look.Thickness, StrokeDashArray = look.Dash, StrokeLineJoin = PenLineJoin.Round });
            }

            _open.Clear();
        }
    }
}
