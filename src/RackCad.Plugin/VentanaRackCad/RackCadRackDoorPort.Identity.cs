using System;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// I-95: the door of «Recuperar» of a block without identity (RACKIDENTIDADRECUPERAR), with the rules of the door to a rack
    /// (<see cref="Send"/>). No AutoCAD transaction and no lock here.
    /// </summary>
    public sealed partial class RackCadRackDoorPort : IRackCadIdentityDoorPort
    {
        internal sealed record PendingIdentity(RackIdentityRequest Request, long Document);

        private static PendingIdentity _pendingIdentity;

        public event Action<RackIdentityAnswer> IdentityAnswered;

        public RackCadClassicResult RequestIdentity(RackIdentityRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.View)) return RackCadClassicResult.Without(RackCadClassicStatus.Failed, "No hay un bloque elegido.");
            return Send(RackIdentityRecovery.Command + " ",
                document => _pendingIdentity = new PendingIdentity(request, KeyOf(document)),
                () => _pendingIdentity = null);
        }

        /// <summary>The request that waits, taken once by its command; null when there is none.</summary>
        internal static PendingIdentity TakePendingIdentity()
        {
            var pending = _pendingIdentity;
            _pendingIdentity = null;
            return pending;
        }

        private static void AbandonIdentity(long requestId)
        {
            if (_pendingIdentity != null && _pendingIdentity.Request.RequestId == requestId) _pendingIdentity = null;
        }

        internal void AnswerIdentity(RackIdentityAnswer answer) => Raise(() => IdentityAnswered?.Invoke(answer));
    }
}
