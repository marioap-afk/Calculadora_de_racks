#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Persistence;
using RackCad.Application.Renaming;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests;

// I-95: a block of an old version, with a design and no identity. A click only shows it; «Recuperar» gives it one, and nothing else changes.
public class RackIdentityRecoveryTests
{
    private static readonly Guid New = Guid.Parse("7d5e0a52-6c1c-4d0e-9a53-0c6a2f1b7e11");
    private static readonly RackEmbedStore Store = new();

    private static RackEmbedDocument Block(string kind = RackEmbedDocument.KindDynamic, string? id = null, string name = "VIEJO", string? design = null) => new()
    {
        Kind = kind, View = "lateral", Section = 2, Id = id, Name = name, Design = design ?? I81RenameKit.Design(kind, name),
        ExtensionData = new Dictionary<string, JsonElement> { ["ajeno"] = JsonDocument.Parse("{\"x\":1}").RootElement.Clone() },
    };

    private static RackIdentityDefinition Of(string view, RackEmbedDocument block) => new(view, Store.Serialize(block));

    private static RackIdentityPlan Decide(bool confirmed, params RackIdentityDefinition[] all) => RackIdentityRecovery.Decide("2A1", all, confirmed, () => New);

    [Theory]
    [ClassData(typeof(I81Kinds))]
    public void OnlyTheIdentityChanges(string kind)
    {
        var block = Block(kind);
        var plan = Decide(false, Of("2A1", block), Of("2A2", Block(kind, "OTRO", "Con identidad")));
        Assert.True(plan.Writes, plan.Text);
        Assert.Equal(New.ToString(), plan.RackId);

        var written = Store.Deserialize(plan.Payload);
        Assert.Equal(New.ToString(), written.Id);
        Assert.Equal(RackDesignName.Read(kind, block.Design), RackDesignName.Read(kind, written.Design));

        // The two systems that keep it inside too say the same one; put back, the design is the one it was.
        var design = written.Design;
        if (kind == RackEmbedDocument.KindSelective)
        {
            Assert.Equal(New.ToString(), new SelectivePalletDesignStore().Deserialize(design).Id);
            design = design.Replace(New.ToString(), new SelectivePalletDesignStore().Deserialize(block.Design).Id);
        }
        else if (kind == RackEmbedDocument.KindCantilever)
        {
            Assert.Equal(New, new RackProjectStore().Deserialize(design).CantileverLineDesign.Id);
            design = design.Replace(New.ToString(), new RackProjectStore().Deserialize(block.Design).CantileverLineDesign.Id.ToString());
        }

        Assert.Equal(block.Design, design);
        block.Id = New.ToString();
        block.Design = written.Design;
        Assert.Equal(Store.Serialize(block), plan.Payload);
    }

    [Fact]
    public void WhatIsNotAnOldRackIsLeftAsItIsWithTheReason()
    {
        var good = Of("2A1", Block());
        foreach (var (definition, reason) in new[]
                 {
                     (good with { View = "2A9" }, "ya no está en el dibujo"),
                     (good with { HoldsOtherData = true }, "datos que esta versión no conoce"),
                     (good with { Payload = "no es json" }, "no puede leer los datos"),
                     (Of("2A1", Block(id: "R1")), "ya tiene identidad"),
                     (Of("2A1", Block("de-otra-version", design: "{}")), "no conoce el tipo"),
                     (Of("2A1", Block(design: " ")), "no tiene un diseño"),
                 })
        {
            var plan = Decide(true, definition);
            Assert.False(plan.Writes);
            Assert.False(plan.NeedsConfirmation);
            Assert.Null(plan.RackId);
            Assert.Contains(reason, plan.Text);
            Assert.EndsWith("No se escribió nada.", plan.Text);
        }
    }

    // The design is read by the store of its own kind before it is given an identity: what it cannot read stays as it is.
    [Theory]
    [InlineData(RackEmbedDocument.KindSelective)]
    [InlineData(RackEmbedDocument.KindCabecera)]
    [InlineData(RackEmbedDocument.KindCantilever)]
    [InlineData(RackEmbedDocument.KindMezzanine)]
    [InlineData(RackEmbedDocument.KindSteelBeam)]
    [InlineData(RackEmbedDocument.KindSteelColumn)]
    [InlineData(RackEmbedDocument.KindSteelFrame)]
    public void ADesignItsStoreCannotReadIsNotMadeARack(string kind)
    {
        var plan = Decide(true, Of("2A1", Block(kind, design: "no es un diseño")));
        Assert.False(plan.Writes);
        Assert.StartsWith("No se pudo leer el diseño del bloque: ", plan.Text);
        Assert.EndsWith("No se escribió nada.", plan.Text);
    }

    // The scan leaves the anonymous definitions out, so «ya no está en el dibujo» was said of a block that is there.
    [Fact]
    public void AnAnonymousBlockIsRefusedWithItsOwnReasonAndNothingElseChanges()
    {
        var other = Of("2A2", Block());
        foreach (var confirmed in new[] { false, true })
        {
            var plan = RackIdentityRecovery.Decide("2A1", new[] { other }, confirmed, () => New, anonymous: true);
            Assert.Equal((false, false, (string?)null), (plan.Writes, plan.NeedsConfirmation, plan.RackId));
            Assert.Equal(RackIdentityRecovery.AnonymousText + " No se escribió nada.", plan.Text);
            Assert.DoesNotContain("ya no está", plan.Text);
        }

        Assert.Contains("ya no está en el dibujo", Decide(true, other).Text);

        // It is only a reason: a definition the scan did bring is decided as always.
        var good = new[] { Of("2A1", Block()) };
        Assert.Equal(RackIdentityRecovery.Decide("2A1", good, false, () => New), RackIdentityRecovery.Decide("2A1", good, false, () => New, anonymous: true));
    }

    [Fact]
    public void BlocksThatMayBeViewsOfOneRackAreAskedAboutAndNeverJoined()
    {
        var plan = Decide(false, Of("2A1", Block()), Of("2A2", Block()), Of("2A3", Block(name: "OTRO", design: I81RenameKit.Design(I81RenameKit.Dynamic, "OTRO", label: false))));
        Assert.True(plan.NeedsConfirmation);
        Assert.False(plan.Writes);
        Assert.StartsWith("Hay otro bloque sin identidad", plan.Text);
        Assert.Contains("no los une", plan.Text);

        // Confirmed, one definition is written: the plan has one payload and the command writes it in the block that was chosen.
        Assert.True(Decide(true, Of("2A1", Block()), Of("2A2", Block())).Writes);

        // Another kind with the same name is not a view of it.
        Assert.True(Decide(false, Of("2A1", Block()), Of("2A2", Block(RackEmbedDocument.KindPushBack))).Writes);
    }

    [Fact]
    public void ADesignThatNamesARackOfTheDrawingIsAskedAbout()
    {
        var block = Block(RackEmbedDocument.KindSelective);
        var inner = new SelectivePalletDesignStore().Deserialize(block.Design).Id;
        var plan = Decide(false, Of("2A1", block), Of("2A2", Block(RackEmbedDocument.KindSelective, inner, "Rack A")));
        Assert.True(plan.NeedsConfirmation);
        Assert.Contains("era del rack «Rack A»", plan.Text);
    }

    [Fact]
    public void TheClickNamesTheBlockAndNeverARack()
    {
        var context = SelectionContext.Classify(new[] { new DefinitionFact(true, " ", View: "2A1") }, 0);
        Assert.Equal((SelectionContextKind.NoIdentity, "2A1", (string?)null), (context.Kind, context.View, context.RackId));
        Assert.Null(SelectionContext.Classify(new[] { new DefinitionFact(true, " ", View: "2A1"), new DefinitionFact(true, " ", View: "2A2") }, 0).View);
    }

    [Fact]
    public void TheOrphansAreTheViewsTheDesignNoLongerHas()
    {
        var planta = RackViewAddress.Whole(DimensionViewKind.Planta);
        var drawn = new[] { planta, RackViewAddress.Post(0), RackViewAddress.Post(4), RackViewAddress.Fondo(1) };
        Assert.Equal(new[] { RackViewAddress.Post(4), RackViewAddress.Fondo(1) }, RackOrphanViews.Of(drawn, new SelectiveViewAvailabilityFacts(1, new[] { 0, 1 })).ToArray());
        Assert.Empty(RackOrphanViews.Of(drawn, new SelectiveViewAvailabilityFacts(2, new[] { 0, 4 })));
    }

    // AutoCAD cannot run here: the command writes what the rule decided, in one transaction, and only that definition.
    [Fact]
    public void TheCommandWritesOnlyWhatTheRuleDecided()
    {
        var code = WorkspaceHostSource.Code("src/RackCad.Plugin/RackIdentidadCommands.cs");
        Assert.Contains("if (!plan.Writes) return plan;", code, StringComparison.Ordinal);
        Assert.Equal(1, WorkspaceHostSource.Count(code, @"RackBlockData\.Write\("));
        Assert.Equal(1, WorkspaceHostSource.Count(code, @"\.Commit\(\)"));
        Assert.Contains("anonymous: IsAnonymous(transaction, document.Database, request.View)", code, StringComparison.Ordinal);
        Assert.DoesNotContain("ForWrite", code, StringComparison.Ordinal); // to tell an anonymous block it is only read
        Assert.Contains("[CommandMethod(\"" + RackIdentityRecovery.Command + "\")]", code, StringComparison.Ordinal);
    }
}
