using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Catalogs;
using Xunit;
using Src = RackCad.Tests.WorkspaceHostSource;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 03 (P-L03-03, 08, 10, 19, 22, 23, 28 y 47; mapas de G1 a G3, G-1 a G-9; G-10, AR-L03-30): las guardas de fuente de la propiedad vinculada. Una fila
    /// se declara en un solo archivo, sus accesores los llama un solo lector y cada decisión pasa el contexto con que se tomó. Leen el código
    /// como texto porque nada de eso se ve en un resultado: se ve en quién llama a quién.
    /// </summary>
    public class SelectiveLinkedSourceGuardTests
    {
        private const string Pv = "src/RackCad.Application/ProjectVariables/";
        private const string Ss = "src/RackCad.Application/Systems/Selective/";
        private const string Vr = "src/RackCad.Application/VentanaRackCad/";
        private const string Plugin = "src/RackCad.Plugin/";
        private const string Catalogo = Pv + "SelectiveLinkedProperties.cs";
        private const string MitadesDelSelectivo = Plugin + "RackSelectivoCommands.cs";
        private const string OrdenDeRacks = Plugin + "VentanaRackCad/RackCadRackDoorCommands.cs";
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

            // El catálogo y tres que no son tablas de metadatos: lo que el borrador hace con cada medida, la entrada de la ventana y el clásico.
            var allowed = new[]
            {
                Catalogo,
                Vr + "SelectiveDraftEditor.cs",
                "src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.Drafts.cs",
                "src/RackCad.UI/Systems/Selective/RackSelectiveWindow.xaml.cs",
            };
            var tables = Src.AllProduct().Where(file => Nombradas(file.Code).Distinct().Count() >= 2).Select(file => file.Path);
            MismaLista(allowed, tables);

            // La fila declara: no resuelve, no carga productos y no pinta.
            Assert.DoesNotMatch(@"\bRackCatalog\b|\bSelective\w*Resolver\b|\bSystem\.Windows\b", Src.Code(Catalogo));
        }

        // ------------------------------------------------------------------ G-3

        /// <summary>Una forma sin contexto: cómo se la llama, con cuántos argumentos, y quién puede seguir llamándola (mapa de G2, §2.3).</summary>
        private sealed record FormaVieja(string Nombre, string Callee, int[] Arguments, params string[] Allowed);

        private static readonly FormaVieja[] FormasViejas =
        {
            new("Resolve", @"(?:\bSelectiveEffectiveDesignResolver\(\)|\b[Rr]esolver)\s*\.Resolve", new[] { 2 }),
            new("ResolveAccredited", @"\.ResolveAccredited", new[] { 2 }),
            new("ResolveAgainst", @"\.ResolveAgainst", new[] { 2 }),
            new("ResolveWith", @"\.ResolveWith", new[] { 3 }),
            new("WithDesign", @"\.WithDesign", new[] { 3 }),
            new("Reconcile", @"\bLinkedPropertyReconciler\.Reconcile", new[] { 4, 5, 6 }),
            new("SelectiveEditorOpen", @"\bSelectiveEditorOpen\.Resolve", new[] { 2 }),
            new("Observe", @"\bSelectiveOpeningObservation\.Observe", new[] { 1 }),
            new("ForProperty", @"\bLinkedPropertyOptions\.ForProperty", new[] { 2 }, MitadesDelSelectivo),
            new("AnswerForSelectiveOpen", @"(?<!\bSelectiveDesignRead )\bAnswerForSelectiveOpen", new[] { 5 }),
            new("ConfirmSelectiveWrite", @"(?<!\bSelectiveDesignRead )\bConfirmSelectiveWrite", new[] { 6 }),
            new("ConfirmSelectiveInsertion", @"(?<!\bSelectiveDesignRead )\bConfirmSelectiveInsertion", new[] { 4 }),
            new("Materialize", @"\bSelectiveLibraryExport\.Materialize", new[] { 2 }),
            new("AssessRecovery", @"\bRecoveryAssessment\.Assess", new[] { 4 }),
            new("RunBinding", @"\bSelectiveBindingIntentPreflight\.Run", new[] { 3 }),
            new("Link", @"\bProjectVariableMutationPreflight\.Link", new[] { 5 }),
            new("Unlink", @"\bProjectVariableMutationPreflight\.Unlink", new[] { 4 }),
            new("Execute", @"\bProjectVariableMutationExecutor\.Execute", new[] { 2 }),
            new("InspectBinding", @"\bLinkedPropertyInspection\.InspectBinding", new[] { 4, 5 }),
            new("ChangeValue", @"\bProjectVariableMutationPreflight\.ChangeValue", new[] { 4 }),
            new("ChangeDefinition", @"\bProjectVariableMutationPreflight\.ChangeDefinition", new[] { 4 }),
            new("UnlinkAllAndDelete", @"\bProjectVariableMutationPreflight\.UnlinkAllAndDelete", new[] { 3 }),
            new("Delete", @"\bProjectVariableMutationPreflight\.Delete", new[] { 3 }),
            new("DiscoverConsumers", @"\bProjectVariableConsumerDiscovery\.DiscoverConsumers", new[] { 2 }),
            new("Probe", @"\bProjectVariableConsumerProbe\.Probe", new[] { 2 }),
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

            // La única excepción (CD-L03-89), mientras viva el pin G10-Legacy que la fija: una llamada del clásico, para una propiedad.
            var classic = Llamadas(Src.Code(MitadesDelSelectivo), @"\bLinkedPropertyOptions\.ForProperty").Where(arguments => arguments.Count == 2);
            Assert.Equal("ProjectPropertyIds.SelectiveVerticalClearance", Assert.Single(classic)[0]);

            // «Sin productos» solo lo dice quien declara una forma sin contexto, que es de las pruebas. Nadie decide con él.
            var withoutProducts = new[]
            {
                Pv + "LinkedPropertyOptions.cs",
                Pv + "LinkedPropertyReconciler.cs",
                Pv + "ProjectVariableConsumerDiscovery.cs",
                Pv + "ProjectVariableConsumerProbe.cs",
                Pv + "ProjectVariableIntent.cs",
                Pv + "ProjectVariableMutationPreflight.cs",
                Pv + "ProjectVariablesBatch.cs",
                Pv + "ProjectVariablesWorkspace.cs",
                Pv + "RecoveryAssessment.cs",
                Pv + "SelectiveBindingIntent.cs",
                Pv + "SelectiveLinkedContext.cs",
                Ss + "SelectiveEditorOpen.cs",
                Ss + "SelectiveEffectiveDesignResolver.cs",
                Ss + "SelectiveLibraryExport.cs",
                Ss + "SelectiveOpeningObservation.cs",
                Vr + "RackCadRackDoor.cs",
                Vr + "RackCadVariablesDoor.cs",
                "src/RackCad.Application/Persistence/SelectivePalletDesignDocument.cs",
            };
            MismaLista(withoutProducts, product.Where(file => Regex.IsMatch(file.Code, @"\bWithoutProducts\b")).Select(file => file.Path));
        }

        // ------------------------------------------------------------------ G-4

        [Fact]
        public void EL_BOM_Y_LAS_ORDENES_DE_VARIABLES_PASAN_SU_CATALOGO()
        {
            Assert.Contains(".Resolve(authored, projectVariables, SelectiveLinkedContext.Of(catalog))", Src.Code(Plugin + "KindHandlers/SelectiveKindHandler.cs"));

            foreach (var path in new[] { OrdenClasica, OrdenDeVariables, OrdenDeActualizarTodo })
            {
                var code = Src.Code(path);

                // Los productos del contexto con que se planean las variables son, por su nombre, los que recibe el ejecutor: una sola carga.
                // Los racks de «Actualizar todo» tienen el suyo, que no es este.
                var context = Assert.Single(Llamadas(code, @"\b(?:VariablesDoorRules\.PlanWrite|ProjectVariableIntentPreflight\.Run)"))[^1];
                var local = Regex.Match(code, @"\bvar " + Regex.Escape(context) + @" = ([^;]+);");
                var planned = Regex.Match(local.Success ? local.Groups[1].Value : context, @"^(?:SelectiveLinkedContext\.Of\(|RackCommandSupport\.LinkedContext\(\w+, )(\w+)\)$");
                Assert.True(planned.Success, path + ": las variables se planean con «" + context + "»");
                var executions = Llamadas(code, @"\bProjectVariableMutationExecutor\.Execute").ToList();
                Assert.NotEmpty(executions);
                // I-74 Lote 21 (ADR-0066): las dos de la ventana planearon además las plantillas con esas variables; la clásica no sabe de ellas y no lo dice.
                Assert.All(executions, arguments => Assert.True(
                    path == OrdenClasica ? arguments.Count == 3 : arguments.Count == 4 && arguments[3] == "templatesPlanned: true", path));
                Assert.All(executions, arguments => Assert.Equal(planned.Groups[1].Value, arguments[2]));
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

            // «Actualizar todo» los dice una vez, en el aviso de lo aplicado, y no en la respuesta de Variables (mapa de G2, §3.4).
            var all = Src.Code(OrdenDeActualizarTodo);
            Assert.Equal(1, Llamadas(all, @"\bnew UpdateAllApplied").Count(arguments => arguments.Count > 2 && arguments[2] == "VariablesDoorRules.WarningOf(plan.Notices)"));
            Assert.Equal(1, Src.Count(all, @"\bNotices\b"));

            // Y las dos dicen si se escribió el registro: lo aplicado que además lo cambia (AR-L03-26).
            foreach (var order in new[] { code, all })
            {
                var answer = Assert.Single(Llamadas(order, @"\bVariablesDoorRules\.AnswerForWrite"));
                Assert.Contains(answer, argument => Regex.IsMatch(argument, @"^(?:registryWritten: )?variablesWritten && plan\.ChangesRegistry$"));
            }
        }

        // ------------------------------------------------------------------ G-6

        /// <summary>La ventana y las órdenes comparan sus productos por instancia: los dos lados los piden al mismo proveedor, que los guarda.</summary>
        [Fact]
        public void LA_VENTANA_Y_LAS_ORDENES_CARGAN_LOS_PRODUCTOS_DEL_MISMO_PROVEEDOR()
        {
            const string Provider = "JsonRackCatalogProvider.FromBaseDirectory().Load()";
            Assert.Matches(@"_catalog = catalog \?\? UiSupport\.LoadCatalogSafe;", Src.Code("src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.cs"));
            Assert.Contains("return " + Provider + ";", Src.BodyOf(Src.Code("src/RackCad.UI/UiSupport.cs"), @"public static RackCatalog LoadCatalogSafe\(\)"));
            Assert.Contains("catalog = " + Provider + ";", Src.BodyOf(Src.Code(Plugin + "RackCatalogLoader.cs"), @"internal static RackCatalog Load\(\)"));
            Assert.Contains("public static RackCatalog LoadCatalog() => RackCatalogLoader.Load();", Src.Code(Plugin + "Drawing/LateralHeaderDrawService.cs"));
            Assert.Same(JsonRackCatalogProvider.FromBaseDirectory().Load(), JsonRackCatalogProvider.FromBaseDirectory().Load());
        }

        // ------------------------------------------------------------------ G-7

        /// <summary>RACKSELECTIVONUEVO decide con una sola carga y coloca el documento que selló, que el menú lleva sin leerlo.</summary>
        [Fact]
        public void LA_ORDEN_DE_RACK_NUEVO_CARGA_UNA_VEZ_Y_SELLA_ANTES_DE_COLOCAR()
        {
            var command = Src.BodyOf(Src.Code(OrdenDeRacks), @"public void InsertNewSelective\(\)");
            Assert.Equal(1, Src.Count(command, @"\bLoadCatalog\("));

            var at = -1;
            foreach (var step in new[]
            {
                "LateralHeaderDrawService.LoadCatalog();",
                "var context = RackCommandSupport.LinkedContext(document, products);", // con los estilos de cota del dibujo (Lote 18)
                "var linked = SelectiveDoorInsertion.NeedsVariables(write);", // o con partidas calculadas del BOM (I-77)
                "RackNewRackName.Resolve(",
                "SelectiveDoorInsertion.PlanNewRack(",
                "linked ? RackSelectivoCommands.ReadProjectVariables(document, out _) : null",
                "StaleDraft: plan.StaleDraft",
                "RackMenuCommands.DispatchInsertion(",
                "var registry = RackSelectivoCommands.ReadProjectVariables(document, out _);",
                "RackDoorRules.ConfirmSelectiveInsertion(",
            })
            {
                var next = command.IndexOf(step, at + 1, StringComparison.Ordinal);
                Assert.True(next > at, "Falta, o va fuera de orden: " + step);
                at = next;
            }

            Assert.Equal("context", Assert.Single(Llamadas(command, @"\bSelectiveDoorInsertion\.PlanNewRack"))[2]);
            Assert.Equal(new[] { "plan.SealedJson", "products" }, Assert.Single(Llamadas(command, @"\bSelectiveDraftOutcome\.NewRackRequest")).Skip(5));
            Assert.Equal(new[] { "registry", "context", "plan" }, Assert.Single(Llamadas(command, @"\bRackDoorRules\.ConfirmSelectiveInsertion")).Skip(3));
            Assert.Equal(new[] { "plan", "registry", "context" }, Assert.Single(Llamadas(command, @"\bSelectiveDoorInsertion\.WithMovedValue")).Skip(1));

            var menu = Assert.Single(Llamadas(Src.Code(Plugin + "RackMenuCommands.cs"), @"\bRackViewBatchProducts\.SelectiveNew"));
            Assert.Equal(new[] { "selective.SealedDesignJson", "selective.Products", "row" }, menu.Skip(5));
        }

        // ------------------------------------------------------------------ G-8

        /// <summary>Un aviso informa y nunca detiene una escritura (CD-L03-82): quien lo mide contiene lo que la medida lance.</summary>
        [Fact]
        public void UN_AVISO_SE_MIDE_SIEMPRE_CONTENIDO()
        {
            var asking = Src.AllProduct().Where(file => file.Path != Ss + "SelectiveChangeReview.cs")
                .Where(file => Regex.IsMatch(file.Code, @"\bSelectiveChangeReview\.(?:Of|HeightsNotice)\(")).ToDictionary(file => file.Path, file => file.Code);
            MismaLista(new[] { Vr + "RackCadVariablesDoor.cs", Vr + "SelectiveDoorInsertion.cs", Vr + "SelectiveDraftEditor.Splits.cs" }, asking.Keys);

            // La puerta de Variables lo mide dentro de su captura; el borrador y la copia, dentro de Contained, y no hay otra llamada.
            Assert.Matches(@"(?s)\btry\b.*\bSelectiveChangeReview\.Of\(.*\.NoticeText\(\);\s*\}\s*catch \(Exception\)",
                Src.BodyOf(asking[Vr + "RackCadVariablesDoor.cs"], @"IReadOnlyList<VariablesRackNotice> NoticesOf\("));
            foreach (var path in new[] { Vr + "SelectiveDoorInsertion.cs", Vr + "SelectiveDraftEditor.Splits.cs" })
            {
                var contained = Assert.Single(Assert.Single(Llamadas(asking[path], @"\bSelectiveChangeReview\.Contained")));
                Assert.Matches(@"\bSelectiveChangeReview\.(?:Of|HeightsNotice)\(", contained);
                Assert.Equal(1, Src.Count(asking[path], @"\bSelectiveChangeReview\.(?:Of|HeightsNotice)\("));
            }

            // Y es la copia quien lo pide: insertar un rack nuevo no mide ningún aviso.
            Assert.Contains("SelectiveChangeReview.Contained(", Src.BodyOf(asking[Vr + "SelectiveDoorInsertion.cs"], @"SelectiveCopyPlan PlanCopy\("));
        }

        // ------------------------------------------------------------------ G-9

        /// <summary>
        /// El clásico no gana nada con las medidas de seguridad (P-L03-28; Proposal V3 §7): ni su ventana, ni su diálogo, ni las dos rejillas
        /// que las editan nombran sus filas, el contexto vinculado o el panel de la ventana RackCad.
        /// </summary>
        [Fact]
        public void EL_CLASICO_NO_NOMBRA_LAS_FILAS_DE_SEGURIDAD_NI_EL_PANEL_NUEVO()
        {
            const string Ui = "src/RackCad.UI/";
            var window = Src.AllProduct().Select(file => file.Path).Where(path => path.StartsWith(Ui + "Systems/Selective/RackSelectiveWindow", StringComparison.Ordinal)).ToList();
            Assert.NotEmpty(window);

            var safety = LinkedPropertyContractCases.ProductionTokens.Except(LinkedPropertyContractCases.ProductionRackTokens).ToList();
            Assert.NotEmpty(safety);
            var forbidden = string.Join("|", safety.Select(Regex.Escape)) + @"|\bSelectiveLinkedContext\b|\bRackCadSafety(?:Panel|Inspector)\w*";
            foreach (var path in window.Concat(new[]
            {
                Ui + "Systems/Selective/RackSelectiveWindow.xaml",
                Ui + "SelectiveSafetyWindow.cs",
                Ui + "SafetyTopeGridWindow.cs",
                Ui + "SafetyDesviadorGridWindow.cs",
            }))
            {
                var found = Regex.Match(Src.Code(path), forbidden);
                Assert.False(found.Success, path + " nombra «" + found.Value + "»");
            }
        }

        // ------------------------------------------------------------------ G-10

        /// <summary>
        /// «Actualizar», «Insertar vistas» y los racks de «Actualizar todo» reconcilian y derivan con los productos con que se acreditó el cambio y
        /// con que se confirma (U-18): si un archivo de productos cambia a mitad de la orden, nadie escribe con otros. RACKEDITAR, que no planea, carga los suyos.
        /// </summary>
        [Fact]
        public void LAS_MITADES_DEL_SELECTIVO_ESCRIBEN_CON_LOS_PRODUCTOS_DEL_PLAN()
        {
            var halves = Src.Code(MitadesDelSelectivo);
            foreach (var half in new[] { @"internal static int InsertSelectiveViews\(", @"internal static \(int Redrawn, int Erased\) ApplySelectiveEdit\(" })
            {
                var body = Src.BodyOf(halves, half);
                Assert.Contains("var catalog = products ?? LateralHeaderDrawService.LoadCatalog();", body);
                Assert.Equal(1, Src.Count(body, @"\bLoadCatalog\("));
            }

            foreach (var (path, writes) in new[] { (OrdenDeRacks, 2), (OrdenDeActualizarTodo, 1) })
            {
                var code = Src.Code(path);
                var calls = Llamadas(code, @"\bRackSelectivoCommands\.(?:ApplySelectiveEdit|InsertSelectiveViews)").ToList();
                Assert.Equal(writes, calls.Count);
                Assert.All(calls, arguments => Assert.Equal("catalog", arguments[^1].StartsWith("RackCad.Plugin.Views.RackViewRowPlacer.For(", StringComparison.Ordinal) ? arguments[^2] : arguments[^1])); // I-90 (V11): the door also passes the placement
                Assert.All(Llamadas(code, @"\bRackDoorRules\.PlanSelectiveApply"), arguments => Assert.Matches(@"^RackCommandSupport\.LinkedContext\(_?document, catalog\)$", arguments[^1]));
            }
        }

        /// <summary>G-10, AR-L03-30 — las vistas del Selectivo se clasifican, se preparan y se redibujan con esos mismos productos: otro catálogo podría borrar una vista.</summary>
        [Fact]
        public void LAS_VISTAS_DEL_SELECTIVO_SE_CLASIFICAN_Y_SE_REDIBUJAN_CON_LOS_PRODUCTOS_DE_LA_ORDEN()
        {
            const string Puerto = Plugin + "RackSelectivoInsertIntegration.cs";
            var halves = Src.Code(MitadesDelSelectivo);
            Assert.Equal("catalog", Assert.Single(Llamadas(halves, @"\bnew\s+SelectiveInsertPort"))[^1]);
            Assert.Equal(0, Src.Count(Src.Code(Puerto), @"\bLoadCatalog\(|\bRackCatalogLoader\b"));

            // Frontal, lateral y planta, en las tres rutas que redibujan vistas que ya existen.
            foreach (var (path, products) in new[]
                     { (MitadesDelSelectivo, "products: catalog"), (Puerto, "products"), (Plugin + "ProjectVariableMutationExecutor.cs", "catalog") })
            {
                var draws = Llamadas(Src.Code(path), @"(?:\bnew\s+\w+DrawService\(\)|\blateralService|\blateral|\bplanta|\bfrontal)\s*\.(?:RedrawInPlace|RedrawCorteInPlace|PrepareRedraw|PrepareCorteRedraw)").ToList();
                Assert.Equal(3, draws.Count);
                Assert.All(draws, arguments => Assert.Equal(products, arguments[^1]));
            }

            // Los servicios los pasan al dibujo compartido, que solo carga los suyos cuando nadie se los da.
            foreach (var service in new[] { "Systems/Selective/SelectiveFrontalDrawService.cs", "Systems/Selective/SelectivePlantaDrawService.cs", "Drawing/LateralHeaderDrawService.cs" })
                Assert.Equal(2, Llamadas(Src.Code(Plugin + service), @"\bViewBlockDraw\.(?:RedrawInPlace|PrepareRedraw)").Count(arguments => arguments[^1] == "products"));
            Assert.Equal(2, Src.Count(Src.Code(Plugin + "Systems/Shared/ViewBlockDraw.cs"), @"var catalog = products \?\? RackCatalogLoader\.Load\(\);"));
        }

        /// <summary>I-74 Lote 20 — un rack nuevo que AutoCAD no inserta porque cambiaron sus variables ofrece «Volver a abrir», que es lo que dice su texto, en todas las puertas.</summary>
        [Fact]
        public void LA_PUERTA_OFRECE_VOLVER_A_ABRIR_EL_RACK_NUEVO_CON_VARIABLES_QUE_CAMBIARON()
        {
            foreach (var door in new[] { "Rack", "PushBack", "Cantilever", "Cama", "Cabecera" })
            {
                var refused = Regex.Matches(Src.Code(Plugin + "VentanaRackCad/RackCad" + door + "DoorCommands.cs"), @"(?:newRack: true|, null)\) is \{ \} stale\)\s*\{\s*([^;]+);");
                Assert.EndsWith(", false, stale, StaleDraft: true))", Assert.Single(refused).Groups[1].Value);
            }
        }
    }
}
