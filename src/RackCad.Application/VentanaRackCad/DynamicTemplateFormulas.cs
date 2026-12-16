using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.StructuralSections;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Cantilever;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.FlowBed;
using RackCad.Domain.Systems.PushBack;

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

        /// <summary>
        /// How <paramref name="design"/> opens with those formulas and the variables of the drawing; null when there are none (it opens as any
        /// design). Nothing is written, and <paramref name="design"/> is not touched.
        /// </summary>
        public static DynamicTemplatePlan Plan(DynamicRackDesign design, IReadOnlyDictionary<string, string> formulas, ProjectVariablesReadResult registry, RackCatalog catalog)
        {
            if (design == null) return null;
            var plan = LinkedTemplateFormulas.Plan(() =>
            {
                var draft = new DynamicDraftEditor(catalog);
                draft.LoadFrom(LinkedRackDesign.Of(design).Copy().Dynamic, string.Empty); // its own copy: the draft keeps it
                return draft;
            }, formulas, registry, catalog);
            return plan == null ? null : new DynamicTemplatePlan(plan.Value.Read?.As(effective => effective.Dynamic), plan.Value.Notice);
        }
    }

    /// <summary>The same for a Push Back of the library (I-74 Lote 17).</summary>
    public sealed record PushBackTemplatePlan(EffectiveDesignResult<PushBackDesign> Read, string Notice);

    /// <summary>The links of a Push Back of the library (I-74 Lote 17), as those of a Dinámico.</summary>
    public static class PushBackTemplateFormulas
    {
        /// <summary>How <paramref name="design"/> opens with those formulas and the variables of the drawing; null when there are none. Nothing is written.</summary>
        public static PushBackTemplatePlan Plan(PushBackDesign design, IReadOnlyDictionary<string, string> formulas, ProjectVariablesReadResult registry, RackCatalog catalog)
        {
            if (design == null) return null;
            var plan = LinkedTemplateFormulas.Plan(() =>
            {
                var draft = new PushBackDraftEditor(catalog);
                return draft.LoadFrom(LinkedRackDesign.Of(design).Copy().PushBack, string.Empty) ? draft : null;
            }, formulas, registry, catalog);
            return plan == null ? null : new PushBackTemplatePlan(plan.Value.Read?.As(effective => effective.PushBack), plan.Value.Notice);
        }
    }

    /// <summary>The same for a Cantilever of the library (I-74 Lote 20).</summary>
    public sealed record CantileverTemplatePlan(EffectiveDesignResult<CantileverLineDesign> Read, string Notice);

    /// <summary>The links of a Cantilever of the library (I-74 Lote 20), as those of a Dinámico; its profiles are of its own catalogue.</summary>
    public static class CantileverTemplateFormulas
    {
        /// <summary>How <paramref name="design"/> opens with those formulas and the variables of the drawing; null when there are none. Nothing is written.</summary>
        public static CantileverTemplatePlan Plan(
            CantileverLineDesign design, IReadOnlyDictionary<string, string> formulas, ProjectVariablesReadResult registry, StructuralSectionCatalog sections)
        {
            if (design == null || sections == null) return null;
            var plan = LinkedTemplateFormulas.Plan(() =>
            {
                var draft = new CantileverDraftEditor(sections);
                draft.Load(design, null); // it copies it
                return draft;
            }, formulas, registry, null);
            return plan == null ? null : new CantileverTemplatePlan(plan.Value.Read?.As(effective => effective.Cantilever), plan.Value.Notice);
        }
    }

    /// <summary>The same for a loose cama of the library (I-74 Lote 20).</summary>
    public sealed record CamaTemplatePlan(EffectiveDesignResult<FlowBedConfiguration> Read, string Notice);

    /// <summary>The links of a loose cama of the library (I-74 Lote 20), as those of a Dinámico.</summary>
    public static class CamaTemplateFormulas
    {
        /// <summary>How <paramref name="bed"/> opens with those formulas and the variables of the drawing; null when there are none. Nothing is written.</summary>
        public static CamaTemplatePlan Plan(FlowBedConfiguration bed, IReadOnlyDictionary<string, string> formulas, ProjectVariablesReadResult registry, RackCatalog catalog)
        {
            if (bed == null) return null;
            var plan = LinkedTemplateFormulas.Plan(() => new CamaDraftEditor(catalog, bed, null), formulas, registry, catalog); // it copies it
            return plan == null ? null : new CamaTemplatePlan(plan.Value.Read?.As(effective => effective.Cama), plan.Value.Notice);
        }
    }

    /// <summary>The same for a loose cabecera of the library (I-74 Lote 20).</summary>
    public sealed record CabeceraTemplatePlan(EffectiveDesignResult<RackFrameConfiguration> Read, string Notice);

    /// <summary>The links of a loose cabecera of the library (I-74 Lote 20), as those of a Dinámico.</summary>
    public static class CabeceraTemplateFormulas
    {
        /// <summary>How <paramref name="cabecera"/> opens with those formulas and the variables of the drawing; null when there are none. Nothing is written.</summary>
        public static CabeceraTemplatePlan Plan(
            RackFrameConfiguration cabecera, IReadOnlyDictionary<string, string> formulas, ProjectVariablesReadResult registry, RackCatalog catalog)
        {
            if (cabecera == null) return null;
            var plan = LinkedTemplateFormulas.Plan(
                () => new CabeceraDraftEditor(cabecera, catalog, HeaderTemplateLibrary.Load(), null), formulas, registry, catalog); // it copies it
            return plan == null ? null : new CabeceraTemplatePlan(plan.Value.Read?.As(effective => effective.Cabecera), plan.Value.Notice);
        }
    }

    /// <summary>What all of them do with the draft of their editor (ADR-0057).</summary>
    public static class LinkedTemplateFormulas
    {
        /// <summary>The formulas of the links of <paramref name="draft"/>, with the names <paramref name="optionsOf"/> offers for each field.</summary>
        public static SelectiveTemplateCapture Capture(LinkedDraftEditor draft, System.Func<PropertyId, LinkedPropertyOptionsResult> optionsOf)
            => SelectiveTemplateFormulas.Capture(draft.LinkedElements.ToDictionary(element => element, element => draft.StateOf(element)), optionsOf);

        // Null when there are no formulas; a null read opens the design with its numbers, and the notice says why.
        internal static (EffectiveDesignResult<LinkedRackDesign> Read, string Notice)? Plan(
            System.Func<LinkedDraftEditor> open, IReadOnlyDictionary<string, string> formulas, ProjectVariablesReadResult registry, RackCatalog catalog)
        {
            if (formulas == null || formulas.Count == 0) return null;
            var accreditation = UsableProjectVariablesRegistry.Accredit(registry);
            if (!accreditation.IsUsable) return Numbers(null, SelectiveTemplateFormulas.AgainText);
            if (open() is not { } draft) return null; // it cannot be opened at all, and who opens it says why

            // A field may be there only because the one it depends on has its link (the height of a stop, with the end plate of its arm in a
            // variable: Lote 20): what is not there yet is typed after the others.
            var pending = new Dictionary<string, string>(formulas, System.StringComparer.Ordinal);
            var notices = new List<string>();
            var linked = false;
            while (pending.Where(pair => Number(draft, pair.Key).HasValue).ToDictionary(pair => pair.Key, pair => pair.Value) is { Count: > 0 } there)
            {
                foreach (var token in there.Keys) pending.Remove(token);
                var (finals, said) = SelectiveTemplateFormulas.Typed(there, accreditation.Registry,
                    property => DraftLinkedProperties.TryGet(property, out var row) && Number(draft, property.Value) is double value ? (row, value) : null);
                notices.AddRange(said);

                // The links go over the numbers of the template, and then every field takes what its variable gives here, all of them together: a
                // rack that cannot be made that way opens with its numbers.
                foreach (var pair in finals) draft.SetSource(new[] { pair.Key }, pair.Value, pair.Value.CommittedLiteral);
                linked |= finals.Count > 0;
                foreach (var pair in there)
                {
                    var property = PropertyId.Parse(pair.Key);
                    if (CantileverLinkedProperties.WaitingStop(property, pair.Value) is double number)
                        draft.SetSource(new[] { property }, LinkedPropertyEditState.Literal(number), number);
                }
            }

            if (!linked) return (null, SelectiveTemplateFormulas.Join(notices));
            if (!draft.ComposeLinks(out var error)) return Numbers(error);
            var read = EffectiveDesigns.Resolve(draft.ComposedDesign, registry, catalog);
            return read.IsSuccess ? (read, SelectiveTemplateFormulas.Join(notices)) : Numbers(read.Error);
        }

        private static double? Number(LinkedDraftEditor draft, string token)
            => PropertyId.TryParse(token, out var property) && draft.ValueOf(property) is double value && double.IsFinite(value) ? value : null;

        private static (EffectiveDesignResult<LinkedRackDesign> Read, string Notice) Numbers(string why, string then = null)
            => (null, SelectiveTemplateFormulas.Join(new[] { SelectiveTemplateFormulas.NumbersText(why), then }));
    }
}
