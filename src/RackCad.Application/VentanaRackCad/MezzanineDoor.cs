using System;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Shared.Access;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-78 (Lote 2): the page «Mezzanine» of the RackCad window asks AutoCAD to insert the plan of the floor it shows (RACKMEZZANINEINSERTAR).
    /// The request carries the drawing the page built and previewed (floor, layout, list of pieces and plan); it is immutable, so nothing the
    /// user does afterwards reaches what AutoCAD inserts.
    /// </summary>
    /// <remarks>
    /// I-78 Lote 3 (ADR-0074): the same request also opens a mezzanine of the drawing in the page (<see cref="MezzanineDoorAction.Open"/>: no
    /// drawing, AutoCAD asks to pick it) or redraws the block the page is tied to (<see cref="MezzanineDoorAction.Update"/>: the drawing and
    /// <see cref="TargetBlock"/>, the name of that block, and <see cref="TargetDesign"/>, the id of the design it must keep: a block of that
    /// name that keeps another design is never touched). Each action has its command; a command only takes a request of its own action.
    /// </remarks>
    public sealed record MezzanineInsertRequest(long RequestId, SessionId Session, MezzanineDrawing Drawing,
        MezzanineDoorAction Action = MezzanineDoorAction.Insert, string TargetBlock = null, Guid TargetDesign = default);

    /// <summary>I-78 Lote 3: what a request of the page «Mezzanine» asks AutoCAD.</summary>
    public enum MezzanineDoorAction
    {
        /// <summary>«Insertar en el dibujo…»: a new block at a point (RACKMEZZANINEINSERTAR).</summary>
        Insert = 0,

        /// <summary>«Traer del dibujo…»: pick a mezzanine of the drawing and bring its design to the page (RACKMEZZANINEABRIR).</summary>
        Open = 1,

        /// <summary>«Actualizar en el dibujo»: redraw, in place, the block the page is tied to (RACKMEZZANINEACTUALIZAR).</summary>
        Update = 2,
    }

    /// <summary>
    /// I-78 (Lote 2): what AutoCAD answered to the request of that number. <see cref="Message"/> is what the page says; <see cref="Report"/>
    /// is the line the command line received; <see cref="UnitsWarned"/> is whether the advisory of the units (I-05) fired before the point.
    /// </summary>
    /// <remarks>
    /// I-78 Lote 3: <see cref="Action"/> is the action of the request; <see cref="Floor"/> is the design an <see cref="MezzanineDoorAction.Open"/>
    /// brought, and <see cref="BlockName"/> the block the page is now tied to (the one inserted, opened or updated), with <see cref="Design"/>,
    /// the id of the design it keeps (empty when nothing was kept: the page then ties to nothing).
    /// </remarks>
    public sealed record MezzanineInserted(long RequestId, bool Inserted, bool Failed, string Message, string BlockName = null, string Report = null,
        bool UnitsWarned = false, MezzanineDoorAction Action = MezzanineDoorAction.Insert, MezzanineFloor Floor = null, Guid Design = default);

    /// <summary>
    /// I-78 (Lote 2): the door of the page «Mezzanine», with the rules of the other doors of the window (the doors of «Perfil estructural» and
    /// of «Torre de picking» are its model): ONE numbered request that waits BEFORE its command is handed over, only in the drawing that was
    /// active, «Dejar de esperar» (<see cref="IRackCadRackDoorPort.Abandon"/>) and <see cref="IRackCadRackDoorPort.RequestStarted"/> when the
    /// command takes it. The command asks the insertion point and draws the plan as a block (one transaction, one regen), so one «U» undoes
    /// it; since Lote 4 (ADR-0075) the block is a mezzanine of the drawing, a rack with its name. Its answer comes with
    /// <see cref="MezzanineInserted"/>.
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

        /// <summary>I-78 Lote 3: the command that asks to pick a mezzanine of the drawing and brings its design to the page.</summary>
        public const string BringCommand = "RACKMEZZANINEABRIR";

        /// <summary>I-78 Lote 3: the command that redraws, in place, the block the page is tied to (one «U»).</summary>
        public const string UpdateCommand = "RACKMEZZANINEACTUALIZAR";

        /// <summary>The block keeps the design under this key of its definition (ADR-0074); a block without it is never touched.</summary>
        public const string PayloadKey = "RACKCAD_MEZZANINE";

        /// <summary>The command of each action.</summary>
        public static string CommandOf(MezzanineDoorAction action) => action switch
        {
            MezzanineDoorAction.Open => BringCommand,
            MezzanineDoorAction.Update => UpdateCommand,
            _ => InsertCommand,
        };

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

        /// <summary>
        /// Why the request cannot go; null when it can. An «Open» needs nothing; an «Update» needs its block, the id of its design and a
        /// drawing without errors.
        /// </summary>
        public static string RefusalOf(MezzanineInsertRequest request)
        {
            if (request?.Action == MezzanineDoorAction.Open) return null;
            var update = request?.Action == MezzanineDoorAction.Update;
            if (update && (string.IsNullOrWhiteSpace(request.TargetBlock) || request.TargetDesign == Guid.Empty)) return NoTargetText;
            var drawing = request?.Drawing;
            if (drawing?.Floor == null || drawing.Layout == null || drawing.Plan == null) return update ? NothingToUpdateText : NothingToInsertText;
            if (!ReferenceEquals(drawing.Layout.Floor, drawing.Floor)) return update ? UpdateMismatchText : MismatchText;
            return MezzanineRules.IsValid(drawing.Floor) ? null : update ? UpdateErrorsText : ErrorsText;
        }

        /// <summary>Lote 4: «Llevar al almacén» and RACKLAYOUT on a mezzanine: it is a floor above the racks, not a rack of the warehouse.</summary>
        public const string NoWarehouseText =
            "el mezzanine no se acomoda en el almacén (RACKLAYOUT): es un piso sobre los racks, no un rack con su planta.";

        /// <summary>Lote 4 (ADR-0075): what a saved mezzanine is, after the block of an insertion.</summary>
        public const string SavedText = "Ya es un rack del dibujo: sale en la lista de la ventana y en el BOM, y RACKDUPLICAR lo copia.";

        /// <summary>
        /// Lote 4: what RACKEDITAR says on a mezzanine (without accents, as the lines of the Plugin): it is changed in its page, which brings
        /// it and updates it in place.
        /// </summary>
        public static string NoEditText(string name) =>
            "el mezzanine" + (string.IsNullOrWhiteSpace(name) ? string.Empty : " '" + name.Trim() + "'")
            + " se cambia en la pagina 'Mezzanine' (RACKMEZZANINE): pulsa 'Traer del dibujo...', eligelo, cambialo y pulsa 'Actualizar en el dibujo'.";

        /// <summary>
        /// The answer when the plan was drawn: the name the mezzanine was saved with (Lote 4), its block, that it is a rack of the drawing
        /// (<see cref="SavedText"/>), that the page is tied to it, which blocks are still provisional, and that one «U» undoes it.
        /// </summary>
        public static MezzanineInserted Inserted(long requestId, string blockName, string report, bool unitsWarned, int provisionalBlocks = 0,
            Guid design = default, string rackName = null) =>
            new MezzanineInserted(requestId, true, false,
                "AutoCAD insertó el mezzanine" + (string.IsNullOrWhiteSpace(rackName) ? string.Empty : " «" + rackName.Trim() + "»")
                + " como el bloque «" + (blockName ?? string.Empty) + "». " + SavedText
                + " La página queda ligada a él: «Actualizar en el dibujo» lo redibuja en su lugar."
                + (provisionalBlocks > 0
                    ? " " + provisionalBlocks + (provisionalBlocks == 1 ? " bloque se dibujó" : " bloques se dibujaron")
                      + " con geometría provisional porque el dibujo no los tenía."
                    : string.Empty)
                + " Un «U» lo deshace.",
                blockName, report, unitsWarned, Design: design);

        /// <summary>The answer when the user cancelled the point: nothing was created.</summary>
        public static MezzanineInserted Cancelled(long requestId, string report, bool unitsWarned) =>
            new MezzanineInserted(requestId, false, false, CancelledText, null, report, unitsWarned);

        /// <summary>The answer when the drawing failed BEFORE the commit, or before anything was created: «El dibujo no cambió» is true.</summary>
        public static MezzanineInserted Failed(long requestId, string error, string report, bool unitsWarned) =>
            new MezzanineInserted(requestId, false, true,
                "No se pudo dibujar el mezzanine: " + (string.IsNullOrWhiteSpace(error) ? "sin detalle." : error.Trim()) + " El dibujo no cambió.",
                null, report, unitsWarned);

        /// <summary>The plan WAS committed and what failed came after it (the regen): the answer says it is in the drawing.</summary>
        public static MezzanineInserted DrawnButFailed(long requestId, string blockName, string error, string report, bool unitsWarned,
            Guid design = default) =>
            new MezzanineInserted(requestId, true, true,
                "AutoCAD insertó el mezzanine como el bloque «" + (blockName ?? string.Empty) + "», pero después falló: "
                + (string.IsNullOrWhiteSpace(error) ? "sin detalle" : error.Trim().TrimEnd('.')) + ". Revisa el dibujo: un «U» deshace la inserción.",
                blockName, report, unitsWarned, Design: design);

        /// <summary>The answer when the command refused the request before asking anything (another drawing, nothing to insert).</summary>
        public static MezzanineInserted Refused(long requestId, string text) =>
            new MezzanineInserted(requestId, false, true, string.IsNullOrWhiteSpace(text) ? NothingToInsertText : text.Trim());

        // ------------------------------------------------------------------ I-78 Lote 3: «Traer del dibujo…» y «Actualizar en el dibujo»

        public const string NoOpenRequestText = "RACKMEZZANINEABRIR la usa la ventana RackCad: no hay ninguna peticion de traer un mezzanine.";

        public const string NoUpdateRequestText = "RACKMEZZANINEACTUALIZAR la usa la ventana RackCad: no hay ningun mezzanine pendiente de actualizar.";

        public const string NoTargetText = "La página no está ligada a un mezzanine del dibujo: usa «Traer del dibujo…» o «Insertar en el dibujo…».";

        public const string OpenWaitingText = "Esperando a que AutoCAD tome la petición de traer un mezzanine.";

        public const string OpenTakenText =
            "AutoCAD pide que elijas el mezzanine en el dibujo, en la línea de órdenes: elígelo o cancela con Esc. La ventana recibirá su respuesta.";

        public const string UpdateWaitingText = "Esperando a que AutoCAD tome la actualización del mezzanine.";

        public const string UpdateTakenText = "AutoCAD actualiza el mezzanine en el dibujo.";

        public const string OpenCancelledText = "No se trajo nada: se canceló la elección. La página no cambió.";

        public const string NotAMezzanineText =
            "Eso no es un mezzanine de RackCad (un bloque insertado desde esta página): la página no cambió. Elige otro.";

        public const string NothingToUpdateText = "No hay un mezzanine con qué actualizar: describe el piso en la página.";

        public const string UpdateErrorsText = "El piso tiene errores: corrígelos en la página y vuelve a pulsar «Actualizar en el dibujo».";

        public const string UpdateMismatchText =
            "La planta no es la del piso de la página: no se actualizó nada. Vuelve a pulsar «Actualizar en el dibujo».";

        /// <summary>The command ran in another drawing than the window's: what the page says, for each action.</summary>
        public static string OtherDrawingTextOf(MezzanineDoorAction action) => action switch
        {
            MezzanineDoorAction.Open =>
                "La orden corrió en otro dibujo que el de la ventana: no se trajo nada. Vuelve a ese dibujo y pulsa «Traer del dibujo…» otra vez.",
            MezzanineDoorAction.Update =>
                "La orden corrió en otro dibujo que el de la ventana: no se actualizó nada. Vuelve a ese dibujo y pulsa «Actualizar en el dibujo» otra vez.",
            _ => OtherDrawingText,
        };

        /// <summary>«Dejar de esperar» of a request of that action.</summary>
        public static string StoppedTextOf(MezzanineDoorAction action) => action switch
        {
            MezzanineDoorAction.Open => "Se dejó de esperar a AutoCAD: si la orden llega a correr, no traerá nada a la página.",
            MezzanineDoorAction.Update => "Se dejó de esperar a AutoCAD: si la orden llega a correr, no actualizará nada.",
            _ => StoppedText,
        };

        /// <summary>The drawing of a request of that action was closed while it waited.</summary>
        public static string DrawingClosedTextOf(MezzanineDoorAction action) => action switch
        {
            MezzanineDoorAction.Open => "Se cerró el dibujo: no se trajo nada.",
            MezzanineDoorAction.Update => "Se cerró el dibujo del mezzanine: no se actualizó nada.",
            _ => DrawingClosedText,
        };

        /// <summary>The waiting text of the window for a request of that action, before and after its command takes it.</summary>
        public static string WaitingTextOf(MezzanineDoorAction action, bool taken) => action switch
        {
            MezzanineDoorAction.Open => taken ? OpenTakenText : OpenWaitingText,
            MezzanineDoorAction.Update => taken ? UpdateTakenText : UpdateWaitingText,
            _ => taken ? TakenText : WaitingText,
        };

        /// <summary>The answer when the design of the block picked came to the page: the page shows it and is tied to that block.</summary>
        public static MezzanineInserted Opened(long requestId, string blockName, MezzanineFloor floor, Guid design) =>
            new MezzanineInserted(requestId, false, false,
                "Se trajo el mezzanine «" + (blockName ?? string.Empty) + "» del dibujo. Cámbialo aquí y pulsa «Actualizar en el dibujo» para "
                + "redibujarlo en su lugar; el dibujo no cambió.",
                blockName, null, false, MezzanineDoorAction.Open, floor, design);

        /// <summary>The answer when nothing came: the pick was cancelled, or what was picked keeps no design this version reads.</summary>
        public static MezzanineInserted NotOpened(long requestId, string text, bool failed) =>
            new MezzanineInserted(requestId, false, failed, string.IsNullOrWhiteSpace(text) ? OpenCancelledText : text.Trim(), null, null, false,
                MezzanineDoorAction.Open);

        /// <summary>
        /// The answer when the block was redrawn in place: every copy of it changed, and one «U» undoes it. Lote 4: a block of the Lote 3
        /// (<paramref name="becameRack"/>) is a rack of the drawing from this update on.
        /// </summary>
        public static MezzanineInserted Updated(long requestId, string blockName, int references, string report, bool unitsWarned, int provisionalBlocks = 0,
            Guid design = default, bool becameRack = false) =>
            new MezzanineInserted(requestId, true, false,
                "AutoCAD actualizó el mezzanine «" + (blockName ?? string.Empty) + "»"
                + (references == 1 ? " (1 inserción)" : " (" + references + " inserciones)") + " en su lugar."
                + (becameRack ? " Desde ahora es un rack del dibujo: sale en la lista de la ventana y en el BOM." : string.Empty)
                + (provisionalBlocks > 0
                    ? " " + provisionalBlocks + (provisionalBlocks == 1 ? " bloque se dibujó" : " bloques se dibujaron")
                      + " con geometría provisional porque el dibujo no los tenía."
                    : string.Empty)
                + " Un «U» lo deshace.",
                blockName, report, unitsWarned, MezzanineDoorAction.Update, Design: design);

        /// <summary>The answer when the block was not updated: it is gone, it is not a mezzanine, or the redraw failed before the commit.</summary>
        public static MezzanineInserted NotUpdated(long requestId, string error, string report, bool unitsWarned) =>
            new MezzanineInserted(requestId, false, true,
                "No se actualizó el mezzanine: " + (string.IsNullOrWhiteSpace(error) ? "sin detalle." : error.Trim()) + " El dibujo no cambió.",
                null, report, unitsWarned, MezzanineDoorAction.Update);

        /// <summary>The block WAS redrawn and committed, and what failed came after it (the regen): the answer says it changed.</summary>
        public static MezzanineInserted UpdatedButFailed(long requestId, string blockName, string error, string report, bool unitsWarned,
            Guid design = default) =>
            new MezzanineInserted(requestId, true, true,
                "AutoCAD actualizó el mezzanine «" + (blockName ?? string.Empty) + "», pero después falló: "
                + (string.IsNullOrWhiteSpace(error) ? "sin detalle" : error.Trim().TrimEnd('.')) + ". Revisa el dibujo: un «U» deshace la actualización.",
                blockName, report, unitsWarned, MezzanineDoorAction.Update, Design: design);

        /// <summary>The block of the page is no longer in the drawing (erased, purged, renamed).</summary>
        public static string TargetGoneText(string blockName) =>
            "el bloque «" + (blockName ?? string.Empty) + "» ya no está en el dibujo; usa «Insertar en el dibujo…» para dibujarlo otra vez.";

        /// <summary>The block of the page exists but keeps no design: it is never touched.</summary>
        public static string TargetNotMezzanineText(string blockName) =>
            "el bloque «" + (blockName ?? string.Empty) + "» no es un mezzanine de RackCad, así que no se tocó.";

        /// <summary>The block of the page keeps a design this version cannot read (another version of RackCad): it is never touched.</summary>
        public static string TargetUnreadableText(string blockName) =>
            "el bloque «" + (blockName ?? string.Empty) + "» guarda un mezzanine que esta versión de RackCad no sabe leer, así que no se tocó.";

        /// <summary>
        /// A block of that name keeps ANOTHER design (another floor that took the name, a block pasted from another drawing): never touched.
        /// </summary>
        public static string TargetIsAnotherText(string blockName) =>
            "el bloque «" + (blockName ?? string.Empty) + "» guarda otro mezzanine, no el de la página, así que no se tocó; usa «Traer del dibujo…» "
            + "para ligar la página a él.";

        /// <summary>The line of the command line after the update (without accents).</summary>
        public static string UpdateReportOf(MezzanineDrawing drawing, string blockName, int references, string error)
        {
            if (!string.IsNullOrWhiteSpace(error)) return "RackCad: no se pudo actualizar el mezzanine. " + error.Trim();
            var floor = drawing?.Floor;
            var size = floor == null ? string.Empty
                : " " + AccessNumbers.Inches(floor.Length) + " x " + AccessNumbers.Inches(floor.Width) + " a " + AccessNumbers.Inches(floor.Elevation) + ".";
            return "RackCad: mezzanine '" + (blockName ?? string.Empty) + "' actualizado en su lugar (" + references + " insercion(es))." + size;
        }

        /// <summary>
        /// The line of the command line after the insertion (without accents, as the lines of the Plugin), with the name the mezzanine was
        /// saved with (Lote 4).
        /// </summary>
        public static string ReportOf(MezzanineDrawing drawing, string blockName, bool placed, string error, string rackName = null)
        {
            if (!string.IsNullOrWhiteSpace(error)) return "RackCad: no se pudo dibujar el mezzanine. " + error.Trim();
            if (!placed) return "RackCad: insercion cancelada; no se dejo nada en el dibujo.";
            var floor = drawing?.Floor;
            var size = floor == null ? string.Empty
                : " " + AccessNumbers.Inches(floor.Length) + " x " + AccessNumbers.Inches(floor.Width) + " a " + AccessNumbers.Inches(floor.Elevation) + ".";
            return "RackCad: mezzanine" + (string.IsNullOrWhiteSpace(rackName) ? string.Empty : " '" + rackName.Trim() + "'")
                   + " insertado como bloque '" + (blockName ?? string.Empty) + "'." + size;
        }
    }
}
