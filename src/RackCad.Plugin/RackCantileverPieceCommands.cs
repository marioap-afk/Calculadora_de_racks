using Autodesk.AutoCAD.Runtime;
using RackCad.Plugin.Systems.Shared;
using RackCad.Plugin.VentanaRackCad;
using RackCad.UI.VentanaRackCad;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin
{
    /// <summary>
    /// I-95 (G4, CT5-08): <b>RACKCANTILEVERPIEZA</b> inserts the loose piece of a Cantilever that the RackCad window asked for, with the insertion
    /// of the classic configurators (<see cref="RackCantileverCommands.DrawCantileverComponent"/>): the point first, one transaction, one «U», and
    /// no design in the block. Without a request, or for a request of another drawing, it inserts nothing.
    /// </summary>
    public sealed class RackCantileverPieceCommands
    {
        [CommandMethod("RACKCANTILEVERPIEZA")]
        public void RackCantileverPieza()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingCantileverPiece();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRACKCANTILEVERPIEZA la usa la ventana RackCad: no hay ninguna pieza pendiente de insertar.");
                return;
            }

            var request = pending.Request;
            door?.Started(request.RequestId);
            if (pending.Document != RackCadRackDoorPort.KeyOf(document))
            {
                door?.AnswerCantileverPiece(new CantileverPieceInserted(request.RequestId, false, CantileverPieceDoorRules.OtherDrawingText));
                return;
            }

            string failure;
            try
            {
                failure = RackCantileverCommands.DrawCantileverComponent(request.Piece);
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
                failure = ex.Message;
            }

            door?.AnswerCantileverPiece(CantileverPieceDoorRules.Answer(request, failure));
        }
    }
}
