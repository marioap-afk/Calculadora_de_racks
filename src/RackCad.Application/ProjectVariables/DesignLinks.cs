using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// The links a design holds (I-74 Lotes 15 and 17, ADR-0064), by the token of their property and as the text of their document: how they are
    /// read and written, and which variables they name. The same for every system whose links travel in its design.
    /// </summary>
    internal static class DesignLinks
    {
        /// <summary>The source of a link; false for one this version cannot read.</summary>
        internal static bool TryRead(string text, out LinkedPropertySource source)
        {
            source = null;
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

        /// <summary>What is wrong with a link, with its field by its name and never by an identity; null for none.</summary>
        internal static string Say(BindingInspection link)
        {
            if (link?.Detail == null) return null;
            var said = link.Detail.Replace("la variable de proyecto '" + link.RawVariableId + "'", "su variable de proyecto", StringComparison.Ordinal);
            return DraftLinkedProperties.TryGet(link.PropertyId, out _)
                ? said.Replace("propiedad '" + link.PropertyId + "'", "«" + SelectiveLinkedPropertyLabels.Title(link.PropertyId) + "»", StringComparison.Ordinal)
                : said;
        }

        /// <summary>The properties whose link names <paramref name="variable"/>, directly or in its formula, in the order of their identities.</summary>
        internal static IReadOnlyList<PropertyId> PropertiesReading(IDictionary<string, string> links, VariableId variable)
        {
            var properties = new List<PropertyId>();
            foreach (var token in links.Keys.OrderBy(key => key, StringComparer.Ordinal))
            {
                if (PropertyId.TryParse(token, out var property) && VariablesOf(ValueLinksJson.Read(links[token])).Contains(variable)) properties.Add(property);
            }

            return properties;
        }

        /// <summary>The properties linked to <paramref name="variable"/> by its name, not inside a formula.</summary>
        internal static IReadOnlyList<PropertyId> PropertiesBoundTo(IDictionary<string, string> links, VariableId variable)
            => PropertiesReading(links, variable)
                .Where(property => VariableId.TryParse(ValueLinksJson.Read(links[property.Value])?.VariableId, out var direct) && direct.Equals(variable))
                .ToList();

        /// <summary>Every variable the links name, directly or in a formula.</summary>
        internal static IReadOnlyCollection<VariableId> VariablesOf(IDictionary<string, string> links)
            => (links?.Values ?? Enumerable.Empty<string>()).SelectMany(text => VariablesOf(ValueLinksJson.Read(text))).ToHashSet();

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
