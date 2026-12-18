using RackCad.Application.Persistence;
using RackCad.Domain.Systems.Cantilever;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>The resolver of the variables of a Cantilever (I-74 Lote 20, ADR-0064 §2): the one of every system (<see cref="EffectiveDesigns"/>), with its design.</summary>
    public static class CantileverEffectiveDesign
    {
        /// <summary>The design with what the variables of the drawing give (<paramref name="registry"/> as it was read there).</summary>
        public static EffectiveDesignResult<CantileverLineDesign> Resolve(CantileverLineDesign design, ProjectVariablesReadResult registry)
            => EffectiveDesigns.Resolve(LinkedRackDesign.Of(design), registry, null).As(effective => effective.Cantilever);

        /// <summary>The same with the register as a document, for who already read it: null is a drawing with no variables.</summary>
        public static EffectiveDesignResult<CantileverLineDesign> ResolveDocument(CantileverLineDesign design, ProjectVariablesDocument registry)
            => Resolve(design, registry == null ? ProjectVariablesReadResult.Absent() : ProjectVariablesReadResult.Readable(registry));
    }
}
