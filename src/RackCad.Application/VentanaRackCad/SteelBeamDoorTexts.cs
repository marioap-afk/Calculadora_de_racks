using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>I-88: the words of the door of the page «Viga», and its answers.</summary>
    public static class SteelBeamDoorTexts
    {
        public const string NothingWaiting = "Esta orden la usa la ventana RackCad: no hay ninguna viga pendiente.";

        public const string OtherDrawing = "La orden corrió en otro dibujo que el de la ventana: no se hizo nada. Vuelve a ese dibujo e inténtalo de nuevo.";

        public const string NothingToWrite = "No hay una viga que dibujar: descríbela en la página.";

        public const string NoViews = "Elige al menos una vista para insertar.";

        public const string Gone = "La viga ya no está en el dibujo.";

        public const string NotABeam = "El rack no es una viga: esta página no lo abre.";

        public const string TemplateGone = "Esa plantilla ya no está en el dibujo.";

        public const string CancelledPoint = "No se insertó nada: se canceló el punto de inserción. El dibujo no cambió.";

        /// <summary>A view of a beam, or a layer it draws on, is locked; nothing was written.</summary>
        public const string LockedLayer = "Una vista de una viga, o una capa que usa, está bloqueada: desbloquéala y vuelve a intentarlo.";

        /// <summary>The advisory of the units (I-05), as the page says it; the command line keeps the words of the guard.</summary>
        public const string Units = "El dibujo no está en pulgadas (INSUNITS): RackCad dibuja en pulgadas y no convierte nada.";

        public const string Reading = "Leyendo el dibujo en AutoCAD…";

        public const string InsertWaiting = "Esperando a que AutoCAD tome la inserción de la viga.";

        public const string InsertTaken = "AutoCAD pide dónde va la viga en la línea de órdenes: indícalo en el dibujo o cancélalo con Esc.";

        public const string UpdateWaiting = "Esperando a que AutoCAD vuelva a dibujar.";

        public const string UpdateTaken = "AutoCAD está volviendo a dibujar: espera su respuesta.";

        public const string ReadStopped = "Se dejó de esperar a AutoCAD: no se leyó nada.";

        public const string WriteStopped = "Se dejó de esperar a AutoCAD: si la orden llega a correr, no escribirá nada. La página sigue con sus cambios.";

        public const string DrawingClosed = "Se cerró el dibujo: no se hizo nada. La página sigue con lo que tenía.";

        /// <summary>The page changed while AutoCAD read a beam: it is not loaded over those changes.</summary>
        public const string ChangedWhileReading = "La página cambió mientras AutoCAD leía la viga: no se abrió, para no perder tus cambios.";

        /// <summary>«Llevar al almacén» and RACKLAYOUT, which arrange racks by their plan.</summary>
        public const string NoWarehouse = "una viga no se acomoda en el almacén (RACKLAYOUT): cópiala con COPIA o con RACKDUPLICAR.";

        /// <summary>RACKPROPIEDADES on a beam, which has no tab «Propiedades».</summary>
        public const string NoProperties = "la viga no tiene pestaña «Propiedades»: «Editar aquí» de la lista, o RACKEDITAR, la abre en su página.";

        // Without accents, as the lines of the Plugin.
        public const string FirstPointPrompt = "\nUn extremo de la viga: ";

        public const string SecondPointPrompt = "\nEl otro extremo: ";

        /// <summary>The prompt of the only point: what it is in the first view.</summary>
        public static string PointPrompt(IReadOnlyList<SteelBeamViewKind> views) => "\nPunto de insercion de la viga (" + (views.Count == 0 ? SteelBeamViewKind.Frontal : views.Min()) switch
        {
            SteelBeamViewKind.Frontal => "su extremo izquierdo, arriba",
            SteelBeamViewKind.Planta => "su extremo izquierdo, en el eje",
            _ => "arriba, en el eje",
        } + "): ";

        /// <summary>The views of a beam do not keep the same design.</summary>
        public static string Divergent(string name) => "Las vistas de " + Named(name) + " no guardan los mismos datos: no se abre ni se escribe. Borra las vistas que sobren.";

        public static string UnknownView(string name) => "Una vista de " + Named(name) + " es de un tipo que esta versión no conoce: no se abre ni se escribe.";

        public static string NotRead(string name, string why) => "Los datos de " + Named(name) + " no se leen: " + why;

        /// <summary>A beam that follows a template could not be drawn with it.</summary>
        public static string CannotTake(string name, double length, string error) =>
            Capital(Named(name)) + ", que mide " + SteelBeamNumbers.Inches(length) + ", no puede tomar esta plantilla: " + error + " No se escribió nada.";

        /// <summary>The beams whose length is short for what their template has now: they are drawn, and the page says what of.</summary>
        public static string LookAt(IReadOnlyList<string> names) => "Por su largo, revisa los avisos de " + string.Join(", ", names.Select(Named)) + ": ábrela" + (names.Count == 1 ? string.Empty : "s") + " en la página.";

        public static string Unread(IReadOnlyList<string> names) => "No se leyeron los datos de " + string.Join(", ", names.Select(Named)) + ": si " + (names.Count == 1 ? "sigue" : "siguen")
            + " esa plantilla, no " + (names.Count == 1 ? "cambió." : "cambiaron.");

        /// <summary>The page has changes not written: it does not open a beam over them.</summary>
        public static string Unwritten(string name) => name == null
            ? "La página «Viga» tiene una viga sin insertar: insértala o pulsa «Viga nueva» antes de abrir otra."
            : "La página tiene cambios sin escribir de " + Named(name) + ": pulsa «Actualizar», o «Viga nueva» para descartarlos, antes de abrir otra.";

        /// <summary>«Editar aquí» of the very beam that is opened with changes: the page is shown and nothing is read.</summary>
        public static string AlreadyOpen(string name) => Capital(Named(name)) + " ya está abierta en la página, con cambios sin escribir.";

        /// <summary>The beam opened is of a drawing that is not the one presented.</summary>
        public static string OtherDrawingOf(string name) => Capital(Named(name)) + " es de otro dibujo: vuelve a ese dibujo para escribirla.";

        // ------------------------------------------------------------------ the answers of a write

        /// <summary>The answer of a write that reached the drawing; <paramref name="notes"/> are what the drawing half has to say (units, a regen that failed).</summary>
        public static SteelBeamWritten Done(SteelBeamWriteRequest request, string rackId, SteelBeamWritePlan plan, IReadOnlyList<SteelBeamTemplateEntry> templates, params string[] notes)
        {
            var parts = new List<string> { WhatWasDone(request, plan) };
            parts.AddRange(plan.Notes);
            parts.Add("Un «U» lo deshace.");
            parts.AddRange(notes ?? Array.Empty<string>());
            return new SteelBeamWritten(request.RequestId, true, false, string.Join(" ", parts.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part.Trim())), rackId, plan.Beam, templates);
        }

        private static string WhatWasDone(SteelBeamWriteRequest request, SteelBeamWritePlan plan)
        {
            var hasOwn = !request.IsNew && plan.Beam != null;
            var others = plan.Racks.Count - (hasOwn ? 1 : 0);
            string Views(int count) => count + (count == 1 ? " vista" : " vistas");
            switch (request.TemplateAction)
            {
                case SteelBeamTemplateAction.Save:
                    var redrawn = new[] { hasOwn ? Named(plan.Beam.Name) : null, others == 0 ? null : (hasOwn ? "otras " : string.Empty) + others + (others == 1 ? " viga que la sigue" : " vigas que la siguen") }.Where(part => part != null).ToArray();
                    return "Se guardó la plantilla «" + request.Template.Name.Trim() + "»" + (redrawn.Length == 0 ? "." : " y AutoCAD volvió a dibujar " + string.Join(" y ", redrawn).Replace("otras 1 ", "otra ") + ".");
                case SteelBeamTemplateAction.Rename:
                    return "La plantilla ahora se llama «" + request.Template.Name.Trim() + "».";
                case SteelBeamTemplateAction.Delete:
                    return "Se eliminó la plantilla." + (plan.Racks.Count > 0 ? " Las vigas que la seguían quedan como estaban, con lo suyo." : string.Empty);
            }

            return request.IsNew
                ? "AutoCAD insertó " + Named(plan.Beam.Name) + ", de " + SteelBeamNumbers.Inches(plan.Beam.Length) + ", con " + Views(plan.Insert.Count) + ". Ya es un rack del dibujo: sale en la lista de la ventana y en el BOM."
                : "AutoCAD volvió a dibujar " + Named(plan.Beam.Name) + " en su lugar" + (plan.Insert.Count > 0 ? " e insertó " + Views(plan.Insert.Count) + (plan.Insert.Count == 1 ? " nueva" : " nuevas") : string.Empty) + ".";
        }

        public static SteelBeamWritten Cancelled(SteelBeamWriteRequest request) => new SteelBeamWritten(request.RequestId, false, false, CancelledPoint, request.RackId);

        /// <summary>The answer of a write that did nothing: why.</summary>
        public static SteelBeamWritten Refused(SteelBeamWriteRequest request, string reason) =>
            new SteelBeamWritten(request.RequestId, false, true, string.IsNullOrWhiteSpace(reason) ? NothingToWrite : reason.Trim(), request.RackId);

        /// <summary>The answer of a write that failed before its commit: the drawing kept what it had.</summary>
        public static SteelBeamWritten Failed(SteelBeamWriteRequest request, string error) =>
            new SteelBeamWritten(request.RequestId, false, true, "No se pudo dibujar la viga: " + (string.IsNullOrWhiteSpace(error) ? "sin detalle." : error.Trim()) + " El dibujo no cambió.", request.RackId);

        private static string Named(string name) => string.IsNullOrWhiteSpace(name) ? "la viga" : "la viga «" + name.Trim() + "»";

        private static string Capital(string text) => char.ToUpperInvariant(text[0]) + text.Substring(1);
    }
}
