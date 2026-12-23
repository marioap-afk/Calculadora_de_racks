using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.BomItems;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Cantilever;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.FlowBed;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Cantilever;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>The window asks AutoCAD to read the design of ONE rack of the drawing of the session; the number ties the answer to this request.</summary>
    public sealed record RackDoorRequest(long RequestId, SessionId Session, string RackId);

    /// <summary>
    /// The window asks AutoCAD to redraw ONE rack of the drawing of the session with a draft. The design and the system are COPIES taken when
    /// the request was made, so nothing the user does afterwards reaches what AutoCAD writes; the name is already trimmed, as the classic
    /// editor sends it. With <paramref name="InsertViews"/> («Insertar vista…», step 4 of Dinámico; decision 10 of the prototype) AutoCAD
    /// first writes the draft in the views that exist and then inserts those views as linked copies of the rack (the same identity);
    /// without them it only updates. With <paramref name="NewRack"/> (a new Dinámico made in the window, step 4) the rack is not in the
    /// drawing yet: AutoCAD inserts it with those views, with the identity the window gave it and the automatic name of I-60.
    /// T6 lib: <paramref name="SourceDesignJson"/> is the design of the library a new rack was opened from, as the JSON of its
    /// <see cref="RackProject"/> (<see cref="RackLibrarySourceDesign"/>); in <see cref="CamaDoorWrite"/> the same member carries a
    /// <see cref="FlowBedDocument"/>.
    /// </summary>
    public sealed record RackDoorWrite(long RequestId, SessionId Session, string RackId, string Name, DynamicRackDesign Design, DynamicRackSystem System,
        IReadOnlyList<RackViewAddress> InsertViews = null, bool NewRack = false, RackPropertiesWrite Properties = null, // T4 va: Properties (VA-07)
        string SourceDesignJson = null) // T6 lib (UT-S10)
    {
        /// <summary>The write also inserts views.</summary>
        public bool Inserts => InsertViews != null && InsertViews.Count > 0;

        /// <summary>The calculated items of the BOM the tab «Partidas del BOM» leaves in the rack (I-77-L02, ADR-0063); null when it changed none.</summary>
        public RackBomItemsWrite BomItems { get; init; }

        /// <summary>I-90 (V11): how AutoCAD places the views to insert; <see cref="RackCad.Application.Views.Placement.RackViewPlacementMode.Manual"/> (a point each) by default.</summary>
        public RackCad.Application.Views.Placement.RackViewPlacementMode Placement { get; init; }
    }

    /// <summary>What AutoCAD read of ONE rack for the RackCad window, for the request of that number: its persisted design, or why there is none.</summary>
    public sealed record RackDesignRead(long RequestId, string RackId, bool Found, string Kind, string Name, string DesignJson, string Reason,
        RackPropertiesRead Properties = null) // T4 va: the tab «Propiedades» (VA-07)
    {
        /// <summary>I-76: the templates of the drawing a Dinámico or a Push Back can choose; null when the read did not bring them.</summary>
        public IReadOnlyList<DrawingCabeceraTemplate> Templates { get; init; }

        /// <summary>I-74 Lote 15: the variables of the drawing, for the fields of a Dinámico; null when the read did not bring them.</summary>
        public ProjectVariablesReadResult Variables { get; init; }
    }

    /// <summary>
    /// What AutoCAD answered when it wrote the draft of a rack, for the request of that number: whether it wrote it and what it said; for a
    /// new rack, the name the drawing gave it (the automatic one of I-60 when it had none). <paramref name="Confirmed"/> (I-74, Selectivo
    /// only): the read of the rack as the drawing holds it after the write, bound to what this request persisted
    /// (<see cref="RackDoorRules.ConfirmSelectiveWrite"/>, <see cref="RackDoorRules.ConfirmSelectiveInsertion"/>); null when the write
    /// could not be confirmed, and then the window renews nothing. <paramref name="StaleDraft"/>: its values or products are no longer in force.
    /// </summary>
    public sealed record RackDesignWritten(long RequestId, string RackId, bool Written, string Message, string Name = null,
        string PropertiesError = null, RackPropertiesRead Properties = null, // T4 va: the properties of the rack after the write (VA-07)
        SelectiveDesignRead Confirmed = null, bool StaleDraft = false); // I-74: the confirmed read of a Selectivo (Proposal V5 §6.3)

    /// <summary>
    /// The door of the RackCad window to ONE rack of the drawing (I-64 A-14, line D): reading its design to edit it in the window, and
    /// writing the draft back. Both run as AutoCAD commands in the document's own command context, and the palette never locks the
    /// document for them; the focus goes back to the drawing once the command is handed over. Each request carries a number and the session
    /// it was made for: an answer is for that request only, a command that runs in another drawing than the one that was active at the
    /// request does nothing, and a request the window stopped waiting for (<see cref="Abandon"/>) does nothing when its command runs. The answers arrive later (or, if AutoCAD runs
    /// the command at once, during the call), through the events, on the thread of AutoCAD.
    /// </summary>
    public interface IRackCadRackDoorPort
    {
        /// <summary>Asks AutoCAD to read the design of the rack; the answer arrives with <see cref="DesignRead"/>.</summary>
        RackCadClassicResult RequestDesign(RackDoorRequest request);

        /// <summary>
        /// Asks AutoCAD to write the draft: an update, an update that then inserts views («Insertar vista…»), or the insertion of a new
        /// rack (see <see cref="RackDoorWrite"/>); the answer arrives with <see cref="DesignWritten"/>.
        /// </summary>
        RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write);

        /// <summary>The window stopped waiting for the request: if its command has not run yet, it will do nothing when it runs.</summary>
        void Abandon(long requestId);

        event System.Action<RackDesignRead> DesignRead;

        event System.Action<RackDesignWritten> DesignWritten;

        /// <summary>
        /// The command of a write took its request (I-02 of the fifth review): its answer will come, also when AutoCAD waits for the user
        /// first (placing views). From then on the window keeps waiting: abandoning it would no longer stop what the command writes.
        /// </summary>
        event System.Action<long> RequestStarted;
    }

    /// <summary>
    /// The window asks AutoCAD to redraw ONE Selectivo of the drawing of the session with its draft (I-64 A-14, line D, Selectivo E1-A): only
    /// an update, as «Actualizar» of RACKEDITAR. The design and the system are COPIES taken when the request was made and the name is
    /// already trimmed; <paramref name="LinkedPropertyFinalStates"/> is the final state of every linked property (a linked holgura as it was
    /// read), which AutoCAD reconciles onto the authored document of the drawing so a binding nobody touched is kept.
    /// <paramref name="Opening"/> (I-74, Proposal V5 §6.1) is what the window observed when it opened the rack, carried untouched from the
    /// read through the draft; null for a new rack, which brings its document (<paramref name="Carrier"/>) and the products it was measured with.
    /// </summary>
    public sealed record SelectiveDoorWrite(
        long RequestId,
        SessionId Session,
        string RackId,
        string Name,
        SelectivePalletDesign Design,
        SelectiveRackSystem System,
        IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> LinkedPropertyFinalStates,
        IReadOnlyList<RackViewAddress> InsertViews = null,
        bool NewRack = false,
        RackPropertiesWrite Properties = null, // T4 va: the tab «Propiedades» (VA-07)
        SelectiveOpeningObservation Opening = null, // I-74: the observation of the opening (Proposal V5 §6.1)
        SelectivePalletDesignDocument Carrier = null, RackCatalog Products = null)
    {
        /// <summary>
        /// Selectivo E2, part A: the write also inserts views (RACKSELECTIVOINSERTAR, «Insertar vista…»: first the draft in the views that
        /// exist, then the new ones as linked copies), or, with <see cref="NewRack"/>, inserts a new Selectivo with them (RACKSELECTIVONUEVO:
        /// the rack is not in the drawing yet; it takes the identity the window gave it and, with a blank name, the automatic one of I-60).
        /// </summary>
        public bool Inserts => InsertViews != null && InsertViews.Count > 0;

        /// <summary>The calculated items of the BOM the tab «Partidas del BOM» leaves in the rack (I-77); null when it changed none.</summary>
        public RackBomItemsWrite BomItems { get; init; }

        /// <summary>I-90 (V11): how AutoCAD places the views to insert; <see cref="RackCad.Application.Views.Placement.RackViewPlacementMode.Manual"/> (a point each) by default.</summary>
        public RackCad.Application.Views.Placement.RackViewPlacementMode Placement { get; init; }
    }

    /// <summary>
    /// What AutoCAD read of ONE Selectivo for the RackCad window, for the request of that number: what RACKEDITAR decides before its
    /// window exists. When it opens: the EFFECTIVE design (the value in force of every linked property) as the JSON of its document, the
    /// committed state of every linked property (its literal is the authored one, frozen behind a binding) and, for display only, the
    /// names of the variables that govern them. When it does not: why (a broken reference, a register that cannot be read, another kind),
    /// exactly as RACKEDITAR refuses to open. <paramref name="DimensionStyles"/> are the dimension
    /// styles of the drawing, as RACKEDITAR gives them to its list (S-27, M-10 of the review of the entrega 1); null when they were not
    /// read, so the callers that do not send them keep working. I-74 (Proposal V5 §§4, 6.1): <paramref name="Opening"/> is the observation
    /// of this opening (<see cref="SelectiveOpeningObservation.Observe"/>). I-74 Lote 02 (Proposal V3 §4.1): <paramref name="LinkedOptions"/>
    /// the options and the authoring context of each linkable property, by <see cref="PropertyId"/>, from the same accreditation of the
    /// register; both null when the read does not carry them.
    /// </summary>
    public sealed record SelectiveDesignRead(
        long RequestId,
        string RackId,
        bool Opens,
        string Kind,
        string Name,
        string EffectiveDesignJson,
        IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> LinkedPropertyStates,
        IReadOnlyDictionary<PropertyId, string> LinkedVariableNames,
        string Reason,
        IReadOnlyList<string> DimensionStyles = null,
        RackPropertiesRead Properties = null, // T4 va: the tab «Propiedades» (VA-07)
        SelectiveOpeningObservation Opening = null, // I-74: the observation of the opening (Proposal V5 §6.1)
        IReadOnlyDictionary<PropertyId, LinkedPropertyOptionsResult> LinkedOptions = null, // I-74 Lote 02: the options, by property (V3 §4.1)
        IReadOnlyList<DrawingCabeceraTemplate> Templates = null) // I-76: the cabecera templates of the drawing
    {
        /// <summary>I-76: the frente and level templates of the drawing; null when the read did not bring them.</summary>
        public IReadOnlyList<DrawingSystemTemplate> SystemTemplates { get; init; }

        /// <summary>The calculated items of the BOM of the rack, as it holds them (I-77, ADR-0063); null when it has none.</summary>
        public IReadOnlyList<BomItemDocument> BomItems { get; init; }

        /// <summary>The variables of the drawing this read was made with: what the formulas of those items are typed and counted with (I-77).</summary>
        public ProjectVariablesReadResult Variables { get; init; }

        /// <summary>A read that does not open the editor, with its reason.</summary>
        public static SelectiveDesignRead Refused(long requestId, string rackId, string kind, string name, string reason)
            => new SelectiveDesignRead(requestId, rackId, false, kind, name, null, null, null, reason);

        /// <summary>True when a project variable or a formula governs that property (read only in the window, decision 12).</summary>
        public bool IsLinked(PropertyId property)
            => LinkedPropertyStates != null && LinkedPropertyStates.TryGetValue(property, out var state) && state != null
               && state.Source.Kind != LinkedPropertySourceKind.Literal;

        /// <summary>The effective design to load in the draft (a fresh object); null when the read does not open or the JSON is not one.</summary>
        public SelectivePalletDesign EffectiveDesign()
        {
            if (!Opens || string.IsNullOrWhiteSpace(EffectiveDesignJson)) return null;
            try
            {
                return new SelectivePalletDesignStore().Deserialize(EffectiveDesignJson)?.ToDomain();
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }
    }

    /// <summary>What RACKSELECTIVOAPLICAR decided before drawing: the authored document of the drawing now, or why nothing is written.</summary>
    public sealed record SelectiveApplyPlan(bool CanWrite, SelectivePalletDesignDocument Saved, string Reason);

    /// <summary>
    /// What a drawing half of a Selectivo (the «Actualizar» and «Insertar» halves of RACKEDITAR, shared with the window) reports to the
    /// adapter that called it, beside its unchanged answer (I-74, Proposal V5 §6.3): the authored JSON it serialized and persisted, and
    /// whether the redraw of the views that existed was confirmed as measured by the half (never inferred). The adapter passes one, the
    /// half fills it; a caller that passes none (RACKEDITAR) gets the same behaviour as before.
    /// </summary>
    public sealed class SelectiveWriteReport
    {
        /// <summary>The authored document the half serialized and wrote; null while it wrote none.</summary>
        public string PersistedJson { get; set; }

        /// <summary>True only when the half measured that the redraw of the existing views was confirmed.</summary>
        public bool RedrawConfirmed { get; set; }
    }

    /// <summary>
    /// The door of the RackCad window to ONE Selectivo of the drawing (I-64 A-14, line D, Selectivo E1-A), with the same numbering, the same
    /// other-drawing check, the same «Dejar de esperar» (<see cref="IRackCadRackDoorPort.Abandon"/>) and the same
    /// <see cref="IRackCadRackDoorPort.RequestStarted"/> as the door of Dinámico it extends. The write answers with
    /// <see cref="IRackCadRackDoorPort.DesignWritten"/>.
    /// </summary>
    public interface IRackCadSelectiveDoorPort : IRackCadRackDoorPort
    {
        /// <summary>Asks AutoCAD to read the Selectivo (RACKSELECTIVOABRIR); the answer arrives with <see cref="SelectiveRead"/>.</summary>
        RackCadClassicResult RequestSelectiveDesign(RackDoorRequest request);

        /// <summary>
        /// Asks AutoCAD to redraw the Selectivo with the draft (RACKSELECTIVOAPLICAR), to redraw it and then insert views
        /// (RACKSELECTIVOINSERTAR) or to insert a new Selectivo (RACKSELECTIVONUEVO), as <see cref="SelectiveDoorWrite"/> says; the answer
        /// arrives with <see cref="IRackCadRackDoorPort.DesignWritten"/>.
        /// </summary>
        RackCadClassicResult RequestSelectiveUpdate(SelectiveDoorWrite write);

        event System.Action<SelectiveDesignRead> SelectiveRead;
    }

    /// <summary>The rules of the door that need no AutoCAD, so they are tested where AutoCAD is not.</summary>
    public static class RackDoorRules
    {
        /// <summary>
        /// The answer of RACKDINAMICOAPLICAR from what the drawing half of RACKEDITAR did (I-08 of the third review): «written» only when
        /// at least one view was redrawn. Otherwise the draft stays not written, and the answer says whether views were erased. Declared
        /// (M-28 of the fourth review): a write where one view is redrawn and another fails counts as written, as it does for RACKEDITAR.
        /// </summary>
        public static RackDesignWritten AnswerForApply(long requestId, string rackId, int redrawn, int erased)
        {
            if (redrawn > 0)
            {
                var text = "AutoCAD redibujó " + Count(redrawn, "vista", "vistas") + " del rack con el borrador";
                if (erased > 0) text += " y borró " + Count(erased, "vista que ya no existe", "vistas que ya no existen");
                return new RackDesignWritten(requestId, rackId, true, text + "; la línea de órdenes da el recuento por tipo de vista.");
            }

            if (erased > 0)
            {
                return new RackDesignWritten(requestId, rackId, false,
                    "AutoCAD no redibujó ninguna vista del rack, pero borró " + Count(erased, "vista que ya no existe", "vistas que ya no existen")
                    + ": revisa el dibujo y la línea de órdenes. El borrador sigue sin escribir.");
            }

            return new RackDesignWritten(requestId, rackId, false,
                "AutoCAD no redibujó ninguna vista del rack, así que el borrador sigue sin escribir. Revisa la línea de órdenes de AutoCAD.");
        }

        /// <summary>
        /// The answer of RACKDINAMICOINSERTAR («Insertar vista…»): the draft is written when the views that exist were redrawn with it, as
        /// for RACKDINAMICOAPLICAR; then the answer says how many new views were inserted (none when the placement was cancelled). When no
        /// view was redrawn the draft stays not written, even if a view was inserted, so «Actualizar» can still write it in all of them; except
        /// when every view that existed was obsolete and was erased after the new ones were placed (T6 b1): then the new views are the rack.
        /// </summary>
        public static RackDesignWritten AnswerForInsert(long requestId, string rackId, int redrawn, int erased, int inserted)
        {
            // T6 b1 (review of dc0ada4c, scenario B): every view that existed was obsolete with the change and was erased after the new
            // ones were placed (RackInsertRedrawOutcome.ErasesStaleAfterPlacement). The new views carry the draft and no other view is left,
            // so the draft is written. With the redraw gate of T6 b1 the queue places nothing when a view that remains was not redrawn, so
            // no view redrawn, views erased and views inserted can only be this case.
            if (redrawn <= 0 && erased > 0 && inserted > 0)
            {
                return new RackDesignWritten(requestId, rackId, true,
                    "AutoCAD insertó " + Count(inserted, "vista nueva", "vistas nuevas") + " con el borrador y borró "
                    + Count(erased, "vista que ya no existe", "vistas que ya no existen") + " con el cambio.");
            }

            var applied = AnswerForApply(requestId, rackId, redrawn, erased);
            if (!applied.Written)
            {
                return inserted > 0
                    ? new RackDesignWritten(requestId, rackId, false,
                        "AutoCAD insertó " + Count(inserted, "vista nueva", "vistas nuevas") + ", pero no redibujó las vistas que ya había, así que el "
                        + "borrador sigue sin escribir: usa «Actualizar» y revisa la línea de órdenes de AutoCAD.")
                    : applied;
            }

            var text = "AutoCAD redibujó " + Count(redrawn, "vista", "vistas") + " del rack con el borrador";
            if (erased > 0) text += ", borró " + Count(erased, "vista que ya no existe", "vistas que ya no existen");
            text += inserted > 0
                ? " e insertó " + Count(inserted, "vista nueva", "vistas nuevas") + "."
                : ", pero no insertó ninguna vista nueva: se canceló la colocación o no se pudo preparar. Revisa la línea de órdenes de AutoCAD.";
            return new RackDesignWritten(requestId, rackId, true, text);
        }

        /// <summary>
        /// The answer of RACKDINAMICONUEVO (a new Dinámico of the window): written when at least one view of the new rack was placed, with the
        /// name the drawing gave it; otherwise the draft stays in the window, not written.
        /// </summary>
        public static RackDesignWritten AnswerForNewRack(long requestId, string rackId, int placed, string name)
        {
            if (placed > 0)
            {
                var named = string.IsNullOrWhiteSpace(name) ? "el rack nuevo" : "el rack nuevo «" + name.Trim() + "»";
                return new RackDesignWritten(requestId, rackId, true,
                    "AutoCAD insertó " + named + " con " + Count(placed, "vista", "vistas") + ". Para seguir editándolo aquí, vuelve a leer la lista y ábrelo.",
                    string.IsNullOrWhiteSpace(name) ? null : name.Trim());
            }

            return new RackDesignWritten(requestId, rackId, false,
                "AutoCAD no insertó el rack nuevo: se canceló la colocación o no se pudo preparar. El borrador sigue en la ventana; revisa la línea de órdenes de AutoCAD.");
        }

        /// <summary>
        /// The answer of RACKCABECERANUEVO (I-85): the one of <see cref="AnswerForNewRack"/> when a view was placed; when none was, it names
        /// the cabecera, whether or not its draft has a name (the command knows no name then).
        /// </summary>
        public static RackDesignWritten AnswerForNewCabecera(long requestId, string rackId, int placed, string name)
            => placed > 0
                ? AnswerForNewRack(requestId, rackId, placed, name)
                : new RackDesignWritten(requestId, rackId, false,
                    "AutoCAD no insertó la cabecera nueva: se canceló la colocación o no se pudo preparar. El borrador sigue en la ventana; revisa la línea de órdenes de AutoCAD.");

        /// <summary>
        /// Why a Dinámico of the window is not written now, or null (I-74 Lote 15, ADR-0064): the variables of the drawing are read again when
        /// the command runs, and they must still give the numbers of the draft. The window is not modal, so they may have changed since the
        /// rack was opened. A rack with no field governed by a variable is never refused here.
        /// </summary>
        public static string DynamicWriteRefusal(DynamicRackDesign design, ProjectVariablesReadResult registry, RackCatalog catalog, bool newRack = false)
            => WriteRefusal(DynamicEffectiveDesign.Resolve(design, registry, catalog), newRack);

        /// <summary>The same for a Push Back (I-74 Lote 17).</summary>
        public static string PushBackWriteRefusal(PushBackDesign design, ProjectVariablesReadResult registry, RackCatalog catalog, bool newRack = false)
            => WriteRefusal(PushBackEffectiveDesign.Resolve(design, registry, catalog), newRack);

        /// <summary>The same for a Cantilever (I-74 Lote 20).</summary>
        public static string CantileverWriteRefusal(CantileverLineDesign design, ProjectVariablesReadResult registry, bool newRack = false)
            => WriteRefusal(CantileverEffectiveDesign.Resolve(design, registry), newRack);

        /// <summary>
        /// Why a Cantilever of the drawing is not handed to another program now, or null (I-74 Lote 20): what is exported is what is drawn, and its
        /// variables must still give it.
        /// </summary>
        public static string CantileverExportRefusal(CantileverLineDesign design, ProjectVariablesReadResult registry)
        {
            var now = CantileverEffectiveDesign.Resolve(design, registry);
            return !now.IsSuccess ? UpdateAllText.Sentence(now.Error) + " No se exportó nada."
                : now.Changed ? MovedText(now) + " y el dibujo tiene los de antes: no se exportó nada. Actualiza el rack y vuelve a exportarlo." : null;
        }

        /// <summary><see cref="DynamicWriteRefusal"/> for a loose cama (I-74 Lote 20).</summary>
        public static string CamaWriteRefusal(FlowBedConfiguration design, ProjectVariablesReadResult registry, RackCatalog catalog, bool newRack = false)
            => WriteRefusal(CamaEffectiveDesign.Resolve(design, registry, catalog), newRack);

        /// <summary><see cref="DynamicWriteRefusal"/> for a picking tower (I-79 Lote 8).</summary>
        public static string PickTowerWriteRefusal(PickTowerRack design, ProjectVariablesReadResult registry, RackCatalog catalog, bool newRack = false)
            => WriteRefusal(PickTowerEffectiveDesign.Resolve(design, registry, catalog), newRack);

        /// <summary><see cref="DynamicWriteRefusal"/> for a loose cabecera (I-74 Lote 20).</summary>
        public static string CabeceraWriteRefusal(RackFrameConfiguration design, ProjectVariablesReadResult registry, RackCatalog catalog, bool newRack = false)
            => WriteRefusal(CabeceraEffectiveDesign.Resolve(design, registry, catalog), newRack);

        /// <summary>
        /// Why the calculated items of a write do not go into a Dinámico, a Push Back or a Cantilever of the drawing, or null (I-77-L02,
        /// ADR-0063), by the rule of a Selectivo; <paramref name="project"/>, the one the rack is written with, then has them for every view.
        /// </summary>
        public static string ItemsRefusal(RackProject project, RackBomItemsWrite write, ProjectVariablesReadResult registry, RackCatalog catalog)
        {
            if (BomItemsDraft.Refusal(project?.SourceDocument?.BomItems, write, registry, BomPieces.Of(catalog)) is { } items)
                return items + " No se escribió nada." + ReopenText;
            if (write != null) project?.WithBomItems(write.Items);
            return null;
        }

        /// <summary>The same for a rack that is not in the drawing yet: its items are judged whole, and the draft is the one to correct.</summary>
        public static string NewRackItemsRefusal(RackBomItemsWrite write, ProjectVariablesReadResult registry, RackCatalog catalog)
            => BomItemsDraft.Missing(write?.Items, registry, pieces: BomPieces.Of(catalog)) is { } items
                ? items + " Pulsa «Volver a abrir» y corrígela en «Partidas del BOM»." : null;

        private static string WriteRefusal(EffectiveDesignResult now, bool newRack)
        {
            if (!now.IsSuccess) return UpdateAllText.Sentence(now.Error) + " No se escribió nada.";
            if (!now.Changed) return null;
            return MovedText(now) + (newRack
                ? " desde que se abrió el borrador: no se insertó nada. Pulsa «Volver a abrir» para seguir con los de ahora."
                : " desde que se abrió el rack aquí: no se escribió nada." + ReopenText);
        }

        // «El valor de lo que gobierna el claro libre cambió», «Los valores de lo que gobierna … y … cambiaron».
        private static string MovedText(EffectiveDesignResult now)
            => (now.Moved.Count == 1 ? "El valor de lo que gobierna " : "Los valores de lo que gobierna ")
               + Enumerate(SelectiveLinkedPropertyLabels.Grouped(SelectiveLinkedPropertyLabels.Ordered(now.Moved), Named))
               + (now.Moved.Count == 1 ? " cambió" : " cambiaron");

        /// <summary>
        /// What the editor of a Dinámico, of a Push Back or of a Cantilever says when its draft takes the values its variables give now (I-74 Lote 15): which ones, and what the
        /// change did to the rack; null when no value changed.
        /// </summary>
        public static string ValuesTaken(EffectiveDesignResult now)
            => now == null || !now.Changed ? null
                : MovedText(now) + ": el borrador ya los tiene." + (now.Report == null ? string.Empty : " " + now.Report);

        // What the window can do after a refusal of S-04: «Descartar» goes back to what it opened, so only a new opening reads the drawing again
        // (S-24, M-06 of the review of the entrega 1).
        private const string ReopenText = " Cierra el editor (los cambios de la ventana se pierden) y vuelve a abrirlo con «Editar aquí».";

        /// <summary>
        /// The answer of RACKSELECTIVOABRIR (Selectivo E1-A): what RACKEDITAR decides before its window exists, from the kind and the
        /// inner design of the rack and the register of project variables of the drawing. It opens exactly when RACKEDITAR opens: the
        /// document must be read, <see cref="SelectiveEditorOpen.Resolve"/> must open it (a broken reference, a kind from the future or a
        /// register that cannot be used block it, with no fallback to the frozen literal) and the options of the linked holgura must be
        /// usable. The name is the one of the inner document, as the classic editor shows it.
        /// </summary>
        public static SelectiveDesignRead AnswerForSelectiveOpen(long requestId, string rackId, string kind, string designJson, ProjectVariablesReadResult registry,
            SelectiveLinkedContext context)
        {
            if (!string.Equals(kind, RackEmbedDocument.KindSelective, StringComparison.Ordinal))
                return SelectiveDesignRead.Refused(requestId, rackId, kind, null, "El rack no es un Selectivo: este editor no lo abre.");

            SelectivePalletDesignDocument saved;
            try
            {
                saved = new SelectivePalletDesignStore().Deserialize(designJson);
            }
            catch (Exception ex)
            {
                return SelectiveDesignRead.Refused(requestId, rackId, kind, null, "No se pudieron leer los datos del rack. " + ex.Message);
            }

            if (saved == null) return SelectiveDesignRead.Refused(requestId, rackId, kind, null, "No se pudieron leer los datos del rack.");

            var open = SelectiveEditorOpen.Resolve(saved, registry, context);
            if (!open.IsOpen) return SelectiveDesignRead.Refused(requestId, rackId, kind, saved.Name, open.Error);

            var options = LinkedPropertyOptions.ForProperty(ProjectPropertyIds.SelectiveVerticalClearance, registry, context);
            if (!options.IsUsable) return SelectiveDesignRead.Refused(requestId, rackId, kind, saved.Name, options.Error);

            // The names are for display only, read from the same accredited register that resolved the values.
            var names = new Dictionary<PropertyId, string>();
            var accreditation = UsableProjectVariablesRegistry.Accredit(registry);
            if (accreditation.IsUsable)
            {
                foreach (var pair in open.LinkedPropertyStates)
                {
                    if (pair.Value != null && pair.Value.IsReference && accreditation.Registry.TryGetTarget(pair.Value.Source.VariableId, out var target))
                        names[pair.Key] = target.Name;
                }
            }

            // I-74 (Proposal V5 §§4, 6.1; Lote 02, V3 §4.1): the observation of this opening, and the options and the authoring context of
            // each linkable property from one accreditation of the register.
            var opening = SelectiveOpeningObservation.Observe(open, context);
            var linkedOptions = new Dictionary<PropertyId, LinkedPropertyOptionsResult>();
            foreach (var descriptor in context.Properties.Ordered().Concat(context.Properties.OfElements())) // Lote 04: one for the measure, for every element
                linkedOptions[descriptor.PropertyId] = LinkedPropertyOptions.ForProperty(descriptor.PropertyId, registry, context);

            var json = new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(open.Design, saved.Id, saved.Name));
            return new SelectiveDesignRead(requestId, rackId, true, kind, saved.Name, json, open.LinkedPropertyStates, names, null,
                Opening: opening, LinkedOptions: linkedOptions) { BomItems = BomItemDocument.Copy(saved.BomItems), Variables = registry };
        }

        public static SelectiveDesignRead AnswerForSelectiveOpen(long requestId, string rackId, string kind, string designJson, ProjectVariablesReadResult registry)
            => AnswerForSelectiveOpen(requestId, rackId, kind, designJson, registry, SelectiveLinkedContext.WithoutProducts);

        /// <summary>
        /// What RACKSELECTIVOAPLICAR decides before the drawing half of RACKEDITAR runs (Selectivo E1-A), from the rack and the register
        /// read AGAIN at write time. The classic editor is modal, so what it opened is what it writes on; the window is not, so the drawing
        /// may have changed in between. Nothing is written when: the rack is not a readable Selectivo; it would not open now (the same
        /// rule as the read); or, in this order (I-74, Proposal V5 §6.1), with the observation the window took when it opened the rack
        /// (<see cref="SelectiveDoorWrite.Opening"/>) and the observation of the drawing now (the same pure
        /// <see cref="SelectiveOpeningObservation.Observe"/>), over the PERTINENT properties (a source that is not literal at the opening,
        /// in the drawing now or in the final):
        /// R0, the write carries no observation, or none for a pertinent property; R1, the source of a pertinent property, or what it
        /// applies to (I-74 Lote 03, V3 §6.1: the element that another one replaced, also with the same number), is not the one
        /// the window opened with (rebound: written through the window, the opened state would silently undo it); the reconciliation of
        /// the classic path fails; R1 and R2, the value that governs a pertinent property is not the one the window saw, or the reconciled
        /// value of a linked final is not the one of the draft (revalued, in ONE message: the draft was drawn with the old one, and the
        /// drawing would not match its own document); R3, only when a property of <see cref="SelectiveSplitFitGuard.Inputs"/> is
        /// pertinent and its reconciled value is not the one of the drawing (I-74 Lote 02, Proposal V3 §6): the guard of the «medios
        /// frentes» with <paramref name="catalog"/>, the product catalog the Plugin loads to draw (none: refused), over the system that
        /// would be drawn (§7.3), which must be the one its design draws. A refusal names every
        /// property that changed (never its token) and says what the window can do: close the editor and open the rack again (S-24).
        /// All the comparisons are exact.
        /// </summary>
        public static SelectiveApplyPlan PlanSelectiveApply(string kind, string designJson, ProjectVariablesReadResult registry, SelectiveDoorWrite write,
            RackCatalog catalog = null)
            => PlanSelectiveApply(kind, designJson, registry, write, SelectiveLinkedContext.Of(catalog));

        /// <summary>The same plan with the whole context of the decision: the products and the dimension styles of the drawing (I-74 Lote 18).</summary>
        public static SelectiveApplyPlan PlanSelectiveApply(string kind, string designJson, ProjectVariablesReadResult registry, SelectiveDoorWrite write,
            SelectiveLinkedContext context)
        {
            const string NotReadable = "El rack del dibujo no es un Selectivo legible: no se escribió nada.";
            if (write?.Design == null) return new SelectiveApplyPlan(false, null, "No hay un borrador válido que escribir.");
            if (!string.Equals(kind, RackEmbedDocument.KindSelective, StringComparison.Ordinal)) return new SelectiveApplyPlan(false, null, NotReadable);

            SelectivePalletDesignDocument saved;
            try
            {
                saved = new SelectivePalletDesignStore().Deserialize(designJson);
            }
            catch (Exception)
            {
                return new SelectiveApplyPlan(false, null, NotReadable);
            }

            if (saved == null) return new SelectiveApplyPlan(false, null, NotReadable);

            var open = SelectiveEditorOpen.Resolve(saved, registry, context);
            if (!open.IsOpen) return new SelectiveApplyPlan(false, null, open.Error + " No se escribió nada.");

            var finals = write.LinkedPropertyFinalStates ?? new Dictionary<PropertyId, LinkedPropertyEditState>();
            var observed = write.Opening;
            var now = SelectiveOpeningObservation.Observe(open, context);

            // R0: a rack that is in the drawing is written only with what the window observed when it opened it.
            if (observed == null) return new SelectiveApplyPlan(false, null, NoOpeningText);
            // The measure of an element is observed only while it is linked (I-74 Lote 04, ADR-0056): with no entry, it was a number.
            bool WasNumber(PropertyId property) => context.Properties.TryGetDescriptor(property, out var row) && row.Place.HasValue;
            var pertinent = Pertinent(observed, now, finals);
            if (pertinent.Any(property => !observed.TryGet(property, out _) && !WasNumber(property))) return new SelectiveApplyPlan(false, null, NoOpeningText);

            // R1: the drawing against the opening. Another source or target is a rebound; the same ones with another value, a revalued.
            var rebound = new List<PropertyId>();
            var revalued = new List<PropertyId>();
            foreach (var property in pertinent)
            {
                var seen = observed.TryGet(property, out var then);
                var there = now.TryGet(property, out var current);
                if (!seen && !there) continue; // a number in both: the draft has just linked it
                if (!seen || !there || !Equals(then.State, current.State) || then.Target != current.Target) rebound.Add(property);
                else if (!then.Effective.Equals(current.Effective)) revalued.Add(property);
            }

            if (rebound.Count > 0)
            {
                return new SelectiveApplyPlan(false, null,
                    (rebound.Count == 1 ? "El vínculo " : "Los vínculos ")
                    + Enumerate(SelectiveLinkedPropertyLabels.Grouped(SelectiveLinkedPropertyLabels.Ordered(rebound), p => Of(Named(p))))
                    + (rebound.Count == 1 ? " cambió" : " cambiaron") + " en el dibujo desde que se abrió el rack aquí: no se escribió nada." + ReopenText);
            }

            var reconciled = LinkedPropertyReconciler.Reconcile(saved, write.Design, finals, registry, write.RackId, write.Name, context);
            if (!reconciled.IsSuccess) return new SelectiveApplyPlan(false, null, reconciled.Error + " No se escribió nada.");

            // R2: the register now against the draft, for every linked final.
            double? ValueIn(SelectivePalletDesign design, SelectiveLinkedPropertyDescriptor row) => SelectiveLinkedValues.Value(row, design, context);
            foreach (var pair in finals)
            {
                if (pair.Value == null || pair.Value.Source.Kind == LinkedPropertySourceKind.Literal) continue;
                if (!context.Properties.TryGetDescriptor(pair.Key, out var descriptor)) continue;
                if (ValueIn(reconciled.Effective, descriptor) != ValueIn(write.Design, descriptor) && !revalued.Contains(pair.Key))
                    revalued.Add(pair.Key);
            }

            if (revalued.Count > 0)
            {
                return new SelectiveApplyPlan(false, null,
                    (revalued.Count == 1 ? "El valor de lo que gobierna " : "Los valores de lo que gobierna ")
                    + Enumerate(SelectiveLinkedPropertyLabels.Grouped(SelectiveLinkedPropertyLabels.Ordered(revalued), Named))
                    + (revalued.Count == 1 ? " cambió" : " cambiaron") + " desde que se abrió el rack aquí: no se escribió nada." + ReopenText);
            }

            // R3 (I-05; Lote 02, V3 §6): the fit of the «medios frentes», only when a property of Inputs is pertinent and its value moves
            // against the drawing; what moved, in the order of Inputs, is what a refusal names.
            var changes = new List<SelectiveFitChange>();
            foreach (var input in SelectiveSplitFitGuard.InputsOf(context.Properties.RowsFor(pertinent.Select(property => property.Value))))
            {
                if (!pertinent.Contains(input.PropertyId)) continue;
                if (ValueIn(reconciled.Effective, input) is double candidate && ValueIn(open.Design, input) != candidate)
                    changes.Add(new SelectiveFitChange(input.PropertyId, candidate));
            }

            if (changes.Count > 0)
            {
                var refusal = FitRefusal(open.Design, write, reconciled.Effective, changes, context);
                if (refusal != null) return new SelectiveApplyPlan(false, null, refusal);
            }

            // I-74 Lote 18: the style of a variable that the drawing lacks is not drawn with another one in silence.
            if (DrawingDimensionStyles.Refusal(reconciled.Authored, reconciled.Effective, context) is { } style)
                return new SelectiveApplyPlan(false, null, char.ToUpperInvariant(style[0]) + style.Substring(1) + " No se escribió nada.");

            // I-77 (ADR-0063): the items go in the document the write is made over, and every view of the rack gets them with its design.
            if (BomItemsDraft.Refusal(saved.BomItems, write.BomItems, registry, BomPieces.Of(context.Products)) is { } items)
                return new SelectiveApplyPlan(false, null, items + " No se escribió nada." + ReopenText);
            if (write.BomItems != null) saved.BomItems = BomItemDocument.Copy(write.BomItems.Items);

            return new SelectiveApplyPlan(true, saved, null);
        }

        // R0 (I-74, Proposal V5 §6.1): what the window says when a write of a rack that is in the drawing does not carry what it observed
        // when it opened the rack.
        private const string NoOpeningText =
            "No se puede comprobar que el rack del dibujo siga como estaba cuando se abrió aquí: no se escribió nada." + ReopenText;

        // R3 (I-74, Proposal V5 §6.1; Lote 02, V3 §6): the system the draft would write is not the one its design draws with the values in
        // force of what changed, in the order of Inputs; with the peralte alone, «… con el peralte del poste vigente. …», the text of before.
        private static string StaleDraftText(IReadOnlyList<SelectiveFitChange> changes)
            => "El borrador no coincide con lo que se dibujaría con " + Enumerate(SelectiveLinkedPropertyLabels.Grouped(changes.Select(change => change.Property), Named))
               + (changes.Count == 1 ? " vigente" : " vigentes") + ". No se escribió nada.";

        // A property is pertinent when its source is not literal at the opening, in the drawing now or in the final.
        private static List<PropertyId> Pertinent(SelectiveOpeningObservation observed, SelectiveOpeningObservation now,
            IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> finals)
        {
            var properties = new List<PropertyId>();
            foreach (var property in observed.Properties.Concat(now.Properties).Concat(finals.Keys).Distinct())
            {
                var then = observed.TryGet(property, out var opened) ? opened.State : null;
                var current = now.TryGet(property, out var drawing) ? drawing.State : null;
                finals.TryGetValue(property, out var final);
                if (IsLinked(then) || IsLinked(current) || IsLinked(final)) properties.Add(property);
            }

            return properties;
        }

        private static bool IsLinked(LinkedPropertyEditState state) => state != null && state.Source.Kind != LinkedPropertySourceKind.Literal;

        // R3: the drawing before (anterior), the accredited candidate (the reconciled effective), what changed and what would be drawn (§7.3).
        private static string FitRefusal(SelectivePalletDesign anterior, SelectiveDoorWrite write, SelectivePalletDesign candidate,
            IReadOnlyList<SelectiveFitChange> changes, SelectiveLinkedContext context)
        {
            var catalog = context.Products;
            if (!SelectiveSplitFitGuard.HasCatalog(catalog)) return SelectiveSplitFitGuard.MissingCatalogText;
            try
            {
                var drawn = SelectiveReconciledSystem.For(write.Design, write.System, candidate, out var error, context);
                if (drawn == null) return error ?? StaleDraftText(changes) + ReopenText;

                var drawnFit = SelectiveSplitFitGuard.Fit(drawn, catalog);
                if (!SelectiveSplitFitGuard.SameFit(drawnFit, SelectiveSplitFitGuard.Fit(ResolveCopy(candidate, catalog), catalog)))
                    return StaleDraftText(changes) + ReopenText;

                var broken = SelectiveSplitFitGuard.Broken(SelectiveSplitFitGuard.Fit(ResolveCopy(anterior, catalog), catalog), drawnFit);
                return broken.Count == 0
                    ? null
                    : SelectiveSplitFitGuard.DraftRefusal(changes, broken, drawnFit) + " No se escribió nada." + ReopenText;
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                return UnmeasuredFitText(ex.Message) + " No se escribió nada.";
            }
        }

        /// <summary>The refusal of a guard of the «medios frentes» that could not be measured.</summary>
        internal static string UnmeasuredFitText(string cause)
        {
            var reason = (cause ?? string.Empty).Trim();
            return "No se pudo comprobar que los medios frentes sigan cabiendo"
                   + (reason.Length == 0 ? "." : ": " + (reason.EndsWith(".", StringComparison.Ordinal) ? reason : reason + "."));
        }

        // The system a design draws, resolved on a copy: the resolver hands the custom cabeceras of the design to the system as they are.
        internal static SelectiveRackSystem ResolveCopy(SelectivePalletDesign design, RackCatalog catalog)
        {
            var store = new SelectivePalletDesignStore();
            var copy = store.Deserialize(store.Serialize(SelectivePalletDesignDocument.From(design, null, null)))?.ToDomain();
            return new SelectiveGeometryResolver().Resolve(copy, catalog);
        }

        /// <summary>
        /// The confirmed read of a write of a Selectivo that already was in the drawing (I-74, Proposal V5 §6.3): what
        /// <see cref="AnswerForSelectiveOpen"/> gives on the views re-read after the last write of the command, only when the redraw was
        /// confirmed by the half (<paramref name="redrawConfirmed"/>), <paramref name="after"/> — every view of the identity — has one
        /// authority, that authority is what the half persisted (<paramref name="persistedJson"/>) and it opens with
        /// <paramref name="registry"/>, the register the half reconciled with. Otherwise null, and the window renews nothing. A coherent
        /// re-read of the document of before the write is not bound to it, and views that agree confirm nothing by themselves.
        /// </summary>
        public static SelectiveDesignRead ConfirmSelectiveWrite(long requestId, string rackId, string persistedJson, bool redrawConfirmed,
            IReadOnlyList<RackSiblingView> after, ProjectVariablesReadResult registry, SelectiveLinkedContext context)
        {
            if (!redrawConfirmed) return null;

            var reRead = SingleAuthority(rackId, after, out var envelope);
            if (reRead == null) return null;

            SelectivePalletDesignDocument persisted;
            try
            {
                persisted = new SelectivePalletDesignStore().Deserialize(persistedJson);
            }
            catch (Exception)
            {
                return null;
            }

            if (persisted == null || !SelectiveAuthoredAuthority.IsSameAuthority(new[] { reRead, persisted })) return null;

            var read = AnswerForSelectiveOpen(requestId, rackId, envelope.Kind, envelope.Design, registry, context);
            return read.Opens ? read : null;
        }

        public static SelectiveDesignRead ConfirmSelectiveWrite(long requestId, string rackId, string persistedJson, bool redrawConfirmed,
            IReadOnlyList<RackSiblingView> after, ProjectVariablesReadResult registry)
            => ConfirmSelectiveWrite(requestId, rackId, persistedJson, redrawConfirmed, after, registry, SelectiveLinkedContext.WithoutProducts);

        /// <summary>
        /// The confirmed read of the first insertion of a new Selectivo (I-74, Proposal V5 §6.3): the fresh identity is the bond, so it
        /// needs at least one placed view in <paramref name="after"/>, one authority, an opening with <paramref name="registry"/> (read
        /// after the dispatch) and every linked state literal or, with links, the document and the observation the plan sealed. Otherwise null.
        /// </summary>
        public static SelectiveDesignRead ConfirmSelectiveInsertion(long requestId, string rackId, IReadOnlyList<RackSiblingView> after,
            ProjectVariablesReadResult registry, SelectiveLinkedContext context = null, SelectiveNewRackPlan plan = null)
        {
            if (after == null || after.Count == 0) return null;
            if (SingleAuthority(rackId, after, out var envelope) is not { } reRead) return null;

            var read = AnswerForSelectiveOpen(requestId, rackId, envelope.Kind, envelope.Design, registry, context ?? SelectiveLinkedContext.WithoutProducts);
            if (!read.Opens || read.LinkedPropertyStates == null) return null;
            if (plan?.SealedJson != null)
                return SelectiveAuthoredAuthority.IsSameAuthority(new[] { reRead, new SelectivePalletDesignStore().Deserialize(plan.SealedJson) })
                    && plan.Accredited.Equals(read.Opening) ? read : null;
            return read.LinkedPropertyStates.Values.All(state => state != null && state.Source.Kind == LinkedPropertySourceKind.Literal) ? read : null;
        }

        // The one authored document every view of the identity holds (SelectiveAuthoredAuthority.Resolve, also with one view), with the
        // envelope of the first view to open it from; null when there is no view, a view cannot be read or the views diverge.
        private static SelectivePalletDesignDocument SingleAuthority(string rackId, IReadOnlyList<RackSiblingView> after, out RackEmbedDocument envelope)
        {
            envelope = null;
            if (after == null || after.Count == 0) return null;

            var entries = after.Select(view => ProjectVariableScanProjection.Project(view?.SourceIdentity, view?.Envelope, 0)).ToList();
            var authority = SelectiveAuthoredAuthority.Resolve(rackId, entries);
            if (!authority.IsSingle || authority.Authored == null) return null;

            envelope = after[0].Envelope;
            return authority.Authored;
        }

        // How a refusal names a property (I-74 Lote 02, Proposal V3 §4.5): its form with article from the one table of labels, which also
        // gives the order (SelectiveLinkedPropertyLabels.Ordered); a property the table does not name, by its token.
        private static string Named(PropertyId property)
            => SelectiveLinkedPropertyLabels.WithArticle(property) ?? "la propiedad «" + property + "»";

        // «de» before a label, contracted before «el»: «de la holgura vertical», «del peralte del poste».
        private static string Of(string label)
            => label.StartsWith("el ", StringComparison.Ordinal) ? "del " + label.Substring(3) : "de " + label;

        // «A», «A y B», «A, B y C».
        internal static string Enumerate(IEnumerable<string> items)
        {
            var list = items.ToList();
            return list.Count <= 1 ? string.Concat(list) : string.Join(", ", list.Take(list.Count - 1)) + " y " + list[list.Count - 1];
        }

        private static string Count(int count, string one, string many) =>
            count.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + (count == 1 ? one : many);
    }
}
