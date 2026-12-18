using System;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Shared.Access;
using RackCad.Application.Workspace;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-78 (Lote 2): the page «Mezzanine» of the RackCad window asks AutoCAD to insert the plan of the floor it shows (RACKMEZZANINEINSERTAR).
    /// The request carries the drawing the page built and previewed (floor, layout, list of pieces and plan); it is immutable, so nothing the
    /// user does afterwards reaches what AutoCAD inserts.
    /// </summary>
    public sealed record MezzanineInsertRequest(long RequestId, SessionId Session, MezzanineDrawing Drawing);

    /// <summary>
    /// I-78 (Lote 2): what AutoCAD answered to the request of that number. <see cref="Message"/> is what the page says; <see cref="Report"/>
    /// is the line the command line received; <see cref="UnitsWarned"/> is whether the advisory of the units (I-05) fired before the point.
    /// </summary>
    public sealed record MezzanineInserted(long RequestId, bool Inserted, bool Failed, string Message, string BlockName = null, string Report = null,
        bool UnitsWarned = false);

    /// <summary>
    /// I-78 (Lote 2): the door of the page «Mezzanine», with the rules of the other doors of the window (the doors of «Perfil estructural» and
    /// of «Torre de picking» are its model): ONE numbered request that waits BEFORE its command is handed over, only in the drawing that was
    /// active, «Dejar de esperar» (<see cref="IRackCadRackDoorPort.Abandon"/>) and <see cref="IRackCadRackDoorPort.RequestStarted"/> when the
    /// command takes it. The command asks the insertion point and draws the plan as a loose block (one transaction, one regen), so one «U»
    /// undoes it; its answer comes with <see cref="MezzanineInserted"/>.
    /// </summary>
    public interface IRackCadMezzanineDoorPort : IRackCadRackDoorPort
    {
        RackCadClassicResult RequestMezzanineInsert(MezzanineInsertRequest request);

        event Action<MezzanineInserted> MezzanineInserted;
    }

    /// <summary>I-78 (Lote 2): the pure rules and the texts of the door of the page «Mezzanine»; the command and the page only call them.</summary>
    public static class MezzanineDoorRules
    {
        /// <summary>The command that opens the page (as RACKSECCION opens «Perfil estructural»).</summary>
        public const string OpenCommand = "RACKMEZZANINE";

        /// <summary>The command of the door: it takes the request, asks the point and draws (one «U»).</summary>
        public const string InsertCommand = "RACKMEZZANINEINSERTAR";

        /// <summary>What the command line says when the command runs with no request (without accents, as the lines of the Plugin).</summary>
        public const string NoRequestText = "RACKMEZZANINEINSERTAR la usa la ventana RackCad: no hay ningun mezzanine pendiente de insertar.";

        public const string OtherDrawingText =
            "La orden corrió en otro dibujo que el de la ventana: no se insertó nada. Vuelve a ese dibujo y pulsa «Insertar en el dibujo…» otra vez.";

        public const string NothingToInsertText = "No hay un mezzanine que insertar: describe el piso en la página.";

        public const string ErrorsText = "El piso tiene errores: corrígelos en la página y vuelve a pulsar «Insertar en el dibujo…».";

        public const string MismatchText = "La planta no es la del piso de la página: no se insertó nada. Vuelve a pulsar «Insertar en el dibujo…».";

        public const string CancelledText = "No se insertó nada: se canceló el punto de inserción. El dibujo no cambió.";

        /// <summary>The advisory of the units (I-05), as the page says it; the command line keeps the words of RackUnitsGuard.</summary>
        public const string UnitsText =
            "Aviso de unidades: el dibujo no está en pulgadas (INSUNITS). RackCad dibuja en pulgadas y no convierte ni reescala nada, así que el "
            + "mezzanine queda a escala de pulgadas.";

        /// <summary>The page waits for the command to take its request.</summary>
        public const string WaitingText = "Esperando a que AutoCAD tome la inserción del mezzanine.";

        /// <summary>The command took the request: AutoCAD asks the point.</summary>
        public const string TakenText =
            "AutoCAD pide el punto de inserción del mezzanine (la esquina del frente a la izquierda) en la línea de órdenes: indícalo en el dibujo "
            + "o cancélalo con Esc. La ventana recibirá su respuesta.";

        public const string StoppedText = "Se dejó de esperar a AutoCAD: si la orden llega a correr, no insertará nada.";

        public const string DrawingClosedText = "Se cerró el dibujo de la inserción: no se insertó nada.";

        /// <summary>Why the request cannot be inserted; null when it can.</summary>
        public static string RefusalOf(MezzanineInsertRequest request)
        {
            var drawing = request?.Drawing;
            if (drawing?.Floor == null || drawing.Layout == null || drawing.Plan == null) return NothingToInsertText;
            if (!ReferenceEquals(drawing.Layout.Floor, drawing.Floor)) return MismatchText;
            return MezzanineRules.IsValid(drawing.Floor) ? null : ErrorsText;
        }

        /// <summary>
        /// The answer when the plan was drawn: its block, that it is a loose plan (no rack: not in the list and never reopened), which blocks
        /// are still provisional, and that one «U» undoes it.
        /// </summary>
        public static MezzanineInserted Inserted(long requestId, string blockName, string report, bool unitsWarned, int provisionalBlocks = 0) =>
            new MezzanineInserted(requestId, true, false,
                "AutoCAD insertó el mezzanine como el bloque «" + (blockName ?? string.Empty) + "». Es un esquema suelto, sin datos de rack: no sale "
                + "en la lista de la ventana ni se reabre."
                + (provisionalBlocks > 0
                    ? " " + provisionalBlocks + (provisionalBlocks == 1 ? " bloque se dibujó" : " bloques se dibujaron")
                      + " con geometría provisional porque el dibujo no los tenía."
                    : string.Empty)
                + " Un «U» lo deshace.",
                blockName, report, unitsWarned);

        /// <summary>The answer when the user cancelled the point: nothing was created.</summary>
        public static MezzanineInserted Cancelled(long requestId, string report, bool unitsWarned) =>
            new MezzanineInserted(requestId, false, false, CancelledText, null, report, unitsWarned);

        /// <summary>The answer when the drawing failed BEFORE the commit, or before anything was created: «El dibujo no cambió» is true.</summary>
        public static MezzanineInserted Failed(long requestId, string error, string report, bool unitsWarned) =>
            new MezzanineInserted(requestId, false, true,
                "No se pudo dibujar el mezzanine: " + (string.IsNullOrWhiteSpace(error) ? "sin detalle." : error.Trim()) + " El dibujo no cambió.",
                null, report, unitsWarned);

        /// <summary>The plan WAS committed and what failed came after it (the regen): the answer says it is in the drawing.</summary>
        public static MezzanineInserted DrawnButFailed(long requestId, string blockName, string error, string report, bool unitsWarned) =>
            new MezzanineInserted(requestId, true, true,
                "AutoCAD insertó el mezzanine como el bloque «" + (blockName ?? string.Empty) + "», pero después falló: "
                + (string.IsNullOrWhiteSpace(error) ? "sin detalle" : error.Trim().TrimEnd('.')) + ". Revisa el dibujo: un «U» deshace la inserción.",
                blockName, report, unitsWarned);

        /// <summary>The answer when the command refused the request before asking anything (another drawing, nothing to insert).</summary>
        public static MezzanineInserted Refused(long requestId, string text) =>
            new MezzanineInserted(requestId, false, true, string.IsNullOrWhiteSpace(text) ? NothingToInsertText : text.Trim());

        /// <summary>The line of the command line after the insertion (without accents, as the lines of the Plugin).</summary>
        public static string ReportOf(MezzanineDrawing drawing, string blockName, bool placed, string error)
        {
            if (!string.IsNullOrWhiteSpace(error)) return "RackCad: no se pudo dibujar el mezzanine. " + error.Trim();
            if (!placed) return "RackCad: insercion cancelada; no se dejo nada en el dibujo.";
            var floor = drawing?.Floor;
            var size = floor == null ? string.Empty
                : " " + AccessNumbers.Inches(floor.Length) + " x " + AccessNumbers.Inches(floor.Width) + " a " + AccessNumbers.Inches(floor.Elevation) + ".";
            return "RackCad: mezzanine insertado como bloque '" + (blockName ?? string.Empty) + "' (esquema, sin datos de rack)." + size;
        }
    }
}
