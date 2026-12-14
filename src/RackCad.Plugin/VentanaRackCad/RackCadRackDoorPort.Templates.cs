using System;
using System.Collections.Generic;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.RackFrames;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// I-76: the door of the page «Plantillas» of the RackCad window, with the rules of the door of the page «Variables»: the request waits
    /// with its number and the drawing that is active, its command (RACKPLANTILLASLEER or RACKPLANTILLASAPLICAR,
    /// <see cref="RackCadTemplatesDoorCommands"/>) takes it once, and «Dejar de esperar» drops it. The write waits with its own copies.
    /// </summary>
    public sealed partial class RackCadRackDoorPort : IRackCadTemplatesDoorPort
    {
        internal const string TemplatesReadCommand = "RACKPLANTILLASLEER";
        internal const string TemplatesWriteCommand = "RACKPLANTILLASAPLICAR";

        internal sealed record PendingTemplatesRead(long RequestId, long Document);

        internal sealed record PendingTemplatesWrite(TemplatesDoorWrite Write, long Document)
        {
            public long RequestId => Write.RequestId;
        }

        private static PendingTemplatesRead _pendingTemplatesRead;
        private static PendingTemplatesWrite _pendingTemplatesWrite;

        public event Action<TemplatesDoorRead> TemplatesRead;

        public event Action<TemplatesDoorWritten> TemplatesWritten;

        public RackCadClassicResult RequestTemplates(TemplatesDoorRequest request)
        {
            if (request == null) return RackCadClassicResult.Without(RackCadClassicStatus.Failed, "No hay ninguna lectura que pedir.");
            return Send(TemplatesReadCommand + " ",
                document => _pendingTemplatesRead = new PendingTemplatesRead(request.RequestId, KeyOf(document)),
                () => _pendingTemplatesRead = null);
        }

        public RackCadClassicResult RequestTemplatesWrite(TemplatesDoorWrite write)
        {
            // A cabecera, a frente or nivel template (I-76), or a delete: exactly one of them.
            if (write == null || !write.IsWellFormed)
                return RackCadClassicResult.Without(RackCadClassicStatus.Failed, "No hay ninguna plantilla que escribir.");
            var copy = write with
            {
                Template = write.Template == null ? null : DrawingCabeceraTemplates.CopyOf(write.Template),
                SystemTemplate = write.SystemTemplate == null ? null : SelectiveSystemTemplates.CopyOf(write.SystemTemplate),
                KeepOwnRackIds = new List<string>(write.KeepOwnRackIds ?? Array.Empty<string>()),
            };
            return Send(TemplatesWriteCommand + " ",
                document => _pendingTemplatesWrite = new PendingTemplatesWrite(copy, KeyOf(document)),
                () => _pendingTemplatesWrite = null);
        }

        /// <summary>The read of the page that waits, taken once by its command; null when there is none.</summary>
        internal static PendingTemplatesRead TakePendingTemplatesRead()
        {
            var pending = _pendingTemplatesRead;
            _pendingTemplatesRead = null;
            return pending;
        }

        /// <summary>The write of the page that waits, taken once by its command; null when there is none.</summary>
        internal static PendingTemplatesWrite TakePendingTemplatesWrite()
        {
            var pending = _pendingTemplatesWrite;
            _pendingTemplatesWrite = null;
            return pending;
        }

        private static void AbandonTemplates(long requestId)
        {
            if (_pendingTemplatesRead != null && _pendingTemplatesRead.RequestId == requestId) _pendingTemplatesRead = null;
            if (_pendingTemplatesWrite != null && _pendingTemplatesWrite.RequestId == requestId) _pendingTemplatesWrite = null;
        }

        internal void AnswerTemplatesRead(TemplatesDoorRead read) => Raise(() => TemplatesRead?.Invoke(read));

        internal void AnswerTemplatesWrite(TemplatesDoorWritten written) => Raise(() => TemplatesWritten?.Invoke(written));
    }
}
