using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>One view «Insertar vista…» offers for a Selectivo: its label, as «Insertar varias…» of the classic editor shows it, and its address.</summary>
    public sealed record SelectiveInsertOption(string Label, RackViewAddress Address);

    /// <summary>
    /// What RACKSELECTIVONUEVO decided before the dispatch of «Nuevo» runs (Selectivo E2): the views to insert, in their order, or why
    /// nothing is inserted. With links (I-74 Lote 03): the document to write and what it observes; <c>StaleDraft</c>, to open the draft again.
    /// </summary>
    public sealed record SelectiveNewRackPlan(bool CanInsert, IReadOnlyList<RackViewAddress> Views, string Reason,
        string SealedJson = null, SelectiveOpeningObservation Accredited = null, bool StaleDraft = false)
    {
        internal static SelectiveNewRackPlan Refused(string reason) => new SelectiveNewRackPlan(false, Array.Empty<RackViewAddress>(), reason);
    }

    /// <summary>The copy of a new Selectivo («Duplicar», «Volver a abrir»): its document, how it opens and what to say; or why there is none.</summary>
    public sealed record SelectiveCopyPlan(bool CanCopy, SelectivePalletDesignDocument Document, SelectiveDesignRead Read, string Notice, string Reason);

    /// <summary>
    /// The rules of «Insertar vista…» and of the new Selectivo of the RackCad window that need no AutoCAD (I-64 A-14, line D, Selectivo
    /// E2, part A), as the second delivery of Dinámico did them for RACKDINAMICOINSERTAR and RACKDINAMICONUEVO: the views offered, which
    /// of the chosen ones the rack can draw, what RACKSELECTIVONUEVO decides before the dispatch of «Nuevo» (<see cref="PlanNewRack"/>),
    /// and the answers of RACKSELECTIVOINSERTAR and RACKSELECTIVONUEVO (the SAME wording as the door of Dinámico, so the two systems
    /// answer alike).
    /// </summary>
    public static class SelectiveDoorInsertion
    {
        /// <summary>
        /// The views «Insertar vista…» offers for a Selectivo, in the order of «Insertar varias…» of the classic editor
        /// (<c>RackSelectiveWindow.InsertBatch_Click</c>): a frontal per fondo, a lateral cut per post that has one, and the plan.
        /// </summary>
        public static IReadOnlyList<SelectiveInsertOption> ViewOptions(SelectiveRackSystem system, RackCatalog catalog)
        {
            var options = new List<SelectiveInsertOption>();
            var fondos = SelectiveDepthLayout.Count(system);
            for (var i = 0; i < fondos; i++)
                options.Add(new SelectiveInsertOption("Frontal · fondo " + (i + 1), RackViewAddress.Fondo(i)));
            if (system != null)
            {
                foreach (var cut in new SelectiveLateralBuilder().Cortes(system, catalog))
                    options.Add(new SelectiveInsertOption("Lateral · poste " + (cut.PostIndex + 1), RackViewAddress.Post(cut.PostIndex)));
            }

            options.Add(new SelectiveInsertOption("Planta", RackViewAddress.Whole(DimensionViewKind.Planta)));
            return options;
        }

        /// <summary>
        /// The chosen views the rack can draw, in their order and without repeats, with the availability rule the drawing uses
        /// (<see cref="SelectiveViewAvailabilityFacts"/>): a fondo the rack has, a post with a cut, the plan. A view the window cannot
        /// offer any more (the draft lost a fondo or a cut after the choice) is left out, so AutoCAD never prepares one it cannot draw.
        /// </summary>
        public static IReadOnlyList<RackViewAddress> DrawableViews(IReadOnlyList<RackViewAddress> chosen, SelectiveRackSystem system, RackCatalog catalog)
        {
            if (chosen == null || chosen.Count == 0) return Array.Empty<RackViewAddress>();
            var posts = system == null
                ? Enumerable.Empty<int>()
                : new SelectiveLateralBuilder().Cortes(system, catalog).Select(cut => cut.PostIndex);
            var facts = new SelectiveViewAvailabilityFacts(SelectiveDepthLayout.Count(system), posts);
            var result = new List<RackViewAddress>();
            foreach (var view in chosen)
            {
                if (facts.Contains(view) && !result.Contains(view)) result.Add(view);
            }

            return result;
        }

        /// <summary>The answer of RACKSELECTIVOINSERTAR: the same as RACKDINAMICOINSERTAR (<see cref="RackDoorRules.AnswerForInsert"/>).</summary>
        public static RackDesignWritten AnswerForInsert(long requestId, string rackId, int redrawn, int erased, int inserted)
            => RackDoorRules.AnswerForInsert(requestId, rackId, redrawn, erased, inserted);

        /// <summary>The answer of RACKSELECTIVONUEVO: the same as RACKDINAMICONUEVO (<see cref="RackDoorRules.AnswerForNewRack"/>).</summary>
        public static RackDesignWritten AnswerForNewRack(long requestId, string rackId, int placed, string name)
            => RackDoorRules.AnswerForNewRack(requestId, rackId, placed, name);

        /// <summary>
        /// Why a write of the window cannot insert, or null when it can: an insertion needs at least one view; a new rack needs a draft
        /// and an identity given by the window. An update (no views, not new) always passes.
        /// </summary>
        public static string RefusalOf(SelectiveDoorWrite write)
        {
            if (write == null || write.Design == null) return "No hay un borrador válido que insertar.";
            if (write.NewRack && !write.Inserts) return "Elige al menos una vista para insertar el rack nuevo.";
            if (write.NewRack && string.IsNullOrWhiteSpace(write.RackId)) return "El rack nuevo no tiene identidad: no se insertó nada.";
            return null;
        }

        /// <summary>The refusal of RACKSELECTIVONUEVO when the identity the window gave the new rack is already in the drawing (the text of Dinámico).</summary>
        public const string IdentityInDrawingText = "Ya hay un rack con esa identidad en el dibujo: no se insertó nada.";

        /// <summary>
        /// The refusal of RACKSELECTIVONUEVO when a linked property of the new rack is not literal (a holgura or the post peralte, bound to a
        /// project variable or governed by a formula): the dispatch of «Nuevo» writes the authored document from the design alone (as the
        /// classic editor opened from RACKNUEVO, which offers no binding), so the binding would be lost without a word. I-74 (Proposal V5
        /// §6.1 R0): the text is neutral, it names no property.
        /// </summary>
        public const string LinkedNewRackText =
            "El Selectivo nuevo tiene una propiedad vinculada a una variable del proyecto o a una fórmula, y un rack nuevo se inserta sin "
            + "vínculos: no se insertó nada.";

        /// <summary>
        /// What RACKSELECTIVONUEVO decides before it hands the new Selectivo to the dispatch of «Nuevo» (<c>RackMenuCommands.DispatchInsertion</c>,
        /// the one the classic editor opened from RACKNUEVO uses), from the write the window sent, whether the drawing already holds a rack
        /// with its identity, and the catalog AutoCAD draws with. Nothing is inserted when: there is no draft (design and system); the write
        /// is not the one of a new rack; <see cref="RefusalOf"/> refuses it (no view, no identity); the identity is already in the drawing (the
        /// rack would be a copy of another one); a linked property is not literal (<see cref="LinkedNewRackText"/>); or none of the chosen views
        /// can be drawn with the draft (<see cref="DrawableViews"/>, the same facts the dispatch prepares them with). Otherwise the views to
        /// insert are the drawable ones, in their order and without repeats.
        /// </summary>
        public static SelectiveNewRackPlan PlanNewRack(SelectiveDoorWrite write, bool identityInDrawing, RackCatalog catalog,
            ProjectVariablesReadResult registry = null, string name = null)
        {
            if (write?.Design == null || write.System == null) return SelectiveNewRackPlan.Refused("No hay un borrador válido que insertar.");
            if (!write.NewRack) return SelectiveNewRackPlan.Refused("La petición no es la de un rack nuevo: no se insertó nada.");

            var refusal = RefusalOf(write);
            if (refusal != null) return SelectiveNewRackPlan.Refused(refusal);
            if (identityInDrawing) return SelectiveNewRackPlan.Refused(IdentityInDrawingText);

            foreach (var pair in write.LinkedPropertyFinalStates ?? new Dictionary<PropertyId, LinkedPropertyEditState>())
            {
                if (pair.Value != null && pair.Value.Source.Kind != LinkedPropertySourceKind.Literal)
                    return SelectiveNewRackPlan.Refused(LinkedNewRackText);
            }

            var views = DrawableViews(write.InsertViews, write.System, catalog);
            if (views.Count == 0)
                return SelectiveNewRackPlan.Refused("Ninguna de las vistas elegidas se puede dibujar con el borrador: no se insertó nada.");

            return new SelectiveNewRackPlan(true, views, null);
        }

        internal static SelectiveNewRackPlan PlanNewRack(SelectiveDoorWrite write, bool identityInDrawing, SelectiveLinkedContext context,
            ProjectVariablesReadResult registry, string name)
            => PlanNewRack(write, identityInDrawing, context.Products, registry, name);

        /// <summary>Whether the new rack goes to the drawing with links.</summary>
        public static bool IsLinked(SelectiveDoorWrite write) => false;

        /// <summary>The answer to an insertion whose links changed of value while it was placed: it says so, and which ones.</summary>
        public static RackDesignWritten WithMovedValue(RackDesignWritten answer, SelectiveNewRackPlan plan, ProjectVariablesReadResult registry,
            SelectiveLinkedContext context) => answer;

        /// <summary>
        /// The copy of a new Selectivo with that identity and name (null: none), from what its draft holds (I-74 Lote 03, Proposal V3 §6.4): its
        /// document with the values in force, which the new editor carries. Without links it needs no register (CD-L03-92). Nothing is
        /// adopted before the guard, where each side has its own products (AR-L03-25); a notice never stops the copy (CD-L03-82).
        /// </summary>
        public static SelectiveCopyPlan PlanCopy(SelectiveDraftSnapshot original, string rackId, string name, ProjectVariablesReadResult registry,
            SelectiveLinkedContext context)
        {
            static SelectiveCopyPlan Refused(string reason) => new SelectiveCopyPlan(false, null, null, null, reason);
            if (!SelectiveSplitFitGuard.HasCatalog(context.Products)) return Refused(SelectiveSplitFitGuard.MissingCatalogText);
            if (original.Products != null && !SelectiveSplitFitGuard.HasCatalog(original.Products))
                return Refused(RackDoorRules.UnmeasuredFitText("el borrador se resolvió sin catálogo de productos"));

            var finals = original.LinkedPropertyFinalStates;
            var reconciled = ReconcileNew(original.Carrier, original.Design, finals, HasLinks(finals) ? registry : ProjectVariablesReadResult.Absent(),
                rackId, name, context);
            if (!reconciled.IsSuccess) return Refused(reconciled.Error);

            SelectiveDesignRead read = null;
            if (UsableProjectVariablesRegistry.Accredit(registry).IsUsable)
            {
                read = RackDoorRules.AnswerForSelectiveOpen(0, rackId, RackEmbedDocument.KindSelective,
                    new SelectivePalletDesignStore().Serialize(reconciled.Authored), registry, context);
                if (!read.Opens) return Refused(read.Reason);
            }

            // The rows that name the posts change the cabeceras of the system they get: they get one of their own.
            SelectiveRackSystem Resolved() => RackDoorRules.ResolveCopy(reconciled.Effective, context.Products);
            string PostOf(int key) => SelectiveSafetyRows.Build(Resolved(), context.Products).FirstOrDefault(row => row.DeflectorKey == key)?.Post;

            var before = new SelectiveChangeState(original.Design, original.System, Products: original.Products);
            SelectiveChangeState after;
            IReadOnlyList<SelectiveChangeFinding> broken;
            try
            {
                after = new SelectiveChangeState(reconciled.Effective, Resolved(), DeflectorPost: PostOf);
                broken = SelectiveChangeReview.Blocks(before, after, context);
            }
            catch (Exception ex)
            {
                return Refused(RackDoorRules.UnmeasuredFitText(ex.Message));
            }

            if (broken.Count > 0)
                return Refused(string.Join(" ", broken.Select(split => "El medio frente de " + split.Place + " dejaría de caber. " + split.Text)));

            var notices = new List<string>();
            foreach (var row in context.Properties.Ordered())
            {
                var (then, now) = (SelectiveLinkedValues.Value(row, original.Design, context), SelectiveLinkedValues.Value(row, reconciled.Effective, context));
                if (then != now) notices.Add(TitleOf(row.PropertyId) + " pasó de " + Num(then) + " a " + Num(now) + " in.");
            }

            notices.Add(SelectiveChangeReview.Contained(() => SelectiveChangeReview.Of(before, after, context).NoticeText()));
            var notice = string.Join(" ", notices.Where(text => !string.IsNullOrEmpty(text)));
            return new SelectiveCopyPlan(true, reconciled.Authored, read, notice.Length == 0 ? null : notice, null);
        }

        private static bool HasLinks(IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> finals)
            => finals != null && finals.Values.Any(state => state != null && state.Source.Kind != LinkedPropertySourceKind.Literal);

        // The document of a rack that is not in the drawing, over the one its draft carries. For the reconciler a null name is the one of the
        // carrier; here it is none.
        private static LinkedPropertyReconciliation ReconcileNew(SelectivePalletDesignDocument carrier, SelectivePalletDesign design,
            IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> finals, ProjectVariablesReadResult registry, string rackId, string name,
            SelectiveLinkedContext context)
        {
            var reconciled = LinkedPropertyReconciler.Reconcile(carrier ?? SelectivePalletDesignDocument.From(design, rackId, name), design, finals,
                registry, rackId, name ?? string.Empty, context);
            if (reconciled.IsSuccess) reconciled.Authored.Name = name;
            return reconciled;
        }

        private static string TitleOf(PropertyId property) => "«" + (SelectiveLinkedPropertyLabels.Title(property) ?? property.ToString()) + "»";

        private static string Num(double? value) => value?.ToString("0.######", CultureInfo.InvariantCulture);
    }
}
