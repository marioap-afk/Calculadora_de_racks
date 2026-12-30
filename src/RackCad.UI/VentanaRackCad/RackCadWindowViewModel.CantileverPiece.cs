using System;
using RackCad.Application.VentanaRackCad;
using RackCad.UI.Editor;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-95 (G4): «Insertar pieza suelta…» of a Cantilever editor, through its numbered door (RACKCANTILEVERPIEZA). The one request in flight,
    /// «Dejar de esperar» and the closed drawing are the rules of the window. The draft is not locked: the plans of the piece are its own.
    /// </summary>
    public sealed partial class RackCadWindowViewModel
    {
        private const string PieceTakenText =
            "AutoCAD ya está con la inserción de la pieza suelta (pide el punto en la línea de órdenes): indícalo o cancélalo con Esc; la ventana recibirá su respuesta.";

        private IRackCadCantileverPieceDoorPort _cantileverPieceDoor;
        private CantileverEditorViewModel _pieceEditor;

        private void WireCantileverPieceDoor(IRackCadRackDoorPort door)
        {
            _cantileverPieceDoor = door as IRackCadCantileverPieceDoorPort;
            if (_cantileverPieceDoor != null) _cantileverPieceDoor.CantileverPieceInserted += OnCantileverPieceInserted;
        }

        private void InsertCantileverPiece(CantileverEditorViewModel editor, CantileverComponentInsertionRequest piece)
        {
            var session = Panel.PresentedSession;
            if (_cantileverPieceDoor == null || !session.HasValue)
            {
                editor.Say("Aquí no se puede escribir el dibujo.", error: true);
                return;
            }

            if (_inFlight != null)
            {
                editor.Say(DoorBusyText, error: true);
                return;
            }

            // The request waits BEFORE it is handed over (M-22). No rack in it: nothing of the draft is written.
            var id = ++_lastRequestId;
            _inFlight = new DoorRequest(id, true, session.Value, null, null, null, IsCantileverPiece: true);
            _pieceEditor = editor;
            RaiseWaiting();

            RackCadClassicResult result;
            try
            {
                result = _cantileverPieceDoor.RequestCantileverPiece(new CantileverPieceInsertRequest(id, session.Value, piece))
                         ?? RackCadClassicResult.Without(RackCadClassicStatus.Failed, "sin respuesta.");
            }
            catch (Exception ex)
            {
                result = RackCadClassicResult.Without(RackCadClassicStatus.Failed, ex.Message);
            }

            if (result.IsStarted) return;
            if (_inFlight != null && _inFlight.Id == id) _inFlight = null;
            RaiseWaiting();
            editor.Say(RefusalText(result), error: true);
        }

        private void OnCantileverPieceInserted(CantileverPieceInserted answer)
        {
            Contained(() =>
            {
                var request = _inFlight;
                if (answer == null || request == null || !request.IsCantileverPiece || answer.RequestId != request.Id) return;
                _inFlight = null;
                RaiseWaiting();
                SayPiece(answer.Message, failed: !answer.Inserted);
            });
        }

        // The editor that asked says it, and the window too when that editor is not on screen.
        private void SayPiece(string text, bool failed)
        {
            var editor = _pieceEditor;
            _pieceEditor = null;
            if (editor == null || !IsCantileverEditorAlive(editor))
            {
                Say(text, failed);
                return;
            }

            editor.Say(text, error: failed);
            EchoHiddenDraft(editor, text, failed);
        }
    }
}
