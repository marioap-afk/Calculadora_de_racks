using System;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// I-78 (Lote 2): the door of the page «Mezzanine» of the RackCad window, with the rules of the door to a rack (<see cref="Send"/>: an
    /// active document, no command in progress, the request kept before it is handed over and the focus back to the drawing), as the doors of
    /// «Perfil estructural» and «Torre de picking». The command (RACKMEZZANINEINSERTAR) lives in <c>RackMezzanineCommands.cs</c>; it takes its
    /// request once and answers with its number, and a request the window abandoned (<see cref="Abandon"/>) is dropped, so a late command does
    /// nothing. This file holds no AutoCAD transaction and no lock. I-78 Lote 3: the same door carries «Traer del dibujo…»
    /// (RACKMEZZANINEABRIR) and «Actualizar en el dibujo» (RACKMEZZANINEACTUALIZAR); each command only takes a request of its own action.
    /// </summary>
    public sealed partial class RackCadRackDoorPort : IRackCadMezzanineDoorPort
    {
        /// <summary>An insertion of the page that waits for its command: the request (its immutable drawing) and the drawing it is for.</summary>
        internal sealed record PendingMezzanineInsert(MezzanineInsertRequest Request, long Document)
        {
            public long RequestId => Request.RequestId;
        }

        private static PendingMezzanineInsert _pendingMezzanineInsert;

        public event Action<MezzanineInserted> MezzanineInserted;

        public RackCadClassicResult RequestMezzanineInsert(MezzanineInsertRequest request)
        {
            var refusal = MezzanineDoorRules.RefusalOf(request);
            if (refusal != null) return RackCadClassicResult.Without(RackCadClassicStatus.Failed, refusal);

            // The drawing of the page is immutable: the request itself is the copy that waits.
            return Send(MezzanineDoorRules.CommandOf(request.Action) + " ",
                document => _pendingMezzanineInsert = new PendingMezzanineInsert(request, KeyOf(document)),
                () => _pendingMezzanineInsert = null);
        }

        /// <summary>
        /// The request of the page that waits, taken once by the command of its action; null when there is none, or it is of another action
        /// (then it keeps waiting for its own command: an «Abrir» typed by hand never eats an insertion).
        /// </summary>
        internal static PendingMezzanineInsert TakePendingMezzanine(MezzanineDoorAction action)
        {
            var pending = _pendingMezzanineInsert;
            if (pending == null || pending.Request.Action != action) return null;
            _pendingMezzanineInsert = null;
            return pending;
        }

        // «Dejar de esperar» of the request of the page (called by Abandon).
        private static void AbandonMezzanine(long requestId)
        {
            if (_pendingMezzanineInsert != null && _pendingMezzanineInsert.RequestId == requestId) _pendingMezzanineInsert = null;
        }

        internal void AnswerMezzanineInsert(MezzanineInserted inserted) => Raise(() => MezzanineInserted?.Invoke(inserted));
    }
}
