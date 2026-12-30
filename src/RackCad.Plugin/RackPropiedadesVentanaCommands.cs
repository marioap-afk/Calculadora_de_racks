using Autodesk.AutoCAD.Runtime;
using RackCad.Application.Diagnostics;
using RackCad.Application.VentanaRackCad;
using RackCad.Plugin.VentanaRackCad;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin
{
    /// <summary>
    /// I-95: the two commands of the door to the properties of a rack without its editor (<see cref="IRackCadPropertiesDoorPort"/>).
    /// RACKPROPIEDADESABRIR only reads (no undo marker, no history) and does not look at the design, so a rack whose editor does not open is read
    /// too. RACKPROPIEDADESAPLICAR writes the draft in every view with the edge of «Actualizar» (<see cref="RackPropertiesDoorData.WithRackProperties"/>):
    /// one transaction, one «U», nothing is redrawn, and nothing is written over properties that are not the ones read. Without a request, or for
    /// a request of another drawing, neither does anything.
    /// </summary>
    public sealed class RackPropiedadesVentanaCommands
    {
        [CommandMethod("RACKPROPIEDADESABRIR", CommandFlags.NoUndoMarker | CommandFlags.NoHistory)]
        public void ReadProperties()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingPropertiesRead();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRACKPROPIEDADESABRIR la usa la ventana RackCad: no hay ninguna lectura pendiente.");
                return;
            }

            RackPropertiesRead read = null;
            string reason = null;
            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    reason = RackPropertiesDoorRules.OtherDrawingText;
                }
                else
                {
                    var blocks = RackCommandSupport.FindRackBlocks(document, pending.RackId);
                    if (blocks.Count == 0) reason = RackPropertiesDoorRules.NotInDrawingText;
                    else read = RackPropertiesDoorData.Read(document, blocks[0].BlockId);
                }
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackPropiedadesVentanaCommands.ReadProperties", ex);
                read = null;
                reason = ex.Message;
            }

            door?.AnswerPropertiesRead(new RackPropertiesDoorRead(pending.RequestId, pending.RackId, read, reason));
        }

        [CommandMethod("RACKPROPIEDADESAPLICAR")]
        public void WriteProperties()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingPropertiesWrite();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRACKPROPIEDADESAPLICAR la usa la ventana RackCad: no hay ninguna escritura pendiente.");
                return;
            }

            var write = pending.Write;
            door?.Started(write.RequestId);
            RackPropertiesDoorWritten answer;
            try
            {
                answer = pending.Document != RackCadRackDoorPort.KeyOf(document)
                    ? RackPropertiesDoorRules.Refused(write.RequestId, write.RackId, RackPropertiesDoorRules.OtherDrawingText)
                    : RackPropertiesDoorRules.AnswerForWrite(write.RequestId, write.RackId,
                        RackPropertiesDoorData.WithRackProperties(document, write.RackId, write.Properties, new RackDesignWritten(write.RequestId, write.RackId, true, string.Empty)));
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackPropiedadesVentanaCommands.WriteProperties", ex);
                answer = RackPropertiesDoorRules.Refused(write.RequestId, write.RackId, "No se escribieron las propiedades: " + ex.Message);
            }

            door?.AnswerPropertiesWrite(answer);
            document.Editor.WriteMessage("\nRackCad: " + answer.Message);
        }
    }
}
