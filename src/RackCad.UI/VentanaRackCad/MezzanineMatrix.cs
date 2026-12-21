using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>The colours of the page «Mezzanine»: the ones of the types of front, by their number, and the ones of the rest of the matrix.</summary>
    internal static class MezzaninePalette
    {
        private static readonly (Brush Fill, Brush Ink)[] Types =
        {
            Pair(0x85B7EB, 0x042C53), Pair(0xFAC775, 0x412402), Pair(0xEDF1F5, 0x2C3742), Pair(0xB3BCC6, 0x1F2933), Pair(0xA6D8B8, 0x12402A), Pair(0xE7B6D6, 0x4B1538),
            Pair(0xC9BEF2, 0x2A1F66), Pair(0xF2B8A2, 0x5A230F),
        };

        internal static readonly (Brush Fill, Brush Ink) Post = Pair(0xE3E9F0, 0x1F2933);
        internal static readonly (Brush Fill, Brush Ink) Aisle = Pair(0xE6F0FA, 0x1E4E80);
        internal static readonly (Brush Fill, Brush Ink) Empty = Pair(0xFFFFFF, 0x607080);
        internal static readonly (Brush Fill, Brush Ink) Head = Pair(0xF6F8FA, 0x415161);

        internal static (Brush Fill, Brush Ink) OfType(int color) => Types[((color % Types.Length) + Types.Length) % Types.Length];

        internal static Brush Of(int rgb) => UiSupport.FrozenBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));

        private static (Brush, Brush) Pair(int fill, int ink) => (Of(fill), Of(ink));
    }

    /// <summary>The number of a colour as its brush, for the list of types of front.</summary>
    public sealed class MezzanineSwatchConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is int color ? MezzaninePalette.OfType(color).Fill : null;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>
    /// I-78 (Lote 5): the matrix of the page «Mezzanine», drawn as one element: a real mezzanine has thousands of cells and a button for each would make every
    /// click slow. It shows what <see cref="MezzaninePageViewModel.MatrixCell"/> says and hands it the gestures: click, Shift, Ctrl, the heads and the arrows.
    /// </summary>
    public sealed class MezzanineMatrix : FrameworkElement
    {
        internal const double HeadWidth = 96;
        internal const double HeadHeight = 24;
        internal const double LineHeight = 32;
        internal const double AisleHeight = 22;
        internal const double LeastCell = 26;
        internal const double MostCell = 92;
        private const double Space = 2;

        private static readonly Typeface Face = new Typeface("Segoe UI");
        private static readonly Typeface Strong = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        private static readonly Pen Border = Frozen(new Pen(MezzaninePalette.Of(0xC9D2DD), 1));
        private static readonly Pen Dashed = Frozen(new Pen(MezzaninePalette.Of(0xC9D2DD), 1) { DashStyle = new DashStyle(new double[] { 3, 2 }, 0) });
        private static readonly Pen Chosen = Frozen(new Pen(MezzaninePalette.Of(0x1E4E80), 2.5));
        private static readonly Pen Focused = Frozen(new Pen(MezzaninePalette.Of(0x2B6CB0), 1) { DashStyle = new DashStyle(new double[] { 1, 2 }, 0) });

        private readonly Dictionary<(string, bool, Brush, int), FormattedText> _texts = new Dictionary<(string, bool, Brush, int), FormattedText>();
        private readonly ToolTip _tip = new ToolTip();
        private MezzaninePageViewModel _page;
        private double _room = 600;

        public MezzanineMatrix()
        {
            Focusable = true;
            FocusVisualStyle = null;
            Cursor = Cursors.Hand;
            SnapsToDevicePixels = true;
            ToolTip = _tip;
            IsKeyboardFocusedChanged += (_, _) => InvalidateVisual();
        }

        internal void Show(MezzaninePageViewModel page)
        {
            _page = page;
            InvalidateMeasure();
            InvalidateVisual();
        }

        /// <summary>The width there is for it: its cells fill it, up to a limit, and never get narrower than what can be read.</summary>
        internal void Fit(double room)
        {
            if (Math.Abs(room - _room) < 0.5) return;
            _room = room;
            InvalidateMeasure();
            InvalidateVisual();
        }

        internal double CellWidth => _page == null ? LeastCell : Math.Max(LeastCell, Math.Min(MostCell, Math.Floor((_room - HeadWidth) / _page.MatrixColumns)));

        private static double RowHeight(int row) => row % 2 == 0 ? AisleHeight : LineHeight;

        private static double RowTop(int row) => HeadHeight + (row + 1) / 2 * AisleHeight + row / 2 * LineHeight;

        protected override Size MeasureOverride(Size availableSize) =>
            _page == null ? default : new Size(HeadWidth + CellWidth * _page.MatrixColumns, RowTop(_page.MatrixRows));

        /// <summary>The row and the column at a point: -1 is the head of each; null outside.</summary>
        internal (int Row, int Cell)? At(Point point)
        {
            if (_page == null || point.X < 0 || point.Y < 0) return null;
            var cell = point.X < HeadWidth ? -1 : (int)((point.X - HeadWidth) / CellWidth);
            var row = -1;
            while (row + 1 < _page.MatrixRows && point.Y >= RowTop(row + 1)) row++;
            return cell >= _page.MatrixColumns || point.Y >= RowTop(_page.MatrixRows) ? ((int, int)?)null : (row, cell);
        }

        /// <summary>The middle of a cell, or of a head with -1.</summary>
        internal Point Middle(int row, int cell) => new Point(cell < 0 ? HeadWidth / 2 : HeadWidth + CellWidth * (cell + 0.5), row < 0 ? HeadHeight / 2 : RowTop(row) + RowHeight(row) / 2);

        protected override void OnRender(DrawingContext drawing)
        {
            if (_page == null) return;
            var width = CellWidth;
            drawing.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize)); // the spaces between cells are of the matrix too
            Cell(drawing, new Rect(0, 0, HeadWidth, HeadHeight), "Todo", MezzaninePalette.Head, 12, Border, isStrong: false, isLeft: true);
            for (var cell = 0; cell < _page.MatrixColumns; cell++)
                Cell(drawing, new Rect(HeadWidth + cell * width, 0, width, HeadHeight), (cell + 1).ToString(CultureInfo.InvariantCulture), MezzaninePalette.Head, 12, Border, isStrong: false);

            var selected = new List<Rect>();
            for (var row = 0; row < _page.MatrixRows; row++)
            {
                var (top, height, isLine) = (RowTop(row), RowHeight(row), row % 2 == 1);
                Cell(drawing, new Rect(0, top, HeadWidth, height), _page.MatrixHead(row), isLine ? MezzaninePalette.Head : MezzaninePalette.Empty, isLine ? 12.5 : 11.5, isLine ? Border : null, isLine, isLeft: true);
                for (var at = 0; at < _page.MatrixColumns; at++)
                {
                    var cell = _page.MatrixCell(row, at);
                    var box = new Rect(HeadWidth + at * width, top, width, height);
                    var look = cell.Look switch
                    {
                        MezzanineCellLook.Front => MezzaninePalette.OfType(cell.Color),
                        MezzanineCellLook.Post => MezzaninePalette.Post,
                        MezzanineCellLook.Aisle => MezzaninePalette.Aisle,
                        _ => MezzaninePalette.Empty,
                    };
                    Cell(drawing, box, cell.Look == MezzanineCellLook.Post && width < 40 ? "•" : cell.Text, look, isLine ? 12.5 : 11.5, cell.Look == MezzanineCellLook.Empty ? Dashed : Border, isLine);
                    if (cell.IsSelected) selected.Add(Inside(box));
                }
            }

            foreach (var box in selected) drawing.DrawRoundedRectangle(null, Chosen, box, 3, 3);
            if (IsKeyboardFocused) drawing.DrawRectangle(null, Focused, new Rect(0.5, 0.5, Math.Max(0, RenderSize.Width - 1), Math.Max(0, RenderSize.Height - 1)));
        }

        private static Rect Inside(Rect box) => new Rect(box.X + Space / 2 + 0.5, box.Y + Space / 2 + 0.5, box.Width - Space - 1, box.Height - Space - 1);

        private void Cell(DrawingContext drawing, Rect box, string text, (Brush Fill, Brush Ink) look, double size, Pen border, bool isStrong, bool isLeft = false)
        {
            var inside = Inside(box);
            if (border != null) drawing.DrawRoundedRectangle(look.Fill, border, inside, 3, 3);
            if (text.Length == 0) return;
            var key = (text, isStrong, look.Ink, (int)(size * 10));
            if (!_texts.TryGetValue(key, out var formatted))
            {
                if (_texts.Count > 2000) _texts.Clear();
                _texts[key] = formatted = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, isStrong ? Strong : Face, size, look.Ink, VisualTreeHelper.GetDpi(this).PixelsPerDip)
                    { MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis };
            }

            // The same text may be in a head and in a cell: its limit is the one of where it goes.
            formatted.MaxTextWidth = Math.Max(1, inside.Width - (isLeft ? 8 : 1));
            formatted.TextAlignment = isLeft ? TextAlignment.Left : TextAlignment.Center;
            drawing.DrawText(formatted, new Point(inside.X + (isLeft ? 6 : 0.5), inside.Y + (inside.Height - formatted.Height) / 2));
        }

        private static Pen Frozen(Pen pen)
        {
            pen.Freeze();
            return pen;
        }

        // ------------------------------------------------------------------ the gestures

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            Keyboard.Focus(this); // it also takes the focus from a box, which is read then
            e.Handled = true;
            if (At(e.GetPosition(this)) is (int row, int cell)) Press(row, cell, Keyboard.Modifiers);
        }

        /// <summary>A click on a cell or on a head.</summary>
        internal void Press(int row, int cell, ModifierKeys modifiers) => _page?.Contained(() =>
        {
            if (row < 0 && cell < 0) _page.PickAll();
            else if (row < 0) _page.PickColumn(cell);
            else if (cell < 0) _page.PickRow(row);
            else _page.Pick(row, cell, modifiers.HasFlag(ModifierKeys.Shift), modifiers.HasFlag(ModifierKeys.Control));
        });

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var text = _page != null && At(e.GetPosition(this)) is (int row, int cell) && row >= 0 && cell >= 0 && row < _page.MatrixRows ? _page.MatrixCell(row, cell).Name : null;
            if (Equals(_tip.Content, text)) return;
            _tip.Content = text;
            ToolTipService.SetIsEnabled(this, text != null);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (_page == null || e.Handled) return;
            var (rows, cells) = e.Key switch { Key.Left => (0, -1), Key.Right => (0, 1), Key.Up => (-1, 0), Key.Down => (1, 0), _ => (0, 0) };
            var isAll = e.Key == Key.A && Keyboard.Modifiers == ModifierKeys.Control;
            if (rows == 0 && cells == 0 && !isAll) return;
            e.Handled = true;
            var extend = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
            _page.Contained(() =>
            {
                if (isAll) _page.PickAll();
                else _page.Step(rows, cells, extend);
            });
            if (!isAll && _page.Selection.LastOrDefault() is var last)
                BringIntoView(new Rect(Middle(_page.AreAislesSelected ? 2 * last.At : 2 * last.At + 1, last.Cell), new Size(1, 1)));
        }

        protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

        /// <summary>For a screen reader the matrix is one control whose value is what is selected.</summary>
        private sealed class Peer : FrameworkElementAutomationPeer, IValueProvider
        {
            private readonly MezzanineMatrix _matrix;

            internal Peer(MezzanineMatrix matrix) : base(matrix) => _matrix = matrix;

            protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.DataGrid;

            protected override string GetClassNameCore() => nameof(MezzanineMatrix);

            public override object GetPattern(PatternInterface pattern) => pattern == PatternInterface.Value ? this : base.GetPattern(pattern);

            public bool IsReadOnly => true;

            public string Value => _matrix._page?.SelectionText ?? string.Empty;

            public void SetValue(string value) => throw new NotSupportedException();
        }
    }

    /// <summary>The type of front shown in «Frentes y niveles», seen from the front: its posts, its levels and its floors at their heights.</summary>
    public sealed class MezzanineElevation : FrameworkElement
    {
        private static readonly Typeface Face = new Typeface("Segoe UI");
        private static readonly Brush Ink = MezzaninePalette.Of(0xD5DFEA);
        private static readonly Brush Soft = MezzaninePalette.Of(0xA9B9C9);
        private static readonly Brush Post = MezzaninePalette.Of(0xE8EEF5);
        private static readonly Brush Floor = MezzaninePalette.Of(0x7FA3C7);
        private static readonly Brush Wrong = MezzaninePalette.Of(0xFF7B7B);
        private MezzaninePageViewModel _page;

        internal void Show(MezzaninePageViewModel page)
        {
            _page = page;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawing)
        {
            if (_page == null || RenderSize.Width < 60 || RenderSize.Height < 60) return;
            var stack = _page.Stack;
            var type = _page.ShownType;
            var (left, right, bottom, top) = (46.0, RenderSize.Width - 12, RenderSize.Height - 14, 16.0);
            var scale = (bottom - top) / Math.Max(1, stack.Max(row => row.Y) + 12);
            double Y(double height) => bottom - height * scale;
            void Text(string text, double x, double y, Brush brush, bool isRight)
            {
                var formatted = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, 10.5, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
                drawing.DrawText(formatted, new Point(isRight ? x - formatted.Width : x, y - formatted.Height / 2));
            }

            drawing.DrawRectangle(Soft, null, new Rect(left - 8, bottom, right - left + 16, 1.5));
            foreach (var row in stack)
            {
                var y = Y(row.Y);
                if (row.IsFloor)
                {
                    drawing.DrawRectangle(Floor, null, new Rect(left, y - 4, right - left, 5));
                    Text("Piso " + (row.Section + 1).ToString(CultureInfo.InvariantCulture), left - 6, y - 2, Ink, isRight: true);
                }
                else drawing.DrawRectangle(row.Fits ? MezzaninePalette.OfType(type.Color).Fill : Wrong, null, new Rect(left, y - 2, right - left, 2.5));
            }

            foreach (var x in new[] { left, right - 3 }) drawing.DrawRectangle(Post, null, new Rect(x, top - 4, 3, bottom - top + 4));
        }
    }
}
