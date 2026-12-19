using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>I-80: a monitor as Windows gives it to the process of AutoCAD, in device pixels: all of it, and what the taskbar leaves free.</summary>
    public readonly record struct RackCadMonitor(string Id, ScreenRect Bounds, ScreenRect WorkArea, bool IsPrimary);

    /// <summary>I-80: how the floating window sits in its monitor. It is read from its geometry, so it needs no mark and it survives a restart.</summary>
    public enum RackCadPaletteArrangement
    {
        /// <summary>Anywhere, with any size: the normal geometry of the user.</summary>
        Free = 0,
        Maximized,
        LeftHalf,
        RightHalf,
    }

    /// <summary>
    /// I-80 (ID78): where the RackCad window goes on one or several monitors. Pure and in device pixels: it knows nothing of AutoCAD nor of WPF.
    /// A monitor may have negative coordinates (it is to the left of the main one, or above it), any size and any orientation.
    /// </summary>
    public static class RackCadPaletteLayout
    {
        /// <summary>The size the window is born with, in device-independent units; «Restablecer» gives it back.</summary>
        public const int DefaultWidth = 600;
        public const int DefaultHeight = 600;

        /// <summary>The smallest useful window, in device-independent units: the minimum the host gives the palette.</summary>
        public const int MinimumWidth = 300;
        public const int MinimumHeight = 320;

        /// <summary>How far, in pixels, a side may be from an arrangement and still be it.</summary>
        public const int Tolerance = 4;

        // The frame of a palette around its content is 12 high and 31 wide, with its title bar: more than this is not its frame.
        private const int LargestFrame = 60;

        /// <summary>The monitors in the order of their numbers: from left to right, and from top to bottom.</summary>
        public static IReadOnlyList<RackCadMonitor> Ordered(IEnumerable<RackCadMonitor> monitors)
            => (monitors ?? Array.Empty<RackCadMonitor>())
                .Where(m => m.WorkArea.Width > 0 && m.WorkArea.Height > 0)
                .OrderBy(m => m.Bounds.Left).ThenBy(m => m.Bounds.Top).ToList();

        /// <summary>
        /// The monitor that holds most of a rectangle, and the main one when two hold the same (scaled, two monitors may overlap for AutoCAD); when
        /// it touches none, the closest one. -1 without monitors.
        /// </summary>
        public static int IndexOf(ScreenRect rect, IReadOnlyList<RackCadMonitor> monitors)
        {
            var best = -1;
            var bestOverlap = 0L;
            for (var i = 0; i < monitors.Count; i++)
            {
                var overlap = Overlap(rect, monitors[i].Bounds);
                if (overlap == 0 || overlap < bestOverlap || overlap == bestOverlap && !monitors[i].IsPrimary) continue;
                bestOverlap = overlap;
                best = i;
            }

            if (best >= 0) return best;
            var bestDistance = double.MaxValue;
            for (var i = 0; i < monitors.Count; i++)
            {
                var distance = Distance(rect, monitors[i].Bounds);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = i;
            }

            return best;
        }

        /// <summary>
        /// What the user reads: the number, and whether it is the main one or where it is from it. It has no resolution: AutoCAD is not aware of
        /// the scaling of each monitor, so Windows gives it a scaled one (a 1920 × 1080 at 125 % reads 1536 × 864).
        /// </summary>
        public static string NameOf(int index, IReadOnlyList<RackCadMonitor> monitors)
        {
            var monitor = monitors[index];
            var name = "Monitor " + (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (monitor.IsPrimary) return name + " (principal)";
            var primary = monitors.Where(m => m.IsPrimary).Select(m => (RackCadMonitor?)m).FirstOrDefault();
            if (primary is not RackCadMonitor main) return name;
            var dx = CenterX(monitor.Bounds) - CenterX(main.Bounds);
            var dy = CenterY(monitor.Bounds) - CenterY(main.Bounds);
            if (Math.Abs(dx) >= Math.Abs(dy)) return name + (dx < 0 ? " (a la izquierda)" : " (a la derecha)");
            return name + (dy < 0 ? " (arriba)" : " (abajo)");
        }

        /// <summary>The rectangle of an arrangement in a monitor: its work area or half of it, never narrower than the minimum of the palette.</summary>
        public static ScreenRect Arrange(RackCadPaletteArrangement arrangement, RackCadMonitor monitor, int minimumWidth = 0)
        {
            var area = monitor.WorkArea;
            var left = area.Width / 2;
            switch (arrangement)
            {
                case RackCadPaletteArrangement.Maximized:
                    return area;
                case RackCadPaletteArrangement.LeftHalf:
                    return new ScreenRect(area.Left, area.Top, Math.Min(Math.Max(left, minimumWidth), area.Width), area.Height);
                case RackCadPaletteArrangement.RightHalf:
                    var width = Math.Min(Math.Max(area.Width - left, minimumWidth), area.Width);
                    return new ScreenRect(area.Right - width, area.Top, width, area.Height);
                default:
                    throw new ArgumentOutOfRangeException(nameof(arrangement));
            }
        }

        /// <summary>The arrangement a rectangle has in a monitor, by its geometry.</summary>
        public static RackCadPaletteArrangement ArrangementOf(ScreenRect rect, RackCadMonitor monitor, int minimumWidth = 0)
        {
            foreach (var arrangement in new[] { RackCadPaletteArrangement.Maximized, RackCadPaletteArrangement.LeftHalf, RackCadPaletteArrangement.RightHalf })
                if (Same(rect, Arrange(arrangement, monitor, minimumWidth))) return arrangement;
            return RackCadPaletteArrangement.Free;
        }

        /// <summary>Whether two rectangles are the same for the user.</summary>
        public static bool Same(ScreenRect a, ScreenRect b) => SameCorner(a, b) && SameSize(a, b);

        internal static bool SameCorner(ScreenRect a, ScreenRect b) => Near(a.Left, b.Left) && Near(a.Top, b.Top);

        internal static bool SameSize(ScreenRect a, ScreenRect b) => Near(a.Width, b.Width) && Near(a.Height, b.Height);

        /// <summary>Whether a window took the size it was asked for; AutoCAD may leave it as small as its minimum lets, and no smaller.</summary>
        internal static bool TookSize(ScreenRect rect, ScreenRect asked, double scale)
        {
            bool Took(int size, int wanted, int minimum) => Near(size, wanted) || size > wanted && size <= (minimum + LargestFrame) * (scale > 0 ? scale : 1);
            return Took(rect.Width, asked.Width, MinimumWidth) && Took(rect.Height, asked.Height, MinimumHeight);
        }

        /// <summary>
        /// The rectangle in another monitor: the same size when it fits, cut to the work area when it does not, and the same place in proportion
        /// (a window at the right edge stays at the right edge).
        /// </summary>
        public static ScreenRect MoveTo(ScreenRect rect, RackCadMonitor from, RackCadMonitor to)
        {
            var width = Math.Min(Math.Max(1, rect.Width), to.WorkArea.Width);
            var height = Math.Min(Math.Max(1, rect.Height), to.WorkArea.Height);
            return new ScreenRect(
                to.WorkArea.Left + Share(rect.Left - from.WorkArea.Left, from.WorkArea.Width - rect.Width, to.WorkArea.Width - width),
                to.WorkArea.Top + Share(rect.Top - from.WorkArea.Top, from.WorkArea.Height - rect.Height, to.WorkArea.Height - height),
                width, height);
        }

        /// <summary>A size in the center of the work area of a monitor, cut to it.</summary>
        public static ScreenRect Center(int width, int height, RackCadMonitor monitor)
        {
            var area = monitor.WorkArea;
            var w = Math.Min(Math.Max(1, width), area.Width);
            var h = Math.Min(Math.Max(1, height), area.Height);
            return new ScreenRect(area.Left + (area.Width - w) / 2, area.Top + (area.Height - h) / 2, w, h);
        }

        /// <summary>
        /// The whole palette from what can be read of it: where its content is on the screen and its outer size. Around the content there is the
        /// same border at the top, at the bottom and on one side; the other side also has the title bar, which in a palette is vertical. Null
        /// when the two do not match (a palette rolled up by «Auto-hide» gives a false corner): nothing is decided over a false reading.
        /// </summary>
        public static ScreenRect? Outer(ScreenRect content, int width, int height, bool titleAtLeft, double scale)
        {
            var most = LargestFrame * (scale > 0 ? scale : 1);
            if (content.Width <= 0 || content.Height <= 0) return null;
            if (width < content.Width || width - content.Width > most || height < content.Height || height - content.Height > most) return null;
            var border = (height - content.Height) / 2;
            var title = width - content.Width - border;
            return new ScreenRect(content.Left - (titleAtLeft ? title : border), content.Top - border, width, height);
        }

        internal static bool Overlaps(ScreenRect a, ScreenRect b) => Overlap(a, b) > 0;

        internal static bool Contains(ScreenRect outside, ScreenRect inside)
            => inside.Left >= outside.Left - Tolerance && inside.Top >= outside.Top - Tolerance
               && inside.Right <= outside.Right + Tolerance && inside.Bottom <= outside.Bottom + Tolerance;

        private static long Overlap(ScreenRect a, ScreenRect b)
        {
            var width = OverlapOf(a.Left, a.Right, b.Left, b.Right);
            var height = OverlapOf(a.Top, a.Bottom, b.Top, b.Bottom);
            return (long)width * height;
        }

        private static int OverlapOf(int aStart, int aEnd, int bStart, int bEnd) => Math.Max(0, Math.Min(aEnd, bEnd) - Math.Max(aStart, bStart));

        private static double Distance(ScreenRect a, ScreenRect b)
        {
            double dx = Math.Max(0, Math.Max(b.Left - a.Right, a.Left - b.Right));
            double dy = Math.Max(0, Math.Max(b.Top - a.Bottom, a.Top - b.Bottom));
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private static int Share(int offset, int free, int target)
        {
            if (target <= 0 || free <= 0) return 0;
            return (int)Math.Round(Math.Min(1.0, Math.Max(0.0, offset / (double)free)) * target);
        }

        private static double CenterX(ScreenRect rect) => rect.Left + rect.Width / 2.0;

        private static double CenterY(ScreenRect rect) => rect.Top + rect.Height / 2.0;

        private static bool Near(int a, int b) => Math.Abs(a - b) <= Tolerance;
    }
}
