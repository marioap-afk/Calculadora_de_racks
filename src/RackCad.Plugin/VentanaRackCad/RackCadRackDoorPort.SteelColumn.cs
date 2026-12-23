using System;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// I-88: the door of the page «Columna» of the RackCad window, with the rules of the door to a rack (<see cref="Send"/>: an active document, no command in progress, the request
    /// kept before it is handed over and the focus back to the drawing). The commands live in <c>RackColumnaCommands.cs</c>; each one takes its request once and answers with its
    /// number, and a request the window abandoned (<see cref="Abandon"/>) is dropped, so a late command does nothing. This file holds no AutoCAD transaction and no lock.
    /// </summary>
    public sealed partial class RackCadRackDoorPort : IRackCadSteelColumnDoorPort
    {
        /// <summary>A write of the page that waits for its command: the request (its immutable column) and the drawing it is for.</summary>
        internal sealed record PendingSteelColumnWrite(SteelColumnWriteRequest Request, long Document);

        private static PendingRead _pendingSteelColumnRead;
        private static PendingSteelColumnWrite _pendingSteelColumnWrite;

        public event Action<SteelColumnRead> SteelColumnRead;

        public event Action<SteelColumnWritten> SteelColumnWritten;

        public RackCadClassicResult RequestSteelColumn(RackDoorRequest request)
        {
            if (request == null) return RackCadClassicResult.Without(RackCadClassicStatus.Failed, SteelColumnDoorTexts.NothingWaiting);
            return Send(SteelColumnDoorRules.ReadCommand + " ",
                document => _pendingSteelColumnRead = new PendingRead(request.RequestId, request.RackId?.Trim(), KeyOf(document)),
                () => _pendingSteelColumnRead = null);
        }

        public RackCadClassicResult RequestSteelColumnWrite(SteelColumnWriteRequest request)
        {
            if (request == null) return RackCadClassicResult.Without(RackCadClassicStatus.Failed, SteelColumnDoorTexts.NothingToWrite);

            // The column is immutable: the request itself is the copy that waits.
            return Send((request.Inserts ? SteelColumnDoorRules.InsertCommand : SteelColumnDoorRules.UpdateCommand) + " ",
                document => _pendingSteelColumnWrite = new PendingSteelColumnWrite(request, KeyOf(document)),
                () => _pendingSteelColumnWrite = null);
        }

        /// <summary>The read that waits, taken once by RACKCOLUMNAABRIR; null when there is none.</summary>
        internal static PendingRead TakePendingSteelColumnRead()
        {
            var pending = _pendingSteelColumnRead;
            _pendingSteelColumnRead = null;
            return pending;
        }

        /// <summary>The write that waits, taken once by the command it was handed to; null when there is none, or when it is of the other command.</summary>
        internal static PendingSteelColumnWrite TakePendingSteelColumnWrite(bool inserts)
        {
            var pending = _pendingSteelColumnWrite;
            if (pending == null || pending.Request.Inserts != inserts) return null;
            _pendingSteelColumnWrite = null;
            return pending;
        }

        // «Dejar de esperar» of the request of the page (called by Abandon).
        private static void AbandonSteelColumn(long requestId)
        {
            if (_pendingSteelColumnRead != null && _pendingSteelColumnRead.RequestId == requestId) _pendingSteelColumnRead = null;
            if (_pendingSteelColumnWrite != null && _pendingSteelColumnWrite.Request.RequestId == requestId) _pendingSteelColumnWrite = null;
        }

        internal void AnswerSteelColumnRead(SteelColumnRead read) => Raise(() => SteelColumnRead?.Invoke(read));

        internal void AnswerSteelColumnWrite(SteelColumnWritten written) => Raise(() => SteelColumnWritten?.Invoke(written));
    }
}
