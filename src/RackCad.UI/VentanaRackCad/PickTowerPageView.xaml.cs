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
    /// previews (<see cref="PickTowerPreviewPainter"/>), only while the page and their tab are seen (Lote 9).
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
        private static readonly Brush OwnHeightFill = Fill(0xCF, 0xE3, 0xF5);

        private readonly PickTowerPageViewModel _viewModel;
        private Button[] _frontHeads = Array.Empty<Button>();
        private Button[,] _cells = new Button[0, 0];
        private PickTowerMatrixCell[,] _shown = new PickTowerMatrixCell[0, 0];
        private Button[] _lineHeads = Array.Empty<Button>();
        private Button[] _headerHeads = Array.Empty<Button>();
        private Button[,] _headers = new Button[0, 0];
        private PickTowerHeaderCell[,] _shownHeaders = new PickTowerHeaderCell[0, 0];
        private bool _staleHeaders = true;
        private bool _staleMatrix = true;
        private bool _staleSection = true;
        private bool _staleAdvanced = true;
        private bool _staleOther = true;

        /// <summary>The width of «Matriz» under which the inspector goes below the matrix, as in the other editors.</summary>
        internal const double InspectorBesideWidth = 700;

        /// <summary>The inspector is under the matrix.</summary>
        internal bool InspectorBelow { get; private set; }

        public PickTowerPageView(PickTowerPageViewModel viewModel)
        {
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            InitializeComponent();
            DataContext = viewModel;
            Legend();
            _viewModel.PropertyChanged += OnViewModelChanged;
            _viewModel.MatrixChanged += OnMatrixChanged;
            _viewModel.HeadersChanged += OnHeadersChanged;
            IsVisibleChanged += (_, _) => Refresh();
        }

        /// <summary>What the preview of the cut draws. What the tests read.</summary>
        internal PickTowerPainted SectionPainted { get; private set; }

        internal PickTowerPainted OtherPainted { get; private set; }

        internal PickTowerPainted AdvancedPainted { get; private set; }

        /// <summary>The button of a cell of the matrix.</summary>
        internal Button CellButton(int front, int level) => _cells[front - 1, level];

        internal Button FrontButton(int front) => _frontHeads[front - 1];

        /// <summary>The button of a header of a line in the table of heights: the line from 0, the header from the first one of side A.</summary>
        internal Button HeaderButton(int line, int row) => _headers[line, row];

        internal Button LineButton(int line) => _lineHeads[line];

        private static Brush Fill(byte r, byte g, byte b) => UiSupport.FrozenBrush(Color.FromRgb(r, g, b));

        // ------------------------------------------------------------------ what is drawn here, only while it is seen

        private void OnViewModelChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PickTowerPageViewModel.SectionView)) _staleSection = true;
            else if (e.PropertyName == nameof(PickTowerPageViewModel.AdvancedView)) _staleAdvanced = true;
            else if (e.PropertyName == nameof(PickTowerPageViewModel.OtherView)) _staleOther = true;
            else if (e.PropertyName != nameof(PickTowerPageViewModel.SelectedTab)) return;
            if (IsVisible) Refresh();
        }

        private void OnMatrixChanged()
        {
            _staleMatrix = true;
            if (IsVisible) Refresh();
        }

        private void OnHeadersChanged()
        {
            _staleHeaders = true;
            if (IsVisible) Refresh();
        }

        /// <summary>Draws what is stale in the tab that is seen: the matrix and the cut, the table of heights and the cut of «Avanzado», or the view chosen in «Rack».</summary>
        internal void Refresh(bool evenUnseen = false)
        {
            if (!IsVisible && !evenUnseen) return;
            bool Sees(int tab) => evenUnseen || _viewModel.SelectedTab == tab;
            _viewModel.Contained(() =>
            {
                if (_staleMatrix && Sees(PickTowerPageViewModel.MatrixTabIndex))
                {
                    _staleMatrix = false;
                    ShowMatrix();
                }

                if (_staleSection && Sees(PickTowerPageViewModel.MatrixTabIndex))
                {
                    _staleSection = false;
                    SectionPainted = PaintSection(_viewModel.SectionView, TowerSectionCanvas, TowerSectionPanel);
                }

                if (_staleHeaders && Sees(PickTowerPageViewModel.AdvancedTabIndex))
                {
                    _staleHeaders = false;
                    ShowHeaders();
                }

                if (_staleAdvanced && Sees(PickTowerPageViewModel.AdvancedTabIndex))
                {
                    _staleAdvanced = false;
                    AdvancedPainted = PaintSection(_viewModel.AdvancedView, TowerAdvancedCanvas, TowerAdvancedPanel);
                }

                if (_staleOther && Sees(PickTowerPageViewModel.RackTabIndex))
                {
                    _staleOther = false;
                    OtherPainted = PickTowerPreviewPainter.Paint(TowerOtherCanvas, _viewModel.OtherView, _viewModel.PreviewCatalog, Token);
                    TowerLyingText.Visibility = PickTowerPreviewPainter.IsLying(_viewModel.OtherView) ? Visibility.Visible : Visibility.Collapsed;
                }
            });
        }

        private PickTowerPainted PaintSection(PickTowerView view, Canvas canvas, Border panel)
        {
            var painted = PickTowerPreviewPainter.Paint(canvas, view, _viewModel.PreviewCatalog, Token);
            panel.Visibility = view == null ? Visibility.Collapsed : Visibility.Visible;
            return painted;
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
                if (TextOf(headButton).Text != head)
                {
                    TextOf(headButton).Text = head;
                    AutomationProperties.SetName(headButton, "Elegir el frente " + head.Replace("\n", ", "));
                }

                for (var level = 0; level < levels; level++)
                {
                    var cell = _viewModel.MatrixCell(front, level);
                    if (cell == _shown[front - 1, level]) continue;
                    _shown[front - 1, level] = cell;
                    var button = _cells[front - 1, level];
                    TextOf(button).Text = cell.Text;
                    ShowGuide((Grid)button.Content, cell.HasGuide);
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

            var all = Add(TowerMatrix, 0, 0, "Todo", "Elegir toda la matriz", _ => _viewModel.ChooseAll(), _viewModel.ChooseAll);
            all.Width = 66;
            _frontHeads = new Button[fronts];
            _cells = new Button[fronts, levels];
            _shown = new PickTowerMatrixCell[fronts, levels];
            for (var level = 0; level < levels; level++)
            {
                var at = level;
                var name = PickTowerRules.LevelName(level);
                // The floor at the bottom, as in the drawing.
                Add(TowerMatrix, levels - level, 0, name, "Elegir todo el renglón " + name, extend => _viewModel.ChooseLevel(at, extend), () => _viewModel.ChooseLevelRange(at)).Width = 66;
            }

            for (var front = 1; front <= fronts; front++)
            {
                var number = front;
                _frontHeads[front - 1] = Add(TowerMatrix, 0, front, front.ToString(CultureInfo.InvariantCulture), "Elegir el frente " + front.ToString(CultureInfo.InvariantCulture),
                    extend => _viewModel.ChooseFront(number, extend), () => _viewModel.ChooseFrontRange(number));
                for (var level = 0; level < levels; level++)
                {
                    var at = level;
                    _cells[front - 1, level] = Add(TowerMatrix, levels - level, front, string.Empty, string.Empty, extend => _viewModel.ChooseCell(number, at, extend),
                        () => _viewModel.ChooseCellRange(number, at));
                }
            }
        }

        // The table of heights of «Avanzado» (Lote 11), made again only when the tower has other lines or headers.
        private void ShowHeaders()
        {
            var (lines, rows) = (_viewModel.HeaderLines, _viewModel.HeaderRows);
            if (_headers.GetLength(0) != lines || _headers.GetLength(1) != rows) MakeHeaders(lines, rows);
            for (var row = 0; row < rows; row++) Head(_headerHeads[row], _viewModel.HeaderRowHead(row), "Elegir en todas las líneas la ");
            for (var line = 0; line < lines; line++)
            {
                Head(_lineHeads[line], _viewModel.HeaderLineHead(line), "Elegir todas las cabeceras de ");
                for (var row = 0; row < rows; row++)
                {
                    var cell = _viewModel.HeaderCell(line, row);
                    if (cell == _shownHeaders[line, row]) continue;
                    _shownHeaders[line, row] = cell;
                    var button = _headers[line, row];
                    TextOf(button).Text = cell.Text;
                    button.IsEnabled = cell.IsThere;
                    button.Background = !cell.IsThere ? OffFill : cell.IsOwn ? OwnHeightFill : Plain;
                    button.BorderThickness = new Thickness(cell.IsSelected ? 2 : 1);
                    button.SetResourceReference(BorderBrushProperty, cell.IsSelected ? "ShellSelectionIncludedBrush" : "ShellBorderBrush");
                    button.FontWeight = cell.IsSelected || cell.IsOwn ? FontWeights.SemiBold : FontWeights.Normal;
                    button.ToolTip = cell.Name;
                    AutomationProperties.SetName(button, cell.Name);
                    AutomationProperties.SetItemStatus(button, cell.IsSelected ? "elegida" : string.Empty);
                }
            }

            static void Head(Button button, string text, string what)
            {
                if (TextOf(button).Text == text) return;
                TextOf(button).Text = text;
                AutomationProperties.SetName(button, what + text.Replace("\n", ", "));
            }
        }

        private void MakeHeaders(int lines, int rows)
        {
            TowerHeights.Children.Clear();
            TowerHeights.ColumnDefinitions.Clear();
            TowerHeights.RowDefinitions.Clear();
            for (var column = 0; column <= lines; column++) TowerHeights.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            for (var row = 0; row <= rows; row++) TowerHeights.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _lineHeads = new Button[lines];
            _headerHeads = new Button[rows];
            _headers = new Button[lines, rows];
            _shownHeaders = new PickTowerHeaderCell[lines, rows];
            Wide(Add(TowerHeights, 0, 0, "Todas", "Elegir todas las cabeceras", _ => _viewModel.ChooseAllHeaders(), _viewModel.ChooseAllHeaders));
            for (var row = 0; row < rows; row++)
            {
                var number = row;
                _headerHeads[row] = Wide(Add(TowerHeights, row + 1, 0, string.Empty, string.Empty, extend => _viewModel.ChooseHeaderRow(number, extend), () => _viewModel.ChooseHeaderRowRange(number)));
            }

            for (var line = 0; line < lines; line++)
            {
                var number = line;
                _lineHeads[line] = Add(TowerHeights, 0, line + 1, string.Empty, string.Empty, extend => _viewModel.ChooseHeaderLine(number, extend), () => _viewModel.ChooseHeaderLineRange(number));
                for (var row = 0; row < rows; row++)
                {
                    var at = row;
                    _headers[line, row] = Add(TowerHeights, row + 1, line + 1, string.Empty, string.Empty, extend => _viewModel.ChooseHeader(number, at, extend),
                        () => _viewModel.ChooseHeaderRange(number, at));
                }
            }

            static Button Wide(Button button)
            {
                button.Width = 96;
                ((Grid)button.Content).Width = 90;
                return button;
            }
        }

        // A click chooses, Ctrl adds or takes away, and Mayús goes from the first cell chosen to this one, as in the other editors.
        private Button Add(Grid table, int row, int column, string text, string name, Action<bool> choose, Action chooseRange)
        {
            var content = new Grid { Width = 46 };
            content.Children.Add(new TextBlock { Text = text, TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
            var button = new Button { Style = (Style)FindResource("TowerCellButton"), Content = content };
            AutomationProperties.SetName(button, name);
            button.Click += (_, _) => _viewModel.Contained(() =>
            {
                if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift) chooseRange();
                else choose((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control);
            });
            Grid.SetRow(button, row);
            Grid.SetColumn(button, column);
            table.Children.Add(button);
            return button;
        }

        internal static TextBlock TextOf(Button button) => (TextBlock)((Grid)button.Content).Children[0];

        // The mark «G» of a cell with the guide of the entrance, in its corner, as in the Dinámico. It is made the first time.
        private static void ShowGuide(Grid content, bool has)
        {
            if (content.Children.Count == 1)
            {
                if (!has) return;
                var text = new TextBlock { Text = "G", FontSize = 9, FontWeight = FontWeights.Bold };
                text.SetResourceReference(TextBlock.ForegroundProperty, "ShellStatusSuccessBrush");
                var badge = new Border
                {
                    Child = text, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -3, -3, 0),
                    Padding = new Thickness(2, 0, 2, 0), CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1), ToolTip = "Guía de entrada",
                };
                badge.SetResourceReference(Border.BorderBrushProperty, "ShellStatusSuccessBrush");
                badge.SetResourceReference(Border.BackgroundProperty, "ShellSurfaceBrush");
                content.Children.Add(badge);
            }

            content.Children[1].Visibility = has ? Visibility.Visible : Visibility.Collapsed;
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
                (PickTowerCellLook.PushBack, "PB, Push Back"), (PickTowerCellLook.Dynamic, "D, Dinámico"), (PickTowerCellLook.Through, "→, Dinámico de lado a lado"),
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
            var outer = VisualTreeHelper.GetParent((DependencyObject)sender);
            while (outer != null && outer is not ScrollViewer) outer = VisualTreeHelper.GetParent(outer);
            if (outer is not ScrollViewer page) return;
            e.Handled = true;
            page.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent, Source = sender });
        }

        // T6 pb, as in the other editors: beside the matrix while there is room, under it in a narrow window.
        private void OnMatrixTabSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (e.WidthChanged) PlaceInspector(e.NewSize.Width < InspectorBesideWidth);
        }

        private void PlaceInspector(bool below)
        {
            if (InspectorBelow == below) return;
            InspectorBelow = below;
            Grid.SetRow(InspectorPanel, below ? 1 : 0);
            Grid.SetColumn(InspectorPanel, below ? 0 : 1);
            Grid.SetColumnSpan(InspectorPanel, below ? 2 : 1);
            InspectorPanel.Width = below ? double.NaN : 420;
            InspectorPanel.Margin = below ? new Thickness(0, 10, 0, 0) : new Thickness(10, 0, 0, 0);
            InspectorRow.Height = below ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        }

        private void OnGuidePickClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.PickGuide);

        private void OnGuideEverywhereClick(object sender, RoutedEventArgs e) => _viewModel.Contained(() => _viewModel.GuideEverywhere());

        private void OnGuideNowhereClick(object sender, RoutedEventArgs e) => _viewModel.Contained(() => _viewModel.GuideNowhere());

        private void OnHomeClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.GoHome);

        private void OnSideAClick(object sender, RoutedEventArgs e) => _viewModel.Contained(() => _viewModel.SideMode = PickTowerSideMode.A);

        private void OnSideBClick(object sender, RoutedEventArgs e) => _viewModel.Contained(() => _viewModel.SideMode = PickTowerSideMode.B);

        private void OnSideBothClick(object sender, RoutedEventArgs e) => _viewModel.Contained(() => _viewModel.SideMode = PickTowerSideMode.Both);

        private void OnAddTunnelClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.AddTunnel);

        private void OnReadSteelTemplatesClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.ReadSteelTemplates); // Lote 16

        private void OnRemoveTunnelClick(object sender, RoutedEventArgs e) =>
            _viewModel.Contained(() => _viewModel.RemoveTunnel((sender as FrameworkElement)?.DataContext as PickTowerTunnelRow));

        private void OnAddLevelClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.AddLevel);

        private void OnRemoveLevelClick(object sender, RoutedEventArgs e) =>
            _viewModel.Contained(() => _viewModel.RemoveLevel((sender as FrameworkElement)?.DataContext as PickTowerLevelRow));

        private void OnAllHeadersClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.ChooseAllHeaders);

        private void OnAisleHeadersClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.ChooseAisleHeaders);

        private void OnResetHeightsClick(object sender, RoutedEventArgs e) => _viewModel.Contained(_viewModel.ResetHeights);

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
