using System;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// I-88: the door of the page «Viga» of the RackCad window, with the rules of the door to a rack (<see cref="Send"/>: an active document, no command in progress, the request
    /// kept before it is handed over and the focus back to the drawing). The commands live in <c>RackVigaCommands.cs</c>; each one takes its request once and answers with its
    /// number, and a request the window abandoned (<see cref="Abandon"/>) is dropped, so a late command does nothing. This file holds no AutoCAD transaction and no lock.
    /// </summary>
    public sealed partial class RackCadRackDoorPort : IRackCadSteelBeamDoorPort
    {
        /// <summary>A write of the page that waits for its command: the request (its immutable beam) and the drawing it is for.</summary>
        internal sealed record PendingSteelBeamWrite(SteelBeamWriteRequest Request, long Document);

        private static PendingRead _pendingSteelBeamRead;
        private static PendingSteelBeamWrite _pendingSteelBeamWrite;

        public event Action<SteelBeamRead> SteelBeamRead;

        public event Action<SteelBeamWritten> SteelBeamWritten;

        public RackCadClassicResult RequestSteelBeam(RackDoorRequest request)
        {
            if (request == null) return RackCadClassicResult.Without(RackCadClassicStatus.Failed, SteelBeamDoorTexts.NothingWaiting);
            return Send(SteelBeamDoorRules.ReadCommand + " ",
                document => _pendingSteelBeamRead = new PendingRead(request.RequestId, request.RackId?.Trim(), KeyOf(document)),
                () => _pendingSteelBeamRead = null);
        }

        public RackCadClassicResult RequestSteelBeamWrite(SteelBeamWriteRequest request)
        {
            if (request == null) return RackCadClassicResult.Without(RackCadClassicStatus.Failed, SteelBeamDoorTexts.NothingToWrite);

            // The beam is immutable: the request itself is the copy that waits.
            return Send((request.Inserts ? SteelBeamDoorRules.InsertCommand : SteelBeamDoorRules.UpdateCommand) + " ",
                document => _pendingSteelBeamWrite = new PendingSteelBeamWrite(request, KeyOf(document)),
                () => _pendingSteelBeamWrite = null);
        }

        /// <summary>The read that waits, taken once by RACKVIGAABRIR; null when there is none.</summary>
        internal static PendingRead TakePendingSteelBeamRead()
        {
            var pending = _pendingSteelBeamRead;
            _pendingSteelBeamRead = null;
            return pending;
        }

        /// <summary>The write that waits, taken once by the command it was handed to; null when there is none, or when it is of the other command.</summary>
        internal static PendingSteelBeamWrite TakePendingSteelBeamWrite(bool inserts)
        {
            var pending = _pendingSteelBeamWrite;
            if (pending == null || pending.Request.Inserts != inserts) return null;
            _pendingSteelBeamWrite = null;
            return pending;
        }

        // «Dejar de esperar» of the request of the page (called by Abandon).
        private static void AbandonSteelBeam(long requestId)
        {
            if (_pendingSteelBeamRead != null && _pendingSteelBeamRead.RequestId == requestId) _pendingSteelBeamRead = null;
            if (_pendingSteelBeamWrite != null && _pendingSteelBeamWrite.Request.RequestId == requestId) _pendingSteelBeamWrite = null;
        }

        internal void AnswerSteelBeamRead(SteelBeamRead read) => Raise(() => SteelBeamRead?.Invoke(read));

        internal void AnswerSteelBeamWrite(SteelBeamWritten written) => Raise(() => SteelBeamWritten?.Invoke(written));
    }
}
