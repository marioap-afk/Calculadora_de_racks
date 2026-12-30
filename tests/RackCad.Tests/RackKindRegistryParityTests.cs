using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-96 (CAPABILITIES §7, X06; Freeze: docs/initiatives/I-96-freeze.md) — a rack system is registered in four places that nothing else
    /// compares as a whole: the <c>Kind*</c> constants of the envelope, <see cref="RackEmbedDocument.IsKnownKind"/>, the list of
    /// <c>KindHandlerRegistry.Default</c> and the descriptors of <see cref="SystemRegistry"/>. A system added to only some of them opens, lists
    /// or prices in one function and is missing in another. When one is left out, the failure says which system and which place.
    /// <para>
    /// The Plugin references AutoCAD and cannot be loaded here (ADR-0003), so its handlers are read as text. No total is written down: a new
    /// system only adds its line to <see cref="EmbeddedKindOf"/>, or to <see cref="WithoutEnvelope"/> with its reason. Each check is a case of
    /// its own and collects its messages, so that one gap does not hide another.
    /// </para>
    /// <para>
    /// Límites:
    /// L-1. La prueba demuestra que <c>IsKnownKind</c> acepta todos los tipos registrados, no que rechace los demás.
    /// L-2. Los controladores se leen como texto. No se ve un filtro dentro del constructor de <c>KindHandlerRegistry</c> ni un archivo excluido en el <c>.csproj</c>.
    /// L-3. Las directivas <c>#</c> solo se rechazan en el archivo del registro, no en el de cada controlador.
    /// </para>
    /// </summary>
    public class RackKindRegistryParityTests
    {
        private const string Constants = "las constantes Kind de RackEmbedDocument";
        private const string Known = "RackEmbedDocument.IsKnownKind";
        private const string Handlers = "KindHandlerRegistry.Default";
        private const string Systems = "SystemRegistry.Default";

        // The only form of Default that is read. Another one is not guessed: it fails, and this reading has to follow it.
        private const string DefaultForm = @"\bpublic\s+static\s+KindHandlerRegistry\s+Default\s*\{\s*get;\s*\}\s*=\s*new\s+KindHandlerRegistry\s*\(\s*new\s+IRackKindHandler\s*\[\s*\]\s*\{(?<list>[^{}]*)\}\s*\)\s*;";
        private const string ListItem = @"^new\s+(?<name>\w+KindHandler)\s*\(\s*\)$";
        private const string Construction = @"\bnew\s+(?:\w+\s*\.\s*)*(?<name>(?!IRackKindHandler\b)\w+KindHandler)\b";
        private const string Directive = @"(?m)^[ \t]*#[^\r\n]*";
        private const string TypeWithBases = @"\b(?:class|record|struct)\s+(?<name>\w+)\s*(?:<[^>{]*>)?\s*(?:\([^)]*\))?\s*:\s*(?<bases>[^{;]*)";
        private const string KindMember = @"\bpublic\s+string\s+Kind\s*=>\s*RackEmbedDocument\.(?<name>Kind\w+)\s*;";
        private const string LabelMember = @"\bpublic\s+string\s+BomLabel\s*=>\s*""(?<name>[^""\\]+)""\s*;";
        private const string TextOrComment = @"(?<text>@""(?:[^""]|"""")*""|""(?:\\.|[^""\\\r\n])*""|'(?:\\.|[^'\\\r\n])+')|/\*.*?\*/|//[^\r\n]*";

        /// <summary>
        /// The text of the envelope of each system. The descriptor does not carry it, so it is declared here; the names do not match on their
        /// own (<see cref="RackSystemKind.Selective"/> is the loose cabecera), and <see cref="EveryPairIsTheSameSystemInTheProduct"/> checks them.
        /// </summary>
        private static readonly IReadOnlyDictionary<RackSystemKind, string> EmbeddedKindOf = new Dictionary<RackSystemKind, string>
        {
            [RackSystemKind.Selective] = RackEmbedDocument.KindCabecera,
            [RackSystemKind.PalletFlow] = RackEmbedDocument.KindDynamic,
            [RackSystemKind.SelectiveRack] = RackEmbedDocument.KindSelective,
            [RackSystemKind.Cama] = RackEmbedDocument.KindCama,
            [RackSystemKind.PushBack] = RackEmbedDocument.KindPushBack,
            [RackSystemKind.Cantilever] = RackEmbedDocument.KindCantilever,
            [RackSystemKind.Mezzanine] = RackEmbedDocument.KindMezzanine,
            [RackSystemKind.SteelBeam] = RackEmbedDocument.KindSteelBeam,
            [RackSystemKind.SteelColumn] = RackEmbedDocument.KindSteelColumn,
            [RackSystemKind.SteelFrame] = RackEmbedDocument.KindSteelFrame,
        };

        /// <summary>The systems with no envelope, so with no handler: the larguero is a component of the library, not a rack of the drawing.</summary>
        private static readonly IReadOnlyCollection<RackSystemKind> WithoutEnvelope = new[] { RackSystemKind.Larguero };

        // ---- the checks, one case each ---------------------------------------------------------------------------

        [Fact]
        public void EverySystemIsInTheFourPlaces()
        {
            var unread = ReadDefault(RegistryText()).Unread;

            AssertNone((unread == null ? Array.Empty<string>() : new[] { unread }).Concat(Gaps(ReadPlaces())));
        }

        [Fact]
        public void EveryDescriptorDeclaresItsEnvelopeOrThatItHasNone()
            => AssertNone(SystemRegistry.Default.Descriptors.Select(descriptor => descriptor.Kind)
                .Where(kind => EmbeddedKindOf.ContainsKey(kind) == WithoutEnvelope.Contains(kind))
                .Select(kind => "El descriptor «" + kind + "» va en EmbeddedKindOf o en WithoutEnvelope, y solo en uno."));

        // A handler that is written and not composed: its racks have no RACKEDITAR and no BOM.
        [Fact]
        public void EveryHandlerOfThePluginIsInTheListOfDefault()
        {
            var written = HandlerClasses().Keys.ToList();

            Assert.NotEmpty(written);
            AssertNone(ProblemsOfDefault(RegistryText(), written));
        }

        [Fact]
        public void EveryHandlerTakesItsKindFromAConstantOfTheEnvelope()
            => AssertNone(HandlerClasses().Where(handler => KindOf(handler.Value) == null)
                .Select(handler => handler.Key + " no toma su Kind de una constante de RackEmbedDocument."));

        [Fact]
        public void NoKindBelongsToTwoHandlers()
            => AssertNone(HandlerClasses().Where(handler => KindOf(handler.Value) != null)
                .GroupBy(handler => KindOf(handler.Value), StringComparer.Ordinal).Where(kind => kind.Count() > 1)
                .Select(kind => "«" + kind.Key + "» se repite en " + string.Join(", ", kind.Select(handler => handler.Key)) + "."));

        // The pair declared above is the one of the product: the handler of that envelope and the name of that system say the same label.
        [Fact]
        public void EveryPairIsTheSameSystemInTheProduct()
        {
            var classes = HandlerClasses();
            var listed = ReadDefault(RegistryText()).Listed.Distinct(StringComparer.Ordinal).Where(classes.ContainsKey).ToList();

            AssertNone(EmbeddedKindOf.SelectMany(pair => ProblemsOfPair(
                pair.Key, pair.Value, listed.Where(name => KindOf(classes[name]) == pair.Value).ToDictionary(name => name, name => classes[name]))));
        }

        // ---- the checks see what they have to see ----------------------------------------------------------------

        // A system that leaves one place is one gap, with its name and the name of the place.
        [Theory]
        [InlineData(Constants)]
        [InlineData(Known)]
        [InlineData(Handlers)]
        [InlineData(Systems)]
        public void ASystemMissingFromOnePlaceIsSaidWithItsNameAndThePlace(string place)
        {
            foreach (var kind in EmbeddedKindOf.Values)
            {
                var places = ReadPlaces();
                Assert.True(places[place].Remove(kind), "«" + kind + "» ya falta en " + place + ".");

                Assert.Equal("«" + kind + "» falta en " + place + ".", Assert.Single(Gaps(places)));
            }
        }

        // The real text of the registry, altered in memory: each alteration is refused for its own reason and for no other one.
        [Theory]
        [InlineData("ninguna", "")]
        [InlineData("quitado", "{0} falta en KindHandlerRegistry.Default.")]
        [InlineData("comentado", "{0} falta en KindHandlerRegistry.Default.")]
        [InlineData("movido", "{0} falta en KindHandlerRegistry.Default.|{0} se construye fuera de KindHandlerRegistry.Default.")]
        [InlineData("condicionado", "KindHandlerRegistry.cs tiene una directiva: #if NUNCA.")]
        [InlineData("filtrado", "KindHandlerRegistry.Default tiene una forma no reconocida: la prueba tiene que seguirla.")]
        [InlineData("repetido", "{0} está repetido en KindHandlerRegistry.Default.")]
        public void AnAlteredRegistryIsRefusedForItsOwnReason(string alteration, string reasons)
        {
            var text = RegistryText();
            var listed = ReadDefault(text).Listed;
            Assert.True(listed.Count > 0, "La lista real de KindHandlerRegistry.Default no se pudo leer.");

            var last = listed[listed.Count - 1];
            var altered = Altered(text, alteration, "new " + last + "()");
            Assert.Equal(alteration == "ninguna", altered == text); // an alteration that changes nothing would prove nothing

            var expected = reasons.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(reason => reason.Replace("{0}", last, StringComparison.Ordinal)).ToList();
            Assert.Equal(expected, ProblemsOfDefault(altered, listed));
        }

        private static string Altered(string text, string alteration, string item)
        {
            const string end = "});";
            var at = text.IndexOf(item, StringComparison.Ordinal);
            var close = text.IndexOf(end, at, StringComparison.Ordinal);
            var before = text.Substring(0, at);
            var rest = text.Substring(at + item.Length, close - at - item.Length); // from the item to the end of the list
            var after = text.Substring(close + end.Length);
            var withoutComma = rest.TrimStart().StartsWith(",", StringComparison.Ordinal) ? rest.TrimStart().Substring(1) : rest;

            switch (alteration)
            {
                case "ninguna": return text;
                case "quitado": return before + withoutComma + end + after;
                case "comentado": return before + "// " + item + rest + end + after;
                case "movido": return before + withoutComma + end + "\n private static readonly IRackKindHandler[] Apart = { " + item + " };" + after;
                case "condicionado": return before + "\n#if NUNCA\n" + item + ",\n#endif\n" + withoutComma + end + after;
                case "filtrado": return before + item + rest + "}.Where(handler => handler != null));" + after;
                case "repetido": return before + item + ", " + item + rest + end + after;
                default: throw new ArgumentOutOfRangeException(nameof(alteration), alteration, null);
            }
        }

        // ---- the four places -------------------------------------------------------------------------------------

        private static Dictionary<string, HashSet<string>> ReadPlaces()
        {
            var classes = HandlerClasses();
            var constants = ConstantsOfTheEnvelope().Values.ToHashSet(StringComparer.Ordinal);
            var handlers = ReadDefault(RegistryText()).Listed.Where(classes.ContainsKey).Select(name => KindOf(classes[name]))
                .Where(kind => kind != null).ToHashSet(StringComparer.Ordinal);
            var systems = SystemRegistry.Default.Descriptors
                .Where(descriptor => EmbeddedKindOf.ContainsKey(descriptor.Kind))
                .Select(descriptor => EmbeddedKindOf[descriptor.Kind]).ToHashSet(StringComparer.Ordinal);

            // IsKnownKind only answers: it is asked for every kind another place has.
            var known = constants.Concat(handlers).Concat(systems).Where(RackEmbedDocument.IsKnownKind).ToHashSet(StringComparer.Ordinal);

            return new Dictionary<string, HashSet<string>>
            {
                [Constants] = constants, [Known] = known, [Handlers] = handlers, [Systems] = systems,
            };
        }

        private static IReadOnlyList<string> Gaps(IReadOnlyDictionary<string, HashSet<string>> places)
            => places.Values.SelectMany(kinds => kinds).Distinct(StringComparer.Ordinal).OrderBy(kind => kind, StringComparer.Ordinal)
                .SelectMany(kind => places.Where(place => !place.Value.Contains(kind)).Select(place => "«" + kind + "» falta en " + place.Key + "."))
                .ToList();

        private static IReadOnlyDictionary<string, string> ConstantsOfTheEnvelope()
            => typeof(RackEmbedDocument).GetFields()
                .Where(field => field.IsLiteral && field.Name.StartsWith("Kind", StringComparison.Ordinal))
                .ToDictionary(field => field.Name, field => (string)field.GetValue(null), StringComparer.Ordinal);

        /// <summary>A pair that cannot be checked is a failure with its reason, never a pair taken as good.</summary>
        private static IEnumerable<string> ProblemsOfPair(RackSystemKind system, string kind, IReadOnlyDictionary<string, string> handlers)
        {
            var pair = "La pareja «" + system + "» y «" + kind + "»";
            string prefix = null;
            try
            {
                prefix = RackLogicalNameAllocator.PrefixOf(system);
            }
            catch (ArgumentOutOfRangeException)
            {
                // Said below, with the name of the system.
            }

            if (prefix == null)
            {
                yield return pair + " queda sin comprobar: RackLogicalNameAllocator.PrefixOf no conoce el sistema.";
            }

            if (handlers.Count == 0)
            {
                yield return pair + " queda sin comprobar: ningún controlador de " + Handlers + " tiene ese tipo.";
            }

            foreach (var handler in handlers)
            {
                var label = Regex.Match(handler.Value, LabelMember).Groups["name"].Value;
                if (label.Length == 0)
                {
                    yield return pair + " queda sin comprobar: no se pudo leer el BomLabel de " + handler.Key + ".";
                }
                else if (prefix != null && label != prefix)
                {
                    yield return pair + " no coincide: " + handler.Key + " dice «" + label + "» y PrefixOf dice «" + prefix + "».";
                }
            }
        }

        // ---- the Plugin, as text ---------------------------------------------------------------------------------

        /// <summary>The handlers of the list of <c>Default</c>, in order; empty with the reason in <c>Unread</c> when it is not written in the only form that is read.</summary>
        private static (IReadOnlyList<string> Listed, string Unread) ReadDefault(string text)
        {
            var code = WithoutComments(text);
            var directive = Regex.Match(code, Directive);
            if (directive.Success)
            {
                return (Array.Empty<string>(), "KindHandlerRegistry.cs tiene una directiva: " + directive.Value.Trim() + ".");
            }

            var forms = Regex.Matches(code, DefaultForm);
            var items = forms.Count == 1 ? forms[0].Groups["list"].Value.Split(',').Select(item => item.Trim()).ToList() : new List<string>();
            if (items.Count > 1 && items[items.Count - 1].Length == 0)
            {
                items.RemoveAt(items.Count - 1); // the comma after the last one
            }

            if (items.Count == 0 || !items.All(item => Regex.IsMatch(item, ListItem)))
            {
                return (Array.Empty<string>(), Handlers + " tiene una forma no reconocida: la prueba tiene que seguirla.");
            }

            return (items.Select(item => Regex.Match(item, ListItem).Groups["name"].Value).ToList(), null);
        }

        private static IReadOnlyList<string> ProblemsOfDefault(string text, IEnumerable<string> written)
        {
            var (listed, unread) = ReadDefault(text);
            if (unread != null)
            {
                return new[] { unread };
            }

            var classes = written.OrderBy(name => name, StringComparer.Ordinal).ToList();
            var outside = Regex.Matches(WithoutComments(text), Construction).Select(match => match.Groups["name"].Value).ToList();
            foreach (var name in listed)
            {
                outside.Remove(name); // one construction for each place of the list: what is left is built somewhere else
            }

            return classes.Except(listed).Select(name => name + " falta en " + Handlers + ".")
                .Concat(listed.Except(classes).Select(name => name + " está en " + Handlers + " y no se encontró su clase."))
                .Concat(listed.GroupBy(name => name).Where(name => name.Count() > 1).Select(name => name.Key + " está repetido en " + Handlers + "."))
                .Concat(outside.Distinct().Select(name => name + " se construye fuera de " + Handlers + "."))
                .ToList();
        }

        private static string KindOf(string handlerCode)
        {
            var declared = Regex.Match(handlerCode, KindMember);
            return declared.Success && ConstantsOfTheEnvelope().TryGetValue(declared.Groups["name"].Value, out var kind) ? kind : null;
        }

        /// <summary>Every class of the Plugin that declares <c>IRackKindHandler</c>, wherever it is, with its code.</summary>
        private static IReadOnlyDictionary<string, string> HandlerClasses() => PluginHandlers.Value;

        private static readonly Lazy<IReadOnlyDictionary<string, string>> PluginHandlers = new Lazy<IReadOnlyDictionary<string, string>>(ReadHandlerClasses);

        private static IReadOnlyDictionary<string, string> ReadHandlerClasses()
        {
            var plugin = Path.Combine(RepoRoot().FullName, "src", "RackCad.Plugin");
            var classes = new SortedDictionary<string, string>(StringComparer.Ordinal);

            foreach (var path in Directory.EnumerateFiles(plugin, "*.cs", SearchOption.AllDirectories))
            {
                var folder = Path.GetRelativePath(plugin, path).Split(Path.DirectorySeparatorChar)[0];
                var text = folder == "bin" || folder == "obj" ? string.Empty : File.ReadAllText(path);
                if (!text.Contains("IRackKindHandler", StringComparison.Ordinal))
                {
                    continue;
                }

                var code = WithoutComments(text);
                var types = Regex.Matches(code, TypeWithBases).Where(DeclaresTheHandler).ToList();
                for (var i = 0; i < types.Count; i++)
                {
                    var end = i + 1 < types.Count ? types[i + 1].Index : code.Length;
                    var name = types[i].Groups["name"].Value;
                    classes[name] = (classes.TryGetValue(name, out var part) ? part : string.Empty) + code.Substring(types[i].Index, end - types[i].Index);
                }
            }

            return classes;
        }

        // The interface itself, not a base that only mentions it between < > or in a constraint.
        private static bool DeclaresTheHandler(Match type)
            => Regex.IsMatch(Regex.Replace(Regex.Split(type.Groups["bases"].Value, @"\bwhere\b")[0], "<.*>", string.Empty, RegexOptions.Singleline), @"\bIRackKindHandler\b");

        private static string RegistryText()
            => File.ReadAllText(Path.Combine(RepoRoot().FullName, "src", "RackCad.Plugin", "KindHandlers", "KindHandlerRegistry.cs"));

        /// <summary>The code without its comments; what looks like a comment inside a text stays.</summary>
        private static string WithoutComments(string code)
            => Regex.Replace(code, TextOrComment, match => match.Groups["text"].Success ? match.Value : " ", RegexOptions.Singleline);

        private static void AssertNone(IEnumerable<string> problems)
        {
            var found = problems.ToList();
            Assert.True(found.Count == 0, string.Join(Environment.NewLine, found));
        }

        private static DirectoryInfo RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);

            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "RackCad.sln")))
            {
                dir = dir.Parent;
            }

            Assert.True(dir != null, "No se encontro la raiz del repositorio (RackCad.sln).");
            return dir;
        }
    }
}
