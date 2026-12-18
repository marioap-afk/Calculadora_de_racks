using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.BomItems;
using RackCad.Application.Catalogs;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 22 (ADR-0067 §5): where a formula with conditions goes. A number goes in a length, a number, a measure or a count of any rack and the
    /// quantity of an item of the BOM; a condition, in a variable Sí/No and in a yes/no of any rack. The page «Variables», the fields of a Selectivo, a
    /// Dinámico and a loose cabecera, the items of the BOM, the library and the classic window. The engine is in <see cref="ExpressionConditionTests"/>.
    /// </summary>
    public class ConditionFormulaTests
    {
        private const string Alto = X;
        private const string Refuerzo = Y;
        private const string Cuantos = H;
        private const string Ancho = G8ContractTestSupport.IdD;

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        /// <summary>ALTO is a length, REFUERZO a Sí/No and N a number; <paramref name="more"/>, what each test adds.</summary>
        private static ProjectVariablesDocument Register(double alto = 240.0, bool refuerzo = false, double n = 3.0, params string[] more)
            => G9ContractTestSupport.Registry(new[]
            {
                G9ContractTestSupport.Literal(Alto, "ALTO", alto), LinkedYesNoTests.YesNoJson(Refuerzo, "REFUERZO", refuerzo), LinkedNumberTests.NumberJson(Cuantos, "N", n),
            }.Concat(more).ToArray());

        private static UsableProjectVariablesRegistry Usable(ProjectVariablesDocument register) => UsableProjectVariablesRegistry.Accredit(Read(register)).Registry;

        /// <summary>The formula as the field of <paramref name="row"/> takes it.</summary>
        private static LinkedPropertyAuthoringResult Typed(LinkedPropertyRow row, string text, ProjectVariablesDocument register)
            => new LinkedPropertyExpressionAuthoring(LinkedPropertyAuthoringContext.For(row, Usable(register))).Run(text);

        private static LinkedPropertyEditState Formula(LinkedPropertyRow row, string text, ProjectVariablesDocument register, double number, out double value)
        {
            var typed = Typed(row, text, register);
            Assert.True(typed.Succeeded, text + ": " + string.Join(" | ", typed.Diagnostics.Select(one => one.Code + " " + one.Words)));
            value = typed.Value;
            return LinkedPropertyEditState.Expression(number, typed.Expression);
        }

        // ------------------------------------------------------------------ the page «Variables»

        private static ProjectVariableDraftRow New(string name, string text, VariableType type = VariableType.Length, string key = "nueva")
            => new ProjectVariableDraftRow(key, true, name, text, Type: type);

        private static ProjectVariablesBatchResult Plan(ProjectVariablesDocument register, params ProjectVariableDraftRow[] rows)
            => Plan(register, Array.Empty<ProjectVariableScanEntry>(), rows);

        private static ProjectVariablesBatchResult Plan(ProjectVariablesDocument register, IReadOnlyList<ProjectVariableScanEntry> entries, params ProjectVariableDraftRow[] rows)
            => ProjectVariablesBatch.Plan(Read(register), entries, new ProjectVariablesBatchRequest(rows, Array.Empty<string>()), Context);

        private static ProjectVariablesDocument Written(ProjectVariablesBatchResult result, ProjectVariablesDocument register)
        {
            Assert.True(result.IsSuccess, string.Join(" | ", result.Errors.Select(error => error.Text)));
            return result.Plan.RegistryMutation.ApplyTo(register);
        }

        private static string Error(ProjectVariablesBatchResult result, string key, ProjectVariableDraftField field = ProjectVariableDraftField.Definition)
            => Assert.Single(result.Errors, error => error.Key == key && error.Field == field).Text;

        [Theory]
        [InlineData("=ALTO > 200", 1.0)]
        [InlineData("=ALTO ≤ 200", 0.0)]
        [InlineData("=Y(ALTO > 200, REFUERZO)", 0.0)]
        [InlineData("=O(ALTO > 200, REFUERZO)", 1.0)]
        [InlineData("=NO(REFUERZO)", 1.0)]
        [InlineData("=REFUERZO", 0.0)]
        public void AVariableSiNoTakesACondition(string text, double value)
        {
            var register = Register();
            var result = Plan(register, New("PISO", text, VariableType.Boolean));
            Assert.Equal(value, result.FinalValues["nueva"]);

            // It is stored with its type and its tree, and the register is read again with it.
            var written = Written(result, register);
            var stored = Assert.Single(written.Variables, variable => variable.Name == "PISO");
            Assert.Equal(("Boolean", "expression"), (stored.Type, stored.Definition.Kind));
            var again = G8ContractTestSupport.ReadRegistry(new ProjectVariablesStore().Serialize(written));
            Assert.Equal(value, RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(Usable(again))).Result(SymbolId.ProjectVariable(stored.VariableId)).Value);
        }

        [Theory]
        [InlineData("=SI(ALTO > 200, 3, 2)", VariableType.Length, 3.0)]
        [InlineData("=SI(REFUERZO, 4, 3.5)", VariableType.Length, 3.5)]
        [InlineData("=SI(ALTO > 200, 6, 4)", VariableType.Number, 6.0)]
        [InlineData("=N * SI(REFUERZO, 2, 1)", VariableType.Number, 3.0)]
        public void ALengthAndANumberTakeSi(string text, VariableType type, double value)
        {
            var result = Plan(Register(), New("SALE", text, type));
            Assert.True(result.IsSuccess, string.Join(" | ", result.Errors.Select(error => error.Text)));
            Assert.Equal(value, result.FinalValues["nueva"]);
        }

        [Theory]
        [InlineData("=ALTO > 200", VariableType.Length, "«ALTO > 200» da Sí o No, y aquí va un número: usa =SI(ALTO > 200, 1, 0).")]
        [InlineData("={ALTO} > 200", VariableType.Number, "«ALTO > 200» da Sí o No, y aquí va un número: usa =SI(ALTO > 200, 1, 0).")] // as the page sends it
        [InlineData("=SI(ALTO > 200, 1, 0)", VariableType.Boolean, "«SI(ALTO > 200, 1, 0)» da un número, y aquí va una condición: escribe una comparación, por ejemplo =ALTO > 200.")]
        [InlineData("=SI({REFUERZO}, {ALTO}, {REFUERZO})", VariableType.Length, "Los dos valores de SI tienen que ser de la misma clase: dos números o dos condiciones.")]
        [InlineData("=100 < ALTO < 200", VariableType.Boolean, "No se encadenan comparaciones: en vez de A < B < C, escribe Y(A < B, B < C).")]
        [InlineData("=SI({REFUERZO} > 0, 1, 2)", VariableType.Length, "Compara dos números: «REFUERZO» ya da Sí o No. Escríbelo solo, o NO(REFUERZO).")]
        public void AFormulaOfTheOtherKindSaysWhatToWrite(string text, VariableType type, string says)
            => Assert.Equal(says, Error(Plan(Register(), New("PISO", text, type)), "nueva"));

        /// <summary>A list and a text still enter no formula, nor the condition of one.</summary>
        [Fact]
        public void AListEntersNoCondition()
        {
            var register = Register(more: LinkedChoiceTests.ChoiceJson(Ancho, "ESTILO", VariableType.ChoiceDimensionStyle, "Standard"));
            Assert.Equal("«ESTILO» es una variable de lista (Estilo de cota): no entra en una fórmula.", Error(Plan(register, New("PISO", "=ESTILO > 2", VariableType.Boolean)), "nueva"));
            Assert.Equal("«ESTILO» es una variable de lista (Estilo de cota): no entra en una fórmula.", Error(Plan(register, New("PISO", "=SI(ESTILO, 1, 2)")), "nueva"));
            Assert.Equal("Una variable de lista no tiene fórmula: elige una opción de su lista.",
                Error(Plan(register, New("OTRO", "=SI(REFUERZO, 1, 2)", VariableType.ChoiceDimensionStyle)), "nueva"));
        }

        /// <summary>The condition follows its variables by identity: it changes with their values and not with their names.</summary>
        [Fact]
        public void AConditionFollowsItsVariablesAndTheirNames()
        {
            var register = Register();
            var made = Written(Plan(register, New("PISO", "=ALTO > 200", VariableType.Boolean)), register);
            var piso = made.Variables.Single(variable => variable.Name == "PISO").VariableId;

            var moved = Plan(made, new ProjectVariableDraftRow(Alto, false, "ALTURA", "120"));
            Assert.Equal((1.0, 0.0), (moved.BaseValues[piso], moved.FinalValues[piso]));
            var written = Written(moved, made);
            var names = written.Variables.Select(variable => (variable.VariableId, variable.Name)).ToList();
            var shown = ProjectVariableFormulaText.FromDefinition(Usable(written).Targets().Single(target => target.VariableId.Value == piso).Definition, names);
            Assert.Equal("={§" + Alto + "§} > 200", shown);
            Assert.Equal("=ALTURA > 200", ProjectVariableFormulaText.Decode(shown, key => names.Single(one => one.VariableId == key).Name));

            // Back to a plain «No».
            Assert.Equal(0.0, Plan(made, new ProjectVariableDraftRow(piso, false, "PISO", "0")).FinalValues[piso]);
        }

        [Fact]
        public void AVariableUsedInsideAConditionIsNotDeletedAndACycleThroughOneIsRefused()
        {
            var register = Register();
            var made = Written(Plan(register, New("PISO", "=SI(REFUERZO, N > 100, ALTO > 200)", VariableType.Boolean)), register);
            foreach (var used in new[] { (Alto, "ALTO"), (Refuerzo, "REFUERZO"), (Cuantos, "N") })
            {
                foreach (var removal in new[] { ProjectVariableDraftRemoval.Delete, ProjectVariableDraftRemoval.UnlinkAllAndDelete })
                {
                    Assert.Equal("La usa la fórmula de «PISO»: cámbiala antes de eliminar esta variable.",
                        Error(Plan(made, new ProjectVariableDraftRow(used.Item1, false, used.Item2, null, removal)), used.Item1, ProjectVariableDraftField.Removal));
                }
            }

            var piso = made.Variables.Single(variable => variable.Name == "PISO").VariableId;
            var cycle = Plan(made, new ProjectVariableDraftRow(Cuantos, false, "N", "=SI({§" + piso + "§}, 1, 2)"));
            Assert.Equal("La fórmula forma un ciclo.", Error(cycle, Cuantos));
        }

        /// <summary>A drawing that already has a variable called «Y»: its formulas do not change, and beside it «Y(…)» is the function.</summary>
        [Fact]
        public void AVariableCalledYIsNotTheFunctionY()
        {
            var names = new List<(string Key, string Name)> { (Alto, "Y"), (Refuerzo, "SI"), (Cuantos, "N") };
            Assert.Equal("=Y({§" + Alto + "§} > 2, {§" + Refuerzo + "§})", ProjectVariableFormulaText.Encode("=Y(Y > 2, SI)", names));
            Assert.Equal("=SI ({§" + Refuerzo + "§}, {§" + Alto + "§}, 0) + {§" + Alto + "§}", ProjectVariableFormulaText.Encode("=SI ({SI}, y, 0) + {Y}", names));
            Assert.Equal("=Y(Y > 2, SI)", ProjectVariableFormulaText.Decode(ProjectVariableFormulaText.Encode("=Y(Y > 2, SI)", names), key => names.Single(one => one.Key == key).Name));

            var register = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(Alto, "Y", 5.0), LinkedYesNoTests.YesNoJson(Refuerzo, "SI", true));
            var made = Plan(register, New("AMBAS", ProjectVariableFormulaText.Encode("=Y(Y > 2, SI)", names), VariableType.Boolean), New("DOBLE", "=Y * 2", key: "otra"));
            Assert.Equal((1.0, 10.0), (made.FinalValues["nueva"], made.FinalValues["otra"]));
            var written = Written(made, register);
            var ambas = Usable(written).Targets().Single(target => target.Name == "AMBAS").Definition;
            Assert.Equal("=Y({§" + Alto + "§} > 2, {§" + Refuerzo + "§})", ProjectVariableFormulaText.FromDefinition(ambas, names));
        }

        /// <summary>Two variables with the same name: a condition that names them bare chooses none; with one of them renamed in the same draft, each is its own.</summary>
        [Fact]
        public void AConditionDoesNotChooseBetweenTwoVariablesOfTheSameName()
        {
            var register = Register(more: LinkedYesNoTests.YesNoJson(Ancho, "ALTO", true));
            Assert.Equal("Hay más de una variable con ese nombre.", Error(Plan(register, New("PISO", "=ALTO > 200", VariableType.Boolean)), "nueva"));
            var made = Plan(register, New("PISO", "=Y({§" + Alto + "§} > 200, {§" + Ancho + "§})", VariableType.Boolean), new ProjectVariableDraftRow(Ancho, false, "CON TOPE", null));
            Assert.Equal(1.0, made.FinalValues["nueva"]);
            Assert.Equal("CON TOPE", Written(made, register).Variables.Single(variable => variable.VariableId == Ancho).Name);
        }

        /// <summary>A register with a formula of the other kind (edited by hand) is read: the variable has no value, and says why.</summary>
        [Fact]
        public void AStoredFormulaOfTheOtherKindHasNoValueAndSaysWhy()
        {
            var register = Register(more: G9ContractTestSupport.Expression(Ancho, "MALA", G8ContractTestSupport.Binary("gt", G8ContractTestSupport.Reference(Alto), G8ContractTestSupport.Number(2))));
            var result = Plan(register, New("SALE", "=MALA + 1"));
            Assert.Null(result.BaseValues[Ancho]);
            Assert.Equal("Depende de «MALA», que no tiene valor.", Error(result, "nueva"));
            // Corrected in the page, it and whoever uses it have a value again.
            var fixedOne = Plan(register, new ProjectVariableDraftRow(Ancho, false, "MALA", "=SI(ALTO > 2, 5, 6)"), New("SALE", "=MALA + 1"));
            Assert.Equal((5.0, 6.0), (fixedOne.FinalValues[Ancho], fixedOne.FinalValues["nueva"]));
        }

        // ------------------------------------------------------------------ the register in the file

        [Fact]
        public void TheRegisterDoesNotChangeItsVersionAndOneWithoutConditionsIsWrittenAsBefore()
        {
            var store = new ProjectVariablesStore();
            var plain = Register(more: G9ContractTestSupport.Expression(Ancho, "DOBLE", G8ContractTestSupport.Binary("mul", G8ContractTestSupport.Reference(Alto), G8ContractTestSupport.Number(2))));
            var before = store.Serialize(plain);
            var written = store.Serialize(Written(Plan(plain, New("PISO", "=ALTO > 200", VariableType.Boolean)), plain));

            Assert.Equal("1.0", ProjectVariablesDocument.CurrentSchemaVersion);
            Assert.Equal(Compact(before).Substring(0, Compact(before).LastIndexOf(']')), Compact(written).Substring(0, Compact(before).LastIndexOf(']'))); // what was there, byte by byte
            Assert.Contains("\"Node\":\"gt\"", Compact(written));

            // As an older RackCad with this formula: a node the version does not know makes the register not readable, and it is never written over.
            var later = store.Deserialize(written.Replace("\"gt\"", "\"between\"", StringComparison.Ordinal));
            Assert.NotEqual(ProjectVariablesReadOutcome.Readable, later.Outcome);
        }

        private static string Compact(string json) => string.Concat(json.Where(letter => !char.IsWhiteSpace(letter)));

        // ------------------------------------------------------------------ the fields of a Selectivo

        private static SelectiveLinkedPropertyDescriptor Selective(string token)
        {
            Assert.True(Context.Properties.TryGetDescriptor(PropertyId.Parse(token), out var row), token);
            return row;
        }

        [Fact]
        public void AFieldTakesTheKindOfItsOwnAndSaysWhatToWrite()
        {
            var register = Register();
            var plate = Selective("selective.drawBasePlate");
            var peralte = Selective(PeralteToken);
            Assert.Equal(1.0, Typed(plate, "=Y(ALTO > 200, NO(REFUERZO))", register).Value);
            Assert.Equal(CanonicalShapeKind.DirectReference, Typed(plate, "=REFUERZO", register).Shape.Kind);
            Assert.Equal(4.0, Typed(peralte, "=SI(ALTO > 200, 4, 3)", register).Value);
            Assert.Equal(3.0, Typed(peralte, "=SI(REFUERZO, 4, N)", register).Value);

            string Refused(LinkedPropertyRow row, string text)
            {
                var typed = Typed(row, text, register);
                Assert.False(typed.Succeeded, text);
                return typed.Diagnostics[0].Words;
            }

            Assert.Equal("«ALTO» da un número, y aquí va una condición: escribe una comparación, por ejemplo =ALTO > 200.", Refused(plate, "=ALTO"));
            Assert.Equal("«REFUERZO» da Sí o No, y aquí va un número: usa =SI(REFUERZO, 1, 0).", Refused(peralte, "=REFUERZO"));
            Assert.Equal("Usa punto decimal (6.5). La coma solo separa argumentos, con un espacio detrás: MAX(A, 5).", Refused(peralte, "=SI(ALTO > 200,3,2)")); // as «Variables» says it
            Assert.Null(Refused(peralte, "=ALTO +")); // each field says it in its own words
            Assert.Equal("«ALTO > 2» da Sí o No, y aquí va un número: usa =SI(ALTO > 2, 1, 0).", Refused(peralte, "=ALTO > 2"));
            Assert.Equal("«REFUERZO» da Sí o No, y ahí va un número: usa SI(REFUERZO, 1, 0).", Refused(peralte, "=REFUERZO * 4"));
            Assert.Equal("SI lleva tres argumentos: SI(condición, valor si se cumple, valor si no).", Refused(peralte, "=SI(REFUERZO, 4)"));
            Assert.Equal("Función desconocida «IF»: solo hay MIN, MAX, ABS, SI, Y, O y NO.", Refused(peralte, "=IF(REFUERZO, 4, 3)"));

            // A choice takes only the name of a variable of its list, as before.
            var drawn = Register(more: LinkedChoiceTests.ChoiceJson(Ancho, "COTAS", VariableType.ChoiceDimensions, "Minimum"));
            Assert.Equal(LinkedPropertyEditDiagnosticCode.OnlyAVariable, Typed(Selective("selective.dimensions"), "=SI(COTAS, COTAS, COTAS)", drawn).Diagnostics[0].Code);
            Assert.True(Typed(Selective("selective.dimensions"), "=COTAS", drawn).Succeeded);
        }

        /// <summary>The field with its session: Enter takes a formula whose only operator is a comparison, and the text shows it back.</summary>
        [Theory]
        [InlineData("=ALTO>200")]
        [InlineData("=ALTO<200")]
        [InlineData("=N=3")]
        [InlineData("=ALTO≥200")]
        public void EnterReadsAComparisonAsAFormula(string text)
        {
            var context = LinkedPropertyAuthoringContext.For(Selective("selective.drawBasePlate"), Usable(Register()));
            var session = new LinkedPropertyEditSession(LinkedPropertyEditState.Literal(1.0), context.DirectSelectionOptions(), context);
            session.Type(text);
            Assert.True(session.TryCommitByEnter(out var error), error);
            Assert.True(session.Committed.IsExpression);
            Assert.Equal(text.Replace("≥", ">=").Replace(">", " > ").Replace(" > =", " >= ").Replace("<", " < ").Replace("N=", "N = "), session.Text);
            Assert.True(session.TryGetEffectiveValue(out var value));
            Assert.Equal(text.Contains('<') ? 0.0 : 1.0, value);
        }

        [Fact]
        public void TheYesNoAndTheMeasureOfASelectivoFollowTheirConditions()
        {
            var register = Register(alto: 240.0);
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.Recompose(), draft.LastError);
            var plate = Selective("selective.drawBasePlate");
            var peralte = Selective(PeralteToken);

            Assert.Null(draft.SetLinkedSource(plate.PropertyId, Formula(plate, "=ALTO < 200", register, 1.0, out var shown), shown).Error);
            Assert.Null(draft.SetLinkedSource(peralte.PropertyId, Formula(peralte, "=SI(ALTO > 200, 4, 3)", register, 3.0, out var four), four).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal((false, 4.0), (draft.Design.DrawBasePlate, draft.Design.PostPeralte));

            // In the drawing, the rack keeps its formulas and the page redraws it when ALTO changes.
            var rack = SelectivePalletDesignDocument.From(draft.Design, RackA, "Rack A");
            rack.PropertyValues = draft.LinkedPropertyFinalStates.Where(pair => pair.Value.IsExpression)
                .ToDictionary(pair => pair.Key.Value, pair => SelectivePropertyValueDocument.FromExpression(pair.Value.Source.Expression));
            Assert.Equal(2, rack.PropertyValues.Count);
            rack.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
            var store = new SelectivePalletDesignStore();
            var stored = store.Deserialize(store.Serialize(rack));
            var open = SelectiveEditorOpen.Resolve(stored, Read(Register(alto: 150.0)), Context);
            Assert.True(open.IsOpen, open.Error);
            Assert.Equal((true, 3.0), (open.Design.DrawBasePlate, open.Design.PostPeralte));

            var result = Plan(register, new[] { View(stored) }, new ProjectVariableDraftRow(Alto, false, "ALTO", "150"));
            Assert.True(result.IsSuccess, string.Join(" | ", result.Errors.Select(error => error.Text)));
            Assert.Equal(new[] { RackA }, result.RedrawnRackIds);
            Assert.Equal((true, 3.0), (result.Plan.RackMutations.Single().EffectiveOutput.DrawBasePlate, result.Plan.RackMutations.Single().EffectiveOutput.PostPeralte));

            // A rack that reads ALTO inside a condition keeps it from being unlinked from the page, as any formula.
            Assert.Contains("la usa dentro de una fórmula de propiedad",
                Error(Plan(register, new[] { View(stored) }, new ProjectVariableDraftRow(Alto, false, "ALTO", null, ProjectVariableDraftRemoval.UnlinkAllAndDelete)), Alto, ProjectVariableDraftField.Removal));
        }

        /// <summary>A file edited by hand: a number on a yes/no, a condition on a measure. Neither is drawn, and the reason names the field.</summary>
        [Theory]
        [InlineData("selective.drawBasePlate", "mul", "su fórmula no da Sí o No.")]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, "gt", "su fórmula no da un número.")]
        public void AStoredFormulaOfTheOtherKindIsNotDrawn(string token, string node, string says)
        {
            var design = LinkedPropertyContractCases.Of(ProjectPropertyIds.SelectiveVerticalClearanceToken).Design(5.0);
            var rack = SelectivePalletDesignDocument.From(design, RackA, "Rack A");
            Assert.True(BoundExpressionTokens.TryParseNodeToken(node, out _, out var wrong));
            rack.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
            {
                [token] = SelectivePropertyValueDocument.FromExpression(BoundExpression.Binary(wrong.Value, BoundExpression.Reference(SymbolId.ProjectVariable(Alto)), BoundExpression.Number(1.0))),
            };
            rack.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;

            var open = SelectiveEditorOpen.Resolve(rack, Read(Register()), Context);
            Assert.False(open.IsOpen);
            Assert.Contains("ResultKindMismatch", open.Error);

            // And it can be repaired: the field stays with its number.
            Assert.True(LinkedPropertyDescriptorSet.TryCreate(new[] { Selective(token) }, out var rows, out var problem), problem);
            var inspection = LinkedPropertyInspection.InspectBinding(token, rack.PropertyValues[token], rows, Usable(Register()));
            Assert.Equal((BindingInspectionOutcome.RepairableIntrinsic, says), (inspection.Outcome, inspection.Words));
        }

        // ------------------------------------------------------------------ a Dinámico and a loose cabecera

        [Fact]
        public void TheFieldsOfADinamicoFollowTheirConditions()
        {
            var register = Register(alto: 240.0);
            var draft = DynamicLinkedPropertyTests.Draft(fronts: 2, levels: 3);
            LinkedPropertyRow Row(string token)
            {
                Assert.True(DynamicLinkedProperties.TryGet(PropertyId.Parse(token), out var row), token);
                return row;
            }

            void Put(string token, string text, double number)
            {
                var state = Formula(Row(token), text, register, number, out var value);
                draft.SetSource(new[] { PropertyId.Parse(token) }, state, value, null);
                Assert.True(draft.Recompose(), draft.LastError);
            }

            Put("dynamic.front.levels@1", "=SI(ALTO > 200, 4, 2)", 3.0);
            Put("dynamic.numberFronts", "=O(ALTO < 200, REFUERZO)", 1.0);
            var store = new RackProjectStore();
            var design = store.Deserialize(store.Serialize(RackProject.ForDynamic(draft.Design))).DynamicDesign;
            Assert.Equal(2, design.ValueLinks.Count);

            foreach (var (alto, levels, numbered) in new[] { (240.0, 4, false), (150.0, 2, true) })
            {
                var resolved = DynamicEffectiveDesign.Resolve(design, Read(Register(alto)), Catalog);
                Assert.True(resolved.IsSuccess, resolved.Error);
                Assert.True(DynamicLinkedProperties.TryGet(PropertyId.Parse("dynamic.front.levels@1"), out var level));
                Assert.True(DynamicLinkedProperties.TryGet(PropertyId.Parse("dynamic.numberFronts"), out var number));
                Assert.Equal((levels, numbered ? 1.0 : 0.0), ((int)level.Read(resolved.Design, Catalog), number.Read(resolved.Design, Catalog)));
            }

            Assert.False(Typed(Row("dynamic.numberFronts"), "=N", register).Succeeded);
            Assert.False(Typed(Row("dynamic.front.levels@1"), "=REFUERZO", register).Succeeded);
        }

        [Fact]
        public void TheFieldsOfALooseCabeceraFollowTheirConditionsAlsoFromTheLibrary()
        {
            var register = Register(alto: 240.0);
            var rows = CabeceraLinkedProperties.Catalogue.ToDictionary(row => row.PropertyId);
            var draft = new CabeceraDraftEditor(CabeceraLinkedPropertyTests.Formed(), Catalog, HeaderTemplateLibrary.Shipped(), null);
            foreach (var (property, text, number) in new[] { (CabeceraLinkedProperties.Reinforced, "=ALTO > 200", 0.0), (CabeceraLinkedProperties.Depth, "=SI(ALTO > 200, 48, 42)", 42.0) })
            {
                var state = Formula(rows[property], text, register, number, out var value);
                Assert.Null(draft.RefusalOf(new[] { property }, state, value));
                Assert.True(draft.Change(() =>
                {
                    draft.SetSource(new[] { property }, state, value, null);
                    return CabeceraEdit.Done();
                }).Applied);
            }

            var cabecera = LooseCabecera.Read(new RackProjectStore().Serialize(RackProject.ForSelective(draft.Snapshot()))).Header;
            static (bool, double) Of(RackFrameConfiguration one) => (one.LeftPost.HasReinforcement, one.Depth);
            Assert.Equal((true, 48.0), Of(cabecera));
            var lower = CabeceraEffectiveDesign.Resolve(cabecera, Read(Register(alto: 150.0)), Catalog);
            Assert.True(lower.IsSuccess, lower.Error);
            Assert.Equal((false, 42.0), Of(lower.Design));

            // The library keeps the formulas with the names, and opens them with the variables of the drawing (ADR-0057).
            var options = LinkedPropertyOptions.ForCabecera(Read(register), out var unreadable);
            Assert.Null(unreadable);
            var capture = LinkedTemplateFormulas.Capture(draft, element => options[element]);
            Assert.Equal(new Dictionary<string, string> { ["cabecera.reinforced"] = "=ALTO > 200", ["cabecera.depth"] = "=SI(ALTO > 200, 48, 42)" }, capture.Formulas);
            var opened = CabeceraTemplateFormulas.Plan(cabecera, capture.Formulas, Read(Register(alto: 150.0)), Catalog);
            Assert.Null(opened.Notice);
            Assert.Equal((false, 42.0), Of(opened.Read.Design));
        }

        /// <summary>Smoke of the Lote 22: a loose cama is kept by a store of its own, that did not know the formulas, so the drawing could not be read again.</summary>
        [Fact]
        public void TheFieldsOfALooseCamaFollowTheirConditionsInTheDrawing()
        {
            var register = Register(alto: 90.0);
            Assert.True(CamaLinkedProperties.TryGet(CamaLinkedProperties.Length, out var row));
            var draft = new CamaDraftEditor(Catalog, CamaLinkedPropertyTests.Bed(), "C");
            var state = Formula(row, "=SI(ALTO > 100, 120, 144)", register, 96.0, out var value);
            Assert.Null(draft.Change(() => draft.SetSource(new[] { CamaLinkedProperties.Length }, state, value, null)));
            var json = new FlowBedConfigurationStore().Serialize(draft.Snapshot());
            Assert.Contains("\"Node\"", json); // the tree every design stores, not the members of its class

            var entry = ProjectVariableScanProjection.Project("1A",
                new RackEmbedDocument { Kind = RackEmbedDocument.KindCama, Id = RackA, Name = "C", Section = -1, Design = json }, 1);
            var moved = Plan(register, new[] { entry }, new ProjectVariableDraftRow(Alto, false, "ALTO", "110"));
            Assert.True(moved.IsSuccess, string.Join(" | ", moved.Errors.Select(error => error.Text)));
            var mutation = Assert.Single(moved.Plan.LinkedMutations);
            Assert.Equal((144.0, 120.0), (mutation.Before.Cama.LaneDepth, mutation.Output.Cama.LaneDepth));
        }

        /// <summary>The store of every kind keeps a formula: what a rack is read with in the drawing, and not only what its editor shows.</summary>
        [Fact]
        public void TheStoreOfEveryKindKeepsAFormula()
        {
            var formula = ValueLinksJson.Write(SelectivePropertyValueDocument.FromExpression(
                new LinkedPropertyExpressionAuthoring(LinkedPropertyAuthoringContext.For(Selective(PeralteToken), Usable(Register()))).Run("=SI(ALTO > 200, 4, 3)").Expression));
            var projects = new RackProjectStore();
            var dynamic = DynamicLinkedPropertyTests.Draft(fronts: 2, levels: 3).Design;
            var pushBack = PushBackLinkedPropertyTests.Draft().Design;
            var cantilever = CantileverLinkedPropertyTests.Draft().Design;
            var cama = CamaLinkedPropertyTests.Bed();
            var cabecera = CabeceraLinkedPropertyTests.Formed();
            foreach (var links in new[] { dynamic.ValueLinks, pushBack.ValueLinks, cantilever.ValueLinks, cama.ValueLinks, cabecera.ValueLinks }) links["una.propiedad"] = formula;

            foreach (var (kind, json) in new[]
                     {
                         (RackEmbedDocument.KindDynamic, projects.Serialize(RackProject.ForDynamic(dynamic))), (RackEmbedDocument.KindPushBack, projects.Serialize(RackProject.ForPushBack(pushBack))),
                         (RackEmbedDocument.KindCantilever, projects.Serialize(RackProject.ForCantilever(cantilever))), (RackEmbedDocument.KindCama, new FlowBedConfigurationStore().Serialize(cama)),
                         (RackEmbedDocument.KindCabecera, projects.Serialize(RackProject.ForSelective(cabecera))),
                     })
                Assert.Equal((kind, formula), (kind, LinkedRackDesign.Read(kind, json).Links["una.propiedad"]));
        }

        // ------------------------------------------------------------------ the library of the Selectivo

        [Fact]
        public void ADesignOfTheLibraryOpensItsConditionsWithTheNamesOfTheDrawing()
        {
            var register = Register(alto: 240.0);
            var plate = Selective("selective.drawBasePlate");
            var peralte = Selective(PeralteToken);
            var finals = new Dictionary<PropertyId, LinkedPropertyEditState>
            {
                [plate.PropertyId] = Formula(plate, "=Y(ALTO>200,  REFUERZO)", register, 1.0, out _), // the spaces are the ones of always when it is written back
                [peralte.PropertyId] = Formula(peralte, "=SI(ALTO > 200, 4, 3)", register, 3.0, out _),
            };
            var capture = SelectiveTemplateFormulas.Capture(finals, property => LinkedPropertyOptions.ForProperty(property, Read(register), Context));
            Assert.Equal(("=Y(ALTO > 200, REFUERZO)", "=SI(ALTO > 200, 4, 3)"), (capture.Formulas["selective.drawBasePlate"], capture.Formulas[PeralteToken]));

            SelectiveTemplatePlan Open(ProjectVariablesDocument drawing)
            {
                var template = SelectiveLibraryExport.FromEffective(SelectiveDraftEditor.CreateNew(Catalog).Design, "plantilla", "Plantilla");
                template.TemplateFormulas = capture.Formulas;
                return SelectiveTemplateFormulas.Plan(template, Guid.NewGuid().ToString(), null, Read(drawing), Context);
            }

            var here = Open(Register(alto: 250.0, refuerzo: true));
            Assert.Equal((true, 4.0), (here.Read.EffectiveDesign().DrawBasePlate, here.Read.EffectiveDesign().PostPeralte));
            Assert.Equal(2, here.Document.PropertyValues.Count);

            // Where ALTO is a Sí/No, the formulas do not hold, and the window says why.
            var other = Open(G9ContractTestSupport.Registry(LinkedYesNoTests.YesNoJson(Alto, "ALTO", true), LinkedYesNoTests.YesNoJson(Refuerzo, "REFUERZO", true)));
            Assert.Null(other.Document);
            Assert.Contains("su fórmula «=Y(ALTO > 200, REFUERZO)» mezcla en este dibujo números y condiciones", other.Notice);
        }

        // ------------------------------------------------------------------ the quantity of an item of the BOM

        private static BomItemContext Items(ProjectVariablesDocument register)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.Recompose(), draft.LastError);
            var context = RackBomItems.ContextOf(RackA, () => new SelectiveGeometryResolver().Resolve(draft.Design, Catalog), Catalog, Read(register), out var error);
            Assert.True(context != null, error);
            return context;
        }

        [Theory]
        [InlineData("=SI(ALTO > 200, Rack.Frentes, 1)", 2)] // the new rack has 2 fronts of 4 levels
        [InlineData("=SI(REFUERZO, 4, 0) + 1", 1)]
        [InlineData("=SI(Y(Rack.Niveles >= 4, Rack.Frentes = 2), 7, 1)", 7)]
        [InlineData("=SI(Rack.FrentesVacios > 0, Rack.Frentes / Rack.FrentesVacios, 0)", 0)]
        public void TheQuantityOfAnItemTakesSi(string text, int quantity)
        {
            var context = Items(Register());
            var typed = context.Type(text);
            Assert.Equal((quantity, (string)null), (typed.Quantity ?? -1, typed.Error));
            Assert.Equal(quantity, context.Count(typed.Stored).Quantity);
            Assert.Equal(text, context.Write(typed.Stored));
        }

        [Fact]
        public void TheQuantityOfAnItemIsNotACondition()
        {
            var context = Items(Register());
            Assert.Equal(new[] { "ALTO", "N", "REFUERZO" }, context.VariableNames);
            Assert.Equal("«Rack.Frentes > 1» da Sí o No, y aquí va un número: usa =SI(Rack.Frentes > 1, 1, 0).", context.Type("=Rack.Frentes>1").Error);
            Assert.Equal("«REFUERZO» da Sí o No, y aquí va un número: usa =SI(REFUERZO, 1, 0).", context.Type("=REFUERZO").Error);
            Assert.Null(context.Type("=REFUERZO").Quantity);
        }

        // ------------------------------------------------------------------ the classic window (ADR-0052)

        /// <summary>RACKVARIABLES writes lengths: it reads a drawing with conditions, makes no length of one and does not write over a Sí/No.</summary>
        [Fact]
        public void TheClassicWindowMakesNoLengthOfACondition()
        {
            var register = Register();
            var made = Written(Plan(register, New("PISO", "=ALTO > 200", VariableType.Boolean)), register);
            var workspace = ProjectVariablesWorkspace.Build(Read(made), Array.Empty<ProjectVariableScanEntry>());
            var row = Assert.Single(workspace.Variables, variable => variable.Name == "PISO");
            Assert.Equal((VariableType.Boolean, true, 1.0, "=ALTO > 200"), (row.Type, row.EvaluationSucceeded, row.EvaluatedValue, row.DefinitionText));

            Assert.False(ProjectVariableDefinitionAuthoring.TryCreate("=ALTO > 200", workspace.Variables, out _, out var error));
            Assert.Equal("«ALTO > 200» da Sí o No, y aquí va un número: usa =SI(ALTO > 200, 1, 0).", error);
            Assert.False(ProjectVariableDefinitionAuthoring.TryCreate("=PISO", workspace.Variables, out _, out _));
        }
    }
}
