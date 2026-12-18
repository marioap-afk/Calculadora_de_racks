using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-78 (Lote 5): the view of the page «Mezzanine». Its parts, its matrix and its drawing are put after the gesture that changed them ended: a list that is
    /// replaced while its own ComboBox is still telling its choice brings AutoCAD down, and a button that is replaced between the press and the release loses its
    /// click. The focus and the place of the tables stay where they were.
    /// </summary>
    public partial class MezzaninePageView : UserControl
    {
        private const double SideWidth = 300;
        private const double NarrowWidth = 820;

        private readonly MezzaninePageViewModel _viewModel;
        private readonly DispatcherTimer _whilePressed;
        private bool _isPosted;
        private bool _staleParts = true;
        private bool _staleMatrix = true;
        private bool _staleDrawing = true;

        public MezzaninePageView(MezzaninePageViewModel viewModel)
        {
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            InitializeComponent();
            DataContext = viewModel;
            _whilePressed = new DispatcherTimer(DispatcherPriority.Background, Dispatcher) { Interval = TimeSpan.FromMilliseconds(30) };
            _whilePressed.Tick += (_, _) => Refresh();
            foreach (var (brush, text) in MezzaninePreviewPainter.Legend) MezzanineLegend.Children.Add(LegendOf(brush, text));
            _viewModel.PropertyChanged += OnViewModelChanged;
            _viewModel.Drawn += () => Post(ref _staleMatrix);
            _viewModel.PreviewStale += () => Post(ref _staleDrawing);
            IsVisibleChanged += (_, _) => Post(ref _staleParts);
            AddHandler(Keyboard.LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(OnBoxLeft), handledEventsToo: true);
            SizeChanged += (_, e) =>
            {
                if (e.WidthChanged) Place();
            };
        }

        /// <summary>What the preview drew, and the editor of cabeceras shown in place of the page. What the tests read.</summary>
        internal MezzaninePainted Painted { get; private set; }

        internal CabeceraEditorView CabeceraView => MezzanineCabecera.Content as CabeceraEditorView;

        // ------------------------------------------------------------------ what is put and drawn here, only while it is seen

        private void OnViewModelChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MezzaninePageViewModel.Blocks) || e.PropertyName == nameof(MezzaninePageViewModel.SideBlocks) || e.PropertyName == nameof(MezzaninePageViewModel.PreviewBar)
                || e.PropertyName == nameof(MezzaninePageViewModel.Cabecera) || e.PropertyName == nameof(MezzaninePageViewModel.Tab)) Post(ref _staleParts);
        }

        private void Post(ref bool stale)
        {
            stale = true;
            if (_isPosted || !IsVisible) return;
            _isPosted = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(Refresh));
        }

        private void Refresh()
        {
            _isPosted = false;
            _whilePressed.Stop();
            if (!IsVisible) return;
            if (Mouse.LeftButton == MouseButtonState.Pressed)
            {
                _isPosted = true;
                _whilePressed.Start();
                return;
            }

            Show();
        }

        /// <summary>Puts the parts that are others and draws what changed.</summary>
        internal void Show() => _viewModel.Contained(() =>
        {
            if (_staleParts)
            {
                _staleParts = false;
                ShowParts();
            }

            if (_staleMatrix)
            {
                _staleMatrix = false;
                if (_viewModel.Tab == MezzanineTab.Matrix) MezzanineMatrix.Show(_viewModel);
                if (_viewModel.Tab == MezzanineTab.Fronts) MezzanineElevation.Show(_viewModel);
            }

            if (_staleDrawing && _viewModel.IsDrawingShown)
            {
                _staleDrawing = false;
                Painted = MezzaninePreviewPainter.Paint(MezzanineCanvas, _viewModel.BuildPreview(), _viewModel.Catalog);
            }
        });

        private void ShowParts()
        {
            if (!ReferenceEquals(CabeceraView?.ViewModel, _viewModel.Cabecera)) MezzanineCabecera.Content = _viewModel.Cabecera == null ? null : new CabeceraEditorView(_viewModel.Cabecera);
            MezzanineScroll.Visibility = _viewModel.Cabecera == null ? Visibility.Visible : Visibility.Collapsed;

            var focused = Keyboard.FocusedElement is FrameworkElement element && IsAncestorOf(element) ? (element.DataContext as MezzanineCell)?.Name : null;
            var isPut = Put(MezzanineBlocks, _viewModel.Blocks) | Put(MezzanineSideBlocks, _viewModel.SideBlocks);
            if (!ReferenceEquals(MezzaninePreviewBar.Content, _viewModel.PreviewBar))
            {
                MezzaninePreviewBar.Content = _viewModel.PreviewBar;
                isPut = true;
            }

            MezzanineMatrixPanel.Visibility = _viewModel.Tab == MezzanineTab.Matrix ? Visibility.Visible : Visibility.Collapsed;
            MezzanineElevationPanel.Visibility = _viewModel.Tab == MezzanineTab.Fronts ? Visibility.Visible : Visibility.Collapsed;
            Place();
            if (isPut && !string.IsNullOrEmpty(focused)) Focus(focused);
        }

        private bool Put(ItemsControl place, IReadOnlyList<MezzanineBlock> blocks)
        {
            if (ReferenceEquals(place.ItemsSource, blocks)) return false;
            var offsets = Scrolls(place).Select(scroll => scroll.HorizontalOffset).ToList();
            place.ItemsSource = blocks;
            if (offsets.All(offset => offset == 0)) return true;
            UpdateLayout();
            foreach (var (scroll, offset) in Scrolls(place).Zip(offsets)) scroll.ScrollToHorizontalOffset(offset);
            return true;
        }

        private static IEnumerable<ScrollViewer> Scrolls(DependencyObject place) => Inside(place).OfType<ScrollViewer>().Where(scroll => scroll.DataContext is MezzanineTable);

        private void Focus(string name)
        {
            UpdateLayout();
            var control = Inside(this).OfType<Control>().FirstOrDefault(one => one.Focusable && one.IsEnabled && one.IsVisible && one.DataContext is MezzanineCell cell && cell.Name == name);
            if (control == null) return;
            control.Focus();
            (control as TextBox)?.SelectAll();
        }

        private static IEnumerable<DependencyObject> Inside(DependencyObject root)
        {
            for (var at = 0; at < VisualTreeHelper.GetChildrenCount(root); at++)
            {
                var child = VisualTreeHelper.GetChild(root, at);
                yield return child;
                foreach (var deeper in Inside(child)) yield return deeper;
            }
        }

        // What goes beside the tab: at the left the types of front, at the right what is selected in the matrix; with little room, over or under it.
        private void Place()
        {
            var isMatrix = _viewModel.Tab == MezzanineTab.Matrix;
            var hasSide = isMatrix || _viewModel.Tab == MezzanineTab.Fronts;
            var isNarrow = ActualWidth > 0 && ActualWidth < NarrowWidth;
            MezzanineSide.Visibility = hasSide ? Visibility.Visible : Visibility.Collapsed;
            MezzanineSide.Width = isNarrow ? double.NaN : isMatrix ? SideWidth : 230;
            MezzanineSide.Margin = isNarrow ? new Thickness(0) : isMatrix ? new Thickness(18, 0, 0, 0) : new Thickness(0, 0, 22, 0);
            Grid.SetColumn(MezzanineSide, isNarrow ? 1 : isMatrix ? 2 : 0);
            Grid.SetRow(MezzanineSide, isNarrow ? isMatrix ? 2 : 0 : 1);
        }

        private static UIElement LegendOf(Brush brush, string text)
        {
            var one = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 14, 2) };
            one.Children.Add(new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(2), Background = brush, BorderBrush = Brushes.Gray, BorderThickness = new Thickness(0.5), Margin = new Thickness(0, 0, 5, 0) });
            var label = new TextBlock { Text = text };
            label.SetResourceReference(TextBlock.ForegroundProperty, "ShellTextSecondaryBrush");
            one.Children.Add(label);
            return one;
        }

        // ------------------------------------------------------------------ the gestures

        // Enter reads the box, as leaving it does.
        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || !(e.OriginalSource is TextBox box) || CabeceraView != null) return;
            _viewModel.Contained(() => box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource());
            box.SelectAll();
            e.Handled = true;
        }

        // A box left for AutoCAD keeps the focus of the window, so «LostFocus» does not come: it is read here too. Its own menu does not leave it.
        private void OnBoxLeft(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (!(e.OriginalSource is TextBox box) || CabeceraView != null || e.NewFocus is ContextMenu || e.NewFocus is MenuItem) return;
            _viewModel.Contained(() => box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource());
        }

        // What scrolls only sideways leaves the wheel to the page, as anywhere else; an open list keeps it.
        private void OnSidewaysWheel(object sender, MouseWheelEventArgs e)
        {
            if (e.Handled || (e.OriginalSource is DependencyObject source && !IsAncestorOf(source))) return;
            e.Handled = true;
            MezzanineScroll.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent, Source = sender });
        }

        private void OnMatrixRoomChanged(object sender, SizeChangedEventArgs e) => MezzanineMatrix.Fit(MezzanineMatrixScroll.ActualWidth);

        private void OnCellButtonClick(object sender, RoutedEventArgs e) => _viewModel.Contained(() => ((sender as FrameworkElement)?.DataContext as MezzanineButton)?.Press());

        private void OnHomeClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.GoHome);

        private void OnUpdateClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.UpdateDrawing);

        private void OnInsertClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.Insert);

        private void OnViewsClick(object sender, RoutedEventArgs e) => _viewModel.Contained(() => _viewModel.IsViewsOpen = !_viewModel.IsViewsOpen);

        private void OnUndoClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.Undo);

        private void OnResetClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.Reset);

        private void OnStopEditingClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.StopEditing);
    }
}
