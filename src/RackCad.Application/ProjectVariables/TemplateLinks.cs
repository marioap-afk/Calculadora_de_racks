using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// The variables and formulas that govern the fields of one template of the drawing (I-74 Lote 21, ADR-0066), by the token of their property.
    /// They live in the register of the templates of the drawing and nowhere else: a template, and the copy of it every rack carries, is always
    /// plain numbers, so a rack copied to another drawing or saved to the library takes none of them. It never changes: a change is another one.
    /// </summary>
    public sealed class TemplateLinks
    {
        private readonly IReadOnlyDictionary<string, string> _byToken;

        private TemplateLinks(IReadOnlyDictionary<string, string> byToken) => _byToken = byToken;

        public static TemplateLinks None { get; } = new TemplateLinks(new Dictionary<string, string>());

        public bool IsEmpty => _byToken.Count == 0;

        /// <summary>The linked properties this version knows, in the order of the window.</summary>
        public IReadOnlyList<PropertyId> Properties
            => SelectiveLinkedPropertyLabels.Ordered(_byToken.Keys.Select(token => PropertyId.TryParse(token, out var property) ? property : default)
                .Where(property => !property.IsEmpty)).ToList();

        public bool Has(PropertyId property) => _byToken.ContainsKey(property.Value ?? string.Empty);

        /// <summary>The same fields, each one with the same source.</summary>
        public bool SameAs(TemplateLinks other)
            => other != null && _byToken.Count == other._byToken.Count
               && _byToken.All(pair => other._byToken.TryGetValue(pair.Key, out var text) && string.Equals(pair.Value, text, StringComparison.Ordinal));

        /// <summary>The links a recipe carries while it is edited.</summary>
        public static TemplateLinks OfRecipe(RackFrameConfiguration cabecera) => Of(cabecera?.ValueLinks);

        /// <summary>Puts them in a recipe, in place of the ones it had: to evaluate it or to edit it, never to store it.</summary>
        public void PutIn(RackFrameConfiguration cabecera)
        {
            if (cabecera == null) throw new ArgumentNullException(nameof(cabecera));
            cabecera.ValueLinks.Clear();
            foreach (var pair in _byToken) cabecera.ValueLinks[pair.Key] = pair.Value;
        }

        /// <summary>The same without the ones of <paramref name="properties"/>.</summary>
        public TemplateLinks Without(IEnumerable<PropertyId> properties)
        {
            var gone = new HashSet<string>(properties.Select(property => property.Value), StringComparer.Ordinal);
            return gone.Any(_byToken.ContainsKey) ? Of(_byToken.Where(pair => !gone.Contains(pair.Key))) : this;
        }

        internal static TemplateLinks Of(IEnumerable<KeyValuePair<string, string>> links)
        {
            var byToken = (links ?? Enumerable.Empty<KeyValuePair<string, string>>()).Where(pair => pair.Key != null && pair.Value != null)
                .OrderBy(pair => pair.Key, StringComparer.Ordinal).ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
            return byToken.Count == 0 ? None : new TemplateLinks(byToken);
        }

        internal static TemplateLinks Of(IReadOnlyDictionary<string, SelectivePropertyValueDocument> document)
            => Of((document ?? new Dictionary<string, SelectivePropertyValueDocument>()).Select(pair => KeyValuePair.Create(pair.Key, ValueLinksJson.Write(pair.Value))));

        internal Dictionary<string, SelectivePropertyValueDocument> ToDocument() => ValueLinksJson.ToDocument(ToDictionary());

        internal Dictionary<string, string> ToDictionary() => _byToken.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

        /// <summary>The variables they name, directly or in a formula.</summary>
        internal IReadOnlyCollection<VariableId> Variables => DesignLinks.VariablesOf(ToDictionary());

        internal IReadOnlyList<PropertyId> PropertiesReading(VariableId variable) => DesignLinks.PropertiesReading(ToDictionary(), variable);

        internal IReadOnlyList<PropertyId> PropertiesBoundTo(VariableId variable) => DesignLinks.PropertiesBoundTo(ToDictionary(), variable);
    }
}
