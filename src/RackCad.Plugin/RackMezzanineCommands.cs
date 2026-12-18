using Autodesk.AutoCAD.Runtime;
using RackCad.Application.Diagnostics;
using RackCad.Application.VentanaRackCad;
using RackCad.Plugin.Drawing.Mezzanine;
using RackCad.Plugin.VentanaRackCad;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin
{
    /// <summary>
    /// I-78 (Lote 2): the commands of the page «Mezzanine» of the RackCad window. <b>RACKMEZZANINE</b> opens the page, as RACKSECCION opens
    /// «Perfil estructural». <b>RACKMEZZANINEINSERTAR</b> takes the request that waits in the door (<see cref="RackCadRackDoorPort"/>) and draws
    /// its plan: the units advisory, the point asked FIRST (a cancelled point creates nothing), the missing blocks, the definition and the
    /// reference in ONE transaction, so one «U» undoes it, and one regen. The command computes no geometry: the plan is the one the page
    /// previewed. Without a request, or for a request of another drawing, it inserts nothing. The floor stays a loose block with no rack data.
    /// </summary>
    public sealed class RackMezzanineCommands
    {
        [CommandMethod("RACKMEZZANINE", RackCadWindowShortcuts.WindowFlags)]
        public void RackMezzanine()
        {
            try
            {
                var document = AcApplication.DocumentManager.MdiActiveDocument;
                if (document == null) return;
                RackCadWindowShortcuts.Open(document, new RackCadShortcutAsk(RackCadShortcutTarget.Mezzanine, null, null));
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }

        [CommandMethod("RACKMEZZANINEINSERTAR")]
        public void RackMezzanineInsertar()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingMezzanineInsert();
            if (pending == null)
            {
                document.Editor.WriteMessage("\n" + MezzanineDoorRules.NoRequestText);
                return;
            }

            // From here what runs is the insertion of the window, never a foreign change of the drawing.
            door?.Started(pending.RequestId);
            var request = pending.Request;
            MezzanineInserted answer;
            string report = null;
            var unitsWarned = false;
            MezzanineInsertOutcome outcome = null;
            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    answer = MezzanineDoorRules.Refused(request.RequestId, MezzanineDoorRules.OtherDrawingText);
                }
                else if (MezzanineDoorRules.RefusalOf(request) is string refusal)
                {
                    answer = MezzanineDoorRules.Refused(request.RequestId, refusal);
                }
                else
                {
                    // I-05: warn once if the drawing is not in inches. The plan is in inches and nothing converts it.
                    unitsWarned = RackUnitsGuard.WarnIfNotInches(document);
                    outcome = MezzanineInsertService.Insert(document, request.Drawing.Plan);
                    answer = null; // worded below, out of this try: what the insertion did is already decided
                }
            }
            catch (System.Exception ex)
            {
                // What escapes here came BEFORE anything was created: the units advisory or the point. The insertion itself contains every
                // failure from the lock on, and says when the floor was already committed.
                RackCommandSupport.Report(ex);
                answer = MezzanineDoorRules.Failed(request.RequestId, ex.Message, null, false);
                outcome = null;
            }

            // The report is a step of its own, like the one of «Perfil estructural»: a failure wording it does not turn a drawn floor into
            // «El dibujo no cambió» nor lose the units advisory.
            if (outcome != null)
            {
                report = ReportOf(request, outcome);
                answer = AnswerOf(request, outcome, report, unitsWarned);
            }

            answer ??= MezzanineDoorRules.Failed(request.RequestId, "la inserción no dio respuesta.", null, unitsWarned);

            door?.AnswerMezzanineInsert(answer);

            // The line of the command line, after the answer: whatever fails now, the page already knows what happened.
            if (report == null) return;
            try
            {
                document.Editor.WriteMessage("\n" + report);
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackMezzanineCommands.RackMezzanineInsertar (línea de órdenes)", ex);
            }
        }

        private static string ReportOf(MezzanineInsertRequest request, MezzanineInsertOutcome outcome)
        {
            try
            {
                return MezzanineDoorRules.ReportOf(request.Drawing, outcome.BlockName, outcome.Placed, outcome.Success ? null : outcome.ErrorMessage);
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
                return null;
            }
        }

        private static MezzanineInserted AnswerOf(MezzanineInsertRequest request, MezzanineInsertOutcome outcome, string report, bool unitsWarned)
        {
            if (!outcome.Success && outcome.Placed) return MezzanineDoorRules.DrawnButFailed(request.RequestId, outcome.BlockName, outcome.ErrorMessage, report, unitsWarned);
            if (!outcome.Success) return MezzanineDoorRules.Failed(request.RequestId, outcome.ErrorMessage, report, unitsWarned);
            if (!outcome.Placed) return MezzanineDoorRules.Cancelled(request.RequestId, report, unitsWarned);
            return MezzanineDoorRules.Inserted(request.RequestId, outcome.BlockName, report, unitsWarned, outcome.ProvisionalBlocks);
        }
    }
}
