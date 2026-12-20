using System.Linq;
using Autodesk.AutoCAD.Runtime;
using RackCad.Application.Diagnostics;
using RackCad.Application.VentanaRackCad;
using RackCad.Plugin.Drawing;
using RackCad.Plugin.Drawing.PickTower;
using RackCad.Plugin.VentanaRackCad;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin
{
    /// <summary>
    /// I-79 (Lote 1): the commands of the page «Torre de picking» of the RackCad window. <b>RACKTORRE</b> opens the page, as RACKSECCION opens
    /// «Perfil estructural». <b>RACKTORREINSERTAR</b> takes the request that waits in the door (<see cref="RackCadRackDoorPort"/>) and draws
    /// the views it chose: the units advisory, the point asked FIRST (a cancelled point creates nothing), every definition and
    /// reference in ONE transaction, so one «U» undoes them all, and one regen. The command computes no geometry: the views come from the
    /// engine the page previews with (<c>PickTowerViews</c>, Lote 7), with the name of the rack (decision D-27). Without a request, or for a request of another drawing,
    /// it inserts nothing. Since Lote 4 (ADR-0073) the views are one tower, a rack of the drawing, with its name. Lote 5: <b>RACKTORREABRIR</b>
    /// reads a tower of the drawing for the page and <b>RACKTORREAPLICAR</b> redraws it in place.
    /// </summary>
    public sealed class RackTorreCommands
    {
        [CommandMethod("RACKTORRE", RackCadWindowShortcuts.WindowFlags)]
        public void RackTorre()
        {
            try
            {
                var document = AcApplication.DocumentManager.MdiActiveDocument;
                if (document == null) return;
                RackCadWindowShortcuts.Open(document, new RackCadShortcutAsk(RackCadShortcutTarget.PickTower, null, null));
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }

        [CommandMethod("RACKTORREINSERTAR")]
        public void RackTorreInsertar()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingPickTowerInsert();
            if (pending == null)
            {
                document.Editor.WriteMessage("\n" + PickTowerDoorRules.NoRequestText);
                return;
            }

            // From here what runs is the insertion of the window, never a foreign change of the drawing.
            door?.Started(pending.RequestId);
            var request = pending.Request;
            PickTowerInserted answer;
            string report = null;
            var unitsWarned = false;
            PickTowerInsertOutcome outcome = null;
            PickTowerUpdatePlan plan = null;
            try
            {
                // Lote 8 (D-72): «Insertar vista…» of a tower of the drawing: the checks of «Actualizar», on the drawing as it is now.
                var blocks = request.IsOfATowerOfTheDrawing && pending.Document == RackCadRackDoorPort.KeyOf(document)
                    ? RackCommandSupport.FindRackBlocks(document, request.RackId)
                    : null;
                // Lote 9: and with the variables and the catalogue of now, the calculated items of its BOM (I-77), which every view carries.
                var (registry, catalog) = (RackSelectivoCommands.ReadProjectVariables(document), LateralHeaderDrawService.LoadCatalog());
                if (blocks != null) plan = PickTowerEditRules.PlanWrite(request.RackId, request.Rack, request.BomItems, blocks.Select(view => view.Embed).ToList(), registry, catalog);
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    answer = PickTowerDoorRules.Refused(request.RequestId, PickTowerDoorRules.OtherDrawingText);
                }
                else if (PickTowerDoorRules.RefusalOf(request) is string refusal)
                {
                    answer = PickTowerDoorRules.Refused(request.RequestId, refusal);
                }
                else if (plan is { CanWrite: false })
                {
                    answer = PickTowerDoorRules.Refused(request.RequestId, plan.Reason);
                }
                else if (plan != null && PickTowerDoorRules.KeysOf(request, plan.Shown).Count == 0)
                {
                    answer = PickTowerDoorRules.Refused(request.RequestId, PickTowerDoorRules.NothingMissingText);
                }
                else if (plan == null && (RackDoorRules.PickTowerWriteRefusal(request.Rack, registry, catalog, newRack: true)
                                          ?? RackDoorRules.NewRackItemsRefusal(request.BomItems, registry, catalog)) is { } stale)
                {
                    answer = PickTowerDoorRules.Refused(request.RequestId, stale) with { StaleDraft = true }; // Lote 8 (I-74): with «Volver a abrir»
                }
                else
                {
                    // I-05: warn once if the drawing is not in inches. The tower is in inches and nothing converts it.
                    unitsWarned = RackUnitsGuard.WarnIfNotInches(document);
                    outcome = PickTowerInsertService.Insert(document, request, plan, blocks);
                    if (outcome.Placed) DrawingTemplatesData.AdoptTemplates(document, request.Rack.CabeceraTemplate, plan?.TemplateBefore); // Lote 8 (I-76)
                    answer = null; // worded below, out of this try: what the insertion did is already decided
                }
            }
            catch (System.Exception ex)
            {
                // What escapes here came BEFORE anything was created: the units advisory or the point. The insertion itself contains every
                // failure from the lock on, and says when the tower was already committed.
                RackCommandSupport.Report(ex);
                answer = PickTowerDoorRules.Failed(request.RequestId, ex.Message, null, false);
                outcome = null;
            }

            // The report is a step of its own, like the one of «Perfil estructural»: a failure wording it does not turn a drawn tower into
            // «El dibujo no cambió» nor lose the units advisory.
            if (outcome != null)
            {
                report = ReportOf(request, outcome);
                answer = AnswerOf(request, outcome, report, unitsWarned);
            }

            answer ??= PickTowerDoorRules.Failed(request.RequestId, "la inserción no dio respuesta.", null, unitsWarned);

            // Lote 9 (I-64 A-14, VA-S9): the properties of a NEW tower, once it is in the drawing and in this same command (one «U»).
            if (answer.Inserted && !request.IsOfATowerOfTheDrawing)
                answer = answer.With(RackPropertiesDoorData.WithNewRackProperties(document, answer.RackId, request.Properties, answer.AsWritten()));

            door?.AnswerPickTowerInsert(answer);

            // The line of the command line, after the answer: whatever fails now, the page already knows what happened.
            if (report == null) return;
            try
            {
                document.Editor.WriteMessage("\n" + report);
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackTorreCommands.RackTorreInsertar (línea de órdenes)", ex);
            }
        }

        /// <summary>
        /// Lote 5 (D-37, D-39): «Editar aquí» of a tower, and RACKEDITAR on one (inside its command). It only reads: the views of the tower,
        /// found by the data of their blocks, must be one tower with one design; the answer opens it in the page or says why not.
        /// </summary>
        [CommandMethod("RACKTORREABRIR", CommandFlags.NoUndoMarker | CommandFlags.NoHistory)]
        public void ReadPickTower()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingPickTowerRead();
            if (pending == null)
            {
                document.Editor.WriteMessage("\n" + PickTowerEditRules.NoReadText);
                return;
            }

            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    door?.AnswerPickTowerRead(PickTowerDesignRead.Refused(pending.RequestId, pending.RackId, null, PickTowerEditRules.OtherDrawingText));
                    return;
                }

                var views = RackCommandSupport.FindRackBlocks(document, pending.RackId);
                var answer = PickTowerEditRules.AnswerForOpen(pending.RequestId, pending.RackId, views.Select(view => view.Embed).ToList());
                if (answer.Opens) // Lote 8: the templates (I-76) and the variables (I-74) of the drawing
                    answer = answer with
                    {
                        Templates = DrawingTemplatesData.Offered(document),
                        Variables = RackSelectivoCommands.ReadProjectVariables(document),
                        Properties = RackPropertiesDoorData.Read(document, views[0].BlockId), // Lote 9: its tab «Propiedades»
                    };
                door?.AnswerPickTowerRead(answer);
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackTorreCommands.ReadPickTower", ex);
                door?.AnswerPickTowerRead(PickTowerDesignRead.Refused(pending.RequestId, pending.RackId, null, ex.Message));
            }
        }

        /// <summary>
        /// Lote 5 (D-38, D-39): «Actualizar». The checks of the read again, on the drawing as it is NOW; then every view redrawn
        /// in its block, in one transaction (<see cref="PickTowerUpdateService"/>). A refusal writes nothing.
        /// </summary>
        [CommandMethod("RACKTORREAPLICAR")]
        public void UpdatePickTower()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingPickTowerUpdate();
            if (pending == null)
            {
                document.Editor.WriteMessage("\n" + PickTowerEditRules.NoUpdateText);
                return;
            }

            // From here what runs is the update of the window, never a foreign change of the drawing.
            door?.Started(pending.RequestId);
            var request = pending.Request;
            PickTowerUpdated answer;
            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    answer = new PickTowerUpdated(request.RequestId, request.RackId, false, PickTowerEditRules.OtherDrawingText);
                }
                else
                {
                    var views = RackCommandSupport.FindRackBlocks(document, request.RackId);
                    var plan = PickTowerEditRules.PlanWrite(request, views.Select(view => view.Embed).ToList(),
                        RackSelectivoCommands.ReadProjectVariables(document), LateralHeaderDrawService.LoadCatalog());
                    if (!plan.CanWrite)
                    {
                        answer = new PickTowerUpdated(request.RequestId, request.RackId, false, plan.Reason); // also its variables (Lote 8) and its items (Lote 9) of now
                    }
                    else
                    {
                        RackUnitsGuard.WarnIfNotInches(document); // I-05, as on insertion
                        var warning = PickTowerUpdateService.Apply(document, request.RackId, plan, views);
                        answer = PickTowerEditRules.AnswerForUpdate(request.RequestId, request.RackId, plan, true, warning);
                        DrawingTemplatesData.AdoptTemplates(document, plan.Rack.CabeceraTemplate, plan.TemplateBefore); // Lote 8 (I-76)
                    }
                }
            }
            catch (System.Exception ex)
            {
                // Before the commit: nothing of the tower changed. The answer says it once on the command line (review of Lote 5): only the log
                // keeps the exception. A view on a locked layer is said in Spanish.
                RackLog.Exception("RackTorreCommands.UpdatePickTower", ex);
                var why = ex is Autodesk.AutoCAD.Runtime.Exception autocad && autocad.ErrorStatus == ErrorStatus.OnLockedLayer
                    ? PickTowerEditRules.LockedLayerText
                    : ex.Message;
                answer = PickTowerEditRules.AnswerForUpdate(request.RequestId, request.RackId, null, false, why);
            }

            // Lote 9 (I-64 A-14, VA-07): the properties, after the redraw and in this same command.
            if (answer.Written) answer = answer.With(RackPropertiesDoorData.WithRackProperties(document, request.RackId, request.Properties, answer.AsWritten()));
            door?.AnswerPickTowerUpdate(answer);
            try
            {
                document.Editor.WriteMessage("\nRackCad: " + answer.Message);
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackTorreCommands.UpdatePickTower (línea de órdenes)", ex);
            }
        }

        private static string ReportOf(PickTowerInsertRequest request, PickTowerInsertOutcome outcome)
        {
            try
            {
                return PickTowerDoorRules.ReportOf(request.Rack, outcome.BlockNames, outcome.Placed, outcome.Success ? null : outcome.ErrorMessage, outcome.RackName);
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
                return null;
            }
        }

        private static PickTowerInserted AnswerOf(PickTowerInsertRequest request, PickTowerInsertOutcome outcome, string report, bool unitsWarned)
        {
            if (!outcome.Success && outcome.Placed)
                return PickTowerDoorRules.DrawnButFailed(request.RequestId, outcome.BlockNames, outcome.ErrorMessage, report, unitsWarned) with { RackName = outcome.RackName, RackId = outcome.RackId };
            if (!outcome.Success) return PickTowerDoorRules.Failed(request.RequestId, outcome.ErrorMessage, report, unitsWarned, outcome.LibraryBlocks);
            if (!outcome.Placed) return PickTowerDoorRules.Cancelled(request.RequestId, report, unitsWarned);
            return (request.IsOfATowerOfTheDrawing
                ? PickTowerDoorRules.Added(request.RequestId, outcome.BlockNames, report, unitsWarned, outcome.RackName, outcome.Missing, outcome.Erased)
                : PickTowerDoorRules.Inserted(request.RequestId, outcome.BlockNames, report, unitsWarned, outcome.RackName, outcome.Missing)) with { RackId = outcome.RackId };
        }
    }
}
