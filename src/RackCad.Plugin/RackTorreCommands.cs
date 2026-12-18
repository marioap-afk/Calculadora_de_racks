using Autodesk.AutoCAD.Runtime;
using RackCad.Application.Diagnostics;
using RackCad.Application.VentanaRackCad;
using RackCad.Plugin.Drawing.PickTower;
using RackCad.Plugin.VentanaRackCad;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin
{
    /// <summary>
    /// I-79 (Lote 1): the commands of the page «Torre de picking» of the RackCad window. <b>RACKTORRE</b> opens the page, as RACKSECCION opens
    /// «Perfil estructural». <b>RACKTORREINSERTAR</b> takes the request that waits in the door (<see cref="RackCadRackDoorPort"/>) and draws
    /// the views of its sheet (Lote 2): the units advisory, the point asked FIRST (a cancelled point creates nothing), every definition and
    /// reference in ONE transaction, so one «U» undoes them all, and one regen. The command computes no geometry: the views are the ones the
    /// page previewed (Lote 4: laid out again with the name of the rack, decision D-27). Without a request, or for a request of another drawing,
    /// it inserts nothing. Since Lote 4 (ADR-0073) the views are one tower, a rack of the drawing, with its name.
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
            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    answer = PickTowerDoorRules.Refused(request.RequestId, PickTowerDoorRules.OtherDrawingText);
                }
                else if (PickTowerDoorRules.RefusalOf(request) is string refusal)
                {
                    answer = PickTowerDoorRules.Refused(request.RequestId, refusal);
                }
                else
                {
                    // I-05: warn once if the drawing is not in inches. The schematic is in inches and nothing converts it.
                    unitsWarned = RackUnitsGuard.WarnIfNotInches(document);
                    outcome = PickTowerInsertService.Insert(document, request.Sheet);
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

        private static string ReportOf(PickTowerInsertRequest request, PickTowerInsertOutcome outcome)
        {
            try
            {
                return PickTowerDoorRules.ReportOf(request.Sheet, outcome.BlockNames, outcome.Placed, outcome.Success ? null : outcome.ErrorMessage, outcome.RackName);
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
                return null;
            }
        }

        private static PickTowerInserted AnswerOf(PickTowerInsertRequest request, PickTowerInsertOutcome outcome, string report, bool unitsWarned)
        {
            if (!outcome.Success && outcome.Placed) return PickTowerDoorRules.DrawnButFailed(request.RequestId, outcome.BlockNames, outcome.ErrorMessage, report, unitsWarned);
            if (!outcome.Success) return PickTowerDoorRules.Failed(request.RequestId, outcome.ErrorMessage, report, unitsWarned, outcome.LibraryBlocks);
            if (!outcome.Placed) return PickTowerDoorRules.Cancelled(request.RequestId, report, unitsWarned);
            return PickTowerDoorRules.Inserted(request.RequestId, outcome.BlockNames, report, unitsWarned, outcome.RackName);
        }
    }
}
