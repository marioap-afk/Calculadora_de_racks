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
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 08 (ADR-0060): las variables de número y los números sin unidad del Selectivo que gobiernan: la escala de texto, las tarimas
    /// por nivel de cada celda y la cantidad de parrillas por nivel. Desde el Lote 26 (ADR-0080) un número de antes y una longitud son una
    /// sola clase: un número se vincula al nombre de cualquiera de los dos, como en una fórmula.
    /// </summary>
    public class LinkedNumberTests
    {
        /// <summary>La variable de número de estas pruebas, «N»; X sigue siendo la longitud «Peralte».</summary>
        private const string N = Y;

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        internal static string NumberJson(string id, string name, double value)
            => G9ContractTestSupport.Literal(id, name, value).Replace("\"Type\":\"Length\"", "\"Type\":\"Number\"");

        private static ProjectVariablesDocument Register(double n, double x = 5.0)
            => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", x), NumberJson(N, "N", n));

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

        private static SelectiveDraftEditor Draft(SelectivePalletDesign design = null)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            if (design != null) Assert.True(draft.LoadFrom(design, new Dictionary<PropertyId, LinkedPropertyEditState>(), "Selectivo A"), draft.LastError);
            Assert.True(draft.Recompose(), draft.LastError);
            return draft;
        }

        // Un rack nuevo con la parrilla en todas sus celdas.
        private static SelectivePalletDesign WithParrilla()
        {
            var draft = Draft();
            var safety = draft.CopySafety().ToList();
            safety.Add(RackCadSafetyEdit.Fresh(SelectiveSafetyDefaults.ParrillaType, "PARRILLA_GENERICA", RackCadSafetySystem.Selective, draft.Design.Bays.Count + 1));
            draft.ReplaceSafety(safety);
            Assert.True(draft.Recompose(), draft.LastError);
            return draft.Design;
        }

        private static SelectiveSafetySelection Parrilla(SelectivePalletDesign design)
            => SelectiveSafetyFamilies.SelectedOfType(design.SafetySelections, Catalog.SafetyElements, SelectiveSafetyDefaults.ParrillaType);

        // ------------------------------------------------------------------ el tipo

        [Fact]
        public void TheTypeNumberIsStillReadAndMixesWithLengths()
        {
            Assert.True(VariableTypes.IsSupported(VariableType.Number));
            Assert.True(VariableTypes.TryParseToken("Number", out var type));
            Assert.Equal(VariableType.Number, type);
            Assert.Equal("Número", VariableTypes.Name(VariableType.Number));
            Assert.False(VariableTypes.IsChoice(VariableType.Number));

            Assert.True(VariableTypes.Admits(VariableType.Number, 0.5));
            Assert.True(VariableTypes.Admits(VariableType.Number, 4.0));
            Assert.True(VariableTypes.Admits(VariableType.Number, 0.0)); // I-74 Lote 26 (ADR-0080): as a length
            Assert.False(VariableTypes.Admits(VariableType.Number, -1.0));

            Assert.True(VariableTypes.IsNumeric(VariableType.Number));
            Assert.True(VariableTypes.IsNumeric(VariableType.Length));
            Assert.False(VariableTypes.IsNumeric(VariableType.Boolean));
            Assert.True(VariableTypes.EntersFormulaOf(VariableType.Number, VariableType.Length));
            Assert.True(VariableTypes.EntersFormulaOf(VariableType.Length, VariableType.Number));

            // With conditions a Sí/No enters them too, and they enter the one of a Sí/No (I-74 Lote 22, ADR-0067 §5); a list enters none.
            Assert.True(VariableTypes.EntersFormulaOf(VariableType.Number, VariableType.Boolean));
            Assert.True(VariableTypes.EntersFormulaOf(VariableType.Boolean, VariableType.Number));
            Assert.False(VariableTypes.EntersFormulaOf(VariableType.Number, VariableType.ChoiceBeam));
            Assert.False(VariableTypes.EntersFormulaOf(VariableType.Boolean, VariableType.Text));
        }

        [Fact]
        public void TheDomainsOfANumberSayItWithNoUnit()
        {
            Assert.True(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.PositiveNumber, 0.25));
            Assert.False(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.PositiveNumber, 0.0));

            Assert.True(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.WholeAtLeast1, 1.0));
            Assert.True(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.WholeAtLeast1, 7.0));
            Assert.False(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.WholeAtLeast1, 0.0));
            Assert.False(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.WholeAtLeast1, 1.5));

            for (var count = 1; count <= SelectiveRackDefaults.MaxDepthCount; count++)
                Assert.True(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.FondoCount, count), count.ToString());
            Assert.False(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.FondoCount, 0.0));
            Assert.False(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.FondoCount, SelectiveRackDefaults.MaxDepthCount + 1.0));
            Assert.False(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.FondoCount, 2.5));

            Assert.Equal("1.5", LinkedPropertyDomains.Text(LinkedPropertyDomain.PositiveNumber, 1.5));
            Assert.Equal("3", LinkedPropertyDomains.Text(LinkedPropertyDomain.WholeAtLeast1, 3.0));
            Assert.Equal("3.5 in", LinkedPropertyDomains.Text(LinkedPropertyDomain.Positive, 3.5));
            Assert.Equal("debe ser un número mayor que cero.", LinkedPropertyDomains.Requirement(LinkedPropertyDomain.PositiveNumber));
            Assert.Equal("debe ser un entero mayor o igual que 1.", LinkedPropertyDomains.Requirement(LinkedPropertyDomain.WholeAtLeast1));
            Assert.Equal("debe ser un entero de 1 a 4.", LinkedPropertyDomains.Requirement(LinkedPropertyDomain.FondoCount));
        }

        [Fact]
        public void ARegisterWithANumberIsReadWithItsTypeAndItsValue()
        {
            var usable = Usable(Register(n: 3.0));
            Assert.True(usable.TryGetTarget(VariableId.Parse(N), out var target));
            Assert.Equal(VariableType.Number, target.VariableType);

            var evaluation = RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(usable));
            Assert.Equal(3.0, evaluation.Result(SymbolId.ProjectVariable(N)).Value);
        }

        // ------------------------------------------------------------------ la página «Variables»

        [Fact]
        public void ANewNumberIsCreatedWithItsTypeAndAFormulaMixesItWithLengths()
        {
            var register = Register(n: 3.0);
            var created = Batch(register, new ProjectVariableDraftRow("nueva", true, "NIVELES", "4", Type: VariableType.Number));
            Assert.True(created.IsSuccess, string.Join(" | ", created.Errors.Select(error => error.Text)));
            Assert.Equal(4.0, created.FinalValues["nueva"]);
            Assert.Equal(VariableType.Number.ToString(),
                Assert.Single(created.Plan.RegistryMutation.ApplyTo(register).Variables, variable => variable.Name == "NIVELES").Type);

            // A length reads a number in its formula, and a number reads a length in its own.
            var length = Batch(register, new ProjectVariableDraftRow("nueva", true, "ALTO", "=Peralte*N"));
            Assert.True(length.IsSuccess, string.Join(" | ", length.Errors.Select(error => error.Text)));
            Assert.Equal(15.0, length.FinalValues["nueva"]);
            var number = Batch(register, new ProjectVariableDraftRow("nueva", true, "M", "=N+Peralte/5", Type: VariableType.Number));
            Assert.True(number.IsSuccess, string.Join(" | ", number.Errors.Select(error => error.Text)));
            Assert.Equal(4.0, number.FinalValues["nueva"]);

            // A number may be 0, as a length (I-74 Lote 18; for a number, the Lote 26, ADR-0080).
            Assert.True(Batch(register, new ProjectVariableDraftRow("nueva", true, "CERO", "0", Type: VariableType.Number)).IsSuccess);
            Assert.False(Batch(register, new ProjectVariableDraftRow("nueva", true, "NEGATIVO", "-1", Type: VariableType.Number)).IsSuccess);
        }

        [Fact]
        public void TheSingleOperationsOfTheRegisterLetANumberEnterAFormula()
        {
            var register = Register(n: 3.0);
            var noEntries = Array.Empty<ProjectVariableScanEntry>();
            Assert.True(ProjectVariableMutationPreflight.Create(register, "M", VariableType.Number, VariableDefinition.Literal(2.0)).IsSuccess);
            Assert.True(ProjectVariableMutationPreflight.Create(register, "ALTO2", VariableType.Length, G9ContractTestSupport.ExpressionDefinition(BoundExpression.Binary(
                BoundBinaryOperator.Multiply, BoundExpression.Reference(SymbolId.ProjectVariable(X)), BoundExpression.Reference(SymbolId.ProjectVariable(N))))).IsSuccess);
            Assert.True(ProjectVariableMutationPreflight.ChangeDefinition(register, VariableId.Parse(N), VariableDefinition.Literal(6.0), noEntries).IsSuccess);
            Assert.True(ProjectVariableMutationPreflight.ChangeDefinition(
                register, VariableId.Parse(X), G9ContractTestSupport.ExpressionDefinition(BoundExpression.Reference(SymbolId.ProjectVariable(N))), noEntries).IsSuccess);
        }

        // ------------------------------------------------------------------ un número toma el nombre de cualquier variable de número

        [Fact]
        public void ANumberIsGovernedByTheNameOfANumberOrOfALengthAndAFormulaMixesBoth()
        {
            var context = LinkedPropertyAuthoringContext.For(Row(SelectiveNumberProperties.TextScale.Value), Usable(Register(n: 2.0)));
            var authoring = new LinkedPropertyExpressionAuthoring(context);

            var linked = authoring.Run("=N");
            Assert.True(linked.Succeeded);
            Assert.Equal(2.0, linked.Value);

            // I-74 Lote 26 (ADR-0080): the name of a length governs a number too; before it was refused (ADR-0060 §2).
            var length = authoring.Run("=Peralte");
            Assert.True(length.Succeeded);
            Assert.Equal(5.0, length.Value);

            var mixed = authoring.Run("=Peralte/5");
            Assert.True(mixed.Succeeded);
            Assert.Equal(1.0, mixed.Value);
            Assert.Equal(new[] { N, X }.OrderBy(id => id, StringComparer.Ordinal),
                context.DirectSelectionOptions().Select(option => option.VariableId.Value).OrderBy(id => id, StringComparer.Ordinal));

            // The other way round: a length is governed by the name of a number, and its formula reads one.
            var peralte = LinkedPropertyAuthoringContext.For(Row(ProjectPropertyIds.SelectivePostPeralteToken), Usable(Register(n: 2.0)));
            var peralteAuthoring = new LinkedPropertyExpressionAuthoring(peralte);
            Assert.Equal(2.0, peralteAuthoring.Run("=N").Value);
            Assert.Equal(3.0, peralteAuthoring.Run("=N*1.5").Value);
            Assert.Equal(new[] { N, X }.OrderBy(id => id, StringComparer.Ordinal),
                peralte.DirectSelectionOptions().Select(option => option.VariableId.Value).OrderBy(id => id, StringComparer.Ordinal));
        }

        [Fact]
        public void TheNumbersOfTheCatalogueAreTheSixOfTheLot()
        {
            var numbers = Context.Properties.Ordered().Concat(Context.Properties.OfElements()).Where(row => row.VariableType == VariableType.Number).Select(row => row.PropertyId.Value)
                .OrderBy(token => token, StringComparer.Ordinal);
            Assert.Equal(LinkedPropertyContractCases.NumberTokens.Concat(LinkedPropertyContractCases.NumberElementRows).OrderBy(token => token, StringComparer.Ordinal), numbers);

            var scale = Row(SelectiveNumberProperties.TextScale.Value);
            Assert.IsType<SelectiveLinkedTarget.Rack>(scale.Target);
            Assert.Equal(LinkedPropertyDomain.PositiveNumber, scale.Domain);
            Assert.Equal("scale", scale.Field.Key);

            var count = Row(SelectiveNumberProperties.ParrillaCount.Value);
            var family = Assert.IsType<SelectiveLinkedTarget.Family>(count.Target);
            Assert.True(SelectiveSafetyDefaults.IsType(family.Type, SelectiveSafetyDefaults.ParrillaType));
            Assert.True(family.EmptyIsAutomatic);
            Assert.Equal(LinkedPropertyDomain.WholeAtLeast1, count.Domain);
            Assert.Equal("count", count.Field.Key);

            var pallets = Row("selective.cell.palletCount@1.1.1");
            Assert.IsType<SelectiveLinkedTarget.Place>(pallets.Target);
            Assert.Equal(LinkedPropertyDomain.WholeAtLeast1, pallets.Domain);
            Assert.NotNull(pallets.Fit); // it enters the length of the larguero, as the width of the pallet
            Assert.True(SelectiveSplitFitGuard.Enters("selective.cell.palletCount@1.1.1")); // with its place, as every measure of an element
        }

        [Fact]
        public void TheLabelsSayANumberWithNoUnit()
        {
            Assert.Equal("1.5", SelectiveLinkedPropertyLabels.ValueText(SelectiveNumberProperties.TextScale, 1.5));
            Assert.Equal("2", SelectiveLinkedPropertyLabels.ValueText(PropertyId.Parse("selective.cell.palletCount@1.1.1"), 2.0));
        }

        // ------------------------------------------------------------------ lo que la variable escribe

        [Fact]
        public void TheScaleOfTheRackOpensWithItsVariableAndFailsOutOfItsDomain()
        {
            var design = Draft().Design;
            var rack = Rack(design, RackA, (SelectiveNumberProperties.TextScale.Value, N));

            var open = SelectiveEditorOpen.Resolve(rack, Read(Register(n: 2.5)), Context);
            Assert.True(open.IsOpen, open.Error);
            Assert.Equal(2.5, open.Design.AnnotationScale);
            Assert.True(open.LinkedPropertyStates[SelectiveNumberProperties.TextScale].IsReference);

            // An empty scale of a document of before is drawn as 1, and that is what it reads.
            var empty = SelectivePalletDesignDocument.From(design, RackA, "Rack");
            empty.AnnotationScale = null;
            Assert.Equal(1.0, SelectiveLinkedValues.Raw(Row(SelectiveNumberProperties.TextScale.Value), empty, Context));
        }

        [Fact]
        public void ThePalletsOfOneCellOpenWithTheirVariableAndTheOthersKeepTheirs()
        {
            var design = Draft().Design;
            const string token = "selective.cell.palletCount@1.2.3";
            var resolution = new SelectiveEffectiveDesignResolver().Resolve(Rack(design, RackA, (token, N)), Register(n: 2.0), Context);

            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Equal(2, resolution.Design.Bays[1].Levels[2].PalletCount);
            Assert.Equal(design.Bays[0].Levels[0].PalletCount, resolution.Design.Bays[0].Levels[0].PalletCount);

            var half = new SelectiveEffectiveDesignResolver().Resolve(Rack(design, RackA, (token, N)), Register(n: 1.5), Context);
            Assert.False(half.IsSuccess);
            Assert.EndsWith(LinkedPropertyDomains.Requirement(LinkedPropertyDomain.WholeAtLeast1), half.Error);
        }

        [Fact]
        public void TheCountOfTheParrillaOpensWithItsVariable()
        {
            var design = WithParrilla();
            var resolution = new SelectiveEffectiveDesignResolver().Resolve(
                Rack(design, RackA, (SelectiveNumberProperties.ParrillaCount.Value, N)), Register(n: 1.0), Context);

            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Equal(1, Parrilla(resolution.Design).ParrillaCantidad);
        }

        // ------------------------------------------------------------------ en el borrador del editor

        [Fact]
        public void TheDraftHoldsTheScaleAsARowOfTheRack()
        {
            var draft = Draft();
            draft.PutValue(SelectiveNumberProperties.TextScale, 2.0);
            Assert.Equal(2.0, draft.AnnotationScale);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(2.0, draft.Design.AnnotationScale);

            Assert.Null(draft.SetLinkedSource(SelectiveNumberProperties.TextScale, LinkedPropertyEditState.Reference(2.0, VariableId.Parse(N)), 3.0).Error);
            Assert.Equal(3.0, draft.AnnotationScale);
            Assert.Equal(3.0, draft.Design.AnnotationScale);
            Assert.True(draft.LinkedPropertyFinalStates[SelectiveNumberProperties.TextScale].IsReference);

            Assert.NotNull(draft.SetLinkedSource(SelectiveNumberProperties.TextScale, LinkedPropertyEditState.Reference(3.0, VariableId.Parse(N)), 0.0).Error);
            Assert.Equal(3.0, draft.AnnotationScale);
        }

        [Fact]
        public void ThePalletsOfACellAreLinkedInTheDraftOnlyToAWholeNumber()
        {
            var draft = Draft();
            var property = PropertyId.Parse("selective.cell.palletCount@1.2.3");

            var before = draft.Design.Bays[0].Levels[0].PalletCount;
            Assert.Null(draft.SetLinkedSource(property, LinkedPropertyEditState.Reference(before, VariableId.Parse(N)), before + 1.0).Error);
            Assert.Equal(before + 1, draft.Design.Bays[1].Levels[2].PalletCount);
            Assert.Equal(before, draft.Design.Bays[0].Levels[0].PalletCount);

            Assert.NotNull(draft.SetLinkedSource(property, LinkedPropertyEditState.Reference(before, VariableId.Parse(N)), 2.5).Error);
            Assert.Equal(before + 1, draft.Design.Bays[1].Levels[2].PalletCount);
        }

        [Fact]
        public void TheCountOfTheParrillaFollowsTheRuleOfItsField()
        {
            var draft = Draft(WithParrilla());
            var property = SelectiveNumberProperties.ParrillaCount;

            Assert.Null(draft.SetLinkedSource(property, LinkedPropertyEditState.Reference(1.0, VariableId.Parse(N)), 1.0).Error);
            Assert.Equal(1, Parrilla(draft.Design).ParrillaCantidad);

            // As many as do not fit in a cell are refused, as the field refuses them by hand, and nothing changes.
            var refused = draft.SetLinkedSource(property, LinkedPropertyEditState.Reference(1.0, VariableId.Parse(N)), 40.0);
            Assert.NotNull(refused.Error);
            Assert.Equal(1, Parrilla(draft.Design).ParrillaCantidad);
        }
    }
}
