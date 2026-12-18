using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Domain.Systems.FlowBed;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>The resolver of the variables of a loose cama (I-74 Lote 20, ADR-0064 §2): the one of every system (<see cref="EffectiveDesigns"/>), with its design.</summary>
    public static class CamaEffectiveDesign
    {
        /// <summary>The design with what the variables of the drawing give (<paramref name="registry"/> as it was read there).</summary>
        public static EffectiveDesignResult<FlowBedConfiguration> Resolve(FlowBedConfiguration design, ProjectVariablesReadResult registry, RackCatalog catalog)
            => EffectiveDesigns.Resolve(LinkedRackDesign.Of(design), registry, catalog).As(effective => effective.Cama);

        /// <summary>The same with the register as a document, for who already read it: null is a drawing with no variables.</summary>
        public static EffectiveDesignResult<FlowBedConfiguration> ResolveDocument(FlowBedConfiguration design, ProjectVariablesDocument registry, RackCatalog catalog)
            => Resolve(design, registry == null ? ProjectVariablesReadResult.Absent() : ProjectVariablesReadResult.Readable(registry), catalog);
    }
}
