using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 (Proposal V5 §7.2) — la regla de la propiedad vinculada NO DECLARADA del reconciliador.
    ///
    /// <para>
    /// Un editor declara una propiedad si su clave figura en los estados finales que entrega. El clasico declara exactamente las dos
    /// holguras: del peralte vinculado solo ve el efectivo en su casilla, con tres decimales, y lo devuelve en el diseño que construye.
    /// Tras aplicar lo declarado y resolver, con <c>e</c> el efectivo reconciliado y <c>v</c> el valor del diseño editado, una
    /// propiedad vinculada no declarada es compatible solo si <c>v == e</c> exacto; para <c>selective.postPeralte</c>, y solo para el,
    /// tambien si <c>v == R(e)</c>, el valor de la casilla. Compatible deja fuente y literal intactos con efectivo <c>e</c>; cualquier otro
    /// <c>v</c> rechaza la escritura entera, sin documento.
    /// </para>
    /// <para>
    /// Los oraculos son numeros escritos a mano: <c>e</c> = 3.14159 y <c>R(e)</c> = 3.142.
    /// </para>
    /// </summary>
    public class LinkedPropertyUndeclaredEditTests
    {
        private const string RackId = "3f2b1c9e-6d4a-4f38-9b71-0c2a5e8d1f44";
        private const string IdPeralte = "33333333-3333-3333-3333-333333333333";
        private const string IdHolgura = "11111111-1111-1111-1111-111111111111";

        private const double E = 3.14159;
        private const double BoxValue = 3.142; // R(e): «0.###» invariante, leido con LocalizedNumberParser
        private const double FrozenLiteral = 3.0;

        private static PropertyId Peralte => ProjectPropertyIds.SelectivePostPeralte;

        private static PropertyId Clearance => ProjectPropertyIds.SelectiveVerticalClearance;

        private static PropertyId Tolerance => ProjectPropertyIds.SelectivePalletTolerance;

        private static SelectivePalletDesign Diseno(double peralte, double clearance = 6.0, double tolerance = 2.0)
        {
            var design = new SelectivePalletDesign
            {
                PostPeralte = peralte,
                VerticalClearance = clearance,
                PalletTolerance = tolerance,
                PalletDepth = 48.0,
            };
            var bay = new SelectiveBayDesign();
            bay.Levels.Add(new SelectiveCell
            {
                Pallet = new Tarima { Frente = 48, Alto = 50 },
                PalletCount = 1,
                BeamId = "BEAM_A",
                BeamPeralte = 4.5,
            });
            design.Bays.Add(bay);
            return design;
        }

        /// <summary>El rack del dibujo: el peralte con literal 3 vinculado a la variable que vale e; las holguras, como se indique.</summary>
        private static SelectivePalletDesignDocument Authored(string clearanceBoundTo = null)
        {
            var doc = SelectivePalletDesignDocument.From(Diseno(FrozenLiteral), RackId, "Rack A");
            doc.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
            {
                [ProjectPropertyIds.SelectivePostPeralteToken] = SelectivePropertyValueDocument.ToProjectVariable(IdPeralte),
            };

            if (clearanceBoundTo != null)
            {
                doc.PropertyValues[ProjectPropertyIds.SelectiveVerticalClearanceToken] =
                    SelectivePropertyValueDocument.ToProjectVariable(clearanceBoundTo);
            }

            doc.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
            return doc;
        }

        private static ProjectVariablesReadResult Registro(double holgura = 10.0)
        {
            var document = ProjectVariablesDocument.CreateNew();
            document.Variables = new List<ProjectVariableDocument>
            {
                Entry(IdPeralte, "Peralte General", E),
                Entry(IdHolgura, "Holgura General", holgura),
            };
            return ProjectVariablesReadResult.Readable(document);
        }

        private static ProjectVariableDocument Entry(string guid, string name, double value)
            => new ProjectVariableDocument
            {
                VariableId = guid,
                Name = name,
                Type = VariableType.Length.ToString(),
                Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value },
            };

        /// <summary>Lo que entrega el clasico: SOLO las dos holguras, literales con el valor de su diseño.</summary>
        private static Dictionary<PropertyId, LinkedPropertyEditState> FinalesDelClasico(SelectivePalletDesign design)
            => new Dictionary<PropertyId, LinkedPropertyEditState>
            {
                [Clearance] = LinkedPropertyEditState.Literal(design.VerticalClearance),
                [Tolerance] = LinkedPropertyEditState.Literal(design.PalletTolerance),
            };

        private static LinkedPropertyReconciliation ReconcileDelClasico(double peralteDelDiseno)
        {
            var design = Diseno(peralteDelDiseno);
            return LinkedPropertyReconciler.Reconcile(Authored(), design, FinalesDelClasico(design), Registro());
        }

        private static void AssertVinculoYLiteralIntactos(LinkedPropertyReconciliation result)
        {
            Assert.True(result.IsSuccess, result.Error);
            Assert.True(result.Authored.TryGetBinding(Peralte, out var bound));
            Assert.Equal(VariableId.Parse(IdPeralte), bound);
            Assert.Equal(FrozenLiteral, result.Authored.PostPeralte);
            Assert.Equal(E, result.Effective.PostPeralte);
        }

        /// <summary>
        /// Rechazo tipado y entero: sin documento ni efectivo, con un resultado PROPIO (ninguno de los que ya existian para otra
        /// causa) y un motivo que remite a la ventana.
        /// </summary>
        private static void AssertRechazoTipado(LinkedPropertyReconciliation result)
        {
            Assert.False(result.IsSuccess);
            Assert.Null(result.Authored);
            Assert.Null(result.Effective);
            Assert.True(Enum.IsDefined(typeof(LinkedPropertyReconcileOutcome), result.Outcome));
            Assert.DoesNotContain(result.Outcome, new[]
            {
                LinkedPropertyReconcileOutcome.Reconciled,
                LinkedPropertyReconcileOutcome.RegistryNotUsable,
                LinkedPropertyReconcileOutcome.InvalidFinalState,
                LinkedPropertyReconcileOutcome.NotResolvable,
                LinkedPropertyReconcileOutcome.IncompatibleHeaderConstruction,
            });
            Assert.Contains("ventana RackCad", result.Error);
        }

        // ================================================================ P-25: el clasico no toca el peralte

        [Fact]
        public void UN_EDITOR_QUE_NO_DECLARA_EL_PERALTE_Y_NO_LO_TOCA_CONSERVA_VINCULO_Y_LITERAL()
        {
            // El clasico mostro 3.142 en su casilla y lo devuelve en el diseño. No declara el peralte: el vinculo, el literal congelado
            // (3) y el efectivo completo (3.14159) siguen como estaban.
            AssertVinculoYLiteralIntactos(ReconcileDelClasico(BoxValue));
        }

        // ================================================================ P-26: un valor incompatible rechaza todo

        [Fact]
        public void UN_VALOR_INCOMPATIBLE_DEL_PERALTE_NO_DECLARADO_RECHAZA_LA_ESCRITURA_ENTERA_SIN_DOCUMENTO()
        {
            // Igualdad exacta, sin tolerancia: 3.1416 no es ni e ni R(e).
            foreach (var value in new[] { 5.0, 3.1416 })
            {
                AssertRechazoTipado(ReconcileDelClasico(value));
            }
        }

        [Fact]
        public void EL_EFECTIVO_EXACTO_DEL_PERALTE_NO_DECLARADO_ES_COMPATIBLE()
        {
            AssertVinculoYLiteralIntactos(ReconcileDelClasico(E));
        }

        [Fact]
        public void EL_VALOR_DE_LA_CASILLA_DEL_CLASICO_ES_COMPATIBLE_SOLO_PARA_EL_PERALTE()
        {
            Assert.Equal(BoxValue, double.Parse(E.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture), System.Globalization.CultureInfo.InvariantCulture));
            AssertVinculoYLiteralIntactos(ReconcileDelClasico(BoxValue));
        }

        // ================================================================ P-45: la tabla de R

        [Fact]
        public void LA_TABLA_DEL_VALOR_DE_CASILLA_TIENE_UNA_SOLA_ENTRADA_Y_ES_EL_PERALTE()
        {
            // Una tabla de una entrada indexada por propiedad, cerrada: una propiedad futura que un editor no declare usa solo la regla
            // general, salvo que su propia Proposal añada otra entrada aqui.
            var table = LinkedPropertyReconciler.BoxValueProperties;

            Assert.Equal(new[] { "selective.postPeralte" }, table.Select(property => property.Value));
            Assert.All(table, property => Assert.True(SelectiveLinkedProperties.IsKnown(property)));
        }

        // ================================================================ P-45: la regla general para cualquier otra propiedad

        [Fact]
        public void OTRA_PROPIEDAD_NO_DECLARADA_CON_EL_VALOR_REDONDEADO_DISTINTO_DEL_EFECTIVO_SE_RECHAZA()
        {
            // Una holgura vinculada a una variable que vale 6.12345, que este editor no declara, con el valor que mostraria una casilla de
            // tres decimales (6.123). La tabla de R tiene una sola entrada, el peralte: para la holgura solo vale la regla general.
            var design = Diseno(E, clearance: 6.123);
            var finals = new Dictionary<PropertyId, LinkedPropertyEditState>
            {
                [Tolerance] = LinkedPropertyEditState.Literal(design.PalletTolerance),
                [Peralte] = LinkedPropertyEditState.Reference(FrozenLiteral, VariableId.Parse(IdPeralte)),
            };

            var result = LinkedPropertyReconciler.Reconcile(Authored(clearanceBoundTo: IdHolgura), design, finals, Registro(holgura: 6.12345));

            AssertRechazoTipado(result);

            // Control del mismo escenario: con el efectivo exacto, la holgura no declarada es compatible y conserva su vinculo.
            var exact = Diseno(E, clearance: 6.12345);
            var accepted = LinkedPropertyReconciler.Reconcile(Authored(clearanceBoundTo: IdHolgura), exact, finals, Registro(holgura: 6.12345));
            Assert.True(accepted.IsSuccess, accepted.Error);
            Assert.True(accepted.Authored.TryGetBinding(Clearance, out var clearance));
            Assert.Equal(VariableId.Parse(IdHolgura), clearance);
            Assert.Equal(6.12345, accepted.Effective.VerticalClearance);
        }

        // ================================================================ P-45: el censo de llamadores

        private static string RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "RackCad.sln")))
            {
                dir = dir.Parent;
            }

            Assert.NotNull(dir);
            return dir.FullName;
        }

        private static string Source(params string[] relative)
            => File.ReadAllText(Path.Combine(new[] { RepoRoot(), "src" }.Concat(relative).ToArray()));

        private static int Count(string text, string fragment) => Regex.Matches(text, Regex.Escape(fragment)).Count;

        // The production sources, without what a build generates under bin/ and obj/.
        private static IEnumerable<string> ProductionSources()
            => Directory.GetFiles(Path.Combine(RepoRoot(), "src"), "*.cs", SearchOption.AllDirectories)
                .Where(path => !path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    .Any(part => part == "bin" || part == "obj"));

        /// <summary>
        /// La lista CERRADA de los llamadores de produccion de <c>Reconcile</c> y el conjunto que declara cada uno (V5 §7.1-7.2):
        /// <c>PlanSelectiveApply</c> (la ventana) y las dos mitades compartidas de <c>RackSelectivoCommands</c>, que reciben el
        /// resultado de un editor: el clasico (<c>RackSelectiveWindow</c>, que declara exactamente las dos holguras) o el borrador de la
        /// ventana (<c>SelectiveDraftOutcome</c>, con los estados finales del borrador, que declara todo el catalogo). Un llamador nuevo,
        /// o un editor nuevo, tiene que pasar por aqui y decir que declara.
        /// </summary>
        [Fact]
        public void GUARDA_EL_CENSO_DE_LLAMADORES_DE_PRODUCCION_DE_RECONCILE_Y_SU_CONJUNTO_DECLARADO()
        {
            const string Call = "LinkedPropertyReconciler.Reconcile(";
            var callers = ProductionSources()
                .Select(path => (Name: Path.GetFileName(path), Calls: Count(File.ReadAllText(path), Call)))
                .Where(item => item.Calls > 0)
                .OrderBy(item => item.Name, StringComparer.Ordinal)
                .ToList();
            Assert.Equal(new[] { ("RackCadRackDoor.cs", 1), ("RackSelectivoCommands.cs", 2), ("SelectiveDoorInsertion.cs", 1) }, callers.Select(item => (item.Name, item.Calls)));

            // La ventana: PlanSelectiveApply reconcilia los estados finales del borrador que viajan en la escritura.
            var door = Source("RackCad.Application", "VentanaRackCad", "RackCadRackDoor.cs");
            Assert.Contains("write.LinkedPropertyFinalStates", door);
            Assert.Matches(@"LinkedPropertyReconciler\.Reconcile\(\w+, write\.Design, \w+, registry", door);

            // El rack que aun no esta en el dibujo (I-74 Lote 03 G2): su copia y su insercion declaran los estados finales del borrador.
            var fresh = Source("RackCad.Application", "VentanaRackCad", "SelectiveDoorInsertion.cs");
            Assert.Contains("original.LinkedPropertyFinalStates", fresh);

            // Las dos mitades: lo que declare el editor que les entrega su resultado.
            var halves = Source("RackCad.Plugin", "RackSelectivoCommands.cs");
            Assert.Equal(2, Count(halves, "saved, design, window.LinkedPropertyFinalStates, registry"));

            // Los editores que entregan un resultado a las mitades son exactamente dos.
            var implementers = ProductionSources()
                .SelectMany(path => Regex.Matches(File.ReadAllText(path), @"class\s+(\w+)\s*:[^{]*\bISelectiveEditOutcome\b").Select(match => match.Groups[1].Value))
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();
            Assert.Equal(new[] { "RackSelectiveWindow", "SelectiveDraftOutcome" }, implementers);

            // El clasico declara EXACTAMENTE las dos holguras: su mapa de editores vinculables es fijo y no nombra el peralte.
            var classic = Source("RackCad.UI", "Systems", "Selective", "RackSelectiveWindow.xaml.cs");
            var map = Regex.Match(classic, @"linkedEditors = new Dictionary<PropertyId, LinkedPropertyEditor>\s*\{(?<body>[^}]*)\}");
            Assert.True(map.Success, "No se encontro el mapa de editores vinculables del clasico.");
            Assert.Equal(
                new[] { "SelectivePalletTolerance", "SelectiveVerticalClearance" },
                Regex.Matches(map.Groups["body"].Value, @"ProjectPropertyIds\.(\w+)").Select(match => match.Groups[1].Value).OrderBy(name => name, StringComparer.Ordinal));
            Assert.DoesNotContain("SelectivePostPeralte", classic);
            Assert.Contains("foreach (var pair in linkedEditors)", classic);

            // La ventana declara todo el catalogo: el borrador lleva a la escritura los estados de la apertura, que recorre el catalogo, y
            // el Plugin construye su resultado con esos estados en cada adaptador.
            var commands = Source("RackCad.Plugin", "VentanaRackCad", "RackCadRackDoorCommands.cs")
                           + Source("RackCad.Plugin", "VentanaRackCad", "RackCadUpdateAllCommands.cs");
            Assert.Equal(3, Count(commands, "new RackCad.UI.Systems.Selective.SelectiveDraftOutcome("));
            Assert.Equal(3,
                Regex.Matches(commands, @"new RackCad\.UI\.Systems\.Selective\.SelectiveDraftOutcome\(write\.RackId, write\.Name, write\.Design, write\.System,\s*write\.LinkedPropertyFinalStates\)").Count);
            var open = SelectiveEditorOpen.Resolve(SelectivePalletDesignDocument.From(Diseno(FrozenLiteral), RackId, "Rack A"), ProjectVariablesReadResult.Absent());
            Assert.True(open.IsOpen, open.Error);
            Assert.Equal(
                new[] { Tolerance, Peralte, Clearance }.Concat(SelectiveYesNoProperties.OfTheRack) // y los sí/no del rack (I-74 Lote 06)
                    .Concat(SelectiveChoiceProperties.OfTheRack) // y sus elecciones (Lote 07)
                    .Select(property => property.Value).Concat(LinkedPropertyContractCases.NumberRackTokens) // y sus números (Lote 08)
                    .OrderBy(value => value, StringComparer.Ordinal),
                open.LinkedPropertyStates.Keys.Select(property => property.Value).OrderBy(value => value, StringComparer.Ordinal));
        }
    }
}
