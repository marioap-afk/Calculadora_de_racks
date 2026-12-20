#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.VentanaRackCad;
using Xunit;

namespace RackCad.Tests;

/// <summary>
/// I-80 (A-3): the palette on monitors of different scaling. The desks are invented, all but the first; the double of Windows does what the real one
/// was measured to do with AutoCAD 2025 (evidence of I-80, §10): it gives each monitor to AutoCAD divided by its factor, with the same corner, and it
/// stretches the palette by the monitor where AutoCAD is, until the palette covers a monitor of another scaling. Then Windows stretches it by that
/// one, or not, by its history; the double always does.
/// </summary>
public class RackCadPaletteUnitsTests
{
    private sealed class Desk : IRackCadPaletteSurface
    {
        private readonly double[] _factors;
        private int _autoCad;
        private int _stretchedBy; // the monitor where AutoCAD was the last time the window moved: Windows does not change it before
        private ScreenRect _rect = new(60, 60, 600, 600); // in the units of AutoCAD

        public Desk(int autoCad, params (int Left, int Top, int Width, int Height, int Percent)[] monitors)
        {
            // AutoCAD knows the scaling of the main monitor, the one with its corner at 0,0.
            var main = monitors.Single(m => m is { Left: 0, Top: 0 }).Percent;
            _factors = monitors.Select(m => m.Percent / (double)main).ToArray();
            _autoCad = _stretchedBy = autoCad;
            Monitors = monitors.Select((m, i) => new RackCadMonitor(
                "M" + i, new ScreenRect(m.Left, m.Top, m.Width, m.Height), new ScreenRect(m.Left, m.Top, m.Width, m.Height - 48 * m.Percent / 100), m is { Left: 0, Top: 0 },
                new ScreenRect(m.Left, m.Top, (int)Math.Round(m.Width / _factors[i]), (int)Math.Round(m.Height / _factors[i])))).ToList();
        }

        public List<RackCadMonitor> Monitors { get; }

        public int Writes { get; private set; }

        public int Smallest { get; set; } = 1;

        public bool Docked { get; private set; }

        public void Write(ScreenRect rect)
        {
            Writes++;
            _stretchedBy = _autoCad;
            _rect = rect with { Width = Math.Max(Smallest, rect.Width), Height = Math.Max(Smallest, rect.Height) };
        }

        public RackCadSeenWindow Read()
        {
            var by = _stretchedBy;
            for (var i = 0; i < Monitors.Count; i++)
            {
                var m = Monitors[i].InAutoCad;
                if (_rect.Left <= m.Left && _rect.Top <= m.Top && _rect.Right >= m.Right && _rect.Bottom >= m.Bottom) by = i;
            }

            var corner = Monitors[by].Bounds;
            int Stretched(int value) => (int)Math.Round(value * _factors[by]);
            return new RackCadSeenWindow(_rect, new ScreenRect(
                corner.Left + Stretched(_rect.Left - corner.Left), corner.Top + Stretched(_rect.Top - corner.Top), Stretched(_rect.Width), Stretched(_rect.Height)));
        }

        public ScreenRect Place(ScreenRect target)
        {
            RackCadPaletteUnits.Place(target, Monitors, Read, Write);
            return Read().OnScreen;
        }

        /// <summary>The user takes AutoCAD to the other of two monitors. The palette keeps its units, and with them it gets other pixels when it moves.</summary>
        public void TakeAutoCadToTheOther() => _autoCad = 1 - _autoCad;

        public void Drag(int x, int y)
        {
            if (!Docked) (_stretchedBy, _rect) = (_autoCad, _rect with { Left = _rect.Left + x, Top = _rect.Top + y });
        }

        RackCadPaletteReading IRackCadPaletteSurface.Read()
        {
            var by = Docked ? _factors[_autoCad] : Read().Factor;
            var frame = Monitors[_autoCad].WorkArea;
            return new() { Rect = Docked ? frame with { Width = 300 } : Read().OnScreen, IsDocked = Docked, Monitors = Monitors, Scale = by, Stretch = by };
        }

        void IRackCadPaletteSurface.Place(ScreenRect rect) => Place(rect);

        // It comes out with the size it floated with, where AutoCAD chooses.
        void IRackCadPaletteSurface.Float()
        {
            Docked = false;
            _stretchedBy = _autoCad;
            _rect = _rect with { Left = Monitors[_autoCad].InAutoCad.Left + 80, Top = Monitors[_autoCad].InAutoCad.Top + 80 };
        }

        void IRackCadPaletteSurface.Dock(bool left) => Docked = true;
    }

    private static readonly (int, int, int, int, int) Laptop = (-1920, 0, 1920, 1080, 125), Big = (0, 0, 1920, 1080, 100);

    /// <summary>The desk of the Owner: AutoCAD on one of the two, the main one at 100 % and the laptop at 125 %.</summary>
    [Theory]
    [InlineData(1, 1919)] // all the width but the unit that keeps Windows from stretching it; it was 1536 × 816
    [InlineData(0, 1920)]
    public void MaximizedOnTheLaptopItFillsItWhereverAutoCadIs(int autoCad, int width)
    {
        var desk = new Desk(autoCad, Laptop, Big);
        Assert.Equal(new ScreenRect(-1920, 0, 1536, 864), desk.Monitors[0].InAutoCad); // what AutoCAD reads
        Assert.Equal(new ScreenRect(-width, 0, width, 1020), desk.Place(desk.Monitors[0].WorkArea));
        Assert.Equal(1, desk.Writes);
    }

    public static IEnumerable<object[]> Desks()
    {
        var desks = new[]
        {
            new[] { Laptop, Big },
            new[] { (1920, 0, 1920, 1080, 150), Big }, // the laptop at the right
            new[] { (0, 1080, 1920, 1200, 125), Big }, // and below
            new[] { (0, 0, 1920, 1080, 125), (1920, 0, 1920, 1080, 100) }, // the laptop is the main one
            new[] { (0, 0, 2560, 1600, 150), (-1920, -200, 1920, 1080, 100), (2560, 0, 1920, 1080, 100) }, // and between the other two
            new[] { (0, 0, 1920, 1080, 100), (1920, 0, 1920, 1080, 100), (-1920, 0, 1920, 1080, 125) }, // two monitors and the laptop
            OneOfEachScaling,
            new[] { (0, 0, 1920, 1080, 100), (1920, 0, 2560, 1440, 100) }, // the same scaling
        };
        for (var d = 0; d < desks.Length; d++)
            for (var autoCad = 0; autoCad < desks[d].Length; autoCad++)
                if (desks[d] != OneOfEachScaling || autoCad != 1) // that one has its own test
                    yield return new object[] { d, autoCad, desks[d] };
    }

    private static readonly (int, int, int, int, int)[] OneOfEachScaling = { (0, 0, 3840, 2160, 150), (3840, 300, 1920, 1080, 100), (-1080, 0, 1080, 1920, 125) };

    [Theory]
    [MemberData(nameof(Desks))]
    public void WhateverTheMonitorsAndWhereverAutoCadIsThePaletteEndsWhereItIsAsked(int number, int autoCad, (int, int, int, int, int)[] monitors)
    {
        var desk = new Desk(autoCad, monitors);
        var wrong = new List<string>();
        foreach (var from in desk.Monitors)
        foreach (var to in desk.Monitors)
        {
            var area = to.WorkArea;
            foreach (var target in new[]
                     {
                         area, RackCadPaletteLayout.Arrange(RackCadPaletteArrangement.LeftHalf, to), RackCadPaletteLayout.Arrange(RackCadPaletteArrangement.RightHalf, to),
                         RackCadPaletteLayout.Center(700, 640, to), new ScreenRect(area.Left - 300, area.Top + 100, 700, 640), new ScreenRect(area.Right - 400, area.Bottom - 350, 401, 351),
                     })
            {
                desk.Place(from.WorkArea);
                var before = desk.Writes;
                var there = desk.Place(target);
                if (!RackCadPaletteLayout.Same(there, target) || desk.Writes > before + 2) wrong.Add($"desk {number}, AutoCAD in {autoCad}: {from.Id} to {target} ended in {there}, {desk.Writes - before} times");
            }
        }

        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }

    [Theory]
    [MemberData(nameof(Desks))]
    public void TheMenuFillsEveryMonitorAndGivesTheSizeOfTheUserBack(int number, int autoCad, (int, int, int, int, int)[] monitors)
    {
        var desk = new Desk(autoCad, monitors);
        var menu = new RackCadPlacementController(desk);
        foreach (var monitor in desk.Monitors)
        {
            var normal = desk.Place(RackCadPaletteLayout.Center(700, 640, monitor));
            foreach (var (action, arrangement) in new[]
                     {
                         (RackCadPlacementAction.Maximize, RackCadPaletteArrangement.Maximized), (RackCadPlacementAction.LeftHalf, RackCadPaletteArrangement.LeftHalf),
                         (RackCadPlacementAction.RightHalf, RackCadPaletteArrangement.RightHalf),
                     })
            {
                var what = $"desk {number}, AutoCAD in {autoCad}, {action} in {monitor.Id}: ";
                var done = menu.Run(action);
                var there = desk.Read().OnScreen;
                Assert.True(done.Done && RackCadPaletteLayout.Same(there, RackCadPaletteLayout.Arrange(arrangement, monitor)), what + there + done.Message);
                Assert.Null(RackCadPalettePlacement.KeepOnScreen(there, false, desk.Read().Factor, desk.Monitors)); // asking for RACKCAD again leaves it there
                Assert.True(menu.Run(RackCadPlacementAction.Restore).Done, what + "it does not come back");
                Assert.True(RackCadPaletteLayout.Same(desk.Read().OnScreen, normal), what + "it comes back to " + desk.Read().OnScreen);
            }
        }
    }

    /// <summary>
    /// AutoCAD goes between the monitors of the Owner, and Windows gives the window other pixels. Nobody resized it, so the size the user had comes
    /// back after any five steps; and from the frame of AutoCAD, also its place.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void TheSizeOfTheUserComesBackWhateverAutoCadDidMeanwhile(int autoCad)
    {
        var steps = new (string Name, Action<Desk, RackCadPlacementController> Do)[]
        {
            ("maximizar", (_, menu) => menu.Run(RackCadPlacementAction.Maximize)),
            ("mitad", (_, menu) => menu.Run(RackCadPlacementAction.RightHalf)),
            ("acoplar", (_, menu) => menu.Run(RackCadPlacementAction.DockRight)),
            ("mover AutoCAD", (desk, _) => desk.TakeAutoCadToTheOther()),
            ("arrastrar", (desk, _) => desk.Drag(60, 40)),
        };
        var wrong = new List<string>();
        for (var first = 0; first < 3; first++) // the menu acts first: until then the window is the user's
            for (var rest = 0; rest < 625; rest++)
            {
                var desk = new Desk(autoCad, Laptop, Big);
                var menu = new RackCadPlacementController(desk);
                var normal = desk.Place(RackCadPaletteLayout.Center(700, 650, desk.Monitors[1]));
                var path = new[] { first, rest / 125, rest / 25 % 5, rest / 5 % 5, rest % 5 };
                foreach (var step in path) steps[step].Do(desk, menu);

                var docked = desk.Docked;
                var done = menu.Run(RackCadPlacementAction.Restore);
                var there = desk.Read().OnScreen;
                if (!done.Done || !RackCadPaletteLayout.SameSize(there, normal) || docked && !RackCadPaletteLayout.SameCorner(there, normal))
                    wrong.Add($"{string.Join(", ", path.Select(p => steps[p].Name))}: {there} {done.Message}");
            }

        Assert.True(wrong.Count == 0, wrong.Count + "\n" + string.Join("\n", wrong.Take(10)));
    }

    [Fact]
    public void ASizeTheUserGaveSinceIsStillTheNormalOne()
    {
        var desk = new Desk(1, Laptop, Big);
        var menu = new RackCadPlacementController(desk);
        desk.Place(RackCadPaletteLayout.Center(700, 650, desk.Monitors[0]));
        menu.Run(RackCadPlacementAction.Maximize);
        Assert.StartsWith("Maximizada", menu.Describe().Where);
        desk.TakeAutoCadToTheOther();
        Assert.StartsWith("Maximizada", menu.Describe().Where);
        desk.Drag(1, 1);
        Assert.StartsWith("Flotando", menu.Describe().Where); // in the same corner, but Windows made it larger than its monitor
        desk.Write(new ScreenRect(100, 100, 640, 480));
        var resized = desk.Read().OnScreen;
        menu.Run(RackCadPlacementAction.Maximize);
        menu.Run(RackCadPlacementAction.Restore);
        Assert.True(RackCadPaletteLayout.Same(desk.Read().OnScreen, resized), desk.Read().OnScreen.ToString());
    }

    /// <summary>Over a whole monitor of another scaling and well past all its edges, the size is not for one monitor: it is not cut.</summary>
    [Fact]
    public void AWindowSharedBetweenMonitorsKeepsItsSize()
    {
        var desk = new Desk(1, Laptop, Big);
        var over = new ScreenRect(-2000, -100, 1800, 1100);
        Assert.Equal(over, RackCadPaletteUnits.InAutoCad(over, new RackCadSeenWindow(over, over), desk.Monitors));
    }

    public static IEnumerable<object[]> DesksWithALimit()
    {
        yield return new object[] { OneOfEachScaling };
        yield return new object[] { new[] { (0, 0, 2880, 1800, 200), (-480, -2160, 3840, 2160, 100) } }; // it ended over both, with its title bar past them
    }

    /// <summary>
    /// AutoCAD is on the monitor with the least scaling, and for it the window that fills the largest one is over a whole other as well: Windows
    /// stretches it by that one. It is not got, so it is said, and the window is never lost.
    /// </summary>
    [Theory]
    [MemberData(nameof(DesksWithALimit))]
    public void WhatWindowsDoesNotLetBeIsSaidAndTheWindowIsNotLost((int, int, int, int, int)[] monitors)
    {
        var desk = new Desk(1, monitors);
        var menu = new RackCadPlacementController(desk);
        var normal = desk.Place(RackCadPaletteLayout.Center(700, 640, desk.Monitors.OrderByDescending(m => m.Bounds.Width).First()));
        var before = desk.Writes;
        var result = menu.Run(RackCadPlacementAction.Maximize);
        Assert.Equal((false, RackCadPlacementController.ElsewhereText), (result.Done, result.Message));
        Assert.InRange(desk.Writes - before, 1, 6); // it does not insist
        Assert.Null(RackCadPalettePlacement.KeepOnScreen(desk.Read().OnScreen, false, desk.Read().Factor, desk.Monitors));
        menu.Run(RackCadPlacementAction.Maximize); // the size it took is not the user's
        Assert.True(menu.Run(RackCadPlacementAction.Restore).Done);
        Assert.True(RackCadPaletteLayout.SameSize(desk.Read().OnScreen, normal), desk.Read().OnScreen.ToString());
    }

    [Fact]
    public void WithOneScalingTheUnitsAreTheSameAndItIsAskedOnce()
    {
        var desk = new Desk(0, Big, (1920, 0, 1920, 1080, 100));
        ScreenRect? asked = null;
        RackCadPaletteUnits.Place(desk.Monitors[1].WorkArea, desk.Monitors, desk.Read, rect => desk.Write((asked = rect).Value));
        Assert.Equal(desk.Monitors[1].WorkArea, asked);
        Assert.Equal(1, desk.Writes);
    }

    [Fact]
    public void WhatAutoCadDoesNotDoIsNotAskedAgain()
    {
        var desk = new Desk(1, Laptop, Big) { Smallest = 325 };
        Assert.Equal((325, 325), (desk.Place(new ScreenRect(-1500, 200, 300, 320)).Width, desk.Read().OnScreen.Height));
        Assert.Equal(1, desk.Writes);
    }

    [Fact]
    public void AWindowWithNoSizeYetHasTheUnitsOfAutoCad() => Assert.Equal(1, new RackCadSeenWindow(default, default).Factor);
}
