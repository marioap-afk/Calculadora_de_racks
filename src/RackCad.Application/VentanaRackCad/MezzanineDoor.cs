using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-78 (Lote 5): the page «Mezzanine» asks AutoCAD to write the mezzanine it shows, which is immutable: nothing the user does afterwards reaches what is
    /// written. With no <see cref="RackId"/> it is a new one, inserted with the views of <see cref="Insert"/>; with it, every view of that mezzanine is
    /// redrawn in its place and the ones of <see cref="Insert"/>, if any, are added to it, all at once.
    /// </summary>
    public sealed record MezzanineWriteRequest(long RequestId, SessionId Session, MezzanineRack Rack, string RackId, IReadOnlyList<MezzanineViewKey> Insert)
    {
        public bool IsNew => string.IsNullOrWhiteSpace(RackId);

        public bool Inserts => Insert != null && Insert.Count > 0;

        /// <summary>
        /// I-90 (V10): «Solo las que faltan». The views of <see cref="Insert"/> the mezzanine of the drawing already has, as its envelopes say when the
        /// command runs, are not placed again. False: every view asked is placed, as before.
        /// </summary>
        public bool OnlyMissing { get; init; }
    }

    /// <summary>
    /// What AutoCAD answered to the write of that number. <see cref="Written"/>: the mezzanine of the drawing is the one that was sent, with the identity and
    /// the name it has there (for a new one, the ones it was given).
    /// </summary>
    public sealed record MezzanineWritten(long RequestId, bool Written, bool Failed, string Message, string RackId = null, string RackName = null)
    {
        /// <summary>I-90: the views the mezzanine has in the drawing after a write that was made; null when it is not known (nothing was written).</summary>
        public IReadOnlyList<MezzanineViewKey> Drawn { get; init; }
    }

    /// <summary>
    /// What RACKMEZZANINEABRIR read: the mezzanine of the request, when it names one (whether it opens in the page and, if not, why), and the levels that a type of
    /// front can take from the drawing: its front templates and the fronts of its Selectivos.
    /// </summary>
    public sealed record MezzanineDesignRead(long RequestId, string RackId, bool Opens, string Name, MezzanineRack Rack, string Reason, IReadOnlyList<MezzanineLevelSet> Sources)
    {
        public static MezzanineDesignRead Refused(long requestId, string rackId, string name, string reason) =>
            new MezzanineDesignRead(requestId, rackId, false, name, null, reason, Array.Empty<MezzanineLevelSet>());

        /// <summary>
        /// I-90 (V10): the views the mezzanine that opens has in the drawing, each once, from the words of its envelopes (exact: a mezzanine with a word this
        /// version does not know does not open). Empty when it does not open.
        /// </summary>
        public IReadOnlyList<MezzanineViewKey> Drawn { get; init; } = Array.Empty<MezzanineViewKey>();
    }

    /// <summary>
    /// I-78 (Lote 5): the door of the page «Mezzanine», with the rules of the other doors of the window: ONE numbered request that waits BEFORE its command is handed
    /// over, only in the drawing that was active, «Dejar de esperar» (<see cref="IRackCadRackDoorPort.Abandon"/>) and
    /// <see cref="IRackCadRackDoorPort.RequestStarted"/> when the command of a write takes it.
    /// </summary>
    public interface IRackCadMezzanineDoorPort : IRackCadRackDoorPort
    {
        /// <summary>RACKMEZZANINEABRIR: reads a mezzanine, or only the levels of the drawing when the request names no rack.</summary>
        RackCadClassicResult RequestMezzanineDesign(RackDoorRequest request);

        /// <summary>RACKMEZZANINEINSERTAR, when it inserts views, or RACKMEZZANINEAPLICAR.</summary>
        RackCadClassicResult RequestMezzanineWrite(MezzanineWriteRequest request);

        event Action<MezzanineDesignRead> MezzanineRead;

        event Action<MezzanineWritten> MezzanineWritten;
    }

    /// <summary>A block of the drawing and the view it gets; none when the mezzanine no longer has it and the block is erased.</summary>
    public sealed record MezzanineViewUpdate(int Index, MezzanineViewKey? Key)
    {
        public bool Erases => Key == null;
    }

    /// <summary>
    /// What a write does to the mezzanine of the drawing: whether it can and, if not, why; the mezzanine with its name, the design of every view, what each block
    /// of the drawing gets, in the order they were given, and the views that are added.
    /// </summary>
    public sealed record MezzanineWritePlan(bool CanWrite, string Reason, MezzanineRack Rack, string DesignJson, IReadOnlyList<MezzanineViewUpdate> Views,
        IReadOnlyList<MezzanineViewKey> Insert)
    {
        public static MezzanineWritePlan Refused(string reason) =>
            new MezzanineWritePlan(false, reason, null, null, Array.Empty<MezzanineViewUpdate>(), Array.Empty<MezzanineViewKey>());

        public string Name => Rack?.Name;

        public int Redrawn => Views.Count(view => !view.Erases);

        public int Erased => Views.Count(view => view.Erases);

        /// <summary>The floors with no plan in the drawing, when it has the one of another floor.</summary>
        public IReadOnlyList<int> FloorsWithoutPlan { get; init; } = Array.Empty<int>();
    }

    /// <summary>I-78 (Lote 5): the pure rules and the texts of the door of the page «Mezzanine»; the commands and the page only call them.</summary>
    public static class MezzanineDoorRules
    {
        /// <summary>The command that opens the page.</summary>
        public const string OpenCommand = "RACKMEZZANINE";

        /// <summary>The read; it only reads (no undo marker, no history), and RACKEDITAR runs it inside itself.</summary>
        public const string ReadCommand = "RACKMEZZANINEABRIR";

        /// <summary>The insertion of views, of a new mezzanine or of the one that is opened; one «U» undoes it.</summary>
        public const string InsertCommand = "RACKMEZZANINEINSERTAR";

        /// <summary>«Actualizar»: redraws the mezzanine in its place; one «U» undoes it.</summary>
        public const string UpdateCommand = "RACKMEZZANINEAPLICAR";

        public const string NothingWaitingText = "Esta orden la usa la ventana RackCad: no hay ningún mezzanine pendiente.";

        public const string OtherDrawingText =
            "La orden corrió en otro dibujo que el de la ventana: no se hizo nada. Vuelve a ese dibujo e inténtalo de nuevo.";

        public const string NothingToWriteText = "No hay un mezzanine que dibujar: descríbelo en la página.";

        public const string NoViewsText = "Elige al menos una vista para insertar.";

        public const string GoneText = "El mezzanine ya no está en el dibujo.";

        public const string NotAMezzanineText = "El rack no es un mezzanine: esta página no lo abre.";

        public const string NoSurvivorText = "Con estos cambios no quedaría ninguna vista del mezzanine en el dibujo: no se escribió nada.";

        public const string CancelledText = "No se insertó nada: se canceló el punto de inserción. El dibujo no cambió.";

        /// <summary>A view of the mezzanine, or a layer it draws on, is locked; nothing was written.</summary>
        public const string LockedLayerText = "Una vista del mezzanine, o una capa que usa, está bloqueada: desbloquéala y vuelve a intentarlo.";

        /// <summary>The advisory of the units (I-05), as the page says it; the command line keeps the words of the guard.</summary>
        public const string UnitsText =
            "El dibujo no está en pulgadas (INSUNITS): RackCad dibuja en pulgadas y no convierte nada.";

        public const string ReadingText = "Leyendo el dibujo en AutoCAD…";

        public const string InsertWaitingText = "Esperando a que AutoCAD tome la inserción del mezzanine.";

        public const string InsertTakenText =
            "AutoCAD pide el punto de inserción en la línea de órdenes: indícalo en el dibujo o cancélalo con Esc.";

        public const string UpdateWaitingText = "Esperando a que AutoCAD vuelva a dibujar el mezzanine.";

        public const string UpdateTakenText = "AutoCAD está volviendo a dibujar el mezzanine: espera su respuesta.";

        public const string ReadStoppedText = "Se dejó de esperar a AutoCAD: no se leyó nada.";

        public const string WriteStoppedText = "Se dejó de esperar a AutoCAD: si la orden llega a correr, no escribirá nada. La página sigue con sus cambios.";

        public const string DrawingClosedText = "Se cerró el dibujo: no se hizo nada. La página sigue con lo que tenía.";

        /// <summary>The page changed while AutoCAD read a mezzanine: it is not loaded over those changes.</summary>
        public const string ChangedWhileReadingText = "La página cambió mientras AutoCAD leía el mezzanine: no se abrió, para no perder tus cambios.";

        /// <summary>
        /// «Llevar al almacén» and RACKLAYOUT replicate a rack by its plan, its footprint: a mezzanine is already the arrangement of its racks. Said instead of
        /// «draw its planta first».
        /// </summary>
        public const string NoWarehouseText = "un mezzanine no se acomoda en el almacén (RACKLAYOUT): ya es el acomodo de sus racks.";

        /// <summary>RACKPROPIEDADES on a mezzanine, which has no tab «Propiedades».</summary>
        public const string NoPropertiesText = "el mezzanine no tiene pestaña «Propiedades»: «Editar aquí» de la lista, o RACKEDITAR, lo abre en su página.";

        /// <summary>The views of a mezzanine do not keep the same design.</summary>
        public static string DivergentText(string name) =>
            "Las vistas " + OfNamed(name) + " no guardan los mismos datos: no se abre ni se escribe. Borra las vistas que sobren.";

        /// <summary>The page has changes not written: it does not open a mezzanine over them.</summary>
        public static string UnwrittenText(string name) => name == null
            ? "La página «Mezzanine» tiene un mezzanine sin insertar: insértalo o pulsa «Volver al ejemplo» antes de abrir otro."
            : "La página tiene cambios sin escribir " + OfNamed(name) + ": pulsa «Actualizar», o «Volver al ejemplo» para descartarlos, antes de abrir otro.";

        /// <summary>«Editar aquí» of the very mezzanine that is opened with changes: the page is shown and nothing is read.</summary>
        public static string AlreadyOpenText(string name) => Capital(Named(name)) + " ya está abierto en la página, con cambios sin escribir.";

        /// <summary>The mezzanine opened is of a drawing that is not the one presented.</summary>
        public static string OtherDrawingOfText(string name) => Capital(Named(name)) + " es de otro dibujo: vuelve a ese dibujo para escribirlo.";

        private static string Named(string name) => string.IsNullOrWhiteSpace(name) ? "el mezzanine" : "el mezzanine «" + name.Trim() + "»";

        private static string OfNamed(string name) => "d" + Named(name); // «del mezzanine»

        private static string Capital(string text) => char.ToUpperInvariant(text[0]) + text.Substring(1);

        /// <summary>The prompt of the insertion point (without accents, as the lines of the Plugin): what the point is in the first view.</summary>
        public static string PointPromptOf(IReadOnlyList<MezzanineViewKey> views) => "\nPunto de insercion del mezzanine ("
            + (views.Count > 0 && views[0].Kind is MezzanineViewKind.Plan or MezzanineViewKind.LinePlan ? "esquina superior izquierda de la planta" : "esquina izquierda, al nivel de piso") + "): ";

        /// <summary>Why the request cannot be written, whatever the drawing has; null when it can.</summary>
        public static string RefusalOf(MezzanineWriteRequest request, RackCatalog catalog)
        {
            if (request?.Rack == null) return NothingToWriteText;
            if (MezzanineRules.ErrorsOf(request.Rack, catalog).FirstOrDefault() is string error) return "El mezzanine tiene errores: " + error;
            return request.IsNew && KeysOf(request).Count == 0 ? NoViewsText : null;
        }

        /// <summary>The views of the request that its mezzanine has, each once.</summary>
        public static IReadOnlyList<MezzanineViewKey> KeysOf(MezzanineWriteRequest request) =>
            (request.Insert ?? Array.Empty<MezzanineViewKey>()).Distinct().Where(key => MezzanineViews.Has(request.Rack, key)).ToList();

        /// <summary>
        /// The answer of the read from the envelopes of the views of the mezzanine: every view of one identity, with words this version knows and the same design,
        /// one this version reads. It opens with the name of the rack.
        /// </summary>
        public static MezzanineDesignRead AnswerForOpen(long requestId, string rackId, IReadOnlyList<RackEmbedDocument> views, IReadOnlyList<MezzanineLevelSet> sources)
        {
            var reason = Check(rackId, views, out var name, out var project);
            return (reason != null ? MezzanineDesignRead.Refused(requestId, rackId, name, reason)
                : new MezzanineDesignRead(requestId, rackId, true, name, project.Mezzanine with { Name = name }, null, null)
                {
                    Drawn = views.Select(view => MezzanineViewWords.KeyOf(view.View, view.Section)!.Value).Distinct().ToList(), // I-90: Check proved every word
                }) with { Sources = sources ?? Array.Empty<MezzanineLevelSet>() };
        }

        /// <summary>
        /// The plan of a write on the mezzanine of the drawing: the checks of the read again; the name of the page or, in blank, the one it has; each view of the drawing
        /// stays the view it is, and one the mezzanine no longer has (a floor, a cell or a line that is gone) is erased, as long as some view stays. The design
        /// keeps the unknown fields of the one it replaces.
        /// </summary>
        public static MezzanineWritePlan PlanUpdate(MezzanineWriteRequest request, IReadOnlyList<RackEmbedDocument> views, RackCatalog catalog)
        {
            if (RefusalOf(request, catalog) is string refusal) return MezzanineWritePlan.Refused(refusal);
            var reason = Check(request.RackId, views, out var current, out var project);
            if (reason != null) return MezzanineWritePlan.Refused(reason);

            var rack = request.Rack with { Name = string.IsNullOrWhiteSpace(request.Rack.Name) ? current : request.Rack.Name.Trim() };
            var keys = views.Select(view => MezzanineViewWords.KeyOf(view.View, view.Section)!.Value).ToList();
            var updates = keys.Select((key, index) => new MezzanineViewUpdate(index, MezzanineViews.Has(rack, key) ? key : null)).ToList();
            var insert = KeysOf(request);
            if (request.OnlyMissing && insert.Count > 0)
            {
                // I-90 (V10): the drawing as it is NOW decides, not what the page saw when it opened.
                insert = insert.Where(key => !keys.Contains(key)).ToList();
                if (insert.Count == 0) return MezzanineWritePlan.Refused(AllDrawnText);
            }

            if (insert.Count == 0 && updates.All(update => update.Erases)) return MezzanineWritePlan.Refused(NoSurvivorText);

            var plans = keys.Where((_, index) => !updates[index].Erases).Concat(insert).Where(key => key.Kind == MezzanineViewKind.Plan && key.Number > 0).Select(key => key.Number).ToHashSet();
            return new MezzanineWritePlan(true, null, rack, MezzanineDesign.JsonOf(rack, project), updates, insert)
            {
                FloorsWithoutPlan = plans.Count == 0 ? Array.Empty<int>() : Enumerable.Range(1, rack.FloorCount).Where(floor => !plans.Contains(floor)).ToArray(),
            };
        }

        /// <summary>The plan of a new mezzanine, with the name it was given.</summary>
        public static MezzanineWritePlan PlanNew(MezzanineWriteRequest request, string name, RackCatalog catalog)
        {
            if (RefusalOf(request, catalog) is string refusal) return MezzanineWritePlan.Refused(refusal);
            var rack = request.Rack with { Name = name };
            return new MezzanineWritePlan(true, null, rack, MezzanineDesign.JsonOf(rack), Array.Empty<MezzanineViewUpdate>(), KeysOf(request));
        }

        /// <summary>The answer of a write that reached the drawing; <paramref name="notes"/> are what the drawing half has to say (units, missing blocks, a regen that failed).</summary>
        public static MezzanineWritten Done(MezzanineWriteRequest request, string rackId, MezzanineWritePlan plan, params string[] notes)
        {
            var parts = new List<string>();
            if (plan.Views.Count > 0) parts.Add("AutoCAD volvió a dibujar " + Named(plan.Name) + " en su lugar (" + Count(plan.Redrawn, "vista", "vistas") + ")");
            if (plan.Insert.Count > 0)
                parts.Add((parts.Count > 0 ? "insertó " : "AutoCAD insertó " + Named(plan.Name) + " con ") + Count(plan.Insert.Count, parts.Count > 0 ? "vista nueva" : "vista", parts.Count > 0 ? "vistas nuevas" : "vistas"));
            if (plan.Erased > 0) parts.Add("borró " + Count(plan.Erased, "vista que ya no tiene", "vistas que ya no tiene"));
            var message = Joined(parts) + ".";
            if (plan.FloorsWithoutPlan.Count > 0)
                message += " El dibujo no tiene la planta " + (plan.FloorsWithoutPlan.Count == 1 ? "del Piso " : "de los Pisos ") + string.Join(", ", plan.FloorsWithoutPlan) + ": puedes insertarla con «Insertar vista…».";
            if (request.IsNew) message += " Ya es un rack del dibujo: sale en la lista de la ventana y en el BOM.";
            message += " Un «U» lo deshace.";
            foreach (var note in notes ?? Array.Empty<string>())
                if (!string.IsNullOrWhiteSpace(note)) message += " " + note.Trim();
            return new MezzanineWritten(request.RequestId, true, false, message, rackId, plan.Name)
            {
                Drawn = plan.Views.Where(view => !view.Erases).Select(view => view.Key!.Value).Concat(plan.Insert).Distinct().ToList(), // I-90: one transaction
            };
        }

        /// <summary>I-90 (V10): «Solo las que faltan» and every view asked is already in the drawing.</summary>
        public const string AllDrawnText =
            "Todas las vistas marcadas ya están en el dibujo: no se insertó ni se redibujó nada. Para volver a dibujar las que hay, usa «Actualizar».";

        public static MezzanineWritten Cancelled(MezzanineWriteRequest request) => new MezzanineWritten(request.RequestId, false, false, CancelledText, request.RackId);

        /// <summary>The answer of a write that did nothing: why.</summary>
        public static MezzanineWritten Refused(MezzanineWriteRequest request, string reason) =>
            new MezzanineWritten(request.RequestId, false, true, string.IsNullOrWhiteSpace(reason) ? NothingToWriteText : reason.Trim(), request.RackId);

        /// <summary>The answer of a write that failed before its commit: the drawing kept what it had, but for the blocks of pieces the library had copied.</summary>
        public static MezzanineWritten Failed(MezzanineWriteRequest request, string error, int libraryBlocks = 0) => new MezzanineWritten(request.RequestId, false, true,
            "No se pudo dibujar el mezzanine: " + (string.IsNullOrWhiteSpace(error) ? "sin detalle." : error.Trim()) + (libraryBlocks > 0
                ? " Solo se copiaron de la biblioteca " + Count(libraryBlocks, "bloque de pieza", "bloques de piezas") + ", sin usar; un «U» los quita."
                : " El dibujo no cambió."), request.RackId);

        private static string Count(int count, string one, string many) => count + " " + (count == 1 ? one : many);

        private static string Joined(IReadOnlyList<string> parts) =>
            parts.Count < 2 ? string.Concat(parts) : string.Join(", ", parts.Take(parts.Count - 1)) + " y " + parts[parts.Count - 1];

        // The checks of the read and of the write; null when the views are a mezzanine this version opens.
        private static string Check(string rackId, IReadOnlyList<RackEmbedDocument> views, out string name, out RackProject project)
        {
            name = null;
            project = null;
            if (views == null || views.Count == 0) return GoneText;
            name = (views[0]?.Name ?? string.Empty).Trim();
            if (views.Any(view => view == null || !string.Equals(view.Kind, RackEmbedDocument.KindMezzanine, StringComparison.OrdinalIgnoreCase)
                                  || !string.Equals((view.Id ?? string.Empty).Trim(), (rackId ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase)))
                return NotAMezzanineText;
            if (views.Any(view => !string.Equals(view.Design, views[0].Design, StringComparison.Ordinal))) return DivergentText(name);
            try
            {
                project = MezzanineDesign.Read(views[0].Design);
            }
            catch (InvalidOperationException ex)
            {
                return "Los datos " + OfNamed(name) + " no se leen: " + ex.Message;
            }

            if (views.Any(view => MezzanineViewWords.KeyOf(view.View, view.Section) == null))
            {
                project = null;
                return "Una vista " + OfNamed(name) + " es de un tipo que esta versión no conoce: no se abre ni se escribe.";
            }

            if (name.Length == 0) name = (project.Mezzanine.Name ?? string.Empty).Trim();
            return null;
        }
    }
}
