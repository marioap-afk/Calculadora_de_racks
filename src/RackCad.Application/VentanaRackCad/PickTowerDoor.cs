using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.BomItems;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 1): the page «Torre de picking» of the RackCad window asks AutoCAD to insert the tower it shows (RACKTORREINSERTAR). The
    /// request carries the tower and the groups of views chosen (Lote 7: the command builds the views with the same engine the page previews
    /// with); it is immutable, so nothing the user does afterwards reaches what AutoCAD inserts.
    /// </summary>
    public sealed record PickTowerInsertRequest(long RequestId, SessionId Session, PickTowerRack Rack, PickTowerViewSet Views)
    {
        /// <summary>
        /// Lote 8 (D-72): «Insertar vista…» of a tower of the drawing, as in every other editor: the tower of the page is written in its views and
        /// the ones chosen are added to it. Null: a new tower.
        /// </summary>
        public string RackId { get; init; }

        /// <summary>Lote 8: of the views chosen, only the ones the tower does not have in the drawing.</summary>
        public bool OnlyMissing { get; init; }

        /// <summary>Lote 9 (I-77): the calculated items of its BOM, which every view carries with the tower; null leaves them as they are.</summary>
        public RackBomItemsWrite BomItems { get; init; }

        /// <summary>Lote 9 (I-64 A-14): the properties of a new tower, written after its insertion; «Insertar vista…» writes none, as in the other editors.</summary>
        public RackPropertiesWrite Properties { get; init; }

        public bool IsOfATowerOfTheDrawing => !string.IsNullOrWhiteSpace(RackId);
    }

    /// <summary>
    /// I-79 (Lote 1): what AutoCAD answered to the request of that number. <see cref="Message"/> is what the page says; <see cref="Report"/>
    /// is the line the command line received; <see cref="UnitsWarned"/> is whether the advisory of the units (I-05) fired before the point.
    /// <see cref="BlockNames"/> (Lote 2) are the blocks drawn, one per view, in the order they were laid out. <see cref="RackName"/> (Lote 4) is the
    /// name the tower was saved with: the one of the page or the automatic «Torre N».
    /// </summary>
    public sealed record PickTowerInserted(long RequestId, bool Inserted, bool Failed, string Message, IReadOnlyList<string> BlockNames = null,
        string Report = null, bool UnitsWarned = false, string RackName = null)
    {
        /// <summary>Lote 8 (I-74): nothing was inserted because the variables of the tower give now other values; «Volver a abrir» takes them.</summary>
        public bool StaleDraft { get; init; }

        /// <summary>Lote 8: the identity of the tower in the drawing once its views are there; the page stays with it, and «Actualizar» writes it.</summary>
        public string RackId { get; init; }

        /// <summary>Lote 9: what a write of its properties left (<see cref="RackPropertiesRules"/>): what the drawing holds now, and why they could not be written.</summary>
        public RackPropertiesRead Properties { get; init; }

        public string PropertiesError { get; init; }

        /// <summary>The same answer for the rules of the properties, which are of every system.</summary>
        public RackDesignWritten AsWritten() => new RackDesignWritten(RequestId, RackId, Inserted, Message, RackName, PropertiesError, Properties);

        public PickTowerInserted With(RackDesignWritten written) =>
            this with { Message = written.Message, Properties = written.Properties, PropertiesError = written.PropertiesError };
    }

    /// <summary>
    /// I-79 (Lote 1): the door of the page «Torre de picking», with the rules of the other doors of the window (the door of «Perfil
    /// estructural» is its model): ONE numbered request that waits BEFORE its command is handed over, only in the drawing that was active,
    /// «Dejar de esperar» (<see cref="IRackCadRackDoorPort.Abandon"/>) and <see cref="IRackCadRackDoorPort.RequestStarted"/> when the command
    /// takes it. The command asks the insertion point and draws each view as a block (one transaction, one regen), so one «U» undoes
    /// them all; since Lote 4 (ADR-0073) every view carries the envelope of the tower, a rack of the drawing. Its answer comes with
    /// <see cref="PickTowerInserted"/>.
    /// </summary>
    public interface IRackCadPickTowerDoorPort : IRackCadRackDoorPort
    {
        RackCadClassicResult RequestPickTowerInsert(PickTowerInsertRequest request);

        event Action<PickTowerInserted> PickTowerInserted;

        /// <summary>Lote 5 (D-37): «Editar aquí» of a tower, RACKTORREABRIR; its answer comes with <see cref="PickTowerRead"/>.</summary>
        RackCadClassicResult RequestPickTowerDesign(RackDoorRequest request);

        /// <summary>Lote 5 (D-38): «Actualizar», RACKTORREAPLICAR; its answer comes with <see cref="PickTowerUpdated"/>.</summary>
        RackCadClassicResult RequestPickTowerUpdate(PickTowerUpdateRequest request);

        event Action<PickTowerDesignRead> PickTowerRead;

        event Action<PickTowerUpdated> PickTowerUpdated;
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

        public const string NothingToInsertText = "No hay una torre que insertar: descríbela en la página.";

        /// <summary>Lote 2: no group of views was chosen.</summary>
        public const string NoViewsText = "Elige al menos una vista para insertar.";

        public const string ErrorsText = "La torre tiene errores: corrígelos en la página y vuelve a pulsar «Insertar en el dibujo…».";

        /// <summary>Lote 8: «Insertar vista…» with «Solo las que faltan», and none is missing.</summary>
        public const string NothingMissingText =
            "La torre ya tiene en el dibujo las vistas que elegiste. Para repetir una, quita «Solo las que faltan en el dibujo».";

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
        /// The prompt of the insertion point (without accents, as the lines of the Plugin): the point is the origin of the FIRST view, and the
        /// prompt says what that is in it (review of Lote 2).
        /// </summary>
        public static string PointPromptOf(PickTowerInsertRequest request) =>
            PointPromptOf(PickTowerViews.KeysOf(request?.Rack, request?.Views ?? PickTowerViewSet.All));

        /// <summary>The same for the views that will be drawn.</summary>
        public static string PointPromptOf(IReadOnlyList<PickTowerViewKey> keys)
        {
            var where = (keys == null || keys.Count == 0 ? PickTowerViewKind.Section : keys[0].Kind) switch
            {
                PickTowerViewKind.LevelPlan => "esquina inferior izquierda de la planta",
                PickTowerViewKind.Positions or PickTowerViewKind.Structure => "esquina inferior izquierda de la tabla",
                _ => "esquina izquierda, al nivel de piso",
            };
            return "\nPunto de insercion de la torre (" + where + "): ";
        }

        /// <summary>
        /// Lote 8: the views the request draws, in their order: the ones chosen or, for a tower of the drawing that asks only for the ones missing,
        /// those that are not among <paramref name="shown"/>. A cut is there when the one of any front of its group is.
        /// </summary>
        public static IReadOnlyList<PickTowerViewKey> KeysOf(PickTowerInsertRequest request, IReadOnlyCollection<PickTowerViewKey> shown = null)
        {
            var keys = PickTowerViews.KeysOf(request?.Rack, request?.Views ?? PickTowerViewSet.All);
            if (request?.OnlyMissing != true || shown == null || shown.Count == 0) return keys;
            var cuts = shown.Where(key => key.Kind == PickTowerViewKind.Section).Select(key => key.Number).ToHashSet();
            var drawn = PickTowerViews.CutsOf(request.Rack).Where(fronts => fronts.Any(cuts.Contains)).Select(fronts => fronts[0]).ToHashSet();
            return keys.Where(key => key.Kind == PickTowerViewKind.Section ? !drawn.Contains(key.Number) : !shown.Contains(key)).ToList();
        }

        /// <summary>Why the request cannot be inserted; null when it can.</summary>
        public static string RefusalOf(PickTowerInsertRequest request)
        {
            if (request?.Rack == null) return NothingToInsertText;
            if (!PickTowerRules.IsValid(request.Rack)) return ErrorsText;
            return PickTowerViews.KeysOf(request.Rack, request.Views).Count == 0 ? NoViewsText : null;
        }

        /// <summary>
        /// Lote 4 (review): «Llevar al almacén» and RACKLAYOUT replicate a rack by its planta, its footprint; a tower has none, and its
        /// planta of a level is not one. Said instead of «draw its planta first», which a tower cannot.
        /// </summary>
        public const string NoWarehouseText =
            "la torre de picking todavía no se acomoda en el almacén (RACKLAYOUT): no tiene una planta de rack, solo la de cada nivel.";

        /// <summary>Lote 4: what a saved tower is, after the blocks of an insertion.</summary>
        public const string SavedText =
            "Ya es un rack del dibujo: sale en la lista de la ventana y en el BOM, y sigue abierta aquí: lo que cambies se escribe con «Actualizar».";

        /// <summary>
        /// The answer when the views were drawn: the name the tower was saved with (Lote 4), its blocks, that it is a rack of the drawing
        /// (<see cref="SavedText"/>), that one «U» undoes them and (Lote 7) the blocks the library lacks.
        /// </summary>
        public static PickTowerInserted Inserted(long requestId, IReadOnlyList<string> blockNames, string report, bool unitsWarned, string rackName = null,
            string missing = null)
        {
            var names = NamesOf(blockNames);
            var tower = string.IsNullOrWhiteSpace(rackName) ? "la torre" : "la torre «" + rackName.Trim() + "»";
            var message = names.Count == 1
                ? "AutoCAD insertó " + tower + " como el bloque «" + names[0] + "». " + SavedText + " Un «U» lo deshace."
                : "AutoCAD insertó " + tower + " en " + names.Count + " bloques: " + Quoted(names) + ". " + SavedText + " Un «U» los deshace todos.";
            if (!string.IsNullOrWhiteSpace(missing)) message += " " + missing.Trim();
            return new PickTowerInserted(requestId, true, false, message, names, report, unitsWarned, string.IsNullOrWhiteSpace(rackName) ? null : rackName.Trim());
        }

        /// <summary>Lote 8 (D-72): the answer of «Insertar vista…»: the views added to the tower, and the ones it had, written with the same tower.</summary>
        public static PickTowerInserted Added(long requestId, IReadOnlyList<string> blockNames, string report, bool unitsWarned, string rackName, string missing = null, int erased = 0)
        {
            var names = NamesOf(blockNames);
            var tower = string.IsNullOrWhiteSpace(rackName) ? "la torre" : "la torre «" + rackName.Trim() + "»";
            var message = "AutoCAD agregó " + (names.Count == 1 ? "una vista" : names.Count + " vistas") + " a " + tower + ": " + Quoted(names)
                          + ". Las que ya tenía quedaron como esta página" + (erased > 0 ? (erased == 1 ? ", y se borró " : ", y se borraron ") + PickTowerEditRules.ErasedText(erased) : string.Empty)
                          + ". Un «U» lo deshace."
                          + (string.IsNullOrWhiteSpace(missing) ? string.Empty : " " + missing.Trim());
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
        public static string ReportOf(PickTowerRack rack, IReadOnlyList<string> blockNames, bool placed, string error, string rackName = null)
        {
            var failed = !string.IsNullOrWhiteSpace(error);
            if (failed && !placed) return "RackCad: no se pudo dibujar la torre. " + error.Trim();
            if (!placed) return "RackCad: insercion cancelada; no se dejo nada en el dibujo.";
            var names = NamesOf(blockNames);
            var where = names.Count == 1 ? "como bloque '" + names[0] + "'" : "en " + names.Count + " bloques (" + Listed(names, "'", "'", "mas") + ")";
            if (failed)
                return "RackCad: torre insertada " + where + ", pero despues fallo: " + error.Trim().TrimEnd('.') + ". Revisa el dibujo: un 'U' deshace la insercion.";
            var total = PickTowerNumbers.Count(PickTowerPositions.TotalOf(rack));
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
