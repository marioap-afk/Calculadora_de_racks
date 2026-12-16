using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Dynamic;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// The links a Dinámico has in its design (I-74 Lote 15, ADR-0064): how they are read and written, what each one gives and which ones a
    /// variable governs. The inspection of a source is the one of every system (<see cref="LinkedPropertyInspection"/>).
    /// </summary>
    internal static class DynamicLinks
    {
        /// <summary>True when the design has a field governed by a variable or by a formula.</summary>
        internal static bool Any(DynamicRackDesign design) => design != null && design.ValueLinks.Count > 0;

        /// <summary>The property and the source of a link of a design; false for one this version cannot read.</summary>
        internal static bool TryRead(string token, string text, out DynamicLinkedProperty row, out LinkedPropertySource source)
        {
            source = null;
            if (!PropertyId.TryParse(token, out var property) || !DynamicLinkedProperties.TryGet(property, out row))
            {
                row = null;
                return false;
            }

            var link = ValueLinksJson.Read(text);
            if (string.Equals(link?.Kind, SelectivePropertyValueDocument.ProjectVariableKind, StringComparison.Ordinal)
                && VariableId.TryParse(link.VariableId, out var variable))
            {
                source = LinkedPropertySource.Reference(variable);
            }
            else if (string.Equals(link?.Kind, SelectivePropertyValueDocument.ExpressionKind, StringComparison.Ordinal) && link.Expression != null)
            {
                source = LinkedPropertySource.FromExpression(link.Expression);
            }

            return source != null;
        }

        /// <summary>The text the design keeps for a source.</summary>
        internal static string Write(LinkedPropertySource source)
            => ValueLinksJson.Write(source.IsExpression
                ? SelectivePropertyValueDocument.FromExpression(source.Expression)
                : SelectivePropertyValueDocument.ToProjectVariable(source.VariableId.Value));

        /// <summary>What every link of the design gives, in the order of its identities, with the verdict of the rack.</summary>
        internal static RackRepairabilityAssessment Assess(DynamicRackDesign design, UsableProjectVariablesRegistry registry, RackCatalog catalog = null)
        {
            if (design == null) throw new ArgumentNullException(nameof(design));
            if (registry == null) throw new ArgumentNullException(nameof(registry));
            var inspections = new List<BindingInspection>();
            RegistryEvaluation evaluation = null;
            foreach (var token in design.ValueLinks.Keys.OrderBy(key => key, StringComparer.Ordinal))
            {
                evaluation ??= RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(registry));
                inspections.Add(Inspect(design, token, registry, evaluation, catalog));
            }

            return RackRepairabilityAssessment.Of(inspections,
                SelectiveFormedOnlyBinding.Refusal(design.HeaderConstruction, design.ValueLinks.ContainsKey(DynamicLinkedProperties.PostPeralte.Value),
                    design.ValueLinks.ContainsKey(DynamicLinkedProperties.Post.Value)));
        }

        /// <summary>What is wrong with a link, with its field by its name and never by an identity; null for none.</summary>
        internal static string Say(BindingInspection link)
        {
            if (link?.Detail == null) return null;
            var said = link.Detail.Replace("la variable de proyecto '" + link.RawVariableId + "'", "su variable de proyecto", StringComparison.Ordinal);
            return DynamicLinkedProperties.TryGet(link.PropertyId, out _)
                ? said.Replace("propiedad '" + link.PropertyId + "'", "«" + SelectiveLinkedPropertyLabels.Title(link.PropertyId) + "»", StringComparison.Ordinal)
                : said;
        }

        private static BindingInspection Inspect(
            DynamicRackDesign design, string token, UsableProjectVariablesRegistry registry, RegistryEvaluation evaluation, RackCatalog catalog)
        {
            var link = ValueLinksJson.Read(design.ValueLinks[token]);
            if (!PropertyId.TryParse(token, out var property) || !DynamicLinkedProperties.TryGet(property, out var row))
            {
                return BindingInspection.UnknownProperty(token, property,
                    "declara un vinculo sobre una propiedad que esta version no conoce ('" + (token ?? "<null>") + "').");
            }

            return DynamicLinkedProperties.Exists(design, row, catalog)
                ? LinkedPropertyInspection.InspectSource(token, property, row, link, registry, evaluation)
                : BindingInspection.UnusableTarget(token, property, link?.VariableId, "propiedad '" + property + "': " + DynamicLinkedProperties.MissingText(design, row) + ".");
        }

        /// <summary>The properties whose link names <paramref name="variable"/>, directly or in its formula, in the order of their identities.</summary>
        internal static IReadOnlyList<PropertyId> PropertiesReading(DynamicRackDesign design, VariableId variable)
        {
            var properties = new List<PropertyId>();
            if (design == null) return properties;
            foreach (var token in design.ValueLinks.Keys.OrderBy(key => key, StringComparer.Ordinal))
            {
                if (PropertyId.TryParse(token, out var property) && VariablesOf(ValueLinksJson.Read(design.ValueLinks[token])).Contains(variable)) properties.Add(property);
            }

            return properties;
        }

        /// <summary>The properties linked to <paramref name="variable"/> by its name, not inside a formula.</summary>
        internal static IReadOnlyList<PropertyId> PropertiesBoundTo(DynamicRackDesign design, VariableId variable)
            => PropertiesReading(design, variable)
                .Where(property => VariableId.TryParse(ValueLinksJson.Read(design.ValueLinks[property.Value])?.VariableId, out var direct) && direct.Equals(variable))
                .ToList();

        /// <summary>A copy of the design, as it is stored, without the links of <paramref name="tokens"/>: their numbers stay.</summary>
        internal static DynamicRackDesign Without(DynamicRackDesign design, IEnumerable<string> tokens)
        {
            var copy = DynamicRackSystemDocument.From(design).ToDesign(allowStructural: true);
            foreach (var token in tokens) copy.ValueLinks.Remove(token);
            return copy;
        }

        /// <summary>Every variable the links of the design name, directly or in a formula.</summary>
        internal static IReadOnlyCollection<VariableId> VariablesOf(DynamicRackDesign design)
            => (design?.ValueLinks.Values ?? Enumerable.Empty<string>()).SelectMany(text => VariablesOf(ValueLinksJson.Read(text))).ToHashSet();

        private static IEnumerable<VariableId> VariablesOf(SelectivePropertyValueDocument link)
        {
            if (VariableId.TryParse(link?.VariableId, out var direct)) yield return direct;
            if (link?.Expression == null) yield break;
            foreach (var symbol in BoundExpressionDependencies.DirectDependencies(link.Expression))
            {
                if (symbol.Namespace == SymbolNamespace.ProjectVariable && VariableId.TryParse(symbol.Key, out var read)) yield return read;
            }
        }
    }
}
