using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Domain.Systems.Dynamic;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// How a Dinámico of the library opens in a drawing: the design with the links that hold here and the values their variables give, or none
    /// (<see cref="Read"/> null: it opens with its numbers), and what the window says about it.
    /// </summary>
    public sealed record DynamicTemplatePlan(EffectiveDesignResult<DynamicRackDesign> Read, string Notice);

    /// <summary>
    /// The links of a Dinámico of the library (I-74 Lote 16; decision 12 of the Owner, ADR-0057), with the rules and the words of the Selectivo
    /// (<see cref="SelectiveTemplateFormulas"/>).
    /// </summary>
    public static class DynamicTemplateFormulas
    {
        /// <summary>The formulas of the links of <paramref name="draft"/>, with the names <paramref name="optionsOf"/> offers for each field.</summary>
        public static SelectiveTemplateCapture Capture(DynamicDraftEditor draft, System.Func<PropertyId, LinkedPropertyOptionsResult> optionsOf)
            => SelectiveTemplateFormulas.Capture(draft.LinkedElements.ToDictionary(element => element, element => draft.StateOf(element)), optionsOf);

        /// <summary>
        /// How <paramref name="design"/> opens with those formulas and the variables of the drawing; null when there are none (it opens as any
        /// design). Nothing is written, and <paramref name="design"/> is not touched.
        /// </summary>
        public static DynamicTemplatePlan Plan(DynamicRackDesign design, IReadOnlyDictionary<string, string> formulas, ProjectVariablesReadResult registry, RackCatalog catalog)
        {
            if (design == null || formulas == null || formulas.Count == 0) return null;
            var accreditation = UsableProjectVariablesRegistry.Accredit(registry);
            if (!accreditation.IsUsable) return Numbers(null, SelectiveTemplateFormulas.AgainText);

            var draft = new DynamicDraftEditor(catalog);
            var store = new RackProjectStore();
            draft.LoadFrom(store.Deserialize(store.Serialize(RackProject.ForDynamic(design))).DynamicDesign, string.Empty); // its own copy: the draft keeps it
            var (finals, notices) = SelectiveTemplateFormulas.Typed(formulas, accreditation.Registry,
                property => DynamicLinkedProperties.TryGet(property, out var row) && draft.ValueOf(property) is double value && double.IsFinite(value) ? (row, value) : null);
            if (finals.Count == 0) return new DynamicTemplatePlan(null, SelectiveTemplateFormulas.Join(notices));

            // The links go over the numbers of the template, and then every field takes what its variable gives here, all of them together: a
            // rack that cannot be made that way opens with its numbers.
            foreach (var pair in finals) draft.SetSource(new[] { pair.Key }, pair.Value, pair.Value.CommittedLiteral);
            if (!draft.Recompose()) return Numbers(draft.LastError);
            var read = DynamicEffectiveDesign.Resolve(draft.Design, registry, catalog);
            return read.IsSuccess ? new DynamicTemplatePlan(read, SelectiveTemplateFormulas.Join(notices)) : Numbers(read.Error);
        }

        private static DynamicTemplatePlan Numbers(string why, string then = null)
            => new DynamicTemplatePlan(null, SelectiveTemplateFormulas.Join(new[] { SelectiveTemplateFormulas.NumbersText(why), then }));
    }
}
