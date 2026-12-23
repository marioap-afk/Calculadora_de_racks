using System.Collections.Generic;
using RackCad.Application.BomItems;
using RackCad.Domain.RackFrames;
using RackCad.Application.Systems.Cantilever;
using RackCad.Domain.Systems.Cantilever;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.FlowBed;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Larguero;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Shared;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// A loaded project: a cabecera header, a dynamic system, a selective pallet-rack design, a flow bed (cama), a
    /// larguero component, or a Push Back system. The <see cref="Kind"/> selects which payload is set. Members are already
    /// rebuilt by the store.
    /// </summary>
    public sealed class RackProject
    {
        private RackProject()
        {
        }

        public RackSystemKind Kind { get; private set; }
        public RackFrameConfiguration Header { get; private set; }
        public DynamicRackSystem DynamicSystem { get; private set; }

        /// <summary>The editable pallet-flow inputs that produced <see cref="DynamicSystem"/>.</summary>
        public DynamicRackDesign DynamicDesign { get; private set; }

        /// <summary>The selective pallet-rack design (its persisted document, with Id + Name); set when <see cref="Kind"/> is SelectiveRack.</summary>
        public SelectivePalletDesignDocument SelectiveRack { get; private set; }

        /// <summary>The flow bed (cama) configuration; set when <see cref="Kind"/> is Cama.</summary>
        public FlowBedConfiguration FlowBed { get; private set; }

        /// <summary>The larguero component; set when <see cref="Kind"/> is Larguero.</summary>
        public LargueroDesign Larguero { get; private set; }

        /// <summary>The editable Push Back design; set when <see cref="Kind"/> is PushBack.</summary>
        public PushBackDesign PushBackDesign { get; private set; }

        /// <summary>The resolved Push Back system (optional; a library load may leave it null and resolve later).</summary>
        public PushBackSystem PushBackSystem { get; private set; }

        /// <summary>The editable Cantilever LINE design; set when <see cref="Kind"/> is Cantilever.</summary>
        public CantileverLineDesign CantileverLineDesign { get; private set; }

        /// <summary>
        /// The resolved Cantilever line (optional; the store leaves it null and a caller with the section
        /// catalogue resolves it later, the same way a library load defers the Push Back system).
        /// </summary>
        public CantileverLineAssembly CantileverLineAssembly { get; private set; }

        /// <summary>A picking tower (I-79 Lote 4, ADR-0073; front by front since ADR-0076); set when <see cref="Kind"/> is PickTower.</summary>
        public PickTowerRack PickTower { get; private set; }

        /// <summary>A modular mezzanine (I-78 Lote 5, ADR-0077); set when <see cref="Kind"/> is Mezzanine.</summary>
        public MezzanineRack Mezzanine { get; private set; }

        /// <summary>A loose steel beam (I-88, ADR-0085); set when <see cref="Kind"/> is SteelBeam.</summary>
        public SteelBeam SteelBeam { get; private set; }

        /// <summary>A loose steel column (I-88, ADR-0086); set when <see cref="Kind"/> is SteelColumn.</summary>
        public SteelColumn SteelColumn { get; private set; }

        /// <summary>A rigid frame (I-88, ADR-0087); set when <see cref="Kind"/> is SteelFrame.</summary>
        public SteelFrame SteelFrame { get; private set; }

        /// <summary>
        /// The persistence document this project was loaded from, kept so a re-save can carry forward JSON fields this
        /// build does not know about (wrapper- and payload-level <c>ExtensionData</c>, I-11 D3). Null for a project built
        /// in memory (a fresh save then writes only the known fields, exactly as before). It is a Persistence type, so it
        /// never leaks JSON metadata into the Domain. Set only by the store on load.
        /// </summary>
        internal RackProjectDocument SourceDocument { get; set; }

        /// <summary>
        /// The formulas of the links of a design of the library, by the token of its field (I-74 Lote 16, ADR-0057): what the opening of the
        /// window types again in its drawing. Only a file has them (<see cref="RackProjectStore.Save"/> and <see cref="RackProjectStore.Load"/>);
        /// null for a project of a drawing, and for a Selectivo, whose own document carries them.
        /// </summary>
        public IReadOnlyDictionary<string, string> TemplateFormulas { get; private set; }

        /// <summary>The same project with the formulas of its links, for «Guardar en biblioteca…».</summary>
        public RackProject WithTemplateFormulas(IReadOnlyDictionary<string, string> formulas)
        {
            TemplateFormulas = formulas;
            return this;
        }

        // Null: the project has the items of the document it was read from.
        private IReadOnlyList<BomItemDocument> ownBomItems;

        /// <summary>
        /// The calculated items of the BOM of a Dinámico, a Push Back, a Cantilever (I-77-L02, ADR-0063) or a picking tower (I-79, Lote 9): the ones given to it, or the ones of
        /// the document it was read from. Never null. A Selectivo has them in <see cref="SelectiveRack"/>.
        /// </summary>
        public IReadOnlyList<BomItemDocument> BomItems => ownBomItems ?? BomItemDocument.CopyOf(SourceDocument?.BomItems);

        /// <summary>The same project with those items in place of its own; none (null or empty) leaves it without items.</summary>
        public RackProject WithBomItems(IReadOnlyList<BomItemDocument> items)
        {
            ownBomItems = BomItemDocument.CopyOf(items);
            return this;
        }

        /// <summary>
        /// The same project with the items of <paramref name="initiating"/>, the project an edit starts from: those it was given, or those of the view
        /// it was read from. So every view of a rack is written with the same ones, also by RACKEDITAR over views that had different ones. A project
        /// that was neither read nor given items says nothing of them: each view keeps its own.
        /// </summary>
        internal RackProject WithBomItemsOf(RackProject initiating)
        {
            if (initiating?.SourceDocument != null || initiating?.ownBomItems != null) ownBomItems = initiating.BomItems;
            return this;
        }

        /// <summary>The source FlowBed document this project was loaded with, if any (its unknown fields + schema version),
        /// so a library→drawing insert can carry it to the new embed via <see cref="WithSourceFlowBed"/> (I-11). Null unless
        /// this is a cama project loaded from disk.</summary>
        public FlowBedDocument SourceFlowBedDocument => SourceDocument?.FlowBed;

        /// <summary>
        /// Carry the persistence metadata (unknown JSON fields + non-downgraded schema version) of a previously LOADED
        /// <paramref name="source"/> onto THIS in-memory project, so a library re-save of an edited design preserves it
        /// (I-11 D3). The known model on this project is what gets written; only the source's underlying document (its
        /// <c>ExtensionData</c> and schema version) rides along. This is the seam the UI editors use: they build a fresh
        /// project from the edited model and attach the metadata of the project they opened. No-op if <paramref name="source"/>
        /// is null or was itself built in memory. Only the persistence document travels — no JSON metadata reaches the Domain.
        /// The calculated items of the BOM ride along too (I-77-L02), unless this project was given its own.
        /// </summary>
        public RackProject WithSourceMetadataFrom(RackProject source)
        {
            SourceDocument = source?.SourceDocument;
            ownBomItems ??= source?.ownBomItems;
            return this;
        }

        /// <summary>
        /// Attach the persistence metadata of a standalone source <paramref name="sourceFlowBed"/> document so a LIBRARY
        /// re-save of a cama opened from the DRAWING preserves its unknown fields and non-downgraded schema version, even
        /// though no source <see cref="RackProject"/> exists (I-11 D3). A Persistence-layer seam — the UI passes the
        /// <see cref="FlowBedDocument"/> it read from the embed, never hand-built JSON. Effective only for a cama project
        /// (the wrapper writes its FlowBed slot); no-op if <paramref name="sourceFlowBed"/> is null.
        /// </summary>
        public RackProject WithSourceFlowBed(FlowBedDocument sourceFlowBed)
        {
            if (sourceFlowBed != null)
            {
                SourceDocument = new RackProjectDocument { Kind = RackSystemKind.Cama, FlowBed = sourceFlowBed };
            }

            return this;
        }

        public static RackProject ForSelective(RackFrameConfiguration header)
        {
            return new RackProject { Kind = RackSystemKind.Selective, Header = header };
        }

        public static RackProject ForDynamic(DynamicRackSystem system)
        {
            // In memory, from a model this build produced: nothing is read from a file, so there is no line to ask.
            var design = system == null ? null : DynamicRackSystemDocument.From(system).ToDesign(allowStructural: true);
            return new RackProject { Kind = RackSystemKind.PalletFlow, DynamicSystem = system, DynamicDesign = design };
        }

        public static RackProject ForDynamic(DynamicRackDesign design, DynamicRackSystem system = null)
        {
            var resolved = system ?? (design == null ? null : DynamicRackSystemDocument.From(design).ToDomain(allowStructural: true));
            return new RackProject { Kind = RackSystemKind.PalletFlow, DynamicSystem = resolved, DynamicDesign = design };
        }

        public static RackProject ForSelectiveRack(SelectivePalletDesignDocument design)
        {
            return new RackProject { Kind = RackSystemKind.SelectiveRack, SelectiveRack = design };
        }

        public static RackProject ForCama(FlowBedConfiguration flowBed)
        {
            return new RackProject { Kind = RackSystemKind.Cama, FlowBed = flowBed };
        }

        public static RackProject ForLarguero(LargueroDesign larguero)
        {
            return new RackProject { Kind = RackSystemKind.Larguero, Larguero = larguero };
        }

        public static RackProject ForPushBack(PushBackDesign design, PushBackSystem system = null)
        {
            return new RackProject { Kind = RackSystemKind.PushBack, PushBackDesign = design, PushBackSystem = system };
        }

        /// <summary>
        /// A Cantilever LINE project (I-37D). The design is the persisted intention; the assembly is optional,
        /// because resolving one needs the section catalogue and the store has no business loading it.
        /// </summary>
        public static RackProject ForCantilever(
            CantileverLineDesign design, CantileverLineAssembly line = null)
        {
            return new RackProject
            {
                Kind = RackSystemKind.Cantilever,
                CantileverLineDesign = design,
                CantileverLineAssembly = line
            };
        }

        /// <summary>A picking tower project (I-79 Lote 4, ADR-0073): the tower, the persisted intention; the views and the structure are computed from it.</summary>
        public static RackProject ForPickTower(PickTowerRack rack)
        {
            return new RackProject { Kind = RackSystemKind.PickTower, PickTower = rack };
        }

        /// <summary>A mezzanine project (I-78 Lote 5, ADR-0077): the mezzanine, the persisted intention; its lines, views and BOM are computed from it.</summary>
        public static RackProject ForMezzanine(MezzanineRack rack)
        {
            return new RackProject { Kind = RackSystemKind.Mezzanine, Mezzanine = rack };
        }

        /// <summary>A beam project (I-88, ADR-0085): the beam, the persisted intention; its pieces, views and BOM are computed from it.</summary>
        public static RackProject ForSteelBeam(SteelBeam beam)
        {
            return new RackProject { Kind = RackSystemKind.SteelBeam, SteelBeam = beam };
        }

        /// <summary>A column project (I-88, ADR-0086): the column, the persisted intention; its pieces, views and BOM are computed from it.</summary>
        public static RackProject ForSteelColumn(SteelColumn column)
        {
            return new RackProject { Kind = RackSystemKind.SteelColumn, SteelColumn = column };
        }

        /// <summary>A frame project (I-88, ADR-0087): the frame, the persisted intention; its pieces, views and BOM are computed from it.</summary>
        public static RackProject ForSteelFrame(SteelFrame frame)
        {
            return new RackProject { Kind = RackSystemKind.SteelFrame, SteelFrame = frame };
        }
    }
}
