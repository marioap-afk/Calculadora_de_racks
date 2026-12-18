using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using RackCad.Application.Systems.PickTower;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 1; Lote 7, ADR-0076): the view of the page «Torre de picking». The boxes, the lists and the answer are bindings of
    /// <see cref="PickTowerPageViewModel"/>; this file routes the buttons, keeps the buttons of the matrix in step with the tower and draws the
    /// two previews (<see cref="PickTowerPreviewPainter"/>), only while the page is seen.
    /// </summary>
    public partial class PickTowerPageView : UserControl
    {
        private static readonly Brush PushBackFill = Fill(0xCF, 0xE3, 0xF5);
        private static readonly Brush DynamicFill = Fill(0xDF, 0xD9, 0xF3);
        private static readonly Brush ThroughFill = Fill(0xD5, 0xEC, 0xD9);
        private static readonly Brush FloorFill = Fill(0xFB, 0xE3, 0xC0);
        private static readonly Brush TunnelFill = Fill(0xD3, 0xD8, 0xDD);
        private static readonly Brush OffFill = Fill(0xF1, 0xF4, 0xF8);
        private static readonly Brush Plain = Fill(0xFF, 0xFF, 0xFF);

        private readonly PickTowerPageViewModel _viewModel;
        private Button[] _frontHeads = Array.Empty<Button>();
        private Button[,] _cells = new Button[0, 0];
        private PickTowerMatrixCell[,] _shown = new PickTowerMatrixCell[0, 0];
        private bool _staleMatrix = true;
        private bool _staleSection = true;
        private bool _staleOther = true;

        public PickTowerPageView(PickTowerPageViewModel viewModel)
        {
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            InitializeComponent();
            DataContext = viewModel;
            Legend();
            _viewModel.PropertyChanged += OnViewModelChanged;
            _viewModel.MatrixChanged += OnMatrixChanged;
            IsVisibleChanged += (_, _) => Refresh();
        }

        /// <summary>What the preview of the cut draws. What the tests read.</summary>
        internal PickTowerPainted SectionPainted { get; private set; }

        internal PickTowerPainted OtherPainted { get; private set; }

        /// <summary>The button of a cell of the matrix.</summary>
        internal Button CellButton(int front, int level) => _cells[front - 1, level];

        internal Button FrontButton(int front) => _frontHeads[front - 1];

        private static Brush Fill(byte r, byte g, byte b) => UiSupport.FrozenBrush(Color.FromRgb(r, g, b));

        // ------------------------------------------------------------------ what is drawn here, only while it is seen

        private void OnViewModelChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PickTowerPageViewModel.SectionView)) _staleSection = true;
            else if (e.PropertyName == nameof(PickTowerPageViewModel.OtherView)) _staleOther = true;
            else return;
            if (IsVisible) Refresh();
        }

        private void OnMatrixChanged()
        {
            _staleMatrix = true;
            if (IsVisible) Refresh();
        }

        /// <summary>Draws what is stale: the matrix and the two previews.</summary>
        internal void Refresh(bool evenUnseen = false)
        {
            if (!IsVisible && !evenUnseen) return;
            _viewModel.Contained(() =>
            {
                if (_staleMatrix)
                {
                    _staleMatrix = false;
                    ShowMatrix();
                }

                if (_staleSection)
                {
                    _staleSection = false;
                    SectionPainted = PickTowerPreviewPainter.Paint(TowerSectionCanvas, _viewModel.SectionView, _viewModel.PreviewCatalog, Token);
                    TowerSectionPanel.Visibility = _viewModel.SectionView == null ? Visibility.Collapsed : Visibility.Visible;
                }

                if (_staleOther)
                {
                    _staleOther = false;
                    OtherPainted = PickTowerPreviewPainter.Paint(TowerOtherCanvas, _viewModel.OtherView, _viewModel.PreviewCatalog, Token);
                    TowerLyingText.Visibility = PickTowerPreviewPainter.IsLying(_viewModel.OtherView) ? Visibility.Visible : Visibility.Collapsed;
                }
            });
        }

        private Brush Token(string key) => TryFindResource(key) as Brush ?? Brushes.Gray;

        // ------------------------------------------------------------------ the matrix

        // The buttons are made again only when the tower has other fronts or levels; a change of a cell changes only its button.
        private void ShowMatrix()
        {
            var fronts = _viewModel.MatrixFronts;
            var levels = _viewModel.MatrixLevels;
            if (_cells.GetLength(0) != fronts || _cells.GetLength(1) != levels) MakeMatrix(fronts, levels);
            for (var front = 1; front <= fronts; front++)
            {
                var head = _viewModel.FrontHead(front);
                var headButton = _frontHeads[front - 1];
                if (((TextBlock)headButton.Content).Text != head)
                {
                    ((TextBlock)headButton.Content).Text = head;
                    AutomationProperties.SetName(headButton, "Elegir el frente " + head.Replace("\n", ", "));
                }

                for (var level = 0; level < levels; level++)
                {
                    var cell = _viewModel.MatrixCell(front, level);
                    if (cell == _shown[front - 1, level]) continue;
                    _shown[front - 1, level] = cell;
                    var button = _cells[front - 1, level];
                    ((TextBlock)button.Content).Text = cell.Text;
                    button.Background = FillOf(cell.Look);
                    button.BorderThickness = new Thickness(cell.IsSelected ? 2 : 1);
                    button.SetResourceReference(BorderBrushProperty, cell.IsSelected ? "ShellSelectionIncludedBrush" : "ShellBorderBrush");
                    button.FontWeight = cell.IsSelected ? FontWeights.SemiBold : FontWeights.Normal;
                    button.ToolTip = cell.Name;
                    AutomationProperties.SetName(button, cell.Name);
                    AutomationProperties.SetItemStatus(button, cell.IsSelected ? "elegida" : string.Empty);
                }
            }
        }

        private void MakeMatrix(int fronts, int levels)
        {
            TowerMatrix.Children.Clear();
            TowerMatrix.ColumnDefinitions.Clear();
            TowerMatrix.RowDefinitions.Clear();
            for (var column = 0; column <= fronts; column++) TowerMatrix.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            for (var row = 0; row <= levels; row++) TowerMatrix.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var all = Add(0, 0, "Todo", "Elegir toda la matriz", _ => _viewModel.ChooseAll());
            all.Width = 66;
            _frontHeads = new Button[fronts];
            _cells = new Button[fronts, levels];
            _shown = new PickTowerMatrixCell[fronts, levels];
            for (var level = 0; level < levels; level++)
            {
                var at = level;
                var name = PickTowerRules.LevelName(level);
                // The floor at the bottom, as in the drawing.
                Add(levels - level, 0, name, "Elegir todo el renglón " + name, extend => _viewModel.ChooseLevel(at, extend)).Width = 66;
            }

            for (var front = 1; front <= fronts; front++)
            {
                var number = front;
                _frontHeads[front - 1] = Add(0, front, front.ToString(CultureInfo.InvariantCulture), "Elegir el frente " + front.ToString(CultureInfo.InvariantCulture),
                    extend => _viewModel.ChooseFront(number, extend));
                for (var level = 0; level < levels; level++)
                {
                    var at = level;
                    _cells[front - 1, level] = Add(levels - level, front, string.Empty, string.Empty, extend => _viewModel.ChooseCell(number, at, extend));
                }
            }
        }

        private Button Add(int row, int column, string text, string name, Action<bool> choose)
        {
            var button = new Button
            {
                Style = (Style)FindResource("TowerCellButton"),
                Content = new TextBlock { Text = text, TextAlignment = TextAlignment.Center },
            };
            AutomationProperties.SetName(button, name);
            button.Click += (_, _) => _viewModel.Contained(() => choose((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control));
            Grid.SetRow(button, row);
            Grid.SetColumn(button, column);
            TowerMatrix.Children.Add(button);
            return button;
        }

        private static Brush FillOf(PickTowerCellLook look) => look switch
        {
            PickTowerCellLook.PushBack => PushBackFill,
            PickTowerCellLook.Dynamic => DynamicFill,
            PickTowerCellLook.Through => ThroughFill,
            PickTowerCellLook.Floor => FloorFill,
            PickTowerCellLook.Tunnel => TunnelFill,
            PickTowerCellLook.Off => OffFill,
            _ => Plain,
        };

        private void Legend()
        {
            foreach (var (look, text) in new[]
            {
                (PickTowerCellLook.PushBack, "PB, Push Back"), (PickTowerCellLook.Dynamic, "D, Dinámico"), (PickTowerCellLook.Through, "→, cama corrida de lado a lado"),
                (PickTowerCellLook.Floor, "P, picking a piso"), (PickTowerCellLook.Tunnel, "Túnel transversal"),
            })
            {
                var one = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 14, 2) };
                one.Children.Add(new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(2), Background = FillOf(look), Margin = new Thickness(0, 0, 5, 0) });
                var label = new TextBlock { Text = text };
                label.SetResourceReference(TextBlock.ForegroundProperty, "ShellTextSecondaryBrush");
                one.Children.Add(label);
                TowerLegend.Children.Add(one);
            }
        }

        // ------------------------------------------------------------------ the gestures

        // Enter reads the box, as leaving it does. The box of a linkable field has no binding: its control reads it.
        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || e.OriginalSource is not TextBox box || box.GetBindingExpression(TextBox.TextProperty) is not { } binding) return;
            _viewModel.Contained(binding.UpdateSource);
            box.SelectAll();
            e.Handled = true;
        }

        // What scrolls only sideways leaves the wheel to the page, as anywhere else.
        private void OnSidewaysWheel(object sender, MouseWheelEventArgs e)
        {
            if (e.Handled) return;
            e.Handled = true;
            TowerPageScroll.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent, Source = sender });
        }

        private void OnHomeClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.GoHome);

        private void OnSideAClick(object sender, RoutedEventArgs e) => _viewModel.Contained(() => _viewModel.SideMode = PickTowerSideMode.A);

        private void OnSideBClick(object sender, RoutedEventArgs e) => _viewModel.Contained(() => _viewModel.SideMode = PickTowerSideMode.B);

        private void OnSideBothClick(object sender, RoutedEventArgs e) => _viewModel.Contained(() => _viewModel.SideMode = PickTowerSideMode.Both);

        private void OnAddTunnelClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.AddTunnel);

        private void OnRemoveTunnelClick(object sender, RoutedEventArgs e) =>
            _viewModel.Contained(() => _viewModel.RemoveTunnel((sender as FrameworkElement)?.DataContext as PickTowerTunnelRow));

        private void OnAddLevelClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.AddLevel);

        private void OnRemoveLevelClick(object sender, RoutedEventArgs e) =>
            _viewModel.Contained(() => _viewModel.RemoveLevel((sender as FrameworkElement)?.DataContext as PickTowerLevelRow));

        private void OnResetDepthsClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.ResetDepths);

        // ------------------------------------------------------------------ the head

        private void OnUpdateClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.UpdateTower);

        private void OnOpenInsertClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.OpenInsertPanel);

        private void OnInsertClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.Insert);

        private void OnCloseInsertClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.CloseInsertPanel);

        private void OnDiscardClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.Discard);

        private void OnCopyClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.StopEditing);

        private void OnCloseEditorClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.RequestClose);

        private void OnCloseYesClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.ConfirmClose);

        private void OnCloseNoClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.CancelClose);

        private void OnReopenClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.Reopen);

        // ------------------------------------------------------------------ the variables

        private void OnUnlinkClick(object sender, RoutedEventArgs e) =>
            _viewModel.Contained(() => ((sender as FrameworkElement)?.DataContext as PickTowerField)?.Linked?.Unlink());

        private void OnLinkedFieldFailed(object sender, Exception error) => _viewModel.Say("El editor tuvo un fallo contenido: " + error.Message, failed: true);
    }
}
