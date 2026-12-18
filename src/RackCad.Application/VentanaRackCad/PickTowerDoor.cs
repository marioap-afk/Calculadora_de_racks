using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 1): the page «Torre de picking» of the RackCad window asks AutoCAD to insert the views of the cross-section it shows
    /// (RACKTORREINSERTAR). The request carries the section and its sheet (Lote 2: the views chosen, laid out from left to right), whose
    /// schematics are the very objects the page built and previewed; all are immutable, so nothing the user does afterwards reaches what
    /// AutoCAD inserts.
    /// </summary>
    public sealed record PickTowerInsertRequest(long RequestId, SessionId Session, PickTowerSection Section, PickTowerSheet Sheet);

    /// <summary>
    /// I-79 (Lote 1): what AutoCAD answered to the request of that number. <see cref="Message"/> is what the page says; <see cref="Report"/>
    /// is the line the command line received; <see cref="UnitsWarned"/> is whether the advisory of the units (I-05) fired before the point.
    /// <see cref="BlockNames"/> (Lote 2) are the blocks drawn, one per view, in the order of the sheet. <see cref="RackName"/> (Lote 4) is the
    /// name the tower was saved with: the one of the page or the automatic «Torre N».
    /// </summary>
    public sealed record PickTowerInserted(long RequestId, bool Inserted, bool Failed, string Message, IReadOnlyList<string> BlockNames = null,
        string Report = null, bool UnitsWarned = false, string RackName = null);

    /// <summary>
    /// I-79 (Lote 1): the door of the page «Torre de picking», with the rules of the other doors of the window (the door of «Perfil
    /// estructural» is its model): ONE numbered request that waits BEFORE its command is handed over, only in the drawing that was active,
    /// «Dejar de esperar» (<see cref="IRackCadRackDoorPort.Abandon"/>) and <see cref="IRackCadRackDoorPort.RequestStarted"/> when the command
    /// takes it. The command asks the insertion point and draws each view of the sheet as a block (one transaction, one regen), so one «U» undoes
    /// them all; since Lote 4 (ADR-0073) every view carries the envelope of the tower, a rack of the drawing. Its answer comes with
    /// <see cref="PickTowerInserted"/>.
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

        /// <summary>Lote 2: the sheet carries no view.</summary>
        public const string NoViewsText = "Elige al menos una vista para insertar.";

        public const string ErrorsText = "El corte tiene errores: corrígelos en la página y vuelve a pulsar «Insertar en el dibujo…».";

        public const string MismatchText = "Las vistas no son las del corte de la página: no se insertó nada. Vuelve a pulsar «Insertar en el dibujo…».";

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

        /// <summary>
        /// The prompt of the insertion point (without accents, as the lines of the Plugin): the point is the origin of the FIRST view of the
        /// sheet, and the prompt says what that is in it (review of Lote 2). The lateral keeps the words of Lote 1.
        /// </summary>
        public static string PointPromptOf(PickTowerSheet sheet)
        {
            var first = sheet?.ViewsOrEmpty.FirstOrDefault()?.Schematic?.View ?? PickTowerViewKind.Lateral;
            var where = first switch
            {
                PickTowerViewKind.Plan => "esquina inferior izquierda de la planta",
                PickTowerViewKind.Table or PickTowerViewKind.Pieces => "esquina inferior izquierda de la tabla",
                _ => "esquina izquierda, al nivel de piso",
            };
            return "\nPunto de insercion de la torre (" + where + "): ";
        }

        /// <summary>Why the request cannot be inserted; null when it can.</summary>
        public static string RefusalOf(PickTowerInsertRequest request)
        {
            if (request?.Section == null || request.Sheet == null) return NothingToInsertText;
            if (!ReferenceEquals(request.Sheet.Section, request.Section)) return MismatchText;
            var views = request.Sheet.ViewsOrEmpty;
            if (views.Count == 0) return NoViewsText;
            foreach (var view in views)
                if (view?.Schematic == null || !ReferenceEquals(view.Schematic.Section, request.Section)) return MismatchText;
            return PickTowerRules.IsValid(request.Section) ? null : ErrorsText;
        }

        /// <summary>
        /// Lote 4 (decision D-29): what RACKEDITAR says on a tower (without accents, as the lines of the Plugin): this version does not reopen it
        /// yet, and how to change it.
        /// </summary>
        public static string NoEditText(string name) =>
            "la torre de picking" + (string.IsNullOrWhiteSpace(name) ? string.Empty : " '" + name.Trim() + "'")
            + " todavia no se reabre para editarla en esta version. Para cambiarla, describe el corte en la pagina 'Torre de picking' (RACKTORRE), "
            + "inserta la nueva y borra la anterior.";

        /// <summary>
        /// Lote 4 (review): «Llevar al almacén» and RACKLAYOUT replicate a rack by its planta, its footprint; a tower has none, and its
        /// planta of a level is not one. Said instead of «draw its planta first», which a tower cannot.
        /// </summary>
        public const string NoWarehouseText =
            "la torre de picking todavía no se acomoda en el almacén (RACKLAYOUT): no tiene una planta de rack, solo la de cada nivel.";

        /// <summary>Lote 4: what a saved tower is, after the blocks of an insertion.</summary>
        public const string SavedText =
            "Ya es un rack del dibujo: sale en la lista de la ventana y en el BOM, y RACKDUPLICAR la copia; esta versión todavía no la reabre para "
            + "editarla.";

        /// <summary>
        /// The answer when the views were drawn: the name the tower was saved with (Lote 4), its blocks, that it is a rack of the drawing
        /// (<see cref="SavedText"/>) and that one «U» undoes them.
        /// </summary>
        public static PickTowerInserted Inserted(long requestId, IReadOnlyList<string> blockNames, string report, bool unitsWarned, string rackName = null)
        {
            var names = NamesOf(blockNames);
            var tower = string.IsNullOrWhiteSpace(rackName) ? "la torre" : "la torre «" + rackName.Trim() + "»";
            var message = names.Count == 1
                ? "AutoCAD insertó " + tower + " como el bloque «" + names[0] + "». " + SavedText + " Un «U» lo deshace."
                : "AutoCAD insertó " + tower + " en " + names.Count + " bloques: " + Quoted(names) + ". " + SavedText + " Un «U» los deshace todos.";
            return new PickTowerInserted(requestId, true, false, message, names, report, unitsWarned, string.IsNullOrWhiteSpace(rackName) ? null : rackName.Trim());
        }

        /// <summary>The answer when the user cancelled the point: nothing was created.</summary>
        public static PickTowerInserted Cancelled(long requestId, string report, bool unitsWarned) =>
            new PickTowerInserted(requestId, false, false, CancelledText, null, report, unitsWarned);

        /// <summary>
        /// The answer when the drawing failed BEFORE the commit, or before anything was created: «El dibujo no cambió» is true, unless the
        /// library had already copied blocks of pieces into the drawing (Lote 3, <paramref name="libraryBlocks"/>): then the answer says they
        /// are there, unused, and that a «U» takes them out.
        /// </summary>
        public static PickTowerInserted Failed(long requestId, string error, string report, bool unitsWarned, int libraryBlocks = 0) =>
            new PickTowerInserted(requestId, false, true,
                "No se pudo dibujar la torre: " + (string.IsNullOrWhiteSpace(error) ? "sin detalle." : error.Trim())
                + (libraryBlocks > 0
                    ? " No se insertó ninguna vista; solo quedaron en el dibujo " + (libraryBlocks == 1
                        ? "1 bloque de pieza copiado de la biblioteca, sin usar."
                        : libraryBlocks + " bloques de piezas copiados de la biblioteca, sin usar.") + " Un «U» los quita."
                    : " El dibujo no cambió."),
                null, report, unitsWarned);

        /// <summary>The views WERE committed and what failed came after them (the regen): the answer says they are in the drawing.</summary>
        public static PickTowerInserted DrawnButFailed(long requestId, IReadOnlyList<string> blockNames, string error, string report, bool unitsWarned)
        {
            var names = NamesOf(blockNames);
            var drawn = names.Count == 1 ? "como el bloque «" + names[0] + "»" : "en " + names.Count + " bloques: " + Quoted(names);
            return new PickTowerInserted(requestId, true, true,
                "AutoCAD insertó la torre " + drawn + ", pero después falló: " + (string.IsNullOrWhiteSpace(error) ? "sin detalle" : error.Trim().TrimEnd('.'))
                + ". Revisa el dibujo: un «U» deshace la inserción.",
                names, report, unitsWarned);
        }

        /// <summary>The answer when the command refused the request before asking anything (another drawing, nothing to insert).</summary>
        public static PickTowerInserted Refused(long requestId, string text) =>
            new PickTowerInserted(requestId, false, true, string.IsNullOrWhiteSpace(text) ? NothingToInsertText : text.Trim());

        /// <summary>
        /// The line of the command line after the insertion (without accents, as the lines of the Plugin), with the name the tower was saved with
        /// (Lote 4). A failure AFTER the blocks reached the drawing (placed and an error) says they are there, as the page does.
        /// </summary>
        public static string ReportOf(PickTowerSheet sheet, IReadOnlyList<string> blockNames, bool placed, string error, string rackName = null)
        {
            var failed = !string.IsNullOrWhiteSpace(error);
            if (failed && !placed) return "RackCad: no se pudo dibujar la torre. " + error.Trim();
            if (!placed) return "RackCad: insercion cancelada; no se dejo nada en el dibujo.";
            var names = NamesOf(blockNames);
            var where = names.Count == 1 ? "como bloque '" + names[0] + "'" : "en " + names.Count + " bloques (" + Listed(names, "'", "'", "mas") + ")";
            if (failed)
                return "RackCad: torre insertada " + where + ", pero despues fallo: " + error.Trim().TrimEnd('.') + ". Revisa el dibujo: un 'U' deshace la insercion.";
            var total = sheet?.Count == null ? "0" : PickTowerNumbers.Count(sheet.Count.Total);
            var tower = string.IsNullOrWhiteSpace(rackName) ? "torre" : "torre '" + rackName.Trim() + "'";
            return "RackCad: " + tower + " insertada " + where + ". " + total + " posiciones.";
        }

        /// <summary>How many names an answer lists in full; with more, the first ones and «y N más» (the page has the whole list in BlockNames).</summary>
        public const int NamesListed = 4;

        private static IReadOnlyList<string> NamesOf(IReadOnlyList<string> blockNames)
        {
            var names = (blockNames ?? Array.Empty<string>()).Select(n => n ?? string.Empty).ToArray();
            return names.Length == 0 ? new[] { string.Empty } : names;
        }

        private static string Quoted(IReadOnlyList<string> names) => Listed(names, "«", "»", "más");

        // Up to NamesListed names in full; with more, the first NamesListed - 1 and «y N más».
        private static string Listed(IReadOnlyList<string> names, string open, string close, string more)
        {
            if (names.Count <= NamesListed) return string.Join(", ", names.Select(n => open + n + close));
            var shown = NamesListed - 1;
            return string.Join(", ", names.Take(shown).Select(n => open + n + close)) + " y " + (names.Count - shown) + " " + more;
        }
    }
}
