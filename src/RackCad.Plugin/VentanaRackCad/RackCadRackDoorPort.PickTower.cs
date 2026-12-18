using System;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 1): the door of the page «Torre de picking» of the RackCad window, with the rules of the door to a rack (<see cref="Send"/>:
    /// an active document, no command in progress, the request kept before it is handed over and the focus back to the drawing), as the door
    /// of «Perfil estructural». The command (RACKTORREINSERTAR) lives in <c>RackTorreCommands.cs</c>; it takes its request once and answers
    /// with its number, and a request the window abandoned (<see cref="Abandon"/>) is dropped, so a late command does nothing. This file holds
    /// no AutoCAD transaction and no lock.
    /// </summary>
    public sealed partial class RackCadRackDoorPort : IRackCadPickTowerDoorPort
    {
        /// <summary>An insertion of the page that waits for its command: the request (its immutable section and schematic) and the drawing it is for.</summary>
        internal sealed record PendingPickTowerInsert(PickTowerInsertRequest Request, long Document)
        {
            public long RequestId => Request.RequestId;
        }

        private static PendingPickTowerInsert _pendingPickTowerInsert;

        public event Action<PickTowerInserted> PickTowerInserted;

        public RackCadClassicResult RequestPickTowerInsert(PickTowerInsertRequest request)
        {
            var refusal = PickTowerDoorRules.RefusalOf(request);
            if (refusal != null) return RackCadClassicResult.Without(RackCadClassicStatus.Failed, refusal);

            // The section and the schematic are immutable: the request itself is the copy that waits.
            return Send(PickTowerDoorRules.InsertCommand + " ",
                document => _pendingPickTowerInsert = new PendingPickTowerInsert(request, KeyOf(document)),
                () => _pendingPickTowerInsert = null);
        }

        /// <summary>The insertion of the page that waits, taken once by its command; null when there is none.</summary>
        internal static PendingPickTowerInsert TakePendingPickTowerInsert()
        {
            var pending = _pendingPickTowerInsert;
            _pendingPickTowerInsert = null;
            return pending;
        }

        // «Dejar de esperar» of the request of the page (called by Abandon).
        private static void AbandonPickTower(long requestId)
        {
            if (_pendingPickTowerInsert != null && _pendingPickTowerInsert.RequestId == requestId) _pendingPickTowerInsert = null;
        }

        internal void AnswerPickTowerInsert(PickTowerInserted inserted) => Raise(() => PickTowerInserted?.Invoke(inserted));
    }
}
