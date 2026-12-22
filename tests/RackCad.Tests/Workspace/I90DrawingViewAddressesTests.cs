#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Shared;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests;

/// <summary>
/// I-90 (V10): the list of the drawing gives the views of each rack by address (<see cref="BrowserRackListEntry.ViewAddresses"/>), decoded
/// from the View and Section each envelope persisted with its own Kind, and only when every envelope of the rack proves which view it is.
/// The kinds of view of the list (<see cref="BrowserRackListEntry.Views"/>) do not change.
/// </summary>
public class I90DrawingViewAddressesTests
{
    private static readonly RackViewAddress Planta = RackViewAddress.Whole(DimensionViewKind.Planta);

    // The facts of a rack as the plugin writes its envelopes: each address through the codec of its system.
    private static BrowserRackFact[] Facts(RackSystemKind system, string rackId, params RackViewAddress[] views)
        => views.Select(a =>
        {
            var syntax = RackViewCodec.Encode(system, a);
            return new BrowserRackFact(true, rackId, syntax.Kind, syntax.View, "Rack " + rackId, syntax.Section);
        }).ToArray();

    public static IEnumerable<object[]> EverySystemOfThePanel()
    {
        yield return new object[] { RackSystemKind.SelectiveRack, RackEmbedDocument.KindSelective, new[]
        {
            RackViewAddress.Fondo(0), RackViewAddress.Fondo(0, RackFondoSide.Right), RackViewAddress.Fondo(1), RackViewAddress.Post(0),
            RackViewAddress.Post(3), Planta,
        } };
        yield return new object[] { RackSystemKind.PalletFlow, RackEmbedDocument.KindDynamic, new[]
        {
            RackViewAddress.FlowEnd(RackFlowEnd.Exit), RackViewAddress.FlowEnd(RackFlowEnd.Entrance), RackViewAddress.Post(1), Planta,
        } };
        yield return new object[] { RackSystemKind.PushBack, RackEmbedDocument.KindPushBack, new[]
        {
            RackViewAddress.PushBackCut(RackPushBackEnd.EntradaSalida, RackPushBackSide.A), RackViewAddress.PushBackCut(RackPushBackEnd.Posterior, RackPushBackSide.A),
            RackViewAddress.PushBackCut(RackPushBackEnd.EntradaSalida, RackPushBackSide.B), RackViewAddress.PushBackCut(RackPushBackEnd.Posterior, RackPushBackSide.B),
            RackViewAddress.Post(2), Planta,
        } };
        yield return new object[] { RackSystemKind.Cantilever, RackEmbedDocument.KindCantilever, new[]
        {
            RackViewAddress.Whole(DimensionViewKind.Frontal), RackViewAddress.Station(0), RackViewAddress.Station(2), Planta,
        } };
        yield return new object[] { RackSystemKind.Selective, RackEmbedDocument.KindCabecera, new[]
        {
            RackViewAddress.Whole(DimensionViewKind.Lateral), Planta,
        } };
    }

    [Theory]
    [MemberData(nameof(EverySystemOfThePanel))]
    public void TheListGivesTheAddressOfEveryViewTheCodecWroteAndKeepsItsKindsOfView(RackSystemKind system, string kind, RackViewAddress[] views)
    {
        var facts = Facts(system, "R-1", views);
        Assert.All(facts, f => Assert.Equal(kind, f.Kind));

        // A copy placed again (the same view twice) and another rack in between.
        var drawing = facts.Take(1).Concat(Facts(RackSystemKind.SelectiveRack, "OTHER", Planta)).Concat(facts).ToArray();
        var list = BrowserRackSummaries.ProjectAll(drawing);
        var entry = Assert.Single(list, r => r.RackId == "R-1");
        Assert.Equal(views, entry.ViewAddresses!.ToArray());

        // The kinds of view are the ones of before (frontal, lateral, planta in that order).
        var kinds = views.Select(v => v.Kind.ToString().ToLowerInvariant()).Distinct()
            .OrderBy(k => k == "frontal" ? 0 : k == "lateral" ? 1 : 2).ToArray();
        Assert.Equal(kinds, entry.Views.ToArray());
        Assert.Equal(new[] { Planta }, Assert.Single(list, r => r.RackId == "OTHER").ViewAddresses!.ToArray());

        // The memory of the list carries them, and a rename (I-81) keeps them.
        var summaries = new BrowserRackSummaries(_ => drawing, _ => true);
        var session = new SessionId(7);
        var read = Assert.Single(summaries.ReadList(session).Racks, r => r.RackId == "R-1");
        Assert.Equal(views, read.ViewAddresses!.ToArray());
        summaries.Rename(session, new Dictionary<string, string> { ["R-1"] = "Nuevo" });
        var renamed = Assert.Single(summaries.ReadList(session).Racks, r => r.RackId == "R-1");
        Assert.Equal("Nuevo", renamed.Name);
        Assert.Equal(views, renamed.ViewAddresses!.ToArray());
    }

    [Fact]
    public void ARackWithAnEnvelopeThatDoesNotProveWhichViewItIsIsNotKnownAndTheOthersAre()
    {
        var known = Facts(RackSystemKind.SelectiveRack, "OK", RackViewAddress.Fondo(0), Planta);

        // A frontal of a Selectivo with no fondo (a legacy block): it says a frontal exists, not which one.
        var legacy = Facts(RackSystemKind.SelectiveRack, "LEG", Planta).Append(new BrowserRackFact(true, "LEG", "selective", "frontal", "Rack LEG", -1));
        // An envelope of the rack that cannot be interpreted.
        var odd = Facts(RackSystemKind.SelectiveRack, "ODD", Planta).Append(new BrowserRackFact(false, "odd", null, null, null));
        // An envelope with no Kind, and one with the Kind of another system: no Kind is lent from a sibling.
        var blank = Facts(RackSystemKind.SelectiveRack, "BLK", Planta).Append(new BrowserRackFact(true, "BLK", " ", "lateral", "Rack BLK", 1));
        var mixed = Facts(RackSystemKind.SelectiveRack, "MIX", Planta).Concat(Facts(RackSystemKind.PalletFlow, "MIX", RackViewAddress.FlowEnd(RackFlowEnd.Exit)));
        // A Kind no system has.
        var alien = new[] { new BrowserRackFact(true, "ALN", "no-such-system", "planta", "Rack ALN", -1) };

        var list = BrowserRackSummaries.ProjectAll(known.Concat(legacy).Concat(odd).Concat(blank).Concat(mixed).Concat(alien).ToArray());

        Assert.Equal(new[] { RackViewAddress.Fondo(0), Planta }, list.Single(r => r.RackId == "OK").ViewAddresses!.ToArray());
        foreach (var id in new[] { "LEG", "ODD", "BLK", "MIX", "ALN" })
            Assert.Null(list.Single(r => r.RackId == id).ViewAddresses);

        // The kinds of view of the list stay as before for each of them.
        Assert.Equal(new[] { "frontal", "planta" }, list.Single(r => r.RackId == "LEG").Views.ToArray());
        Assert.Equal(new[] { "lateral", "planta" }, list.Single(r => r.RackId == "BLK").Views.ToArray());
    }

    [Fact]
    public void ARackOnlyInTheFactsOfAnEnvelopeThatCannotBeInterpretedIsNotListedAndAnEmptyListHasNoAddresses()
    {
        Assert.Empty(BrowserRackSummaries.ProjectAll(new[] { new BrowserRackFact(false, "X", "selective", "planta", "X", -1) }));
        Assert.Empty(BrowserRackSummaries.ProjectAll(Array.Empty<BrowserRackFact>()));

        // An entry made by hand (an older reading, the doubles of the window) has no addresses: unknown, never guessed from its kinds.
        Assert.Null(new BrowserRackListEntry("R", "R", "selective", new[] { "frontal", "planta" }).ViewAddresses);
    }
}
