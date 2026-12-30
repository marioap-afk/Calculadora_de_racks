using System;
using RackCad.Application.Workspace;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>What AutoCAD read of the custom properties of a rack, without its design; <paramref name="Properties"/> is null when it could not, with the reason.</summary>
    public sealed record RackPropertiesDoorRead(long RequestId, string RackId, RackPropertiesRead Properties, string Reason);

    /// <summary>The window asks AutoCAD to write ONLY the properties of a rack: the whole draft, over the properties it read.</summary>
    public sealed record RackPropertiesDoorWrite(long RequestId, SessionId Session, string RackId, RackPropertiesWrite Properties);

    /// <summary>What AutoCAD answered to that write; <paramref name="Properties"/>: what the drawing holds then, when it was written.</summary>
    public sealed record RackPropertiesDoorWritten(long RequestId, string RackId, bool Written, string Message, RackPropertiesRead Properties = null);

    /// <summary>
    /// I-95: the door to the properties of a rack without its editor: a mezzanine, a beam, a column or a frame, whose pages have no tab
    /// «Propiedades», and any rack whose design does not open. The rules are those of the other doors (one numbered request, answered by an event).
    /// </summary>
    public interface IRackCadPropertiesDoorPort
    {
        RackCadClassicResult RequestProperties(RackDoorRequest request);

        RackCadClassicResult RequestPropertiesUpdate(RackPropertiesDoorWrite write);

        event Action<RackPropertiesDoorRead> PropertiesRead;

        event Action<RackPropertiesDoorWritten> PropertiesWritten;
    }

    /// <summary>The names and the texts of that door. What can be read and written is decided where RACKPROPIEDADES and the tab decide it. Pure.</summary>
    public static class RackPropertiesDoorRules
    {
        public const string ReadCommand = "RACKPROPIEDADESABRIR";

        public const string WriteCommand = "RACKPROPIEDADESAPLICAR";

        public const string OtherDrawingText = "La orden corrió en otro dibujo que el del rack: no se hizo nada. Vuelve al dibujo del rack e inténtalo de nuevo.";

        public const string NotInDrawingText = "El rack no está en el dibujo.";

        public const string WrittenText = "Se escribieron las propiedades. El dibujo del rack no cambió. Un «U» en AutoCAD las devuelve.";

        /// <summary>They were written, and what the drawing holds then could not be read: the reason goes after it.</summary>
        public const string WrittenUnreadText = "Se escribieron las propiedades, pero no se pudieron volver a leer del dibujo. Pulsa «Volver a leer del dibujo». Un «U» en AutoCAD las devuelve. Motivo: ";

        /// <summary>The refusal of <see cref="RackPropertiesRules.ChangedText"/>, which speaks of an editor there is not here.</summary>
        public const string ChangedText =
            "Las propiedades de este rack cambiaron en el dibujo desde que se leyeron: no se escribieron. Pulsa «Descartar» y luego «Volver a leer del dibujo».";

        /// <summary>The note of the table, in place of the one of the tab of an editor, whose «Actualizar» redraws the rack.</summary>
        public const string NoteText = "Nombre y valor de texto, iguales en todas las vistas del rack. «Actualizar propiedades» escribe solo esto: no redibuja el rack ni toca su diseño.";

        /// <summary>What was read, with the note of a table that is written alone.</summary>
        public static RackPropertiesRead Alone(RackPropertiesRead read) => read == null || !read.Writable ? read : read with { Reason = NoteText };

        /// <summary>The answer of a write that is only of the properties, from the one the edge gives when they go with a redraw.</summary>
        public static RackPropertiesDoorWritten AnswerForWrite(long requestId, string rackId, RackDesignWritten done)
        {
            if (done == null) return Refused(requestId, rackId, "No se escribieron las propiedades.");
            if (done.PropertiesError == null && done.PropertiesUnread != null)
                return new RackPropertiesDoorWritten(requestId, rackId, true, WrittenUnreadText + done.PropertiesUnread, done.Properties);
            if (done.PropertiesError == null) return new RackPropertiesDoorWritten(requestId, rackId, true, WrittenText, done.Properties);
            return Refused(requestId, rackId, done.PropertiesError == RackPropertiesRules.ChangedText ? ChangedText : "No se escribieron las propiedades: " + done.PropertiesError);
        }

        public static RackPropertiesDoorWritten Refused(long requestId, string rackId, string reason) => new RackPropertiesDoorWritten(requestId, rackId, false, reason);
    }
}
