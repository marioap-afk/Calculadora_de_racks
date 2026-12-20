#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.VentanaRackCad;
using Xunit;

namespace RackCad.Tests;

/// <summary>
/// I-80 (ID78, H175): the placement of the RackCad window without AutoCAD. The monitors are invented (a simulation): these tests prove the rules,
/// not that a monitor of that kind was used. The palette double does what the PaletteSet of AutoCAD 2025 was measured to do (evidence of I-80, §4).
/// </summary>
public class RackCadPlacementTests
{
    private static RackCadMonitor Monitor(string id, int left, int top, int width, int height, bool primary = false, int taskbar = 48)
        => new(id, new ScreenRect(left, top, width, height), new ScreenRect(left, top, width, height - taskbar), primary);

    // The main one, and another at its left, smaller.
    private static readonly RackCadMonitor Main = Monitor("MAIN", 0, 0, 1920, 1080, primary: true);
    private static readonly RackCadMonitor Left = Monitor("LEFT", -1536, 0, 1536, 864);
    private static readonly RackCadMonitor Portrait = Monitor("PORTRAIT", 1920, -400, 1080, 1920);
    private static readonly RackCadMonitor Above = Monitor("ABOVE", 200, -1440, 2560, 1440);

    /// <summary>The palette of AutoCAD 2025 as the probe measured it.</summary>
    private sealed class PaletteDouble : IRackCadPaletteSurface
    {
        private const int Title = 19, Border = 6;

        public PaletteDouble(ScreenRect rect, params RackCadMonitor[] monitors)
        {
            Rect = rect;
            Monitors = monitors.ToList();
        }

        public ScreenRect Rect { get; set; }

        public List<RackCadMonitor> Monitors { get; }

        public bool Docked { get; set; }

        public bool AutoHide { get; set; }

        public bool Anchored { get; private set; }

        public bool TitleAtLeft { get; set; }

        public double Scale { get; set; } = 1;

        public int? LockUi { get; set; } = 0;

        public bool Stubborn { get; set; }

        public bool NoReading { get; set; }

        /// <summary>Where AutoCAD leaves the palette the next time it is placed, instead of where it was asked.</summary>
        public (int Left, int Top)? LandsAt { get; set; }

        /// <summary>The size it had when the user docked it by hand.</summary>
        public ScreenRect? FloatedWith { get; set; }

        /// <summary>The tallest palette AutoCAD lets be.</summary>
        public int Tallest { get; set; } = int.MaxValue;

        public List<string> Gestures { get; } = new();

        public RackCadPaletteReading Read() => NoReading ? null! : new()
        {
            Rect = Docked ? new ScreenRect(TitleAtLeft ? 4 : 1916 - Rect.Width, 231, Rect.Width, 759)
                : Anchored ? new ScreenRect(3, 3, 0, 0) // rolled up, its corner is false
                : Rect,
            IsDocked = Docked || Anchored,
            TitleAtLeft = TitleAtLeft,
            Monitors = Monitors.ToList(),
            Scale = Scale,
            LockUi = LockUi,
        };

        public void Float()
        {
            Gestures.Add("float");
            if (Stubborn) return;
            Docked = Anchored = false;
            var size = FloatedWith ?? Rect;
            FloatedWith = null;
            Rect = new ScreenRect(0, 100, size.Width, size.Height); // the size comes back, the position does not
        }

        public void Place(ScreenRect rect)
        {
            Assert.False(Docked || Anchored, "a size written on a docked palette stretches it over the drawing");
            Gestures.Add("place");
            if (Stubborn) return;
            var at = LandsAt ?? (rect.Left, rect.Top);
            LandsAt = null;
            Rect = new ScreenRect(at.Left, at.Top, Math.Max(rect.Width, 300 + Title + Border), Math.Min(Tallest, Math.Max(rect.Height, 320 + Border)));
        }

        public void Dock(bool left)
        {
            Gestures.Add(left ? "dock left" : "dock right");
            if (Stubborn) return;
            TitleAtLeft = left;
            Anchored = AutoHide;
            Docked = !AutoHide;
        }
    }

    private static readonly ScreenRect Normal = new(300, 200, 700, 700);

    private static (PaletteDouble Palette, RackCadPlacementController Menu) Desk(params RackCadMonitor[] monitors) => At(Normal, monitors);

    private static (PaletteDouble Palette, RackCadPlacementController Menu) At(ScreenRect rect, params RackCadMonitor[] monitors)
    {
        var palette = new PaletteDouble(rect, monitors);
        return (palette, new RackCadPlacementController(palette));
    }

    private static void Does(RackCadPlacementController menu, RackCadPlacementAction action, string? monitor = null)
    {
        var result = menu.Run(action, monitor);
        Assert.True(result.Done, action + ": " + result.Message);
        Assert.Equal(string.Empty, result.Message);
    }

    private static RackCadPlacementOption Entry(RackCadPlacementController menu, RackCadPlacementAction action)
        => menu.Describe().Options.First(o => o.Action == action);

    // ------------------------------------------------------------------ the monitors

    [Fact]
    public void TheMonitorsAreNumberedFromLeftToRightAndSayWhereTheyAre()
    {
        var (_, menu) = Desk(Main, Portrait, Left);
        var state = menu.Describe();

        Assert.Equal(new[] { "Monitor 1 (a la izquierda)", "Monitor 2 (principal)", "Monitor 3 (a la derecha)" },
            state.Options.Where(o => o.Action == RackCadPlacementAction.MoveToMonitor).Select(o => o.Label));
        Assert.Equal(new[] { "LEFT", "MAIN", "PORTRAIT" }, state.Options.Where(o => o.MonitorId != null).Select(o => o.MonitorId));
        Assert.Equal("MAIN", Assert.Single(state.Options, o => o.IsCurrent).MonitorId);
        Assert.Equal("Flotando en Monitor 2 (principal)", state.Where);
        Assert.Contains(Desk(Main, Above).Menu.Describe().Options, o => o.Label == "Monitor 2 (arriba)");
    }

    [Fact]
    public void TheMonitorOfAWindowIsTheOneWithMostOfItAndTheClosestWhenItIsInNone()
    {
        var monitors = RackCadPaletteLayout.Ordered(new[] { Main, Left, Portrait });
        Assert.Equal(0, RackCadPaletteLayout.IndexOf(new ScreenRect(-1000, 100, 1200, 600), monitors)); // 1000 in LEFT, 200 in MAIN
        Assert.Equal(1, RackCadPaletteLayout.IndexOf(new ScreenRect(1700, 100, 300, 600), monitors));
        Assert.Equal(2, RackCadPaletteLayout.IndexOf(new ScreenRect(5000, 100, 600, 600), monitors));
        Assert.Equal(0, RackCadPaletteLayout.IndexOf(new ScreenRect(-9000, 100, 600, 600), monitors));
        Assert.Equal(-1, RackCadPaletteLayout.IndexOf(Normal, Array.Empty<RackCadMonitor>()));
    }

    // ------------------------------------------------------------------ 1: one monitor

    [Fact]
    public void WhenTwoMonitorsHoldTheSameOfAWindowItIsInTheMainOne()
    {
        var wide = Monitor("WIDE", -1920, 0, 2400, 1350); // it reaches over the main one, as two that show the same do
        var (palette, menu) = At(new ScreenRect(20, 100, 400, 600), Main, wide);
        Assert.Equal("Flotando en Monitor 2 (principal)", menu.Describe().Where);
        Does(menu, RackCadPlacementAction.Maximize);
        Assert.Equal(Main.WorkArea, palette.Rect);
    }

    [Fact]
    public void WithOneMonitorOnlyMovingBetweenMonitorsIsOffAndItSaysWhy()
    {
        var (palette, menu) = Desk(Main);
        foreach (var option in menu.Describe().Options)
        {
            var moves = option.Action is RackCadPlacementAction.MoveToMonitor or RackCadPlacementAction.NextMonitor;
            if (moves) Assert.Equal(RackCadPlacementController.OneMonitorText, option.BlockedReason);
            else Assert.NotEqual(RackCadPlacementController.OneMonitorText, option.BlockedReason);
        }

        Assert.False(menu.Run(RackCadPlacementAction.NextMonitor).Done);
        Assert.Equal(Normal, palette.Rect);
        Assert.Empty(palette.Gestures);
        Does(menu, RackCadPlacementAction.Maximize);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(Normal, palette.Rect);
    }

    // ------------------------------------------------------------------ 2 to 5: several monitors

    [Fact]
    public void MovingKeepsTheSizeAndThePlaceInProportionAlsoToNegativeCoordinates()
    {
        var (palette, menu) = At(new ScreenRect(1220, 332, 700, 700), Main, Left); // against the right and bottom edges
        Does(menu, RackCadPlacementAction.MoveToMonitor, "LEFT");
        Assert.Equal(new ScreenRect(-700, 816 - 700, 700, 700), palette.Rect);
        Does(menu, RackCadPlacementAction.MoveToMonitor, "MAIN");
        Assert.Equal(new ScreenRect(1220, 332, 700, 700), palette.Rect);

        var (above, menuAbove) = Desk(Main, Above);
        Does(menuAbove, RackCadPlacementAction.MoveToMonitor, "ABOVE");
        Assert.True(above.Rect.Top < 0 && above.Rect.Bottom <= Above.WorkArea.Bottom);
        Assert.Equal((700, 700), (above.Rect.Width, above.Rect.Height));
    }

    [Fact]
    public void AWindowThatDoesNotFitInTheOtherMonitorIsCutToItsWorkArea()
    {
        var (palette, menu) = At(new ScreenRect(100, 0, 1700, 1000), Main, Left, Portrait);
        Does(menu, RackCadPlacementAction.MoveToMonitor, "PORTRAIT"); // narrower and taller
        Assert.Equal((1920, 1080, 1000), (palette.Rect.Left, palette.Rect.Width, palette.Rect.Height));
        Assert.InRange(palette.Rect.Top, Portrait.WorkArea.Top, Portrait.WorkArea.Bottom - 1000);

        var (small, menuSmall) = At(new ScreenRect(100, 0, 1700, 1000), Main, Left);
        Does(menuSmall, RackCadPlacementAction.MoveToMonitor, "LEFT"); // smaller in both
        Assert.Equal(Left.WorkArea, small.Rect);
    }

    private static readonly ScreenRect Large = new(100, 20, 1700, 1000); // it fits in the main monitor and not in the one at its left

    [Fact]
    public void AWindowCutToASmallerMonitorIsNotMaximizedAndComesBackWholeToItsOwn()
    {
        var (palette, menu) = At(Large, Main, Left);
        Does(menu, RackCadPlacementAction.NextMonitor);
        Assert.Equal(Left.WorkArea, palette.Rect); // cut, and as large as that monitor
        Assert.Equal("Flotando en Monitor 1 (a la izquierda)", menu.Describe().Where);
        Assert.Equal(RackCadPlacementController.DoesNotFitText, Entry(menu, RackCadPlacementAction.Restore).BlockedReason);
        Does(menu, RackCadPlacementAction.Center);
        Assert.Equal(Left.WorkArea, palette.Rect);

        Does(menu, RackCadPlacementAction.NextMonitor);
        Assert.Equal(Large, palette.Rect);
        Assert.Equal(RackCadPlacementController.AlreadyNormalText, Entry(menu, RackCadPlacementAction.Restore).BlockedReason);
    }

    [Fact]
    public void AWindowCutToASmallerMonitorAndDraggedThereStillComesBackWhole()
    {
        var (palette, menu) = At(Large, Main, Left);
        Does(menu, RackCadPlacementAction.NextMonitor);
        palette.Rect = palette.Rect with { Left = palette.Rect.Left + 12, Top = 12 };
        Does(menu, RackCadPlacementAction.NextMonitor);
        Assert.Equal(Large, palette.Rect);
    }

    [Fact]
    public void AWindowCutToASmallerMonitorAndMaximizedOrDockedThereStillHasItsSize()
    {
        var (palette, menu) = At(Large, Main, Left);
        Does(menu, RackCadPlacementAction.NextMonitor);
        Does(menu, RackCadPlacementAction.Maximize);
        Does(menu, RackCadPlacementAction.NextMonitor);
        Assert.Equal(Main.WorkArea, palette.Rect);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(Large, palette.Rect);

        Does(menu, RackCadPlacementAction.NextMonitor);
        Does(menu, RackCadPlacementAction.DockRight);
        Does(menu, RackCadPlacementAction.Undock);
        Assert.Equal(Large, palette.Rect);
    }

    [Theory]
    [InlineData(900, 900)] // taller than the monitor at the left
    [InlineData(1700, 1000)] // and wider
    public void GoingMaximizedThroughASmallerMonitorDoesNotCutTheNormalSize(int width, int height)
    {
        var normal = new ScreenRect(100, 20, width, height);
        var (palette, menu) = At(normal, Main, Left);
        Does(menu, RackCadPlacementAction.Maximize);
        Does(menu, RackCadPlacementAction.NextMonitor);
        Does(menu, RackCadPlacementAction.NextMonitor);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(normal, palette.Rect);
    }

    [Fact]
    public void RestoringWhereTheNormalSizeDoesNotFitSaysItAndLosesNothing()
    {
        var (palette, menu) = At(Large, Main, Left);
        Does(menu, RackCadPlacementAction.Maximize);
        Does(menu, RackCadPlacementAction.NextMonitor);
        Assert.Equal(RackCadPlacementController.DoesNotFitText, menu.Run(RackCadPlacementAction.Restore).Message);
        Assert.Equal(Left.WorkArea, palette.Rect);
        Does(menu, RackCadPlacementAction.NextMonitor);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(Large, palette.Rect);
    }

    [Fact]
    public void AMoveAutoCadDoesNotDoLeavesTheNormalGeometryWhereItWas()
    {
        var (palette, menu) = Desk(Main, Left);
        Does(menu, RackCadPlacementAction.Maximize);
        palette.Stubborn = true;
        Assert.False(menu.Run(RackCadPlacementAction.NextMonitor).Done);
        palette.Stubborn = false;
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(Normal, palette.Rect);
    }

    [Fact]
    public void AWindowLargerThanItsMonitorIsCutWhenCenteredAndCanBeRestored()
    {
        var across = new ScreenRect(-1000, 60, 2300, 700); // the user shares it between the two
        var (palette, menu) = At(across, Main, Left);
        Does(menu, RackCadPlacementAction.Center);
        Assert.Equal(new ScreenRect(0, 166, 1920, 700), palette.Rect);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(across, palette.Rect);
    }

    [Fact]
    public void TheNextMonitorGoesInOrderAndFromTheLastToTheFirst()
    {
        var (palette, menu) = Desk(Portrait, Main, Left);
        var visited = new List<string>();
        for (var i = 0; i < 4; i++)
        {
            Does(menu, RackCadPlacementAction.NextMonitor);
            visited.Add(menu.Describe().Options.Single(o => o.IsCurrent).MonitorId);
        }

        Assert.Equal(new[] { "PORTRAIT", "LEFT", "MAIN", "PORTRAIT" }, visited);
        Assert.Equal((700, 700), (palette.Rect.Width, palette.Rect.Height));
    }

    [Theory]
    [InlineData(RackCadPlacementAction.Maximize, RackCadPaletteArrangement.Maximized)]
    [InlineData(RackCadPlacementAction.LeftHalf, RackCadPaletteArrangement.LeftHalf)]
    [InlineData(RackCadPlacementAction.RightHalf, RackCadPaletteArrangement.RightHalf)]
    public void AMaximizedOrHalfWindowStaysSoInTheOtherMonitorAndComesBackToItsSizeThere(RackCadPlacementAction action, RackCadPaletteArrangement arrangement)
    {
        var (palette, menu) = Desk(Main, Left, Portrait);
        Does(menu, action);
        Assert.Equal(RackCadPaletteLayout.Arrange(arrangement, Main), palette.Rect);
        Does(menu, RackCadPlacementAction.MoveToMonitor, "LEFT");
        Assert.Equal(RackCadPaletteLayout.Arrange(arrangement, Left), palette.Rect);
        Does(menu, RackCadPlacementAction.MoveToMonitor, "PORTRAIT");
        Assert.Equal(RackCadPaletteLayout.Arrange(arrangement, Portrait), palette.Rect);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal((700, 700), (palette.Rect.Width, palette.Rect.Height));
        Assert.Equal(2, RackCadPaletteLayout.IndexOf(palette.Rect, RackCadPaletteLayout.Ordered(palette.Monitors)));
    }

    [Fact]
    public void WithAnotherScalingTheSizesOfTheWindowAreScaledOnce()
    {
        var (palette, menu) = Desk(Main, Left);
        palette.Scale = 1.5;
        Does(menu, RackCadPlacementAction.Reset);
        Assert.Equal(new ScreenRect(510, 66, 900, 900), palette.Rect);
    }

    // ------------------------------------------------------------------ 6 and 7: maximize and restore

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void MaximizingFillsTheWorkAreaAndRepeatingItDoesNotLoseTheNormalGeometry(int times)
    {
        var (palette, menu) = Desk(Main, Left);
        for (var i = 0; i < times; i++) Does(menu, RackCadPlacementAction.Maximize);
        Assert.Equal(Main.WorkArea, palette.Rect); // the taskbar is seen
        Assert.Equal("Maximizada en Monitor 2 (principal)", menu.Describe().Where);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(Normal, palette.Rect);
        Assert.Equal(RackCadPlacementController.AlreadyNormalText, Entry(menu, RackCadPlacementAction.Restore).BlockedReason);
    }

    [Fact]
    public void GoingThroughEveryArrangementStillRestoresTheNormalGeometry()
    {
        var (palette, menu) = Desk(Main, Left);
        Does(menu, RackCadPlacementAction.LeftHalf);
        Does(menu, RackCadPlacementAction.RightHalf);
        Does(menu, RackCadPlacementAction.Maximize);
        Does(menu, RackCadPlacementAction.LeftHalf);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(Normal, palette.Rect);
    }

    [Fact]
    public void AWindowTheUserMovedByHandIsTheNewNormalGeometry()
    {
        var (palette, menu) = Desk(Main);
        Does(menu, RackCadPlacementAction.Maximize);
        palette.Rect = new ScreenRect(40, 60, 800, 640); // the user dragged and resized it
        Does(menu, RackCadPlacementAction.Maximize);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(new ScreenRect(40, 60, 800, 640), palette.Rect);
    }

    [Fact]
    public void AMaximizedWindowTheUserDraggedKeepsItsNormalSizeInMemory()
    {
        var (palette, menu) = Desk(Main, Left);
        Does(menu, RackCadPlacementAction.Maximize);
        palette.Rect = new ScreenRect(-1700, 40, 1920, 1032); // dragged to the smaller monitor, with the size of the other one
        Assert.Equal("Flotando en Monitor 1 (a la izquierda)", menu.Describe().Where);
        Does(menu, RackCadPlacementAction.Maximize);
        Assert.Equal(Left.WorkArea, palette.Rect);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal((700, 700), (palette.Rect.Width, palette.Rect.Height));
        Assert.True(RackCadPaletteLayout.Contains(Left.WorkArea, palette.Rect), palette.Rect.ToString());
    }

    [Fact]
    public void AMaximizedWindowTheUserDraggedIsStillMaximizedForMovingAndCentering()
    {
        var (palette, menu) = Desk(Main, Left, Portrait);
        Does(menu, RackCadPlacementAction.Maximize);
        palette.Rect = palette.Rect with { Left = 10, Top = 10 };
        Does(menu, RackCadPlacementAction.MoveToMonitor, "PORTRAIT");
        Assert.Equal(Portrait.WorkArea, palette.Rect);

        palette.Rect = palette.Rect with { Left = palette.Rect.Left - 10 };
        Does(menu, RackCadPlacementAction.Center);
        Assert.Equal((700, 700), (palette.Rect.Width, palette.Rect.Height));
    }

    /// <summary>
    /// Every sequence of up to four steps of the menu and of the hand (dragging, docking, undocking) that does not change the size by hand: it
    /// always comes back. It is how the independent review of I-80 found what the tests by example did not.
    /// </summary>
    [Theory]
    [InlineData(700, 700)] // it fits in the two monitors
    [InlineData(900, 900)] // taller than the one at the left
    [InlineData(1700, 1000)] // and wider
    public void NoSequenceThatDoesNotResizeByHandLosesTheSizeOfTheUser(int width, int height)
    {
        var steps = new (string Name, Action<PaletteDouble, RackCadPlacementController> Do)[]
        {
            ("next", (_, m) => m.Run(RackCadPlacementAction.NextMonitor)),
            ("maximize", (_, m) => m.Run(RackCadPlacementAction.Maximize)),
            ("half", (_, m) => m.Run(RackCadPlacementAction.LeftHalf)),
            ("center", (_, m) => m.Run(RackCadPlacementAction.Center)),
            ("restore", (_, m) => m.Run(RackCadPlacementAction.Restore)),
            ("dock", (_, m) => m.Run(RackCadPlacementAction.DockRight)),
            ("undock", (_, m) => m.Run(RackCadPlacementAction.Undock)),
            ("drag", (p, _) => { if (!p.Docked) p.Rect = p.Rect with { Left = p.Rect.Left + 12, Top = p.Rect.Top + 12 }; }),
            ("drag across", (p, _) => { if (!p.Docked) p.Rect = p.Rect with { Left = p.Rect.Left < -400 ? 30 : -1900, Top = 20 }; }),
            ("dock by hand", (p, _) => p.Docked = true),
            ("undock by hand", (p, _) => { if (p.Docked) p.Float(); }),
        };
        var lost = new List<string>();
        for (var length = 1; length <= 4; length++)
        for (var number = 0; number < (int)Math.Pow(steps.Length, length); number++)
        {
            var sequence = Enumerable.Range(0, length).Select(i => steps[number / (int)Math.Pow(steps.Length, i) % steps.Length]).ToList();
            var (palette, menu) = At(new ScreenRect(100, 20, width, height), Main, Left);
            foreach (var step in sequence) step.Do(palette, menu);
            menu.Run(RackCadPlacementAction.MoveToMonitor, "MAIN");
            menu.Run(RackCadPlacementAction.Maximize);
            menu.Run(RackCadPlacementAction.Restore);
            if ((palette.Rect.Width, palette.Rect.Height) != (width, height)) lost.Add(string.Join(", ", sequence.Select(s => s.Name)) + " → " + palette.Rect);
        }

        Assert.Empty(lost.Take(10));
    }

    [Fact]
    public void RestoringWhereItDoesNotFitGivesBackTheNormalSizeAndNotTheOneItReplaces()
    {
        var (palette, menu) = At(new ScreenRect(100, 20, 900, 900), Main, Left);
        Does(menu, RackCadPlacementAction.Maximize);
        Does(menu, RackCadPlacementAction.NextMonitor);
        palette.Rect = new ScreenRect(-1800, 100, 1000, 500); // the user resizes it there, and then wants the one before
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal((900, 816), (palette.Rect.Width, palette.Rect.Height));
        Does(menu, RackCadPlacementAction.NextMonitor);
        Assert.Equal((900, 900), (palette.Rect.Width, palette.Rect.Height));
    }

    [Fact]
    public void AWindowOfTheUserWithTheSizeOfAHalfIsStillOfTheUser()
    {
        var mine = new ScreenRect(300, 0, 960, 1032);
        var (palette, menu) = At(mine, Main, Left);
        Does(menu, RackCadPlacementAction.LeftHalf);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(mine, palette.Rect);
        palette.Rect = mine = mine with { Left = 420 }; // and where the user takes it then is what counts
        Does(menu, RackCadPlacementAction.Maximize);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(mine, palette.Rect);
    }

    [Fact]
    public void MovingAWindowResizedAfterMaximizingDoesNotSpendTheSizeBefore()
    {
        var (palette, menu) = Desk(Main, Left);
        Does(menu, RackCadPlacementAction.Maximize);
        palette.Rect = new ScreenRect(100, 50, 640, 520);
        Does(menu, RackCadPlacementAction.NextMonitor);
        Assert.Equal((640, 520), (palette.Rect.Width, palette.Rect.Height));
        Does(menu, RackCadPlacementAction.Center);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal((700, 700), (palette.Rect.Width, palette.Rect.Height));
    }

    [Fact]
    public void AWindowAutoCadLeftElsewhereWithTheSizeOfRackCadIsNotTakenForNormal()
    {
        var (palette, menu) = Desk(Main, Left);
        palette.LandsAt = (40, 40);
        Assert.Equal(RackCadPlacementController.ElsewhereText, menu.Run(RackCadPlacementAction.LeftHalf).Message);
        Assert.Equal((960, 1032), (palette.Rect.Width, palette.Rect.Height));
        Does(menu, RackCadPlacementAction.Maximize);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(Normal, palette.Rect);
    }

    [Theory]
    [InlineData(RackCadPlacementAction.Maximize)]
    [InlineData(RackCadPlacementAction.RightHalf)]
    [InlineData(RackCadPlacementAction.DockRight)]
    public void TheSizeOfAHalfIsNeverTheNormalOneNeitherCenteredNorDraggedNorInAnotherMonitor(RackCadPlacementAction then)
    {
        var (palette, menu) = Desk(Main, Left, Portrait);
        Does(menu, RackCadPlacementAction.LeftHalf);
        Does(menu, RackCadPlacementAction.Center);
        Assert.Equal(new ScreenRect(480, 0, 960, 1032), palette.Rect); // with the size it has
        Assert.Equal("Flotando en Monitor 2 (principal)", menu.Describe().Where);
        palette.Rect = palette.Rect with { Left = 500, Top = 10 };
        Does(menu, RackCadPlacementAction.MoveToMonitor, "PORTRAIT");
        Assert.Equal((960, 1032), (palette.Rect.Width, palette.Rect.Height));
        Does(menu, RackCadPlacementAction.MoveToMonitor, "LEFT"); // and cut there, it is still the size of a half
        Assert.Equal((960, 816), (palette.Rect.Width, palette.Rect.Height));
        Does(menu, RackCadPlacementAction.MoveToMonitor, "MAIN");
        Does(menu, then);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(Normal, palette.Rect);
    }

    [Fact]
    public void RestoringAfterTheUserTookItToAnotherMonitorStaysInThatOne()
    {
        var (palette, menu) = Desk(Main, Left);
        Does(menu, RackCadPlacementAction.Maximize);
        palette.Rect = new ScreenRect(-1500, 50, 1000, 500);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal((700, 700), (palette.Rect.Width, palette.Rect.Height));
        Assert.True(RackCadPaletteLayout.Contains(Left.WorkArea, palette.Rect), palette.Rect.ToString());
    }

    [Theory]
    [InlineData(RackCadPlacementAction.Maximize)]
    [InlineData(RackCadPlacementAction.LeftHalf)]
    public void AnArrangedWindowTheUserDraggedTakesItsNormalWidthWhenDocked(RackCadPlacementAction action)
    {
        var (palette, menu) = Desk(Main, Left);
        Does(menu, action);
        palette.Rect = palette.Rect with { Left = 10, Top = 10 };
        Does(menu, RackCadPlacementAction.DockRight);
        Assert.Equal(700, palette.Rect.Width);
        Does(menu, RackCadPlacementAction.Undock);
        Assert.Equal(Normal, palette.Rect);
    }

    [Fact]
    public void AfterARestartAMaximizedWindowIsKnownButItsFormerSizeIsNotAndItIsNeverTakenForNormal()
    {
        var (palette, menu) = At(Main.WorkArea, Main); // AutoCAD put it back maximized; the memory of RackCad is new
        Assert.Equal("Maximizada en Monitor 1 (principal)", menu.Describe().Where);
        Assert.Equal(RackCadPlacementController.NoNormalText, Entry(menu, RackCadPlacementAction.Restore).BlockedReason);
        Does(menu, RackCadPlacementAction.Maximize);
        Assert.Equal(RackCadPlacementController.NoNormalText, menu.Run(RackCadPlacementAction.Restore).Message);
        Does(menu, RackCadPlacementAction.Center); // with the size it is born with
        Assert.Equal(new ScreenRect(660, 216, 600, 600), palette.Rect);
    }

    // ------------------------------------------------------------------ 8 and 9: halves and center

    [Fact]
    public void TheHalvesShareTheWorkAreaWhereverTheTaskbarIsAndNeverLeaveAGap()
    {
        foreach (var area in new[] { new ScreenRect(0, 0, 1921, 1032), new ScreenRect(60, 0, 1860, 1080), new ScreenRect(0, 48, 1920, 1032), new ScreenRect(-1920, 10, 1535, 801) })
        {
            var monitor = new RackCadMonitor("X", area, area, true);
            var left = RackCadPaletteLayout.Arrange(RackCadPaletteArrangement.LeftHalf, monitor, 300);
            var right = RackCadPaletteLayout.Arrange(RackCadPaletteArrangement.RightHalf, monitor, 300);
            Assert.Equal((area.Left, area.Top, area.Height), (left.Left, left.Top, left.Height));
            Assert.Equal((left.Right, area.Right, area.Top, area.Height), (right.Left, right.Right, right.Top, right.Height));
        }
    }

    [Fact]
    public void AHalfNarrowerThanTheMinimumOfTheWindowTakesTheMinimumInsideTheMonitor()
    {
        var tiny = Monitor("TINY", 0, 0, 500, 900, primary: true);
        Assert.Equal(new ScreenRect(0, 0, 300, 852), RackCadPaletteLayout.Arrange(RackCadPaletteArrangement.LeftHalf, tiny, 300));
        Assert.Equal(new ScreenRect(200, 0, 300, 852), RackCadPaletteLayout.Arrange(RackCadPaletteArrangement.RightHalf, tiny, 300));
    }

    [Fact]
    public void CenteringKeepsTheSizeAndFromMaximizedOrDockedUsesTheNormalOne()
    {
        var (palette, menu) = Desk(Main, Left);
        Does(menu, RackCadPlacementAction.Center);
        Assert.Equal(new ScreenRect(610, 166, 700, 700), palette.Rect);
        Does(menu, RackCadPlacementAction.Maximize);
        Does(menu, RackCadPlacementAction.Center);
        Assert.Equal(new ScreenRect(610, 166, 700, 700), palette.Rect);
        Does(menu, RackCadPlacementAction.DockLeft);
        Does(menu, RackCadPlacementAction.Center);
        Assert.Equal(new ScreenRect(610, 166, 700, 700), palette.Rect);
        Does(menu, RackCadPlacementAction.LeftHalf);
        Does(menu, RackCadPlacementAction.Center);
        Assert.Equal(new ScreenRect(480, 0, 960, 1032), palette.Rect); // a half keeps the size it has
    }

    // ------------------------------------------------------------------ 10: docking

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DockingAndUndockingGivesTheFloatingGeometryBackAlsoWhenAutoHideAnchorsIt(bool autoHide)
    {
        var (palette, menu) = Desk(Main, Left);
        palette.AutoHide = autoHide;
        Assert.Equal(RackCadPlacementController.NotDockedText, Entry(menu, RackCadPlacementAction.Undock).BlockedReason);
        Does(menu, RackCadPlacementAction.DockRight);
        Assert.Equal("Acoplada a AutoCAD", menu.Describe().Where);
        Assert.True(Entry(menu, RackCadPlacementAction.Undock).IsEnabled);
        Does(menu, RackCadPlacementAction.DockLeft); // from one side to the other
        Does(menu, RackCadPlacementAction.Undock);
        Assert.Equal(Normal, palette.Rect);
        Assert.False(palette.Docked || palette.Anchored);
    }

    [Fact]
    public void DockingAMaximizedWindowTakesItsNormalWidthAndNotTheWholeScreen()
    {
        var (palette, menu) = Desk(Main);
        Does(menu, RackCadPlacementAction.Maximize);
        Does(menu, RackCadPlacementAction.DockRight);
        Assert.Equal(700, palette.Rect.Width);
        Assert.Equal(new[] { "place", "place", "dock right" }, palette.Gestures);
        Does(menu, RackCadPlacementAction.Undock);
        Assert.Equal(Normal, palette.Rect);

        var (restarted, menuRestarted) = At(Main.WorkArea, Main); // maximized since another session
        Does(menuRestarted, RackCadPlacementAction.DockLeft);
        Assert.Equal(600, restarted.Rect.Width);
    }

    [Theory]
    [InlineData(RackCadPlacementAction.MoveToMonitor)]
    [InlineData(RackCadPlacementAction.NextMonitor)]
    [InlineData(RackCadPlacementAction.Maximize)]
    [InlineData(RackCadPlacementAction.LeftHalf)]
    [InlineData(RackCadPlacementAction.RightHalf)]
    [InlineData(RackCadPlacementAction.Center)]
    [InlineData(RackCadPlacementAction.Restore)]
    [InlineData(RackCadPlacementAction.Undock)]
    [InlineData(RackCadPlacementAction.Reset)]
    public void AFloatingActionUndocksFirstAndThenPlaces(RackCadPlacementAction action)
    {
        var (palette, menu) = Desk(Main, Left);
        Does(menu, RackCadPlacementAction.DockRight);
        palette.Gestures.Clear();
        Does(menu, action, action == RackCadPlacementAction.MoveToMonitor ? "LEFT" : null);
        Assert.Equal(new[] { "float", "place" }, palette.Gestures);
        Assert.False(palette.Docked);
    }

    [Fact]
    public void AWindowAutoCadRestoredDockedFloatsCenteredWithTheSizeAutoCadKeeps()
    {
        var (palette, menu) = At(new ScreenRect(0, 0, 820, 640), Main, Left);
        palette.Docked = true;
        Does(menu, RackCadPlacementAction.Undock);
        Assert.Equal(new ScreenRect(550, 196, 820, 640), palette.Rect);

        var (full, menuFull) = At(new ScreenRect(0, 0, 1920, 1032), Main);
        full.Docked = true; // it was maximized before it was docked: that is not a normal size
        Does(menuFull, RackCadPlacementAction.Undock);
        Assert.Equal(new ScreenRect(660, 216, 600, 600), full.Rect);
    }

    [Theory]
    [InlineData(RackCadPlacementAction.Maximize)]
    [InlineData(RackCadPlacementAction.LeftHalf)]
    [InlineData(RackCadPlacementAction.RightHalf)]
    public void AWindowArrangedFromDockedCanBeRestoredThoughTheMenuNeverSawItFloating(RackCadPlacementAction action)
    {
        var (palette, menu) = At(new ScreenRect(0, 0, 600, 640), Main, Left); // the first time, AutoCAD shows it docked
        palette.Docked = true;
        Does(menu, action);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(new ScreenRect(660, 196, 600, 640), palette.Rect);
    }

    [Fact]
    public void GoingBackToNormalSpendsTheMemorySoAnOldPlaceNeverComesBack()
    {
        var (palette, menu) = Desk(Main, Left);
        Does(menu, RackCadPlacementAction.Maximize);
        Does(menu, RackCadPlacementAction.Restore);
        palette.Rect = palette.Rect with { Left = 40, Top = 60 }; // the user drags it: that is its place now
        Assert.Equal(RackCadPlacementController.AlreadyNormalText, Entry(menu, RackCadPlacementAction.Restore).BlockedReason);
        palette.Rect = new ScreenRect(-1500, 100, 640, 520); // then to the other monitor, and docks it by hand
        palette.Docked = true;
        Does(menu, RackCadPlacementAction.Undock);
        Assert.Equal((640, 520), (palette.Rect.Width, palette.Rect.Height));
        Assert.NotEqual((Normal.Left, Normal.Top), (palette.Rect.Left, palette.Rect.Top));
    }

    [Fact]
    public void AWindowUndockedResizedAndDockedAgainByHandFloatsWithItsNewSize()
    {
        var (palette, menu) = Desk(Main, Left);
        Does(menu, RackCadPlacementAction.DockRight); // the menu remembers 700 × 700
        palette.FloatedWith = new ScreenRect(-1500, 100, 640, 520);
        Does(menu, RackCadPlacementAction.Undock);
        Assert.Equal((640, 520), (palette.Rect.Width, palette.Rect.Height));

        Does(menu, RackCadPlacementAction.Maximize);
        palette.FloatedWith = palette.Rect; // docked by hand while maximized: that is not a size of the user
        palette.Docked = true;
        Does(menu, RackCadPlacementAction.Undock);
        Assert.Equal((640, 520), (palette.Rect.Width, palette.Rect.Height));
    }

    [Fact]
    public void MovingADockedWindowToAMonitorFloatsItThereWithItsNormalSize()
    {
        var (palette, menu) = Desk(Main, Left);
        Does(menu, RackCadPlacementAction.DockRight);
        Does(menu, RackCadPlacementAction.MoveToMonitor, "LEFT");
        Assert.Equal((700, 700), (palette.Rect.Width, palette.Rect.Height));
        Assert.Equal(0, RackCadPaletteLayout.IndexOf(palette.Rect, RackCadPaletteLayout.Ordered(palette.Monitors)));

        Does(menu, RackCadPlacementAction.DockRight); // AutoCAD is on the main one: from docked, also that one is a place to float
        Does(menu, RackCadPlacementAction.MoveToMonitor, "MAIN");
        Assert.False(palette.Docked);
        Assert.Equal((700, 700), (palette.Rect.Width, palette.Rect.Height));
    }

    // ------------------------------------------------------------------ 11: a monitor that is gone

    [Fact]
    public void RestoringOnAMonitorThatIsGoneBringsTheWindowToOneThatIsThere()
    {
        var (palette, menu) = At(new ScreenRect(-1700, 60, 700, 700), Main, Left);
        Does(menu, RackCadPlacementAction.Maximize);
        palette.Monitors.Remove(Left);
        palette.Rect = new ScreenRect(0, 0, 1536, 816); // Windows took it to the one that is left
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(new ScreenRect(80, 80, 700, 700), palette.Rect);
    }

    [Fact]
    public void AnEntryOfAMonitorThatIsGoneDoesNothingAndSaysIt()
    {
        var (palette, menu) = Desk(Main, Left, Portrait);
        palette.Monitors.Remove(Portrait);
        var result = menu.Run(RackCadPlacementAction.MoveToMonitor, "PORTRAIT");
        Assert.Equal((false, RackCadPlacementController.MonitorGoneText), (result.Done, result.Message));
        Assert.Empty(palette.Gestures);
    }

    [Fact]
    public void ResettingCentersTheDefaultSizeWhereTheWindowIsAndForgetsTheRest()
    {
        var (palette, menu) = At(new ScreenRect(5000, 4000, 700, 700), Main, Left); // its monitor is gone: the closest one
        Does(menu, RackCadPlacementAction.Reset);
        Assert.Equal(new ScreenRect(660, 216, 600, 600), palette.Rect);
        Does(menu, RackCadPlacementAction.MoveToMonitor, "LEFT");
        Does(menu, RackCadPlacementAction.Maximize);
        Does(menu, RackCadPlacementAction.Reset);
        Assert.Equal(new ScreenRect(-1536 + 468, 108, 600, 600), palette.Rect);
        Assert.Equal(RackCadPlacementController.AlreadyNormalText, Entry(menu, RackCadPlacementAction.Restore).BlockedReason); // nothing older is kept
    }

    // ------------------------------------------------------------------ 16: LOCKUI and «Allow Docking»

    [Theory]
    [InlineData(0, false, true, true)]
    [InlineData(1, false, true, true)] // toolbars and panels: not windows
    [InlineData(4, false, true, true)]
    [InlineData(2, false, true, false)] // docked windows locked: it still floats, but it does not dock
    [InlineData(8, false, false, false)]
    [InlineData(10, false, false, false)]
    [InlineData(2, true, false, false)] // docked and locked: nothing moves it
    [InlineData(8, true, false, true)] // it can change of side, but not float
    public void TheLockOfTheWindowsOfAutoCadIsRespected(int lockUi, bool docked, bool floats, bool docks)
    {
        var (palette, menu) = Desk(Main, Left);
        Does(menu, RackCadPlacementAction.Maximize); // there is a normal geometry to restore
        if (docked) Does(menu, RackCadPlacementAction.DockRight);
        palette.LockUi = lockUi;
        palette.Gestures.Clear();

        foreach (var option in menu.Describe().Options)
        {
            var isDock = option.Action is RackCadPlacementAction.DockLeft or RackCadPlacementAction.DockRight;
            if (option.Action == RackCadPlacementAction.Undock && !docked) continue;
            var free = option.IsCurrent && !docked ? RackCadPlacementController.AlreadyThereText : string.Empty;
            Assert.Equal((isDock ? docks : floats) ? free : RackCadPlacementController.LockedText, option.BlockedReason);
        }

        if (!floats)
        {
            Assert.Equal(RackCadPlacementController.LockedText, menu.Run(RackCadPlacementAction.Center).Message);
            Assert.Empty(palette.Gestures);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenAutoCadDoesNotGiveItsLockNothingMovesAndItIsSaid(bool docked)
    {
        var (palette, menu) = Desk(Main, Left);
        palette.LockUi = null;
        palette.Docked = docked;
        Assert.Equal(RackCadPlacementController.NoLockText, menu.Describe().Notice);
        Assert.DoesNotContain(menu.Describe().Options, o => o.IsEnabled);
        Assert.Equal(RackCadPlacementController.NoLockText, menu.Run(RackCadPlacementAction.Maximize).Message);
        Assert.Empty(palette.Gestures);
    }

    [Fact]
    public void WhenAutoCadDoesNotUndockItNoSizeIsWrittenAndTheNormalGeometryIsKept()
    {
        var (palette, menu) = Desk(Main, Left);
        Does(menu, RackCadPlacementAction.DockRight);
        palette.Stubborn = true;
        palette.Gestures.Clear();
        Assert.Equal(RackCadPlacementController.ElsewhereText, menu.Run(RackCadPlacementAction.Maximize).Message);
        Assert.Equal(new[] { "float" }, palette.Gestures); // a size on a docked palette would stretch it over the drawing
        palette.Stubborn = false;
        Does(menu, RackCadPlacementAction.Undock);
        Assert.Equal(Normal, palette.Rect);
    }

    [Fact]
    public void TheMonitorTheWindowIsWhollyInIsNotADestination()
    {
        var (palette, menu) = Desk(Main, Left);
        Assert.Equal(RackCadPlacementController.AlreadyThereText, menu.Run(RackCadPlacementAction.MoveToMonitor, "MAIN").Message);
        Assert.Empty(palette.Gestures);

        palette.Rect = new ScreenRect(-200, 100, 900, 800); // across both: it can go whole to either of them
        Does(menu, RackCadPlacementAction.MoveToMonitor, "MAIN");
        Assert.Equal(new ScreenRect(0, 100, 900, 800), palette.Rect);
    }

    // ------------------------------------------------------------------ what AutoCAD does not do is said

    [Fact]
    public void WhenAutoCadTakesTheCornerAndNotTheSizeTheResultSaysSoAndTheNormalGeometryIsKept()
    {
        var (palette, menu) = Desk(Main);
        palette.Tallest = 800;
        Assert.Equal(RackCadPlacementController.ElsewhereText, menu.Run(RackCadPlacementAction.Maximize).Message);
        Assert.Equal(new ScreenRect(0, 0, 1920, 800), palette.Rect);
        Assert.Equal(RackCadPlacementController.ElsewhereText, menu.Run(RackCadPlacementAction.Maximize).Message); // it is not taken for normal
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(Normal, palette.Rect);

        var (low, menuLow) = Desk(Main);
        low.Tallest = 1032;
        Does(menuLow, RackCadPlacementAction.Maximize);
        low.Tallest = 600;
        Assert.Equal(RackCadPlacementController.ElsewhereText, menuLow.Run(RackCadPlacementAction.Restore).Message);
        Assert.Equal((700, 600), (low.Rect.Width, low.Rect.Height)); // it is not a size of the user either
        low.Tallest = 1032;
        Does(menuLow, RackCadPlacementAction.Maximize);
        Does(menuLow, RackCadPlacementAction.Restore);
        Assert.Equal(Normal, low.Rect);

        var (small, menuSmall) = At(new ScreenRect(10, 10, 325, 326), Monitor("TINY", 0, 0, 500, 900, primary: true));
        Does(menuSmall, RackCadPlacementAction.LeftHalf); // 300 asked, and the minimum of AutoCAD, with its frame, is 325
        Assert.Equal(325, small.Rect.Width);
    }

    [Fact]
    public void WhenAutoCadLeavesItOutOfReachItIsBroughtBackAndTheResultSaysSo()
    {
        var (palette, menu) = Desk(Main);
        Does(menu, RackCadPlacementAction.DockRight);
        palette.LandsAt = (5000, 4000);
        Assert.Equal(RackCadPlacementController.ElsewhereText, menu.Run(RackCadPlacementAction.Maximize).Message);
        Assert.Equal((80, 80), (Math.Max(palette.Rect.Left, 80), Math.Max(palette.Rect.Top, 80)));
        Assert.True(palette.Rect.Right <= Main.WorkArea.Right + 1 && palette.Rect.Bottom <= Main.WorkArea.Bottom + 1, palette.Rect.ToString());

        (palette, menu) = At(new ScreenRect(2000, 0, 700, 700), Main, Portrait);
        palette.LandsAt = (5000, 4000);
        Assert.Equal(RackCadPlacementController.ElsewhereText, menu.Run(RackCadPlacementAction.LeftHalf).Message);
        Assert.Equal((540, 1032), (palette.Rect.Width, palette.Rect.Height)); // cut to the main monitor: neither is this a size of the user
        Does(menu, RackCadPlacementAction.Maximize);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal((700, 700), (palette.Rect.Width, palette.Rect.Height));
    }

    [Fact]
    public void WhenAutoCadDoesNotMoveItItIsStillTheWindowOfTheUser()
    {
        var (palette, menu) = Desk(Main);
        palette.Stubborn = true;
        Assert.Equal(RackCadPlacementController.ElsewhereText, menu.Run(RackCadPlacementAction.Maximize).Message);
        palette.Stubborn = false;
        var dragged = palette.Rect = palette.Rect with { Left = 520 };
        Does(menu, RackCadPlacementAction.Maximize);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(dragged, palette.Rect);
    }

    [Fact]
    public void AMaximizedWindowIsStillSoWhenTheTaskbarChangesAndItIsNotTakenForNormal()
    {
        var (palette, menu) = Desk(Main);
        Does(menu, RackCadPlacementAction.Maximize);
        palette.Monitors[0] = Monitor("MAIN", 0, 0, 1920, 1080, primary: true, taskbar: 0); // the taskbar hides itself
        Assert.Equal("Maximizada en Monitor 1 (principal)", menu.Describe().Where);
        Does(menu, RackCadPlacementAction.Maximize);
        Assert.Equal(new ScreenRect(0, 0, 1920, 1080), palette.Rect);
        Does(menu, RackCadPlacementAction.Restore);
        Assert.Equal(Normal, palette.Rect);
    }

    [Fact]
    public void WhenAutoCadDoesNotDoItTheResultSaysSo()
    {
        var (palette, menu) = Desk(Main);
        palette.Stubborn = true;
        Assert.Equal((false, RackCadPlacementController.ElsewhereText), Pair(menu.Run(RackCadPlacementAction.Maximize)));
        Assert.Equal((false, RackCadPlacementController.NotDockedNowText), Pair(menu.Run(RackCadPlacementAction.DockLeft)));
        palette.NoReading = true;
        Assert.Equal((false, RackCadPlacementController.NoReadingText), Pair(menu.Run(RackCadPlacementAction.Center)));
        Assert.Empty(menu.Describe().Options);
        Assert.Equal(RackCadPlacementController.NoReadingText, menu.Describe().Notice);

        static (bool, string) Pair(RackCadPlacementResult result) => (result.Done, result.Message);
    }

    // ------------------------------------------------------------------ the frame of the palette

    [Theory]
    [InlineData(700, 700, 669, 688, 1)] // measured: a border of 6 and a title bar of 19
    [InlineData(875, 875, 836, 860, 1.25)]
    [InlineData(1400, 1400, 1338, 1376, 2)]
    public void AWindowALittleLargerThanTheContentIsThePalette(int width, int height, double contentWidth, double contentHeight, double scale)
        => Assert.True(RackCadPaletteLayout.IsFrameOf(new ScreenRect(-1920, 0, width, height), contentWidth, contentHeight, scale));

    [Theory]
    [InlineData(22, 618)] // measured: rolled up by «Auto-hide», the window is the strip and the content keeps its size
    [InlineData(0, 0)]
    [InlineData(900, 700)]
    [InlineData(640, 900)]
    public void AReadingThatDoesNotMatchTheFrameOfAPaletteIsNotUsed(int width, int height)
        => Assert.False(RackCadPaletteLayout.IsFrameOf(new ScreenRect(3, 3, width, height), 609, 608, 1));

    // ------------------------------------------------------------------ H175: the window that is shown again

    private static ScreenRect? Kept(ScreenRect palette, bool titleAtLeft, params RackCadMonitor[] monitors)
        => RackCadPalettePlacement.KeepOnScreen(palette, titleAtLeft, 1, monitors);

    [Theory]
    [InlineData(1800, 50, 900, 900)] // 120 of its width is seen
    [InlineData(1801, 50, 900, 900)]
    [InlineData(100, 1000, 900, 900)] // 32 of its height
    [InlineData(1800, 1000, 900, 900)] // a corner of 120 × 32: 0.5 % of it
    [InlineData(-780, 50, 900, 900)]
    [InlineData(100, -850, 900, 900)]
    public void AnAlmostLostWindowComesBackWhateverSideItsTitleBarIs(int left, int top, int width, int height)
    {
        foreach (var titleAtLeft in new[] { true, false })
            Assert.Equal(new ScreenRect(80, 80, width, height), Kept(new ScreenRect(left, top, width, height), titleAtLeft, Main));
    }

    [Theory]
    [InlineData(-450, 60, 900, 700)] // half in each
    [InlineData(-1900, 0, 2400, 900)] // larger than either of them, and seen whole
    [InlineData(-1800, 100, 1700, 900)]
    public void AWindowSharedByTwoMonitorsStaysWhereTheUserPutIt(int left, int top, int width, int height)
    {
        var wide = Monitor("WIDE", -1920, 0, 1920, 1080);
        foreach (var titleAtLeft in new[] { true, false })
            Assert.Null(Kept(new ScreenRect(left, top, width, height), titleAtLeft, Main, wide));
    }

    [Fact]
    public void AWindowSharedWithAShorterMonitorStaysThoughAStripOfItIsNotSeen()
    {
        var beside = Monitor("BESIDE", -1536, 0, 1536, 864); // its lower edge hides a strip of the window
        foreach (var titleAtLeft in new[] { true, false })
            Assert.Null(Kept(new ScreenRect(-1200, 60, 2400, 900), titleAtLeft, Main, beside));
    }

    [Fact]
    public void AWindowSharedWithTheMonitorAtTheLeftStaysAndOneFarFromAllComesBack()
    {
        foreach (var titleAtLeft in new[] { true, false })
        {
            Assert.Null(Kept(new ScreenRect(-200, 100, 900, 700), titleAtLeft, Main, Left));
            Assert.Null(Kept(new ScreenRect(-900, 60, 1200, 700), titleAtLeft, Main, Left));
            Assert.Null(Kept(new ScreenRect(-300, 50, 2100, 700), titleAtLeft, Main, Left)); // larger than the main one, and shared
            Assert.Equal(new ScreenRect(80, 80, 900, 800), Kept(new ScreenRect(-9000, 100, 900, 800), titleAtLeft, Main, Left));
        }
    }

    [Fact]
    public void AWindowSharedByTwoMonitorsWithASmallPieceInEachStays()
    {
        var beside = Monitor("BESIDE", 1920, 0, 1920, 1080); // 280 in one and 280 in the other: 560 together
        foreach (var titleAtLeft in new[] { true, false })
            Assert.Null(Kept(new ScreenRect(1640, 500, 560, 600), titleAtLeft, Main, beside));
    }

    [Theory]
    [InlineData(-18, -600, 900, 1000)] // almost all of its title bar is off, and its header too
    [InlineData(-19, 0, 1900, 1000)] // 99 % of it is seen, and not its title bar
    public void AWindowWithoutItsTitleBarComesBackHoweverMuchOfItIsSeen(int left, int top, int width, int height)
    {
        Assert.NotNull(Kept(new ScreenRect(left, top, width, height), titleAtLeft: true, Main));
        Assert.Null(Kept(new ScreenRect(-6, 100, width, 800), titleAtLeft: true, Main)); // only its border is off
    }

    [Fact]
    public void AWindowPartlyOffStaysOnlyWhileItsTitleBarAndAUsablePieceAreSeen()
    {
        Assert.Null(Kept(new ScreenRect(1500, 100, 900, 700), titleAtLeft: true, Main)); // 420 seen, with the title bar
        Assert.Equal(new ScreenRect(80, 80, 900, 700), Kept(new ScreenRect(1500, 100, 900, 700), titleAtLeft: false, Main)); // the title bar is off
        Assert.Null(Kept(new ScreenRect(-480, 100, 900, 700), titleAtLeft: false, Main));
        Assert.Null(Kept(new ScreenRect(100, 600, 900, 900), titleAtLeft: true, Main)); // its bottom below the screen
    }

    [Fact]
    public void AWindowLargerThanTheOnlyMonitorItTouchesIsCutInsideItHoweverLittleIsSeen()
    {
        foreach (var titleAtLeft in new[] { true, false })
        {
            Assert.Equal(new ScreenRect(-1536, 100, 1536, 600), Kept(new ScreenRect(-2916, 100, 1600, 600), titleAtLeft, Main, Left)); // 220 seen
            Assert.Equal(new ScreenRect(80, 32, 900, 1000), Kept(new ScreenRect(-200, 900, 900, 1000), titleAtLeft, Main)); // it fits: to the main one
        }
    }

    [Fact]
    public void TheRuleFollowsTheScaling()
    {
        Assert.Null(RackCadPalettePlacement.KeepOnScreen(new ScreenRect(1570, 100, 900, 700), true, 1, new[] { Main })); // 350 seen
        Assert.NotNull(RackCadPalettePlacement.KeepOnScreen(new ScreenRect(1570, 100, 900, 700), true, 1.5, new[] { Main })); // 450 are needed
    }
}
