using System;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Domain.Systems.Dynamic;

namespace RackCad.Application.Systems.Dynamic
{
    /// <summary>The resolver of the variables of a Dinámico (I-74 Lote 15, ADR-0064 §2): the one of every system (<see cref="EffectiveDesigns"/>), with its design.</summary>
    public static class DynamicEffectiveDesign
    {
        /// <summary>
        /// What RACKEDITAR says instead of opening the classic editor on a rack with fields governed by variables: that editor is Legacy
        /// (ADR-0052), knows no link and would drop them all when it saves. Null for any other, and for a design that cannot be read.
        /// </summary>
        public static string ClassicEditNotice(string designJson)
        {
            try
            {
                return !string.IsNullOrWhiteSpace(designJson) && LinkedRackDesign.Of(new RackProjectStore().Deserialize(designJson)) is { HasLinks: true }
                    ? "Este rack tiene campos gobernados por variables: se edita en la ventana RackCad (comando RACKCAD), no en el editor clásico."
                    : null;
            }
            catch (InvalidOperationException)
            {
                return null; // the classic path reports its own failure, as it always did
            }
        }

        /// <summary>The same with the register as a document, for who already read it: null is a drawing with no variables.</summary>
        public static EffectiveDesignResult<DynamicRackDesign> ResolveDocument(DynamicRackDesign design, ProjectVariablesDocument registry, RackCatalog catalog)
            => Resolve(design, registry == null ? ProjectVariablesReadResult.Absent() : ProjectVariablesReadResult.Readable(registry), catalog);

        /// <summary>The design with what the variables of the drawing give (<paramref name="registry"/> as it was read there).</summary>
        public static EffectiveDesignResult<DynamicRackDesign> Resolve(DynamicRackDesign design, ProjectVariablesReadResult registry, RackCatalog catalog)
            => EffectiveDesigns.Resolve(LinkedRackDesign.Of(design), registry, catalog).As(effective => effective.Dynamic);
    }
}
