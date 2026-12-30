using System;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// I-95: the door to the properties of a rack without its editor (RACKPROPIEDADESABRIR, RACKPROPIEDADESAPLICAR), with the rules of the door to a
    /// rack (<see cref="Send"/>). No AutoCAD transaction and no lock here.
    /// </summary>
    public sealed partial class RackCadRackDoorPort : IRackCadPropertiesDoorPort
    {
        internal sealed record PendingPropertiesWrite(RackPropertiesDoorWrite Write, long Document);

        private static PendingRead _pendingPropertiesRead;
        private static PendingPropertiesWrite _pendingPropertiesWrite;

        public event Action<RackPropertiesDoorRead> PropertiesRead;

        public event Action<RackPropertiesDoorWritten> PropertiesWritten;

        public RackCadClassicResult RequestProperties(RackDoorRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.RackId)) return RackCadClassicResult.Without(RackCadClassicStatus.Failed, "El rack no tiene una identidad válida.");
            return Send(RackPropertiesDoorRules.ReadCommand + " ",
                document => _pendingPropertiesRead = new PendingRead(request.RequestId, request.RackId.Trim(), KeyOf(document)),
                () => _pendingPropertiesRead = null);
        }

        public RackCadClassicResult RequestPropertiesUpdate(RackPropertiesDoorWrite write)
        {
            if (string.IsNullOrWhiteSpace(write?.RackId) || write.Properties == null) return RackCadClassicResult.Without(RackCadClassicStatus.Failed, "No hay propiedades que escribir.");
            return Send(RackPropertiesDoorRules.WriteCommand + " ",
                document => _pendingPropertiesWrite = new PendingPropertiesWrite(write with { RackId = write.RackId.Trim() }, KeyOf(document)),
                () => _pendingPropertiesWrite = null);
        }

        /// <summary>The read that waits, taken once by its command; null when there is none.</summary>
        internal static PendingRead TakePendingPropertiesRead()
        {
            var pending = _pendingPropertiesRead;
            _pendingPropertiesRead = null;
            return pending;
        }

        /// <summary>The write that waits, taken once by its command; null when there is none.</summary>
        internal static PendingPropertiesWrite TakePendingPropertiesWrite()
        {
            var pending = _pendingPropertiesWrite;
            _pendingPropertiesWrite = null;
            return pending;
        }

        private static void AbandonRackProperties(long requestId)
        {
            if (_pendingPropertiesRead != null && _pendingPropertiesRead.RequestId == requestId) _pendingPropertiesRead = null;
            if (_pendingPropertiesWrite != null && _pendingPropertiesWrite.Write.RequestId == requestId) _pendingPropertiesWrite = null;
        }

        internal void AnswerPropertiesRead(RackPropertiesDoorRead read) => Raise(() => PropertiesRead?.Invoke(read));

        internal void AnswerPropertiesWrite(RackPropertiesDoorWritten written) => Raise(() => PropertiesWritten?.Invoke(written));
    }
}
