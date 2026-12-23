#nullable enable
using System;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace RackCad.Tests;

/// <summary>
/// I-72 (ADR-0053, A-4; Proposal §6) — the drawing of a STRUCTURAL BOLTED cabecera in the Plugin. AutoCAD cannot run
/// here, so what is fixed is the source: the three drawing routes of the loose cabecera («Actualizar» through the door
/// of the window, the insertion of views and the projection) resolve the cabecera ONCE, before any block is touched,
/// through one authority; a cabecera that does not resolve stops the route with its reason; the structural views are
/// drawn AROUND the calls of the formed cabecera; and the methods of the draw services of the FORMED cabecera, and the
/// classic editor, do not dispatch by construction. The lateral cut of a RACK has its own methods (A-9, H-4), built by
/// the builder of the systems. What the resolver decides is proved with behaviour in
/// <c>StructuralCabeceraResolverTests</c> and <c>StructuralLooseCabeceraTests</c>.
/// </summary>
public class StructuralCabeceraDrawingGuardTests
{
    private const string Half = "src/RackCad.Plugin/RackCabeceraCommands.Door.cs";
    private const string Classic = "src/RackCad.Plugin/RackCabeceraCommands.cs";
    private const string Lateral = "src/RackCad.Plugin/Drawing/LateralHeaderDrawService.cs";
    private const string Planta = "src/RackCad.Plugin/Drawing/PlantaHeaderDrawService.cs";
    private const string Batch = "src/RackCad.Plugin/Views/RackViewBatchProducts.cs";
    private const string Projection = "src/RackCad.Plugin/Views/RackProjectionKindSessions.cs";

    private const string Gate = "if (!StructuralCabeceraDraw.TryResolve(config, editor, out var structural)) return (0, 0);";

    private static string Flat(string text) => Regex.Replace(text, @"\s+", " ");

    private static string Code(string path) => Flat(WorkspaceHostSource.Code(path));

    private static string Body(string code, string signature)
    {
        var at = code.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(at >= 0, "missing: " + signature);
        var open = code.IndexOf('{', at);
        var arrow = code.IndexOf("=>", at, StringComparison.Ordinal);
        if (arrow >= 0 && (open < 0 || arrow < open)) return code.Substring(at, code.IndexOf(';', arrow) - at + 1);
        var depth = 0;
        for (var i = open; i < code.Length; i++)
        {
            if (code[i] == '{') depth++;
            else if (code[i] == '}' && --depth == 0) return code.Substring(at, i - at + 1);
        }

        Assert.Fail("no body for " + signature);
        return string.Empty;
    }

    private static void InOrder(string text, params string[] steps)
    {
        var at = -1;
        foreach (var step in steps.Select(Flat))
        {
            var next = text.IndexOf(step, at + 1, StringComparison.Ordinal);
            Assert.True(next > at, "out of order or missing: " + step);
            at = next;
        }
    }

    // ---- «Actualizar» and «Insertar vista…»: the gate, then the structural views around the formed calls ------------

    [Theory]
    [InlineData("internal static (int Redrawn, int Erased) ApplyCabeceraUpdate(")]
    [InlineData("internal static (int Redrawn, int Erased) ApplyCabeceraInsert(")]
    public void TheDrawingHalvesResolveAStructuralCabeceraOnceBeforeAnyBlockAndDrawItAroundTheFormedCalls(string signature)
    {
        var half = Body(Code(Half), signature);

        InOrder(half,
            "RackCommandSupport.PreflightInnerSources(",
            Gate,
            "structural != null ? new LateralHeaderDrawService().RedrawStructuralInPlace( document, lat.BlockId, structural,",
            ": new LateralHeaderDrawService().RedrawInPlace( document, lat.BlockId, config,",
            "structural != null ? new PlantaHeaderDrawService().RedrawStructuralInPlace( document, pb.BlockId, structural,",
            ": new PlantaHeaderDrawService().RedrawInPlace( document, pb.BlockId, config,",
            "document.Editor.Regen();");

        // ONE gate; it comes before the first redraw of either construction, and nothing else in the half resolves.
        Assert.Single(Regex.Matches(half, Regex.Escape("StructuralCabeceraDraw.TryResolve(")));
        var gate = half.IndexOf(Gate, StringComparison.Ordinal);
        Assert.True(gate < half.IndexOf("RedrawStructuralInPlace(", StringComparison.Ordinal));
        Assert.True(gate < half.IndexOf("RedrawInPlace(", StringComparison.Ordinal));
        Assert.DoesNotContain("LooseCabecera.Resolve(", half);
        Assert.DoesNotContain("StructuralCabeceraResolver", half);
        // Each view is drawn by exactly one of the two calls, with the payload of its own envelope.
        Assert.Equal(2, Regex.Matches(half, Regex.Escape("RedrawStructuralInPlace(")).Count);
        Assert.Equal(2, Regex.Matches(half, Regex.Escape(".RedrawInPlace(")).Count);
    }

    [Fact]
    public void TheQueueOfTheNewViewsIsPreparedAfterTheGate()
    {
        var insert = Body(Code(Half), "internal static (int Redrawn, int Erased) ApplyCabeceraInsert(");

        InOrder(insert, Gate, "RackViewBatchProducts.Header(", ".PrepareAll(batchRequest, out var batchDiagnostic)", "RedrawStructuralInPlace(");
    }

    [Fact]
    public void TheGuardSeesAHalfThatRedrawsBeforeItResolves()
    {
        // The positive control: a half with the gate after the lateral redraw must not pass.
        var half = Body(Code(Half), "internal static (int Redrawn, int Erased) ApplyCabeceraUpdate(");
        var moved = half.Replace(Gate, string.Empty).Replace("document.Editor.Regen();", Gate + " document.Editor.Regen();");

        Assert.True(moved.IndexOf(Gate, StringComparison.Ordinal) > moved.IndexOf("RedrawStructuralInPlace(", StringComparison.Ordinal));
    }

    // ---- One authority resolves, and it says why when it does not ----------------------------------------------------

    [Fact]
    public void OnlyOneAuthorityOfThePluginResolvesAStructuralCabeceraToDrawIt()
    {
        var owners = WorkspaceHostSource.Files("src/RackCad.Plugin")
            .Where(file => Regex.IsMatch(file.Code, @"LooseCabecera\.Resolve\s*\(|new\s+StructuralCabeceraResolver\s*\("))
            .Select(file => file.Path)
            .ToList();

        Assert.Equal(new[] { Lateral }, owners);
        var authority = Body(Code(Lateral), "internal static class StructuralCabeceraDraw");
        Assert.Single(Regex.Matches(authority, Regex.Escape("LooseCabecera.Resolve(")));
        // One resolution per cabecera instance: the gate, the queue of the new views and the redraw read the same one.
        Assert.Contains("ConditionalWeakTable<RackFrameConfiguration, StructuralCabeceraResolution>", authority);
        Assert.Contains("Resolved.GetValue(configuration, cabecera => LooseCabecera.Resolve(cabecera, catalog))", authority);
    }

    [Fact]
    public void TheGateWritesTheReasonOnTheCommandLineAndAFormedCabeceraPassesUntouched()
    {
        var gate = Body(Code(Lateral), "internal static bool TryResolve(");

        InOrder(gate,
            "if (!IsStructural(configuration)) return true;",
            "var resolution = Resolve(configuration, LateralHeaderDrawService.LoadCatalog());",
            "if (resolution.IsResolved)",
            "model = resolution.Model;",
            "editor?.WriteMessage(\"\\nRackCad: \" + LooseCabecera.Reason(resolution.Reasons)",
            "return false;");

        var blocked = Body(Code(Lateral), "internal static string BlockedReason(");
        InOrder(blocked, "if (!IsStructural(configuration)) return null;", "LooseCabecera.Reason(resolution.Reasons)");
    }

    // ---- The insertion of views and the projection ---------------------------------------------------------------------

    [Fact]
    public void TheBatchOfViewsBlocksAStructuralCabeceraThatDoesNotResolveAndDrawsItFromItsResolvedModel()
    {
        var batch = Code(Batch);
        var header = Body(batch, "Header( Document document, RackFrameConfiguration configuration,");
        var plan = Body(batch, "internal static HeaderRunPlan HeaderPlan(");

        // The whole batch is blocked at its one resolution, with the reason in the diagnostic of the queue.
        Assert.Contains(
            "RackResolvePorts.Cabecera<RackFrameConfiguration, RackFrameConfiguration>( _ => configuration, resolved => StructuralCabeceraDraw.BlockedReason(resolved, catalog))",
            header);

        // The structural branch goes first and returns: the builders of the formed cabecera below it never see a structural one.
        InOrder(plan,
            "if (StructuralCabeceraDraw.IsStructural(configuration))",
            "return StructuralCabeceraDraw.Plan(configuration, catalog, planta,",
            "new PlantaHeaderLayoutBuilder().Build(configuration, catalog)",
            "new LateralHeaderLayoutBuilder().Build(configuration, parameters, catalog)");
    }

    [Fact]
    public void TheProjectionOfACabeceraHasItsOutputBlock()
    {
        var session = Body(Code(Projection), "private static RackProjectionKindSession Cabecera(");

        Assert.Contains("outputBlocking: system => StructuralCabeceraDraw.BlockedReason(system, catalog),", session);
        Assert.DoesNotContain("outputBlocking: system => null", session);
        Assert.Contains("RackViewBatchProducts.HeaderPlan(system, address, catalog)", session);
    }

    // ---- I-72 A-9 (H-4 of the smoke of A-8): the lateral cut of a RACK ------------------------------------------------
    // A rack has ONE type of cabecera (ADR-0054) and the cut of its lateral view is built by the builder of the SYSTEMS.
    // The three routes that redraw a lateral of a Selectivo that already exists went through the redraw of the loose
    // FORMED cabecera, which refuses the cut of a structural rack: «Actualizar» left that view with its old drawing and
    // said nothing. They now go through the methods of the cut of a rack; the methods of the formed one stay as they were.

    private const string SelectivoEdit = "src/RackCad.Plugin/RackSelectivoCommands.cs";
    private const string SelectivoInsert = "src/RackCad.Plugin/RackSelectivoInsertIntegration.cs";
    private const string Variables = "src/RackCad.Plugin/ProjectVariableMutationExecutor.cs";
    private const string SelectiveLateral = "src/RackCad.Application/Systems/Selective/SelectiveLateralBuilder.cs";

    [Fact]
    public void TheCutOfARackIsPlannedByTheBuilderOfTheSystemsAndDrawnByTheSharedWriter()
    {
        var lateral = Code(Lateral);
        // I-92: the composition of the cut moved to Application (SelectiveLateralBuilder.CortePlan) so the panel
        // compares the very plan this service draws. The service only delegates, and builds nothing itself.
        var plan = Body(lateral, "private static HeaderRunPlan CortePlan(");
        Assert.Contains("SelectiveLateralBuilder.CortePlan(cabecera, largueros, catalog, blockName)", plan);
        Assert.DoesNotContain("BuildForSystem(", lateral);

        var shared = Code(SelectiveLateral);
        var composed = Body(shared, "public static HeaderRunPlan CortePlan(RackFrameConfiguration cabecera,");
        InOrder(composed,
            "LateralHeaderParametersFactory.FromConfiguration(cabecera)",
            "new LateralHeaderLayoutBuilder().BuildForSystem(cabecera, parameters, catalog)",
            "instances.AddRange(largueros)",
            "HeaderInstanceGrouper.Group(instances, namePrefix)");
        Assert.DoesNotContain(".Build(", composed);

        var redraw = Body(lateral, "public HeaderPlacementResult RedrawCorteInPlace(");
        Assert.Contains("ViewBlockDraw.RedrawInPlace(", redraw);
        Assert.Contains("catalog => CortePlan(cabecera, largueros, catalog, ReadBlockName(document.Database, blockId))", redraw);

        // PREPARE for a transaction the caller owns (I-47 G9.1): it plans and imports, it opens nothing.
        var prepare = Body(lateral, "internal PreparedViewRedraw PrepareCorteRedraw(");
        Assert.Contains("ViewBlockDraw.PrepareRedraw(", prepare);
        Assert.Contains("catalog => CortePlan(cabecera, largueros, catalog, ReadBlockName(database, blockId))", prepare);
        Assert.DoesNotContain("StartTransaction", prepare);
        Assert.DoesNotContain("LockDocument", prepare);
    }

    [Fact]
    public void TheThreeRoutesThatRedrawALateralOfASelectivoRedrawTheCutOfTheRack()
    {
        // «Actualizar» (RACKEDITAR, the door of the window and «Actualizar todo» share this half).
        var edit = Body(Code(SelectivoEdit), "internal static (int Redrawn, int Erased) ApplySelectiveEdit(");
        Assert.Contains("lateralService.RedrawCorteInPlace(document, lat.BlockId, corte.Cabecera, payload, corte.Largueros, regen: false, products: catalog)", edit);
        Assert.DoesNotContain("lateralService.RedrawInPlace(", edit);

        // The redraw of the sibling views when a new view is inserted.
        var insert = Code(SelectivoInsert);
        Assert.Contains("new LateralHeaderDrawService().PrepareCorteRedraw(document.Database, id, cut.Cabecera, payload, cut.Largueros, products)", insert);
        Assert.DoesNotContain("LateralHeaderDrawService().PrepareRedraw(", insert);

        // The propagation of a project variable.
        var variables = Code(Variables);
        Assert.Contains("lateral.PrepareCorteRedraw( database, view.BlockId, corte.Cabecera, payload, corte.Largueros, catalog)", variables);
        Assert.DoesNotContain("lateral.PrepareRedraw(", variables);
    }

    [Fact]
    public void AViewOfASelectivoThatIsNotRedrawnSaysSoWithItsReason()
    {
        var edit = Body(Code(SelectivoEdit), "internal static (int Redrawn, int Erased) ApplySelectiveEdit(");

        Assert.Contains(
            "void NotRedrawn(string view, HeaderPlacementResult result) => editor.WriteMessage(\"\\nRackCad: no se pudo redibujar \" + view + \"; conserva su dibujo anterior. \" + (result?.ErrorMessage ?? string.Empty));",
            edit);
        // One line per kind of view, each in the branch of the redraw that failed.
        InOrder(edit,
            "new SelectiveFrontalDrawService().RedrawInPlace(", "NotRedrawn(\"la vista frontal del fondo \"",
            "lateralService.RedrawCorteInPlace(", "NotRedrawn(\"la vista lateral del poste \"",
            "new SelectivePlantaDrawService().RedrawInPlace(", "NotRedrawn(\"la vista en planta\", r);");
        Assert.Equal(4, Regex.Matches(edit, Regex.Escape("NotRedrawn(")).Count);
    }

    // ---- What does NOT dispatch ---------------------------------------------------------------------------------------

    [Theory]
    [InlineData(Lateral, "public HeaderPlacementResult DrawAndPlace(")]
    [InlineData(Lateral, "internal PreparedViewRedraw PrepareRedraw(")]
    [InlineData(Lateral, "public HeaderPlacementResult RedrawInPlace(")]
    [InlineData(Lateral, "public HeaderPlacementResult DrawAt(")]
    [InlineData(Planta, "public HeaderPlacementResult DrawAndPlace(")]
    [InlineData(Planta, "public HeaderPlacementResult RedrawInPlace(")]
    [InlineData(Planta, "internal PreparedViewRedraw PrepareRedraw(")]
    public void TheMethodsOfTheDrawServicesThatSelectivoAndTheClassicCallDoNotDispatchByConstruction(string file, string signature)
    {
        // A-4: given a structural cabecera they fail with the reason of the builder of the formed one; they never draw it.
        var method = Body(Code(file), signature);

        // Each one reaches the builder of the formed cabecera, itself or through the PREPARE step of the same service.
        Assert.True(method.Contains("builder.Build(", StringComparison.Ordinal) || method.Contains("PrepareRedraw(", StringComparison.Ordinal),
            signature + " ya no llega al constructor de la formada.");
        Assert.DoesNotContain("Structural", method);
        Assert.DoesNotContain("Construction", method);
    }

    [Fact]
    public void TheStructuralRedrawsDrawAModelThatIsAlreadyResolvedAndBuildNothing()
    {
        foreach (var file in new[] { Lateral, Planta })
        {
            var redraw = Body(Code(file), "public HeaderPlacementResult RedrawStructuralInPlace(");

            Assert.Contains("StructuralCabeceraModel model", redraw);
            Assert.Contains("ViewBlockDraw.RedrawInPlace(", redraw);
            Assert.DoesNotContain("builder.Build(", redraw);
            Assert.DoesNotContain("Resolve(", redraw);
        }
    }

    [Fact]
    public void TheClassicEditorOfCabecerasDoesNotKnowTheStructuralCabecera()
    {
        // RACKEDITAR never reaches it with one (INV-16b): the handler gives its notice and returns.
        var classic = Code(Classic);

        Assert.DoesNotContain("StructuralCabeceraDraw", classic);
        Assert.DoesNotContain("RedrawStructuralInPlace", classic);
        Assert.DoesNotContain("FrameConstruction", classic);
    }
}
