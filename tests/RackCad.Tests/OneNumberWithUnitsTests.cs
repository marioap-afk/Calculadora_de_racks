using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Units;
using RackCad.Application.VentanaRackCad;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 26 (ADR-0080): una sola clase de variable de número. Una medida la toma en pulgadas y una cantidad o una escala sin unidad;
    /// otra unidad se escribe entre corchetes, [mm], [cm], [m], [in] o [ft], también sin «=».
    /// </summary>
    public class OneNumberWithUnitsTests
    {
        /// <summary>Una variable de número de antes del Lote 26, «N»; X es la longitud «Peralte».</summary>
        private const string N = Y;

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        private static ProjectVariablesDocument Register(double n = 3.0, double x = 5.0)
            => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", x), LinkedNumberTests.NumberJson(N, "N", n));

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

        private static ProjectVariablesBatchResult Batch(ProjectVariablesDocument register, params ProjectVariableDraftRow[] rows)
            => ProjectVariablesBatch.Plan(Read(register), Array.Empty<ProjectVariableScanEntry>(), new ProjectVariablesBatchRequest(rows, Array.Empty<string>()), Context);

        private static string Errors(ProjectVariablesBatchResult result) => string.Join(" | ", result.Errors.Select(error => error.Text));

        private static LinkedPropertyEditSession Field(string token, ProjectVariablesDocument register, double value = 4.0)
        {
            var context = LinkedPropertyAuthoringContext.For(Row(token), Usable(register));
            return new LinkedPropertyEditSession(LinkedPropertyEditState.Literal(value), context.DirectSelectionOptions(), context);
        }

        private static double Evaluated(string formula)
        {
            var parsed = ExpressionParser.Parse(formula);
            Assert.True(parsed.Succeeded, formula);
            var context = ProjectVariablesExpressionAdapter.From(Array.Empty<ProjectVariable>());
            var bound = ExpressionBinder.Bind(parsed.Syntax, context, SymbolScope.Project);
            Assert.True(bound.Succeeded, formula);
            var evaluated = ExpressionEvaluator.Evaluate(bound.Expression, context, new Dictionary<SymbolId, double>());
            Assert.True(evaluated.Succeeded, formula);
            return evaluated.Value;
        }

        // ------------------------------------------------------------------ una sola clase

        [Fact]
        public void ALengthAndANumberAreOneKindForWhoeverUsesRackCad()
        {
            Assert.Equal("Número", VariableTypes.Name(VariableType.Length));
            Assert.Equal("Número", VariableTypes.Name(VariableType.Number));
            Assert.Equal("Sí/No", VariableTypes.Name(VariableType.Boolean));

            Assert.True(VariableTypes.Takes(VariableType.Length, VariableType.Number));
            Assert.True(VariableTypes.Takes(VariableType.Number, VariableType.Length));
            Assert.True(VariableTypes.Takes(VariableType.Length, VariableType.Length));
            Assert.True(VariableTypes.Takes(VariableType.ChoiceBeam, VariableType.ChoiceBeam));
            Assert.False(VariableTypes.Takes(VariableType.Number, VariableType.Boolean));
            Assert.False(VariableTypes.Takes(VariableType.Boolean, VariableType.Length));
            Assert.False(VariableTypes.Takes(VariableType.Number, VariableType.ChoiceBeam));
            Assert.False(VariableTypes.Takes(VariableType.ChoiceBeam, VariableType.ChoicePost));
            Assert.False(VariableTypes.Takes(VariableType.Text, VariableType.Length));

            // The same bound for both: 0 is a number (a number of before was greater than zero, ADR-0060 §1).
            foreach (var type in new[] { VariableType.Length, VariableType.Number })
            {
                Assert.True(VariableTypes.Admits(type, 0.0), type.ToString());
                Assert.True(VariableTypes.Admits(type, 2.5), type.ToString());
                Assert.False(VariableTypes.Admits(type, -1.0), type.ToString());
            }
        }

        [Fact]
        public void AScaleIsGovernedByTheNameOfALengthAndAMeasureByTheNameOfANumber()
        {
            var scale = LinkedPropertyAuthoringContext.For(Row(SelectiveNumberProperties.TextScale.Value), Usable(Register(n: 2.0)));
            var scaleLinked = new LinkedPropertyExpressionAuthoring(scale).Run("=Peralte");
            Assert.True(scaleLinked.Succeeded);
            Assert.Equal(5.0, scaleLinked.Value);
            Assert.Equal(new[] { X, N }.OrderBy(id => id, StringComparer.Ordinal), scale.DirectSelectionOptions().Select(option => option.VariableId.Value).OrderBy(id => id, StringComparer.Ordinal));

            var peralte = LinkedPropertyAuthoringContext.For(Row(ProjectPropertyIds.SelectivePostPeralteToken), Usable(Register(n: 2.0)));
            var peralteLinked = new LinkedPropertyExpressionAuthoring(peralte).Run("=N");
            Assert.True(peralteLinked.Succeeded);
            Assert.Equal(2.0, peralteLinked.Value);
            Assert.Equal(2, peralte.DirectSelectionOptions().Count);
        }

        [Fact]
        public void ACountFollowsAVariableOfLengthAndItsDomainJudgesIt()
        {
            var design = SelectiveDraftEditor.CreateNew(Catalog).Design;
            const string token = "selective.cell.palletCount@1.2.3";

            var whole = new SelectiveEffectiveDesignResolver().Resolve(Rack(design, RackA, (token, X)), Register(x: 2.0), Context);
            Assert.True(whole.IsSuccess, whole.Error);
            Assert.Equal(2, whole.Design.Bays[1].Levels[2].PalletCount);

            var half = new SelectiveEffectiveDesignResolver().Resolve(Rack(design, RackA, (token, X)), Register(x: 2.5), Context);
            Assert.False(half.IsSuccess);
            Assert.EndsWith(LinkedPropertyDomains.Requirement(LinkedPropertyDomain.WholeAtLeast1), half.Error);

            // And the variable of a count of before is not refused when it changes to a length a count does not take: its domain says why.
            var preflight = ProjectVariableMutationPreflight.ChangeDefinition(Register(x: 2.0), VariableId.Parse(X), VariableDefinition.Literal(2.5),
                new[] { View(Rack(design, RackA, (token, X))) });
            Assert.False(preflight.IsSuccess);
        }

        [Fact]
        public void ANumberOfBeforeMayBeZeroNow()
        {
            var register = Register(n: 3.0);
            Assert.True(ProjectVariableMutationPreflight.ChangeDefinition(register, VariableId.Parse(N), VariableDefinition.Literal(0.0),
                Array.Empty<ProjectVariableScanEntry>()).IsSuccess);
            var created = Batch(register, new ProjectVariableDraftRow("nueva", true, "CERO", "0", Type: VariableType.Number));
            Assert.True(created.IsSuccess, Errors(created));
        }

        // ------------------------------------------------------------------ las unidades

        [Fact]
        public void TheUnitsAreTheFiveBetweenBracketsInLowerCase()
        {
            var units = LengthUnits.Authority;
            Assert.Equal(new[] { "mm", "in", "ft", "cm", "m" }, units.Units.Select(units.Token));
            Assert.True(units.TryParseToken("cm", out var cm));
            Assert.Equal(LengthUnit.Centimeter, cm);
            Assert.True(units.TryParseToken("m", out var m));
            Assert.Equal(LengthUnit.Meter, m);
            Assert.False(units.TryParseToken("M", out _));
            Assert.False(units.TryParseToken("CM", out _));

            Assert.Equal(2500.0 / 25.4, units.ToInches(2.5, LengthUnit.Meter), 9);
            Assert.Equal(11.811023622, units.ToInches(30.0, LengthUnit.Centimeter), 9);
            Assert.Equal(2500.0 / 25.4, Evaluated("2.5[m]"), 9);
            Assert.Equal(54.0 + 30.0 / 2.54, Evaluated("54 + 30[cm]"), 9);
            Assert.Equal(1.0, Evaluated("2.54[cm]"), 9);
            Assert.Equal(24.0, Evaluated("2[ft]"), 9);

            var wrong = ExpressionParser.Parse("3[M]");
            Assert.False(wrong.Succeeded);
            Assert.Equal("Unidad no admitida: usa [mm], [cm], [m], [in] o [ft].",
                ProjectVariableDiagnosticText.Describe(wrong.Diagnostics.Select(d => d.Code), "3[M]", wrong.Diagnostics.Select(d => d.Span)));
        }

        [Fact]
        public void AFormulaKeepsItsMetresWhenItIsWrittenAndReadAgain()
        {
            var metres = BoundExpression.Binary(BoundBinaryOperator.Add,
                BoundExpression.Reference(SymbolId.ProjectVariable(X)), BoundExpression.Number(2.5, LengthUnit.Meter));
            var stored = PersistedBoundExpressionJson.WriteBomItem(metres);
            Assert.Contains("\"Unit\":\"m\"", stored.GetRawText().Replace(" ", string.Empty));
            Assert.Equal(metres, PersistedBoundExpressionJson.ReadBomItem(stored));
            Assert.Equal("30[cm]", ExpressionFormatter.Format(BoundExpression.Number(30.0, LengthUnit.Centimeter), SymbolTable.Empty));
        }

        // ------------------------------------------------------------------ una variable con su unidad, sin «=»

        [Fact]
        public void AVariableIsDefinedWithItsUnitAndKeepsItAsItWasWritten()
        {
            var register = Register();
            var created = Batch(register, new ProjectVariableDraftRow("nueva", true, "ANCHO", "2.5[m]"));
            Assert.True(created.IsSuccess, Errors(created));
            Assert.Equal(2500.0 / 25.4, (double)created.FinalValues["nueva"], 9);

            var after = created.Plan.RegistryMutation.ApplyTo(register);
            var ancho = Assert.Single(Usable(after).Targets(), target => target.Name == "ANCHO");
            Assert.Equal(VariableType.Length, ancho.VariableType);
            Assert.Equal(VariableDefinitionKind.Expression, ancho.Definition.Kind);
            Assert.Equal("2.5[m]", ProjectVariableFormulaText.FromDefinition(ancho.Definition, Array.Empty<(string, string)>()));

            // «=2.5[m]» is the same definition, and a formula mixes units: «=ANCHO + 30[cm]».
            var same = Batch(register, new ProjectVariableDraftRow("nueva", true, "ANCHO", "=2.5[m]"));
            Assert.True(same.IsSuccess, Errors(same));
            Assert.Equal(2500.0 / 25.4, (double)same.FinalValues["nueva"], 9);
            var mixed = Batch(register, new ProjectVariableDraftRow("nueva", true, "ALTO", "=Peralte + 30[cm]"));
            Assert.True(mixed.IsSuccess, Errors(mixed));
            Assert.Equal(5.0 + 30.0 / 2.54, (double)mixed.FinalValues["nueva"], 9);
        }

        [Fact]
        public void AValueWithAUnitWrittenWrongSaysWhy()
        {
            var register = Register();
            Assert.Equal("Unidad no admitida: usa [mm], [cm], [m], [in] o [ft].",
                Assert.Single(Batch(register, new ProjectVariableDraftRow("nueva", true, "ANCHO", "2.5[M]")).Errors).Text);
            Assert.StartsWith("Escribe un número y su unidad entre corchetes, pegada al número: 2.5[m].",
                Assert.Single(Batch(register, new ProjectVariableDraftRow("nueva", true, "ANCHO", "2[m] + 1")).Errors).Text);
            Assert.Equal("Tiene que ser mayor o igual que cero.",
                Assert.Single(Batch(register, new ProjectVariableDraftRow("nueva", true, "ANCHO", "-2[m]")).Errors).Text);
        }

        // ------------------------------------------------------------------ en los campos de un rack

        [Fact]
        public void AMeasureTakesANumberWithItsUnitInInches()
        {
            var field = Field(ProjectPropertyIds.SelectivePostPeralteToken, Register());
            field.Type("3[m]");
            Assert.True(field.TryCommitByEnter(out var error), error);
            Assert.False(field.Committed.IsExpression);
            Assert.False(field.Committed.IsReference);
            Assert.Equal(3000.0 / 25.4, field.Committed.CommittedLiteral, 9);

            // With «=» it is a formula, and it keeps its unit, as before.
            field.Type("=3[m]");
            Assert.True(field.TryCommitByEnter(out error), error);
            Assert.True(field.Committed.IsExpression);
            Assert.Equal("=3[m]", field.DisplayOf(field.Committed));

            field.Type("3[M]");
            Assert.False(field.TryCommitByEnter(out error));
            Assert.Equal("Unidad no admitida: usa [mm], [cm], [m], [in] o [ft].", error);
        }

        [Fact]
        public void ACountOrAScaleHasNoUnit()
        {
            var scale = Field(SelectiveNumberProperties.TextScale.Value, Register(), 1.0);
            scale.Type("3[m]");
            Assert.False(scale.TryCommitByEnter(out var error));
            Assert.Equal(LinkedPropertyEditSession.NoUnitMessage, error);

            scale.Type("=3[m]");
            Assert.False(scale.TryCommitByEnter(out error));
            Assert.Equal(LinkedPropertyEditDiagnosticCode.NoUnit, Assert.Single(scale.Diagnostics).Code);
            Assert.Equal(LinkedPropertyEditSession.NoUnitMessage, error); // in words, not with the name of its code (review)
            scale.Type("=-3[m]");
            Assert.False(scale.TryCommitByEnter(out error));
            Assert.Equal(LinkedPropertyEditSession.NoUnitMessage, error);

            // A unit inside a larger formula is not the unit of the count (review): a condition, or a length over a length.
            scale.Type("=SI(Peralte > 2[m], 3, 2)");
            Assert.True(scale.TryCommitByEnter(out error), error);
            Assert.True(scale.Committed.IsExpression);
            scale.Type("=Peralte / 1[in]");
            Assert.True(scale.TryCommitByEnter(out error), error);
            Assert.True(scale.Committed.IsExpression);
            var authoring = new LinkedPropertyExpressionAuthoring(LinkedPropertyAuthoringContext.For(Row(SelectiveNumberProperties.TextScale.Value), Usable(Register())));
            Assert.Equal(2.0, authoring.Run("=SI(Peralte > 2[m], 3, 2)").Value); // 5 in is less than 2 m
            Assert.Equal(5.0, authoring.Run("=Peralte / 1[in]").Value);

            // A variable it names is not judged: the engine does not know whether it is a measure.
            scale.Type("=Peralte/5");
            Assert.True(scale.TryCommitByEnter(out error), error);
            scale.Type("2");
            Assert.True(scale.TryCommitByEnter(out error), error);
            Assert.Equal(2.0, scale.Committed.CommittedLiteral);
        }

        // ------------------------------------------------------------------ the review of the lot

        [Fact]
        public void AFormulaATemplateSavedIsNeverDroppedForItsUnit()
        {
            var registry = Usable(Register());
            var token = SelectiveNumberProperties.TextScale.Value;
            var scale = PropertyId.Parse(token);
            var formulas = new Dictionary<string, string> { [token] = "=3[ft]" };

            var (finals, notices) = SelectiveTemplateFormulas.Typed(formulas, registry,
                property => property.Equals(scale) ? (Row(token), 1.0) : ((LinkedPropertyRow, double)?)null);

            Assert.Empty(notices);
            Assert.True(finals[scale].IsExpression); // kept, as before the Lote 26

            // Typed by hand, the same formula is refused: the rule is for what is written from now on.
            Assert.Equal(LinkedPropertyEditDiagnosticCode.NoUnit, Assert.Single(new LinkedPropertyExpressionAuthoring(
                LinkedPropertyAuthoringContext.For(Row(token), registry)).Run("=3[ft]").Diagnostics).Code);
        }

        /// <summary>The whole way of a template of the library: it opens with its formula, gives its number, and is saved again with the same text.</summary>
        [Fact]
        public void ASelectivoOfTheLibraryKeepsACountWithAUnitWhenItIsOpenedAndSavedAgain()
        {
            var token = SelectiveNumberProperties.TextScale.Value;
            var scale = PropertyId.Parse(token);
            var formulas = new Dictionary<string, string> { [token] = "=3[ft]" };
            var template = SelectiveLibraryExport.FromEffective(SelectiveDraftEditor.CreateNew(Catalog).Design, "plantilla", "Plantilla");
            template.TemplateFormulas = formulas;

            var plan = SelectiveTemplateFormulas.Plan(template, Guid.NewGuid().ToString(), null, Read(Register()), Context);
            Assert.True(plan.Document != null, plan.Notice);
            Assert.Equal(36.0, plan.Read.EffectiveDesign().AnnotationScale);
            Assert.Equal(new[] { token }, plan.Document.PropertyValues.Keys);

            var (finals, _) = SelectiveTemplateFormulas.Typed(formulas, Usable(Register()),
                property => property.Equals(scale) ? (Row(token), 1.0) : ((LinkedPropertyRow, double)?)null);
            var again = SelectiveTemplateFormulas.Capture(finals, property => LinkedPropertyOptions.ForProperty(property, Read(Register()), Context));
            Assert.Equal(formulas, again.Formulas);
        }

        [Fact]
        public void ADinamicoOfTheLibraryKeepsACountWithAUnitWhenItIsOpenedAndSavedAgain()
        {
            var formulas = new Dictionary<string, string> { [DynamicLinkedProperties.TextScale.Value] = "=3[ft]" };

            var plan = DynamicTemplateFormulas.Plan(DynamicLinkedPropertyTests.Draft().Design, formulas, Read(Register()), Catalog);
            Assert.True(plan.Read != null, plan.Notice);
            Assert.Equal((36.0, 1), (plan.Read.Design.AnnotationScale, plan.Read.Design.ValueLinks.Count));

            var draft = new DynamicDraftEditor(Catalog);
            draft.LoadFrom(plan.Read.Design, string.Empty);
            var options = LinkedPropertyOptions.ForDynamic(Read(Register()), out var unreadable);
            Assert.Null(unreadable);
            Assert.Equal(formulas, LinkedTemplateFormulas.Capture(draft, element => options[element]).Formulas);
        }

        [Fact]
        public void ANumberTooLargeForItsInchesIsRefusedAndNeverThrows()
        {
            var huge = "2" + new string('0', 305) + "[m]";

            Assert.False(ProjectVariableUnits.TryNumberWithUnit(huge, out var expression, out var inches));
            Assert.Null(expression);
            Assert.Equal(0.0, inches);

            var field = Field(ProjectPropertyIds.SelectivePostPeralteToken, Register());
            field.Type(huge);
            Assert.False(field.TryCommitByEnter(out var error));
            Assert.Equal("El número es demasiado grande.", error);
            Assert.Equal(4.0, field.Committed.CommittedLiteral);
            field.Type("=" + huge);
            Assert.False(field.TryCommitByEnter(out _));
            Assert.Equal(4.0, field.Committed.CommittedLiteral);

            var refused = Batch(Register(), new ProjectVariableDraftRow("nueva", true, "ENORME", huge));
            Assert.False(refused.IsSuccess);
            Assert.Equal("El número es demasiado grande.", Errors(refused));
        }
    }
}
