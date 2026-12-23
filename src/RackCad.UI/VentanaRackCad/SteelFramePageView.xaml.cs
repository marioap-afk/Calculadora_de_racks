using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-88: the view of the page «Marco rígido». As in «Mezzanine», its parts, its list of templates and its pictures are put after the gesture that changed them ended: a list that is
    /// replaced while its own ComboBox is still telling its choice brings AutoCAD down, and a button that is replaced between the press and the release loses its click. The focus
    /// stays where it was.
    /// </summary>
    public partial class SteelFramePageView : UserControl
    {
        private const double FieldsWidth = 352;
        private const double NarrowWidth = 800;

        private readonly SteelFramePageViewModel _viewModel;
        private readonly DispatcherTimer _whilePressed;
        private bool _isPosted;
        private bool _staleParts = true;
        private bool _stalePictures = true;
        private SteelColumnPageView _column; // each one is made the first time it is seen
        private SteelBeamPageView _beam;

        public SteelFramePageView(SteelFramePageViewModel viewModel)
        {
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            InitializeComponent();
            DataContext = viewModel;
            _whilePressed = new DispatcherTimer(DispatcherPriority.Background, Dispatcher) { Interval = TimeSpan.FromMilliseconds(30) };
            _whilePressed.Tick += (_, _) => Refresh();
            _viewModel.PropertyChanged += OnViewModelChanged;
            _viewModel.Drawn += () => Post(ref _stalePictures);
            IsVisibleChanged += (_, _) => Post(ref _staleParts);
            AddHandler(Keyboard.LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(OnBoxLeft), handledEventsToo: true);
            SizeChanged += (_, e) =>
            {
                if (e.WidthChanged) Place();
            };
        }

        /// <summary>The pictures shown. What the tests read.</summary>
        internal IReadOnlyList<SteelBeamPicture> Pictures { get; private set; } = Array.Empty<SteelBeamPicture>();

        // ------------------------------------------------------------------ what is put and drawn here, only while it is seen

        private void OnViewModelChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(SteelFramePageViewModel.Blocks) or nameof(SteelFramePageViewModel.TemplateList) or nameof(SteelFramePageViewModel.Tab)
                or nameof(SteelFramePageViewModel.Tabs) or nameof(SteelFramePageViewModel.PiecePage)) Post(ref _staleParts);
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

            if (_stalePictures)
            {
                _stalePictures = false;
                ShowPictures();
            }
        });

        private void ShowParts()
        {
            var focused = Keyboard.FocusedElement is FrameworkElement element && IsAncestorOf(element) ? (element.DataContext as MezzanineCell)?.Name : null;
            var isPut = !ReferenceEquals(SteelFrameBlocks.ItemsSource, _viewModel.Blocks) || !ReferenceEquals(SteelFrameTemplateHost.Content, _viewModel.TemplateList);
            SteelFrameTabs.Content = _viewModel.Tabs;
            SteelFrameBlocks.ItemsSource = _viewModel.Blocks;
            SteelFrameSideBlocks.ItemsSource = _viewModel.SideBlocks;
            SteelFrameTemplateHost.Content = _viewModel.TemplateList;
            SteelFramePieceHost.Content = _viewModel.PiecePage switch
            {
                SteelColumnPageViewModel column => _column ??= new SteelColumnPageView(column),
                SteelBeamPageViewModel beam => _beam ??= new SteelBeamPageView(beam),
                _ => null,
            };
            SteelFrameOwn.Visibility = _viewModel.HasPiecePage ? Visibility.Collapsed : Visibility.Visible;
            Place();
            if (isPut && !string.IsNullOrEmpty(focused)) Focus(focused);
        }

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

        private void ShowPictures()
        {
            Pictures = _viewModel.BuildPictures();
            SteelFramePictures.Children.Clear();
            UniformGrid pair = null; // the halves go two by two, where they come
            foreach (var picture in Pictures)
            {
                var isHalf = picture.Room == SteelBeamPictureRoom.Half;
                var frame = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(4),
                    Margin = new Thickness(0, 0, isHalf && pair == null ? 6 : 0, 6),
                    Child = new Viewbox { Stretch = Stretch.Uniform, MaxHeight = picture.Sheet.Height * 1.35, Child = picture.Sheet.Done() },
                };
                frame.SetResourceReference(Border.BackgroundProperty, "ShellPreviewBackgroundBrush");
                if (!isHalf)
                {
                    pair = null;
                    SteelFramePictures.Children.Add(frame);
                    continue;
                }

                if (pair != null)
                {
                    pair.Children.Add(frame);
                    pair = null;
                    continue;
                }

                pair = new UniformGrid { Columns = 2 };
                pair.Children.Add(frame);
                SteelFramePictures.Children.Add(pair);
            }
        }

        // The pictures go beside the fields, or under them with little room; the BOM has no pictures and takes the whole width.
        private void Place()
        {
            var isAlone = _viewModel.Tab == SteelFramePageTab.Bom;
            var isNarrow = isAlone || (ActualWidth > 0 && ActualWidth < NarrowWidth);
            FieldsColumn.Width = isNarrow ? new GridLength(1, GridUnitType.Star) : new GridLength(FieldsWidth);
            PicturesColumn.Width = isNarrow ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
            Grid.SetColumn(SteelFrameSide, isNarrow ? 0 : 1);
            Grid.SetRow(SteelFrameSide, isNarrow ? 1 : 0);
            SteelFrameSide.Visibility = isAlone ? Visibility.Collapsed : Visibility.Visible;
        }

        // ------------------------------------------------------------------ the gestures

        // Enter reads the box, as leaving it does; in the name of a template, it says yes.
        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || !(e.OriginalSource is TextBox box)) return;
            e.Handled = true;
            if (ReferenceEquals(box, SteelFrameTemplateName))
            {
                _viewModel.Contained(_viewModel.ConfirmTemplate);
                return;
            }

            _viewModel.Contained(() => box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource());
            box.SelectAll();
        }

        // A box left for AutoCAD keeps the focus of the window, so «LostFocus» does not come: it is read here too. Its own menu does not leave it.
        private void OnBoxLeft(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (!(e.OriginalSource is TextBox box) || e.NewFocus is ContextMenu || e.NewFocus is MenuItem) return;
            _viewModel.Contained(() => box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource());
        }

        // What scrolls only sideways leaves the wheel to the page, as anywhere else; an open list keeps it.
        private void OnSidewaysWheel(object sender, MouseWheelEventArgs e)
        {
            if (e.Handled || (e.OriginalSource is DependencyObject source && !IsAncestorOf(source))) return;
            e.Handled = true;
            SteelFrameScroll.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent, Source = sender });
        }

        private void OnCellButtonClick(object sender, RoutedEventArgs e) => _viewModel.Contained(() => ((sender as FrameworkElement)?.DataContext as MezzanineButton)?.Press());

        private void OnActionClick(object sender, RoutedEventArgs e) => _viewModel.Contained(() => ((sender as FrameworkElement)?.DataContext as SteelFrameAction)?.Button.Press());

        private void OnPieceCloseClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.ClosePiece);

        private void OnPieceBackToTemplateClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.BringPieceBack);

        private void OnPieceUpdateTemplateClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.UpdatePieceTemplate);

        private void OnHomeClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.GoHome);

        private void OnUpdateClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.UpdateDrawing);

        private void OnInsertClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.Insert);

        private void OnViewsClick(object sender, RoutedEventArgs e) => _viewModel.Contained(() => _viewModel.IsViewsOpen = !_viewModel.IsViewsOpen);

        private void OnUndoClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.Undo);

        private void OnResetClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.Reset);

        private void OnStopEditingClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.StopEditing);

        private void OnSaveToLibraryClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.SaveToLibrary);

        private void OnRereadClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.Reread);

        private void OnTemplateUpdateClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.UpdateTemplate);

        private void OnTemplateBackClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.BackToTemplate);

        private void OnTemplateSaveClick(object sender, RoutedEventArgs e) => Ask(SteelFrameTemplateQuestion.Save);

        private void OnTemplateRenameClick(object sender, RoutedEventArgs e) => Ask(SteelFrameTemplateQuestion.Rename);

        private void OnTemplateDeleteClick(object sender, RoutedEventArgs e) => Ask(SteelFrameTemplateQuestion.Delete);

        private void OnTemplateConfirmClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.ConfirmTemplate);

        private void OnTemplateCancelClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.CloseQuestion);

        private void Ask(SteelFrameTemplateQuestion question) => _viewModel.Contained(() =>
        {
            _viewModel.Ask(question);
            if (!_viewModel.IsAskingName) return;
            UpdateLayout();
            SteelFrameTemplateName.Focus();
            SteelFrameTemplateName.SelectAll();
        });
    }
}
