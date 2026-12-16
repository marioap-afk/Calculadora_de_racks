using System;
using System.Collections.Generic;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Cantilever;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Cantilever;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.FlowBed;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;

namespace RackCad.UI.Editor
{
    /// <summary>
    /// The editor→host insertion/update contract, tipado por <see cref="RackSystemKind"/> (initiative I-15). It replaces
    /// the ~19 per-system payload properties that <see cref="RackMainMenuWindow"/> used to carry: an editor module now
    /// produces ONE request that the menu exposes and the Plugin host consumes, dispatching by <see cref="Kind"/> to the
    /// same per-system draw call. Each subtype carries EXACTLY the values the host passed before (frozen by the F-series
    /// characterization + the menu→Plugin wiring), so the drawn result and the I-11 source-metadata transport are
    /// unchanged. Pure UI data: no WPF, no AutoCAD, no drawing logic — the Plugin owns the dispatch.
    /// </summary>
    public abstract class RackInsertionRequest
    {
        private IReadOnlyList<RackViewAddress> views = Array.Empty<RackViewAddress>();

        private protected RackInsertionRequest()
        {
        }

        /// <summary>The canonical system kind this request draws (used by the Plugin host to dispatch).</summary>
        public abstract RackSystemKind Kind { get; }

        /// <summary>Ordered semantic views in one insertion intent. Historical insertion requests expose one item;
        /// updates expose none. G11 only transports this contract; no current Plugin entry point consumes a batch.</summary>
        public IReadOnlyList<RackViewAddress> Views => views;

        internal void SetViews(IReadOnlyList<RackViewAddress> requested)
        {
            if (requested == null) throw new ArgumentNullException(nameof(requested));
            if (requested.Count == 0) throw new ArgumentException("An insertion batch needs at least one view.", nameof(requested));
            var copy = new RackViewAddress[requested.Count];
            for (var index = 0; index < requested.Count; index++) copy[index] = requested[index];
            views = Array.AsReadOnly(copy);
        }

        protected void SetSingleView(RackViewAddress address) => SetViews(new[] { address });

        protected void SetLegacySingleView(RackSystemKind kind, string view, int section)
        {
            if (string.IsNullOrWhiteSpace(view)) return;
            var decoded = RackViewCodec.Decode(KindToken(kind), view, section);
            if (decoded.HasAddress) SetSingleView(decoded.Address);
        }

        private static string KindToken(RackSystemKind kind)
        {
            switch (kind)
            {
                case RackSystemKind.SelectiveRack: return "selective";
                case RackSystemKind.PalletFlow: return "dynamic";
                case RackSystemKind.PushBack: return "pushback";
                case RackSystemKind.Cantilever: return "cantilever";
                case RackSystemKind.Selective: return "cabecera";
                case RackSystemKind.Cama: return "cama";
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }

    /// <summary>
    /// Insert a standalone cabecera (<see cref="RackSystemKind.Selective"/>). Mirrors the old
    /// <c>RackCabeceraCommands.DrawAndPlace(ConfigurationToInsert, ConfigurationSourceProjectToInsert)</c>.
    /// </summary>
    public sealed class HeaderInsertionRequest : RackInsertionRequest
    {
        public HeaderInsertionRequest(
            RackFrameConfiguration configuration,
            RackProject sourceProject,
            string rackId,
            RackViewAddress initialAddress)
        {
            // No null-guard on the payload: a module only builds a request when the editor asked to insert (so it is set),
            // and the Plugin's Draw* already returns early on a null payload — matching the old "null → no draw" behavior.
            Configuration = configuration;
            SourceProject = sourceProject; // null for a brand-new header; the library carries the loaded project (I-11)
            RackId = rackId;
            InitialAddress = initialAddress;
            SetSingleView(initialAddress);
        }

        public override RackSystemKind Kind => RackSystemKind.Selective;

        public RackFrameConfiguration Configuration { get; }

        public string RackId { get; }

        public RackViewAddress InitialAddress { get; }

        /// <summary>The loaded library project (its unknown JSON fields + schema version) so the new embed preserves them
        /// (I-11). Null for a brand-new header, where the downstream <c>WithSourceMetadataFrom</c> is a no-op.</summary>
        public RackProject SourceProject { get; }
    }

    /// <summary>
    /// Insert a dynamic (pallet-flow) view (<see cref="RackSystemKind.PalletFlow"/>). Mirrors the old
    /// <c>RackDinamicoCommands.DrawDynamicView(View, Section, System, Design, RackId, RackName, source: null,
    /// innerSource: DynamicSourceProjectToInsert)</c>.
    /// </summary>
    public sealed class DynamicInsertionRequest : RackInsertionRequest
    {
        public DynamicInsertionRequest(
            DynamicRackSystem system, DynamicRackDesign design, string rackId, string rackName, string view, int section,
            RackProject sourceProject)
        {
            System = system; // see HeaderInsertionRequest: the Plugin's Draw* guards null, preserving "null → no draw"
            Design = design;
            RackId = rackId;
            RackName = rackName;
            View = view;
            Section = section;
            SourceProject = sourceProject; // library wrapper metadata to carry into the embed (I-11); null for a new design
            SetLegacySingleView(Kind, view, section);
        }

        public override RackSystemKind Kind => RackSystemKind.PalletFlow;

        public DynamicRackSystem System { get; }

        public DynamicRackDesign Design { get; }

        public string RackId { get; }

        public string RackName { get; }

        public string View { get; }

        public int Section { get; }

        public RackProject SourceProject { get; }
    }

    /// <summary>
    /// Insert a flow bed / cama (<see cref="RackSystemKind.Cama"/>). Mirrors the old
    /// <c>RackCamaCommands.DrawAndPlaceBed(FlowBedToInsert, BuildCamaPayload(FlowBedToInsert, RackId, RackName, null,
    /// FlowBedSourceDocumentToInsert), RackName)</c>.
    /// </summary>
    public sealed class FlowBedInsertionRequest : RackInsertionRequest
    {
        public FlowBedInsertionRequest(FlowBedConfiguration flowBed, string rackId, string rackName, FlowBedDocument sourceDocument)
        {
            FlowBed = flowBed; // see HeaderInsertionRequest: the Plugin's Draw* guards null, preserving "null → no draw"
            RackId = rackId;
            RackName = rackName;
            SourceDocument = sourceDocument; // source FlowBed document (unknown fields + version) to carry into the embed (I-11)
            SetLegacySingleView(Kind, RackEmbedDocument.ViewLateral, -1);
        }

        public override RackSystemKind Kind => RackSystemKind.Cama;

        public FlowBedConfiguration FlowBed { get; }

        public string RackId { get; }

        public string RackName { get; }

        public FlowBedDocument SourceDocument { get; }
    }

    /// <summary>
    /// Insert a Push Back view (<see cref="RackSystemKind.PushBack"/>), initiative I-18. Carries exactly the values the
    /// Push Back editor produces (the resolved system + its editable design + the identity + the normalized view/section +
    /// the I-11 source-metadata project); a null <see cref="View"/> with <see cref="Section"/> = -1 is the in-place update.
    /// Pure UI data — no drawing logic; the Plugin host (a later increment) dispatches by <see cref="Kind"/>.
    /// </summary>
    public sealed class PushBackInsertionRequest : RackInsertionRequest
    {
        public PushBackInsertionRequest(
            PushBackSystem system, PushBackDesign design, string rackId, string rackName, string view, int section,
            RackProject sourceProject)
        {
            System = system; // see HeaderInsertionRequest: the Plugin's Draw* guards null, preserving "null → no draw"
            Design = design;
            RackId = rackId;
            RackName = rackName;
            View = view;
            Section = section;
            SourceProject = sourceProject; // library wrapper metadata to carry into the embed (I-11); null for a new design
            SetLegacySingleView(Kind, view, section);
        }

        public override RackSystemKind Kind => RackSystemKind.PushBack;

        public PushBackSystem System { get; }

        public PushBackDesign Design { get; }

        public string RackId { get; }

        public string RackName { get; }

        /// <summary>The requested view, or null on an update (in-place redraw of every existing view).</summary>
        public string View { get; }

        /// <summary>The requested section (post index for lateral, (int)PushBackFrontalEnd for frontal, -1 for planta/update).</summary>
        public int Section { get; }

        public RackProject SourceProject { get; }
    }

    /// <summary>
    /// Insert a Cantilever LINE view (<see cref="RackSystemKind.Cantilever"/>), initiative I-37D. It carries the
    /// RESOLVED line as well as the design, for the same reason Push Back does: the window already resolved it,
    /// and the host re-resolving would be a second answer to a question that was already answered — with a
    /// different catalogue load, at a different moment.
    ///
    /// <see cref="View"/> is the envelope's view token and <see cref="Section"/> its station index: −1 for the
    /// frontal and the planta, which are views of the whole line, and the station's own index for a lateral
    /// (ADR-0028, D4). A null view with section −1 is the in-place update.
    /// </summary>
    public sealed class CantileverInsertionRequest : RackInsertionRequest
    {
        public CantileverInsertionRequest(
            CantileverLineAssembly line, CantileverLineDesign design, string rackId, string rackName,
            string view, int section, RackProject sourceProject)
        {
            Line = line; // see HeaderInsertionRequest: the Plugin's Draw* guards null, preserving "null → no draw"
            Design = design;
            RackId = rackId;
            RackName = rackName;
            View = view;
            Section = section;
            SourceProject = sourceProject; // library wrapper metadata to carry into the embed (I-11); null for a new design
            SetLegacySingleView(Kind, view, section);
        }

        public override RackSystemKind Kind => RackSystemKind.Cantilever;

        /// <summary>The resolved line the window produced. The host draws THIS, and never re-resolves it.</summary>
        public CantileverLineAssembly Line { get; }

        public CantileverLineDesign Design { get; }

        public string RackId { get; }

        public string RackName { get; }

        /// <summary>The requested view, or null on an update (in-place redraw of every existing view).</summary>
        public string View { get; }

        /// <summary>The station index for a lateral; −1 for the frontal, the planta and an update.</summary>
        public int Section { get; }

        public RackProject SourceProject { get; }
    }

    /// <summary>
    /// Insert a selective-rack view (<see cref="RackSystemKind.SelectiveRack"/>). Mirrors the old
    /// <c>RackSelectivoCommands.DrawSelectiveView(View, System, Design, RackId, RackName)</c>.
    /// </summary>
    public sealed class SelectiveInsertionRequest : RackInsertionRequest
    {
        public SelectiveInsertionRequest(
            SelectiveRackSystem system, SelectivePalletDesign design, string rackId, string rackName, string view,
            string sealedDesignJson = null, RackCatalog products = null)
        {
            SealedDesignJson = sealedDesignJson;
            Products = products;
            System = system; // see HeaderInsertionRequest: the Plugin's Draw* guards null, preserving "null → no draw"
            Design = design;
            RackId = rackId;
            RackName = rackName;
            View = view;
            SetLegacySingleView(Kind, view, -1);

            // A Selective lateral carries its post as its section, and the historical single-view request has none: it decoded to
            // NO address, so the host saw an empty request (ONE_RACK_REQUIRED, 0/0). The editor's first lateral is the first
            // post, exactly as the Dynamic editor's already is (its negative section coerces to post 0); the batch dialog is
            // how any other post is chosen (G16 C16-01).
            if (Views.Count == 0 && string.Equals(view, RackEmbedDocument.ViewLateral, StringComparison.OrdinalIgnoreCase))
            {
                SetSingleView(RackViewAddress.Post(0));
            }
        }

        public override RackSystemKind Kind => RackSystemKind.SelectiveRack;

        /// <summary>The document to write as it is (a new rack with links, I-74 Lote 03); null: the one of the design.</summary>
        public string SealedDesignJson { get; }

        /// <summary>The products to draw with; null: the ones the insertion loads.</summary>
        public RackCatalog Products { get; }

        public SelectiveRackSystem System { get; }

        public SelectivePalletDesign Design { get; }

        public string RackId { get; }

        public string RackName { get; }

        public string View { get; }
    }
}
