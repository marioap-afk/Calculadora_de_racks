using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>The resolver of the variables of a picking tower (I-79 Lote 8, ADR-0079): the one of every system (<see cref="EffectiveDesigns"/>), with its design.</summary>
    public static class PickTowerEffectiveDesign
    {
        /// <summary>
        /// The design with what the variables of the drawing give (<paramref name="registry"/> as it was read there). <paramref name="catalog"/> tells
        /// which safety element is of which family: a tower whose safety a variable governs needs it (Lote 10).
        /// </summary>
        public static EffectiveDesignResult<PickTowerRack> Resolve(PickTowerRack design, ProjectVariablesReadResult registry, RackCatalog catalog)
            => EffectiveDesigns.Resolve(LinkedRackDesign.Of(design), registry, catalog).As(effective => effective.PickTower);

        /// <summary>The same with the register as a document, for who already read it: null is a drawing with no variables.</summary>
        public static EffectiveDesignResult<PickTowerRack> ResolveDocument(PickTowerRack design, ProjectVariablesDocument registry, RackCatalog catalog)
            => Resolve(design, registry == null ? ProjectVariablesReadResult.Absent() : ProjectVariablesReadResult.Readable(registry), catalog);
    }
}
