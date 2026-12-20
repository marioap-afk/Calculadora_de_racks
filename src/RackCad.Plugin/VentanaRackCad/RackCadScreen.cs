using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// I-80 (A-3): the monitors and the palette as they are on the screen, and as AutoCAD sees them. These are the only calls of RackCad to Windows
    /// itself, and they only READ: none moves, changes nor watches a window. They are needed because AutoCAD 2025 knows one scaling only, and so
    /// does all that .NET reads inside it: the one way to the pixels of a monitor with another scaling is to ask for them with the awareness of
    /// every monitor, which lasts here as long as each question.
    /// </summary>
    internal static class RackCadScreen
    {
        private const uint RootOfTheWindow = 2; // GA_ROOT
        private const uint PrimaryMonitor = 1; // MONITORINFOF_PRIMARY

        private static readonly IntPtr EveryMonitor = new IntPtr(-4); // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2

        /// <summary>A window, or a part of one.</summary>
        internal static RackCadSeenWindow Window(IntPtr window) => new RackCadSeenWindow(RectOf(window), OnScreen(() => RectOf(window)));

        /// <summary>The whole window a part belongs to.</summary>
        internal static RackCadSeenWindow WholeWindow(IntPtr part) => Window(GetAncestor(part, RootOfTheWindow));

        internal static IReadOnlyList<RackCadMonitor> Monitors()
        {
            var handles = new List<IntPtr>();
            if (!EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr monitor, IntPtr dc, ref NativeRect rect, IntPtr data) => { handles.Add(monitor); return true; }, IntPtr.Zero))
                return Array.Empty<RackCadMonitor>();

            var monitors = new List<RackCadMonitor>();
            foreach (var handle in handles)
            {
                if (InfoOf(handle) is not MonitorInfo inAutoCad || OnScreen(() => InfoOf(handle)) is not MonitorInfo onScreen) continue; // just gone
                monitors.Add(new RackCadMonitor(onScreen.Device, onScreen.Bounds.ToScreen(), onScreen.WorkArea.ToScreen(), (onScreen.Flags & PrimaryMonitor) != 0, inAutoCad.Bounds.ToScreen()));
            }

            return monitors;
        }

        private static T OnScreen<T>(Func<T> read)
        {
            var before = SetThreadDpiAwarenessContext(EveryMonitor);
            try
            {
                return read();
            }
            finally
            {
                if (before != IntPtr.Zero) SetThreadDpiAwarenessContext(before);
            }
        }

        private static ScreenRect RectOf(IntPtr window)
            => GetWindowRect(window, out var rect) ? rect.ToScreen() : throw new System.ComponentModel.Win32Exception();

        private static MonitorInfo? InfoOf(IntPtr monitor)
        {
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            return GetMonitorInfo(monitor, ref info) ? info : null;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left, Top, Right, Bottom;

            public readonly ScreenRect ToScreen() => new ScreenRect(Left, Top, Right - Left, Bottom - Top);
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct MonitorInfo
        {
            public int Size;
            public NativeRect Bounds;
            public NativeRect WorkArea;
            public uint Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Device;
        }

        private delegate bool OnMonitor(IntPtr monitor, IntPtr dc, ref NativeRect rect, IntPtr data);

        [DllImport("user32.dll")] private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);

        [DllImport("user32.dll")] private static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, OnMonitor found, IntPtr data);

        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", CharSet = CharSet.Unicode)] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

        [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr window, uint which);

        [DllImport("user32.dll", SetLastError = true)] private static extern bool GetWindowRect(IntPtr window, out NativeRect rect);
    }
}
