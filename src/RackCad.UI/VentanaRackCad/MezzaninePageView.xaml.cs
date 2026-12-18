using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using RackCad.Application.Systems.Shared.Access;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-78 (Lote 2): the view of the page «Mezzanine». The fields, the table and the answer are bindings of
    /// <see cref="MezzaninePageViewModel"/>; this file only routes the buttons and draws the preview: every curve, every placed block (with its
    /// provisional geometry, as AutoCAD draws it when the drawing lacks it) and every text of the plan, the very object «Insertar en el
    /// dibujo…» hands to AutoCAD, on a canvas the view box fits to the page.
    /// </summary>
    public partial class MezzaninePageView : UserControl
    {
        /// <summary>The margin around the plan in the preview (inches of the drawing).</summary>
        internal const double PreviewPadding = 12;

        private readonly MezzaninePageViewModel _viewModel;

        public MezzaninePageView(MezzaninePageViewModel viewModel)
        {
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            InitializeComponent();
            DataContext = viewModel;
            _viewModel.PropertyChanged += OnViewModelChanged;
            DrawPreview();
        }

        /// <summary>How many shapes the preview draws (curves and texts): what the tests read.</summary>
        internal int PreviewShapeCount => MezzaninePreviewCanvas.Children.Count;

        private void OnViewModelChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MezzaninePageViewModel.Drawing)) _viewModel.Contained(DrawPreview);
        }

        // Y goes up in the drawing and down on the canvas: a point (x, y) is drawn at (x - minX + pad, maxY - y + pad).
        private void DrawPreview()
        {
            MezzaninePreviewCanvas.Children.Clear();
            var plan = _viewModel.Drawing?.Plan;
            if (plan == null)
            {
                MezzaninePreviewCanvas.Width = 0;
                MezzaninePreviewCanvas.Height = 0;
                return;
            }

            var (minX, minY, maxX, maxY) = plan.Bounds();
            MezzaninePreviewCanvas.Width = maxX - minX + 2 * PreviewPadding;
            MezzaninePreviewCanvas.Height = maxY - minY + 2 * PreviewPadding;
            Point At(double x, double y) => new Point(x - minX + PreviewPadding, maxY - y + PreviewPadding);

            var primary = Brush("ShellTextPrimaryBrush", Brushes.Black);
            var secondary = Brush("ShellTextSecondaryBrush", Brushes.Gray);
            var accent = Brush("ShellStatusWarningBrush", Brushes.DarkOrange);

            foreach (var curve in plan.AllCurves())
            {
                var points = new PointCollection();
                foreach (var point in curve.Points) points.Add(At(point.X, point.Y));
                Shape shape = curve.IsClosed ? new Polygon { Points = points } : new Polyline { Points = points };
                shape.Stroke = curve.Role == AccessSketchRole.Joint || curve.Role == AccessSketchRole.Dimension ? secondary
                    : curve.Role == AccessSketchRole.Arrow || curve.Role == AccessSketchRole.Guardrail ? accent
                    : primary;
                shape.StrokeThickness = curve.Role == AccessSketchRole.Outline || curve.Role == AccessSketchRole.Guardrail ? 2 : 1;
                MezzaninePreviewCanvas.Children.Add(shape);
            }

            foreach (var text in plan.Texts)
            {
                // AutoCAD's height is the height of the capitals: about 0.7 of the size of a WPF font.
                var block = new TextBlock { Text = text.Text, FontSize = Math.Max(1, text.Height / 0.7), Foreground = primary };
                block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var size = block.DesiredSize;
                var at = At(text.Position.X, text.Position.Y);
                var left = text.Align == AccessTextAlign.Left ? at.X : text.Align == AccessTextAlign.Right ? at.X - size.Width : at.X - size.Width / 2;
                Canvas.SetLeft(block, left);
                Canvas.SetTop(block, at.Y - size.Height / 2);
                if (text.RotationDegrees != 0)
                {
                    // Counterclockwise in the drawing is clockwise on the canvas (Y flipped), around the point of the text.
                    block.RenderTransform = new RotateTransform(-text.RotationDegrees, at.X - left, size.Height / 2);
                }

                MezzaninePreviewCanvas.Children.Add(block);
            }
        }

        private Brush Brush(string key, Brush fallback) => TryFindResource(key) as Brush ?? fallback;

        // The table scrolls only sideways: the wheel over it scrolls the page, as anywhere else.
        private void OnAccessesWheel(object sender, MouseWheelEventArgs e)
        {
            if (e.Handled) return;
            e.Handled = true;
            MezzaninePageScroll.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent, Source = sender });
        }

        private void OnHomeClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.GoHome);

        private void OnAddAccessClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.AddAccess);

        private void OnExampleClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.ResetExample);

        private void OnRemoveAccessClick(object sender, RoutedEventArgs e) =>
            _viewModel.Contained(() => _viewModel.RemoveAccess((sender as FrameworkElement)?.DataContext as MezzanineAccessRow));

        private void OnInsertClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.Insert);

        private void OnUpdateClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.UpdateInDrawing);

        private void OnBringClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.Bring);
    }
}
