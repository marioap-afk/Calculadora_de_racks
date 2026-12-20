using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-76: what the page «Plantillas» does to a Push Back that uses a template, the same as to a Dinámico
    /// (<see cref="DynamicDraftEditor.UpdateCabeceraTemplate"/>): through its draft, refused without changing anything, recomposed by the caller.
    /// </summary>
    public sealed partial class PushBackDraftEditor
    {
        /// <summary>The rack takes <paramref name="template"/>, the new version of the one it uses.</summary>
        public string UpdateCabeceraTemplate(DrawingCabeceraTemplate template) => TakeCabeceraTemplate(template?.Id, template);

        /// <summary>The rack stops using the template <paramref name="id"/> and takes <paramref name="other"/> in its place.</summary>
        public string ReplaceCabeceraTemplate(string id, DrawingCabeceraTemplate other) => TakeCabeceraTemplate(id, other);

        /// <summary>
        /// The rack stops using the template <paramref name="id"/> and keeps, as cabeceras of its own, the ones it gave it
        /// (<see cref="DynamicCabeceraTemplate.OwnCopies"/>), through the module edit of the rack like any cabecera of its own. A template of a
        /// fixed height leaves it as the manual height, so the rack stays as it is.
        /// </summary>
        public string ReleaseCabeceraTemplate(string id)
        {
            if (!DrawingCabeceraTemplates.SameId(State.CabeceraTemplate?.Id, id)) return null;
            if (System?.Structure == null) return "El rack todavía no tiene geometría resuelta.";
            var copies = DynamicCabeceraTemplate.OwnCopies(System.Structure, Catalog, out var reason);
            if (copies == null) return reason;
            var session = Composite.SideA.ModuleSession;
            foreach (var (moduleId, cabecera) in copies)
            {
                if (!session.SetHeaderConfiguration(moduleId, cabecera)) return "No se pudo dejar como propia la cabecera de un módulo.";
            }

            Composite.SideA.CommitModuleEdits();
            State.Advanced.ManualHeaderHeightOverride = DynamicCabeceraTemplate.HeightOverride(State.CabeceraTemplate, State.Advanced.ManualHeaderHeightOverride);
            // I-74 Lote 25 (ADR-0078): and one that gives the peralte leaves it as the peralte of the rack, unless a variable governs that one.
            if (DynamicCabeceraTemplate.PeralteOverride(State.CabeceraTemplate, State.HeaderConstruction) is double given && !IsLinked(ProjectVariables.PushBackLinkedProperties.PostPeralte))
                State.PostPeralte = given;
            State.CabeceraTemplate = null;
            return null;
        }

        // The template the rack uses («id») becomes «template»: a new version, or another template. Nothing when the rack does not use «id».
        private string TakeCabeceraTemplate(string id, DrawingCabeceraTemplate template)
        {
            if (!DrawingCabeceraTemplates.SameId(State.CabeceraTemplate?.Id, id)) return null;
            var refusal = RackCabeceraTemplateChoice.Refusal(template, State.HeaderConstruction, System?.Structure);
            if (refusal != null) return refusal;
            State.CabeceraTemplate = DrawingCabeceraTemplates.CopyOf(template);
            State.PostCatalogId = RackCabeceraTemplateChoice.PostOf(template, State.PostCatalogId);
            return null;
        }
    }
}
