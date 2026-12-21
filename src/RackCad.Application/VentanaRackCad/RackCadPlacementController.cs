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

    /// <summary>I-80: what can be read of the palette now, in pixels of the screen.</summary>
    public sealed record RackCadPaletteReading
    {
        /// <summary>The whole palette when it floats; its content when it is docked.</summary>
        public ScreenRect Rect { get; init; }

        /// <summary>It is part of the frame of AutoCAD: docked, or anchored (what AutoCAD does to a docked palette with «Auto-hide»).</summary>
        public bool IsDocked { get; init; }

        /// <summary>The title bar of the palette is on its left (else on its right).</summary>
        public bool TitleAtLeft { get; init; }

        public IReadOnlyList<RackCadMonitor> Monitors { get; init; } = Array.Empty<RackCadMonitor>();

        /// <summary>Pixels of the screen of one device-independent unit.</summary>
        public double Scale { get; init; } = 1;

        /// <summary>
        /// Pixels of the screen of one unit of AutoCAD, which keeps the size of the palette in its units: the same size has other pixels once AutoCAD
        /// is on a monitor of another scaling.
        /// </summary>
        public double Stretch { get; init; } = 1;

        /// <summary>
        /// The value of LOCKUI; null when AutoCAD did not give it. AutoCAD does not stop a program that moves a locked window, so RackCad respects
        /// it itself.
        /// </summary>
        public int? LockUi { get; init; } = 0;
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
    /// It remembers, in memory and for the process, the normal geometry: the last floating one whose size the user chose, before RackCad gave the
    /// window another size (maximized, half, cut to a smaller monitor) or docked it. While the window still has the size RackCad gave it, that size
    /// is never taken for the normal one, so repeating, moving or dragging loses nothing. Going back to normal spends the memory: what the user
    /// does by hand afterwards is what counts next.
    /// </summary>
    public sealed class RackCadPlacementController
    {
        /// <summary>The bits of LOCKUI for the windows: the docked ones and the floating ones.</summary>
        public const int LockDockedWindows = 2;
        public const int LockFloatingWindows = 8;

        internal const string OneMonitorText = "Solo hay un monitor.";
        internal const string MonitorGoneText = "Ese monitor ya no está conectado.";
        internal const string LockedText = "AutoCAD tiene bloqueadas las ventanas (LOCKUI). Desbloquéalas en AutoCAD para usar esta acción.";
        internal const string NoLockText = "AutoCAD no dijo si sus ventanas están bloqueadas (LOCKUI).";
        internal const string AlreadyThereText = "La ventana ya está en ese monitor.";
        internal const string NoNormalText = "No hay un tamaño anterior en esta sesión de AutoCAD. Usa «Centrar» o «Restablecer».";
        internal const string AlreadyNormalText = "La ventana ya tiene su tamaño normal.";
        internal const string DoesNotFitText = "El tamaño anterior no cabe en este monitor.";
        internal const string NotDockedText = "La ventana no está acoplada.";
        internal const string NoReadingText = "AutoCAD no dio la posición de la ventana.";
        internal const string ElsewhereText = "AutoCAD no dejó la ventana como se pidió.";
        internal const string NotDockedNowText = "AutoCAD no acopló la ventana.";

        private readonly IRackCadPaletteSurface _surface;
        private Remembered _normal;

        // The last size RackCad gave the window, as AutoCAD left it, for as long as the window has it.
        private GivenSize _given;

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
            var notice = new[] { NoLockText, LockedText, OneMonitorText }.FirstOrDefault(text => options.Any(o => o.BlockedReason == text)) ?? string.Empty;
            return new RackCadPlacementState(WhereOf(now), notice, options);
        }

        /// <summary>Does one action, over what the palette and the monitors are now and not over what the menu showed.</summary>
        public RackCadPlacementResult Run(RackCadPlacementAction action, string monitorId = null)
        {
            var now = ReadNow();
            if (now == null) return new RackCadPlacementResult(false, NoReadingText);
            var blocked = BlockedReason(now, action, monitorId);
            if (blocked.Length > 0) return new RackCadPlacementResult(false, blocked);

            var arranges = action == RackCadPlacementAction.Maximize || action == RackCadPlacementAction.LeftHalf || action == RackCadPlacementAction.RightHalf;
            var docks = action == RackCadPlacementAction.DockLeft || action == RackCadPlacementAction.DockRight;
            if (now.IsOfTheUser && (arranges || docks)) _normal = Remembered.Of(now.Reading);
            if (docks) return DockTo(now, action == RackCadPlacementAction.DockLeft);

            var before = Remembered.Of(now.Reading);
            if (now.Reading.IsDocked)
            {
                _surface.Float();
                var floating = ReadNow();
                if (floating is { Reading.IsDocked: true }) return new RackCadPlacementResult(false, ElsewhereText); // a size would stretch it over the drawing
                if (floating != null && IsNewNormal(floating, now)) _normal = new Remembered(NormalFrom(floating.Reading.Rect, now), floating.Reading.Stretch);
                if (floating != null) before = Remembered.Of(floating.Reading);
            }

            var (target, whole) = TargetOf(now, action, monitorId);
            var cut = !RackCadPaletteLayout.SameSize(whole, target);
            var keepsSize = IsMove(action) || action == RackCadPlacementAction.Center; // the others give it one
            if (now.IsOfTheUser && cut && keepsSize) _normal = Remembered.Of(now.Reading);
            var arrangement = arranges || now.Arrangement != RackCadPaletteArrangement.Free && IsMove(action) ? ArrangementFor(action, now) : RackCadPaletteArrangement.Free;
            GivenSize Given(Remembered size, bool inPlace)
                => arrangement != RackCadPaletteArrangement.Free ? new GivenSize(arrangement, size, inPlace)
                : now.SizedFor != RackCadPaletteArrangement.Free && keepsSize && RackCadPaletteLayout.SameSize(whole, now.Reading.Rect) ? new GivenSize(now.SizedFor, size, InPlace: false)
                : cut ? new GivenSize(RackCadPaletteArrangement.Free, size, InPlace: false)
                : null;

            _surface.Place(target);
            var after = ReadNow();
            var floats = after is { Reading.IsDocked: false };
            var inItsCorner = floats && RackCadPaletteLayout.SameCorner(after.Reading.Rect, target);
            if (inItsCorner && RackCadPaletteLayout.TookSize(after.Reading.Rect, target, after.Reading.Scale))
            {
                _given = Given(Remembered.Of(after.Reading), inPlace: true);
                if (_given == null && _normal != null && (!keepsSize || RackCadPaletteLayout.SameSize(_normal.Rect, target))) _normal = null;
                return new RackCadPlacementResult(true, string.Empty);
            }

            // AutoCAD did something else. The window is never left where the user cannot reach it, and a size that came out of this is not the user's.
            if (floats)
            {
                var asked = RackCadPaletteLayout.SameSize(after.Reading.Rect, target);
                var isOurs = asked || !before.IsSizeOf(after.Reading);
                GivenSize Left(RackCadPaletteReading reading, bool inPlace)
                    => Given(Remembered.Of(reading), inPlace) ?? (asked ? null : new GivenSize(RackCadPaletteArrangement.Free, Remembered.Of(reading), InPlace: false));
                if (isOurs) _given = Left(after.Reading, inItsCorner);
                var safe = Reachable(after.Reading.Rect, after);
                if (safe != after.Reading.Rect)
                {
                    _surface.Place(safe);
                    if (isOurs && _surface.Read() is { } rescued) _given = Left(rescued, inPlace: false);
                }
            }

            return new RackCadPlacementResult(false, ElsewhereText);
        }

        private RackCadPlacementResult DockTo(Now now, bool left)
        {
            if (now.SizedFor != RackCadPaletteArrangement.Free)
            {
                // A docked palette takes the width it floated with: a maximized one would cover the drawing, also when the user dragged it.
                _normal ??= new Remembered(DefaultIn(now), now.Reading.Stretch);
                _surface.Place(NormalIn(now));
                _given = null;
                if (_surface.Read() is { } there)
                {
                    // The normal size in the units of AutoCAD is another once it has gone to a monitor of another scaling.
                    if (RackCadPaletteLayout.SameSize(there.Rect, _normal.Rect)) _normal = _normal with { Stretch = there.Stretch };
                    else _given = new GivenSize(RackCadPaletteArrangement.Free, Remembered.Of(there), InPlace: false);
                }
            }

            _surface.Dock(left);
            return ReadNow() is { } after && after.Reading.IsDocked
                ? new RackCadPlacementResult(true, string.Empty)
                : new RackCadPlacementResult(false, NotDockedNowText);
        }

        // Where the window goes, and the whole size it should have there: the target is smaller when its monitor is.
        private (ScreenRect Target, ScreenRect Whole) TargetOf(Now now, RackCadPlacementAction action, string monitorId)
        {
            (ScreenRect, ScreenRect) Whole(ScreenRect target) => (target, target);

            // Docked, or cut to its monitor, it goes with its normal size and not with the one it has.
            var current = now.Reading.IsDocked || now.IsCut ? _normal?.Rect ?? DefaultIn(now) : now.Reading.Rect;
            switch (action)
            {
                case RackCadPlacementAction.MoveToMonitor:
                case RackCadPlacementAction.NextMonitor:
                    var to = now.Monitors[DestinationOf(now, action, monitorId)];
                    if (now.Arrangement == RackCadPaletteArrangement.Free) return (Moved(current, now, to), current);
                    return Whole(RackCadPaletteLayout.Arrange(now.Arrangement, to, now.MinimumWidth));
                case RackCadPlacementAction.Maximize:
                case RackCadPlacementAction.LeftHalf:
                case RackCadPlacementAction.RightHalf:
                    return Whole(RackCadPaletteLayout.Arrange(ArrangementFor(action, now), now.Here, now.MinimumWidth));
                case RackCadPlacementAction.Center:
                    var size = now.Arrangement == RackCadPaletteArrangement.Maximized ? _normal?.Rect ?? DefaultIn(now) : current;
                    return (RackCadPaletteLayout.Center(size.Width, size.Height, now.Here), size);
                case RackCadPlacementAction.Restore:
                case RackCadPlacementAction.Undock:
                    return _normal != null ? (NormalIn(now), _normal.Rect) : Whole(DefaultIn(now));
                case RackCadPlacementAction.Reset:
                    return Whole(DefaultIn(now));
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
            if (now.Reading.LockUi is not int lockUi) return NoLockText;
            var locks = (now.Reading.IsDocked ? LockDockedWindows : LockFloatingWindows) | (docks ? LockDockedWindows : LockFloatingWindows);
            if ((lockUi & locks) != 0) return LockedText;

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
                    if (_normal == null) return now.Arrangement == RackCadPaletteArrangement.Free ? AlreadyNormalText : NoNormalText;
                    if (!RackCadPaletteLayout.Same(NormalIn(now), now.Reading.Rect)) return string.Empty;
                    return RackCadPaletteLayout.SameSize(_normal.Rect, now.Reading.Rect) ? AlreadyNormalText : DoesNotFitText;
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

        // Just out of the frame of AutoCAD. Without a normal geometry (AutoCAD restored it docked, or the user docked it by hand), or with a size
        // the user gave it since, what AutoCAD kept is the normal one.
        private bool IsNewNormal(Now floating, Now docked)
            => _normal == null
               || !_normal.IsSizeOf(floating.Reading) && !floating.HasGivenSize && !Fills(floating.Reading.Rect, docked.Here);

        // The size it floated with, in the center of its monitor. A size that fills the monitor is not a normal one.
        private static ScreenRect NormalFrom(ScreenRect floating, Now now)
            => Fills(floating, now.Here) ? DefaultIn(now) : RackCadPaletteLayout.Center(floating.Width, floating.Height, now.Here);

        private static bool Fills(ScreenRect rect, RackCadMonitor monitor)
            => rect.Width >= monitor.WorkArea.Width - RackCadPaletteLayout.Tolerance && rect.Height >= monitor.WorkArea.Height - RackCadPaletteLayout.Tolerance;

        // Where the normal geometry is for the window of now: its own place or, when the window floats in another monitor, the same place in that
        // one. The memory never changes on the way, so going through a smaller monitor loses nothing.
        private ScreenRect NormalIn(Now now)
        {
            var normal = _normal.Rect;
            var from = RackCadPaletteLayout.IndexOf(normal, now.Monitors);
            return !now.Reading.IsDocked && from != now.Index ? RackCadPaletteLayout.MoveTo(normal, now.Monitors[from], now.Here) : Reachable(normal, now);
        }

        private static ScreenRect DefaultIn(Now now)
            => RackCadPaletteLayout.Center(
                (int)Math.Round(RackCadPaletteLayout.DefaultWidth * now.Reading.Scale), (int)Math.Round(RackCadPaletteLayout.DefaultHeight * now.Reading.Scale), now.Here);

        private static ScreenRect Moved(ScreenRect rect, Now now, RackCadMonitor to)
            => RackCadPaletteLayout.MoveTo(rect, now.Monitors[RackCadPaletteLayout.IndexOf(rect, now.Monitors)], to);

        // The monitor it was on may be gone: then the rule of H175 says where it goes.
        private static ScreenRect Reachable(ScreenRect rect, Now now)
            => RackCadPalettePlacement.KeepOnScreen(rect, now.Reading.TitleAtLeft, now.Reading.Scale, now.Monitors) ?? rect;

        private Now ReadNow() => Now.Of(_surface.Read(), _given);

        private static string WhereOf(Now now)
        {
            if (now.Reading.IsDocked) return "Acoplada a AutoCAD";
            var monitor = RackCadPaletteLayout.NameOf(now.Index, now.Monitors);
            switch (now.IsInPlace ? now.Arrangement : RackCadPaletteArrangement.Free)
            {
                case RackCadPaletteArrangement.Maximized: return "Maximizada en " + monitor;
                case RackCadPaletteArrangement.LeftHalf: return "Mitad izquierda de " + monitor;
                case RackCadPaletteArrangement.RightHalf: return "Mitad derecha de " + monitor;
                default: return "Flotando en " + monitor;
            }
        }

        // A place and a size of the window, and what Windows did to it then. Whether it still has that size is asked in the units of AutoCAD: when
        // AutoCAD goes to a monitor of another scaling the window has other pixels, and nobody resized it.
        private sealed record Remembered(ScreenRect Rect, double Stretch)
        {
            public static Remembered Of(RackCadPaletteReading reading) => new(reading.Rect, reading.Stretch);

            public bool IsSizeOf(RackCadPaletteReading now)
            {
                int InPixelsOfNow(int pixels) => (int)Math.Round(pixels / Stretch * now.Stretch);
                return RackCadPaletteLayout.SameSize(Rect with { Width = InPixelsOfNow(Rect.Width), Height = InPixelsOfNow(Rect.Height) }, now.Rect);
            }
        }

        // A size RackCad gave the window: the arrangement it is for (free: its own size, cut to a monitor), the window as AutoCAD left it, and
        // whether that is also the place of the arrangement. A half that was centered still has the size of a half.
        private sealed record GivenSize(RackCadPaletteArrangement For, Remembered Window, bool InPlace);

        // One reading of the palette with what every rule needs from it.
        private sealed class Now
        {
            public RackCadPaletteReading Reading { get; private init; }

            public IReadOnlyList<RackCadMonitor> Monitors { get; private init; }

            public int Index { get; private init; }

            public RackCadMonitor Here => Monitors[Index];

            /// <summary>Free while it is docked.</summary>
            public RackCadPaletteArrangement Arrangement { get; private init; }

            /// <summary>It is where its arrangement says. A maximized window the user dragged is still maximized, but not there.</summary>
            public bool IsInPlace { get; private init; }

            /// <summary>It floats with the size of an arrangement, in its place or not: a size made for a monitor and not for a window.</summary>
            public RackCadPaletteArrangement SizedFor { get; private init; }

            /// <summary>It floats with its own size cut to a monitor where it did not fit.</summary>
            public bool IsCut { get; private init; }

            /// <summary>It floats with a size RackCad gave it, wherever the user took it.</summary>
            public bool HasGivenSize => IsCut || SizedFor != RackCadPaletteArrangement.Free;

            /// <summary>It floats with a size the user gave it.</summary>
            public bool IsOfTheUser => !Reading.IsDocked && !HasGivenSize;

            public int MinimumWidth { get; private init; }

            public static Now Of(RackCadPaletteReading reading, GivenSize given)
            {
                if (reading == null) return null;
                var monitors = RackCadPaletteLayout.Ordered(reading.Monitors);
                if (monitors.Count == 0) return null;
                var index = RackCadPaletteLayout.IndexOf(reading.Rect, monitors);
                var minimum = (int)Math.Round(RackCadPaletteLayout.MinimumWidth * reading.Scale);

                // With the size RackCad gave it, it is what RackCad made it: a cut window that fills its monitor was not maximized, and a maximized
                // one is still so when the taskbar changes or when it is dragged. Else its geometry says it, so it is known after a restart.
                if (reading.IsDocked || given != null && !given.Window.IsSizeOf(reading)) given = null;
                var cut = given?.For == RackCadPaletteArrangement.Free;
                var arrangement = reading.IsDocked || cut ? RackCadPaletteArrangement.Free
                    : given is { InPlace: true } && RackCadPaletteLayout.Same(given.Window.Rect, reading.Rect) ? given.For
                    : RackCadPaletteLayout.ArrangementOf(reading.Rect, monitors[index], minimum);
                var dragged = arrangement == RackCadPaletteArrangement.Free && given?.For == RackCadPaletteArrangement.Maximized;
                if (dragged) arrangement = RackCadPaletteArrangement.Maximized;
                return new Now
                {
                    Reading = reading,
                    Monitors = monitors,
                    Index = index,
                    MinimumWidth = minimum,
                    Arrangement = arrangement,
                    IsInPlace = !dragged,
                    IsCut = cut,
                    SizedFor = arrangement != RackCadPaletteArrangement.Free ? arrangement : given?.For ?? RackCadPaletteArrangement.Free,
                };
            }
        }
    }
}
