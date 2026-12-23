using System;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// I-88: the door of the page «Marco rígido» of the RackCad window, with the rules of the door to a rack (<see cref="Send"/>: an active document, no command in progress, the request
    /// kept before it is handed over and the focus back to the drawing). The commands live in <c>RackMarcoCommands.cs</c>; each one takes its request once and answers with its
    /// number, and a request the window abandoned (<see cref="Abandon"/>) is dropped, so a late command does nothing. This file holds no AutoCAD transaction and no lock.
    /// </summary>
    public sealed partial class RackCadRackDoorPort : IRackCadSteelFrameDoorPort
    {
        /// <summary>A write of the page that waits for its command: the request (its immutable frame) and the drawing it is for.</summary>
        internal sealed record PendingSteelFrameWrite(SteelFrameWriteRequest Request, long Document);

        private static PendingRead _pendingSteelFrameRead;
        private static PendingSteelFrameWrite _pendingSteelFrameWrite;

        public event Action<SteelFrameRead> SteelFrameRead;

        public event Action<SteelFrameWritten> SteelFrameWritten;

        public RackCadClassicResult RequestSteelFrame(RackDoorRequest request)
        {
            if (request == null) return RackCadClassicResult.Without(RackCadClassicStatus.Failed, SteelFrameDoorTexts.NothingWaiting);
            return Send(SteelFrameDoorRules.ReadCommand + " ",
                document => _pendingSteelFrameRead = new PendingRead(request.RequestId, request.RackId?.Trim(), KeyOf(document)),
                () => _pendingSteelFrameRead = null);
        }

        public RackCadClassicResult RequestSteelFrameWrite(SteelFrameWriteRequest request)
        {
            if (request == null) return RackCadClassicResult.Without(RackCadClassicStatus.Failed, SteelFrameDoorTexts.NothingToWrite);

            // The frame is immutable: the request itself is the copy that waits.
            return Send((request.Inserts ? SteelFrameDoorRules.InsertCommand : SteelFrameDoorRules.UpdateCommand) + " ",
                document => _pendingSteelFrameWrite = new PendingSteelFrameWrite(request, KeyOf(document)),
                () => _pendingSteelFrameWrite = null);
        }

        /// <summary>The read that waits, taken once by RACKMARCOABRIR; null when there is none.</summary>
        internal static PendingRead TakePendingSteelFrameRead()
        {
            var pending = _pendingSteelFrameRead;
            _pendingSteelFrameRead = null;
            return pending;
        }

        /// <summary>The write that waits, taken once by the command it was handed to; null when there is none, or when it is of the other command.</summary>
        internal static PendingSteelFrameWrite TakePendingSteelFrameWrite(bool inserts)
        {
            var pending = _pendingSteelFrameWrite;
            if (pending == null || pending.Request.Inserts != inserts) return null;
            _pendingSteelFrameWrite = null;
            return pending;
        }

        // «Dejar de esperar» of the request of the page (called by Abandon).
        private static void AbandonSteelFrame(long requestId)
        {
            if (_pendingSteelFrameRead != null && _pendingSteelFrameRead.RequestId == requestId) _pendingSteelFrameRead = null;
            if (_pendingSteelFrameWrite != null && _pendingSteelFrameWrite.Request.RequestId == requestId) _pendingSteelFrameWrite = null;
        }

        internal void AnswerSteelFrameRead(SteelFrameRead read) => Raise(() => SteelFrameRead?.Invoke(read));

        internal void AnswerSteelFrameWrite(SteelFrameWritten written) => Raise(() => SteelFrameWritten?.Invoke(written));
    }
}
