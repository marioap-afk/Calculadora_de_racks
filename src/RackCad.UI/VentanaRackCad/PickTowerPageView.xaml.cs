using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using RackCad.Application.Systems.PickTower;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 1): the view of the page «Torre de picking». The fields, the table and the answer are bindings of
    /// <see cref="PickTowerPageViewModel"/>; this file only routes the buttons and draws the preview: every curve and text of the schematic of
    /// the page, the very object «Insertar en el dibujo…» hands to AutoCAD, on a canvas the view box fits to the page. The curves go in one
    /// path per look of line (review of Lote 2): a face of 500 fronts has some ten thousand curves, and a shape each would slow the page.
    /// </summary>
    public partial class PickTowerPageView : UserControl
    {
        /// <summary>The margin around the schematic in the preview (inches of the drawing).</summary>
        internal const double PreviewPadding = 12;

        private readonly PickTowerPageViewModel _viewModel;

        public PickTowerPageView(PickTowerPageViewModel viewModel)
        {
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            InitializeComponent();
            DataContext = viewModel;
            _viewModel.PropertyChanged += OnViewModelChanged;
            DrawPreview();
        }

        private int _previewCurves;

        private int _previewTexts;

        /// <summary>How many elements the canvas holds: a path per look of line and a text block per text. What the tests read.</summary>
        internal int PreviewShapeCount => TowerPreviewCanvas.Children.Count;

        private int _previewPieces;

        /// <summary>How many curves the paths of the preview draw: those of the schematic and, Lote 3, those of its pieces.</summary>
        internal int PreviewCurveCount => _previewCurves;

        /// <summary>How many pieces of the structure the preview draws with their provisional geometry.</summary>
        internal int PreviewPieceCount => _previewPieces;

        /// <summary>How many texts of the schematic the preview writes.</summary>
        internal int PreviewTextCount => _previewTexts;

        /// <summary>How many paths hold the curves: one per look of line, never one per curve.</summary>
        internal int PreviewPathCount => TowerPreviewCanvas.Children.OfType<Path>().Count();

        private void OnViewModelChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PickTowerPageViewModel.Schematic)) _viewModel.Contained(DrawPreview);
        }

        // Y goes up in the drawing and down on the canvas: a point (x, y) is drawn at (x - minX + pad, maxY - y + pad).
        private void DrawPreview()
        {
            TowerPreviewCanvas.Children.Clear();
            _previewCurves = 0;
            _previewTexts = 0;
            _previewPieces = 0;
            var schematic = _viewModel.Schematic;
            if (schematic == null)
            {
                TowerPreviewCanvas.Width = 0;
                TowerPreviewCanvas.Height = 0;
                return;
            }

            var (minX, minY, maxX, maxY) = schematic.Bounds();
            TowerPreviewCanvas.Width = maxX - minX + 2 * PreviewPadding;
            TowerPreviewCanvas.Height = maxY - minY + 2 * PreviewPadding;
            Point At(double x, double y) => new Point(x - minX + PreviewPadding, maxY - y + PreviewPadding);

            var primary = Brush("ShellTextPrimaryBrush", Brushes.Black);
            var secondary = Brush("ShellTextSecondaryBrush", Brushes.Gray);
            var accent = Brush("ShellStatusWarningBrush", Brushes.DarkOrange);

            // One geometry per look of line, in the order the looks first appear.
            var looks = new List<(Brush Stroke, double Thickness, StreamGeometry Geometry, StreamGeometryContext Context)>();
            StreamGeometryContext ContextOf(Brush stroke, double thickness)
            {
                foreach (var look in looks)
                    if (ReferenceEquals(look.Stroke, stroke) && look.Thickness == thickness) return look.Context;
                var geometry = new StreamGeometry();
                var context = geometry.Open();
                looks.Add((stroke, thickness, geometry, context));
                return context;
            }

            // Lote 3: the pieces of the structure, with their provisional geometry at their corner (AutoCAD draws the block of their name).
            var curves = new List<PickTowerCurve>(schematic.Curves);
            foreach (var piece in schematic.PiecesOrEmpty)
                foreach (var curve in PickTowerProvisionalBlocks.CurvesOf(piece.Kind, piece.Width, piece.Height))
                    curves.Add(curve with
                    {
                        // A mirrored piece (the right block, D-23) is drawn mirrored inside its box, as AutoCAD inserts it.
                        Points = curve.Points.Select(p => new PickTowerPoint(piece.Mirrored ? piece.Corner.X + piece.Width - p.X : piece.Corner.X + p.X,
                            p.Y + piece.Corner.Y)).ToList(),
                    });
            _previewPieces = schematic.PiecesOrEmpty.Count;

            foreach (var curve in curves)
            {
                if (curve.Points.Count == 0) continue;
                var stroke = curve.Role == PickTowerSchematicRole.Pallet || curve.Role == PickTowerSchematicRole.Dimension ? secondary
                    : curve.Role == PickTowerSchematicRole.Arrow ? accent
                    : primary;
                var thickness = curve.Role == PickTowerSchematicRole.Post || curve.Role == PickTowerSchematicRole.Beam
                                || curve.Role == PickTowerSchematicRole.Floor || curve.Role == PickTowerSchematicRole.Bed ? 2.0 : 1.0;
                var context = ContextOf(stroke, thickness);
                context.BeginFigure(At(curve.Points[0].X, curve.Points[0].Y), false, curve.IsClosed);
                var rest = new List<Point>(curve.Points.Count - 1);
                for (var i = 1; i < curve.Points.Count; i++) rest.Add(At(curve.Points[i].X, curve.Points[i].Y));
                if (rest.Count > 0) context.PolyLineTo(rest, true, false);
                _previewCurves++;
            }

            foreach (var look in looks)
            {
                look.Context.Close();
                look.Geometry.Freeze();
                TowerPreviewCanvas.Children.Add(new Path { Data = look.Geometry, Stroke = look.Stroke, StrokeThickness = look.Thickness });
            }

            foreach (var text in schematic.Texts)
            {
                // AutoCAD's height is the height of the capitals: about 0.7 of the size of a WPF font.
                var block = new TextBlock { Text = text.Text, FontSize = Math.Max(1, text.Height / 0.7), Foreground = primary };
                block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var size = block.DesiredSize;
                var at = At(text.Position.X, text.Position.Y);
                var left = text.Align == PickTowerTextAlign.Left ? at.X : text.Align == PickTowerTextAlign.Right ? at.X - size.Width : at.X - size.Width / 2;
                Canvas.SetLeft(block, left);
                Canvas.SetTop(block, at.Y - size.Height / 2);
                TowerPreviewCanvas.Children.Add(block);
                _previewTexts++;
            }
        }

        private Brush Brush(string key, Brush fallback) => TryFindResource(key) as Brush ?? fallback;

        // The table scrolls only sideways: the wheel over it scrolls the page, as anywhere else.
        private void OnLevelsWheel(object sender, MouseWheelEventArgs e)
        {
            if (e.Handled) return;
            e.Handled = true;
            TowerPageScroll.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent, Source = sender });
        }

        private void OnHomeClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.GoHome);

        private void OnAddLevelClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.AddLevel);

        private void OnExampleClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.ResetExample);

        private void OnRemoveLevelClick(object sender, RoutedEventArgs e) =>
            _viewModel.Contained(() => _viewModel.RemoveLevel((sender as FrameworkElement)?.DataContext as PickTowerLevelRow));

        private void OnInsertClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.Insert);

        private void OnUpdateClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.UpdateTower); // Lote 5

        private void OnStopEditingClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.StopEditing); // Lote 5
    }
}
