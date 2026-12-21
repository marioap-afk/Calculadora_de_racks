#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.Application.Performance
{
    /// <summary>A block definition with no references that «Aligerar» does not offer, and why.</summary>
    public sealed record ProtectedDefinition(BlockDefinitionFact Block, string Reason);

    /// <summary>
    /// The analysis of a drawing (I-82): what it has, by space and by block definition, and which definitions with no references could be
    /// erased with no doubt. Read only: making it changes nothing of the drawing.
    /// </summary>
    public sealed class DrawingPerformanceReport
    {
        internal DrawingPerformanceReport(
            DrawingPerformanceFacts facts, IReadOnlyList<BlockDefinitionFact> candidates, IReadOnlyList<ProtectedDefinition> protectedOnes)
        {
            Facts = facts;
            Candidates = candidates;
            Protected = protectedOnes;
        }

        public DrawingPerformanceFacts Facts { get; }

        /// <summary>The definitions «Aligerar» may erase: no references, and nothing that protects them. Sorted by name.</summary>
        public IReadOnlyList<BlockDefinitionFact> Candidates { get; }

        /// <summary>The definitions with no references that are kept, each with its reason. Sorted by name.</summary>
        public IReadOnlyList<ProtectedDefinition> Protected { get; }

        /// <summary>The block definitions of the drawing that are not a space (model or layout).</summary>
        public IReadOnlyList<BlockDefinitionFact> Definitions => Facts.Blocks.Where(b => !b.IsLayout).ToList();

        /// <summary>The definitions AutoCAD says nothing uses (the ones PURGE would list).</summary>
        public int UnusedCount => Definitions.Count(DrawingPerformanceAnalyzer.IsUnused);

        /// <summary>The entities inside the definitions, each definition counted once.</summary>
        public int DefinitionContent => Definitions.Sum(b => b.EntityCount);

        /// <summary>The entities inside the candidates, each counted once.</summary>
        public int CandidateContent => Candidates.Sum(b => b.EntityCount);

        public int SpaceEntities => Facts.Spaces.Sum(s => s.EntityCount);
    }

    /// <summary>
    /// The rules of «Analizar» and «Aligerar» (I-82, first delivery of ID82). Conservative on purpose: a definition with no references is offered
    /// only when nothing about it could make it needed. Everything else is kept and said why; when in doubt, it is kept.
    /// </summary>
    public static class DrawingPerformanceAnalyzer
    {
        public const string XrefReason = "Es una referencia externa o depende de una: RackCad no la toca.";
        public const string AnonymousReason = "Es un bloque anónimo (*U, *D, *T…): lo administra AutoCAD.";
        public const string DynamicReason = "Es un bloque dinámico: sus representaciones dependen de él.";
        public const string SystemReason = "Su nombre empieza con «_»: es un bloque de sistema de AutoCAD (flechas de cota y similares).";
        public const string DataReason = "La definición lleva datos (de RackCad o de otra aplicación).";
        public const string AttributesReason = "Tiene atributos.";
        public const string LibraryReason = "Es un bloque de la biblioteca o del catálogo de RackCad: lo usará el próximo rack.";
        public const string MentionedReason = "Su nombre aparece en los datos de RackCad del dibujo (diseños, plantillas o variables).";
        public const string UnknownReason = "Contiene objetos que RackCad no reconoce.";
        public const string ContentDataReason = "Su contenido lleva datos de otra aplicación.";
        public const string CatalogUnknownReason = "No se pudo leer el catálogo de RackCad: sin él no se sabe si es un bloque de la biblioteca.";
        public const string LibraryUnreadableReason = "No se pudo leer la biblioteca de bloques: sin ella no se sabe si es uno de sus bloques.";

        /// <summary>No references, and AutoCAD says it could be purged.</summary>
        public static bool IsUnused(BlockDefinitionFact block)
            => block != null && !block.IsLayout && block.IsPurgeable && block.ReferenceCount == 0;

        public static DrawingPerformanceReport Analyze(DrawingPerformanceFacts facts)
        {
            if (facts == null) throw new ArgumentNullException(nameof(facts));
            var library = new HashSet<string>(facts.LibraryNames ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            var mentioned = new HashSet<string>(facts.NamesInRackCadData ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);

            var candidates = new List<BlockDefinitionFact>();
            var protectedOnes = new List<ProtectedDefinition>();
            foreach (var block in facts.Blocks ?? Array.Empty<BlockDefinitionFact>())
            {
                if (!IsUnused(block)) continue;
                var reason = ReasonToKeep(block, library, mentioned, facts.LibraryState);
                if (reason == null) candidates.Add(block);
                else protectedOnes.Add(new ProtectedDefinition(block, reason));
            }

            return new DrawingPerformanceReport(
                facts,
                candidates.OrderBy(b => b.Name, StringComparer.OrdinalIgnoreCase).ToList(),
                protectedOnes.OrderBy(p => p.Block.Name, StringComparer.OrdinalIgnoreCase).ToList());
        }

        /// <summary>Why an unused definition is kept; null when it may be erased. The first reason that applies is the one said.</summary>
        public static string? ReasonToKeep(
            BlockDefinitionFact block, IReadOnlyCollection<string> libraryNames, IReadOnlyCollection<string> namesInRackCadData, LibraryNamesState state)
        {
            if (block == null) throw new ArgumentNullException(nameof(block));
            var name = block.Name ?? string.Empty;
            if (block.IsXref || block.IsDependent || name.IndexOf('|') >= 0) return XrefReason;
            if (block.IsAnonymous || name.StartsWith("*", StringComparison.Ordinal)) return AnonymousReason;
            if (block.IsDynamic) return DynamicReason;
            if (name.StartsWith("_", StringComparison.Ordinal)) return SystemReason;
            if (block.HasExtensionDictionary || block.HasXData) return DataReason;
            if (block.HasAttributeDefinitions) return AttributesReason;
            if (Contains(libraryNames, name)) return LibraryReason;
            if (Contains(namesInRackCadData, name)) return MentionedReason;
            if (block.UnknownEntityCount > 0) return UnknownReason;
            if (block.EntitiesWithData > 0) return ContentDataReason;
            if (state == LibraryNamesState.CatalogUnknown) return CatalogUnknownReason;
            if (state == LibraryNamesState.LibraryUnreadable) return LibraryUnreadableReason;
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(block.Handle)) return UnknownReason;
            return null;
        }

        private static bool Contains(IReadOnlyCollection<string>? names, string name)
        {
            if (names == null || names.Count == 0) return false;
            if (names is HashSet<string> set && set.Comparer.Equals(StringComparer.OrdinalIgnoreCase)) return set.Contains(name);
            return names.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The block names that appear in the texts of RackCad's data of the drawing (its designs, templates and variables). A name is
        /// mentioned when it appears whole: not as part of a longer name (letters, digits, «_», «-» or «$» next to it). Erring on the side of
        /// «mentioned» keeps a block, which is the safe side.
        /// </summary>
        public static IReadOnlyCollection<string> NamesMentioned(IEnumerable<string> blockNames, IEnumerable<string> texts)
        {
            var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            // RackCad writes its JSON escaped (System.Text.Json turns «ñ», «&» or «'» into \uXXXX): each text is compared as it is and decoded.
            var all = (texts ?? Array.Empty<string>()).Where(t => !string.IsNullOrEmpty(t))
                .SelectMany(t => { var decoded = UnescapeJson(t); return decoded == t ? new[] { t } : new[] { t, decoded }; })
                .ToList();
            foreach (var name in (blockNames ?? Array.Empty<string>()).Where(n => !string.IsNullOrEmpty(n)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (all.Any(text => ContainsWhole(text, name))) found.Add(name);
            }

            return found;
        }

        /// <summary>
        /// The JSON escapes of a text decoded (\uXXXX, \", \\, \/, \b, \f, \n, \r, \t); anything that is not a whole escape is left as it is.
        /// </summary>
        public static string UnescapeJson(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('\\') < 0) return text ?? string.Empty;
            var result = new System.Text.StringBuilder(text.Length);
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (c != '\\' || i + 1 >= text.Length)
                {
                    result.Append(c);
                    continue;
                }

                var next = text[i + 1];
                switch (next)
                {
                    case '"': result.Append('"'); i++; continue;
                    case '\\': result.Append('\\'); i++; continue;
                    case '/': result.Append('/'); i++; continue;
                    case 'b': result.Append('\b'); i++; continue;
                    case 'f': result.Append('\f'); i++; continue;
                    case 'n': result.Append('\n'); i++; continue;
                    case 'r': result.Append('\r'); i++; continue;
                    case 't': result.Append('\t'); i++; continue;
                    case 'u':
                        if (i + 5 < text.Length && int.TryParse(text.Substring(i + 2, 4), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out var code))
                        {
                            result.Append((char)code);
                            i += 5;
                            continue;
                        }

                        break;
                }

                result.Append(c);
            }

            return result.ToString();
        }

        private static bool ContainsWhole(string text, string name)
        {
            var at = 0;
            while ((at = text.IndexOf(name, at, StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                var before = at == 0 ? ' ' : text[at - 1];
                var afterIndex = at + name.Length;
                var after = afterIndex >= text.Length ? ' ' : text[afterIndex];
                if (!IsNamePart(before) && !IsNamePart(after)) return true;
                at++;
            }

            return false;
        }

        private static bool IsNamePart(char c) => char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '$';
    }
}
