using System;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 1): the page «Torre de picking» of the RackCad window asks AutoCAD to insert the lateral schematic of the cross-section it
    /// shows (RACKTORREINSERTAR). The request carries the section and its schematic, the very objects the page built and previewed; both are
    /// immutable, so nothing the user does afterwards reaches what AutoCAD inserts.
    /// </summary>
    public sealed record PickTowerInsertRequest(long RequestId, SessionId Session, PickTowerSection Section, PickTowerSchematic Schematic);

    /// <summary>
    /// I-79 (Lote 1): what AutoCAD answered to the request of that number. <see cref="Message"/> is what the page says; <see cref="Report"/>
    /// is the line the command line received; <see cref="UnitsWarned"/> is whether the advisory of the units (I-05) fired before the point.
    /// </summary>
    public sealed record PickTowerInserted(long RequestId, bool Inserted, bool Failed, string Message, string BlockName = null, string Report = null,
        bool UnitsWarned = false);

    /// <summary>
    /// I-79 (Lote 1): the door of the page «Torre de picking», with the rules of the other doors of the window (the door of «Perfil
    /// estructural» is its model): ONE numbered request that waits BEFORE its command is handed over, only in the drawing that was active,
    /// «Dejar de esperar» (<see cref="IRackCadRackDoorPort.Abandon"/>) and <see cref="IRackCadRackDoorPort.RequestStarted"/> when the command
    /// takes it. The command asks the insertion point and draws the schematic as a loose block (one transaction, one regen), so one «U» undoes
    /// it; its answer comes with <see cref="PickTowerInserted"/>.
    /// </summary>
    public interface IRackCadPickTowerDoorPort : IRackCadRackDoorPort
    {
        RackCadClassicResult RequestPickTowerInsert(PickTowerInsertRequest request);

        event Action<PickTowerInserted> PickTowerInserted;
    }

    /// <summary>I-79 (Lote 1): the pure rules and the texts of the door of the page «Torre de picking»; the command and the page only call them.</summary>
    public static class PickTowerDoorRules
    {
        /// <summary>The command that opens the page (as RACKSECCION opens «Perfil estructural»).</summary>
        public const string OpenCommand = "RACKTORRE";

        /// <summary>The command of the door: it takes the request, asks the point and draws (one «U»).</summary>
        public const string InsertCommand = "RACKTORREINSERTAR";

        /// <summary>What the command line says when the command runs with no request (without accents, as the lines of the Plugin).</summary>
        public const string NoRequestText = "RACKTORREINSERTAR la usa la ventana RackCad: no hay ninguna torre pendiente de insertar.";

        public const string OtherDrawingText =
            "La orden corrió en otro dibujo que el de la ventana: no se insertó nada. Vuelve a ese dibujo y pulsa «Insertar en el dibujo…» otra vez.";

        public const string NothingToInsertText = "No hay una torre que insertar: describe el corte en la página.";

        public const string ErrorsText = "El corte tiene errores: corrígelos en la página y vuelve a pulsar «Insertar en el dibujo…».";

        public const string MismatchText = "El esquema no es el del corte de la página: no se insertó nada. Vuelve a pulsar «Insertar en el dibujo…».";

        public const string CancelledText = "No se insertó nada: se canceló el punto de inserción. El dibujo no cambió.";

        /// <summary>The advisory of the units (I-05), as the page says it; the command line keeps the words of RackUnitsGuard.</summary>
        public const string UnitsText =
            "Aviso de unidades: el dibujo no está en pulgadas (INSUNITS). RackCad dibuja en pulgadas y no convierte ni reescala nada, así que la "
            + "torre queda a escala de pulgadas.";

        /// <summary>The page waits for the command to take its request.</summary>
        public const string WaitingText = "Esperando a que AutoCAD tome la inserción de la torre.";

        /// <summary>The command took the request: AutoCAD asks the point.</summary>
        public const string TakenText =
            "AutoCAD pide el punto de inserción de la torre en la línea de órdenes: indícalo en el dibujo o cancélalo con Esc. La ventana recibirá su respuesta.";

        public const string StoppedText = "Se dejó de esperar a AutoCAD: si la orden llega a correr, no insertará nada.";

        public const string DrawingClosedText = "Se cerró el dibujo de la inserción: no se insertó nada.";

        /// <summary>Why the request cannot be inserted; null when it can.</summary>
        public static string RefusalOf(PickTowerInsertRequest request)
        {
            if (request?.Section == null || request.Schematic == null) return NothingToInsertText;
            if (!ReferenceEquals(request.Schematic.Section, request.Section)) return MismatchText;
            return PickTowerRules.IsValid(request.Section) ? null : ErrorsText;
        }

        /// <summary>
        /// The answer when the schematic was drawn: its block, that it is a loose schematic (no rack: not in the list and never reopened) and
        /// that one «U» undoes it.
        /// </summary>
        public static PickTowerInserted Inserted(long requestId, string blockName, string report, bool unitsWarned) =>
            new PickTowerInserted(requestId, true, false,
                "AutoCAD insertó la torre como el bloque «" + (blockName ?? string.Empty) + "». Es un esquema suelto, sin datos de rack: no sale en "
                + "la lista de la ventana ni se reabre. Un «U» lo deshace.",
                blockName, report, unitsWarned);

        /// <summary>The answer when the user cancelled the point: nothing was created.</summary>
        public static PickTowerInserted Cancelled(long requestId, string report, bool unitsWarned) =>
            new PickTowerInserted(requestId, false, false, CancelledText, null, report, unitsWarned);

        /// <summary>The answer when the drawing failed BEFORE the commit, or before anything was created: «El dibujo no cambió» is true.</summary>
        public static PickTowerInserted Failed(long requestId, string error, string report, bool unitsWarned) =>
            new PickTowerInserted(requestId, false, true,
                "No se pudo dibujar la torre: " + (string.IsNullOrWhiteSpace(error) ? "sin detalle." : error.Trim()) + " El dibujo no cambió.",
                null, report, unitsWarned);

        /// <summary>The schematic WAS committed and what failed came after it (the regen): the answer says it is in the drawing.</summary>
        public static PickTowerInserted DrawnButFailed(long requestId, string blockName, string error, string report, bool unitsWarned) =>
            new PickTowerInserted(requestId, true, true,
                "AutoCAD insertó la torre como el bloque «" + (blockName ?? string.Empty) + "», pero después falló: "
                + (string.IsNullOrWhiteSpace(error) ? "sin detalle" : error.Trim().TrimEnd('.')) + ". Revisa el dibujo: un «U» deshace la inserción.",
                blockName, report, unitsWarned);

        /// <summary>The answer when the command refused the request before asking anything (another drawing, nothing to insert).</summary>
        public static PickTowerInserted Refused(long requestId, string text) =>
            new PickTowerInserted(requestId, false, true, string.IsNullOrWhiteSpace(text) ? NothingToInsertText : text.Trim());

        /// <summary>The line of the command line after the insertion (without accents, as the lines of the Plugin).</summary>
        public static string ReportOf(PickTowerSchematic schematic, string blockName, bool placed, string error)
        {
            if (!string.IsNullOrWhiteSpace(error)) return "RackCad: no se pudo dibujar la torre. " + error.Trim();
            if (!placed) return "RackCad: insercion cancelada; no se dejo nada en el dibujo.";
            var total = schematic?.Count == null ? "0" : PickTowerNumbers.Count(schematic.Count.Total);
            return "RackCad: torre insertada como bloque '" + (blockName ?? string.Empty) + "' (esquema, sin datos de rack). " + total + " posiciones.";
        }
    }
}
