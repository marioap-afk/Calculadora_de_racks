#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Views.Batch;
using RackCad.Application.Views.Preparation;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests;

// I-90: the selection and insertion of views of the RackCad window made the same for every system (audit of parity A, V01 to V16).
// Pure: no WPF, no AutoCAD. The panel and its texts are tested in RackCad.UI.Tests (I90InsertPanelTests).
public class I90ViewInsertTests
{
    private static readonly RackViewAddress Planta = RackViewAddress.Whole(DimensionViewKind.Planta);

    private static RackViewInsertOption O(string label, RackViewAddress address) => new(label, address);

    // A Selectivo of one fondo (two sides) and three posts.
    private static RackViewInsertChoice Selective() => new(RackSystemKind.SelectiveRack, new[]
    {
        O("Frontal · fondo 1 · lado izquierdo", RackViewAddress.Fondo(0)),
        O("Frontal · fondo 1 · lado derecho", RackViewAddress.Fondo(0, RackFondoSide.Right)),
        O("Lateral · poste 1", RackViewAddress.Post(0)),
        O("Lateral · poste 2", RackViewAddress.Post(1)),
        O("Lateral · poste 3", RackViewAddress.Post(2)),
        O("Planta", Planta),
    });

    // ------------------------------------------------------------------ A-1: the cancellation of a batch on a rack of the drawing

    /// <summary>A port that places until it is told to cancel (Esc) at a given view.</summary>
    private sealed class CancellingPort : IRackViewBatchPort<string>
    {
        public int CancelAt { get; init; } = -1;
        public List<RackViewAddress> Placed { get; } = new();

        public bool TryAcceptVariant(RackViewBatchItem requested, out RackViewBatchItem accepted, out string diagnostic)
        {
            accepted = requested;
            diagnostic = string.Empty;
            return true;
        }

        public RackViewBatchGateResult CheckSiblingGate(RackViewBatchRequest request) => RackViewBatchGateResult.Accept();

        public RackViewBatchPreparation<string> Prepare(RackViewBatchItem item) => RackViewBatchPreparation<string>.Success(item.Address.ToString());

        public RackViewBatchRedrawResult RedrawExisting(IReadOnlyList<string> prepared) => RackViewBatchRedrawResult.Applied();

        public RackViewBatchPlacementResult Place(RackViewBatchItem item, string prepared)
        {
            if (Placed.Count == CancelAt) return RackViewBatchPlacementResult.Cancelled();
            Placed.Add(item.Address);
            return RackViewBatchPlacementResult.Placed();
        }
    }

    [Fact]
    public void AnEscAtTheSecondPointOfAnExistingRackKeepsTheFirstViewPlacedAndTheAnswerSaysHowManyOfTheViewsAsked()
    {
        // The reproduction of A-1: three views asked for a rack of the drawing, Esc at the second point.
        var views = new[] { RackViewAddress.Fondo(0), RackViewAddress.Post(0), Planta };
        var request = new RackViewBatchRequest(RackProductSourceKind.ExistingRack, RackSystemKind.SelectiveRack,
            views.Select(v => new RackViewBatchItem("SEL-1", v)).ToList());
        var port = new CancellingPort { CancelAt = 1 };
        var plan = RackViewBatchPlan<string>.Execute(request, port);

        Assert.Equal(RackViewBatchOutcome.PLACEMENT_CANCELLED_PARTIAL_BATCH, plan.Outcome);
        Assert.Equal(RackViewBatchRedrawState.REDRAW_APPLIED, plan.Report.RedrawState);
        Assert.Equal(1, plan.Report.PlacedCount); // one view placed: not «ninguna nueva»
        Assert.Equal(new[] { RackViewAddress.Fondo(0) }, port.Placed);

        // What the window answers: the count of the door, and now the views asked and not placed. It promises no rollback.
        var answer = RackViewInsertPartial.Tell(
            RackDoorRules.AnswerForInsert(1, "SEL-1", 2, 0, plan.Report.PlacedCount), plan.Report.RequestedCount, plan.Report.PlacedCount);
        Assert.True(answer.Written);
        Assert.Equal("AutoCAD redibujó 2 vistas del rack con el borrador e insertó 1 vista nueva. Se colocaron 1 de las 3 vistas pedidas: la colocación "
                     + "se canceló o se detuvo antes de las demás, que no se insertaron. Las ya colocadas se quedan en el dibujo, enlazadas al rack.",
            answer.Message);
        Assert.DoesNotContain("deshac", answer.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheAnswerOfAFullOrAnEmptyBatchDoesNotChangeAndANewRackSaysItToo()
    {
        var full = RackDoorRules.AnswerForInsert(1, "R", 1, 0, 3);
        Assert.Same(full, RackViewInsertPartial.Tell(full, 3, 3));
        var none = RackDoorRules.AnswerForInsert(1, "R", 1, 0, 0);
        Assert.Same(none, RackViewInsertPartial.Tell(none, 3, 0)); // it already says «no insertó ninguna vista nueva»
        Assert.Null(RackViewInsertPartial.Tell(null!, 3, 1));

        var newRack = RackViewInsertPartial.Tell(RackDoorRules.AnswerForNewRack(1, "R", 2, "Selectivo 1"), 3, 2);
        Assert.True(newRack.Written);
        Assert.Equal("Selectivo 1", newRack.Name);
        Assert.StartsWith("AutoCAD insertó el rack nuevo «Selectivo 1» con 2 vistas.", newRack.Message, StringComparison.Ordinal);
        Assert.EndsWith("Se colocaron 2 de las 3 vistas pedidas: la colocación se canceló o se detuvo antes de las demás, que no se insertaron. "
                        + "Las ya colocadas se quedan en el dibujo, enlazadas al rack.", newRack.Message, StringComparison.Ordinal);
    }

    /// <summary>Every insertion of the window answers through <see cref="RackViewInsertPartial.Tell"/> (a source guard: no suite loads the Plugin).</summary>
    [Theory]
    [InlineData("RackCadRackDoorCommands.cs", 5)]
    [InlineData("RackCadPushBackDoorCommands.cs", 2)]
    [InlineData("RackCadCantileverDoorCommands.cs", 2)]
    [InlineData("RackCadCabeceraDoorCommands.cs", 2)]
    public void EveryInsertionOfTheWindowSaysWhenTheBatchWasPartial(string file, int insertions)
    {
        var code = File.ReadAllText(Path.Combine(RepoRoot(), "src", "RackCad.Plugin", "VentanaRackCad", file));
        var answers = new[] { "AnswerForInsert(", "AnswerForNewRack(", "AnswerForNewCabecera(" }.Sum(a => Count(code, a));
        Assert.Equal(insertions, answers);
        Assert.Equal(insertions, Count(code, "RackViewInsertPartial.Tell("));
    }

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

    // ------------------------------------------------------------------ V03: by group, all and none

    [Fact]
    public void AGroupIsMarkedAtTheEndInItsNaturalOrderAndUnmarkedWithoutTouchingTheOthers()
    {
        var choice = Selective();
        Assert.True(choice.Mark(Planta));
        Assert.True(choice.CanMarkGroup(RackViewInsertGroup.Frontal));
        Assert.True(choice.MarkGroup(RackViewInsertGroup.Frontal));
        Assert.Equal(new[] { Planta, RackViewAddress.Fondo(0), RackViewAddress.Fondo(0, RackFondoSide.Right) }, choice.ToInsert.ToArray());
        Assert.False(choice.CanMarkGroup(RackViewInsertGroup.Frontal));
        Assert.False(choice.MarkGroup(RackViewInsertGroup.Frontal)); // nothing left: it reports it
        Assert.True(choice.AnyMarkedIn(RackViewInsertGroup.Frontal));

        Assert.True(choice.UnmarkGroup(RackViewInsertGroup.Frontal));
        Assert.Equal(new[] { Planta }, choice.ToInsert.ToArray());
        Assert.False(choice.UnmarkGroup(RackViewInsertGroup.Lateral));

        Assert.True(choice.MarkAll());
        Assert.Equal(6, choice.InsertCount);
        Assert.Equal(Planta, choice.ToInsert[0]); // what was marked keeps its place
        Assert.False(choice.CanMarkAll);
        Assert.False(choice.MarkAll());
        Assert.True(choice.UnmarkAll());
        Assert.True(choice.IsEmpty);
        Assert.False(choice.UnmarkAll());
    }

    [Fact]
    public void NoneOfAGroupAlsoTakesOutAViewTheDraftLost()
    {
        var choice = Selective();
        choice.Mark(RackViewAddress.Post(2));
        choice.Follow(choice.Options.Where(o => !o.Address.Equals(RackViewAddress.Post(2))).ToList()); // one front less
        Assert.True(choice.HasGone);
        Assert.True(choice.UnmarkGroup(RackViewInsertGroup.Lateral));
        Assert.False(choice.HasGone);
    }

    // ------------------------------------------------------------------ V10: only the missing ones, when the drawing is known

    [Fact]
    public void OnlyTheMissingOnesNeedsTheDrawingByAddressAndThenNeverMarksAViewItHas()
    {
        var choice = Selective();
        Assert.False(choice.KnowsDrawing);
        Assert.False(choice.SetOnlyMissing(true)); // it does not know: it cannot be honoured
        Assert.False(choice.OnlyMissing);
        Assert.Empty(choice.Missing);

        choice.Mark(Planta);
        choice.Mark(RackViewAddress.Post(1));
        choice.Know(new[] { Planta, RackViewAddress.Fondo(0) });
        Assert.True(choice.KnowsDrawing);
        Assert.True(choice.IsInDrawing(Planta));
        Assert.Equal(new[] { Planta }, choice.MarkedInDrawing.ToArray()); // off by default: it is placed again, as before
        Assert.Equal(4, choice.Missing.Count);

        Assert.True(choice.SetOnlyMissing(true));
        Assert.Equal(new[] { RackViewAddress.Post(1) }, choice.ToInsert.ToArray()); // the planta left the order
        Assert.False(choice.Mark(Planta));
        Assert.True(choice.MarkAll());
        Assert.DoesNotContain(Planta, choice.ToInsert);
        Assert.DoesNotContain(RackViewAddress.Fondo(0), choice.ToInsert);
        Assert.Equal(4, choice.InsertCount);
        Assert.False(choice.CanMarkAll);
        Assert.Empty(choice.MarkedInDrawing);

        // Off again: the views of the drawing can be marked again.
        Assert.True(choice.SetOnlyMissing(false));
        Assert.True(choice.Mark(Planta));

        // The drawing stops being known: «Solo las que faltan» turns off.
        choice.SetOnlyMissing(true);
        choice.Know(null!);
        Assert.False(choice.OnlyMissing);
        Assert.False(choice.KnowsDrawing);
    }

    [Fact]
    public void TheViewsOfTheDrawingAreKnownOnlyWhenEveryEnvelopeGivesItsAddressWithoutCoercion()
    {
        var known = RackExistingViews.Of("selective", new[] { ("frontal", 0), ("frontal-derecha", 0), ("lateral", 2), ("planta", -1), ("lateral", 2) });
        Assert.NotNull(known);
        Assert.Equal(new[] { RackViewAddress.Fondo(0), RackViewAddress.Fondo(0, RackFondoSide.Right), RackViewAddress.Post(2), Planta },
            known!.ToArray()); // a copy placed again is one address

        // A frontal with no fondo (a legacy block) says a frontal exists, not which one: the whole rack is unknown.
        Assert.Null(RackExistingViews.Of("selective", new[] { ("planta", -1), ("frontal", -1) }));
        Assert.Null(RackExistingViews.Of("selective", new[] { ("lateral", -1) }));
        Assert.Null(RackExistingViews.Of("no-such-system", new[] { ("planta", -1) }));
        Assert.Null(RackExistingViews.Of("selective", null!));
        Assert.Empty(RackExistingViews.Of("selective", Array.Empty<(string, int)>())!);

        // The other systems of the panel.
        Assert.Equal(new[] { RackViewAddress.FlowEnd(RackFlowEnd.Exit), RackViewAddress.FlowEnd(RackFlowEnd.Entrance) },
            RackExistingViews.Of("dynamic", new[] { ("frontal", 0), ("frontal", 1) })!.ToArray());
        Assert.Equal(new[] { RackViewAddress.PushBackCut(RackPushBackEnd.Posterior, RackPushBackSide.B) },
            RackExistingViews.Of("pushback", new[] { ("frontal", 3) })!.ToArray());
        Assert.Equal(new[] { RackViewAddress.Station(1) }, RackExistingViews.Of("cantilever", new[] { ("lateral", 1) })!.ToArray());
    }
}
