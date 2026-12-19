using System;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-76: what the page «Plantillas» does to a Dinámico that uses a template, through its draft like its own «Actualizar»: it takes the new
    /// version, another template, or keeps what it has as cabeceras of its own. Each one refuses without changing anything, with the reason;
    /// the caller recomposes.
    /// </summary>
    public sealed partial class DynamicDraftEditor
    {
        /// <summary>The rack takes <paramref name="template"/>, the new version of the one it uses.</summary>
        public string UpdateCabeceraTemplate(DrawingCabeceraTemplate template) => TakeCabeceraTemplate(template?.Id, template);

        /// <summary>The rack stops using the template <paramref name="id"/> and takes <paramref name="other"/> in its place.</summary>
        public string ReplaceCabeceraTemplate(string id, DrawingCabeceraTemplate other) => TakeCabeceraTemplate(id, other);

        /// <summary>
        /// The rack stops using the template <paramref name="id"/> and keeps, as cabeceras of its own, the ones it gave it
        /// (<see cref="DynamicCabeceraTemplate.OwnCopies"/>). A template of a fixed height leaves it as the manual height, and one that gives
        /// the peralte leaves it as the peralte of the rack, so the rack stays as it is.
        /// </summary>
        public string ReleaseCabeceraTemplate(string id)
        {
            if (!DrawingCabeceraTemplates.SameId(CabeceraTemplate?.Id, id)) return null;
            if (System == null || Design == null) return "El rack todavía no tiene geometría resuelta.";
            var copies = DynamicCabeceraTemplate.OwnCopies(System, Catalog, out var reason);
            if (copies == null) return reason;

            // The design is the draft's own: a copy of it takes the cabeceras, so nothing that was handed out changes.
            var store = new RackProjectStore();
            var design = store.Deserialize(store.Serialize(RackProject.ForDynamic(Design)))?.DynamicDesign;
            if (design == null) return "No se pudo copiar el diseño.";
            foreach (var (moduleId, cabecera) in copies)
            {
                var module = design.Modules.FirstOrDefault(m => m != null && string.Equals(m.ModuleId, moduleId, StringComparison.Ordinal));
                if (module == null) continue;
                module.UseCalculatedHeaderConfiguration = false;
                module.HeaderConfiguration = cabecera;
            }

            design.CabeceraTemplate = null;
            Design = design;
            ManualHeaderHeight = DynamicCabeceraTemplate.HeightOverride(CabeceraTemplate, ManualHeaderHeight);
            // I-74 Lote 25 (ADR-0078): and one that gives the peralte leaves it as the peralte of the rack, unless a variable governs that one.
            if (DynamicCabeceraTemplate.PeralteOverride(CabeceraTemplate, HeaderConstruction) is double given && !IsLinked(ProjectVariables.DynamicLinkedProperties.PostPeralte))
                PostPeralte = given;
            CabeceraTemplate = null;
            return null;
        }

        // The template the rack uses («id») becomes «template»: a new version, or another template. Nothing when the rack does not use «id».
        private string TakeCabeceraTemplate(string id, DrawingCabeceraTemplate template)
        {
            if (!DrawingCabeceraTemplates.SameId(CabeceraTemplate?.Id, id)) return null;
            var refusal = RackCabeceraTemplateChoice.Refusal(template, HeaderConstruction, System);
            if (refusal != null) return refusal;
            CabeceraTemplate = DrawingCabeceraTemplates.CopyOf(template);
            PostCatalogId = RackCabeceraTemplateChoice.PostOf(template, PostCatalogId);
            return null;
        }
    }
}
