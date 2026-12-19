using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>I-80: what the menu «Posición y tamaño» can ask for.</summary>
    public enum RackCadPlacementAction
    {
        MoveToMonitor,
        NextMonitor,
        Maximize,
        Restore,
        LeftHalf,
        RightHalf,
        Center,
        DockLeft,
        DockRight,
        Undock,
        Reset,
    }

    /// <summary>I-80: what can be read of the palette now, in device pixels.</summary>
    public sealed record RackCadPaletteReading
    {
        /// <summary>The whole palette when it floats; its content when it is docked.</summary>
        public ScreenRect Rect { get; init; }

        /// <summary>It is part of the frame of AutoCAD: docked, or anchored (what AutoCAD does to a docked palette with «Auto-hide»).</summary>
        public bool IsDocked { get; init; }

        /// <summary>The title bar of the palette is on its left (else on its right).</summary>
        public bool TitleAtLeft { get; init; }

        public IReadOnlyList<RackCadMonitor> Monitors { get; init; } = Array.Empty<RackCadMonitor>();

        /// <summary>Device pixels of one device-independent unit.</summary>
        public double Scale { get; init; } = 1;

        /// <summary>The value of LOCKUI. AutoCAD does not stop a program that moves a locked window, so RackCad respects it itself.</summary>
        public int LockUi { get; init; }

        public bool CanDockLeft { get; init; } = true;

        public bool CanDockRight { get; init; } = true;
    }

    /// <summary>
    /// I-80: the palette, for the placement. The host implements it over the PaletteSet of AutoCAD, and the tests over a double that does what the
    /// real one was measured to do.
    /// </summary>
    public interface IRackCadPaletteSurface
    {
        RackCadPaletteReading Read();

        /// <summary>Takes the palette out of the frame of AutoCAD, open. Its size is the one it floated with; its position is AutoCAD's choice.</summary>
        void Float();

        /// <summary>Puts a floating palette in a rectangle.</summary>
        void Place(ScreenRect rect);

        /// <summary>Docks the palette to one side of AutoCAD.</summary>
        void Dock(bool left);
    }

    /// <summary>I-80: one entry of the menu: what it does, how it reads and, when it cannot be used now, why.</summary>
    public sealed record RackCadPlacementOption(RackCadPlacementAction Action, string Label, string MonitorId, bool IsCurrent, string BlockedReason)
    {
        public bool IsEnabled => BlockedReason.Length == 0;
    }

    /// <summary>I-80: the menu as it is now: where the window is, what stops more than one entry (empty when nothing does), and the entries.</summary>
    public sealed record RackCadPlacementState(string Where, string Notice, IReadOnlyList<RackCadPlacementOption> Options);

    /// <summary>I-80: what an action did. The message says why it did nothing, or what AutoCAD did instead; empty when it did what was asked.</summary>
    public sealed record RackCadPlacementResult(bool Done, string Message);

    /// <summary>
    /// I-80 (ID78): the menu «Posición y tamaño» without AutoCAD nor WPF. It reads the palette every time (never by events nor by time), says which
    /// actions can be used and why the others cannot, and turns an action into the gestures of the palette.
    ///
    /// It remembers one thing, in memory and for the process: the normal geometry, the floating one the window had before maximizing, taking half
    /// a monitor or docking. A window that is already maximized or on a half is never remembered as normal, so repeating an action loses nothing.
    /// Going back to normal spends the memory: what the user does by hand afterwards is what counts next.
    /// </summary>
    public sealed class RackCadPlacementController
    {
        /// <summary>The bits of LOCKUI for the windows: the docked ones and the floating ones.</summary>
        public const int LockDockedWindows = 2;
        public const int LockFloatingWindows = 8;

        internal const string OneMonitorText = "Solo hay un monitor.";
        internal const string MonitorGoneText = "Ese monitor ya no está conectado.";
        internal const string LockedText = "AutoCAD tiene bloqueadas las ventanas (LOCKUI). Desbloquéalas en AutoCAD para usar esta acción.";
        internal const string AlreadyThereText = "La ventana ya está en ese monitor.";
        internal const string NoNormalText = "No hay un tamaño anterior en esta sesión de AutoCAD. Usa «Centrar» o «Restablecer».";
        internal const string AlreadyNormalText = "La ventana ya tiene su tamaño normal.";
        internal const string NotDockedText = "La ventana no está acoplada.";
        internal const string DockingOffText = "Esta ventana tiene apagado «Allow Docking» en AutoCAD.";
        internal const string NoReadingText = "AutoCAD no dio la posición de la ventana.";
        internal const string ElsewhereText = "AutoCAD no dejó la ventana como se pidió.";
        internal const string NotDockedNowText = "AutoCAD no acopló la ventana.";

        private readonly IRackCadPaletteSurface _surface;
        private ScreenRect? _normal;

        // The last maximized or half window, as AutoCAD left it: it is still so when its monitor changes a little (the taskbar, for example).
        private (RackCadPaletteArrangement Arrangement, ScreenRect Rect)? _arranged;

        public RackCadPlacementController(IRackCadPaletteSurface surface) => _surface = surface ?? throw new ArgumentNullException(nameof(surface));

        /// <summary>The menu as it is now.</summary>
        public RackCadPlacementState Describe()
        {
            var now = ReadNow();
            if (now == null) return new RackCadPlacementState(string.Empty, NoReadingText, Array.Empty<RackCadPlacementOption>());

            var options = now.Monitors
                .Select((m, i) => Option(now, RackCadPlacementAction.MoveToMonitor, RackCadPaletteLayout.NameOf(i, now.Monitors), m.Id, i == now.Index))
                .ToList();
            options.Add(Option(now, RackCadPlacementAction.NextMonitor, "Mover al siguiente monitor"));
            options.Add(Option(now, RackCadPlacementAction.Maximize, "Maximizar"));
            options.Add(Option(now, RackCadPlacementAction.Restore, "Restaurar tamaño anterior"));
            options.Add(Option(now, RackCadPlacementAction.LeftHalf, "Mitad izquierda"));
            options.Add(Option(now, RackCadPlacementAction.RightHalf, "Mitad derecha"));
            options.Add(Option(now, RackCadPlacementAction.Center, "Centrar en pantalla"));
            options.Add(Option(now, RackCadPlacementAction.DockLeft, "Acoplar a la izquierda"));
            options.Add(Option(now, RackCadPlacementAction.DockRight, "Acoplar a la derecha"));
            options.Add(Option(now, RackCadPlacementAction.Undock, "Desacoplar"));
            options.Add(Option(now, RackCadPlacementAction.Reset, "Restablecer posición y tamaño"));
            var notice = options.Any(o => o.BlockedReason == LockedText) ? LockedText : now.Monitors.Count < 2 ? OneMonitorText : string.Empty;
            return new RackCadPlacementState(WhereOf(now), notice, options);
        }

        /// <summary>Does one action, over what the palette and the monitors are now and not over what the menu showed.</summary>
        public RackCadPlacementResult Run(RackCadPlacementAction action, string monitorId = null)
        {
            var now = ReadNow();
            if (now == null) return new RackCadPlacementResult(false, NoReadingText);
            var blocked = BlockedReason(now, action, monitorId);
            if (blocked.Length > 0) return new RackCadPlacementResult(false, blocked);

            // The floating window the user has is its normal one, unless it is already maximized or on a half.
            var floatsFree = !now.Reading.IsDocked && now.Arrangement == RackCadPaletteArrangement.Free;
            var arranges = action == RackCadPlacementAction.Maximize || action == RackCadPlacementAction.LeftHalf || action == RackCadPlacementAction.RightHalf;
            var docks = action == RackCadPlacementAction.DockLeft || action == RackCadPlacementAction.DockRight;
            if (floatsFree && (arranges || docks)) _normal = now.Reading.Rect;
            if (docks) return DockTo(now, action == RackCadPlacementAction.DockLeft);

            if (now.Reading.IsDocked)
            {
                _surface.Float();
                if (_normal == null && ReadNow() is Now floating) _normal = NormalFrom(floating.Reading.Rect, now);
            }

            var target = TargetOf(now, action, monitorId);
            _surface.Place(target);
            var after = ReadNow();
            if (after == null || after.Reading.IsDocked || !RackCadPaletteLayout.SameCorner(after.Reading.Rect, target))
            {
                // AutoCAD did something else. The window is never left where the user cannot reach it.
                if (after != null && !after.Reading.IsDocked && Reachable(after.Reading.Rect, after) is var safe && safe != after.Reading.Rect) _surface.Place(safe);
                return new RackCadPlacementResult(false, ElsewhereText);
            }

            var arrangement = arranges || now.Arrangement != RackCadPaletteArrangement.Free && IsMove(action) ? ArrangementFor(action, now) : RackCadPaletteArrangement.Free;
            _arranged = arrangement == RackCadPaletteArrangement.Free ? null : (arrangement, after.Reading.Rect);
            if (!RackCadPaletteLayout.TookSize(after.Reading.Rect, target, after.Reading.Scale)) return new RackCadPlacementResult(false, ElsewhereText);
            if (arrangement == RackCadPaletteArrangement.Free && _normal is ScreenRect normal
                && (!IsMove(action) && action != RackCadPlacementAction.Center || RackCadPaletteLayout.SameSize(normal, target))) _normal = null;
            return new RackCadPlacementResult(true, string.Empty);
        }

        private RackCadPlacementResult DockTo(Now now, bool left)
        {
            if (!now.Reading.IsDocked && now.Arrangement != RackCadPaletteArrangement.Free)
            {
                // A docked palette takes the width it floated with: a maximized one would cover the drawing.
                _normal ??= DefaultIn(now);
                _surface.Place(Reachable(_normal.Value, now));
            }

            _surface.Dock(left);
            return ReadNow() is { } after && after.Reading.IsDocked
                ? new RackCadPlacementResult(true, string.Empty)
                : new RackCadPlacementResult(false, NotDockedNowText);
        }

        private ScreenRect TargetOf(Now now, RackCadPlacementAction action, string monitorId)
        {
            var current = now.Reading.IsDocked ? _normal ?? DefaultIn(now) : now.Reading.Rect;
            switch (action)
            {
                case RackCadPlacementAction.MoveToMonitor:
                case RackCadPlacementAction.NextMonitor:
                    var to = now.Monitors[DestinationOf(now, action, monitorId)];
                    if (now.Arrangement == RackCadPaletteArrangement.Free) return Moved(current, now, to);
                    if (_normal is ScreenRect normal) _normal = Moved(normal, now, to); // «Restaurar» stays in the monitor the user chose
                    return RackCadPaletteLayout.Arrange(now.Arrangement, to, now.MinimumWidth);
                case RackCadPlacementAction.Maximize:
                case RackCadPlacementAction.LeftHalf:
                case RackCadPlacementAction.RightHalf:
                    return RackCadPaletteLayout.Arrange(ArrangementFor(action, now), now.Here, now.MinimumWidth);
                case RackCadPlacementAction.Center:
                    var size = now.Arrangement == RackCadPaletteArrangement.Maximized ? _normal ?? DefaultIn(now) : current;
                    return RackCadPaletteLayout.Center(size.Width, size.Height, now.Here);
                case RackCadPlacementAction.Restore:
                case RackCadPlacementAction.Undock:
                    return Reachable(_normal ?? DefaultIn(now), now);
                case RackCadPlacementAction.Reset:
                    return DefaultIn(now);
                default:
                    throw new ArgumentOutOfRangeException(nameof(action));
            }
        }

        private static bool IsMove(RackCadPlacementAction action) => action == RackCadPlacementAction.MoveToMonitor || action == RackCadPlacementAction.NextMonitor;

        // The arrangement an action gives: its own, and for a move the one the window has.
        private static RackCadPaletteArrangement ArrangementFor(RackCadPlacementAction action, Now now)
        {
            switch (action)
            {
                case RackCadPlacementAction.Maximize: return RackCadPaletteArrangement.Maximized;
                case RackCadPlacementAction.LeftHalf: return RackCadPaletteArrangement.LeftHalf;
                case RackCadPlacementAction.RightHalf: return RackCadPaletteArrangement.RightHalf;
                default: return now.Arrangement;
            }
        }

        private string BlockedReason(Now now, RackCadPlacementAction action, string monitorId)
        {
            var docks = action == RackCadPlacementAction.DockLeft || action == RackCadPlacementAction.DockRight;
            if (action == RackCadPlacementAction.Undock && !now.Reading.IsDocked) return NotDockedText;

            // The lock counts for the state the window leaves and for the one it would take, so it never ends where it could not leave.
            var locks = (now.Reading.IsDocked ? LockDockedWindows : LockFloatingWindows) | (docks ? LockDockedWindows : LockFloatingWindows);
            if ((now.Reading.LockUi & locks) != 0) return LockedText;

            switch (action)
            {
                case RackCadPlacementAction.MoveToMonitor:
                case RackCadPlacementAction.NextMonitor:
                    if (now.Monitors.Count < 2) return OneMonitorText;
                    var to = DestinationOf(now, action, monitorId);
                    if (to < 0) return MonitorGoneText;
                    return to == now.Index && !now.Reading.IsDocked && RackCadPaletteLayout.Contains(now.Here.WorkArea, now.Reading.Rect) ? AlreadyThereText : string.Empty;
                case RackCadPlacementAction.Restore:
                    if (now.Reading.IsDocked) return string.Empty; // the same as «Desacoplar»
                    if (_normal is ScreenRect normal && !RackCadPaletteLayout.Same(normal, now.Reading.Rect)) return string.Empty;
                    return now.Arrangement == RackCadPaletteArrangement.Free ? AlreadyNormalText : NoNormalText;
                case RackCadPlacementAction.DockLeft:
                    return now.Reading.CanDockLeft ? string.Empty : DockingOffText;
                case RackCadPlacementAction.DockRight:
                    return now.Reading.CanDockRight ? string.Empty : DockingOffText;
                default:
                    return string.Empty;
            }
        }

        private RackCadPlacementOption Option(Now now, RackCadPlacementAction action, string label, string monitorId = null, bool isCurrent = false)
            => new(action, label, monitorId, isCurrent, BlockedReason(now, action, monitorId));

        private static int DestinationOf(Now now, RackCadPlacementAction action, string monitorId)
        {
            if (action == RackCadPlacementAction.NextMonitor) return (now.Index + 1) % now.Monitors.Count;
            for (var i = 0; i < now.Monitors.Count; i++)
                if (string.Equals(now.Monitors[i].Id, monitorId, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        // The window was docked before the menu knew it (AutoCAD restored it, or the user dragged it): the size it floated with, in the center of
        // its monitor. A size that fills the monitor is not a normal one.
        private static ScreenRect NormalFrom(ScreenRect floating, Now now)
        {
            var area = now.Here.WorkArea;
            var fills = floating.Width >= area.Width - RackCadPaletteLayout.Tolerance && floating.Height >= area.Height - RackCadPaletteLayout.Tolerance;
            return fills ? DefaultIn(now) : RackCadPaletteLayout.Center(floating.Width, floating.Height, now.Here);
        }

        private static ScreenRect DefaultIn(Now now)
            => RackCadPaletteLayout.Center(
                (int)Math.Round(RackCadPaletteLayout.DefaultWidth * now.Reading.Scale), (int)Math.Round(RackCadPaletteLayout.DefaultHeight * now.Reading.Scale), now.Here);

        private static ScreenRect Moved(ScreenRect rect, Now now, RackCadMonitor to)
            => RackCadPaletteLayout.MoveTo(rect, now.Monitors[RackCadPaletteLayout.IndexOf(rect, now.Monitors)], to);

        // The monitor it was on may be gone: then the rule of H175 says where it goes.
        private static ScreenRect Reachable(ScreenRect rect, Now now)
            => RackCadPalettePlacement.KeepOnScreen(rect, now.Reading.TitleAtLeft, now.Reading.Scale, now.Monitors) ?? rect;

        private Now ReadNow() => Now.Of(_surface.Read(), _arranged);

        private static string WhereOf(Now now)
        {
            if (now.Reading.IsDocked) return "Acoplada a AutoCAD";
            var monitor = RackCadPaletteLayout.NameOf(now.Index, now.Monitors);
            switch (now.Arrangement)
            {
                case RackCadPaletteArrangement.Maximized: return "Maximizada en " + monitor;
                case RackCadPaletteArrangement.LeftHalf: return "Mitad izquierda de " + monitor;
                case RackCadPaletteArrangement.RightHalf: return "Mitad derecha de " + monitor;
                default: return "Flotando en " + monitor;
            }
        }

        // One reading of the palette with what every rule needs from it.
        private sealed class Now
        {
            public RackCadPaletteReading Reading { get; private init; }

            public IReadOnlyList<RackCadMonitor> Monitors { get; private init; }

            public int Index { get; private init; }

            public RackCadMonitor Here => Monitors[Index];

            public RackCadPaletteArrangement Arrangement { get; private init; }

            public int MinimumWidth { get; private init; }

            public static Now Of(RackCadPaletteReading reading, (RackCadPaletteArrangement Arrangement, ScreenRect Rect)? arranged)
            {
                if (reading == null) return null;
                var monitors = RackCadPaletteLayout.Ordered(reading.Monitors);
                if (monitors.Count == 0) return null;
                var index = RackCadPaletteLayout.IndexOf(reading.Rect, monitors);
                var minimum = (int)Math.Round(RackCadPaletteLayout.MinimumWidth * reading.Scale);
                var arrangement = RackCadPaletteLayout.ArrangementOf(reading.Rect, monitors[index], minimum);
                if (arrangement == RackCadPaletteArrangement.Free && arranged is { } last && RackCadPaletteLayout.Same(last.Rect, reading.Rect)) arrangement = last.Arrangement;
                return new Now
                {
                    Reading = reading,
                    Monitors = monitors,
                    Index = index,
                    MinimumWidth = minimum,
                    Arrangement = reading.IsDocked ? RackCadPaletteArrangement.Free : arrangement,
                };
            }
        }
    }
}
