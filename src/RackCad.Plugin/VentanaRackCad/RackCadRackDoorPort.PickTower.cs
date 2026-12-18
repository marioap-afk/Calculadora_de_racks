using System;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 1; Lote 5: the read and the update of a tower of the drawing, RACKTORREABRIR and RACKTORREAPLICAR): the door of the page
    /// «Torre de picking» of the RackCad window, with the rules of the door to a rack (<see cref="Send"/>:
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

        /// <summary>Lote 5: «Actualizar en el dibujo» that waits for RACKTORREAPLICAR: the request (its immutable section) and its drawing.</summary>
        internal sealed record PendingPickTowerUpdate(PickTowerUpdateRequest Request, long Document)
        {
            public long RequestId => Request.RequestId;
        }

        private static PendingRead _pendingPickTowerRead;
        private static PendingPickTowerUpdate _pendingPickTowerUpdate;

        public event Action<PickTowerInserted> PickTowerInserted;

        public event Action<PickTowerDesignRead> PickTowerRead;

        public event Action<PickTowerUpdated> PickTowerUpdated;

        /// <summary>Lote 5 (D-37): «Editar aquí» of a tower, or RACKEDITAR on one; RACKTORREABRIR only reads.</summary>
        public RackCadClassicResult RequestPickTowerDesign(RackDoorRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.RackId))
                return RackCadClassicResult.Without(RackCadClassicStatus.Failed, "La torre no tiene una identidad válida.");

            return Send(PickTowerEditRules.ReadCommand + " ",
                document => _pendingPickTowerRead = new PendingRead(request.RequestId, request.RackId.Trim(), KeyOf(document)),
                () => _pendingPickTowerRead = null);
        }

        /// <summary>Lote 5 (D-38): «Actualizar en el dibujo»; the section is immutable, so the request itself is the copy that waits.</summary>
        public RackCadClassicResult RequestPickTowerUpdate(PickTowerUpdateRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.RackId) || request.Section == null)
                return RackCadClassicResult.Without(RackCadClassicStatus.Failed, PickTowerEditRules.NothingToWriteText);

            var copy = request with { RackId = request.RackId.Trim() };
            return Send(PickTowerEditRules.UpdateCommand + " ",
                document => _pendingPickTowerUpdate = new PendingPickTowerUpdate(copy, KeyOf(document)),
                () => _pendingPickTowerUpdate = null);
        }

        /// <summary>The read of a tower that waits, taken once by RACKTORREABRIR; null when there is none.</summary>
        internal static PendingRead TakePendingPickTowerRead()
        {
            var pending = _pendingPickTowerRead;
            _pendingPickTowerRead = null;
            return pending;
        }

        /// <summary>The update of a tower that waits, taken once by RACKTORREAPLICAR; null when there is none.</summary>
        internal static PendingPickTowerUpdate TakePendingPickTowerUpdate()
        {
            var pending = _pendingPickTowerUpdate;
            _pendingPickTowerUpdate = null;
            return pending;
        }

        internal void AnswerPickTowerRead(PickTowerDesignRead read) => Raise(() => PickTowerRead?.Invoke(read));

        internal void AnswerPickTowerUpdate(PickTowerUpdated updated) => Raise(() => PickTowerUpdated?.Invoke(updated));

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
            if (_pendingPickTowerRead != null && _pendingPickTowerRead.RequestId == requestId) _pendingPickTowerRead = null; // Lote 5
            if (_pendingPickTowerUpdate != null && _pendingPickTowerUpdate.RequestId == requestId) _pendingPickTowerUpdate = null; // Lote 5
        }

        internal void AnswerPickTowerInsert(PickTowerInserted inserted) => Raise(() => PickTowerInserted?.Invoke(inserted));
    }
}
