using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Runtime;
using RackCad.Application.Diagnostics;
using RackCad.Application.VentanaRackCad;
using RackCad.Plugin.Drawing;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// I-76: the two commands of the page «Plantillas» of the RackCad window. The page starts them; each takes the request that waits in the
    /// door (<see cref="RackCadRackDoorPort"/>) and answers with its number; without a request, or for another drawing, it writes nothing.
    /// <list type="bullet">
    /// <item><b>RACKPLANTILLASLEER</b> only reads (no undo marker, no history): the register of the templates and the racks that use them.</item>
    /// <item><b>RACKPLANTILLASAPLICAR</b> reads it all again, plans purely (<see cref="DrawingTemplatesRules.PlanWrite"/>) and writes the
    /// register and every rack that changes with the composition of «Actualizar todo» (<see cref="UpdateAllRun"/>): one transaction, all or
    /// none, and one command, so one «U» undoes it all.</item>
    /// </list>
    /// </summary>
    public sealed class RackCadTemplatesDoorCommands
    {
        private const string OtherDrawingText = "La orden corrió en otro dibujo que el de la página: no se hizo nada. Vuelve a ese dibujo e inténtalo de nuevo.";

        [CommandMethod("RACKPLANTILLASLEER", CommandFlags.NoUndoMarker | CommandFlags.NoHistory)]
        public void ReadTemplates()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingTemplatesRead();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRACKPLANTILLASLEER la usa la ventana RackCad: no hay ninguna lectura pendiente.");
                return;
            }

            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    door?.AnswerTemplatesRead(new TemplatesDoorRead(pending.RequestId, DrawingTemplatesSnapshot.Unreadable(OtherDrawingText)));
                    return;
                }

                var read = DrawingTemplatesData.ReadDrawing(document);
                door?.AnswerTemplatesRead(new TemplatesDoorRead(pending.RequestId,
                    DrawingTemplatesRules.Read(read.Register, read.Racks, read.Variables, LateralHeaderDrawService.LoadCatalog())));
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackCadTemplatesDoorCommands.ReadTemplates", ex);
                door?.AnswerTemplatesRead(new TemplatesDoorRead(pending.RequestId, DrawingTemplatesSnapshot.Unreadable("No se pudieron leer las plantillas: " + ex.Message)));
            }
        }

        [CommandMethod("RACKPLANTILLASAPLICAR")]
        public void WriteTemplates()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingTemplatesWrite();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRACKPLANTILLASAPLICAR la usa la ventana RackCad: no hay ninguna plantilla pendiente de escribir.");
                return;
            }

            door?.Started(pending.RequestId);

            TemplatesDoorWritten answer;
            try
            {
                answer = pending.Document == RackCadRackDoorPort.KeyOf(document)
                    ? Write(document, pending.Write)
                    : new TemplatesDoorWritten(pending.RequestId, false, OtherDrawingText);
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
                answer = new TemplatesDoorWritten(pending.RequestId, false, "No se escribió nada: " + ex.Message);
            }

            document.Editor.WriteMessage("\nRackCad: " + answer.Message);
            door?.AnswerTemplatesWrite(answer);
        }

        private static TemplatesDoorWritten Write(Document document, TemplatesDoorWrite write)
        {
            var read = DrawingTemplatesData.ReadDrawing(document);
            var plan = DrawingTemplatesRules.PlanWrite(read.Register, read.Racks, read.Variables, LateralHeaderDrawService.LoadCatalog(), write);
            if (!plan.CanWrite) return new TemplatesDoorWritten(write.RequestId, false, plan.Reason) { Problems = plan.Problems }; // I-76: the page offers to leave them
            if (plan.Racks.Count == 0)
            {
                DrawingTemplatesData.Write(document, plan.RegisterJson);
                return new TemplatesDoorWritten(write.RequestId, true, plan.DoneText);
            }

            UpdateAllWritten run;
            using (var units = new RackCadUpdateAllUnits(document, write.RequestId, "Plantillas"))
            {
                run = UpdateAllRun.Execute(new UpdateAllWrite(write.RequestId, write.Session, plan.Racks), new TemplatesUnits(units, document, plan.RegisterJson));
            }

            return DrawingTemplatesRules.AnswerForWrite(write.RequestId, plan, run);
        }

        /// <summary>
        /// The host of «Actualizar todo» that also writes the register of the templates, in the transaction of the racks: a pass that is
        /// discarded discards it too, and the next one writes it again. It goes after each rack, because the write of a rack puts in the
        /// register the templates the rack had (<see cref="DrawingTemplatesData.Adopt"/>), and here the register is the one of the page: a
        /// template that is deleted must not come back with the rack that stops using it.
        /// </summary>
        private sealed class TemplatesUnits : IUpdateAllUnitPort
        {
            private readonly IUpdateAllUnitPort _racks;
            private readonly Document _document;
            private readonly string _registerJson;

            public TemplatesUnits(IUpdateAllUnitPort racks, Document document, string registerJson)
            {
                _racks = racks;
                _document = document;
                _registerJson = registerJson;
            }

            public void Begin() => _racks.Begin();

            public UpdateAllCheck Preflight(UpdateAllItem item) => _racks.Preflight(item);

            public bool CancelRequested() => _racks.CancelRequested();

            public UpdateAllApplied Apply(UpdateAllItem item, UpdateAllCheck check)
            {
                var applied = _racks.Apply(item, check);
                if (applied.Written) DrawingTemplatesData.Write(_document, _registerJson);
                return applied;
            }

            public void Commit() => _racks.Commit();

            public void Rollback() => _racks.Rollback();

            public string ImportOutside(IReadOnlyCollection<string> blocks) => _racks.ImportOutside(blocks);

            public void Progress(string step, int done, int total, UpdateAllItem item) => _racks.Progress(step, done, total, item);

            public void Finish(bool committed) => _racks.Finish(committed);
        }
    }
}
