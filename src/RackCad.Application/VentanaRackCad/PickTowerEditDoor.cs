using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.BomItems;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 5, decision D-37): what RACKTORREABRIR read for «Editar aquí» of a tower (or for RACKEDITAR): whether it opens in the page
    /// «Torre de picking», its name and the tower (named as the rack), and, when it does not open, why.
    /// </summary>
    public sealed record PickTowerDesignRead(long RequestId, string RackId, bool Opens, string Name, PickTowerRack Rack, string Reason)
    {
        public static PickTowerDesignRead Refused(long requestId, string rackId, string name, string reason) =>
            new PickTowerDesignRead(requestId, rackId, false, name, null, reason);

        /// <summary>Lote 8 (I-74): the variables of the drawing, for the fields of the tower; null when the read did not bring them.</summary>
        public ProjectVariablesReadResult Variables { get; init; }

        /// <summary>Lote 8 (I-76): the cabecera templates of the drawing, for the list of the page; null when the read did not bring them.</summary>
        public IReadOnlyList<DrawingCabeceraTemplate> Templates { get; init; }

        /// <summary>Lote 9 (I-77): the calculated items of its BOM.</summary>
        public IReadOnlyList<BomItemDocument> BomItems { get; init; }

        /// <summary>Lote 9 (I-64 A-14): its properties; null when the read did not bring them.</summary>
        public RackPropertiesRead Properties { get; init; }
    }

    /// <summary>I-79 (Lote 5, D-38): «Actualizar» of the page: the tower of the drawing to redraw and the one of the page (immutable).</summary>
    public sealed record PickTowerUpdateRequest(long RequestId, SessionId Session, string RackId, PickTowerRack Rack)
    {
        /// <summary>Lote 9: the calculated items of its BOM and its properties; null leaves them as they are.</summary>
        public RackBomItemsWrite BomItems { get; init; }

        public RackPropertiesWrite Properties { get; init; }
    }

    /// <summary>
    /// I-79 (Lote 5): the answer of RACKTORREAPLICAR: whether the tower was written, what the page says, the name it has now and how many views
    /// were redrawn and erased.
    /// </summary>
    public sealed record PickTowerUpdated(long RequestId, string RackId, bool Written, string Message, string RackName = null, int Redrawn = 0, int Erased = 0)
    {
        /// <summary>Lote 9: what the write of its properties left, as in <see cref="PickTowerInserted"/>.</summary>
        public RackPropertiesRead Properties { get; init; }

        public string PropertiesError { get; init; }

        public RackDesignWritten AsWritten() => new RackDesignWritten(RequestId, RackId, Written, Message, RackName, PropertiesError, Properties);

        public PickTowerUpdated With(RackDesignWritten written) =>
            this with { Message = written.Message, Properties = written.Properties, PropertiesError = written.PropertiesError };

        public static PickTowerUpdated Of(RackDesignWritten written) =>
            new PickTowerUpdated(written.RequestId, written.RackId, written.Written, written.Message, written.Name).With(written);
    }

    /// <summary>One view of the plan of «Actualizar»: which view its block gets, or none when it is erased (a level or a front that is gone).</summary>
    public sealed record PickTowerViewUpdate(int Index, PickTowerViewKey? Key)
    {
        public bool Erases => Key == null;
    }

    /// <summary>
    /// The plan of RACKTORREAPLICAR (D-38): whether it writes and, if not, why; the tower with its name, the design every view gets, and which
    /// view goes in each block of the drawing, in the order of the views it was given.
    /// </summary>
    public sealed record PickTowerUpdatePlan(bool CanWrite, string Reason, PickTowerRack Rack, string DesignJson, IReadOnlyList<PickTowerViewUpdate> Views)
    {
        public string Name => Rack?.Name;

        /// <summary>The levels whose plan is not in the drawing, when the tower has plans there (the update adds no view).</summary>
        public int MissingPlans { get; init; }

        /// <summary>The cuts (one per group of equal fronts) that no block of the drawing shows, when the tower has cuts there.</summary>
        public int MissingCuts { get; init; }

        /// <summary>The cuts of the drawing that are now like another one there: the update erases no view the tower still has.</summary>
        public int RepeatedCuts { get; init; }

        /// <summary>Lote 8 (I-76): the template the tower had in the drawing; the register keeps it if it lacks it, as with the one it has now.</summary>
        public DrawingCabeceraTemplate TemplateBefore { get; init; }

        /// <summary>Lote 9: the project the tower had in the drawing, with the items of its BOM and the fields this version does not know.</summary>
        internal RackProject Project { get; init; }

        public static PickTowerUpdatePlan Refused(string reason) => new PickTowerUpdatePlan(false, reason, null, null, Array.Empty<PickTowerViewUpdate>());

        /// <summary>Lote 8: the views the tower has in the drawing once the plan is written.</summary>
        public IReadOnlyList<PickTowerViewKey> Shown => Views.Where(view => !view.Erases).Select(view => view.Key.Value).Distinct().ToList();

        public int Redrawn => Views.Count(view => !view.Erases);

        public int Erased => Views.Count(view => view.Erases);
    }

    /// <summary>
    /// I-79 (Lote 5, decisions D-37 to D-40): the pure rules of reopening a tower in the page «Torre de picking» and of «Actualizar»; the
    /// commands RACKTORREABRIR and RACKTORREAPLICAR only call them, with the envelopes of the views of the tower in the drawing.
    /// </summary>
    public static class PickTowerEditRules
    {
        /// <summary>The read of «Editar aquí» of a tower; it only reads (no undo marker, no history), and RACKEDITAR runs it inside itself.</summary>
        public const string ReadCommand = "RACKTORREABRIR";

        /// <summary>«Actualizar»: redraws the tower in place; one «U» undoes it.</summary>
        public const string UpdateCommand = "RACKTORREAPLICAR";

        public const string NoReadText = "RACKTORREABRIR la usa la ventana RackCad: no hay ninguna lectura de torre pendiente.";

        public const string NoUpdateText = "RACKTORREAPLICAR la usa la ventana RackCad: no hay ninguna torre pendiente de escribir.";

        public const string OtherDrawingText = "La orden corrió en otro dibujo que el de la torre: no se hizo nada. Vuelve al dibujo de la torre e inténtalo de nuevo.";

        public const string GoneText = "La torre ya no está en el dibujo.";

        public const string NotATowerText = "El rack no es una torre de picking: esta página no lo abre.";

        public const string NothingToWriteText = "No hay una torre válida que escribir: corrígela en la página.";

        public const string NoSurvivorText = "Con estos cambios no quedaría ninguna vista de la torre en el dibujo: no se escribió nada.";

        /// <summary>Review of Lote 5: a view of the tower (or a layer it draws on) is locked; nothing was written.</summary>
        public const string LockedLayerText = "una vista de la torre, o una capa que usa, está bloqueada: desbloquéala y vuelve a intentarlo.";

        /// <summary>Review of Lote 5: the page changed while AutoCAD read a tower; the tower is not loaded over those changes.</summary>
        public const string ChangedWhileReadingText = "La página cambió mientras AutoCAD leía la torre: no se abrió, para no perder tus cambios.";

        public const string ReadingText = "Leyendo la torre en AutoCAD…";

        public const string UpdateWaitingText = "Esperando a que AutoCAD vuelva a dibujar la torre.";

        public const string UpdateTakenText = "AutoCAD está volviendo a dibujar la torre: espera su respuesta.";

        /// <summary>The views of a tower do not keep the same design (D-39, M-02 of the other editors).</summary>
        /// <summary>The views an «Actualizar» or an «Insertar vista…» erased.</summary>
        internal static string ErasedText(int count) =>
            count == 1 ? "una vista de un nivel o un frente que ya no tiene" : count + " vistas de niveles o frentes que ya no tiene";

        public static string DivergentText(string name) =>
            "Las vistas de " + TowerOf(name) + " no guardan los mismos datos: no se abre ni se escribe. Borra las vistas que sobren.";

        /// <summary>The page while a tower of the drawing is opened in it.</summary>
        public static string EditingText(string name) =>
            "Editando " + TowerOf(name) + " del dibujo. «Actualizar» la vuelve a dibujar en su lugar; «Insertar vista…» le agrega vistas.";

        /// <summary>The page has changes not written of the tower opened: it does not open another one over them (D-37).</summary>
        public static string UnwrittenText(string name) =>
            "La página tiene cambios sin escribir de " + TowerOf(name) + ": escríbelos con «Actualizar» o quítalos con «Descartar» antes de abrir otra.";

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
        /// words this version knows, all with the same design, a design this version reads. The tower opens with the name of the rack.
        /// </summary>
        public static PickTowerDesignRead AnswerForOpen(long requestId, string rackId, IReadOnlyList<RackEmbedDocument> views)
        {
            var reason = Check(rackId, views, out var name, out var project);
            return reason != null
                ? PickTowerDesignRead.Refused(requestId, rackId, name, reason)
                : new PickTowerDesignRead(requestId, rackId, true, name, project.PickTower with { Name = name }, null) { BomItems = project.BomItems };
        }

        /// <summary>
        /// The plan of RACKTORREAPLICAR (D-38): the same checks as the read; the name of the page (in blank, the one the tower has); every view
        /// of the drawing stays the view it is (the cut of that front, the plan of that level) with the new tower, and one the new tower lacks
        /// is erased, as long as another one stays. The design keeps the unknown fields of the first level of the one it replaces.
        /// </summary>
        public static PickTowerUpdatePlan PlanUpdate(PickTowerUpdateRequest request, IReadOnlyList<RackEmbedDocument> views) =>
            PlanUpdate(request?.RackId, request?.Rack, views);

        /// <summary>
        /// Lote 9: the plan a command writes: the one above and then, with the variables and the catalogue as they are NOW, that the numbers of the
        /// tower are in force (I-74) and that the calculated items of its BOM can be counted (I-77). With <paramref name="items"/>, every view gets
        /// them with the tower.
        /// </summary>
        public static PickTowerUpdatePlan PlanWrite(string rackId, PickTowerRack written, RackBomItemsWrite items, IReadOnlyList<RackEmbedDocument> views,
            ProjectVariablesReadResult registry, RackCatalog catalog)
        {
            var plan = PlanUpdate(rackId, written, views);
            if (!plan.CanWrite) return plan;
            if ((RackDoorRules.PickTowerWriteRefusal(plan.Rack, registry, catalog) ?? RackDoorRules.ItemsRefusal(plan.Project, items, registry, catalog)) is { } refusal)
                return PickTowerUpdatePlan.Refused(refusal);
            return items == null ? plan : plan with { DesignJson = PickTowerDesign.JsonOf(plan.Rack, plan.Project) };
        }

        public static PickTowerUpdatePlan PlanWrite(PickTowerUpdateRequest request, IReadOnlyList<RackEmbedDocument> views, ProjectVariablesReadResult registry, RackCatalog catalog) =>
            PlanWrite(request?.RackId, request?.Rack, request?.BomItems, views, registry, catalog);

        /// <summary>The same for a change of the variables of the drawing that moves the tower (I-74), which is no request of the page.</summary>
        public static PickTowerUpdatePlan PlanUpdate(string rackId, PickTowerRack written, IReadOnlyList<RackEmbedDocument> views)
        {
            if (written == null || !PickTowerRules.IsValid(written)) return PickTowerUpdatePlan.Refused(NothingToWriteText);
            var reason = Check(rackId, views, out var current, out var project);
            if (reason != null) return PickTowerUpdatePlan.Refused(reason);

            var rack = written with { Name = NameForUpdate(written.Name, current) };
            var keys = views.Select(view => PickTowerViewWords.KeyOf(view.View, view.Section)!.Value).ToList();
            var updates = keys.Select((key, i) => new PickTowerViewUpdate(i, PickTowerViews.Has(rack, key) ? key : null)).ToList();
            if (updates.All(update => update.Erases)) return PickTowerUpdatePlan.Refused(NoSurvivorText);

            // The tower shows plans (or cuts) and now has levels (or different fronts) without one: the answer says so (D-38: nothing is added).
            HashSet<int> Shown(PickTowerViewKind kind) => keys.Where(key => key.Kind == kind).Select(key => key.Number).ToHashSet();
            var plans = Shown(PickTowerViewKind.LevelPlan);
            var cuts = Shown(PickTowerViewKind.Section);
            var groups = PickTowerViews.CutsOf(rack);
            return new PickTowerUpdatePlan(true, null, rack, PickTowerDesign.JsonOf(rack, project), updates)
            {
                MissingPlans = plans.Count == 0 ? 0 : Enumerable.Range(1, rack.LevelCount).Count(level => !plans.Contains(level)),
                MissingCuts = cuts.Count == 0 ? 0 : groups.Count(fronts => !fronts.Any(cuts.Contains)),
                RepeatedCuts = groups.Sum(fronts => Math.Max(0, fronts.Count(cuts.Contains) - 1)),
                TemplateBefore = project.PickTower.CabeceraTemplate,
                Project = project,
            };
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
            var erased = plan.Erased == 0 ? string.Empty : ", y borró " + ErasedText(plan.Erased);
            var without = new List<string>();
            if (plan.MissingPlans > 0) without.Add(plan.MissingPlans == 1 ? "la planta de 1 nivel" : "la planta de " + plan.MissingPlans + " niveles");
            if (plan.MissingCuts > 0) without.Add(plan.MissingCuts == 1 ? "1 corte distinto" : plan.MissingCuts + " cortes distintos");
            var missing = without.Count == 0 ? string.Empty
                : " El dibujo no tiene " + string.Join(" ni ", without) + " de la torre como quedó: agrégalos con «Insertar vista…».";
            var repeated = plan.RepeatedCuts == 0 ? string.Empty
                : plan.RepeatedCuts == 1 ? " Un corte quedó igual a otro: si sobra, bórralo."
                : " " + plan.RepeatedCuts + " cortes quedaron iguales a otro: si sobran, bórralos.";
            return new PickTowerUpdated(requestId, rackId, true,
                "AutoCAD volvió a dibujar " + TowerOf(plan.Name) + " en su lugar: " + views + erased + "." + missing + repeated + " Un «U» lo deshace."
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
            if (views.Any(view => !string.Equals(view.Design, views[0].Design, StringComparison.Ordinal))) return DivergentText(name);

            try
            {
                project = PickTowerDesign.Read(views[0].Design);
            }
            catch (InvalidOperationException ex)
            {
                return "Los datos de " + TowerOf(name) + " no se leen: " + ex.Message;
            }

            // After the design: the cut of a tower of the first test versions has words this one does not know, and what it has to say is its version.
            if (views.Any(view => PickTowerViewWords.KeyOf(view.View, view.Section) == null))
            {
                project = null;
                return "Una vista de " + TowerOf(name) + " tiene un nombre de vista que esta versión no conoce: no se abre ni se escribe.";
            }

            if (name.Length == 0) name = (project.PickTower.Name ?? string.Empty).Trim();
            return null;
        }
    }
}
