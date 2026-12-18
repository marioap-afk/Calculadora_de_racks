using System;
using System.ComponentModel;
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
    /// the page, the very object «Insertar en el dibujo…» hands to AutoCAD, on a canvas the view box fits to the page.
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

        /// <summary>How many shapes the preview draws (curves and texts): what the tests read.</summary>
        internal int PreviewShapeCount => TowerPreviewCanvas.Children.Count;

        private void OnViewModelChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PickTowerPageViewModel.Schematic)) _viewModel.Contained(DrawPreview);
        }

        // Y goes up in the drawing and down on the canvas: a point (x, y) is drawn at (x - minX + pad, maxY - y + pad).
        private void DrawPreview()
        {
            TowerPreviewCanvas.Children.Clear();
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

            foreach (var curve in schematic.Curves)
            {
                var points = new PointCollection();
                foreach (var point in curve.Points) points.Add(At(point.X, point.Y));
                Shape shape = curve.IsClosed ? new Polygon { Points = points } : new Polyline { Points = points };
                shape.Stroke = curve.Role == PickTowerSchematicRole.Pallet || curve.Role == PickTowerSchematicRole.Dimension ? secondary
                    : curve.Role == PickTowerSchematicRole.Arrow ? accent
                    : primary;
                shape.StrokeThickness = curve.Role == PickTowerSchematicRole.Post || curve.Role == PickTowerSchematicRole.Beam
                                        || curve.Role == PickTowerSchematicRole.Floor || curve.Role == PickTowerSchematicRole.Bed ? 2 : 1;
                TowerPreviewCanvas.Children.Add(shape);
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
    }
}
