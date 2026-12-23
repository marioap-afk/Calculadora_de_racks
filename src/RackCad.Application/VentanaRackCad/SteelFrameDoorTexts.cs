using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>I-88: the words of the door of the page «Marco rígido», and its answers.</summary>
    public static class SteelFrameDoorTexts
    {
        public const string NothingWaiting = "Esta orden la usa la ventana RackCad: no hay ningún marco pendiente.";

        public const string OtherDrawing = "La orden corrió en otro dibujo que el de la ventana: no se hizo nada. Vuelve a ese dibujo e inténtalo de nuevo.";

        public const string NothingToWrite = "No hay un marco que dibujar: descríbelo en la página.";

        public const string NoViews = "Elige al menos una vista para insertar.";

        public const string Gone = "El marco ya no está en el dibujo.";

        public const string NotAFrame = "El rack no es un marco: esta página no lo abre.";

        public const string TemplateGone = "Esa plantilla ya no está en el dibujo.";

        public const string CancelledPoint = "No se insertó nada: se canceló el punto de inserción. El dibujo no cambió.";

        /// <summary>A view of a frame, or a layer it draws on, is locked; nothing was written.</summary>
        public const string LockedLayer = "Una vista de un marco, o una capa que usa, está bloqueada: desbloquéala y vuelve a intentarlo.";

        /// <summary>The advisory of the units (I-05), as the page says it; the command line keeps the words of the guard.</summary>
        public const string Units = "El dibujo no está en pulgadas (INSUNITS): RackCad dibuja en pulgadas y no convierte nada.";

        public const string Reading = "Leyendo el dibujo en AutoCAD…";

        public const string InsertWaiting = "Esperando a que AutoCAD tome la inserción del marco.";

        public const string InsertTaken = "AutoCAD pide dónde va el marco en la línea de órdenes: indícalo en el dibujo o cancélalo con Esc.";

        public const string UpdateWaiting = "Esperando a que AutoCAD vuelva a dibujar.";

        public const string UpdateTaken = "AutoCAD está volviendo a dibujar: espera su respuesta.";

        public const string ReadStopped = "Se dejó de esperar a AutoCAD: no se leyó nada.";

        public const string WriteStopped = "Se dejó de esperar a AutoCAD: si la orden llega a correr, no escribirá nada. La página sigue con sus cambios.";

        public const string DrawingClosed = "Se cerró el dibujo: no se hizo nada. La página sigue con lo que tenía.";

        /// <summary>The page changed while AutoCAD read a frame: it is not loaded over those changes.</summary>
        public const string ChangedWhileReading = "La página cambió mientras AutoCAD leía el marco: no se abrió, para no perder tus cambios.";

        /// <summary>«Llevar al almacén» and RACKLAYOUT, which arrange racks by their plan.</summary>
        public const string NoWarehouse = "un marco no se acomoda en el almacén (RACKLAYOUT): cópialo con COPIA o con RACKDUPLICAR.";

        /// <summary>RACKPROPIEDADES on a frame, which has no tab «Propiedades».</summary>
        public const string NoProperties = "el marco no tiene pestaña «Propiedades»: «Editar aquí» de la lista, o RACKEDITAR, lo abre en su página.";

        /// <summary>The prompt of the point: what it is in the first view. Without accents, as the lines of the Plugin.</summary>
        public static string PointPrompt(IReadOnlyList<SteelColumnViewKind> views) => "\nPunto de insercion del marco (" + (views.Count > 0 && views.Min() == SteelColumnViewKind.Planta
            ? "el centro de la columna A" : "el centro de la columna A, abajo de su placa base") + "): ";

        /// <summary>The two prompts of a frame between two points, by what its span is measured between.</summary>
        public static string FirstPointPrompt(SteelFrameSpanMode mode) => mode == SteelFrameSpanMode.Axes ? "\nEl centro de una columna: " : "\nLa cara de adentro de una columna: ";

        public static string SecondPointPrompt(SteelFrameSpanMode mode) => mode == SteelFrameSpanMode.Axes ? "\nEl centro de la otra columna: " : "\nLa cara de adentro de la otra columna: ";

        /// <summary>The views of a frame do not keep the same design.</summary>
        public static string Divergent(string name) => "Las vistas " + OfNamed(name) + " no guardan los mismos datos: no se abre ni se escribe. Borra las vistas que sobren.";

        public static string UnknownView(string name) => "Una vista " + OfNamed(name) + " es de un tipo que esta versión no conoce: no se abre ni se escribe.";

        public static string NotRead(string name, string why) => "Los datos " + OfNamed(name) + " no se leen: " + why;

        /// <summary>A frame that follows a template could not be drawn with it.</summary>
        public static string CannotTake(string name, SteelFrame frame, string error) =>
            Capital(Named(name)) + ", de " + SteelBeamNumbers.Inches(frame.Span) + " de claro y " + SteelBeamNumbers.Inches(frame.Height) + " de alto, no puede tomar esta plantilla: " + error + " No se escribió nada.";

        /// <summary>The frames whose height is short for what their template has now: they are drawn, and the page says what of.</summary>
        public static string LookAt(IReadOnlyList<string> names) => "Por sus medidas, revisa los avisos " + string.Join(", ", names.Select(OfNamed)) + ": ábrelo" + (names.Count == 1 ? string.Empty : "s") + " en la página.";

        /// <summary>The frames that have a piece of a template that was saved: they keep the one they have (D-73).</summary>
        public static string UsedBy(IReadOnlyList<string> names) => names.Count == 1 ? Capital(Named(names[0])) + " también la usa y sigue como estaba: al abrirlo, la página ofrece traer la de ahora."
            : "También la usan " + string.Join(", ", names.Select(Named)) + ", que siguen como estaban: al abrirlos, la página ofrece traer la de ahora.";

        public static string Unread(IReadOnlyList<string> names) => "No se leyeron los datos " + string.Join(", ", names.Select(OfNamed)) + ": si " + (names.Count == 1 ? "sigue" : "siguen")
            + " esa plantilla, no " + (names.Count == 1 ? "cambió." : "cambiaron.");

        /// <summary>The page has changes not written: it does not open a frame over them.</summary>
        public static string Unwritten(string name) => name == null
            ? "La página «Marco rígido» tiene un marco sin insertar: insértalo o pulsa «Marco nuevo» antes de abrir otro."
            : "La página tiene cambios sin escribir " + OfNamed(name) + ": pulsa «Actualizar», o «Marco nuevo» para descartarlos, antes de abrir otro.";

        /// <summary>«Editar aquí» of the very frame that is opened with changes: the page is shown and nothing is read.</summary>
        public static string AlreadyOpen(string name) => Capital(Named(name)) + " ya está abierto en la página, con cambios sin escribir.";

        /// <summary>The frame opened is of a drawing that is not the one presented.</summary>
        public static string OtherDrawingOf(string name) => Capital(Named(name)) + " es de otro dibujo: vuelve a ese dibujo para escribirlo.";

        // ------------------------------------------------------------------ the answers of a write

        /// <summary>The answer of a write that reached the drawing; <paramref name="notes"/> are what the drawing half has to say (units, a regen that failed).</summary>
        public static SteelFrameWritten Done(SteelFrameWriteRequest request, string rackId, SteelFrameWritePlan plan, IReadOnlyList<SteelFrameTemplateEntry> templates, params string[] notes)
        {
            var parts = new List<string> { WhatWasDone(request, plan) };
            parts.AddRange(plan.Notes);
            parts.Add("Un «U» lo deshace.");
            parts.AddRange(notes ?? Array.Empty<string>());
            return new SteelFrameWritten(request.RequestId, true, false, string.Join(" ", parts.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part.Trim())), rackId, plan.Frame, templates);
        }

        private static string WhatWasDone(SteelFrameWriteRequest request, SteelFrameWritePlan plan)
        {
            var hasOwn = !request.IsNew && plan.Frame != null;
            var others = plan.Racks.Count - (hasOwn ? 1 : 0);
            string Views(int count) => count + (count == 1 ? " vista" : " vistas");
            if (request.SavesPieces)
            {
                string Of(string what, string name, int count, string one, string many) => what + " «" + name.Trim() + "»" + (count == 0 ? string.Empty : ", y AutoCAD volvió a dibujar " + count + " " + (count == 1 ? one : many));
                return "Se guardó " + string.Join("; y ", new[]
                {
                    request.ColumnTemplate == null ? null : Of("la plantilla de columna", request.ColumnTemplate.Name, plan.Columns.Racks.Count, "columna que la sigue", "columnas que la siguen"),
                    request.BeamTemplate == null ? null : Of("la plantilla de viga", request.BeamTemplate.Name, plan.Beams.Racks.Count, "viga que la sigue", "vigas que la siguen"),
                }.Where(part => part != null)) + ".";
            }

            switch (request.TemplateAction)
            {
                case SteelFrameTemplateAction.Save:
                    var redrawn = new[] { hasOwn ? Named(plan.Frame.Name) : null, others == 0 ? null : (hasOwn ? "otros " : string.Empty) + others + (others == 1 ? " marco que la sigue" : " marcos que la siguen") }.Where(part => part != null).ToArray();
                    return "Se guardó la plantilla «" + request.Template.Name.Trim() + "»" + (redrawn.Length == 0 ? "." : " y AutoCAD volvió a dibujar " + string.Join(" y ", redrawn).Replace("otros 1 ", "otro ") + ".");
                case SteelFrameTemplateAction.Rename:
                    return "La plantilla ahora se llama «" + request.Template.Name.Trim() + "».";
                case SteelFrameTemplateAction.Delete:
                    return "Se eliminó la plantilla." + (plan.Racks.Count > 0 ? " Los marcos que la seguían quedan como estaban, con lo suyo." : string.Empty);
            }

            return request.IsNew
                ? "AutoCAD insertó " + Named(plan.Frame.Name) + ", con " + Views(plan.Insert.Count) + ". Ya es un rack del dibujo: sale en la lista de la ventana y en el BOM."
                : "AutoCAD volvió a dibujar " + Named(plan.Frame.Name) + " en su lugar" + (plan.Insert.Count > 0 ? " e insertó " + Views(plan.Insert.Count) + (plan.Insert.Count == 1 ? " nueva" : " nuevas") : string.Empty) + ".";
        }

        public static SteelFrameWritten Cancelled(SteelFrameWriteRequest request) => new SteelFrameWritten(request.RequestId, false, false, CancelledPoint, request.RackId);

        /// <summary>The answer of a write that did nothing: why.</summary>
        public static SteelFrameWritten Refused(SteelFrameWriteRequest request, string reason) =>
            new SteelFrameWritten(request.RequestId, false, true, string.IsNullOrWhiteSpace(reason) ? NothingToWrite : reason.Trim(), request.RackId);

        /// <summary>The answer of a write that failed before its commit: the drawing kept what it had.</summary>
        public static SteelFrameWritten Failed(SteelFrameWriteRequest request, string error) =>
            new SteelFrameWritten(request.RequestId, false, true, "No se pudo dibujar el marco: " + (string.IsNullOrWhiteSpace(error) ? "sin detalle." : error.Trim()) + " El dibujo no cambió.", request.RackId);

        private static string Named(string name) => string.IsNullOrWhiteSpace(name) ? "el marco" : "el marco «" + name.Trim() + "»";

        private static string OfNamed(string name) => "d" + Named(name); // «del marco»

        private static string Capital(string text) => char.ToUpperInvariant(text[0]) + text.Substring(1);
    }
}
