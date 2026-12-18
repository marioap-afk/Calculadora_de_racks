using Autodesk.AutoCAD.Runtime;
using RackCad.Application.Diagnostics;
using RackCad.Application.Systems.Mezzanine;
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
    /// previewed (Lote 4: laid out again with the name of the rack when the page gave none). Without a request, or for a request of another
    /// drawing, it inserts nothing. Since Lote 4 (ADR-0075) the block is a mezzanine of the drawing, a rack with its name: it is in the list
    /// and in the BOM, and RACKDUPLICAR copies it.
    /// I-78 Lote 3 (ADR-0074): the definition keeps the design of the floor; <b>RACKMEZZANINEABRIR</b> asks to pick a mezzanine and brings its
    /// design to the page without writing anything, and <b>RACKMEZZANINEACTUALIZAR</b> redraws, in place, the block the page is tied to, only
    /// when it still keeps a mezzanine (one «U»). Lote 4: both read the envelope of the rack, or the design of a block of the Lote 3, which the
    /// update turns into a rack.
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

            var pending = RackCadRackDoorPort.TakePendingMezzanine(MezzanineDoorAction.Insert);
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
            var design = System.Guid.NewGuid(); // I-78 L03: the id of the design the new block keeps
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
                    outcome = MezzanineInsertService.Insert(document, request.Drawing, design);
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
                answer = AnswerOf(request, outcome, report, unitsWarned, design);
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

        [CommandMethod("RACKMEZZANINEABRIR")]
        public void RackMezzanineAbrir()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingMezzanine(MezzanineDoorAction.Open);
            if (pending == null)
            {
                document.Editor.WriteMessage("\n" + MezzanineDoorRules.NoOpenRequestText);
                return;
            }

            door?.Started(pending.RequestId);
            var id = pending.RequestId;
            MezzanineInserted answer;
            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    answer = MezzanineDoorRules.NotOpened(id, MezzanineDoorRules.OtherDrawingTextOf(MezzanineDoorAction.Open), failed: true);
                }
                else
                {
                    // Only reads: the pick first, then the design of the definition. Nothing in the drawing changes.
                    var outcome = MezzanineOpenService.Open(document);
                    if (!outcome.Picked) answer = MezzanineDoorRules.NotOpened(id, MezzanineDoorRules.OpenCancelledText, failed: false);
                    else if (outcome.ErrorMessage != null) answer = MezzanineDoorRules.NotOpened(id, "No se pudo leer el bloque: " + outcome.ErrorMessage, failed: true);
                    else if (outcome.Kept == null && outcome.Problem == MezzanineKeptProblem.Unreadable)
                        answer = MezzanineDoorRules.NotOpened(id, outcome.Detail ?? MezzanineKeptReader.UnreadableText, failed: true);
                    else if (outcome.Kept == null) answer = MezzanineDoorRules.NotOpened(id, MezzanineDoorRules.NotAMezzanineText, failed: true);
                    else answer = MezzanineDoorRules.Opened(id, outcome.BlockName, outcome.Kept.Floor, outcome.Kept.Design);
                }
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
                answer = MezzanineDoorRules.NotOpened(id, "No se pudo traer el mezzanine: " + ex.Message, failed: true);
            }

            door?.AnswerMezzanineInsert(answer);
        }

        [CommandMethod("RACKMEZZANINEACTUALIZAR")]
        public void RackMezzanineActualizar()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingMezzanine(MezzanineDoorAction.Update);
            if (pending == null)
            {
                document.Editor.WriteMessage("\n" + MezzanineDoorRules.NoUpdateRequestText);
                return;
            }

            door?.Started(pending.RequestId);
            var request = pending.Request;
            MezzanineInserted answer;
            string report = null;
            var unitsWarned = false;
            MezzanineUpdateOutcome outcome = null;
            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    answer = MezzanineDoorRules.NotUpdated(request.RequestId, MezzanineDoorRules.OtherDrawingTextOf(MezzanineDoorAction.Update), null, false);
                }
                else if (MezzanineDoorRules.RefusalOf(request) is string refusal)
                {
                    answer = MezzanineDoorRules.NotUpdated(request.RequestId, refusal, null, false);
                }
                else
                {
                    unitsWarned = RackUnitsGuard.WarnIfNotInches(document);
                    outcome = MezzanineUpdateService.Update(document, request.Drawing, request.TargetBlock, request.TargetDesign);
                    answer = null;
                }
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
                answer = MezzanineDoorRules.NotUpdated(request.RequestId, ex.Message, null, false);
                outcome = null;
            }

            if (outcome != null)
            {
                try
                {
                    report = MezzanineDoorRules.UpdateReportOf(request.Drawing, request.TargetBlock, outcome.References, outcome.Success ? null : outcome.ErrorMessage);
                }
                catch (System.Exception ex)
                {
                    RackCommandSupport.Report(ex);
                }

                answer = outcome.Success
                    ? MezzanineDoorRules.Updated(request.RequestId, request.TargetBlock, outcome.References, report, unitsWarned, outcome.ProvisionalBlocks,
                        request.TargetDesign, outcome.BecameRack)
                    : outcome.Updated
                        ? MezzanineDoorRules.UpdatedButFailed(request.RequestId, request.TargetBlock, outcome.ErrorMessage, report, unitsWarned,
                            request.TargetDesign)
                        : MezzanineDoorRules.NotUpdated(request.RequestId, outcome.ErrorMessage, report, unitsWarned);
            }

            answer ??= MezzanineDoorRules.NotUpdated(request.RequestId, "la actualización no dio respuesta.", null, unitsWarned);
            door?.AnswerMezzanineInsert(answer);

            if (report == null) return;
            try
            {
                document.Editor.WriteMessage("\n" + report);
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackMezzanineCommands.RackMezzanineActualizar (línea de órdenes)", ex);
            }
        }

        private static string ReportOf(MezzanineInsertRequest request, MezzanineInsertOutcome outcome)
        {
            try
            {
                return MezzanineDoorRules.ReportOf(request.Drawing, outcome.BlockName, outcome.Placed, outcome.Success ? null : outcome.ErrorMessage, outcome.RackName);
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
                return null;
            }
        }

        private static MezzanineInserted AnswerOf(MezzanineInsertRequest request, MezzanineInsertOutcome outcome, string report, bool unitsWarned,
            System.Guid design)
        {
            if (!outcome.Success && outcome.Placed) return MezzanineDoorRules.DrawnButFailed(request.RequestId, outcome.BlockName, outcome.ErrorMessage, report, unitsWarned, design);
            if (!outcome.Success) return MezzanineDoorRules.Failed(request.RequestId, outcome.ErrorMessage, report, unitsWarned);
            if (!outcome.Placed) return MezzanineDoorRules.Cancelled(request.RequestId, report, unitsWarned);
            return MezzanineDoorRules.Inserted(request.RequestId, outcome.BlockName, report, unitsWarned, outcome.ProvisionalBlocks, design, outcome.RackName);
        }
    }
}
