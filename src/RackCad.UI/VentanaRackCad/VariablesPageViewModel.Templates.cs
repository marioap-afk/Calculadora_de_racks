using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-74 Lote 21 (ADR-0066): the templates of the drawing that follow a variable, in the page «Variables». They use it as a rack does: they are
    /// listed with it, they stop its removal, and the racks that use them are among the ones «Actualizar» redraws.
    /// </summary>
    public sealed partial class VariablesPageViewModel
    {
        private TemplatesPreview _templates = TemplatesPreview.Nothing;

        /// <summary>«Abrir» of a template that uses a variable: the window shows it in «Plantillas».</summary>
        public event Action<string> OpenTemplateRequested;

        public string ConsumersTitle => Consumers.Any(consumer => consumer.TemplateId != null) ? "Racks y plantillas que la usan" : "Racks que la usan";

        /// <summary>«Abrir» of a rack or of a template of the list.</summary>
        public void OpenConsumer(VariableConsumerItem consumer)
        {
            if (consumer?.TemplateId != null) OpenTemplateRequested?.Invoke(consumer.TemplateId);
            else OpenRack(consumer?.RackId);
        }

        private IReadOnlyList<LinkedTemplateUse> TemplatesWhere(string key, Func<LinkedTemplateUse, VariableId, bool> uses)
            => _read != null && VariableId.TryParse(key, out var variable)
                ? (_read.Templates ?? Array.Empty<LinkedTemplateUse>()).Where(template => uses(template, variable)).ToList()
                : Array.Empty<LinkedTemplateUse>();

        private IReadOnlyList<LinkedTemplateUse> TemplatesOf(string key) => TemplatesWhere(key, (template, variable) => template.Reads(variable));

        private IReadOnlyList<LinkedTemplateUse> TemplatesInAFormula(string key) => TemplatesWhere(key, (template, variable) => template.ReadsInAFormula(variable));

        private static string TemplateWords(IReadOnlyList<LinkedTemplateUse> templates) => ProjectVariablesBatch.List(templates.Select(template => template.Words));

        // «Alto, Niveles (en una fórmula)».
        private static string FieldsOf(LinkedTemplateUse template, string key)
        {
            var variable = VariableId.Parse(key);
            return string.Join(", ", template.FieldsFollowing(variable).Concat(template.FieldsInAFormula(variable).Select(field => field + " (en una fórmula)")));
        }

        private void FillTemplateConsumers()
        {
            foreach (var template in TemplatesOf(_selected.Key))
                Consumers.Add(new VariableConsumerItem(null, "Plantilla «" + template.Name + "» · " + FieldsOf(template, _selected.Key)
                    + (template.Racks.Count == 0 ? " · ningún rack la usa" : " · en " + ProjectVariablesBatch.List(template.Racks.Select(rack => RackName(rack.RackId, rack.RackName)))),
                    "Abrir la plantilla " + template.Name + " en «Plantillas»", template.Id));
        }

        // The racks a change of the variable reaches: the ones that follow it, and the ones that use a template that does.
        private int RacksReached(string key)
            => (_workspace?.Variables.FirstOrDefault(v => string.Equals(v.Id.Value, key, StringComparison.OrdinalIgnoreCase))?.Consumers.Select(consumer => consumer.RackId)
                    ?? Array.Empty<string>())
                .Concat(TemplatesOf(key).SelectMany(template => template.Racks.Select(rack => rack.RackId))).Distinct(StringComparer.OrdinalIgnoreCase).Count();

        private string InTemplateFormulasText(string key)
        {
            var templates = TemplatesInAFormula(key);
            return (templates.Count == 1 ? "La usa " : "La usan ") + ProjectVariablesBatch.List(templates.Select(template => template.Words + " ("
                       + string.Join(", ", template.FieldsInAFormula(VariableId.Parse(key)).Select(InSentence)) + ")"))
                   + " dentro de una fórmula, así que no se puede eliminar: cambia antes esa fórmula en «Plantillas» y vuelve a leer esta página («Más…» › «Volver a leer del dibujo»).";
        }

        private string UnlinkWithTemplatesText(int racks, IReadOnlyList<VariableConsumerSummary> consumers, IReadOnlyList<LinkedTemplateUse> templates)
        {
            var one = racks + templates.Count == 1;
            return (one ? "La plantilla que la usa deja de seguirla y conserva su valor de ahora, "
                       : (racks == 0 ? "Las plantillas que la usan" : "Los racks y las plantillas que la usan") + " dejan de seguirla y conservan su valor de ahora, ")
                   + KeptText(_selected.Key) + ": "
                   + string.Join(", ", consumers.Select(c => RackName(c.RackId, c.RackName) + " (" + string.Join(", ", PropertyNames(c.PropertyIds).Select(InSentence)) + ")")
                       .Concat(templates.Select(template => template.Words + " (" + string.Join(", ", template.FieldsFollowing(VariableId.Parse(_selected.Key)).Select(InSentence)) + ")")))
                   + ". Después se elimina la variable. Va al borrador: el dibujo no cambia hasta «Actualizar».";
        }

        // «La plantilla «Estándar» toma los valores nuevos. », before the racks the draft redraws.
        private string TemplatesText => _templates.Templates.Count == 0 ? string.Empty
            : (_templates.Templates.Count == 1 ? "La plantilla " : "Las plantillas ") + ProjectVariablesBatch.List(_templates.Templates.Select(name => "«" + name + "»"))
              + (_templates.Templates.Count == 1 ? " toma" : " toman") + " los valores nuevos. ";
    }
}
