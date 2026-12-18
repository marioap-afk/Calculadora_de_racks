using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// The links of a system whose design travels through Domain (I-74 Lote 15, ADR-0064 §3): the design keeps each one as the text of its
    /// document, which Domain never reads, and its persisted document keeps it as <see cref="SelectivePropertyValueDocument"/>, the same one the
    /// Selectivo writes. This is the one place that goes from one to the other, always with the same text for the same link, so two designs with
    /// the same links are equal as text.
    /// </summary>
    internal static class ValueLinksJson
    {
        private static readonly JsonSerializerOptions Options = CreateOptions();

        /// <summary>The links of a design as its document writes them, in order; null when there are none, and then nothing is written.</summary>
        internal static Dictionary<string, SelectivePropertyValueDocument> ToDocument(IDictionary<string, string> links)
            => links == null || links.Count == 0
                ? null
                : links.OrderBy(pair => pair.Key, StringComparer.Ordinal).ToDictionary(pair => pair.Key, pair => Read(pair.Value), StringComparer.Ordinal);

        /// <summary>The links of a document, put into the design.</summary>
        internal static void Put(IDictionary<string, string> links, IReadOnlyDictionary<string, SelectivePropertyValueDocument> document)
        {
            foreach (var pair in document ?? new Dictionary<string, SelectivePropertyValueDocument>()) links[pair.Key] = Write(pair.Value);
        }

        /// <summary>The link of <paramref name="text"/>; null when the document wrote none there.</summary>
        internal static SelectivePropertyValueDocument Read(string text)
            => string.IsNullOrEmpty(text) ? null : JsonSerializer.Deserialize<SelectivePropertyValueDocument>(text, Options);

        internal static string Write(SelectivePropertyValueDocument link) => link == null ? null : JsonSerializer.Serialize(link, Options);

        /// <summary>The same links: the same properties, each one with the same source.</summary>
        internal static bool Same(IReadOnlyDictionary<string, SelectivePropertyValueDocument> a, IReadOnlyDictionary<string, SelectivePropertyValueDocument> b)
            => (a?.Count ?? 0) == (b?.Count ?? 0)
               && (a == null || a.All(pair => b.TryGetValue(pair.Key, out var other) && string.Equals(Write(pair.Value), Write(other), StringComparison.Ordinal)));

        private static JsonSerializerOptions CreateOptions()
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
            PersistedBoundExpressionJson.AddConverter(options);
            return options;
        }
    }
}
