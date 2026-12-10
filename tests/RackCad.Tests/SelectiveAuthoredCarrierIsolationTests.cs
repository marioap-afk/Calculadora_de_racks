using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 (Proposal V5 §3, P-35 y P-36) — el portador AISLADO y la reconciliacion PURA.
    ///
    /// <para>
    /// <c>WithDesign</c> devolvia un documento que compartia con el de entrada el mapa de vinculos y los campos desconocidos, y el
    /// reconciliador escribia sobre ese mapa: reconciliar un documento leido cambiaba el documento leido. Ahora el portador devuelve un
    /// documento independiente (mapa nuevo con el mismo comparador y orden, entradas nuevas con su <c>ExtensionData</c> copiado, la
    /// <c>Expression</c> inmutable compartida y el <c>ExtensionData</c> raiz copiado), conserva el literal authored de CADA descriptor
    /// del catalogo con entrada presente, y <c>Reconcile</c> no modifica nada alcanzable desde su entrada, ni con exito ni con rechazo.
    /// </para>
    /// <para>
    /// Lo que «no modifica» significa se mide con una instantanea del documento persistido (todos sus campos, el mapa, cada entrada y los
    /// desconocidos) y con la identidad de las instancias que el llamador sostiene.
    /// </para>
    /// </summary>
    public class SelectiveAuthoredCarrierIsolationTests
    {
        private const string RackId = "3f2b1c9e-6d4a-4f38-9b71-0c2a5e8d1f44";
        private const string IdX = "11111111-1111-1111-1111-111111111111";
        private const string IdY = "22222222-2222-2222-2222-222222222222";
        private const string IdP = "33333333-3333-3333-3333-333333333333";
        private const string IdQ = "44444444-4444-4444-4444-444444444444";
        private const string IdMissing = "99999999-8888-7777-6666-555555555555";

        private const string ClearanceToken = ProjectPropertyIds.SelectiveVerticalClearanceToken;
        private const string ToleranceToken = ProjectPropertyIds.SelectivePalletToleranceToken;
        private const string PeralteToken = ProjectPropertyIds.SelectivePostPeralteToken;

        private static PropertyId Clearance => ProjectPropertyIds.SelectiveVerticalClearance;

        private static PropertyId Tolerance => ProjectPropertyIds.SelectivePalletTolerance;

        private static PropertyId Peralte => ProjectPropertyIds.SelectivePostPeralte;

        private static readonly JsonSerializerOptions SnapshotOptions = CreateSnapshotOptions();

        private static JsonSerializerOptions CreateSnapshotOptions()
        {
            var options = new JsonSerializerOptions { WriteIndented = false };
            PersistedBoundExpressionJson.AddConverter(options);
            return options;
        }

        /// <summary>Todo lo que el documento persiste, sin pasar por el store (que sella la version al escribir).</summary>
        private static string Snapshot(SelectivePalletDesignDocument document) => JsonSerializer.Serialize(document, SnapshotOptions);

        private static string Snapshot(SelectivePalletDesign design) => Snapshot(SelectivePalletDesignDocument.From(design, "x", "y"));

        private static SelectivePalletDesign Diseno(double clearance = 6.0, double tolerance = 2.0, double peralte = 3.0)
        {
            var design = new SelectivePalletDesign
            {
                PostId = "POSTE",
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

        private static SelectivePalletDesignDocument Doc(
            Dictionary<string, SelectivePropertyValueDocument> propertyValues = null,
            string schemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion)
        {
            var doc = SelectivePalletDesignDocument.From(Diseno(), RackId, "Rack A");
            doc.PropertyValues = propertyValues;
            doc.SchemaVersion = schemaVersion;
            return doc;
        }

        private static SelectivePropertyValueDocument Ref(string id, string extensionKey = null, string extensionJson = "7")
        {
            var entry = SelectivePropertyValueDocument.ToProjectVariable(id);
            if (extensionKey != null)
            {
                entry.ExtensionData = new Dictionary<string, JsonElement> { [extensionKey] = JsonDocument.Parse(extensionJson).RootElement.Clone() };
            }

            return entry;
        }

        private static ProjectVariablesReadResult Registro(params (string Id, double Value)[] variables)
        {
            var document = ProjectVariablesDocument.CreateNew();
            document.Variables = variables.Select(v => new ProjectVariableDocument
            {
                VariableId = v.Id,
                Name = "Variable " + v.Id.Substring(0, 4),
                Type = VariableType.Length.ToString(),
                Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = v.Value },
            }).ToList();
            return ProjectVariablesReadResult.Readable(document);
        }

        private static string Raw(IDictionary<string, JsonElement> data)
            => data == null ? null : string.Join("|", data.Select(pair => pair.Key + "=" + pair.Value.GetRawText()));

        // ================================================================ P-35: WithDesign aislado

        [Fact]
        public void WithDesign_DEVUELVE_UN_DOCUMENTO_INDEPENDIENTE_DEL_DE_ENTRADA()
        {
            var expression = BoundExpression.Binary(
                BoundBinaryOperator.Add, BoundExpression.Reference(SymbolId.ProjectVariable(IdX)), BoundExpression.Number(1.0));
            var input = Doc(new Dictionary<string, SelectivePropertyValueDocument>(StringComparer.OrdinalIgnoreCase)
            {
                [ToleranceToken] = SelectivePropertyValueDocument.FromExpression(expression),
                [ClearanceToken] = Ref(IdX, "Futuro"),
                ["selective.noExiste"] = null,
            });
            input.ExtensionData = new Dictionary<string, JsonElement> { ["RaizFutura"] = JsonDocument.Parse("\"x\"").RootElement.Clone() };
            var before = Snapshot(input);

            var output = input.WithDesign(Diseno(clearance: 99.0, tolerance: 88.0, peralte: 77.0), RackId, "Rack renombrado");

            // Mapa nuevo, con el mismo comparador y el mismo orden.
            Assert.NotSame(input.PropertyValues, output.PropertyValues);
            Assert.Same(StringComparer.OrdinalIgnoreCase, output.PropertyValues.Comparer);
            Assert.Equal(input.PropertyValues.Keys.ToArray(), output.PropertyValues.Keys.ToArray());

            // Entradas nuevas con su ExtensionData copiado; la Expression, inmutable, se comparte; la entrada nula sigue nula.
            Assert.Null(output.PropertyValues["selective.noExiste"]);
            var tolerance = output.PropertyValues[ToleranceToken];
            Assert.NotSame(input.PropertyValues[ToleranceToken], tolerance);
            Assert.Equal(SelectivePropertyValueDocument.ExpressionKind, tolerance.Kind);
            Assert.Same(expression, tolerance.Expression);
            var clearance = output.PropertyValues[ClearanceToken];
            Assert.NotSame(input.PropertyValues[ClearanceToken], clearance);
            Assert.Equal((SelectivePropertyValueDocument.ProjectVariableKind, IdX), (clearance.Kind, clearance.VariableId));
            Assert.NotSame(input.PropertyValues[ClearanceToken].ExtensionData, clearance.ExtensionData);
            Assert.Equal("Futuro=7", Raw(clearance.ExtensionData));

            // ExtensionData raiz copiado.
            Assert.NotSame(input.ExtensionData, output.ExtensionData);
            Assert.Equal("RaizFutura=\"x\"", Raw(output.ExtensionData));

            // Mutar la salida no toca la entrada.
            output.PropertyValues.Remove(ToleranceToken);
            output.PropertyValues["selective.otra"] = Ref(IdY);
            clearance.VariableId = IdY;
            clearance.ExtensionData["Otro"] = JsonDocument.Parse("1").RootElement.Clone();
            output.ExtensionData["Mas"] = JsonDocument.Parse("2").RootElement.Clone();
            Assert.Equal(before, Snapshot(input));
        }

        [Fact]
        public void WithDesign_CONSERVA_EL_LITERAL_AUTHORED_DE_CADA_DESCRIPTOR_CON_ENTRADA_PRESENTE()
        {
            // Por presencia y no por interpretabilidad: una referencia sana, una de clase desconocida, una con el id roto y una nula
            // congelan igual el literal. Los tres descriptores, escritos a mano; el literal guardado es 6 / 2 / 3 y el diseño trae 99 / 88 / 77.
            var literals = new (string Token, Func<SelectivePalletDesignDocument, double> Read, double Frozen, double Edited)[]
            {
                (ClearanceToken, doc => doc.VerticalClearance, 6.0, 99.0),
                (ToleranceToken, doc => doc.PalletTolerance, 2.0, 88.0),
                (PeralteToken, doc => doc.PostPeralte, 3.0, 77.0),
            };
            var entries = new (string Name, Func<SelectivePropertyValueDocument> Entry)[]
            {
                ("referencia sana", () => Ref(IdX)),
                ("clase desconocida", () => new SelectivePropertyValueDocument { Kind = "futureKind", VariableId = IdX }),
                ("id roto", () => Ref("no-es-un-guid")),
                ("entrada nula", () => null),
            };

            foreach (var bound in literals)
            {
                foreach (var entry in entries)
                {
                    var input = Doc(new Dictionary<string, SelectivePropertyValueDocument> { [bound.Token] = entry.Entry() });

                    var output = input.WithDesign(Diseno(clearance: 99.0, tolerance: 88.0, peralte: 77.0));

                    foreach (var property in literals)
                    {
                        var expected = property.Token == bound.Token ? property.Frozen : property.Edited;
                        Assert.True(expected == property.Read(output),
                            property.Token + " con la entrada de " + bound.Token + " (" + entry.Name + "): se esperaba " + expected + " y es " + property.Read(output) + ".");
                    }
                }
            }
        }

        // ================================================================ P-35: Reconcile puro

        [Fact]
        public void Reconcile_CON_EXITO_NO_MODIFICA_NADA_ALCANZABLE_DESDE_SU_ENTRADA()
        {
            var input = Doc(new Dictionary<string, SelectivePropertyValueDocument>
            {
                [ClearanceToken] = Ref(IdX, "Futuro"),
                [ToleranceToken] = Ref(IdY),
            });
            input.ExtensionData = new Dictionary<string, JsonElement> { ["RaizFutura"] = JsonDocument.Parse("1").RootElement.Clone() };
            var map = input.PropertyValues;
            var entries = map.ToList();
            var design = Diseno(clearance: 10.0, tolerance: 12.0, peralte: 3.25);
            var finals = new Dictionary<PropertyId, LinkedPropertyEditState>
            {
                [Clearance] = LinkedPropertyEditState.Reference(6.0, VariableId.Parse(IdY)), // otra fuente: sustituye
                [Tolerance] = LinkedPropertyEditState.Literal(2.5),                          // literal: quita
            };
            var finalsBefore = finals.ToList();
            var registry = Registro((IdX, 10.0), (IdY, 12.0));
            var (documentBefore, designBefore, registryBefore) = (Snapshot(input), Snapshot(design), JsonSerializer.Serialize(registry.Document));

            var result = LinkedPropertyReconciler.Reconcile(input, design, finals, registry, RackId, "Rack renombrado");

            Assert.True(result.IsSuccess, result.Error);
            Assert.Equal(documentBefore, Snapshot(input));
            Assert.Same(map, input.PropertyValues);
            Assert.Equal(entries, input.PropertyValues.ToList());
            Assert.Equal(designBefore, Snapshot(design));
            Assert.Equal(finalsBefore, finals.ToList());
            Assert.Equal(registryBefore, JsonSerializer.Serialize(registry.Document));

            // Y lo que devuelve no comparte con la entrada nada que se pueda mutar.
            Assert.NotSame(input.PropertyValues, result.Authored.PropertyValues);
            Assert.NotSame(input.ExtensionData, result.Authored.ExtensionData);
        }

        [Fact]
        public void Reconcile_CON_RECHAZO_NO_MODIFICA_NADA_ALCANZABLE_DESDE_SU_ENTRADA()
        {
            var cases = new (string Name, Dictionary<PropertyId, LinkedPropertyEditState> Finals, SelectivePalletDesign Design)[]
            {
                // La variable del vinculo nuevo no existe: no resuelve, despues de aplicar el final.
                ("no resuelve", new Dictionary<PropertyId, LinkedPropertyEditState>
                {
                    [Clearance] = LinkedPropertyEditState.Reference(6.0, VariableId.Parse(IdMissing)),
                }, Diseno(tolerance: 12.0)),

                // Un final valido se aplica y el siguiente nombra una propiedad desconocida.
                ("estado final invalido", new Dictionary<PropertyId, LinkedPropertyEditState>
                {
                    [Clearance] = LinkedPropertyEditState.Reference(6.0, VariableId.Parse(IdX)),
                    [PropertyId.Parse("selective.noExiste")] = LinkedPropertyEditState.Literal(9.0),
                }, Diseno(tolerance: 12.0)),

                // La tolerancia vinculada no se declara y el diseño trae otro valor (V5 §7.2).
                ("edicion incompatible no declarada", new Dictionary<PropertyId, LinkedPropertyEditState>
                {
                    [Clearance] = LinkedPropertyEditState.Literal(6.0),
                }, Diseno(tolerance: 5.0)),
            };

            foreach (var item in cases)
            {
                var input = Doc(new Dictionary<string, SelectivePropertyValueDocument> { [ToleranceToken] = Ref(IdY, "Futuro") });
                var map = input.PropertyValues;
                var entry = map[ToleranceToken];
                var before = Snapshot(input);
                var designBefore = Snapshot(item.Design);

                var result = LinkedPropertyReconciler.Reconcile(input, item.Design, item.Finals, Registro((IdX, 10.0), (IdY, 12.0)));

                Assert.True(before == Snapshot(input), item.Name + ": el documento de entrada cambio.\n" + before + "\n" + Snapshot(input));
                Assert.Same(map, input.PropertyValues);
                Assert.Same(entry, Assert.Single(input.PropertyValues).Value);
                Assert.Equal(designBefore, Snapshot(item.Design));
                Assert.False(result.IsSuccess, item.Name);
                Assert.Null(result.Authored);
            }
        }

        [Fact]
        public void PlanSelectiveApply_Saved_ES_EL_DOCUMENTO_TAL_COMO_SE_LEYO()
        {
            // El rack del dibujo: la holgura vertical vinculada a X, con un campo que escribio un build posterior en su entrada.
            var stored = Doc(new Dictionary<string, SelectivePropertyValueDocument> { [ClearanceToken] = Ref(IdX, "Futuro") });
            var json = new SelectivePalletDesignStore().Serialize(stored);
            var registry = Registro((IdX, 10.0));

            // La ventana escribe lo que abrio, sin cambios: los estados de la apertura y su observacion.
            var open = SelectiveEditorOpen.Resolve(new SelectivePalletDesignStore().Deserialize(json), registry);
            Assert.True(open.IsOpen, open.Error);
            var write = new SelectiveDoorWrite(7, default, RackId, "Rack A", open.Design, new SelectiveRackSystem(), open.LinkedPropertyStates,
                Opening: SelectiveOpeningObservation.Observe(open));

            var plan = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, json, registry, write);

            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(Snapshot(new SelectivePalletDesignStore().Deserialize(json)), Snapshot(plan.Saved));
            Assert.Equal("Futuro=7", Raw(plan.Saved.PropertyValues[ClearanceToken].ExtensionData));
        }

        [Fact]
        public void UNA_ENTRADA_CON_LA_MISMA_FUENTE_FINAL_SE_CONSERVA_CON_SU_ExtensionData()
        {
            Dictionary<string, SelectivePropertyValueDocument> Bound() => new Dictionary<string, SelectivePropertyValueDocument>
            {
                [ClearanceToken] = Ref(IdX, "Futuro", "7"),
                [ToleranceToken] = Ref(IdY, "Futuro", "8"),
            };
            var registry = Registro((IdX, 10.0), (IdY, 12.0));
            var design = Diseno(clearance: 10.0, tolerance: 12.0);

            // Misma fuente final -> la entrada se conserva tal cual, con su ExtensionData. Sin final -> intacta.
            var same = LinkedPropertyReconciler.Reconcile(Doc(Bound()), design, new Dictionary<PropertyId, LinkedPropertyEditState>
            {
                [Clearance] = LinkedPropertyEditState.Reference(6.0, VariableId.Parse(IdX)),
            }, registry);

            Assert.True(same.IsSuccess, same.Error);
            var kept = same.Authored.PropertyValues[ClearanceToken];
            Assert.Equal((SelectivePropertyValueDocument.ProjectVariableKind, IdX, "Futuro=7"), (kept.Kind, kept.VariableId, Raw(kept.ExtensionData)));
            var untouched = same.Authored.PropertyValues[ToleranceToken];
            Assert.Equal((SelectivePropertyValueDocument.ProjectVariableKind, IdY, "Futuro=8"), (untouched.Kind, untouched.VariableId, Raw(untouched.ExtensionData)));

            // Fuente distinta -> la sustituye (sin lo que traia la anterior). Final literal -> la quita.
            var other = LinkedPropertyReconciler.Reconcile(Doc(Bound()), design, new Dictionary<PropertyId, LinkedPropertyEditState>
            {
                [Clearance] = LinkedPropertyEditState.Reference(6.0, VariableId.Parse(IdY)),
                [Tolerance] = LinkedPropertyEditState.Literal(2.5),
            }, registry);

            Assert.True(other.IsSuccess, other.Error);
            var replaced = Assert.Single(other.Authored.PropertyValues);
            Assert.Equal(ClearanceToken, replaced.Key);
            Assert.Equal((SelectivePropertyValueDocument.ProjectVariableKind, IdY), (replaced.Value.Kind, replaced.Value.VariableId));
            Assert.True(replaced.Value.ExtensionData == null || replaced.Value.ExtensionData.Count == 0);
        }

        [Fact]
        public void LA_LINEA_Y_EL_MINOR_SE_CONSERVAN_AL_RECONCILIAR()
        {
            var registry = Registro((IdP, 3.5), (IdQ, 3.75));
            var design = Diseno(peralte: 3.5);
            Dictionary<PropertyId, LinkedPropertyEditState> Final(LinkedPropertyEditState state) => new Dictionary<PropertyId, LinkedPropertyEditState> { [Peralte] = state };
            Dictionary<string, SelectivePropertyValueDocument> Linked() => new Dictionary<string, SelectivePropertyValueDocument> { [PeralteToken] = Ref(IdP) };

            // 1.x con vinculo -> 2.0.
            var linked = LinkedPropertyReconciler.Reconcile(
                Doc(schemaVersion: SelectivePalletDesignDocument.CurrentSchemaVersion), design, Final(LinkedPropertyEditState.Reference(3.0, VariableId.Parse(IdP))), registry);
            Assert.True(linked.IsSuccess, linked.Error);
            Assert.Equal("2.0", linked.Authored.SchemaVersion);

            // Quitar el ultimo vinculo deja la linea en 2.x, tambien al escribir.
            var unlinked = LinkedPropertyReconciler.Reconcile(Doc(Linked()), design, Final(LinkedPropertyEditState.Literal(3.5)), registry);
            Assert.True(unlinked.IsSuccess, unlinked.Error);
            Assert.False(unlinked.Authored.HasPropertyValues);
            Assert.Equal("2.0", unlinked.Authored.SchemaVersion);
            Assert.Contains("\"SchemaVersion\":\"2.0\"", new SelectivePalletDesignStore().Serialize(unlinked.Authored));

            // 3.x es pegajosa aunque el rack sea formado, al vincular y al desvincular.
            var structuralLine = LinkedPropertyReconciler.Reconcile(
                Doc(schemaVersion: SelectivePalletDesignDocument.StructuralSchemaVersion), design, Final(LinkedPropertyEditState.Reference(3.0, VariableId.Parse(IdP))), registry);
            Assert.True(structuralLine.IsSuccess, structuralLine.Error);
            Assert.Equal("3.0", structuralLine.Authored.SchemaVersion);
            var structuralUnlinked = LinkedPropertyReconciler.Reconcile(
                Doc(Linked(), SelectivePalletDesignDocument.StructuralSchemaVersion), design, Final(LinkedPropertyEditState.Literal(3.5)), registry);
            Assert.True(structuralUnlinked.IsSuccess, structuralUnlinked.Error);
            Assert.Equal("3.0", structuralUnlinked.Authored.SchemaVersion);

            // Un minor mayor de la misma linea se conserva.
            var minor = LinkedPropertyReconciler.Reconcile(
                Doc(Linked(), "2.7"), design, Final(LinkedPropertyEditState.Reference(3.0, VariableId.Parse(IdQ))), Registro((IdP, 3.5), (IdQ, 3.5)));
            Assert.True(minor.IsSuccess, minor.Error);
            Assert.Equal("2.7", minor.Authored.SchemaVersion);
        }

        // ================================================================ P-36: desconocidos (K)

        private static JsonObject Stored(Dictionary<string, SelectivePropertyValueDocument> propertyValues = null, string schemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion)
            => JsonNode.Parse(new SelectivePalletDesignStore().Serialize(Doc(propertyValues, schemaVersion))).AsObject();

        private static JsonObject Entry(JsonObject stored, string token) => stored["PropertyValues"]![token]!.AsObject();

        /// <summary>
        /// La tabla de §3 «Desconocidos», como hoy: lo que se preserva sin interpretar al leer, reconciliar y escribir; lo que el store
        /// rechaza al leer; y lo que se admite al leer y falla cerrado al resolver.
        /// </summary>
        [Theory]
        [InlineData("preserva: campo desconocido de la raiz")]
        [InlineData("preserva: campo desconocido de una entrada projectVariable")]
        [InlineData("preserva: minor mayor de la misma linea")]
        [InlineData("rechaza: referencia mal formada")]
        [InlineData("rechaza: referencia con expresion")]
        [InlineData("rechaza: expresion sin arbol")]
        [InlineData("rechaza: expresion con variable")]
        [InlineData("rechaza: expresion con campo desconocido")]
        [InlineData("rechaza: fuente desconocida")]
        [InlineData("rechaza: mayor superior")]
        [InlineData("rechaza: estructural bajo su linea")]
        [InlineData("falla al resolver: token desconocido")]
        [InlineData("falla al resolver: entrada nula")]
        public void LA_TABLA_DE_DESCONOCIDOS_SE_PRESERVA_O_SE_RECHAZA_COMO_HOY(string caso)
        {
            var store = new SelectivePalletDesignStore();
            var registry = Registro((IdX, 10.0));
            var stored = Stored(new Dictionary<string, SelectivePropertyValueDocument> { [ClearanceToken] = Ref(IdX) });
            var expression = JsonNode.Parse("{\"Node\":\"ref\",\"Namespace\":\"projectVariable\",\"Id\":\"" + IdX + "\"}");

            switch (caso)
            {
                case "preserva: campo desconocido de la raiz":
                    stored["RaizFutura"] = 7;
                    Assert.Contains("\"RaizFutura\":7", SaveAgain(stored));
                    return;
                case "preserva: campo desconocido de una entrada projectVariable":
                    Entry(stored, ClearanceToken)["Futuro"] = "x";
                    Assert.Contains("\"Futuro\":\"x\"", SaveAgain(stored));
                    return;
                case "preserva: minor mayor de la misma linea":
                    stored["SchemaVersion"] = "2.7";
                    Assert.Contains("\"SchemaVersion\":\"2.7\"", SaveAgain(stored));
                    return;
                case "rechaza: referencia mal formada":
                    Entry(stored, ClearanceToken)["VariableId"] = "no-es-un-guid";
                    break;
                case "rechaza: referencia con expresion":
                    Entry(stored, ClearanceToken)["Expression"] = expression;
                    break;
                case "rechaza: expresion sin arbol":
                    stored["PropertyValues"]![ClearanceToken] = JsonNode.Parse("{\"Kind\":\"expression\"}");
                    break;
                case "rechaza: expresion con variable":
                    stored["PropertyValues"]![ClearanceToken] = new JsonObject { ["Kind"] = "expression", ["VariableId"] = IdX, ["Expression"] = expression };
                    break;
                case "rechaza: expresion con campo desconocido":
                    stored["PropertyValues"]![ClearanceToken] = new JsonObject { ["Kind"] = "expression", ["Expression"] = expression, ["Futuro"] = 1 };
                    break;
                case "rechaza: fuente desconocida":
                    Entry(stored, ClearanceToken)["Kind"] = "futureKind";
                    break;
                case "rechaza: mayor superior":
                    stored["SchemaVersion"] = "4.0";
                    break;
                case "rechaza: estructural bajo su linea":
                    stored["HeaderConstruction"] = "StructuralBolted";
                    break;
                case "falla al resolver: token desconocido":
                    stored["PropertyValues"]!["selective.noExiste"] = new JsonObject { ["Kind"] = "projectVariable", ["VariableId"] = IdX };
                    AssertAdmittedAndFailsClosed(store.Deserialize(stored.ToJsonString()), registry, SelectiveEffectiveOutcome.UnknownPropertyId);
                    return;
                case "falla al resolver: entrada nula":
                    stored["PropertyValues"]![ClearanceToken] = null;
                    AssertAdmittedAndFailsClosed(store.Deserialize(stored.ToJsonString()), registry, null);
                    return;
                default:
                    throw new ArgumentOutOfRangeException(nameof(caso), caso, "Caso sin definir.");
            }

            Assert.Throws<InvalidOperationException>(() => store.Deserialize(stored.ToJsonString()));

            // Leer, reconciliar un guardado que no toca la holgura (el diseño abierto, sin estados finales) y volver a escribir.
            string SaveAgain(JsonObject document)
            {
                var read = store.Deserialize(document.ToJsonString());
                var open = SelectiveEditorOpen.Resolve(read, registry);
                Assert.True(open.IsOpen, open.Error);
                var result = LinkedPropertyReconciler.Reconcile(read, open.Design, new Dictionary<PropertyId, LinkedPropertyEditState>(), registry);
                Assert.True(result.IsSuccess, result.Error);
                return store.Serialize(result.Authored);
            }
        }

        private static void AssertAdmittedAndFailsClosed(
            SelectivePalletDesignDocument read, ProjectVariablesReadResult registry, SelectiveEffectiveOutcome? outcome)
        {
            var resolution = new SelectiveEffectiveDesignResolver().ResolveAccredited(read, registry);
            Assert.False(resolution.IsSuccess);
            Assert.Null(resolution.Design);
            if (outcome.HasValue)
            {
                Assert.Equal(outcome.Value, resolution.Outcome);
            }

            var reconciled = LinkedPropertyReconciler.Reconcile(read, Diseno(), new Dictionary<PropertyId, LinkedPropertyEditState>(), registry);
            Assert.Equal(LinkedPropertyReconcileOutcome.NotResolvable, reconciled.Outcome);
            Assert.Null(reconciled.Authored);
        }

        [Fact]
        public void EL_PREFLIGHT_NO_MUTA_EL_DOCUMENTO_CON_EL_PERALTE_VINCULADO()
        {
            // Pin: el preflight trabaja sobre copias. Su entrada (el documento del rack, su mapa y su entrada del peralte) queda igual
            // bit a bit tras cambiar el valor de la variable y tras desvincular el peralte.
            var doc = Doc(new Dictionary<string, SelectivePropertyValueDocument> { [PeralteToken] = Ref(IdP, "Futuro") });
            doc.ExtensionData = new Dictionary<string, JsonElement> { ["RaizFutura"] = JsonDocument.Parse("1").RootElement.Clone() };
            var map = doc.PropertyValues;
            var entry = map[PeralteToken];
            var before = Snapshot(doc);
            var entries = new[] { ProjectVariableScanEntry.Selective("def-1", RackId, doc) };
            var registry = Registro((IdP, 3.5)).Document;

            var changed = ProjectVariableMutationPreflight.ChangeValue(registry, VariableId.Parse(IdP), VariableDefinition.Literal(4.0), entries);
            Assert.True(changed.IsSuccess, changed.Error);
            Assert.Equal(before, Snapshot(doc));

            var unlinked = ProjectVariableMutationPreflight.Unlink(registry, RackId, Peralte, entries);
            Assert.True(unlinked.IsSuccess, unlinked.Error);
            Assert.Equal(before, Snapshot(doc));

            Assert.Same(map, doc.PropertyValues);
            Assert.Same(entry, doc.PropertyValues[PeralteToken]);
        }
    }
}
