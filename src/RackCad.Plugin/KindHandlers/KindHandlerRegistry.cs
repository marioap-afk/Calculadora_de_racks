using System.Collections.Generic;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Plugin.KindHandlers
{
    /// <summary>
    /// Explicit, immutable registry mapping the persisted <see cref="RackEmbedDocument.Kind"/> string to the Plugin
    /// operations for that rack type (edit, BOM, restamp). It replaces the per-consumer <c>switch (embed.Kind)</c>
    /// / <c>if</c> chains that RACKEDITAR, RACKBOMTOTAL and the copy restamp each repeated (auditoría E2).
    ///
    /// Handlers are listed BY HAND in <see cref="Default"/>, in a stable, documented order — no reflection, no
    /// assembly scanning. The registration invariants (no null handler, no blank key, no duplicate key) and the
    /// lookups live in the pure, unit-tested <see cref="KindDispatch{T}"/>: the generic guards are covered by tests,
    /// and a mistake in the <see cref="Default"/> list itself is rejected the moment the registry is first built
    /// (fail-fast at Plugin load, not a silent partial registry). <see cref="Handlers"/> is genuinely read-only (no
    /// cast-to-mutable path). Lookups never throw: a missing handler is surfaced by the CALLER via
    /// <see cref="KindHandlerDispatch"/>, which prints the historic "tipo de rack no reconocido" message, so no
    /// operation continues silently with an unknown kind.
    ///
    /// This is a PLUGIN registry for AutoCAD operations; it is NOT the Application-layer <c>SystemRegistry</c>
    /// (persistence, validation, library, keyed by <c>RackSystemKind</c>). The two live in different layers with
    /// different vocabularies and are deliberately kept separate.
    /// </summary>
    internal sealed class KindHandlerRegistry
    {
        private readonly KindDispatch<IRackKindHandler> _dispatch;

        public KindHandlerRegistry(IEnumerable<IRackKindHandler> handlers)
            => _dispatch = new KindDispatch<IRackKindHandler>(handlers, handler => handler.Kind);

        /// <summary>The registered handlers in declaration order (for inventory / verification). Read-only.</summary>
        public IReadOnlyList<IRackKindHandler> Handlers => _dispatch.Items;

        /// <summary>Case-sensitive lookup, mirroring the consumers' <c>switch (embed.Kind)</c>. Never throws.</summary>
        public bool TryGet(string kind, out IRackKindHandler handler) => _dispatch.TryGet(kind, out handler);

        /// <summary>Case-INSENSITIVE lookup for the one consumer that compared kinds with OrdinalIgnoreCase
        /// (<see cref="RackEnvelopeRestamp"/>). Never throws.</summary>
        public bool TryGetIgnoreCase(string kind, out IRackKindHandler handler) => _dispatch.TryGetIgnoreCase(kind, out handler);

        /// <summary>Resolve handlers for EVERY kind up front (ordinal), or return false with the first unresolved
        /// kind — the preflight RACKBOMTOTAL uses to abort before showing a partial BOM. Never throws for a miss.</summary>
        public bool TryResolveAll(IReadOnlyList<string> kinds, out IReadOnlyList<IRackKindHandler> handlers, out string firstUnresolved)
            => _dispatch.TryResolveAll(kinds, out handlers, out firstUnresolved);

        /// <summary>
        /// The single, explicit composition root: the eleven embedded kinds in canonical order — selective, dynamic and,
        /// immediately after it, Push Back (which composes the dynamic structure), then Cantilever (I-37D), then
        /// cabecera and cama (the original four kept the order the former RACKEDITAR / RACKBOMTOTAL switches used), and
        /// last the picking tower (I-79 Lote 4, ADR-0073), the mezzanine (I-78 L05, ADR-0077), the loose beam (I-88, ADR-0085), the loose column (ADR-0086) and the rigid frame (ADR-0087).
        /// <c>Larguero</c> has no embed discriminator and no draw block, so it is deliberately ABSENT — an unknown
        /// kind resolves to no handler.
        /// </summary>
        public static KindHandlerRegistry Default { get; } = new KindHandlerRegistry(new IRackKindHandler[]
        {
            new SelectiveKindHandler(),
            new DynamicKindHandler(),
            new PushBackKindHandler(),
            new CantileverKindHandler(),
            new CabeceraKindHandler(),
            new CamaKindHandler(),
            new PickTowerKindHandler(),
            new MezzanineKindHandler(),
            new SteelBeamKindHandler(),
            new SteelColumnKindHandler(),
            new SteelFrameKindHandler(),
        });
    }
}
