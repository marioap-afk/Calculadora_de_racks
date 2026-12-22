using System.Globalization;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Shared;
using RackCad.Application.Views.Placement; // T6 ui (O-3): RackJigPrompt
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Shared;
using RackCad.Plugin.Drawing;
using RackCad.Plugin.Systems.Dynamic;
using RackCad.Plugin.Systems.Shared;
using RackCad.Plugin.Views;
using RackCad.UI;
using RackCad.UI.Systems.Dynamic;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin
{
    /// <summary>Dynamic (pallet flow) system commands + their draw/edit/payload helpers, plus alias.</summary>
    public sealed class RackDinamicoCommands
    {
        [CommandMethod("RSD")] public void AliasRackSistemaDinamico() => RackSistemaDinamico(); // RACKSISTEMADINAMICO

        /// <summary>
        /// Draws the current lateral representation of a dynamic (pallet flow) system as one block placed with the
        /// mouse. Editable inputs are embedded separately from resolved geometry for deterministic reopen/edit.
        /// </summary>
        [CommandMethod("RACKSISTEMADINAMICO")]
        public void RackSistemaDinamico()
        {
            using var jigPrompt = RackJigPrompt.Scope(RackJigPrompt.DynamicView); // T6 ui (O-3): the jig names the view of the Dinámico
            var document = AcApplication.DocumentManager.MdiActiveDocument;

            if (document == null)
            {
                return;
            }

            try
            {
                // Demo command: pallet/depth stay illustrative, but post + header height honor defaults.json.
                var catalog = LateralHeaderDrawService.LoadCatalog();
                var pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg");
                var postId = !string.IsNullOrWhiteSpace(catalog?.Defaults?.Post) ? catalog.Defaults.Post : CatalogIds.StandardPost;
                var headerHeight = catalog?.Defaults?.DefaultHeaderHeight > 0.0 ? catalog.Defaults.DefaultHeaderHeight : 132.0;
                var resolver = new DynamicRackSystemResolver(catalog);
                var initialDesign = new DynamicRackDesign
                {
                    Pallet = pallet,
                    PalletsDeep = 8,
                    LoadLevels = DynamicRackDefaults.DefaultLoadLevels,
                    FirstLevelHeight = DynamicRackDefaults.DefaultFirstLevelHeight,
                    BeamDepth = DynamicRackDefaults.DefaultBeamDepth,
                    InOutBeamCatalogId = DynamicRackDefaults.InOutBeamCatalogId,
                    HeaderPostCatalogId = postId,
                    ManualHeaderHeightOverride = headerHeight
                };
                var system = resolver.Resolve(initialDesign).System;
                var design = resolver.Snapshot(
                    system,
                    DynamicRackDefaults.DefaultLoadLevels,
                    DynamicRackDefaults.DefaultFirstLevelHeight,
                    DynamicRackDefaults.DefaultBeamDepth,
                    postId);
                // I-05: warn once if the drawing is not in inches, before drawing the new system.
                RackUnitsGuard.WarnIfNotInches(document);
                DrawDynamicView(
                    RackEmbedDocument.ViewLateral,
                    -1,
                    system,
                    design,
                    System.Guid.NewGuid().ToString(),
                    null);
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }

        /// <summary>Builds the requested linked view and runs its placement jig.</summary>
        internal static void DrawDynamicView(
            string view,
            int section,
            DynamicRackSystem system,
            DynamicRackDesign design,
            string id,
            string rackName,
            RackEmbedDocument source = null,
            RackProject innerSource = null)
        {
            var document = AcApplication.DocumentManager.MdiActiveDocument;

            if (document == null || system == null)
            {
                return;
            }

            if (source == null)
            {
                // I-60: a NEW dynamic rack (RSD, the RACKCAD menu) gets the automatic name when none was given; a RACKEDITAR sibling passes its source.
                rackName = Systems.Shared.RackNewRackName.Resolve(document, RackSystemKind.PalletFlow, rackName);
            }

            system.Name = rackName;

            if (string.Equals(view, RackEmbedDocument.ViewLateral, System.StringComparison.OrdinalIgnoreCase)
                && section < 0)
            {
                InsertDynamicLateralSection(document, system, design, id, rackName, source, innerSource);
                return;
            }

            HeaderPlacementResult result;
            var payload = BuildDynamicPayload(design, id, rackName, view, section, source, innerSource);
            if (string.Equals(view, RackEmbedDocument.ViewPlanta, System.StringComparison.OrdinalIgnoreCase))
            {
                result = new DynamicPlantaDrawService().DrawAndPlace(document, system, payload, rackName);
            }
            else if (string.Equals(view, RackEmbedDocument.ViewFrontal, System.StringComparison.OrdinalIgnoreCase))
            {
                result = new DynamicFrontalDrawService().DrawAndPlace(
                    document,
                    system,
                    DynamicEnd(section),
                    payload,
                    rackName);
            }
            else
            {
                result = new DynamicSystemDrawService().DrawAndPlace(
                    document,
                    system,
                    payload,
                    rackName,
                    section);
            }

            document.Editor.WriteMessage("\n" + DescribeSystem(result));
        }

        /// <summary>Summary for a dynamic-system insert (shared shape in <see cref="DescribePlacement"/>).</summary>
        private static string DescribeSystem(HeaderPlacementResult result)
            => RackCommandSupport.DescribePlacement(result, "el sistema", "sistema insertado");

        internal static void EditDynamic(Document document, ObjectId blockId, RackEmbedDocument embed)
        {
            var editor = document.Editor;

            RackProject project;
            try
            {
                project = new RackProjectStore().Deserialize(embed.Design);
            }
            catch (System.Exception ex)
            {
                editor.WriteMessage("\nRackCad: no se pudieron leer los datos del sistema. " + ex.Message);
                return;
            }

            if (project?.DynamicDesign == null)
            {
                editor.WriteMessage("\nRackCad: datos de sistema dinamico invalidos.");
                return;
            }

            var window = new RackDynamicSystemWindow(canInsertInAutoCad: true);
            window.SetDimensionStyles(RackCommandSupport.ReadDimensionStyleNames(document));
            window.LoadExisting(project.DynamicDesign, embed.Id, embed.Name, project);
            RackLegacyEditorAdvisory.Write(); // ADR-0052: classic editor, Legacy
            AcApplication.ShowModalWindow(window);

            if (!window.InsertRequested)
            {
                return;
            }

            ApplyDynamicEdit(document, blockId, embed, project, window);
        }

        /// <summary>
        /// The drawing half of RACKEDITAR on a dynamic system (I-64 A-14, line D): everything EditDynamic did after its window closed, with
        /// the result of the editor as arguments instead of the window, unchanged. RACKEDITAR passes what its window produced; the RackCad
        /// window passes its draft (update only), so a rack is redrawn the same way whatever editor produced the design. It answers how many
        /// views it redrew and how many it erased (zero and zero when it stopped before touching any geometry); RACKEDITAR ignores the answer,
        /// the window uses it so «written» means written (I-08 of the third review).
        /// </summary>
        internal static (int Redrawn, int Erased) ApplyDynamicEdit(Document document, ObjectId blockId, RackEmbedDocument embed, RackProject project, IDynamicEditOutcome window,
            RackCad.Plugin.Views.RackViewRowPlacer row = null) // I-90 (V11): the automatic placement of the window; null = the jig of every view
        {
            var editor = document.Editor;
            var design = window.DesignToInsert;
            var system = window.SystemToInsert;
            var id = string.IsNullOrWhiteSpace(embed.Id) ? window.RackId : embed.Id;
            var name = string.IsNullOrWhiteSpace(window.RackName) ? embed.Name : window.RackName;
            var baseName = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
            system.Name = name;
            RackAuthorizedSiblingBatch authorized = null;
            if (!window.UpdateOnly)
            {
                if (!RackUnsupportedSiblingInsert.TryAuthorize(document, blockId, embed, id, out authorized)) return (0, 0);
            }
            var blocks = !window.UpdateOnly ? authorized.Blocks.ToList() : RackCommandSupport.FindRackBlocks(document, id);
            if (blocks.Count == 0)
            {
                blocks.Add((blockId, embed));
            }

            // PREFLIGHT every linked view's inner design BEFORE touching any geometry: an incompatible-MAJOR or wrong-kind
            // inner RackProjectDocument aborts the WHOLE edit (no partial update, never overwrites it) (I-11).
            var preflight = RackCommandSupport.PreflightInnerSources(blocks, RackSystemKind.PalletFlow, project);
            if (preflight.Aborted)
            {
                editor.WriteMessage("\nRackCad: " + preflight.ErrorMessage);
                return (0, 0);
            }

            // I-05: a NEW linked view will be inserted below (see the "!UpdateOnly" branch); warn once if the drawing is
            // not in inches, BEFORE any block is (re)drawn. A pure update (UpdateOnly) must NOT warn.
            if (!window.UpdateOnly)
            {
                RackUnitsGuard.WarnIfNotInches(document);
            }

            RackViewBatchProductSession<DynamicRackDesign, DynamicRackSystem, RackCad.Application.Drawing.HeaderRunPlan> batchProducts = null;
            RackCad.Application.Views.Batch.RackViewBatchRequest batchRequest = null;
            if (!window.UpdateOnly)
            {
                batchProducts = RackViewBatchProducts.Dynamic(document, system, design, id, name, embed, project, authorized.AuthoredInput, row);
                batchRequest = RackViewBatchProductSession<DynamicRackDesign, DynamicRackSystem,
                    RackCad.Application.Drawing.HeaderRunPlan>.Request(
                        RackCad.Application.Views.Preparation.RackProductSourceKind.ExistingRack,
                        RackSystemKind.PalletFlow, id, window.InsertionRequest.Views);
                if (!batchProducts.PrepareAll(batchRequest, out var batchDiagnostic))
                {
                    editor.WriteMessage("\nRackCad: no se preparo la cola ID18; no se modifico ningun bloque. " + batchDiagnostic);
                    return (0, 0);
                }
            }

            var updatedLateral = 0;
            var updatedFrontal = 0;
            var updatedPlanta = 0;
            var staleViewBlocks = new System.Collections.Generic.List<ObjectId>();
            var catalog = LateralHeaderDrawService.LoadCatalog();
            var lateralCortes = new DynamicSystemLateralBuilder().Cortes(system, catalog);
            var availabilityFacts = new DynamicViewAvailabilityFacts(
                lateralCortes.Select(item => item.PostIndex));
            foreach (var viewBlock in blocks)
            {
                HeaderPlacementResult result;
                var decoded = RackCommandSupport.DecodeView(viewBlock.Embed);
                if (decoded.HasAddress && decoded.Address.Kind == DimensionViewKind.Planta)
                {
                    var payload = BuildDynamicPayload(design, id, name, RackEmbedDocument.ViewPlanta, -1, viewBlock.Embed, preflight.ResolvedByBlock[viewBlock.BlockId]);
                    result = new DynamicPlantaDrawService().RedrawInPlace(
                        document, viewBlock.BlockId, system, payload, regen: false);
                    if (result != null && result.Success)
                    {
                        RackBlockRenamer.SyncName(document, viewBlock.BlockId, RackViewBaseName.LinkedPlanta(baseName));
                        updatedPlanta++;
                    }
                }
                else if (decoded.HasAddress && decoded.Address.Kind == DimensionViewKind.Frontal)
                {
                    var end = decoded.Address.Variant.FlowEnd == RackFlowEnd.Entrance
                        ? DynamicRackEnd.Entrance
                        : DynamicRackEnd.Exit;
                    var section = (int)end;
                    var payload = BuildDynamicPayload(design, id, name, RackEmbedDocument.ViewFrontal, section, viewBlock.Embed, preflight.ResolvedByBlock[viewBlock.BlockId]);
                    result = new DynamicFrontalDrawService().RedrawInPlace(
                        document, viewBlock.BlockId, system, end, payload, regen: false);
                    if (result != null && result.Success)
                    {
                        RackBlockRenamer.SyncName(
                            document,
                            viewBlock.BlockId,
                            RackViewBaseName.LinkedFlowEnd(
                                baseName,
                                end == DynamicRackEnd.Entrance ? RackFlowEnd.Entrance : RackFlowEnd.Exit));
                        updatedFrontal++;
                    }
                }
                else
                {
                    // Legacy dynamic embeds did not carry View/Section; they become the first post's linked cut.
                    var postIndex = decoded.HasAddress && decoded.Address.Variant.Kind == RackViewVariantKind.Post
                        ? decoded.Address.Variant.Index
                        : System.Math.Max(0, viewBlock.Embed?.Section ?? -1);
                    var availability = RackViewAvailability.Evaluate(decoded, availabilityFacts);
                    var corte = availability.Status == RackViewAvailabilityStatus.Available
                        ? lateralCortes.FirstOrDefault(item => item.PostIndex == postIndex)
                        : null;
                    if (corte == null)
                    {
                        staleViewBlocks.Add(viewBlock.BlockId);
                        continue;
                    }

                    var payload = BuildDynamicPayload(design, id, name, RackEmbedDocument.ViewLateral, postIndex, viewBlock.Embed, preflight.ResolvedByBlock[viewBlock.BlockId]);
                    result = new DynamicSystemDrawService().RedrawInPlace(
                        document,
                        viewBlock.BlockId,
                        system,
                        payload,
                        regen: false,
                        postIndex: postIndex);
                    if (result != null && result.Success)
                    {
                        RackBlockRenamer.SyncName(
                            document,
                            viewBlock.BlockId,
                            RackViewBaseName.LinkedLateral(baseName, postIndex));
                        updatedLateral++;
                    }
                }
            }

            var survivors = blocks.Count - staleViewBlocks.Count;
            var erasedPhantoms = staleViewBlocks.Count > 0 && survivors > 0
                ? RackCommandSupport.EraseViewBlocks(document, staleViewBlocks)
                : 0;

            if (updatedLateral + updatedFrontal + updatedPlanta + erasedPhantoms > 0)
            {
                if (!RackUpdateAllScope.IsActive) document.Editor.Regen();
            }

            if (updatedLateral + updatedFrontal + updatedPlanta > 0)
            {
                DrawingTemplatesData.AdoptTemplates(document, design?.CabeceraTemplate, project?.DynamicDesign?.CabeceraTemplate); // I-76
            }

            if (!window.UpdateOnly)
            {
                // T6 b1 (I-02 of the review of B-1): the queue places the new views only when every view that remains was redrawn; the
                // obsolete views of a rack with no survivor wait for the first new view (RackInsertRedrawOutcome).
                var batch = RackViewBatchExecution.Run(document, batchProducts, batchRequest,
                    _ => RackCad.Application.Views.Batch.RackInsertRedrawOutcome.Of(
                        blocks.Count, staleViewBlocks.Count, updatedLateral + updatedFrontal + updatedPlanta, erasedPhantoms));
                if (RackCad.Application.Views.Batch.RackInsertRedrawOutcome.ErasesStaleAfterPlacement(blocks.Count, staleViewBlocks.Count))
                {
                    erasedPhantoms = batch.Report.PlacedCount > 0 ? RackCommandSupport.EraseViewBlocks(document, staleViewBlocks) : 0;
                    editor.WriteMessage("\nRackCad: " + RackCad.Application.Views.Batch.RackInsertRedrawOutcome.StaleAfterPlacementText(
                        staleViewBlocks.Count, erasedPhantoms, batch.Report.PlacedCount));
                }

                return (updatedLateral + updatedFrontal + updatedPlanta, erasedPhantoms);
            }

            editor.WriteMessage(updatedLateral + updatedFrontal + updatedPlanta > 0
                ? "\nRackCad: sistema actualizado; vistas redibujadas (lateral x"
                    + updatedLateral.ToString(CultureInfo.InvariantCulture) + ", frontal x"
                    + updatedFrontal.ToString(CultureInfo.InvariantCulture) + ", planta x"
                    + updatedPlanta.ToString(CultureInfo.InvariantCulture) + ")."
                : "\nRackCad: no se pudo actualizar el sistema.");
            return (updatedLateral + updatedFrontal + updatedPlanta, erasedPhantoms);
        }

        /// <summary>Prompts for one transverse post and inserts its linked lateral section.</summary>
        private static void InsertDynamicLateralSection(
            Document document,
            DynamicRackSystem system,
            DynamicRackDesign design,
            string id,
            string name,
            RackEmbedDocument source = null,
            RackProject innerSource = null)
        {
            if (document == null || system == null)
            {
                return;
            }

            var editor = document.Editor;
            var cortes = new DynamicSystemLateralBuilder().Cortes(
                system,
                LateralHeaderDrawService.LoadCatalog());
            if (cortes.Count == 0)
            {
                editor.WriteMessage("\nRackCad: no hay cortes laterales que dibujar.");
                return;
            }

            var options = new PromptIntegerOptions("\nQue corte lateral insertar (numero de poste)?")
            {
                LowerLimit = 1,
                UpperLimit = cortes.Max(corte => corte.PostIndex) + 1,
                DefaultValue = 1,
                UseDefaultValue = true,
                AllowNone = false
            };
            var pick = editor.GetInteger(options);
            if (pick.Status != PromptStatus.OK)
            {
                return;
            }

            var corte = cortes.FirstOrDefault(item => item.PostIndex == pick.Value - 1);
            if (corte == null)
            {
                editor.WriteMessage("\nRackCad: el poste " + pick.Value.ToString(CultureInfo.InvariantCulture) + " no tiene corte lateral.");
                return;
            }

            var baseName = string.IsNullOrWhiteSpace(name) ? "Dinamico" : name.Trim();
            var sectionName = RackViewBaseName.LinkedLateral(baseName, pick.Value - 1);
            var payload = BuildDynamicPayload(
                design,
                id,
                name,
                RackEmbedDocument.ViewLateral,
                corte.PostIndex,
                source,
                innerSource);
            var result = new DynamicSystemDrawService().DrawAndPlace(
                document,
                system,
                payload,
                sectionName,
                corte.PostIndex);
            editor.WriteMessage(result != null && result.Success
                ? "\nRackCad: corte lateral del poste " + pick.Value.ToString(CultureInfo.InvariantCulture) + " insertado y ligado al sistema."
                : "\nRackCad: no se pudo insertar el corte lateral. " + (result?.ErrorMessage ?? string.Empty));
        }

        /// <summary>Wraps a dynamic system in the uniform embed envelope; reuses the project store for the design JSON.</summary>
        internal static string BuildDynamicPayload(
            DynamicRackDesign design,
            string id,
            string name,
            string view = RackEmbedDocument.ViewLateral,
            int section = -1,
            RackEmbedDocument source = null,
            RackProject innerSource = null)
        {
            if (design == null)
            {
                return null;
            }

            // The inner Design of a dynamic block is itself a RackProjectDocument — a boundary INDEPENDENT of the envelope
            // (I-11). <paramref name="innerSource"/> is the ALREADY-RESOLVED source project (the block's own on a redraw,
            // the initiating/library project on a new/library insert, or null for a fresh one); the resolution + preflight
            // that rejects an incompatible inner design happens in the caller before any block is touched.
            var designJson = new RackProjectStore().Serialize(RackProject.ForDynamic(design).WithSourceMetadataFrom(innerSource));
            var embed = RackEmbedComposer.Compose(
                source, RackEmbedDocument.KindDynamic, id, name,
                string.IsNullOrWhiteSpace(view) ? RackEmbedDocument.ViewLateral : view, section, designJson);
            return new RackEmbedStore().Serialize(embed);
        }

        private static bool IsDynamicFrontal(RackEmbedDocument embed)
        {
            var decoded = RackCommandSupport.DecodeView(embed);
            return decoded.HasAddress && decoded.Address.Kind == DimensionViewKind.Frontal;
        }

        private static DynamicRackEnd DynamicEnd(int section)
        {
            // Historical rule characterized by CT-04 V2: section == (int)DynamicRackEnd.Entrance ? Entrance : Exit.
            var decoded = RackViewCodec.Decode(RackEmbedDocument.KindDynamic, RackEmbedDocument.ViewFrontal, section);
            return decoded.Address.Variant.FlowEnd == RackFlowEnd.Entrance
                ? DynamicRackEnd.Entrance
                : DynamicRackEnd.Exit;
        }
    }
}
