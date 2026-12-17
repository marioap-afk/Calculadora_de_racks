using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// The variables and formulas of a template of the drawing in words, for the page «Plantillas de dibujo» (I-74 Lote 21, ADR-0066): each field with
    /// what gives it, as it is typed in its box («=ALTO + 6»).
    /// </summary>
    public static class TemplateLinkFacts
    {
        private const string Unknown = "una variable que el dibujo ya no tiene";

        /// <summary>One per field that a variable or a formula governs, in the order of the window; empty when there is none.</summary>
        public static IReadOnlyList<DrawingTemplateFact> Of(TemplateLinks links, ProjectVariablesReadResult variables)
        {
            if (links == null || links.IsEmpty) return Array.Empty<DrawingTemplateFact>();
            // Each field offers the variables of its own type: the lists of the cabecera and the ones of a level.
            var offered = new[] { LinkedPropertyOptions.ForCabecera(variables, out _), LinkedPropertyOptions.ForSystemTemplate(variables, out _) };
            var sources = links.ToDictionary();
            return links.Properties.Select(property => new DrawingTemplateFact(
                SelectiveLinkedPropertyLabels.Title(property) ?? property.Value, SourceText(sources[property.Value], SymbolsOf(property, offered)))).ToList();
        }

        /// <summary>What <paramref name="shown"/> changes of <paramref name="drawn"/>, one item per field; empty when they are the same.</summary>
        public static IReadOnlyList<string> Changes(TemplateLinks drawn, TemplateLinks shown, ProjectVariablesReadResult variables)
        {
            var (was, now) = (Of(drawn, variables), Of(shown, variables));
            return now.Where(fact => !was.Contains(fact)).Select(fact => fact.Label + " con " + fact.Value)
                .Concat(was.Where(fact => now.All(other => other.Label != fact.Label)).Select(fact => fact.Label + " sin variable")).ToList();
        }

        private static string SourceText(string link, SymbolTable symbols)
        {
            if (!DesignLinks.TryRead(link, out var source)) return "un vínculo que esta versión no conoce";
            var expression = source.IsExpression ? source.Expression : BoundExpression.Reference(SymbolId.ProjectVariable(source.VariableId.Value));
            return symbols == null || BoundExpressionDependencies.DirectDependencies(expression).Any(symbol => !symbols.TryGet(symbol, out _))
                ? Unknown : "=" + ExpressionFormatter.Format(expression, symbols);
        }

        // The names of the variables that field offers; null when the ones of the drawing cannot be read.
        private static SymbolTable SymbolsOf(PropertyId property, IReadOnlyList<IReadOnlyDictionary<PropertyId, LinkedPropertyOptionsResult>> offered)
            => offered.Select(options => options.TryGetValue(SelectivePlace.BaseOf(property), out var ofField) ? ofField.AuthoringContext?.ExpressionContext.Symbols : null)
                .FirstOrDefault(symbols => symbols != null);
    }
}
