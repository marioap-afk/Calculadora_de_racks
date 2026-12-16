using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>The resolver of the variables of a loose cabecera (I-74 Lote 20, ADR-0064 §2): the one of every system (<see cref="EffectiveDesigns"/>), with its design.</summary>
    public static class CabeceraEffectiveDesign
    {
        /// <summary>The design with what the variables of the drawing give (<paramref name="registry"/> as it was read there).</summary>
        public static EffectiveDesignResult<RackFrameConfiguration> Resolve(RackFrameConfiguration design, ProjectVariablesReadResult registry, RackCatalog catalog)
            => EffectiveDesigns.Resolve(LinkedRackDesign.Of(design), registry, catalog).As(effective => effective.Cabecera);

        /// <summary>The same with the register as a document, for who already read it: null is a drawing with no variables.</summary>
        public static EffectiveDesignResult<RackFrameConfiguration> ResolveDocument(RackFrameConfiguration design, ProjectVariablesDocument registry, RackCatalog catalog)
            => Resolve(design, registry == null ? ProjectVariablesReadResult.Absent() : ProjectVariablesReadResult.Readable(registry), catalog);
    }
}
