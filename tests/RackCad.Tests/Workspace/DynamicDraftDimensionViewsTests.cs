#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Views.Policy;
using RackCad.Application.Views.Preparation;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Shared;
using Xunit;
using static RackCad.Tests.DimensionViewScenarios;

namespace RackCad.Tests;

// I-71 (Freeze delta T-02..T-05, T-08, T-09): the draft of a Dinámico in the RackCad window chooses the dimension views of ADR-0035 as the
// Selectivo does (DimensionViewPolicy.FromEditor against what the draft loaded; EffectiveDetail for what each box shows), and the choice
// reaches the views through the productive path: Annotations → BuildDesign → Design/System → SnapshotForWrite → the project file → the
// builders of the views. The views are the ones of I-50 (exit and entrance are Frontal, the lateral and its cuts Lateral, the planta Planta).
public class DynamicDraftDimensionViewsTests
{
    private const string RackId = "4d7e2b19-0c6a-4f83-9e15-7a2b6c8d9f01";

    // The design the drawing holds: resolved and persisted, with numbering, the rack name and a dimension style (I-50 scenario).
    private static DynamicDraftEditor Opened(DimensionDetail detail, int? policy)
    {
        var catalog = Catalog;
        var design = DynamicPersistedDesign(detail, catalog);
        design.DimensionViews = Policy(policy);
        var draft = new DynamicDraftEditor(catalog);
        draft.LoadFrom(Reopen(Json(design)), RackName);
        return draft;
    }

    private static string Json(DynamicRackDesign design) => new RackProjectStore().Serialize(RackProject.ForDynamic(design));

    private static DynamicRackDesign Reopen(string json) => new RackProjectStore().Deserialize(json)!.DynamicDesign;

    private static int? Stored(DimensionViewVisibility? value) => value.HasValue ? (int)value.Value : (int?)null;

    private static DynamicDraftSnapshot Snapshot(DynamicDraftEditor draft)
    {
        Assert.True(draft.Recompose(), draft.LastError);
        var snapshot = draft.SnapshotForWrite();
        Assert.NotNull(snapshot);
        return snapshot!;
    }

    private static IReadOnlyList<View> ViewsOf(DynamicRackSystem system)
    {
        system.Name = RackName;
        return DynamicViews(system, Catalog);
    }

    // What a box shows: the bit of its kind in a present value; the three on for the legacy null.
    private static bool Shows(int? policy, DimensionViewKind kind) => !policy.HasValue || BitIsOn(policy.Value, kind);

    public static IEnumerable<object[]> Boxes()
        => from f in new[] { true, false }
           from l in new[] { true, false }
           from p in new[] { true, false }
           select new object[] { f, l, p };

    // ---- T-02 / T-08: each box alone and every combination, through the snapshot, the file and the builders

    [Theory]
    [MemberData(nameof(Boxes))]
    public void EachBoxGovernsOnlyItsKindAndExitAndEntranceShareFrontal(bool frontal, bool lateral, bool planta)
    {
        var draft = Opened(DimensionDetail.Standard, null);

        draft.SetDimensionViews(frontal, lateral, planta);

        Assert.Equal(frontal, draft.ShowsDimensions(DimensionViewKind.Frontal));
        Assert.Equal(lateral, draft.ShowsDimensions(DimensionViewKind.Lateral));
        Assert.Equal(planta, draft.ShowsDimensions(DimensionViewKind.Planta));

        // From the legacy null: the three boxes as they opened write nothing (E-05); any other choice is exactly its bits (FromEditor).
        int? expected = frontal && lateral && planta ? null : (frontal ? 1 : 0) | (lateral ? 2 : 0) | (planta ? 4 : 0);
        var snapshot = Snapshot(draft);
        Assert.Equal(expected, Stored(draft.Annotations.DimensionViews));
        Assert.Equal(expected, Stored(snapshot.Design.DimensionViews));
        Assert.Equal(expected, Stored(snapshot.System.DimensionViews));

        // The file of the drawing keeps it, and a draft that opens it shows the same boxes.
        var reopened = Reopen(snapshot.DesignJson);
        Assert.Equal(expected, Stored(reopened.DimensionViews));
        var again = new DynamicDraftEditor(Catalog);
        again.LoadFrom(reopened, RackName);
        Assert.Equal((frontal, lateral, planta),
            (again.ShowsDimensions(DimensionViewKind.Frontal), again.ShowsDimensions(DimensionViewKind.Lateral), again.ShowsDimensions(DimensionViewKind.Planta)));

        // The views rebuilt from what the drawing stores: only the kinds that are on carry dimensions; exit and entrance follow Frontal.
        var views = ViewsOf(new DynamicRackSystemResolver(Catalog).Resolve(reopened).System);
        Assert.Equal(new[] { "frontal-entrada", "frontal-salida" },
            views.Where(v => v.Kind == DimensionViewKind.Frontal).Select(v => v.Key).OrderBy(k => k, StringComparer.Ordinal));
        Assert.True(views.Count(v => v.Key.StartsWith("lateral-corte", StringComparison.Ordinal)) >= 2, "el lateral tiene cortes por poste");
        foreach (var view in views)
        {
            var on = view.Kind == DimensionViewKind.Frontal ? frontal : view.Kind == DimensionViewKind.Lateral ? lateral : planta;
            Assert.True(on == DimensionLegacySignature.DimensionCount(view.Instances) > 0,
                $"{view.Key} ({frontal}/{lateral}/{planta}): {DimensionLegacySignature.DimensionCount(view.Instances)} cotas");
        }
    }

    // ---- T-03: the legacy null stays null when nothing is chosen

    [Fact]
    public void ALegacyNullStaysNullThroughOpeningRecomposingAChangeOfDetailAndTheFile()
    {
        var draft = Opened(DimensionDetail.Standard, null);
        Assert.Null(draft.Annotations.DimensionViews);
        Assert.Null(draft.Design!.DimensionViews);
        Assert.True(new[] { DimensionViewKind.Frontal, DimensionViewKind.Lateral, DimensionViewKind.Planta }.All(draft.ShowsDimensions));

        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Null(draft.Design!.DimensionViews);

        draft.Annotations.Dimensions = DimensionDetail.Detailed;
        var snapshot = Snapshot(draft);
        Assert.Equal(DimensionDetail.Detailed, snapshot.Design.Dimensions);
        Assert.Null(snapshot.Design.DimensionViews);
        Assert.Null(snapshot.System.DimensionViews);
        Assert.DoesNotContain("DimensionViews", snapshot.DesignJson, StringComparison.Ordinal);

        // The three boxes ticked again (no net change) are still the legacy null: 7 is never written for it.
        draft.SetDimensionViews(true, true, true);
        Assert.Null(draft.Annotations.DimensionViews);
        Assert.Null(Snapshot(draft).Design.DimensionViews);
    }

    [Fact]
    public void ANewDinamicoHasNoDimensionsNoPolicyAndShowsTheThreeBoxes()
    {
        var draft = DynamicDraftEditor.CreateNew(Catalog);

        Assert.Equal(DimensionDetail.None, draft.Annotations.Dimensions);
        Assert.Null(draft.Annotations.DimensionViews);
        Assert.True(new[] { DimensionViewKind.Frontal, DimensionViewKind.Lateral, DimensionViewKind.Planta }.All(draft.ShowsDimensions));
        var snapshot = draft.SnapshotForWrite()!;
        Assert.Null(snapshot.Design.DimensionViews);
        Assert.DoesNotContain("DimensionViews", snapshot.DesignJson, StringComparison.Ordinal);

        // «Estándar» and only Frontal (OV-1): the frontals carry dimensions, the lateral, its cuts and the planta none.
        draft.Annotations.Dimensions = DimensionDetail.Standard;
        draft.SetDimensionViews(true, false, false);
        var chosen = Snapshot(draft);
        Assert.Equal(1, Stored(chosen.Design.DimensionViews));
        foreach (var view in ViewsOf(chosen.System))
            Assert.True((view.Kind == DimensionViewKind.Frontal) == DimensionLegacySignature.DimensionCount(view.Instances) > 0, view.Key);
    }

    // ---- T-04: present values, unknown and sign bits included

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(13)]
    [InlineData(-1)]
    [InlineData(-8)]
    [InlineData(int.MinValue)]
    public void APresentValueComesBackExactAndAnEditReplacesOnlyTheKnownBits(int policy)
    {
        var draft = Opened(DimensionDetail.Standard, policy);
        Assert.Equal(policy, Stored(draft.Annotations.DimensionViews));
        var frontal = Shows(policy, DimensionViewKind.Frontal);
        var lateral = Shows(policy, DimensionViewKind.Lateral);
        var planta = Shows(policy, DimensionViewKind.Planta);
        Assert.Equal((frontal, lateral, planta),
            (draft.ShowsDimensions(DimensionViewKind.Frontal), draft.ShowsDimensions(DimensionViewKind.Lateral), draft.ShowsDimensions(DimensionViewKind.Planta)));

        // Untouched, it is not normalized: the recomposition, the snapshot and the file give the same int.
        var untouched = Snapshot(draft);
        Assert.Equal(policy, Stored(untouched.Design.DimensionViews));
        Assert.Equal(policy, Stored(untouched.System.DimensionViews));
        Assert.Equal(policy, Stored(Reopen(untouched.DesignJson).DimensionViews));

        // One box flipped: only the bit of Lateral changes, every other bit (unknown and sign) stays.
        draft.SetDimensionViews(frontal, !lateral, planta);
        var flipped = (policy & ~7) | (frontal ? 1 : 0) | (!lateral ? 2 : 0) | (planta ? 4 : 0);
        var edited = Snapshot(draft);
        Assert.Equal(flipped, Stored(edited.Design.DimensionViews));
        Assert.Equal(flipped, Stored(Reopen(edited.DesignJson).DimensionViews));

        // Back to the loaded boxes: the loaded value, exactly.
        draft.SetDimensionViews(frontal, lateral, planta);
        Assert.Equal(policy, Stored(Snapshot(draft).Design.DimensionViews));
    }

    // ---- T-05: «Ninguna» wins and touches neither the policy nor the style

    [Fact]
    public void NoneWinsWithoutChangingThePolicyOrTheStyle()
    {
        var draft = Opened(DimensionDetail.Standard, null);
        draft.SetDimensionViews(true, false, true);
        draft.Annotations.Dimensions = DimensionDetail.None;

        var snapshot = Snapshot(draft);

        Assert.Equal(5, Stored(snapshot.Design.DimensionViews));
        Assert.Equal(DimensionStyle, snapshot.Design.DimensionStyle);
        Assert.True(draft.ShowsDimensions(DimensionViewKind.Frontal) && !draft.ShowsDimensions(DimensionViewKind.Lateral) && draft.ShowsDimensions(DimensionViewKind.Planta));
        Assert.All(ViewsOf(snapshot.System), view => Assert.Equal(0, DimensionLegacySignature.DimensionCount(view.Instances)));

        // Back to a level: the boxes kept are the ones that draw.
        draft.Annotations.Dimensions = DimensionDetail.Minimal;
        foreach (var view in ViewsOf(Snapshot(draft).System))
            Assert.True((view.Kind != DimensionViewKind.Lateral) == DimensionLegacySignature.DimensionCount(view.Instances) > 0, view.Key);
    }

    // ---- T-09: the visibility changes neither the physical geometry, the BOM nor the style

    [Theory]
    [MemberData(nameof(Boxes))]
    public void TheBoxesChangeNeitherTheGeometryNorTheBomNorTheStyle(bool frontal, bool lateral, bool planta)
    {
        var legacy = Snapshot(Opened(DimensionDetail.Detailed, null));
        var draft = Opened(DimensionDetail.Detailed, null);
        draft.SetDimensionViews(frontal, lateral, planta);
        var chosen = Snapshot(draft);

        // Not vacuous (AR-01): the choice is in the design, and every kind turned off really lost its dimensions.
        int? expected = frontal && lateral && planta ? null : (frontal ? 1 : 0) | (lateral ? 2 : 0) | (planta ? 4 : 0);
        Assert.Equal(expected, Stored(chosen.Design.DimensionViews));
        foreach (var view in ViewsOf(chosen.System))
        {
            var on = view.Kind == DimensionViewKind.Frontal ? frontal : view.Kind == DimensionViewKind.Lateral ? lateral : planta;
            Assert.True(on == DimensionLegacySignature.DimensionCount(view.Instances) > 0, view.Key);
        }

        Assert.Equal(DimensionStyle, chosen.Design.DimensionStyle);
        var before = ViewsOf(legacy.System).ToDictionary(v => v.Key);
        foreach (var view in ViewsOf(chosen.System))
            Assert.Equal(Pieces(before[view.Key].Instances), Pieces(view.Instances));
        Assert.Equal(BomSignature(SystemBomBuilder.Build(legacy.System, Catalog)), BomSignature(SystemBomBuilder.Build(chosen.System, Catalog)));
    }

    // The pieces of a view (no dimension, no label): the geometry the boxes must not move.
    private static string Pieces(IEnumerable<HeaderBlockInstance> instances)
        => string.Join("\n", instances
            .Where(i => i.Role != HeaderBlockRole.Dimension && i.Role != HeaderBlockRole.Annotation)
            .Select(i => FormattableString.Invariant(
                $"{i.View}|{i.Role}|{i.PieceId}|{i.BlockName}|{i.Insertion.X:0.####}|{i.Insertion.Y:0.####}|{i.RotationRadians:0.######}|{(i.MirroredX ? 1 : 0)}|{(i.MirroredY ? 1 : 0)}|{Parameters(i)}"))
            .OrderBy(row => row, StringComparer.Ordinal));

    private static string Parameters(HeaderBlockInstance i)
        => string.Join(",", i.DynamicParameters.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => FormattableString.Invariant($"{p.Key}={p.Value:0.####}")));

    private static string BomSignature(BillOfMaterials bom)
        => string.Join("\n", bom.Components.Select(c => FormattableString.Invariant($"C|{c.Category}|{c.ProfileId}|{c.Description}|{c.Length:0.####}|{c.Quantity}"))
            .Concat(bom.Lines.Select(l => FormattableString.Invariant($"L|{l.Category}|{l.ProfileId}|{l.Description}|{l.Length:0.####}|{l.Quantity}"))));

    // ---- T-08: the new view that «Insertar vista…» places receives the edited design, with its policy

    // One view as the drawing holds it: written and read back as the block finder reads it.
    private static RackEmbedDocument DrawnView(string design, string view, int section)
    {
        var store = new RackEmbedStore();
        return store.Deserialize(store.Serialize(RackEmbedComposer.Compose(null, RackEmbedDocument.KindDynamic, RackId, RackName, view, section, design)));
    }

    // The preparation of one new view of a rack of the drawing, composed as RackViewBatchProducts.Dynamic composes it (as in
    // RackInsertedViewDesignTests): the edited system resolves the view; the AUTH-13 comparator gates the siblings.
    private static RackProductPrepareResult<HeaderRunPlan> PrepareFrontal(RackEmbedDocument source, RackEmbedDocument sibling, DynamicRackSystem system)
    {
        var catalog = Catalog;
        var store = new RackEmbedStore();
        var before = new RackAuthoredInput(RackId,
            new[] { new RackAuthoredSibling("2A1", sibling.Kind, store.Serialize(sibling), sibling.Design) }, true, nameof(DynamicDraftDimensionViewsTests));
        var facts = new DynamicViewAvailabilityFacts(new DynamicSystemLateralBuilder().Cortes(system, catalog).Select(c => c.PostIndex));
        var preparer = new RackProductPreparer<DynamicRackDesign, DynamicRackSystem, HeaderRunPlan>(
            RackResolvePorts.Dynamic<DynamicRackDesign, DynamicRackSystem>(_ => system),
            RackViewPreparationPorts.Dynamic<DynamicRackSystem, HeaderRunPlan>(
                (resolved, target) => new DynamicSystemFrontalBuilder().BuildPlan(resolved, catalog,
                    target.Variant.FlowEnd == RackFlowEnd.Entrance ? DynamicRackEnd.Entrance : DynamicRackEnd.Exit),
                _ => true,
                RackBlockRequirementExtractors.HeaderRun),
            (resolved, target) => DynamicViewFrameAdapter.Resolve(resolved, catalog, target),
            (resolved, target) => RackViewProductNames.Dynamic(resolved, target, RackName, RackName));
        var accepted = RackProductIntentAcceptance.Accept(new ExistingRackViewIntent<RackAuthoredInput>(
            new ExistingRackContext<RackAuthoredInput>(source, before),
            new RackProductViewRequest(RackViewProductOperation.InsertSibling, RackSystemKind.PalletFlow, RackViewAddress.FlowEnd(RackFlowEnd.Exit), facts)));
        Assert.True(accepted.IsAccepted, accepted.CauseCode);
        return preparer.PrepareExisting(accepted.Intent, RackAuthoredComparatorPorts.Dynamic());
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 2)]
    public void TheNewViewOfAnEditCarriesTheEditedPolicyAndDrawsWithIt(bool frontal, int expected)
    {
        // The drawing: the rack with its lateral, legacy. The draft of the window: «Estándar», only Frontal or only Lateral.
        var drawn = Snapshot(Opened(DimensionDetail.Standard, null));
        var lateral = DrawnView(drawn.DesignJson, RackEmbedDocument.ViewLateral, 0);
        var draft = Opened(DimensionDetail.Standard, null);
        draft.SetDimensionViews(frontal, !frontal, false);
        var edit = Snapshot(draft);
        var editedJson = new RackProjectStore().Serialize(RackProject.ForDynamic(edit.Design).WithSourceMetadataFrom(new RackProjectStore().Deserialize(lateral.Design)));

        var result = PrepareFrontal(RackInsertedViewSource.Edited(lateral, RackId, RackName, editedJson), lateral, edit.System);

        Assert.True(result.IsSuccess, result.CauseCode + ": " + result.Diagnostic);
        Assert.Equal(editedJson, result.Product.Envelope.Design);
        Assert.Equal(expected, Stored(Reopen(result.Product.Envelope.Design).DimensionViews));
        var cotas = DimensionLegacySignature.DimensionCount(result.Product.Prepared.Payload.Flatten().Instances);
        Assert.True(frontal == cotas > 0, "la frontal nueva: " + cotas + " cotas");
    }
}
