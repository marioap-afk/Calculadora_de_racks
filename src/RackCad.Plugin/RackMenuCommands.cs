using Autodesk.AutoCAD.Runtime;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Shared;
using RackCad.Application.Views.Placement; // T6 ui (O-3): RackJigPrompt
using RackCad.Application.Views.Preparation;
using RackCad.Application.Views.Policy;
using RackCad.Plugin.KindHandlers;
using RackCad.Plugin.Views;
using RackCad.UI;
using RackCad.UI.Editor;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin
{
    /// <summary>
    /// The RackCad entry points (RACKCAD, the classic menu RACKMENU, RACKNUEVO and RACKBIBLIOTECA) and the round-trip editor
    /// (RACKEDITAR), plus their aliases. Each rack type's commands live in its own RackXCommands class; the menu, RACKNUEVO,
    /// RACKBIBLIOTECA and RACKEDITAR dispatch into those classes' internal static draw/edit entry points, and the cross-type helpers
    /// live in <see cref="RackCommandSupport"/>.
    ///
    /// I-64 A-14 (phase 1): RACKCAD and RK open the RackCad window, which does not block AutoCAD. The classic menu stays reachable from
    /// the window as RACKMENU while the sections migrate; RACKNUEVO and RACKBIBLIOTECA are the doors of the window to the editor of a new
    /// system and to the design library, and they run the very same flows and the very same dispatch as the menu.
    /// </summary>
    public sealed class RackMenuCommands
    {
        [CommandMethod("RK")]  public void AliasRackCad() => RackCad();                    // ventana RackCad
        [CommandMethod("RED")] public void AliasRackEditar() => RackEditar();              // RACKEDITAR

        /// <summary>Main entry point: opens the RackCad window (I-64 A-14), the same palette RACKPANEL shows.</summary>
        [CommandMethod("RACKCAD")]
        public void RackCad()
        {
            try
            {
                Workspace.WorkspacePanelCommand.ShowRackCadWindow();
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }

        /// <summary>The classic menu, where the user picks what to design. The RackCad window offers it while the sections migrate.</summary>
        [CommandMethod("RACKMENU")]
        public void RackMenu()
        {
            try
            {
                var document = AcApplication.DocumentManager.MdiActiveDocument;
                var menu = new RackMainMenuWindow(
                    canInsertInAutoCad: true,
                    dimensionStyles: RackCommandSupport.ReadDimensionStyleNames(document));
                RackLegacyEditorAdvisory.Write(); // ADR-0052: classic editor, Legacy
                AcApplication.ShowModalWindow(menu);

                // A structural section is NOT a rack: no system kind, no design payload, no round-trip. It
                // travels as a typed ACTION rather than as an InsertionRequest, and it runs the very same flow
                // RACKSECCION runs — the menu adds a door, not a second generator. Dispatched here, after the
                // modal window closed, because the flow asks for an insertion point and needs the editor free.
                if (menu.RequestedAction == MainMenuAction.GenerateStructuralSection)
                {
                    StructuralSectionCommandFlow.Run(document);
                    return;
                }

                // T6 rl: RACKVARIABLES and RACKPROPIEDADES open the RackCad window; their classic windows stay in this menu, the same loops.
                if (menu.RequestedAction == MainMenuAction.ProjectVariablesClassic)
                {
                    new RackVariablesCommands().RackVariablesClassic();
                    return;
                }

                if (menu.RequestedAction == MainMenuAction.CustomPropertiesClassic)
                {
                    new RackPropiedadesCommands().RackPropiedadesClassic();
                    return;
                }

                DispatchInsertion(document, menu.InsertionRequest);
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }

        /// <summary>
        /// RACKNUEVO (I-64 A-14): the editor of a new system, named by its keyword, with the very path of the button of the menu: the same
        /// module of the registry and the same dispatch. The RackCad window types it with the keyword; it can be typed by hand as well.
        /// </summary>
        [CommandMethod("RACKNUEVO")]
        public void RackNuevo()
        {
            try
            {
                var document = AcApplication.DocumentManager.MdiActiveDocument;
                if (document == null) return;

                var options = new Autodesk.AutoCAD.EditorInput.PromptKeywordOptions("\nSistema nuevo");
                foreach (var keyword in global::RackCad.Application.VentanaRackCad.RackCadClassicCommands.NewKeywords) options.Keywords.Add(keyword);
                options.AppendKeywordsToMessage = true;
                var answer = document.Editor.GetKeywords(options);
                if (answer.Status != Autodesk.AutoCAD.EditorInput.PromptStatus.OK) return;
                if (!global::RackCad.Application.VentanaRackCad.RackCadClassicCommands.TryKindOfKeyword(answer.StringResult, out var kind)) return;

                var styles = RackCommandSupport.ReadDimensionStyleNames(document);
                var host = new global::RackCad.UI.VentanaRackCad.RackModalHostWindow(
                    owner => global::RackCad.UI.VentanaRackCad.RackCadClassicFlows.OpenForNew(owner, kind, styles));
                RackLegacyEditorAdvisory.Write(); // ADR-0052: classic editor, Legacy
                AcApplication.ShowModalWindow(host.Window);
                host.ThrowIfFailed();

                DispatchInsertion(document, host.Result as RackInsertionRequest);
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }

        /// <summary>
        /// RACKBIBLIOTECA (I-64 A-14): the design library of the menu and, when the user picks a design, its editor, with the same dispatch.
        /// </summary>
        [CommandMethod("RACKBIBLIOTECA")]
        public void RackBiblioteca()
        {
            try
            {
                var document = AcApplication.DocumentManager.MdiActiveDocument;
                if (document == null) return;

                var styles = RackCommandSupport.ReadDimensionStyleNames(document);
                var host = new global::RackCad.UI.VentanaRackCad.RackModalHostWindow(
                    owner => global::RackCad.UI.VentanaRackCad.RackCadClassicFlows.OpenFromLibrary(owner, styles));
                RackLegacyEditorAdvisory.Write(); // ADR-0052: classic editor, Legacy
                AcApplication.ShowModalWindow(host.Window);
                host.ThrowIfFailed();

                DispatchInsertion(document, host.Result as RackInsertionRequest);
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }

        /// <summary>
        /// Draws the one typed payload of an editor of the menu (I-15), after every modal window closed so the placement jig has the
        /// editor free. The menu, RACKNUEVO and RACKBIBLIOTECA share it: a new rack is drawn the same way whatever door opened its editor.
        /// A null request (a cancelled editor) draws nothing and writes nothing.
        /// </summary>
        internal static void DispatchInsertion(Autodesk.AutoCAD.ApplicationServices.Document document, RackInsertionRequest request,
            RackCad.Plugin.Views.RackViewRowPlacer row = null) // I-90 (V11): the automatic placement of the window; null = the jig of every view
        {
            if (request == null) return;

            // T6 ui (O-3, «Todas» of the Owner): the jig names what this request inserts (a cabecera keeps «de la cabecera»; a Cantilever
            // names its own); RACKNUEVO, the menu, RACKBIBLIOTECA and every «…NUEVO» of the window dispatch here.
            using var jigPrompt = RackJigPrompt.Scope(RackJigPrompt.ForSystem(request.Kind));
            {
                // I-05: an insertion is about to happen (any non-null request). Warn once if the drawing is not in
                // inches, before dispatching to the per-system draw calls (before the first DWG modification).
                // The structural-section path of the menu is NOT covered here on purpose: its own flow warns at the
                // right moment — after the inspector confirms — and warning twice would be noise.
                RackUnitsGuard.WarnIfNotInches(document);

                // The menu now carries ONE typed payload (I-15); dispatch it by kind to the SAME per-system draw calls
                // with the SAME arguments as before (behavior-identical). A cancelled menu leaves InsertionRequest null.
                switch (request)
                {
                    case HeaderInsertionRequest header:
                        // I-60 A-1: ONE name for the new cabecera (template rule), before the factory serializes the configuration; every
                        // initial view of the batch shares it (one NewRackCreationContext). RACKEDITAR reaches the factory with its source.
                        if (header.Configuration != null)
                        {
                            header.Configuration.Name = Systems.Shared.RackNewRackName.Resolve(
                                document, global::RackCad.Domain.Systems.Shared.RackSystemKind.Selective, header.Configuration.Name);
                        }

                        var headerProducts = RackViewBatchProducts.Header(document, header.Configuration,
                            header.RackId, header.Configuration?.Name, null, header.SourceProject, null, row);
                        RackViewBatchExecution.Run(document, headerProducts,
                            RackViewBatchProductSession<RackCad.Domain.RackFrames.RackFrameConfiguration,
                                RackCad.Domain.RackFrames.RackFrameConfiguration,
                                RackCad.Application.Drawing.HeaderRunPlan>.Request(
                                    RackProductSourceKind.NewRack, header.Kind, header.RackId, header.Views));
                        break;
                    case DynamicInsertionRequest dynamic:
                        // I-60 A-1: one name for the new rack, shared by every initial view of the batch.
                        var dynamicName = Systems.Shared.RackNewRackName.Resolve(
                            document, global::RackCad.Domain.Systems.Shared.RackSystemKind.PalletFlow, dynamic.RackName);
                        if (dynamic.System != null) dynamic.System.Name = dynamicName;
                        var dynamicProducts = RackViewBatchProducts.Dynamic(document, dynamic.System, dynamic.Design,
                            dynamic.RackId, dynamicName, null, dynamic.SourceProject, null, row);
                        var dynamicBatch = RackViewBatchExecution.Run(document, dynamicProducts,
                            RackViewBatchProductSession<RackCad.Domain.Systems.Dynamic.DynamicRackDesign,
                                RackCad.Domain.Systems.Dynamic.DynamicRackSystem,
                                RackCad.Application.Drawing.HeaderRunPlan>.Request(
                                    RackProductSourceKind.NewRack, dynamic.Kind, dynamic.RackId, dynamic.Views));
                        if (dynamicBatch.Report.PlacedCount > 0) DrawingTemplatesData.AdoptTemplates(document, dynamic.Design?.CabeceraTemplate); // I-76
                        break;
                    case FlowBedInsertionRequest cama:
                        // I-60: one assigned name for the envelope and the block of a NEW cama.
                        var camaName = Systems.Shared.RackNewRackName.Resolve(
                            document, global::RackCad.Domain.Systems.Shared.RackSystemKind.Cama, cama.RackName);
                        RackCamaCommands.DrawAndPlaceBed(
                            cama.FlowBed,
                            RackCamaCommands.BuildCamaPayload(cama.FlowBed, cama.RackId, camaName, null, cama.SourceDocument),
                            camaName);
                        break;
                    case SelectiveInsertionRequest selective:
                        // I-60 A-1: one name for the new rack (inner document and envelope), shared by every initial view of the batch.
                        var selectiveName = Systems.Shared.RackNewRackName.Resolve(
                            document, global::RackCad.Domain.Systems.Shared.RackSystemKind.SelectiveRack, selective.RackName);
                        if (selective.System != null) selective.System.Name = selectiveName;
                        var selectiveProducts = RackViewBatchProducts.SelectiveNew(document, selective.System,
                            selective.Design, selective.RackId, selectiveName, selective.SealedDesignJson, selective.Products, row);
                        RackViewBatchExecution.Run(document, selectiveProducts,
                            RackViewBatchProductSession<RackCad.Application.Persistence.SelectivePalletDesignDocument,
                                RackCad.Domain.Systems.Selective.SelectiveRackSystem,
                                RackCad.Application.Drawing.HeaderRunPlan>.Request(
                                    RackProductSourceKind.NewRack, selective.Kind, selective.RackId, selective.Views));
                        if (selective.Design?.CabeceraTemplates.Count > 0 || selective.Design?.SystemTemplates.Count > 0) DrawingTemplatesData.AdoptInserted(document, selective.RackId); // I-76
                        break;
                    // The component case comes FIRST: it is a loose piece, not a line, and it writes no envelope.
                    case CantileverComponentInsertionRequest component:
                        RackCantileverCommands.DrawCantileverComponent(component);
                        break;
                    case CantileverInsertionRequest cantilever:
                        if (!RackCantileverCommands.TryGeometryFactory(document.Editor, out var geometry)) break;
                        // I-60 A-1: one name for the new line; the persisted design copy (AUTH-13) carries it before the factory
                        // serializes it, and every initial view of the batch shares it.
                        var cantileverName = Systems.Shared.RackNewRackName.Resolve(
                            document, global::RackCad.Domain.Systems.Shared.RackSystemKind.Cantilever, cantilever.RackName);
                        if (cantilever.Design != null) cantilever.Design.Name = cantileverName;
                        var cantileverProducts = RackViewBatchProducts.Cantilever(document, cantilever.Line,
                            cantilever.Design, geometry, cantilever.RackId, cantileverName,
                            null, cantilever.SourceProject, null, row);
                        RackViewBatchExecution.Run(document, cantileverProducts,
                            RackViewBatchProductSession<RackCad.Domain.Systems.Cantilever.CantileverLineDesign,
                                RackCad.Application.Systems.Cantilever.CantileverLineAssembly,
                                RackCad.Application.Systems.Cantilever.CantileverViewPlan>.Request(
                                    RackProductSourceKind.NewRack, cantilever.Kind, cantilever.RackId, cantilever.Views));
                        break;
                    case PushBackInsertionRequest pushBack:
                        // I-60 A-1: one name for the new rack, shared by every initial view of the batch.
                        var pushBackName = Systems.Shared.RackNewRackName.Resolve(
                            document, global::RackCad.Domain.Systems.Shared.RackSystemKind.PushBack, pushBack.RackName);
                        if (pushBack.System != null) pushBack.System.Name = pushBackName;
                        var pushBackProducts = RackViewBatchProducts.PushBack(document, pushBack.System, pushBack.Design,
                            pushBack.RackId, pushBackName, null, pushBack.SourceProject, null, row);
                        var pushBackBatch = RackViewBatchExecution.Run(document, pushBackProducts,
                            RackViewBatchProductSession<RackCad.Domain.Systems.PushBack.PushBackDesign,
                                RackCad.Domain.Systems.PushBack.PushBackSystem,
                                RackCad.Application.Drawing.HeaderRunPlan>.Request(
                                    RackProductSourceKind.NewRack, pushBack.Kind, pushBack.RackId, pushBack.Views));
                        if (pushBackBatch.Report.PlacedCount > 0) DrawingTemplatesData.AdoptTemplates(document, pushBack.Design?.Structure?.CabeceraTemplate); // I-76
                        break;
                }
            }
        }

        /// <summary>Select an already-drawn selective rack, reopen its editor with all its data, and redraw it.</summary>
        [CommandMethod("RACKEDITAR")]
        public void RackEditar()
        {
            try
            {
                var document = AcApplication.DocumentManager.MdiActiveDocument;
                if (document == null)
                {
                    return;
                }

                var editor = document.Editor;
                if (!RackCommandSupport.PickRackBlock(document, "\nSelecciona un rack para editar: ", out var embed, out var blockId))
                {
                    return;
                }

                if (embed == null || string.IsNullOrEmpty(embed.Design))
                {
                    editor.WriteMessage("\nRackCad: ese bloque no tiene datos de rack editables.");
                    return;
                }

                // Dispatch by rack type via the Plugin's kind-handler seam. The same round-trip serves selective,
                // dynamic, push back, cabecera and cama; a kind with no registered handler surfaces the historic
                // visible error (the five embedded kinds are always registered, so real data never hits it).
                if (!KindHandlerDispatch.TryResolve(editor, embed.Kind, out var handler))
                {
                    return;
                }

                // T6 ui (O-3): «Insertar» of the classic editor names the view of the rack in the prompt of the jig (a cabecera keeps its text).
                using var jigPrompt = RackJigPrompt.Scope(RackJigPrompt.ForEnvelopeKind(embed.Kind));
                handler.Edit(document, blockId, embed);
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }
    }
}
