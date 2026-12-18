using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 5, decision D-37): what RACKTORREABRIR read for «Editar aquí» of a tower (or for RACKEDITAR): whether it opens in the page
    /// «Torre de picking», its name and its cross-section (named as the rack), and, when it does not open, why.
    /// </summary>
    public sealed record PickTowerDesignRead(long RequestId, string RackId, bool Opens, string Name, PickTowerSection Section, string Reason)
    {
        public static PickTowerDesignRead Refused(long requestId, string rackId, string name, string reason) =>
            new PickTowerDesignRead(requestId, rackId, false, name, null, reason);
    }

    /// <summary>I-79 (Lote 5, D-38): «Actualizar en el dibujo» of the page: the tower to redraw and the cross-section of the page (immutable).</summary>
    public sealed record PickTowerUpdateRequest(long RequestId, SessionId Session, string RackId, PickTowerSection Section);

    /// <summary>
    /// I-79 (Lote 5): the answer of RACKTORREAPLICAR: whether the tower was written, what the page says, the name it has now and how many views
    /// were redrawn and erased.
    /// </summary>
    public sealed record PickTowerUpdated(long RequestId, string RackId, bool Written, string Message, string RackName = null, int Redrawn = 0, int Erased = 0);

    /// <summary>One view of the plan of «Actualizar»: the schematic its block gets, or none when the view is erased (a plan of a level gone).</summary>
    public sealed record PickTowerViewUpdate(int Index, PickTowerSchematic Schematic)
    {
        public bool Erases => Schematic == null;
    }

    /// <summary>
    /// The plan of RACKTORREAPLICAR (D-38): whether it writes and, if not, why; the name of the tower, the design every view gets, and the
    /// schematic of each view of the drawing, in the order of the views it was given.
    /// </summary>
    public sealed record PickTowerUpdatePlan(bool CanWrite, string Reason, string Name, string DesignJson, IReadOnlyList<PickTowerViewUpdate> Views)
    {
        /// <summary>The levels of the new section whose plan is not in the drawing, when the tower has plans (the update adds no view).</summary>
        public int MissingPlans { get; init; }

        public static PickTowerUpdatePlan Refused(string reason) => new PickTowerUpdatePlan(false, reason, null, null, Array.Empty<PickTowerViewUpdate>());

        public int Redrawn => Views.Count(view => !view.Erases);

        public int Erased => Views.Count(view => view.Erases);
    }

    /// <summary>
    /// I-79 (Lote 5, decisions D-37 to D-40): the pure rules of reopening a tower in the page «Torre de picking» and of «Actualizar en el
    /// dibujo»; the commands RACKTORREABRIR and RACKTORREAPLICAR only call them, with the envelopes of the views of the tower in the drawing.
    /// </summary>
    public static class PickTowerEditRules
    {
        /// <summary>The read of «Editar aquí» of a tower; it only reads (no undo marker, no history), and RACKEDITAR runs it inside itself.</summary>
        public const string ReadCommand = "RACKTORREABRIR";

        /// <summary>«Actualizar en el dibujo»: redraws the tower in place; one «U» undoes it.</summary>
        public const string UpdateCommand = "RACKTORREAPLICAR";

        public const string NoReadText = "RACKTORREABRIR la usa la ventana RackCad: no hay ninguna lectura de torre pendiente.";

        public const string NoUpdateText = "RACKTORREAPLICAR la usa la ventana RackCad: no hay ninguna torre pendiente de escribir.";

        public const string OtherDrawingText = "La orden corrió en otro dibujo que el de la torre: no se hizo nada. Vuelve al dibujo de la torre e inténtalo de nuevo.";

        public const string GoneText = "La torre ya no está en el dibujo.";

        public const string NotATowerText = "El rack no es una torre de picking: esta página no lo abre.";

        public const string NothingToWriteText = "No hay una torre válida que escribir: corrige el corte en la página.";

        public const string NoSurvivorText = "Con este corte no quedaría ninguna vista de la torre en el dibujo: no se escribió nada.";

        /// <summary>Review of Lote 5: a view of the tower (or a layer it draws on) is locked; nothing was written.</summary>
        public const string LockedLayerText = "una vista de la torre, o una capa que usa, está bloqueada: desbloquéala y vuelve a intentarlo.";

        /// <summary>Review of Lote 5: RACKPROPIEDADES on a tower (the tower has no tab «Propiedades», D-41).</summary>
        public const string NoPropertiesText = "la torre de picking no tiene pestaña «Propiedades»: «Editar aquí» de la lista, o RACKEDITAR, la abre en su página.";

        /// <summary>Review of Lote 5: the page changed while AutoCAD read a tower; the tower is not loaded over those changes.</summary>
        public const string ChangedWhileReadingText = "La página cambió mientras AutoCAD leía la torre: no se abrió, para no perder tus cambios.";

        public const string ReadingText = "Leyendo la torre en AutoCAD…";

        public const string UpdateWaitingText = "Esperando a que AutoCAD vuelva a dibujar la torre.";

        public const string UpdateTakenText = "AutoCAD está volviendo a dibujar la torre: espera su respuesta.";

        /// <summary>The views of a tower do not keep the same section (D-39, M-02 of the other editors).</summary>
        public static string DivergentText(string name) =>
            "Las vistas de " + TowerOf(name) + " no guardan el mismo corte: no se abre ni se escribe. Borra las vistas que sobren o inserta la torre otra vez.";

        /// <summary>The page while a tower of the drawing is opened in it.</summary>
        public static string EditingText(string name) =>
            "Editando " + TowerOf(name) + " del dibujo. «Actualizar en el dibujo» la vuelve a dibujar en su lugar; «Insertar en el dibujo…» inserta otra torre.";

        /// <summary>The page has changes not written of the tower opened: it does not open another one over them (D-37).</summary>
        public static string UnwrittenText(string name) =>
            "La página tiene cambios sin escribir de " + TowerOf(name) + ": escríbelos con «Actualizar en el dibujo» o descártalos con «Volver al ejemplo» antes de abrir otra.";

        /// <summary>Review of Lote 5: «Editar aquí» or RACKEDITAR of the very tower opened, with changes: the page is shown, nothing is read.</summary>
        public static string AlreadyOpenText(string name) =>
            TowerOf(name, capital: true) + " ya está abierta en la página, con cambios sin escribir.";

        /// <summary>The tower opened is of a drawing that is not the one presented.</summary>
        public static string OtherDrawingOfText(string name) =>
            TowerOf(name, capital: true) + " es de otro dibujo: vuelve a ese dibujo para actualizarla.";

        private static string TowerOf(string name, bool capital = false) =>
            (capital ? "La torre" : "la torre") + (string.IsNullOrWhiteSpace(name) ? string.Empty : " «" + name.Trim() + "»");

        /// <summary>
        /// The answer of RACKTORREABRIR from the envelopes of the views of the tower (D-37, D-39): every view a tower of this identity, with
        /// words this version knows, all with the same design, a design this version reads. The section opens with the name of the rack.
        /// </summary>
        public static PickTowerDesignRead AnswerForOpen(long requestId, string rackId, IReadOnlyList<RackEmbedDocument> views)
        {
            var reason = Check(rackId, views, out var name, out var project);
            return reason != null
                ? PickTowerDesignRead.Refused(requestId, rackId, name, reason)
                : new PickTowerDesignRead(requestId, rackId, true, name, project.PickTowerSection with { Name = name }, null);
        }

        /// <summary>
        /// The plan of RACKTORREAPLICAR (D-38): the same checks as the read; the name of the page (in blank, the one the tower has); every view
        /// of the drawing gets the view of the same kind (and level, for a plan) of the new section, and a view the new section lacks is
        /// erased, as long as another one stays. The design keeps the unknown fields of the first level of the one it replaces.
        /// </summary>
        public static PickTowerUpdatePlan PlanUpdate(PickTowerUpdateRequest request, IReadOnlyList<RackEmbedDocument> views)
        {
            if (request?.Section == null || !PickTowerRules.IsValid(request.Section)) return PickTowerUpdatePlan.Refused(NothingToWriteText);
            var reason = Check(request.RackId, views, out var current, out var project);
            if (reason != null) return PickTowerUpdatePlan.Refused(reason);

            var name = NameForUpdate(request.Section.Name, current);
            var section = request.Section with { Name = name };
            var sheet = PickTowerSheetBuilder.Build(section, PickTowerViewSet.All);
            var updates = new List<PickTowerViewUpdate>();
            for (var i = 0; i < views.Count; i++)
            {
                var (kind, level) = PickTowerViewWords.KindOf(views[i].View, views[i].Section)!.Value;
                var schematic = sheet.ViewsOrEmpty.Select(placed => placed.Schematic)
                    .FirstOrDefault(view => view.View == kind && (kind != PickTowerViewKind.Plan || view.Level == level));
                updates.Add(new PickTowerViewUpdate(i, schematic));
            }

            if (updates.All(update => update.Erases)) return PickTowerUpdatePlan.Refused(NoSurvivorText);

            // The tower shows plans and the new section has levels without one: the answer says so (D-38: nothing is added).
            var plans = views.Select(view => PickTowerViewWords.KindOf(view.View, view.Section)!.Value)
                .Where(kind => kind.View == PickTowerViewKind.Plan).Select(kind => kind.Level).ToHashSet();
            var missing = plans.Count == 0 ? 0 : Enumerable.Range(1, section.LevelsOrEmpty.Count).Count(level => !plans.Contains(level));
            return new PickTowerUpdatePlan(true, null, name, PickTowerDesign.JsonOf(section, project), updates) { MissingPlans = missing };
        }

        /// <summary>The name «Actualizar» writes: the one of the page, or, in blank, the one the tower has.</summary>
        public static string NameForUpdate(string requested, string current) =>
            string.IsNullOrWhiteSpace(requested) ? (current ?? string.Empty).Trim() : requested.Trim();

        /// <summary>
        /// The answer of RACKTORREAPLICAR from what the drawing half did: «written» only when the views were redrawn; <paramref name="error"/>
        /// is why not, or, when they were, what failed after the commit (the regen).
        /// </summary>
        public static PickTowerUpdated AnswerForUpdate(long requestId, string rackId, PickTowerUpdatePlan plan, bool redrawn, string error)
        {
            if (!redrawn)
            {
                return new PickTowerUpdated(requestId, rackId, false, "AutoCAD no volvió a dibujar la torre: el dibujo no cambió."
                    + (string.IsNullOrWhiteSpace(error) ? " Revisa la línea de órdenes de AutoCAD." : " " + error.Trim()));
            }

            var views = plan.Redrawn == 1 ? "su vista" : "sus " + plan.Redrawn + " vistas";
            var erased = plan.Erased == 0 ? string.Empty
                : plan.Erased == 1 ? ", y borró la planta de un nivel que ya no tiene"
                : ", y borró las plantas de " + plan.Erased + " niveles que ya no tiene";
            var missing = plan.MissingPlans == 0 ? string.Empty
                : plan.MissingPlans == 1 ? " Un nivel nuevo no tiene planta en el dibujo: para verla, inserta la torre otra vez."
                : " " + plan.MissingPlans + " niveles nuevos no tienen planta en el dibujo: para verlas, inserta la torre otra vez.";
            return new PickTowerUpdated(requestId, rackId, true,
                "AutoCAD volvió a dibujar " + TowerOf(plan.Name) + " en su lugar: " + views + erased + "." + missing + " Un «U» lo deshace."
                + (string.IsNullOrWhiteSpace(error) ? string.Empty : " " + error.Trim()),
                plan.Name, plan.Redrawn, plan.Erased);
        }

        // The checks of the read and of the update (D-39); null when the views are a tower this version opens.
        private static string Check(string rackId, IReadOnlyList<RackEmbedDocument> views, out string name, out RackProject project)
        {
            name = null;
            project = null;
            if (views == null || views.Count == 0) return GoneText;
            name = (views[0]?.Name ?? string.Empty).Trim();
            if (views.Any(view => view == null || !string.Equals(view.Kind, RackEmbedDocument.KindPickTower, StringComparison.OrdinalIgnoreCase)))
                return NotATowerText;
            if (views.Any(view => !string.Equals((view.Id ?? string.Empty).Trim(), (rackId ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase)))
                return NotATowerText;
            if (views.Any(view => PickTowerViewWords.KindOf(view.View, view.Section) == null))
                return "Una vista de " + TowerOf(name) + " tiene un nombre de vista que esta versión no conoce: no se abre ni se escribe.";
            if (views.Any(view => !string.Equals(view.Design, views[0].Design, StringComparison.Ordinal))) return DivergentText(name);

            try
            {
                project = PickTowerDesign.Read(views[0].Design);
            }
            catch (InvalidOperationException ex)
            {
                return "Los datos de " + TowerOf(name) + " no se leen: " + ex.Message;
            }

            if (name.Length == 0) name = (project.PickTowerSection.Name ?? string.Empty).Trim();
            return null;
        }
    }
}
