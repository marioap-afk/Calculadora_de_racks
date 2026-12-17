using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 06 (ADR-0058): the variables «Sí/No» and the nine yes/no of the Selectivo that they govern. A Sí/No holds 1 or 0. Since the
    /// Lote 22 (ADR-0067) its formula is a condition, and so is the one of a yes/no: a number goes in neither (<see cref="ConditionFormulaTests"/>).
    /// </summary>
    public class LinkedYesNoTests
    {
        /// <summary>The variable Sí/No of these tests, «PLACA»; X stays the length «Peralte».</summary>
        private const string B = Y;

        private static RackCad.Application.Catalogs.RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        internal static string YesNoJson(string id, string name, bool value)
            => G9ContractTestSupport.Literal(id, name, value ? 1.0 : 0.0).Replace("\"Type\":\"Length\"", "\"Type\":\"Boolean\"");

        private static ProjectVariablesDocument Register(bool placa, double x = 5.0)
            => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", x), YesNoJson(B, "PLACA", placa));

        private static UsableProjectVariablesRegistry Usable(ProjectVariablesDocument document)
        {
            var accreditation = UsableProjectVariablesRegistry.Accredit(Read(document));
            Assert.True(accreditation.IsUsable, accreditation.Error);
            return accreditation.Registry;
        }

        private static SelectiveLinkedPropertyDescriptor Row(string token)
        {
            Assert.True(Context.Properties.TryGetDescriptor(PropertyId.Parse(token), out var row), token);
            return row;
        }

        // ------------------------------------------------------------------ the type

        [Fact]
        public void TheTypeSiNoHoldsOnlyYesOrNoAndReadsOnlyItsWords()
        {
            Assert.True(VariableTypes.IsSupported(VariableType.Boolean));
            Assert.True(VariableTypes.TryParseToken("Boolean", out var type));
            Assert.Equal(VariableType.Boolean, type);

            Assert.True(VariableTypes.Admits(VariableType.Boolean, 1.0));
            Assert.True(VariableTypes.Admits(VariableType.Boolean, 0.0));
            Assert.False(VariableTypes.Admits(VariableType.Boolean, 2.0));
            Assert.False(VariableTypes.Admits(VariableType.Boolean, 0.5));
            Assert.True(VariableTypes.Admits(VariableType.Length, 0.0)); // I-74 Lote 18 (decision 10 of the Owner)
            Assert.False(VariableTypes.Admits(VariableType.Length, -0.5));
            Assert.True(VariableTypes.Admits(VariableType.Length, 3.5));

            foreach (var yes in new[] { "Sí", "si", "SÍ", " verdadero " })
            {
                Assert.True(VariableTypes.TryParseYesNo(yes, out var value), yes);
                Assert.Equal(VariableTypes.Yes, value);
            }

            foreach (var no in new[] { "No", "no", "FALSO" })
            {
                Assert.True(VariableTypes.TryParseYesNo(no, out var value), no);
                Assert.Equal(VariableTypes.No, value);
            }

            // A number is not a yes/no where a person writes one: the page sends 1 or 0 from its own choice, never typed.
            foreach (var other in new[] { "1", "0", "2", "", "s", "=PLACA", null })
            {
                Assert.False(VariableTypes.TryParseYesNo(other, out _), other ?? "<null>");
            }

            Assert.Equal("Sí", VariableTypes.YesNoText(1.0));
            Assert.Equal("No", VariableTypes.YesNoText(0.0));
            Assert.Null(VariableTypes.YesNoText(3.0));
            Assert.Equal("Sí/No", VariableTypes.Name(VariableType.Boolean));
        }

        [Fact]
        public void ARegisterWithASiNoVariableIsReadWithItsTypeAndItsValue()
        {
            var usable = Usable(Register(placa: true));
            Assert.True(usable.TryGetTarget(VariableId.Parse(B), out var target));
            Assert.Equal(VariableType.Boolean, target.VariableType);

            var evaluation = RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(usable));
            Assert.Equal(1.0, evaluation.Result(SymbolId.ProjectVariable(B)).Value);
        }

        [Fact]
        public void TheDomainOfAYesNoSaysSiOrNo()
        {
            Assert.True(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.YesNo, 1.0));
            Assert.True(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.YesNo, 0.0));
            Assert.False(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.YesNo, 2.0));
            Assert.Equal("debe ser Sí o No.", LinkedPropertyDomains.Requirement(LinkedPropertyDomain.YesNo));
            Assert.Equal("Sí", LinkedPropertyDomains.Text(LinkedPropertyDomain.YesNo, 1.0));
            Assert.Equal("No", LinkedPropertyDomains.Text(LinkedPropertyDomain.YesNo, 0.0));
            Assert.Equal("3.5 in", LinkedPropertyDomains.Text(LinkedPropertyDomain.Positive, 3.5));
        }

        // ------------------------------------------------------------------ the page «Variables»

        private static ProjectVariablesBatchResult Batch(ProjectVariablesDocument register, params ProjectVariableDraftRow[] rows)
            => ProjectVariablesBatch.Plan(Read(register), Array.Empty<ProjectVariableScanEntry>(), new ProjectVariablesBatchRequest(rows, Array.Empty<string>()), Context);

        private static string ErrorOf(ProjectVariablesBatchResult result, string key)
            => Assert.Single(result.Errors, error => error.Key == key).Text;

        [Theory]
        [InlineData("Sí", 1.0)]
        [InlineData("No", 0.0)]
        [InlineData("1", 1.0)]
        [InlineData("0", 0.0)]
        public void ANewSiNoVariableIsCreatedWithItsTypeAndYesOrNo(string text, double value)
        {
            var register = Register(placa: true);
            var result = Batch(register, new ProjectVariableDraftRow("nueva", true, "PISO", text, Type: VariableType.Boolean));

            Assert.True(result.IsSuccess, string.Join(" | ", result.Errors.Select(error => error.Text)));
            Assert.Equal(value, result.FinalValues["nueva"]);
            var written = result.Plan.RegistryMutation.ApplyTo(register);
            Assert.Equal(VariableType.Boolean.ToString(), Assert.Single(written.Variables, variable => variable.Name == "PISO").Type);
        }

        [Theory]
        [InlineData("=Peralte", "«Peralte» da un número, y aquí va una condición: escribe una comparación, por ejemplo =ALTO > 200.")]
        [InlineData("=1", "«1» da un número, y aquí va una condición: escribe una comparación, por ejemplo =ALTO > 200.")]
        [InlineData("2", "Escribe Sí o No, o «=» y una condición, por ejemplo =ALTO > 200.")]
        [InlineData("", "Escribe Sí o No, o «=» y una condición, por ejemplo =ALTO > 200.")]
        [InlineData("=", "Después de «=» va la condición, por ejemplo =ALTO > 200.")]
        public void ASiNoVariableTakesNoNumber(string text, string says)
        {
            var result = Batch(Register(placa: true), new ProjectVariableDraftRow("nueva", true, "PISO", text, Type: VariableType.Boolean));
            Assert.Equal(says, ErrorOf(result, "nueva"));

            // The same for one of the drawing, whatever type the page sends with it: it keeps the one it has.
            var changed = Batch(Register(placa: true), new ProjectVariableDraftRow(B, false, "PLACA", text));
            Assert.Equal(says, ErrorOf(changed, B));
        }

        [Fact]
        public void ASiNoVariableOfTheDrawingChangesToTheOtherAndKeepsItsType()
        {
            var register = Register(placa: true);
            var result = Batch(register, new ProjectVariableDraftRow(B, false, "PLACA", "0", Type: VariableType.Length));

            Assert.True(result.IsSuccess, string.Join(" | ", result.Errors.Select(error => error.Text)));
            Assert.Equal(0.0, result.FinalValues[B]);
            var written = Assert.Single(result.Plan.RegistryMutation.ApplyTo(register).Variables, variable => variable.VariableId == B);
            Assert.Equal(VariableType.Boolean.ToString(), written.Type);
            Assert.Equal(0.0, written.Definition.Value);
        }

        [Theory]
        [InlineData("=PLACA", "«PLACA» da Sí o No, y aquí va un número: usa =SI(PLACA, 1, 0).")]
        [InlineData("=PLACA*12", "«PLACA» da Sí o No, y ahí va un número: usa SI(PLACA, 1, 0).")]
        [InlineData("=Peralte+PLACA", "«PLACA» da Sí o No, y ahí va un número: usa SI(PLACA, 1, 0).")]
        public void ASiNoIsNeverANumberOfTheFormulaOfALength(string formula, string says)
        {
            var result = Batch(Register(placa: true), new ProjectVariableDraftRow("nueva", true, "ALTO", formula));
            Assert.Equal(says, ErrorOf(result, "nueva"));
        }

        [Fact]
        public void TheSingleOperationsOfTheRegisterKeepTheSameRules()
        {
            var register = Register(placa: true);
            var noEntries = Array.Empty<ProjectVariableScanEntry>();

            Assert.True(ProjectVariableMutationPreflight.Create(register, "PISO", VariableType.Boolean, VariableDefinition.Literal(0.0)).IsSuccess);
            Assert.Equal("Una variable Sí/No solo vale Sí o No, o una condición.",
                ProjectVariableMutationPreflight.Create(register, "PISO", VariableType.Boolean, VariableDefinition.Literal(2.0)).Error);
            Assert.True(ProjectVariableMutationPreflight.Create(register, "PISO", VariableType.Boolean,
                G9ContractTestSupport.ExpressionDefinition(BoundExpression.Reference(SymbolId.ProjectVariable(B)))).IsSuccess);

            // A new length does not add a Sí/No either: the classic window creates lengths with a formula (review of the lote, finding 1).
            Assert.Equal("«Peralte + PLACA» da Sí o No, y aquí va un número: usa =SI(Peralte + PLACA, 1, 0).",
                ProjectVariableMutationPreflight.Create(register, "ALTO2", VariableType.Length, G9ContractTestSupport.ExpressionDefinition(BoundExpression.Binary(
                    BoundBinaryOperator.Add, BoundExpression.Reference(SymbolId.ProjectVariable(X)), BoundExpression.Reference(SymbolId.ProjectVariable(B))))).Error);
            Assert.True(ProjectVariableMutationPreflight.Create(register, "ALTO2", VariableType.Length,
                G9ContractTestSupport.ExpressionDefinition(BoundExpression.Reference(SymbolId.ProjectVariable(X)))).IsSuccess);

            Assert.True(ProjectVariableMutationPreflight.ChangeDefinition(register, VariableId.Parse(B), VariableDefinition.Literal(0.0), noEntries).IsSuccess);
            Assert.Equal("Una variable Sí/No solo vale Sí o No, o una condición.",
                ProjectVariableMutationPreflight.ChangeDefinition(register, VariableId.Parse(B), VariableDefinition.Literal(3.0), noEntries).Error);
            Assert.Equal("«Peralte» da un número, y aquí va una condición: escribe una comparación, por ejemplo =ALTO > 200.",
                ProjectVariableMutationPreflight.ChangeDefinition(
                    register, VariableId.Parse(B), G9ContractTestSupport.ExpressionDefinition(BoundExpression.Reference(SymbolId.ProjectVariable(X))), noEntries).Error);
            Assert.Equal("«PLACA» da Sí o No, y aquí va un número: usa =SI(PLACA, 1, 0).",
                ProjectVariableMutationPreflight.ChangeDefinition(
                    register, VariableId.Parse(X), G9ContractTestSupport.ExpressionDefinition(BoundExpression.Reference(SymbolId.ProjectVariable(B))), noEntries).Error);
        }

        // ------------------------------------------------------------------ a yes/no takes the name of a variable Sí/No or a condition, never a number

        [Fact]
        public void AYesNoIsGovernedByTheNameOfAVariableSiNoOrByACondition()
        {
            var row = Row(SelectiveYesNoProperties.DrawBasePlate.Value);
            var context = LinkedPropertyAuthoringContext.For(row, Usable(Register(placa: false)));
            var authoring = new LinkedPropertyExpressionAuthoring(context);

            var linked = authoring.Run("=PLACA");
            Assert.True(linked.Succeeded);
            Assert.Equal(0.0, linked.Value);

            var condition = authoring.Run("=Peralte > 4");
            Assert.True(condition.Succeeded);
            Assert.Equal(1.0, condition.Value);
            Assert.Equal("Peralte > 4", authoring.Format(condition.Expression));

            foreach (var (other, code) in new[]
                     {
                         ("=PLACA+0", LinkedPropertyEditDiagnosticCode.Condition), ("=PLACA*1", LinkedPropertyEditDiagnosticCode.Condition),
                         ("=1", LinkedPropertyEditDiagnosticCode.OtherResultKind), ("=0", LinkedPropertyEditDiagnosticCode.OtherResultKind),
                         ("=Peralte", LinkedPropertyEditDiagnosticCode.OtherResultKind),
                     })
            {
                var refused = authoring.Run(other);
                Assert.False(refused.Succeeded, other);
                Assert.Equal(code, Assert.Single(refused.Diagnostics).Code);
                Assert.False(string.IsNullOrWhiteSpace(refused.Diagnostics[0].Words), other);
            }

            // A length is not offered to a yes/no, nor a Sí/No to a length.
            Assert.Equal(new[] { B }, context.DirectSelectionOptions().Select(option => option.VariableId.Value));
            var length = LinkedPropertyAuthoringContext.For(Row(ProjectPropertyIds.SelectivePostPeralteToken), Usable(Register(placa: false)));
            Assert.False(new LinkedPropertyExpressionAuthoring(length).Run("=PLACA").Succeeded);
            Assert.Equal(new[] { X }, length.DirectSelectionOptions().Select(option => option.VariableId.Value));
        }

        [Fact]
        public void TheFieldOfAYesNoTakesSiNoOrTheNameAndShowsSiOrNo()
        {
            var row = Row(SelectiveYesNoProperties.DrawBasePlate.Value);
            var context = LinkedPropertyAuthoringContext.For(row, Usable(Register(placa: false)));
            var session = new LinkedPropertyEditSession(LinkedPropertyEditState.Literal(1.0), context.DirectSelectionOptions(), context);
            Assert.Equal("Sí", session.Text);

            session.Type("no");
            Assert.True(session.TryCommitByEnter(out var error), error);
            Assert.Equal(0.0, session.Committed.CommittedLiteral);
            Assert.Equal("No", session.Text);

            foreach (var number in new[] { "1", "0", "" })
            {
                session.Type(number);
                Assert.False(session.TryCommitByEnter(out error), number);
                Assert.Equal(LinkedPropertyEditSession.YesNoLiteralMessage, error);
                session.Cancel();
            }

            session.Type("=PLACA");
            Assert.True(session.TryCommitByEnter(out error), error);
            Assert.True(session.Committed.IsReference);
            Assert.True(session.TryGetEffectiveValue(out var value));
            Assert.Equal(0.0, value);

            session.Type("=PLACA+0");
            Assert.False(session.TryCommitByEnter(out _));
        }

        [Fact]
        public void TheListOfVariablesShowsASiNoWithItsWord()
        {
            var options = LinkedPropertyAuthoringContext.For(Row(SelectiveYesNoProperties.DrawPallets.Value), Usable(Register(placa: true))).DirectSelectionOptions();
            Assert.StartsWith("PLACA = Sí  [", Assert.Single(options).DisplayText);
        }

        // ------------------------------------------------------------------ the nine yes/no in a rack

        public static TheoryData<string, string, double> EveryYesNo => new()
        {
            // The yes/no, the case whose rack has its element (a family piece, a second fondo), and the value of that case.
            { "selective.drawBasePlate", ProjectPropertyIds.SelectiveVerticalClearanceToken, 5.0 },
            { "selective.numberFronts", ProjectPropertyIds.SelectiveVerticalClearanceToken, 5.0 },
            { "selective.numberLevels", ProjectPropertyIds.SelectiveVerticalClearanceToken, 5.0 },
            { "selective.drawRackName", ProjectPropertyIds.SelectiveVerticalClearanceToken, 5.0 },
            { "selective.drawPallets", ProjectPropertyIds.SelectiveVerticalClearanceToken, 5.0 },
            { "selective.safety.topeFrontal", "selective.safety.topeSaque", 6.0 },
            { "selective.safety.parrillaFrontal", "selective.safety.parrillaAncho", 20.0 },
            { "selective.safety.parrillaLateral", "selective.safety.parrillaAncho", 20.0 },
            { "selective.front.floorBeam@2.1", "selective.front.floorBeamRise@2.1", 8.0 },
            // I-74 Lote 09 (ADR-0062): the three views of «Mostrar cotas en», and the tope and the parrilla of a box of the grid (F2 · larguero 2).
            { "selective.dimensionsFrontal", ProjectPropertyIds.SelectiveVerticalClearanceToken, 5.0 },
            { "selective.dimensionsLateral", ProjectPropertyIds.SelectiveVerticalClearanceToken, 5.0 },
            { "selective.dimensionsPlanta", ProjectPropertyIds.SelectiveVerticalClearanceToken, 5.0 },
            { "selective.safetyCell.tope@2.2", "selective.safety.topeSaque", 6.0 },
            { "selective.safetyCell.parrilla@2.2", "selective.safety.parrillaAncho", 20.0 },
        };

        [Fact]
        public void TheseAreEveryYesNoOfTheCatalogue()
        {
            // «Con largueros» of a tramo (I-74 Lote 10) needs a split front, which no sample rack of the battery has: LinkedSegmentTests opens
            // it and links it in the draft. The desviador of a post and level (Lote 18) is in LinkedSafetyFieldTests, with the racks that have one.
            var tokens = EveryYesNo.Select(row => (string)row[0]).Select(token => token.Split('@')[0]).OrderBy(token => token, StringComparer.Ordinal);
            Assert.Equal(LinkedPropertyContractCases.YesNoTokens.Concat(LinkedPropertyContractCases.YesNoElementRows)
                .Where(token => token is not ("selective.segment.loaded" or "selective.safetyPostLevel.desviador")).OrderBy(token => token, StringComparer.Ordinal), tokens);
        }

        [Theory]
        [MemberData(nameof(EveryYesNo))]
        public void EachYesNoOpensWithTheValueOfItsVariable(string token, string caseToken, double caseValue)
        {
            var design = LinkedPropertyContractCases.Of(caseToken).Design(caseValue);
            var row = Row(token);
            var before = SelectiveLinkedValues.Value(row, design, Context);
            Assert.True(before.HasValue, token + " no está en el rack");

            // The variable says the other one, so the test cannot pass reading the number of the rack.
            var governs = !SelectiveYesNoProperties.Is(before.Value);
            var open = SelectiveEditorOpen.Resolve(Rack(design, RackA, (token, B)), Read(Register(governs)), Context);

            Assert.True(open.IsOpen, open.Error);
            Assert.Equal(SelectiveYesNoProperties.Of(governs), SelectiveLinkedValues.Value(row, open.Design, Context));
            Assert.True(open.LinkedPropertyStates[PropertyId.Parse(token)].IsReference);
        }

        [Theory]
        [MemberData(nameof(EveryYesNo))]
        public void EachYesNoLinkedInTheDraftIsWrittenAndUnlinkedKeepsItsValue(string token, string caseToken, double caseValue)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            var design = LinkedPropertyContractCases.Of(caseToken).Design(caseValue);
            Assert.True(draft.LoadFrom(design, new Dictionary<PropertyId, LinkedPropertyEditState>(), "Selectivo A"), draft.LastError);
            Assert.True(draft.Recompose(), draft.LastError);
            var property = PropertyId.Parse(token);
            var row = Row(token);
            var before = SelectiveLinkedValues.Value(row, draft.Design, Context)!.Value;
            var other = 1.0 - before;

            var link = LinkedPropertyEditState.Reference(before, VariableId.Parse(B));
            Assert.Null(draft.SetLinkedSource(property, link, other).Error);
            Assert.Equal(other, SelectiveLinkedValues.Value(row, draft.Design, Context));
            Assert.True(draft.LinkedPropertyFinalStates[property].IsReference);

            // «Desvincular»: the yes/no stays with what the variable gave it, as a measure does.
            Assert.Null(draft.SetLinkedSource(property, LinkedPropertyEditState.Literal(other), other).Error);
            Assert.False(draft.LinkedPropertyFinalStates[property].IsReference);
            Assert.Equal(other, SelectiveLinkedValues.Value(row, draft.Design, Context));
        }

        [Fact]
        public void TheYesNoOfTheRackGovernWhatTheDraftDraws()
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.DrawBasePlate);
            var link = LinkedPropertyEditState.Reference(1.0, VariableId.Parse(B));
            Assert.Null(draft.SetLinkedSource(SelectiveYesNoProperties.DrawBasePlate, link, 0.0).Error);
            Assert.False(draft.DrawBasePlate);
            Assert.False(draft.Design.DrawBasePlate);
        }

        [Fact]
        public void TheBoxOfTheFloorBeamDoesNotWriteAFrontItsVariableGoverns()
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.Recompose(), draft.LastError);
            var f1 = SelectivePlace.Front(0, 0).Of(SelectiveElementMeasures.FloorBeam);
            bool F1() => draft.ReadFronts(new[] { 0 }, front => front.FloorBeam).Value; // what the box shows; the design follows on Recompose
            var before = F1();
            Assert.True(draft.IsYesNo(f1));
            Assert.False(draft.IsYesNo(ProjectPropertyIds.SelectivePostPeralte));

            Assert.Null(draft.SetLinkedSource(f1, LinkedPropertyEditState.Reference(SelectiveYesNoProperties.Of(before), VariableId.Parse(B)),
                SelectiveYesNoProperties.Of(before)).Error);
            var refused = draft.SetFloorBeam(new[] { 0, 1 }, !before);
            Assert.Equal(SelectiveDraftEditor.FloorBeamLinkedText(1), refused.Error);
            Assert.Equal(before, F1());
            Assert.Equal(before, draft.ReadFronts(new[] { 1 }, front => front.FloorBeam).Value); // nothing was applied, not even to F2

            // Unlinked, the box writes it again.
            Assert.Null(draft.SetLinkedSource(f1, LinkedPropertyEditState.Literal(SelectiveYesNoProperties.Of(before)), SelectiveYesNoProperties.Of(before)).Error);
            Assert.Null(draft.SetFloorBeam(new[] { 0 }, !before).Error);
            Assert.Equal(!before, F1());
        }

        [Fact]
        public void TheFloorBeamOfOneFondoIsGovernedOnlyInThatFondo()
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Null(draft.SetFondoCount(2).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(new[] { 0, 1 }, draft.ScopeFondos);

            // F1 of the second fondo only.
            var second = SelectivePlace.Front(1, 0).Of(SelectiveElementMeasures.FloorBeam);
            Assert.Null(draft.SetLinkedSource(second, LinkedPropertyEditState.Reference(0.0, VariableId.Parse(B)), 0.0).Error);

            // With both fondos in the scope, the box refuses F1; F2 is free.
            Assert.Equal(SelectiveDraftEditor.FloorBeamLinkedText(1), draft.SetFloorBeam(new[] { 0 }, true).Error);
            Assert.Null(draft.SetFloorBeam(new[] { 1 }, true).Error);

            // With the first fondo alone, F1 is not governed there.
            draft.SetFondoScope(0);
            Assert.Null(draft.SetFloorBeam(new[] { 0 }, true).Error);
            Assert.True(draft.ReadFronts(new[] { 0 }, front => front.FloorBeam).Value);
            draft.SetFondoScope(1);
            Assert.False(draft.ReadFronts(new[] { 0 }, front => front.FloorBeam).Value);
        }

        [Fact]
        public void TheLabelsSayAYesNoInWords()
        {
            Assert.True(SelectiveLinkedPropertyLabels.IsYesNo(SelectiveYesNoProperties.DrawPallets));
            Assert.False(SelectiveLinkedPropertyLabels.IsYesNo(ProjectPropertyIds.SelectivePostPeralte));
            Assert.Equal("Sí", SelectiveLinkedPropertyLabels.ValueText(SelectiveYesNoProperties.DrawPallets, 1.0));
            Assert.Equal("No", SelectiveLinkedPropertyLabels.ValueText(SelectiveYesNoProperties.ParrillaLateral, 0.0));
            Assert.Equal("3.5 in", SelectiveLinkedPropertyLabels.ValueText(ProjectPropertyIds.SelectivePostPeralte, 3.5));
        }

        [Fact]
        public void AFormulaStoredOnAYesNoThatGivesANumberDoesNotOpen()
        {
            var design = LinkedPropertyContractCases.Of(ProjectPropertyIds.SelectiveVerticalClearanceToken).Design(5.0);
            var authored = Rack(design, RackA, ("selective.drawBasePlate", B));
            authored.PropertyValues["selective.drawBasePlate"] = SelectivePropertyValueDocument.FromExpression(BoundExpression.Binary(
                BoundBinaryOperator.Add, BoundExpression.Reference(SymbolId.ProjectVariable(B)), BoundExpression.Number(0.0)));

            var open = SelectiveEditorOpen.Resolve(authored, Read(Register(placa: true)), Context);
            Assert.False(open.IsOpen);
            Assert.Contains("ResultKindMismatch", open.Error); // in the words of the window: ConditionFormulaTests.AStoredFormulaOfTheOtherKindIsNotDrawn
        }

        [Fact]
        public void AYesNoLinkedToALengthDoesNotOpenAsHealthy()
        {
            Assert.True(LinkedPropertyDescriptorSet.TryCreate(new[] { Row("selective.drawBasePlate") }, out var rows, out var error), error);
            var inspection = LinkedPropertyInspection.InspectBinding(
                "selective.drawBasePlate", SelectivePropertyValueDocument.ToProjectVariable(X), rows, Usable(Register(placa: true)));
            Assert.Equal(BindingInspectionOutcome.FatalIncompatibleTarget, inspection.Outcome);
        }

        // ------------------------------------------------------------------ templates (ADR-0057)

        private static SelectiveTemplatePlan Template(ProjectVariablesDocument register, string formula)
        {
            var design = SelectiveDraftEditor.CreateNew(Catalog).Design;
            Assert.True(design.DrawBasePlate);
            var template = SelectiveLibraryExport.FromEffective(design, "plantilla", "Plantilla");
            template.TemplateFormulas = new Dictionary<string, string>(StringComparer.Ordinal) { ["selective.drawBasePlate"] = formula };
            return SelectiveTemplateFormulas.Plan(template, Guid.NewGuid().ToString(), null, Read(register), Context);
        }

        [Fact]
        public void ATemplateBringsTheLinkOfAYesNoAndSaysItInWords()
        {
            var plan = Template(Register(placa: false), "=PLACA");
            Assert.Equal(B, plan.Document.PropertyValues["selective.drawBasePlate"].VariableId);
            Assert.Contains("«Dibujar placa base» pasó de Sí a No.", plan.Notice);
        }

        [Fact]
        public void ATemplateWithAFormulaOnAYesNoKeepsItsWordAndSaysWhy()
        {
            var plan = Template(Register(placa: false), "=PLACA+0");
            Assert.Contains("queda con Sí: su fórmula «=PLACA+0» mezcla en este dibujo números y condiciones, o no está bien escrita.", plan.Notice);

            var number = Template(Register(placa: false), "=Peralte");
            Assert.Contains("queda con Sí: su fórmula «=Peralte» da un número en este dibujo, y ahí va una condición.", number.Notice);
        }
    }
}
