using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Domain.Systems.PushBack;

namespace RackCad.Application.Systems.PushBack
{
    /// <summary>The resolver of the variables of a Push Back (I-74 Lote 17, ADR-0064 §2): the one of every system (<see cref="EffectiveDesigns"/>), with its design.</summary>
    public static class PushBackEffectiveDesign
    {
        /// <summary>The design with what the variables of the drawing give (<paramref name="registry"/> as it was read there).</summary>
        public static EffectiveDesignResult<PushBackDesign> Resolve(PushBackDesign design, ProjectVariablesReadResult registry, RackCatalog catalog)
            => EffectiveDesigns.Resolve(LinkedRackDesign.Of(design), registry, catalog).As(effective => effective.PushBack);

        /// <summary>The same with the register as a document, for who already read it: null is a drawing with no variables.</summary>
        public static EffectiveDesignResult<PushBackDesign> ResolveDocument(PushBackDesign design, ProjectVariablesDocument registry, RackCatalog catalog)
            => Resolve(design, registry == null ? ProjectVariablesReadResult.Absent() : ProjectVariablesReadResult.Readable(registry), catalog);
    }
}
