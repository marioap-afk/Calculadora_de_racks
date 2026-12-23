using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using RackCad.Application.Catalogs;
using RackCad.Application.Diagnostics;
using RackCad.Application.Drawing;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin.Drawing
{
    /// <summary>
    /// AutoCAD-side orchestration for drawing a lateral header: it loads the catalog, builds the pure plan
    /// from the editor model, turns it into a single AutoCAD block, and lets the user place that block with
    /// the mouse (jig). The geometry itself stays in the pure Application layer; this is the only place that
    /// touches the AutoCAD API. It must run after any modal window has closed so the editor is interactive.
    /// </summary>
    public sealed class LateralHeaderDrawService
    {
        private readonly LateralHeaderLayoutBuilder builder = new LateralHeaderLayoutBuilder();
        private readonly LateralHeaderDrawer drawer = new LateralHeaderDrawer();

        public HeaderPlacementResult DrawAndPlace(Document document, RackFrameConfiguration configuration, string payloadJson = null, string rackName = null, IReadOnlyList<HeaderBlockInstance> extraInstances = null)
        {
            if (document == null)
            {
                return HeaderPlacementResult.Failure("No hay un dibujo activo en AutoCAD.");
            }

            if (configuration == null)
            {
                return HeaderPlacementResult.Failure("No hay configuracion para dibujar.");
            }

            try
            {
                var parameters = LateralHeaderParametersFactory.FromConfiguration(configuration);
                var catalog = LoadCatalog();
                var layout = Merge(builder.Build(configuration, parameters, catalog), extraInstances);
                var blockName = RackViewBaseName.CabeceraLateral(catalog, configuration, rackName);

                return PlaceLayout(document, catalog, layout, blockName, payloadJson);
            }
            catch (Exception ex)
            {
                return HeaderPlacementResult.Failure(ex.Message);
            }
        }

        /// <summary>
        /// PREPARE — resolve the catalog, build the layout and group the plan, and IMPORT what the plan needs,
        /// all BEFORE the semantic transaction opens (I-47 G9.1). Meant to be called inside the caller's lock.
        /// </summary>
        internal PreparedViewRedraw PrepareRedraw(
            Database database,
            ObjectId blockId,
            RackFrameConfiguration configuration,
            string payloadJson,
            IReadOnlyList<HeaderBlockInstance> extraInstances = null)
        {
            if (database == null)
            {
                throw new InvalidOperationException("No hay un dibujo activo en AutoCAD.");
            }

            if (configuration == null || blockId.IsNull)
            {
                throw new InvalidOperationException("No hay cabecera para actualizar.");
            }

            var parameters = LateralHeaderParametersFactory.FromConfiguration(configuration);
            var catalog = LoadCatalog();
            var layout = Merge(builder.Build(configuration, parameters, catalog), extraInstances);

            // ARRAY pattern: group identical pieces of the corte into nested defs referenced N times (same
            // optimization as frontal/planta). The redefine creates fresh nested defs and purges the prior run's.
            var plan = HeaderInstanceGrouper.Group(layout.Instances, ReadBlockName(database, blockId));
            BlockLibraryImporter.EnsureForPlan(database, plan);

            return new PreparedViewRedraw(blockId, drawer, plan, payloadJson, catalog);
        }

        /// <summary>
        /// MUTATE — redefine inside a transaction THE CALLER owns. It does not lock, does not open or commit a
        /// transaction, does not regen and does not import; and it goes STRAIGHT to the shared primitive,
        /// because routing back through a self-owned wrapper would reintroduce the per-block commit that makes
        /// a multi-rack propagation non-atomic.
        /// </summary>
        internal LateralHeaderDrawOutcome RedrawInTransaction(
            Database database,
            Transaction transaction,
            PreparedViewRedraw prepared,
            out IReadOnlyCollection<ObjectId> staleDefinitions)
            => SystemBlockWriter.RedefineInTransaction(
                database,
                transaction,
                prepared.Drawer,
                prepared.BlockId,
                prepared.Plan,
                prepared.PayloadJson,
                out staleDefinitions);

        /// <summary>Redraw an existing cabecera's block DEFINITION in place; every copy updates on regen. Extra
        /// instances (e.g. a selective corte's largueros) are drawn together with the cabecera. Pass
        /// <paramref name="regen"/> = false when redrawing several blocks in a loop and regen once at the end.</summary>
        public HeaderPlacementResult RedrawInPlace(Document document, ObjectId blockId, RackFrameConfiguration configuration, string payloadJson, IReadOnlyList<HeaderBlockInstance> extraInstances = null, bool regen = true)
        {
            if (document == null)
            {
                return HeaderPlacementResult.Failure("No hay un dibujo activo en AutoCAD.");
            }

            if (configuration == null || blockId.IsNull)
            {
                return HeaderPlacementResult.Failure("No hay cabecera para actualizar.");
            }

            try
            {
                var database = document.Database;

                LateralHeaderDrawOutcome outcome;
                IReadOnlyCollection<ObjectId> staleDefs;
                PreparedViewRedraw prepared;

                using (document.LockDocument())
                {
                    // PREPARE — through the same seam a caller-owned transaction uses, so both paths prepare
                    // identically: importing can mutate the database on its own account (I-47 G9).
                    prepared = PrepareRedraw(database, blockId, configuration, payloadJson, extraInstances);

                    using (var transaction = database.TransactionManager.StartTransaction())
                    {
                        // MUTATE — the SAME primitive the caller-owned path reaches.
                        outcome = RedrawInTransaction(database, transaction, prepared, out staleDefs);
                        transaction.Commit();
                    }

                    // POST — purge after commit, then the one guarded regen, both through the shared helpers.
                    SystemBlockWriter.PurgeAfterCommit(database, staleDefs);
                    SystemBlockWriter.ApplyRegen(document, regen);
                }

                // Report pieces skipped during the redraw too — an edit can lose blocks just like an insert.
                return new HeaderPlacementResult(true, true, null, DescribeMissing(prepared.Catalog, outcome), outcome);
            }
            catch (Exception ex)
            {
                return HeaderPlacementResult.Failure(ex.Message);
            }
        }

        /// <summary>
        /// I-72 (ADR-0053) — redraws the LATERAL view of a STRUCTURAL BOLTED cabecera in place, from a model that is
        /// ALREADY resolved. It is a method of its own on purpose: <see cref="RedrawInPlace"/> and the other methods
        /// of this service are the ones Selectivo calls and they do not dispatch by construction — given a structural
        /// cabecera their builder refuses it. The caller resolved the cabecera once, whole, before touching any block
        /// (<see cref="StructuralCabeceraDraw"/>); nothing is resolved or built here.
        /// </summary>
        public HeaderPlacementResult RedrawStructuralInPlace(Document document, ObjectId blockId, StructuralCabeceraModel model, string payloadJson, bool regen = true)
            => ViewBlockDraw.RedrawInPlace(
                document,
                blockId,
                model != null && !blockId.IsNull,
                "No hay cabecera para actualizar.",
                drawer,
                catalog => StructuralCabeceraDraw.LateralPlan(model, ReadBlockName(document.Database, blockId)),
                payloadJson,
                regen);

        /// <summary>PREPARE of the same redraw by a change of variables (I-74 Lote 20); its MUTATE is <see cref="RedrawInTransaction"/>.</summary>
        internal PreparedViewRedraw PrepareStructuralRedraw(Database database, ObjectId blockId, StructuralCabeceraModel model, string payloadJson)
            => ViewBlockDraw.PrepareRedraw(
                database,
                blockId,
                model != null && !blockId.IsNull,
                "No hay cabecera para actualizar.",
                drawer,
                catalog => StructuralCabeceraDraw.LateralPlan(model, ReadBlockName(database, blockId)),
                payloadJson);

        /// <summary>
        /// I-72 A-9 (H-4) — redraws in place the lateral CORTE of a RACK: the cabecera of the cut, of the type the rack
        /// has, with the largueros of the cut. A rack has one type of cabecera (ADR-0054) and its cut is built by the
        /// builder of the SYSTEMS, which is the one that knows both types; <see cref="RedrawInPlace"/> is the redraw of
        /// the loose formed cabecera and refuses the cut of a rack that is not formed, so the lateral view of such a
        /// rack kept its old drawing while its other views changed.
        /// </summary>
        public HeaderPlacementResult RedrawCorteInPlace(Document document, ObjectId blockId, RackFrameConfiguration cabecera, string payloadJson, IReadOnlyList<HeaderBlockInstance> largueros, bool regen = true, RackCatalog products = null)
            => ViewBlockDraw.RedrawInPlace(
                document,
                blockId,
                cabecera != null && !blockId.IsNull,
                "No hay cabecera para actualizar.",
                drawer,
                catalog => CortePlan(cabecera, largueros, catalog, ReadBlockName(document.Database, blockId)),
                payloadJson,
                regen, products);

        /// <summary>
        /// I-72 A-9 (H-4) — PREPARE of the lateral corte of a rack, for a transaction the caller owns: the same plan
        /// <see cref="RedrawCorteInPlace"/> draws, imported before that transaction opens. The MUTATE step is
        /// <see cref="RedrawInTransaction"/>, the one of every view.
        /// </summary>
        internal PreparedViewRedraw PrepareCorteRedraw(Database database, ObjectId blockId, RackFrameConfiguration cabecera, string payloadJson, IReadOnlyList<HeaderBlockInstance> largueros, RackCatalog products = null)
            => ViewBlockDraw.PrepareRedraw(
                database,
                blockId,
                cabecera != null && !blockId.IsNull,
                "No hay cabecera para actualizar.",
                drawer,
                catalog => CortePlan(cabecera, largueros, catalog, ReadBlockName(database, blockId)),
                payloadJson, products);

        /// <summary>The plan of the corte of a rack: its cabecera, by the builder of the systems, and its largueros, grouped as every view is.</summary>
        /// <remarks>I-92: the one composition of <see cref="RackCad.Application.Systems.Selective.SelectiveLateralBuilder.CortePlan(RackFrameConfiguration, IReadOnlyList{HeaderBlockInstance}, RackCatalog, string)"/>, which the panel compares.</remarks>
        private static HeaderRunPlan CortePlan(RackFrameConfiguration cabecera, IReadOnlyList<HeaderBlockInstance> largueros, RackCatalog catalog, string blockName)
            => RackCad.Application.Systems.Selective.SelectiveLateralBuilder.CortePlan(cabecera, largueros, catalog, blockName);

        /// <summary>
        /// Draw one cabecera as its own block at a GIVEN point (no jig), embedding its payload on the definition.
        /// Used to lay out a selective run's lateral "cortes" (one cabecera block per post) in a single action.
        /// </summary>
        public HeaderPlacementResult DrawAt(Document document, RackFrameConfiguration configuration, Point3d insertion, string payloadJson = null, string rackName = null)
        {
            if (document == null)
            {
                return HeaderPlacementResult.Failure("No hay un dibujo activo en AutoCAD.");
            }

            if (configuration == null)
            {
                return HeaderPlacementResult.Failure("No hay configuracion para dibujar.");
            }

            try
            {
                var parameters = LateralHeaderParametersFactory.FromConfiguration(configuration);
                var catalog = LoadCatalog();
                var layout = builder.Build(configuration, parameters, catalog);
                var blockName = RackViewBaseName.CabeceraLateral(catalog, configuration, rackName);

                var block = CreateBlock(document, layout, blockName, payloadJson);
                var placedId = BlockPlacement.AppendReference(document, block.DefinitionId, insertion);

                return new HeaderPlacementResult(true, !placedId.IsNull, block.BlockName, DescribeMissing(catalog, block.Outcome), block.Outcome)
                {
                    PlacedId = placedId
                };
            }
            catch (Exception ex)
            {
                return HeaderPlacementResult.Failure(ex.Message);
            }
        }

        /// <summary>Merge extra loose instances (e.g. a selective corte's largueros) into the cabecera layout so they
        /// draw as one block. Returns the original layout when there is nothing to add.</summary>
        private static LateralHeaderLayout Merge(LateralHeaderLayout layout, IReadOnlyList<HeaderBlockInstance> extra)
        {
            if (extra == null || extra.Count == 0)
            {
                return layout;
            }

            var all = new List<HeaderBlockInstance>(layout.Instances);
            all.AddRange(extra);
            return new LateralHeaderLayout(all, layout.HorizontalLength, layout.HorizontalCount, layout.DiagonalCount, layout.ClosingGap);
        }

        /// <summary>
        /// Turn an already-built plan into one AutoCAD block and let the user place it with the mouse.
        /// Shared by the single header and the whole dynamic system.
        /// </summary>
        public HeaderPlacementResult PlaceLayout(Document document, RackCatalog catalog, LateralHeaderLayout layout, string blockName, string payloadJson = null)
        {
            if (document == null)
            {
                return HeaderPlacementResult.Failure("No hay un dibujo activo en AutoCAD.");
            }

            try
            {
                var block = CreateBlock(document, layout, blockName, payloadJson);
                return PlaceAndReport(document, catalog, block);
            }
            catch (Exception ex)
            {
                return HeaderPlacementResult.Failure(ex.Message);
            }
        }

        /// <summary>Jig-place an already-created block and report the outcome. Facade over
        /// <see cref="BlockPlacement.PlaceAndReport"/> (I-16 F2); public so every DrawService keeps its API.</summary>
        public HeaderPlacementResult PlaceAndReport(Document document, RackCatalog catalog, LateralHeaderBlockResult block)
            => BlockPlacement.PlaceAndReport(document, catalog, block);

        private LateralHeaderBlockResult CreateBlock(Document document, LateralHeaderLayout layout, string blockName, string payloadJson = null)
        {
            var database = document.Database;

            // ARRAY pattern: collapse identical pieces (largueros, postes…) into nested defs referenced N times, so N
            // pieces cost ONE dynamic-parameter evaluation instead of N (see the autocad-insert-perf memory). Singletons,
            // annotations and cotas stay loose. Matters most for a selective corte with many equal largueros per nivel.
            var plan = HeaderInstanceGrouper.Group(layout.Instances, blockName);

            using (document.LockDocument())
            {
                // Import any block definitions the drawing is missing (from the library DWG) before drawing.
                BlockLibraryImporter.EnsureForPlan(database, plan);

                using (var transaction = database.TransactionManager.StartTransaction())
                {
                    var result = drawer.CreateSystemBlock(database, transaction, plan, blockName);

                    // Payload on the DEFINITION so every reference/copy shares it and the cabecera can be reopened.
                    if (!string.IsNullOrEmpty(payloadJson))
                    {
                        RackBlockData.Write(transaction, result.DefinitionId, payloadJson);
                    }

                    transaction.Commit();

                    // CreateSystemBlock reports an EMPTY layout and an InsertedCount that also tallies the nested-def
                    // prototypes (proto + N refs), which would inflate the single cabecera's "N piezas". Rebuild the
                    // outcome with the REAL layout (for the horizontal/diagonal counts RackFrameCommands.Cabecera reads)
                    // and the real drawn-piece count (all pieces present = layout size; less any whose block was missing).
                    var drawnPieces = layout.Instances.Count - result.Outcome.MissingInstances.Count;
                    var outcome = new LateralHeaderDrawOutcome(layout, drawnPieces, result.Outcome.MissingInstances);
                    return new LateralHeaderBlockResult(result.DefinitionId, result.BlockName, outcome);
                }
            }
        }

        /// <summary>Best-effort read of a block definition's name (used as a stable nested-def prefix on redraw); "Corte" on failure.</summary>
        private static string ReadBlockName(Database database, ObjectId blockId)
        {
            try
            {
                using (var transaction = database.TransactionManager.StartOpenCloseTransaction())
                {
                    var name = ((BlockTableRecord)transaction.GetObject(blockId, OpenMode.ForRead)).Name;
                    transaction.Commit();
                    return string.IsNullOrWhiteSpace(name) ? "Corte" : name;
                }
            }
            catch (Exception ex)
            {
                RackLog.Exception("Leer nombre de bloque", ex);
                return "Corte";
            }
        }

        /// <summary>Facade over <see cref="BlockPlacement.DescribeMissing"/> (I-16 F2); kept so SystemBlockWriter
        /// and this service's own edit/insert paths report missing blocks without changing.</summary>
        internal static string[] DescribeMissing(RackCatalog catalog, LateralHeaderDrawOutcome outcome)
            => BlockPlacement.DescribeMissing(catalog, outcome);

        /// <summary>Forwards to <see cref="RackCatalogLoader.Load"/> (I-16 F2 extraction). Kept as a public
        /// facade so the existing command call-sites (cabecera, dinamico, cama, selectivo, BOM) do not change.</summary>
        public static RackCatalog LoadCatalog() => RackCatalogLoader.Load();

    }

    /// <summary>
    /// I-72 (ADR-0053; Proposal §6) — the ONE place the Plugin resolves a STRUCTURAL BOLTED cabecera in order to draw
    /// it, for the three drawing routes of the loose cabecera («Actualizar» through the door of the window, the
    /// insertion of views, and the projection).
    /// <para>
    /// A cabecera is resolved ONCE and WHOLE — lateral and planta — before any block is touched: the routes ask here
    /// first, and every view they then draw comes out of that same resolved model. With reasons instead of a model
    /// there is nothing to draw in ANY view, so a route cannot redefine one view and skip the other.
    /// </para>
    /// <para>
    /// "Once" is kept per cabecera INSTANCE: the instance a route draws is its own copy (the door copies the one of
    /// the window; a projection session materializes its own), it is not written to after it is handed over, and it
    /// does not outlive the command. So the gate of a route, the queue of its new views and the redraw of its views
    /// all read one resolution, even if the catalog files change in between.
    /// </para>
    /// A formed cabecera is never resolved here: it goes on to its own builders, exactly as before.
    /// </summary>
    internal static class StructuralCabeceraDraw
    {
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<RackFrameConfiguration, StructuralCabeceraResolution> Resolved
            = new System.Runtime.CompilerServices.ConditionalWeakTable<RackFrameConfiguration, StructuralCabeceraResolution>();

        internal static bool IsStructural(RackFrameConfiguration configuration)
            => configuration != null && configuration.Construction == FrameConstruction.StructuralBolted;

        /// <summary>The resolution of a structural cabecera: the one made the first time this instance was asked about.</summary>
        internal static StructuralCabeceraResolution Resolve(RackFrameConfiguration configuration, RackCatalog catalog)
            => Resolved.GetValue(configuration, cabecera => LooseCabecera.Resolve(cabecera, catalog));

        /// <summary>
        /// Why the cabecera cannot be drawn: the reasons of the resolver, as one message. Null when it can — always,
        /// for a formed cabecera, which is not filtered here.
        /// </summary>
        internal static string BlockedReason(RackFrameConfiguration configuration, RackCatalog catalog)
        {
            if (!IsStructural(configuration)) return null;
            var resolution = Resolve(configuration, catalog);
            return resolution.IsResolved ? null : LooseCabecera.Reason(resolution.Reasons);
        }

        /// <summary>
        /// The gate of a drawing route. True with a null <paramref name="model"/> for a formed cabecera (the route
        /// runs its formed steps); true with the model for a structural one that resolves; false, with the reason
        /// written on the command line, for one that does not — the route then touches no block.
        /// </summary>
        internal static bool TryResolve(RackFrameConfiguration configuration, Editor editor, out StructuralCabeceraModel model)
        {
            model = null;
            if (!IsStructural(configuration)) return true;
            var resolution = Resolve(configuration, LateralHeaderDrawService.LoadCatalog());
            if (resolution.IsResolved)
            {
                model = resolution.Model;
                return true;
            }

            editor?.WriteMessage("\nRackCad: " + LooseCabecera.Reason(resolution.Reasons) + " No se modificó ningún bloque.");
            return false;
        }

        /// <summary>The plan of a view, for the routes that prepare a view from the cabecera. Throws with the reasons when it does not resolve.</summary>
        internal static HeaderRunPlan Plan(RackFrameConfiguration configuration, RackCatalog catalog, bool planta, string blockName)
        {
            var resolution = Resolve(configuration, catalog);
            if (!resolution.IsResolved) throw new InvalidOperationException(LooseCabecera.Reason(resolution.Reasons));
            return planta ? PlantaPlan(resolution.Model, blockName) : LateralPlan(resolution.Model, blockName);
        }

        internal static HeaderRunPlan LateralPlan(StructuralCabeceraModel model, string blockName)
            => HeaderInstanceGrouper.Group(model.Lateral, blockName);

        internal static HeaderRunPlan PlantaPlan(StructuralCabeceraModel model, string blockName)
            => HeaderInstanceGrouper.Group(model.Planta, blockName);
    }

    /// <summary>Plain-data result the command uses to report what happened to the user.</summary>
    public sealed class HeaderPlacementResult
    {
        public HeaderPlacementResult(bool success, bool placed, string blockName, string[] missingBlocks, LateralHeaderDrawOutcome outcome)
        {
            Success = success;
            Placed = placed;
            BlockName = blockName;
            MissingBlocks = missingBlocks ?? Array.Empty<string>();
            Outcome = outcome;
        }

        public bool Success { get; }
        public bool Placed { get; }
        public string BlockName { get; }
        public string[] MissingBlocks { get; }
        public LateralHeaderDrawOutcome Outcome { get; }
        public string ErrorMessage { get; private set; }

        /// <summary>Id of the placed top-level block reference (<see cref="ObjectId.Null"/> if not placed) — used to tag it with the rack payload.</summary>
        public ObjectId PlacedId { get; set; }

        public bool HasMissingBlocks => MissingBlocks.Length > 0;

        public static HeaderPlacementResult Failure(string message) =>
            new HeaderPlacementResult(false, false, null, Array.Empty<string>(), null) { ErrorMessage = message };
    }
}
