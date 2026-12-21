using System;
using System.Collections.Generic;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>I-80: the same window in the units of AutoCAD, the ones its palette takes, and in the pixels of the screen, the ones the user sees.</summary>
    public readonly record struct RackCadSeenWindow(ScreenRect InAutoCad, ScreenRect OnScreen)
    {
        /// <summary>Pixels of the screen of one unit of AutoCAD.</summary>
        public double Factor => InAutoCad.Width + InAutoCad.Height > 0 && OnScreen.Width + OnScreen.Height > 0
            ? (OnScreen.Width + OnScreen.Height) / (double)(InAutoCad.Width + InAutoCad.Height)
            : 1;
    }

    /// <summary>
    /// I-80 (A-3): what to ask AutoCAD for, so its palette ends in a rectangle of the screen. AutoCAD 2025 knows one scaling only. When the
    /// monitors have different ones, Windows gives it the others changed (one of 1920 × 1080 at 125 % reads 1536 × 864) and stretches its
    /// windows; and it stretches the palette by the monitor where AutoCAD is, not by the one where the palette is (measured). So the size AutoCAD
    /// reads for a monitor is not the one that fills it: what Windows does with the palette now is measured, and undone.
    /// </summary>
    public static class RackCadPaletteUnits
    {
        private const int Attempts = 3;

        /// <summary>
        /// Puts the palette in a rectangle of the screen. It looks at the result and corrects it, for Windows may stretch the palette in another way
        /// once it is there. What AutoCAD does not do (less than its minimum size) is not asked twice.
        /// </summary>
        public static void Place(ScreenRect target, IReadOnlyList<RackCadMonitor> monitors, Func<RackCadSeenWindow> read, Action<ScreenRect> write)
        {
            ScreenRect? last = null;
            for (var i = 0; i < Attempts; i++)
            {
                var asked = InAutoCad(target, read(), monitors);
                if (asked == last) return;
                write(asked);
                last = asked;
                if (IsThere(read().OnScreen, target)) return;
            }
        }

        /// <summary>A rectangle of the screen in the units of AutoCAD, by what Windows does with the palette now.</summary>
        internal static ScreenRect InAutoCad(ScreenRect target, RackCadSeenWindow now, IReadOnlyList<RackCadMonitor> monitors)
        {
            var factor = now.Factor;
            int Units(int pixels) => (int)Math.Round(pixels / factor);
            var rect = new ScreenRect(
                now.InAutoCad.Left + Units(target.Left - now.OnScreen.Left), now.InAutoCad.Top + Units(target.Top - now.OnScreen.Top),
                Units(target.Width), Units(target.Height));

            foreach (var monitor in monitors)
                if (monitor.InAutoCad.Width > 0 && Math.Abs(monitor.Bounds.Width / (double)monitor.InAutoCad.Width - factor) >= 0.01) rect = NotOver(monitor.InAutoCad, rect);
            return rect;
        }

        // A palette over a whole monitor of another scaling is stretched by that one, and what would fill it comes out larger (1920 × 1020 came out
        // 2400 × 1275). One unit less at the edge they share, and it is not (measured at the left).
        private static ScreenRect NotOver(ScreenRect monitor, ScreenRect rect)
        {
            int left = monitor.Left - rect.Left, top = monitor.Top - rect.Top, right = rect.Right - monitor.Right, bottom = rect.Bottom - monitor.Bottom;
            var least = Math.Min(Math.Min(left, right), Math.Min(top, bottom));
            if (least < 0 || least >= RackCadPaletteLayout.Tolerance) return rect; // not over it, or shared with others: its size is not for one monitor
            var less = least + 1;
            if (left == least) return rect with { Left = rect.Left + less, Width = rect.Width - less };
            if (top == least) return rect with { Top = rect.Top + less, Height = rect.Height - less };
            return right == least ? rect with { Width = rect.Width - less } : rect with { Height = rect.Height - less };
        }

        private static bool IsThere(ScreenRect rect, ScreenRect target)
            => Math.Abs(rect.Left - target.Left) <= 1 && Math.Abs(rect.Top - target.Top) <= 1
               && Math.Abs(rect.Width - target.Width) <= 1 && Math.Abs(rect.Height - target.Height) <= 1;
    }
}
