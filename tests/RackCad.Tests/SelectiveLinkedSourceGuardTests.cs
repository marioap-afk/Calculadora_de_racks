using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using Src = RackCad.Tests.WorkspaceHostSource;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 03 (P-L03-03, 08, 10, 19, 22; mapa de G1, G-1 a G-5): las guardas de fuente de la propiedad vinculada. Una fila se declara en
    /// un solo archivo, sus accesores los llama un solo lector y cada decisión pasa el contexto con que se tomó. Leen el código como texto
    /// porque ninguna de las cinco cosas se ve en un resultado: se ve en quién llama a quién.
    /// </summary>
    public class SelectiveLinkedSourceGuardTests
    {
        private const string Pv = "src/RackCad.Application/ProjectVariables/";
        private const string Ss = "src/RackCad.Application/Systems/Selective/";
        private const string Vr = "src/RackCad.Application/VentanaRackCad/";
        private const string Plugin = "src/RackCad.Plugin/";
        private const string Catalogo = Pv + "SelectiveLinkedProperties.cs";
        private const string EditorDelSelectivo = "src/RackCad.UI/VentanaRackCad/SelectiveEditorViewModel.cs";
        private const string OrdenDeVariables = Plugin + "VentanaRackCad/RackCadVariablesDoorCommands.cs";
        private const string OrdenDeActualizarTodo = Plugin + "VentanaRackCad/RackCadUpdateAllCommands.cs";
        private const string OrdenClasica = Plugin + "RackVariablesCommands.cs";

        private static void MismaLista(IEnumerable<string> expected, IEnumerable<string> actual)
        {
            static string Orden(IEnumerable<string> items)
                => string.Join(Environment.NewLine + "  ", items.Distinct().OrderBy(item => item, StringComparer.Ordinal));

            var sobran = Orden(actual.Except(expected));
            var faltan = Orden(expected.Except(actual));
            Assert.True(sobran.Length == 0 && faltan.Length == 0,
                "Sobran:" + Environment.NewLine + "  " + sobran + Environment.NewLine + "Faltan:" + Environment.NewLine + "  " + faltan);
        }

        // ------------------------------------------------------------------ las llamadas, con sus argumentos

        /// <summary>
        /// Los argumentos de cada llamada que casa con <paramref name="callee"/> (sin el paréntesis), separados en el nivel de fuera. Una
        /// declaración no casa si el patrón pide el punto o la clase.
        /// </summary>
        private static IEnumerable<IReadOnlyList<string>> Llamadas(string code, string callee)
        {
            foreach (Match match in Regex.Matches(code, callee + @"\s*\("))
            {
                var arguments = new List<string>();
                var depth = 0;
                var start = match.Index + match.Length;
                for (var i = start; i < code.Length; i++)
                {
                    var c = code[i];
                    if (c == '"')
                    {
                        for (i++; i < code.Length && code[i] != '"'; i++)
                        {
                            if (code[i] == '\\') i++;
                        }

                        continue;
                    }

                    if (c == '(' || c == '[' || c == '{') depth++;
                    else if (depth > 0 && (c == ')' || c == ']' || c == '}')) depth--;
                    else if (c == ',' && depth == 0)
                    {
                        arguments.Add(code.Substring(start, i - start).Trim());
                        start = i + 1;
                    }
                    else if (c == ')')
                    {
                        var last = code.Substring(start, i - start).Trim();
                        if (last.Length > 0 || arguments.Count > 0) arguments.Add(last);
                        break;
                    }
                }

                yield return arguments;
            }
        }

        // ------------------------------------------------------------------ G-1

        [Fact]
        public void NADIE_LLAMA_A_LOS_ACCESORES_FUERA_DEL_LECTOR()
        {
            var callers = Src.AllProduct()
                .Where(file => Regex.IsMatch(file.Code, @"\.(Read|Write)(Authored|Effective)\("))
                .Select(file => file.Path)
                .Except(new[] { Catalogo, Pv + "SelectiveLinkedValues.cs" });

            MismaLista(Array.Empty<string>(), callers);
        }

        // ------------------------------------------------------------------ G-2

        [Fact]
        public void NINGUNA_TABLA_DE_METADATOS_FUERA_DEL_CATALOGO()
        {
            static List<string> Nombradas(string code)
                => Regex.Matches(code, @"\bProjectPropertyIds\.(Selective\w+)").Select(match => match.Groups[1].Value)
                    .Where(name => !name.EndsWith("Token", StringComparison.Ordinal)).ToList();

            // El catálogo; el borrador y el editor, hasta que G2 quite sus pares por propiedad; y dos que no son tablas de metadatos: la
            // entrada de la ventana y el clásico.
            var allowed = new[]
            {
                Catalogo,
                Vr + "SelectiveDraftEditor.cs",
                EditorDelSelectivo,
                "src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.Drafts.cs",
                "src/RackCad.UI/Systems/Selective/RackSelectiveWindow.xaml.cs",
            };
            var tables = Src.AllProduct().Where(file => Nombradas(file.Code).Distinct().Count() >= 2).Select(file => file.Path);
            MismaLista(allowed, tables);

            var repeated = Nombradas(Src.Code(EditorDelSelectivo)).GroupBy(name => name).Where(group => group.Count() > 1).Select(group => group.Key);
            MismaLista(Array.Empty<string>(), repeated);

            // La fila declara: no resuelve, no carga productos y no pinta.
            Assert.DoesNotMatch(@"\bRackCatalog\b|\bSelective\w*Resolver\b|\bSystem\.Windows\b", Src.Code(Catalogo));
        }

        // ------------------------------------------------------------------ G-3

        /// <summary>Una forma sin contexto: cómo se la llama, con cuántos argumentos, y quién puede seguir llamándola hasta G2 (mapa §2.3).</summary>
        private sealed record FormaVieja(string Nombre, string Callee, int[] Arguments, params string[] Allowed);

        private static readonly FormaVieja[] FormasViejas =
        {
            new("Resolve", @"(?:\bSelectiveEffectiveDesignResolver\(\)|\b[Rr]esolver)\s*\.Resolve", new[] { 2 }, Ss + "SelectiveLibraryExport.cs"),
            new("ResolveAccredited", @"\.ResolveAccredited", new[] { 2 },
                "src/RackCad.Application/ComputedParameters/RackMetricRequest.cs", Plugin + "Views/RackProjectionKindSessions.cs"),
            new("ResolveAgainst", @"\.ResolveAgainst", new[] { 2 }, Pv + "LinkedPropertyReconciler.cs", Ss + "SelectiveEditorOpen.cs"),
            new("ResolveWith", @"\.ResolveWith", new[] { 3 }),
            new("WithDesign", @"\.WithDesign", new[] { 3 }, Pv + "LinkedPropertyReconciler.cs", Plugin + "RackSelectivoCommands.cs"),
            new("Link", @"\bProjectVariableMutationPreflight\.Link", new[] { 5 }, Pv + "SelectiveBindingIntent.cs"),
            new("Unlink", @"\bProjectVariableMutationPreflight\.Unlink", new[] { 4 }, Pv + "SelectiveBindingIntent.cs"),
            new("Execute", @"\bProjectVariableMutationExecutor\.Execute", new[] { 2 }, Plugin + "RackSelectivoCommands.cs"),
            new("InspectBinding", @"\bLinkedPropertyInspection\.InspectBinding", new[] { 4, 5 }, Pv + "RecoveryAssessment.cs"),
            new("ChangeValue", @"\bProjectVariableMutationPreflight\.ChangeValue", new[] { 4 }),
            new("ChangeDefinition", @"\bProjectVariableMutationPreflight\.ChangeDefinition", new[] { 4 }),
            new("UnlinkAllAndDelete", @"\bProjectVariableMutationPreflight\.UnlinkAllAndDelete", new[] { 3 }),
            new("Delete", @"\bProjectVariableMutationPreflight\.Delete", new[] { 3 }),
            new("DiscoverConsumers", @"\bProjectVariableConsumerDiscovery\.DiscoverConsumers", new[] { 2 }, Pv + "RecoveryAssessment.cs"),
            new("Probe", @"\bProjectVariableConsumerProbe\.Probe", new[] { 2 }, Pv + "RecoveryAssessment.cs"),
            new("RepairBrokenRack", @"\bProjectVariableMutationPreflight\.RepairBrokenRack", new[] { 4 }),
            new("Run", @"\bProjectVariableIntentPreflight\.Run", new[] { 3 }),
            new("Plan", @"\bProjectVariablesBatch\.Plan", new[] { 3 }),
            new("PlanWrite", @"\bVariablesDoorRules\.PlanWrite", new[] { 4 }),
            new("Build", @"\bProjectVariablesWorkspace\.Build", new[] { 2 }),
            new("Workspace", @"\.Workspace", new[] { 0 }),
        };

        [Fact]
        public void LA_FORMA_SIN_CONTEXTO_SOLO_LA_USA_LA_LISTA_CERRADA()
        {
            var product = Src.AllProduct();
            var actual = (from form in FormasViejas
                          from file in product
                          where form.Nombre != "Resolve" || file.Code.Contains("SelectiveEffectiveDesignResolver", StringComparison.Ordinal) // hay más «Resolve»
                          where Llamadas(file.Code, form.Callee).Any(arguments => form.Arguments.Contains(arguments.Count))
                          select form.Nombre + ": " + file.Path).ToList();

            // Estas dos tienen los mismos argumentos con las filas sueltas que con el contexto: las distingue el segundo.
            foreach (var name in new[] { "Assess", "InspectBindings" })
            {
                actual.AddRange(product.Where(file => Llamadas(file.Code, @"\bSelectiveLinkedPropertyKernel\." + name)
                        .Any(arguments => !arguments[1].Contains("ontext", StringComparison.Ordinal)))
                    .Select(file => name + ": " + file.Path));
            }

            var expected = FormasViejas.SelectMany(form => form.Allowed.Select(path => form.Nombre + ": " + path));
            MismaLista(expected, actual);

            // Quien declara una forma sin contexto y los ocho que leen «sin productos» hasta que G2 les pase el suyo (D-07). Nadie más.
            var withoutProducts = new[]
            {
                Pv + "SelectiveLinkedContext.cs",
                Pv + "BindingInspection.cs",
                Pv + "SelectiveLinkedPropertyKernel.cs",
                Pv + "ProjectVariableConsumerProbe.cs",
                Pv + "ProjectVariableConsumerDiscovery.cs",
                Pv + "ProjectVariableMutationPreflight.cs",
                Pv + "ProjectVariableIntent.cs",
                Pv + "ProjectVariablesBatch.cs",
                Pv + "ProjectVariablesWorkspace.cs",
                Pv + "RegistryCommit.cs",
                Ss + "SelectiveEffectiveDesignResolver.cs",
                Vr + "RackCadVariablesDoor.cs",
                "src/RackCad.Application/Persistence/SelectivePalletDesignDocument.cs",
                Pv + "LinkedPropertyReconciler.cs",
                Ss + "SelectiveEditorOpen.cs",
                Ss + "SelectiveOpeningObservation.cs",
                Vr + "RackCadRackDoor.cs",
                Vr + "SelectiveDraftEditor.cs",
                Vr + "SelectiveDraftEditor.AllPosts.cs",
                Vr + "SelectiveReconciledSystem.cs",
            };
            MismaLista(Array.Empty<string>(),
                product.Where(file => Regex.IsMatch(file.Code, @"\bWithoutProducts\b")).Select(file => file.Path).Except(withoutProducts));
        }

        // ------------------------------------------------------------------ G-4

        [Fact]
        public void EL_BOM_Y_LAS_ORDENES_DE_VARIABLES_PASAN_SU_CATALOGO()
        {
            Assert.Contains(".Resolve(authored, projectVariables, SelectiveLinkedContext.Of(catalog))", Src.Code(Plugin + "KindHandlers/SelectiveKindHandler.cs"));

            foreach (var path in new[] { OrdenClasica, OrdenDeVariables, OrdenDeActualizarTodo })
            {
                var code = Src.Code(path);

                // Los productos con que se hace el contexto del plan son los mismos, por su nombre, que recibe el ejecutor: una sola carga.
                var planned = Llamadas(code, @"\bSelectiveLinkedContext\.Of").Select(arguments => arguments.Single()).Distinct().ToList();
                Assert.True(planned.Count == 1, path + ": contextos hechos con «" + string.Join("», «", planned) + "»");
                var executions = Llamadas(code, @"\bProjectVariableMutationExecutor\.Execute").ToList();
                Assert.NotEmpty(executions);
                Assert.All(executions, arguments => Assert.Equal(3, arguments.Count));
                Assert.All(executions, arguments => Assert.Equal(planned[0], arguments[2]));
            }
        }

        // ------------------------------------------------------------------ G-5

        [Fact]
        public void LA_ORDEN_PASA_LOS_AVISOS_DEL_PLAN_SOLO_CON_LO_ESCRITO()
        {
            // AnswerForWrite es quien sabe si se escribió (P-L03-22): los avisos del plan no tienen otra salida.
            var code = Src.Code(OrdenDeVariables);
            var passed = Llamadas(code, @"\bVariablesDoorRules\.AnswerForWrite").Count(arguments => arguments.Contains("plan.Notices"));
            Assert.Equal(1, passed);
            Assert.Equal(passed, Src.Count(code, @"\bNotices\b"));

            // «Actualizar todo» los dirá en su resumen, con los demás avisos del rack: eso es de G2.
            Assert.Equal(0, Src.Count(Src.Code(OrdenDeActualizarTodo), @"\bNotices\b"));
        }
    }
}
