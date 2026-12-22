#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Views.Placement;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests;

// I-90 (V11 of the audit of parity A): «Colocación» of the panel «Insertar vista…», manual (the default) or automatic. Pure: the rule of
// the row (RackViewRowLayout), the order the panel hands over (RackViewInsertOrder) and the requests of the doors. The panel is tested in
// RackCad.UI.Tests (I90PlacementPanelTests); the Plugin, which no suite loads, by guards of its source.
public class I90PlacementTests
{
    private const double Gap = RackViewRowLayout.Gap;

    // A frontal 300 wide, 200 high, with a dimension 30 to the left of its origin and 40 under its floor (as the blocks are measured).
    private static readonly RackViewBox Frontal = new(-30, -40, 270, 200);

    // A plan 500 wide, 160 deep, its origin at its lower left corner.
    private static readonly RackViewBox Plan = new(0, 0, 500, 160);

    // A lateral 120 wide, 210 high.
    private static readonly RackViewBox Lateral = new(-10, -40, 110, 210);

    private static RackViewRowLayout Started(double x, double y, double z, RackViewBox? first, params RackViewBox[] obstacles)
    {
        var row = new RackViewRowLayout();
        row.Start(x, y, z, first, obstacles);
        return row;
    }

    // ------------------------------------------------------------------ the rule of the row

    [Fact]
    public void TheNextViewGoesToTheRightOfTheFirstOneAtTheGapFromItsRealEdgeAndOnItsGround()
    {
        var row = Started(1000, 500, 7, Frontal);
        var step = row.Next(Plan);

        Assert.True(step.CanPlace, step.Reason);
        // The right edge of the frontal is 1000 + 270; the left edge of the plan (0 from its origin) is Gap beyond it.
        Assert.Equal(1000 + 270 + Gap, step.X, 9);
        Assert.Equal(500, step.Y, 9); // the ground of the first one
        Assert.Equal(7, step.Z, 9); // the Z of the first point
    }

    [Fact]
    public void EveryViewIsPlacedWithItsOwnMeasureSoTheGapIsTheSameWhateverTheirWidthsAndNoneOverlaps()
    {
        var row = Started(0, 0, 0, Frontal);
        var placed = new List<RackViewBox> { Frontal };
        foreach (var view in new[] { Lateral, Plan, Lateral, Frontal })
        {
            var step = row.Next(view);
            Assert.True(step.CanPlace, step.Reason);
            row.Placed(step.X, step.Y, view);
            var world = view.Offset(step.X, step.Y);
            Assert.Equal(placed[^1].MaxX + Gap, world.MinX, 9); // the real edge, never an assumed width
            Assert.Equal(0, step.Y, 9);
            placed.Add(world);
        }

        for (var i = 0; i < placed.Count; i++)
            for (var j = i + 1; j < placed.Count; j++)
                Assert.False(placed[i].Overlaps(placed[j], Gap - 1e-6), "Las vistas " + i + " y " + j + " se acercan a menos de la separación.");
    }

    [Fact]
    public void AViewOfTheDrawingInThePathPushesTheViewPastItAndAChainOfThemToo()
    {
        // Two views of the drawing, one after the other, right where the next view of the row would go.
        var first = new RackViewBox(400, -100, 700, 300);
        var second = new RackViewBox(700 + Gap + 10, 0, 1200, 100);
        var row = Started(0, 0, 0, Frontal, first, second);

        var step = row.Next(Plan);
        Assert.True(step.CanPlace, step.Reason);
        var world = Plan.Offset(step.X, step.Y);
        Assert.False(world.Overlaps(first, Gap - 1e-6));
        Assert.False(world.Overlaps(second, Gap - 1e-6));
        Assert.Equal(1200 + Gap, world.MinX, 9);
    }

    [Fact]
    public void AViewOfTheDrawingThatIsNotInThePathMovesNothing()
    {
        var above = new RackViewBox(0, 1000, 5000, 1200); // far above the row
        var row = Started(0, 0, 0, Frontal, above);
        var step = row.Next(Plan);
        Assert.Equal(270 + Gap, step.X, 9);
    }

    [Fact]
    public void TwoBoxesExactlyAGapApartDoNotOverlapAndNearerOnesDo()
    {
        var a = new RackViewBox(0, 0, 100, 100);
        Assert.False(a.Overlaps(new RackViewBox(100 + Gap, 0, 300, 100), Gap));
        Assert.True(a.Overlaps(new RackViewBox(100 + Gap - 0.001, 0, 300, 100), Gap));
        Assert.True(a.Overlaps(new RackViewBox(50, 50, 60, 60), 0));
    }

    [Theory]
    [InlineData(double.NaN, 0, 10, 10)]
    [InlineData(0, 0, double.PositiveInfinity, 10)]
    [InlineData(10, 0, 0, 10)] // inverted
    public void ABoxThatCannotBeMeasuredIsNeverGuessedTheStepIsRefusedWithItsReason(double minX, double minY, double maxX, double maxY)
    {
        var row = Started(0, 0, 0, Frontal);
        var step = row.Next(new RackViewBox(minX, minY, maxX, maxY));
        Assert.False(step.CanPlace);
        Assert.Equal(RackViewRowLayout.UnmeasuredReason, step.Reason);

        var none = row.Next(null);
        Assert.False(none.CanPlace);
        Assert.Equal(RackViewRowLayout.UnmeasuredReason, none.Reason);
    }

    [Fact]
    public void AfterAViewTheUserPlacedBecauseItCouldNotBeMeasuredTheRowStopsForGood()
    {
        var row = Started(0, 0, 0, Frontal);
        Assert.False(row.Next(null).CanPlace);
        row.Placed(0, 0, null); // the user placed it with the jig: the row does not know where it ends

        var next = row.Next(Plan);
        Assert.False(next.CanPlace);
        Assert.Equal(RackViewRowLayout.AfterUnmeasuredReason, next.Reason);
        row.Placed(0, 0, Plan); // even a measured one does not restart it
        Assert.False(row.Next(Plan).CanPlace);
    }

    [Fact]
    public void AFirstViewThatCannotBeMeasuredStopsTheRowBeforeTheSecond()
    {
        var row = Started(0, 0, 0, null);
        var step = row.Next(Plan);
        Assert.False(step.CanPlace);
        Assert.Equal(RackViewRowLayout.FirstUnmeasuredReason, step.Reason);
    }

    [Fact]
    public void ADrawingWhoseViewsCouldNotBeReadStopsTheRowBeforeTheSecond()
    {
        var row = new RackViewRowLayout();
        row.Start(0, 0, 0, Frontal, null!); // the Plugin answers null when it could not read the drawing
        Assert.True(row.HasStart);
        var step = row.Next(Plan);
        Assert.False(step.CanPlace);
        Assert.Equal(RackViewRowLayout.DrawingUnreadReason, step.Reason);
        Assert.Empty(row.Obstacles); // nothing guessed
    }

    [Fact]
    public void AnInvalidBoxOfTheDrawingIsNotAnObstacle()
    {
        var row = Started(0, 0, 0, Frontal, new RackViewBox(double.NaN, 0, 1, 1));
        Assert.Single(row.Obstacles); // only the first view of the row
    }

    [Fact]
    public void TheRowAsksToBeStartedOnceAndBeforeItsSteps()
    {
        var row = new RackViewRowLayout();
        Assert.Throws<InvalidOperationException>(() => row.Next(Plan));
        Assert.Throws<InvalidOperationException>(() => row.Placed(0, 0, Plan));
        row.Start(0, 0, 0, Frontal, Array.Empty<RackViewBox>());
        Assert.Throws<InvalidOperationException>(() => row.Start(0, 0, 0, Frontal, Array.Empty<RackViewBox>()));
    }

    [Fact]
    public void TheGapIsTheOneOfTheMezzanineSoTheRowsOfEverySystemReadTheSame()
        => Assert.Equal(MezzanineViews.Gap, RackViewRowLayout.Gap);

    // ------------------------------------------------------------------ the order of the panel and the requests of the doors

    private static readonly RackViewAddress Planta = RackViewAddress.Whole(DimensionViewKind.Planta);
    private static readonly RackViewAddress[] Two = { RackViewAddress.Fondo(0), Planta };

    [Fact]
    public void TheOrderIsTheListOfTheViewsInTheirOrderWithItsPlacement()
    {
        var order = new RackViewInsertOrder(Two, RackViewPlacementMode.Automatic);
        Assert.Equal(Two, order.ToArray());
        Assert.Equal(2, order.Count);
        Assert.Equal(Planta, order[1]);
        Assert.Equal(RackViewPlacementMode.Automatic, order.Placement);
        Assert.Throws<ArgumentNullException>(() => new RackViewInsertOrder(null!, RackViewPlacementMode.Manual));
    }

    [Fact]
    public void OnlyAnAutomaticOrderOfTwoViewsOrMoreIsPlacedAutomaticallyEveryOtherListByHand()
    {
        Assert.Equal(RackViewPlacementMode.Automatic, RackViewInsertOrder.PlacementOf(new RackViewInsertOrder(Two, RackViewPlacementMode.Automatic)));
        Assert.Equal(RackViewPlacementMode.Manual, RackViewInsertOrder.PlacementOf(new RackViewInsertOrder(Two, RackViewPlacementMode.Manual)));
        Assert.Equal(RackViewPlacementMode.Manual, RackViewInsertOrder.PlacementOf(new RackViewInsertOrder(new[] { Planta }, RackViewPlacementMode.Automatic)));
        Assert.Equal(RackViewPlacementMode.Manual, RackViewInsertOrder.PlacementOf(Two)); // a plain list: the classic editor, a test
        Assert.Equal(RackViewPlacementMode.Manual, RackViewInsertOrder.PlacementOf(null!));
    }

    [Fact]
    public void EveryRequestOfADoorIsManualByDefaultAndKeepsItsPlacementInTheCopiesTheDoorsMake()
    {
        Assert.Equal(RackViewPlacementMode.Manual, default(RackViewPlacementMode));
        var dynamic = new RackDoorWrite(1, new SessionId(1), "R", "N", null!, null!, Two);
        var selective = new SelectiveDoorWrite(1, new SessionId(1), "R", "N", null!, null!, null!, Two);
        var pushBack = new PushBackDoorWrite(1, new SessionId(1), "R", "N", null!, null!, Two);
        var cantilever = new CantileverDoorWrite(1, new SessionId(1), "R", "N", null!, null!, "{}", Two);
        var cabecera = new CabeceraDoorWrite(1, new SessionId(1), "R", "N", null!, Two);
        Assert.All(new[] { dynamic.Placement, selective.Placement, pushBack.Placement, cantilever.Placement, cabecera.Placement },
            p => Assert.Equal(RackViewPlacementMode.Manual, p));

        // The doors copy the request with «with» (the rack trimmed, their own list of views): the placement goes with it.
        const RackViewPlacementMode auto = RackViewPlacementMode.Automatic;
        Assert.Equal(auto, ((selective with { Placement = auto }) with { RackId = "R2", InsertViews = Two.ToList() }).Placement);
        Assert.Equal(auto, ((pushBack with { Placement = auto }) with { RackId = "R2", InsertViews = Two.ToList() }).Placement);
        Assert.Equal(auto, ((cantilever with { Placement = auto }) with { RackId = "R2", InsertViews = Two.ToList() }).Placement);
        Assert.Equal(auto, ((cabecera with { Placement = auto }) with { RackId = "R2", InsertViews = Two.ToList() }).Placement);
        Assert.Equal(auto, (dynamic with { Placement = auto }).Placement);
    }

    // ------------------------------------------------------------------ the Plugin (guards of its source: no suite loads AutoCAD)

    /// <summary>
    /// Every insertion of the window (its existing views and a new rack) hands the placer of the request to the drawing half; the Cama has one
    /// view only and no placer.
    /// </summary>
    [Theory]
    [InlineData("RackCadRackDoorCommands.cs", "pending.Placement", 2)] // Dinámico: «Insertar vista…» and a new one
    [InlineData("RackCadRackDoorCommands.cs", "write.Placement", 2)] // Selectivo: «Insertar vista…» and a new one
    [InlineData("RackCadPushBackDoorCommands.cs", "write.Placement", 2)]
    [InlineData("RackCadCantileverDoorCommands.cs", "write.Placement", 2)]
    [InlineData("RackCadCabeceraDoorCommands.cs", "pending.Write.Placement", 1)] // «Insertar vista…»
    [InlineData("RackCadCabeceraDoorCommands.cs", "write.Placement", 1)] // a new one
    public void EveryInsertionOfTheWindowHandsThePlacementItWasAsked(string file, string placement, int count)
        => Assert.Equal(count, Count(Source("VentanaRackCad", file), "RackViewRowPlacer.For(" + placement + ")"));

    [Fact]
    public void TheCamaHasOneViewAndNoPlacer()
        => Assert.DoesNotContain("RackViewRowPlacer", Source("VentanaRackCad", "RackCadCamaDoorCommands.cs"), StringComparison.Ordinal);

    /// <summary>The Dinámico waits in a record of its own: the placement is copied into the request of «Insertar vista…» and of a new one.</summary>
    [Fact]
    public void TheWaitingRequestOfADinamicoCarriesThePlacement()
    {
        var code = Source("VentanaRackCad", "RackCadRackDoorPort.cs");
        Assert.Equal(2, Count(code, "Placement: write.Placement"));
        Assert.Contains("RackViewPlacementMode Placement = RackCad.Application.Views.Placement.RackViewPlacementMode.Manual", code, StringComparison.Ordinal);
    }

    /// <summary>
    /// The placer reaches the placement of every view of every system, and only as an argument that is null by default: the classic editor
    /// (RACKEDITAR, RACKNUEVO, the library) keeps the jig of every view.
    /// </summary>
    [Fact]
    public void ThePlacerGoesDownAsAnArgumentNullByDefaultAndTheClassicCallersDoNotPassIt()
    {
        var placement = Source("Views", "RackViewPlacement.cs");
        Assert.Equal(5, Count(placement, "RackViewRowPlacer row = null) // I-90 (V11): row"));
        Assert.Equal(2, Count(placement, "row != null ? row.Place(document, definition.Handle,"));

        var products = Source("Views", "RackViewBatchProducts.cs");
        Assert.Equal(5, Count(products, "RackViewRowPlacer row = null) // I-90 (V11)"));
        Assert.Equal(5, Count(products, "regen: false, row: row)"));

        foreach (var (file, call) in new[]
                 {
                     ("RackMenuCommands.cs", "DispatchInsertion(document, menu.InsertionRequest);"),
                     ("RackMenuCommands.cs", "DispatchInsertion(document, host.Result as RackInsertionRequest);"),
                     ("RackBibliotecaCommands.cs", "DispatchInsertion(document, host.Result as RackInsertionRequest);"),
                     ("RackDinamicoCommands.cs", "ApplyDynamicEdit(document, blockId, embed, project, window);"),
                     ("RackCantileverCommands.cs", "ApplyCantileverEdit(document, blockId, embed, project, window);"),
                     ("RackSelectivoCommands.cs", "InsertSelectiveViews(document, blockId, embed, saved, registry, window, window.InsertionRequest.Views);"),
                     ("RackCabeceraCommands.cs", "ApplyCabeceraInsert(document, blockId, embed, project, config, id, name, window.InsertViews);"),
                 })
            Assert.Contains(call, Source(null, file), StringComparison.Ordinal);

        var menu = Source(null, "RackMenuCommands.cs");
        Assert.Equal(5, Regex.Matches(menu, @", row\);").Count); // the five systems with views of a new rack; the Cama places one
    }

    /// <summary>No state of the placement outlives its command: the placer is made per request and holds no static field.</summary>
    [Fact]
    public void ThePlacerHasNoGlobalState()
    {
        var code = Source("Views", "RackViewRowPlacer.cs");
        // A static member that is not a method (no parenthesis on its line) would be state that outlives the command.
        Assert.DoesNotContain(code.Split('\n'), line => Regex.IsMatch(line, @"^\s*(private|internal|public|protected)?\s*static\s") && !line.Contains('('));
        Assert.DoesNotContain("ThreadStatic", code, StringComparison.Ordinal);
        Assert.DoesNotContain("GetSystemVariable", code, StringComparison.Ordinal);
        Assert.DoesNotContain("SetSystemVariable", code, StringComparison.Ordinal);
    }

    private static string Source(string? folder, string file)
        => File.ReadAllText(folder == null
            ? Path.Combine(RepoRoot(), "src", "RackCad.Plugin", file)
            : Path.Combine(RepoRoot(), "src", "RackCad.Plugin", folder, file));

    private static int Count(string text, string part)
    {
        var n = 0;
        for (var i = text.IndexOf(part, StringComparison.Ordinal); i >= 0; i = text.IndexOf(part, i + part.Length, StringComparison.Ordinal)) n++;
        return n;
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "RackCad.sln"))) dir = dir.Parent;
        Assert.True(dir != null, "No se encontró la raíz del repositorio.");
        return dir!.FullName;
    }
}
