using System;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// I-78 (Lote 5): the door of the page «Mezzanine» of the RackCad window, with the rules of the door to a rack (<see cref="Send"/>: an active document, no
    /// command in progress, the request kept before it is handed over and the focus back to the drawing). The commands live in
    /// <c>RackMezzanineCommands.cs</c>; each one takes its request once and answers with its number, and a request the window abandoned
    /// (<see cref="Abandon"/>) is dropped, so a late command does nothing. This file holds no AutoCAD transaction and no lock.
    /// </summary>
    public sealed partial class RackCadRackDoorPort : IRackCadMezzanineDoorPort
    {
        /// <summary>A write of the page that waits for its command: the request (its immutable mezzanine) and the drawing it is for.</summary>
        internal sealed record PendingMezzanineWrite(MezzanineWriteRequest Request, long Document);

        private static PendingRead _pendingMezzanineRead;
        private static PendingMezzanineWrite _pendingMezzanineWrite;

        public event Action<MezzanineDesignRead> MezzanineRead;

        public event Action<MezzanineWritten> MezzanineWritten;

        public RackCadClassicResult RequestMezzanineDesign(RackDoorRequest request)
        {
            if (request == null) return RackCadClassicResult.Without(RackCadClassicStatus.Failed, MezzanineDoorRules.NothingWaitingText);
            return Send(MezzanineDoorRules.ReadCommand + " ",
                document => _pendingMezzanineRead = new PendingRead(request.RequestId, request.RackId?.Trim(), KeyOf(document)),
                () => _pendingMezzanineRead = null);
        }

        public RackCadClassicResult RequestMezzanineWrite(MezzanineWriteRequest request)
        {
            if (request?.Rack == null) return RackCadClassicResult.Without(RackCadClassicStatus.Failed, MezzanineDoorRules.NothingToWriteText);

            // The mezzanine is immutable: the request itself is the copy that waits.
            return Send((request.Inserts ? MezzanineDoorRules.InsertCommand : MezzanineDoorRules.UpdateCommand) + " ",
                document => _pendingMezzanineWrite = new PendingMezzanineWrite(request, KeyOf(document)),
                () => _pendingMezzanineWrite = null);
        }

        /// <summary>The read that waits, taken once by RACKMEZZANINEABRIR; null when there is none.</summary>
        internal static PendingRead TakePendingMezzanineRead()
        {
            var pending = _pendingMezzanineRead;
            _pendingMezzanineRead = null;
            return pending;
        }

        /// <summary>The write that waits, taken once by the command it was handed to; null when there is none, or when it is of the other command.</summary>
        internal static PendingMezzanineWrite TakePendingMezzanineWrite(bool inserts)
        {
            var pending = _pendingMezzanineWrite;
            if (pending == null || pending.Request.Inserts != inserts) return null;
            _pendingMezzanineWrite = null;
            return pending;
        }

        // «Dejar de esperar» of the request of the page (called by Abandon).
        private static void AbandonMezzanine(long requestId)
        {
            if (_pendingMezzanineRead != null && _pendingMezzanineRead.RequestId == requestId) _pendingMezzanineRead = null;
            if (_pendingMezzanineWrite != null && _pendingMezzanineWrite.Request.RequestId == requestId) _pendingMezzanineWrite = null;
        }

        internal void AnswerMezzanineRead(MezzanineDesignRead read) => Raise(() => MezzanineRead?.Invoke(read));

        internal void AnswerMezzanineWrite(MezzanineWritten written) => Raise(() => MezzanineWritten?.Invoke(written));
    }
}
