using System;
using RackCad.Application.VentanaRackCad;
using RackCad.UI.VentanaRackCad;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// I-95 (G4): the door of «Insertar pieza suelta…» of a Cantilever (RACKCANTILEVERPIEZA), with the rules of the door to a rack
    /// (<see cref="Send"/>). No AutoCAD transaction and no lock here.
    /// </summary>
    public sealed partial class RackCadRackDoorPort : IRackCadCantileverPieceDoorPort
    {
        internal sealed record PendingCantileverPiece(CantileverPieceInsertRequest Request, long Document);

        private static PendingCantileverPiece _pendingCantileverPiece;

        public event Action<CantileverPieceInserted> CantileverPieceInserted;

        public RackCadClassicResult RequestCantileverPiece(CantileverPieceInsertRequest request)
        {
            if (request?.Piece == null) return RackCadClassicResult.Without(RackCadClassicStatus.Failed, "No hay una pieza que insertar.");
            return Send(CantileverPieceDoorRules.InsertCommand + " ",
                document => _pendingCantileverPiece = new PendingCantileverPiece(request, KeyOf(document)),
                () => _pendingCantileverPiece = null);
        }

        /// <summary>The piece that waits, taken once by its command; null when there is none.</summary>
        internal static PendingCantileverPiece TakePendingCantileverPiece()
        {
            var pending = _pendingCantileverPiece;
            _pendingCantileverPiece = null;
            return pending;
        }

        private static void AbandonCantileverPiece(long requestId)
        {
            if (_pendingCantileverPiece != null && _pendingCantileverPiece.Request.RequestId == requestId) _pendingCantileverPiece = null;
        }

        internal void AnswerCantileverPiece(CantileverPieceInserted inserted) => Raise(() => CantileverPieceInserted?.Invoke(inserted));
    }
}
