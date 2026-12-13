using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.G8ContractTestSupport;
using Fixture = RackCad.Tests.PostPeralteCommitFixture;
using Racks = RackCad.Tests.VariablesNoticesTests;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 05 (ADR-0057; CD-L03-25): a template of the library keeps its links as their formulas are typed, with the names of their
    /// variables, and each formula is typed again in the drawing where the template opens. P governs the peralte of the posts, H the horizontal
    /// clearance and V the vertical one.
    /// </summary>
    public class SelectiveTemplateFormulasTests
    {
        private const string NewId = Fixture.RackB;
        private const string P = IdA;
        private const string H = IdB;
        private const string V = IdC;
        private const string PeralteToken = ProjectPropertyIds.SelectivePostPeralteToken;
        private const string ToleranceToken = ProjectPropertyIds.SelectivePalletToleranceToken;
        private const string ClearanceToken = ProjectPropertyIds.SelectiveVerticalClearanceToken;

        private static readonly SelectivePalletDesignStore Store = new SelectivePalletDesignStore();

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        /// <summary>The register of a drawing; a null name leaves that variable out.</summary>
        private static ProjectVariablesReadResult Register(double p = 3.0, double h = 4.0, double v = 6.0,
            string pName = "PER", string hName = "HOL", string vName = "VER")
        {
            var variables = new List<string>();
            if (pName != null) variables.Add(VariableJson(P, pName, LiteralDefinition(p)));
            if (hName != null) variables.Add(VariableJson(H, hName, LiteralDefinition(h)));
            if (vName != null) variables.Add(VariableJson(V, vName, LiteralDefinition(v)));
            return ProjectVariablesReadResult.Readable(ReadRegistry(RegistryJson(variables.ToArray())));
        }

        /// <summary>A template as «Guardar en biblioteca…» writes it: the numbers in force and its formulas.</summary>
        private static SelectivePalletDesignDocument Template(SelectivePalletDesign design, params (string Token, string Formula)[] formulas)
        {
            var document = SelectiveLibraryExport.FromEffective(design, "plantilla", "Plantilla");
            document.TemplateFormulas = formulas.Length == 0 ? null : formulas.ToDictionary(f => f.Token, f => f.Formula, StringComparer.Ordinal);
            return document;
        }

        private static SelectiveTemplatePlan Open(SelectivePalletDesignDocument template, ProjectVariablesReadResult register)
        {
            var before = Store.Serialize(template);
            var plan = SelectiveTemplateFormulas.Plan(template, NewId, null, register, Context);
            Assert.Equal(before, Store.Serialize(template)); // opening changes nothing of the template
            return plan;
        }

        private static Func<PropertyId, LinkedPropertyOptionsResult> OptionsOf(ProjectVariablesReadResult register)
            => property => LinkedPropertyOptions.ForProperty(property, register, Context);

        private static BoundExpression Times(string variable, double factor)
            => BoundExpression.Binary(BoundBinaryOperator.Multiply, BoundExpression.Reference(SymbolId.ProjectVariable(variable)), BoundExpression.Number(factor));

        private static PropertyId Id(string token) => PropertyId.Parse(token);

        // ------------------------------------------------------------------ the save

        [Fact]
        public void TheLinksOfATemplateAreSavedAsTheyAreTypedWithTheNamesOfTheirVariables()
        {
            var finals = new Dictionary<PropertyId, LinkedPropertyEditState>
            {
                [Id(ToleranceToken)] = LinkedPropertyEditState.Reference(4.0, VariableId.Parse(H)),
                [Id(ClearanceToken)] = LinkedPropertyEditState.Expression(6.0, Times(H, 1.5)),
                [Id(PeralteToken)] = LinkedPropertyEditState.Literal(3.0),
            };

            var capture = SelectiveTemplateFormulas.Capture(finals, OptionsOf(Register()));

            Assert.Empty(capture.Unnamed);
            Assert.Equal(new[] { ToleranceToken, ClearanceToken }, capture.Formulas.Keys.OrderBy(k => k, StringComparer.Ordinal));
            Assert.Equal("=HOL", capture.Formulas[ToleranceToken]);
            Assert.StartsWith("=HOL", capture.Formulas[ClearanceToken]);
            Assert.Contains("1.5", capture.Formulas[ClearanceToken]);
            Assert.Null(SelectiveTemplateFormulas.UnnamedRefusal(capture.Unnamed));
        }

        [Fact]
        public void ATemplateWithoutLinksSavesNoFormulas()
        {
            var finals = new Dictionary<PropertyId, LinkedPropertyEditState> { [Id(ToleranceToken)] = LinkedPropertyEditState.Literal(4.0) };

            var capture = SelectiveTemplateFormulas.Capture(finals, OptionsOf(Register()));

            Assert.Null(capture.Formulas);
            Assert.Empty(capture.Unnamed);
            Assert.Null(SelectiveTemplateFormulas.Capture(null, null).Formulas);
        }

        [Fact]
        public void ALinkTheEditorCannotNameRefusesTheSaveAndSaysWhich()
        {
            var finals = new Dictionary<PropertyId, LinkedPropertyEditState> { [Id(ToleranceToken)] = LinkedPropertyEditState.Reference(4.0, VariableId.Parse(H)) };

            var noOptions = SelectiveTemplateFormulas.Capture(finals, _ => null);
            var noVariable = SelectiveTemplateFormulas.Capture(finals, OptionsOf(Register(hName: null)));

            foreach (var capture in new[] { noOptions, noVariable })
            {
                Assert.Null(capture.Formulas);
                Assert.Equal(new[] { Id(ToleranceToken) }, capture.Unnamed);
                Assert.StartsWith("«Holgura horizontal» lee una variable que no se puede nombrar sin dudas: ",
                    SelectiveTemplateFormulas.UnnamedRefusal(capture.Unnamed));
            }
        }

        [Fact]
        public void ANameAnotherVariableSharesIsSavedAsItIsTypedWithoutTheIdentityOfThisDrawing()
        {
            // H and V are both «HOL» here; the formula reads only H.
            var register = Register(hName: "HOL", vName: "HOL");
            var finals = new Dictionary<PropertyId, LinkedPropertyEditState> { [Id(ToleranceToken)] = LinkedPropertyEditState.Expression(4.0, Times(H, 1.0)) };

            var capture = SelectiveTemplateFormulas.Capture(finals, OptionsOf(register));

            Assert.Empty(capture.Unnamed);
            Assert.DoesNotContain("#", capture.Formulas[ToleranceToken]);
            Assert.DoesNotContain(H, capture.Formulas[ToleranceToken], StringComparison.OrdinalIgnoreCase);
            Assert.StartsWith("=HOL", capture.Formulas[ToleranceToken]);

            // In a drawing with one «HOL», it holds; in this one, the window says the name is not enough.
            var template = Template(Racks.Design());
            template.TemplateFormulas = capture.Formulas;
            Assert.True(Open(template, Register()).Read.IsLinked(ProjectPropertyIds.SelectivePalletTolerance));
            Assert.Contains("nombra una variable que en este dibujo tiene más de una con ese nombre.", Open(template, register).Notice);
        }

        [Fact]
        public void AFormulaThatReadsTwoVariablesOfTheSameNameRefusesTheSave()
        {
            var both = BoundExpression.Binary(BoundBinaryOperator.Add, BoundExpression.Reference(SymbolId.ProjectVariable(H)),
                BoundExpression.Reference(SymbolId.ProjectVariable(V)));
            var finals = new Dictionary<PropertyId, LinkedPropertyEditState> { [Id(ClearanceToken)] = LinkedPropertyEditState.Expression(6.0, both) };

            var capture = SelectiveTemplateFormulas.Capture(finals, OptionsOf(Register(hName: "HOL", vName: "hol")));

            Assert.Null(capture.Formulas);
            Assert.Equal(new[] { Id(ClearanceToken) }, capture.Unnamed);
            Assert.Contains("hay otra con el mismo nombre", SelectiveTemplateFormulas.UnnamedRefusal(capture.Unnamed));
        }

        [Fact]
        public void WhatIsSavedOpensAgainWithTheSameLinksEvenWhenTheNamesHaveSpaces()
        {
            var register = Register(hName: "Holgura de tarima", vName: "Holgura entre niveles");
            var finals = new Dictionary<PropertyId, LinkedPropertyEditState>
            {
                [Id(ToleranceToken)] = LinkedPropertyEditState.Reference(4.0, VariableId.Parse(H)),
                [Id(ClearanceToken)] = LinkedPropertyEditState.Expression(6.0, Times(H, 1.5)),
            };
            var template = Template(Racks.Design());
            template.TemplateFormulas = SelectiveTemplateFormulas.Capture(finals, OptionsOf(register)).Formulas;

            var plan = Open(template, register);

            Assert.NotNull(plan.Document);
            Assert.True(plan.Read.Opens, plan.Read.Reason);
            Assert.Equal(LinkedPropertyEditState.Reference(4.0, VariableId.Parse(H)), plan.Read.LinkedPropertyStates[Id(ToleranceToken)]);
            Assert.True(plan.Read.LinkedPropertyStates[Id(ClearanceToken)].IsExpression);
            Assert.Null(plan.Notice);
        }

        // ------------------------------------------------------------------ the opening

        [Fact]
        public void ATemplateOpensWithItsLinksAndTheValuesOfTheDrawingAndSaysWhatChanged()
        {
            var template = Template(Racks.Design(), (ToleranceToken, "=HOL"), (ClearanceToken, "=HOL * 1.5"));

            var plan = Open(template, Register(h: 5.0));

            Assert.NotNull(plan.Document);
            Assert.Equal(NewId, plan.Document.Id);
            Assert.True(plan.Read.Opens, plan.Read.Reason);
            Assert.True(plan.Read.IsLinked(ProjectPropertyIds.SelectivePalletTolerance));
            Assert.True(plan.Read.IsLinked(ProjectPropertyIds.SelectiveVerticalClearance));
            Assert.Equal((5.0, 7.5), (plan.Read.EffectiveDesign().PalletTolerance, plan.Read.EffectiveDesign().VerticalClearance));
            Assert.Contains("«Holgura horizontal» pasó de 4 a 5 in.", plan.Notice);
            Assert.Contains("«Holgura vertical» pasó de 6 a 7.5 in.", plan.Notice);
        }

        [Fact]
        public void TheFormulasNeverReachTheDrawing()
        {
            var template = Template(Racks.Design(), (ToleranceToken, "=HOL"));

            var plan = Open(template, Register());

            Assert.Null(plan.Document.TemplateFormulas);
            Assert.DoesNotContain("TemplateFormulas", Store.Serialize(plan.Document));
            Assert.DoesNotContain("TemplateFormulas", Store.Serialize(template)); // the store of the drawing leaves them out
            Assert.NotNull(template.TemplateFormulas); // and does not take them from the template
        }

        [Fact]
        public void AVariableThatIsNotInTheDrawingLeavesTheNumberOfTheTemplateAndSaysSo()
        {
            var template = Template(Racks.Design(), (ToleranceToken, "=HOL"), (ClearanceToken, "=VER"));

            var plan = Open(template, Register(hName: null));

            Assert.NotNull(plan.Document);
            Assert.False(plan.Read.IsLinked(ProjectPropertyIds.SelectivePalletTolerance));
            Assert.True(plan.Read.IsLinked(ProjectPropertyIds.SelectiveVerticalClearance));
            Assert.Equal(4.0, plan.Read.EffectiveDesign().PalletTolerance);
            Assert.Equal("«Holgura horizontal» queda con 4 in: su fórmula «=HOL» nombra una variable que no existe en este dibujo.", plan.Notice);
        }

        [Fact]
        public void WithNoneOfItsVariablesTheTemplateOpensWithItsNumbersAndSaysWhy()
        {
            var template = Template(Racks.Design(), (ToleranceToken, "=HOL"), (ClearanceToken, "=VER"));

            var plan = Open(template, Register(hName: null, vName: null));

            Assert.Null(plan.Document);
            Assert.Null(plan.Read);
            Assert.Contains("«Holgura horizontal» queda con 4 in", plan.Notice);
            Assert.Contains("«Holgura vertical» queda con 6 in", plan.Notice);
        }

        [Theory]
        [InlineData("=HOL - 10", "no da un valor válido con las variables de este dibujo.")]
        [InlineData("=HOL +", "no es válida en este dibujo.")]
        public void AFormulaThatDoesNotHoldHereLeavesTheNumber(string formula, string why)
        {
            var template = Template(Racks.Design(), (ToleranceToken, formula));

            var plan = Open(template, Register());

            Assert.Null(plan.Document);
            Assert.Equal("«Holgura horizontal» queda con 4 in: su fórmula «" + formula + "» " + why, plan.Notice);
        }

        [Fact]
        public void TheMeasureOfAnElementKeepsItsLink()
        {
            const string token = "selective.post.peralte@2";
            var template = Template(Racks.Design(), (token, "=PER"));

            var plan = Open(template, Register(p: 3.5));

            Assert.NotNull(plan.Document);
            Assert.True(plan.Read.IsLinked(Id(token)));
            Assert.Contains("pasó de", plan.Notice);
        }

        [Fact]
        public void SeveralElementsThatStayTheSameWayAreSaidOnce()
        {
            var cells = new[] { "selective.cell.palletFront@1.1.1", "selective.cell.palletFront@1.1.2", "selective.cell.palletFront@1.2.1" };
            var template = Template(Racks.Design(), cells.Select(cell => (cell, "=TAR")).ToArray());

            var plan = Open(template, Register());

            Assert.Null(plan.Document);
            Assert.Single(System.Text.RegularExpressions.Regex.Matches(plan.Notice, "queda"));
            Assert.Contains("(3 celdas)» queda con ", plan.Notice);
            Assert.EndsWith(" in: su fórmula «=TAR» nombra una variable que no existe en este dibujo.", plan.Notice);
        }

        [Fact]
        public void AHalfFrontThatWouldStopFittingOpensTheTemplateWithItsNumbersAndSaysWhy()
        {
            var template = Template(Fixture.SplitDesign(Catalog), (PeralteToken, "=PER"));

            var plan = Open(template, Register(p: 4.0));

            Assert.Null(plan.Document);
            Assert.Null(plan.Read);
            Assert.StartsWith("La plantilla se abrió con sus números, sin sus vínculos: ", plan.Notice);
            Assert.Contains("F1", plan.Notice);
            Assert.NotNull(Open(template, Register(p: 3.5)).Document); // it keeps fitting
        }

        [Fact]
        public void ARegisterThatCannotBeReadOpensTheTemplateWithItsNumbers()
        {
            var template = Template(Racks.Design(), (ToleranceToken, "=HOL"));

            var plan = Open(template, ProjectVariablesReadResult.Unreadable("dañado"));

            Assert.Null(plan.Document);
            Assert.Equal("La plantilla se abrió con sus números, sin sus vínculos. " + SelectiveTemplateFormulas.AgainText, plan.Notice);
        }

        [Fact]
        public void ADrawingWithoutVariablesLeavesEveryNumberAndSaysWhy()
        {
            var template = Template(Racks.Design(), (ToleranceToken, "=HOL"));

            var plan = Open(template, ProjectVariablesReadResult.Absent());

            Assert.Null(plan.Document);
            Assert.Equal("«Holgura horizontal» queda con 4 in: su fórmula «=HOL» nombra una variable que no existe en este dibujo.", plan.Notice);
        }

        [Fact]
        public void AnEmptyFormulaOfAFileWrittenByHandIsPassedOver()
        {
            var template = Template(Racks.Design(), (ToleranceToken, null!), (ClearanceToken, "  "), (PeralteToken, "=PER"));

            var plan = Open(template, Register());

            Assert.NotNull(plan.Document);
            Assert.True(plan.Read.IsLinked(ProjectPropertyIds.SelectivePostPeralte));
            Assert.False(plan.Read.IsLinked(ProjectPropertyIds.SelectivePalletTolerance));
            Assert.Null(plan.Notice);
        }

        [Fact]
        public void ADesignWithoutFormulasHasNoPlanAndOpensAsAlways()
        {
            Assert.Null(SelectiveTemplateFormulas.Plan(Template(Racks.Design()), NewId, null, Register(), Context));
            Assert.Null(SelectiveTemplateFormulas.Plan(null, NewId, null, Register(), Context));
        }

        // ------------------------------------------------------------------ the file of the library

        [Fact]
        public void TheFormulasTravelInTheFileOfTheLibraryAndTheLineStaysTheLiteralOne()
        {
            var store = new RackProjectStore();
            var template = Template(Racks.Design(), (ToleranceToken, "=HOL"), (ClearanceToken, "=HOL * 1.5"));

            var json = store.Serialize(RackProject.ForSelectiveRack(template));
            var read = store.Deserialize(json).SelectiveRack;

            Assert.Equal(template.TemplateFormulas, read.TemplateFormulas);
            Assert.Equal(SelectivePalletDesignDocument.CurrentSchemaVersion, read.SchemaVersion);
            Assert.False(read.HasPropertyValues);
            Assert.Equal(4.0, read.PalletTolerance); // the number a build that does not know them opens with
        }

        [Fact]
        public void AFileOfTheLibraryWithoutFormulasDoesNotWriteThem()
        {
            var json = new RackProjectStore().Serialize(RackProject.ForSelectiveRack(Template(Racks.Design())));

            Assert.DoesNotContain("TemplateFormulas", json);
        }
    }
}
