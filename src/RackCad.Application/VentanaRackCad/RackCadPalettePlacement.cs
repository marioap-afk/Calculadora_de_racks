using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>T6 rl: a rectangle of the screen in device pixels (the units of the work areas of the monitors), left, top, width and height.</summary>
    public readonly record struct ScreenRect(int Left, int Top, int Width, int Height)
    {
        public int Right => Left + Width;

        public int Bottom => Top + Height;
    }

    /// <summary>
    /// T6 rl (A-14 §3, «la ventana recuerda», approved by the Owner on 2026-11-23; guards re-pointed by the Owner on 2026-11-27): AutoCAD
    /// puts the RackCad palette back where the user left it, also on a monitor that is no longer there or with a size larger than the work
    /// area of now. Smoke-1 stopped at SM-03 on a floating palette off the screen. When the palette is shown floating, this rule says where
    /// it must go so the user can reach it: everything in device pixels, so monitors with different scaling compare in the same units.
    ///
    /// I-80 (H175): the rule took the top of the palette for its title bar, and the title bar of a palette is vertical, on its left or on its
    /// right. So an almost lost palette stayed where it was (a corner of 120 × 32 was enough) and one seen whole across two monitors was moved.
    /// </summary>
    public static class RackCadPalettePlacement
    {
        /// <summary>The strip on one side of the palette that holds its title bar, in device-independent units, with its border.</summary>
        public const int TitleBar = 25;

        /// <summary>The border around a palette; the one of the title bar may be off the screen and the user still drags the palette by the rest.</summary>
        public const int Border = 6;

        /// <summary>How much of the title bar must be seen, in length, to drag the palette by it.</summary>
        public const int MinimumTitle = 120;

        /// <summary>The distance to the corner of the work area when the palette is brought back (as the first placement, 80 from the corner).</summary>
        public const int Margin = 80;

        /// <summary>
        /// The floating rectangle the palette must take, or null when it stays as it is. It stays when its title bar can be reached
        /// (<see cref="MinimumTitle"/> of its length) and a usable piece of it is seen (the minimum size of the window, or its own when it is
        /// smaller), both over all the monitors together; a palette shared by several monitors may be larger than each of them. One on a single
        /// monitor and larger than its work area is cut to it and moved inside it; any other goes to the primary one, <see cref="Margin"/> from
        /// its corner (or closer, so it fits), with its size cut to it.
        /// </summary>
        public static ScreenRect? KeepOnScreen(ScreenRect palette, bool titleAtLeft, double scale, IReadOnlyList<RackCadMonitor> monitors)
        {
            var there = RackCadPaletteLayout.Ordered(monitors);
            if (there.Count == 0) return null; // nothing to compare with: the palette stays where AutoCAD put it

            var width = Math.Max(1, palette.Width);
            var height = Math.Max(1, palette.Height);
            palette = new ScreenRect(palette.Left, palette.Top, width, height);
            var gaps = GapsOf(there);
            var seen = there.Select(m => m.WorkArea).Concat(gaps).ToList();

            var usable = Sees(seen, palette, Math.Min(width, Scaled(RackCadPaletteLayout.MinimumWidth, scale)), Math.Min(height, Scaled(RackCadPaletteLayout.MinimumHeight, scale)));
            var touched = there.Where(m => RackCadPaletteLayout.Overlaps(palette, m.Bounds)).ToList();
            var only = touched.Count == 1 && !gaps.Any(g => RackCadPaletteLayout.Overlaps(palette, g)) ? touched[0].WorkArea : (ScreenRect?)null;
            var tooLarge = only is ScreenRect one
                && (width > one.Width + RackCadPaletteLayout.Tolerance || height > one.Height + RackCadPaletteLayout.Tolerance);
            if (usable && !tooLarge && TitleIsReachable(seen, palette, titleAtLeft, scale)) return null;

            var host = usable && tooLarge ? only : null;
            var target = host ?? there.Where(m => m.IsPrimary).Concat(there).First().WorkArea;
            var w = Math.Min(width, target.Width);
            var h = Math.Min(height, target.Height);
            var left = host != null ? palette.Left : target.Left + Margin;
            var top = host != null ? palette.Top : target.Top + Margin;
            return new ScreenRect(Clamp(left, target.Left, target.Right - w), Clamp(top, target.Top, target.Bottom - h), w, h);
        }

        // The title bar is a vertical strip on one side: all its width, but for the border, and enough of its length must be seen.
        private static bool TitleIsReachable(IReadOnlyList<ScreenRect> seen, ScreenRect palette, bool titleAtLeft, double scale)
        {
            var width = Math.Min(palette.Width, Scaled(TitleBar, scale));
            var strip = new ScreenRect(titleAtLeft ? palette.Left : palette.Right - width, palette.Top, width, palette.Height);
            return Sees(seen, strip, Math.Max(1, width - Scaled(Border, scale)), Math.Min(palette.Height, Scaled(MinimumTitle, scale)));
        }

        // The holes between two monitors that are side by side or one over the other. Windows lets no monitor be apart from the rest, so a hole is
        // not real: AutoCAD knows one scaling only, and Windows gives it the size of a monitor with another scaling changed, and its corner not.
        private static List<ScreenRect> GapsOf(IReadOnlyList<RackCadMonitor> monitors)
        {
            var gaps = new List<ScreenRect>();
            foreach (var a in monitors)
                foreach (var b in monitors)
                {
                    var side = Between(a.Bounds.Right, b.Bounds.Left, Math.Max(a.WorkArea.Top, b.WorkArea.Top), Math.Min(a.WorkArea.Bottom, b.WorkArea.Bottom));
                    if (side is ScreenRect beside) gaps.Add(beside);
                    var over = Between(a.Bounds.Bottom, b.Bounds.Top, Math.Max(a.WorkArea.Left, b.WorkArea.Left), Math.Min(a.WorkArea.Right, b.WorkArea.Right));
                    if (over is ScreenRect o) gaps.Add(new ScreenRect(o.Top, o.Left, o.Height, o.Width));
                }

            gaps.RemoveAll(g => monitors.Any(m => RackCadPaletteLayout.Overlaps(g, m.Bounds)));
            return gaps;
        }

        private static ScreenRect? Between(int from, int to, int start, int end)
            => to > from && end > start ? new ScreenRect(from, start, to - from, end - start) : null;

        /// <summary>Whether a piece of a rectangle of at least this size is seen, in one or over several of the regions of the screen together.</summary>
        internal static bool Sees(IEnumerable<ScreenRect> regions, ScreenRect within, int width, int height)
        {
            var parts = regions
                .Select(r => (Left: Math.Max(r.Left, within.Left), Top: Math.Max(r.Top, within.Top), Right: Math.Min(r.Right, within.Right), Bottom: Math.Min(r.Bottom, within.Bottom)))
                .Where(r => r.Right > r.Left && r.Bottom > r.Top).ToList();
            var xs = parts.SelectMany(r => new[] { r.Left, r.Right }).Distinct().OrderBy(x => x).ToList();
            var ys = parts.SelectMany(r => new[] { r.Top, r.Bottom }).Distinct().OrderBy(y => y).ToList();
            bool Cell(int x, int y) => parts.Any(r => r.Left <= xs[x] && r.Right >= xs[x + 1] && r.Top <= ys[y] && r.Bottom >= ys[y + 1]);

            for (var left = 0; left < xs.Count; left++)
                for (var right = left + 1; right < xs.Count; right++)
                {
                    if (xs[right] - xs[left] < width) continue;
                    var length = 0;
                    for (var y = 0; y + 1 < ys.Count; y++)
                    {
                        length = Enumerable.Range(left, right - left).All(x => Cell(x, y)) ? length + ys[y + 1] - ys[y] : 0;
                        if (length >= height) return true;
                    }
                }

            return false;
        }

        private static int Scaled(int units, double scale) => (int)Math.Round(units * (scale > 0 ? scale : 1));

        private static int Clamp(int value, int min, int max) => max < min ? min : Math.Min(Math.Max(value, min), max);
    }
}
