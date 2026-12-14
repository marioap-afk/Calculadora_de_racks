using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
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
    /// I-74 Lote 08 (ADR-0060 §§4-5): los conteos de la estructura del Selectivo vinculados a una variable de número: los fondos, los frentes
    /// de cada fondo y los niveles de cada frente. Un conteo ES la estructura: la variable la cambia como escribir el número en su campo, lo
    /// nuevo es copia sin vínculos y lo que se quita se va con los suyos.
    /// </summary>
    public class LinkedCountTests
    {
        /// <summary>La variable de número de estas pruebas, «N»; X sigue siendo la longitud «Peralte».</summary>
        private const string N = Y;

        private const string Fronts1 = "selective.fondo.fronts@1";

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        private static ProjectVariablesDocument Register(double n, double x = 5.0)
            => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", x), LinkedNumberTests.NumberJson(N, "N", n));

        private static SelectiveLinkedPropertyDescriptor Row(string token)
        {
            Assert.True(Context.Properties.TryGetDescriptor(PropertyId.Parse(token), out var row), token);
            return row;
        }

        // Un rack nuevo (2 frentes de 4 niveles), con los fondos que se pidan.
        private static SelectiveDraftEditor Draft(int fondos = 1)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            if (fondos > 1) Assert.Null(draft.SetFondoCount(fondos).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            return draft;
        }

        private static SelectiveEffectiveResolution Resolve(SelectivePalletDesignDocument rack, double n)
            => new SelectiveEffectiveDesignResolver().Resolve(rack, Register(n), Context);

        // ------------------------------------------------------------------ el catálogo

        [Fact]
        public void TheCountsAreNumbersThatOnlyReadTheStructure()
        {
            var fondos = Row(SelectiveCountProperties.Fondos.Value);
            Assert.Equal(VariableType.Number, fondos.VariableType);
            Assert.Equal(LinkedPropertyDomain.FondoCount, fondos.Domain);
            Assert.IsType<SelectiveLinkedTarget.Rack>(fondos.Target);
            Assert.Equal(LinkedPropertyDomain.WholeAtLeast1, Row(Fronts1).Domain);
            Assert.Equal(LinkedPropertyDomain.WholeAtLeast1, Row("selective.front.levels@1.2").Domain);

            Assert.True(SelectiveCountProperties.IsCount(SelectiveCountProperties.Fondos));
            Assert.True(SelectiveCountProperties.IsCount(PropertyId.Parse(Fronts1)));
            Assert.True(SelectiveCountProperties.IsCount(PropertyId.Parse("selective.front.levels@2.1")));
            Assert.False(SelectiveCountProperties.IsCount(SelectiveElementMeasures.PalletCount));

            // They read the structure, and writing another number moves nothing: the count is the structure (ADR-0060 §5).
            var design = Draft().Design;
            Assert.Equal(1.0, SelectiveLinkedValues.Value(fondos, design, Context));
            Assert.Equal(2.0, SelectiveLinkedValues.Value(Row(Fronts1), design, Context));
            Assert.Equal(4.0, SelectiveLinkedValues.Value(Row("selective.front.levels@1.2"), design, Context));
            Assert.True(SelectiveLinkedValues.TryWrite(Row(Fronts1), design, 5.0, Context, out _));
            Assert.Equal(2, design.Bays.Count);
        }

        // ------------------------------------------------------------------ el resolvedor

        [Fact]
        public void TheFrontsOfAFondoFollowTheirVariableAndANewFrontCopiesTheLast()
        {
            var design = Draft().Design;
            var resolution = Resolve(Rack(design, RackA, (Fronts1, N)), 3.0);

            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Equal(3, resolution.Design.Bays.Count);
            Assert.Equal(design.Bays[1].Levels.Count, resolution.Design.Bays[2].Levels.Count);

            var fewer = Resolve(Rack(design, RackA, (Fronts1, N)), 1.0);
            Assert.True(fewer.IsSuccess, fewer.Error);
            Assert.Single(fewer.Design.Bays);
        }

        [Fact]
        public void TheFondosAndTheLevelsOfAFrontFollowTheirVariable()
        {
            var design = Draft().Design;
            var fondos = Resolve(Rack(design, RackA, (SelectiveCountProperties.Fondos.Value, N)), 2.0);
            Assert.True(fondos.IsSuccess, fondos.Error);
            Assert.Equal(2, fondos.Design.DepthCount);
            Assert.Equal(design.Bays.Count, fondos.Design.ExtraFondoBays[0].Count); // a new fondo copies the first one

            var levels = Resolve(Rack(design, RackA, ("selective.front.levels@1.2", N)), 2.0);
            Assert.True(levels.IsSuccess, levels.Error);
            Assert.Equal(2, levels.Design.Bays[1].Levels.Count);
            Assert.Equal(design.Bays[0].Levels.Count, levels.Design.Bays[0].Levels.Count);
        }

        [Fact]
        public void TheFondosGoFirstAndTheCountOfAFondoTheyTakeAwayIsNotPut()
        {
            var design = Draft(fondos: 2).Design;
            var rack = Rack(design, RackA, (SelectiveCountProperties.Fondos.Value, N), ("selective.fondo.fronts@2", N));

            var resolution = Resolve(rack, 1.0);
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Equal(1, Math.Max(1, resolution.Design.DepthCount));
            Assert.Equal(design.Bays.Count, resolution.Design.Bays.Count);
        }

        [Fact]
        public void ACountOutOfItsDomainFailsWithItsText()
        {
            var design = Draft().Design;
            var fondos = Resolve(Rack(design, RackA, (SelectiveCountProperties.Fondos.Value, N)), SelectiveRackDefaults.MaxDepthCount + 1.0);
            Assert.False(fondos.IsSuccess);
            Assert.EndsWith(LinkedPropertyDomains.Requirement(LinkedPropertyDomain.FondoCount), fondos.Error);

            var half = Resolve(Rack(design, RackA, (Fronts1, N)), 2.5);
            Assert.False(half.IsSuccess);
            Assert.EndsWith(LinkedPropertyDomains.Requirement(LinkedPropertyDomain.WholeAtLeast1), half.Error);
        }

        // ------------------------------------------------------------------ el documento que escribe un cambio de variables

        [Fact]
        public void TheDocumentOfAChangeTakesTheStructureAndDropsTheLinksOfWhatLeft()
        {
            var design = Draft(fondos: 2).Design;
            var rack = Rack(design, RackA, (SelectiveCountProperties.Fondos.Value, N), ("selective.fondo.palletDepth@2", X), ("selective.cell.palletFront@1.1.1", X));

            var resolution = Resolve(rack, 1.0);
            Assert.True(resolution.IsSuccess, resolution.Error);
            var next = SelectiveStructureCounts.Follow(rack, resolution.Design, Context);

            Assert.Equal(1, Math.Max(1, next.DepthCount ?? 1));
            Assert.True(next.PropertyValues.ContainsKey(SelectiveCountProperties.Fondos.Value));
            Assert.True(next.PropertyValues.ContainsKey("selective.cell.palletFront@1.1.1"));
            Assert.False(next.PropertyValues.ContainsKey("selective.fondo.palletDepth@2"));

            // The same structure: the document is the one it was.
            Assert.Same(rack, SelectiveStructureCounts.Follow(rack, design, Context));

            // And it resolves again to the same design, with no change of structure.
            var again = new SelectiveEffectiveDesignResolver().Resolve(next, Register(1.0), Context);
            Assert.True(again.IsSuccess, again.Error);
            Assert.True(SelectiveStructureCounts.SameStructure(resolution.Design, again.Design));
        }

        [Fact]
        public void AChangeOfVariablesRewritesTheStructureOfTheRacksThatFollowIt()
        {
            var design = Draft().Design;
            var rack = Rack(design, RackA, (Fronts1, N));
            var register = Register(2.0);
            var result = ProjectVariablesBatch.Plan(Read(register), new[] { View(rack) },
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(N, false, "N", "3") }, Array.Empty<string>()), Context);

            Assert.True(result.IsSuccess, string.Join(" | ", result.Errors.Select(error => error.Text)));
            var mutation = Assert.Single(result.Plan.RackMutations);
            Assert.Equal(3, mutation.EffectiveOutput.Bays.Count);
            Assert.Equal(3, mutation.AuthoredOutput.Bays.Count);
            Assert.True(mutation.AuthoredOutput.PropertyValues.ContainsKey(Fronts1));
        }

        [Fact]
        public void TheCommitAccreditsARackWhoseStructureFollowsAVariableWithTheGuardOfTheSplits()
        {
            // A new rack has 2 fronts with 2 pallets per level: N = 2 is what it already has. The pallets of a cell put it in the scope of the
            // guard of the «medios frentes» (they lengthen the larguero), so the commit accredits it again.
            var design = Draft().Design;
            Assert.Equal((2, 2), (design.Bays.Count, design.Bays[1].Levels[0].PalletCount));
            var rack = Rack(design, RackA, (Fronts1, N), ("selective.cell.palletCount@1.2.1", N));
            var register = Register(2.0);
            var result = ProjectVariablesBatch.Plan(Read(register), new[] { View(rack) },
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(N, false, "N", "3") }, Array.Empty<string>()), Context);
            Assert.True(result.IsSuccess, string.Join(" | ", result.Errors.Select(error => error.Text)));

            var preparation = RegistryCommit.Prepare(result.Plan, Read(register), new[] { View(rack) }, Catalog);

            Assert.False(preparation.IsBlocked, preparation.Error);
            var mutation = Assert.Single(result.Plan.RackMutations);
            Assert.Equal(3, mutation.EffectiveOutput.Bays.Count);
            Assert.Equal(3, mutation.EffectiveOutput.Bays[1].Levels[0].PalletCount);
            // The other links go first: the new front copies the last one with the values it shows now, and with no link.
            Assert.Equal(3, mutation.EffectiveOutput.Bays[2].Levels[0].PalletCount);
            Assert.False(mutation.AuthoredOutput.PropertyValues.ContainsKey("selective.cell.palletCount@1.3.1"));
        }

        [Fact]
        public void TheNoticeSaysWhatTheStructureDoes()
        {
            var before = Draft();
            var after = Draft();
            Assert.Null(after.SetFrontCount(3).Error);
            Assert.True(after.Recompose(), after.LastError);
            var (two, three) = (before.Design, after.Design);

            Assert.Equal("Cambia su estructura: pasa de 2 frentes a 3 frentes. Lo nuevo es copia de lo que ya había, sin vínculos.",
                SelectiveStructureCounts.Notice(two, three));
            Assert.Equal("Cambia su estructura: pasa de 3 frentes a 2 frentes. Lo que se quita se va con sus vínculos.",
                SelectiveStructureCounts.Notice(three, two));
            Assert.Null(SelectiveStructureCounts.Notice(two, two));

            var change = SelectiveChangeReview.Of(new SelectiveChangeState(two, before.System), new SelectiveChangeState(three, after.System), Context).NoticeText();
            Assert.StartsWith("Cambia su estructura: pasa de 2 frentes a 3 frentes.", change);
        }

        // ------------------------------------------------------------------ una plantilla

        [Fact]
        public void ATemplateWithACountLinkedOpensWithTheStructureOfItsVariable()
        {
            var design = Draft().Design;
            var template = SelectiveLibraryExport.FromEffective(design, "plantilla", "Plantilla");
            template.TemplateFormulas = new Dictionary<string, string>(StringComparer.Ordinal) { [Fronts1] = "=N" };

            var plan = SelectiveTemplateFormulas.Plan(template, Guid.NewGuid().ToString(), null, Read(Register(3.0)), Context);

            Assert.NotNull(plan.Document);
            Assert.Equal(N, plan.Document.PropertyValues[Fronts1].VariableId);
            Assert.Equal(3, plan.Document.Bays.Count);
            Assert.Equal(3, plan.Read.EffectiveDesign().Bays.Count);
        }

        // ------------------------------------------------------------------ en el borrador del editor

        [Fact]
        public void ACountLinkedInTheDraftChangesTheStructureAsTypingIt()
        {
            var draft = Draft();
            var fronts = PropertyId.Parse(Fronts1);
            Assert.Null(draft.SetLinkedSource(new[] { fronts }, LinkedPropertyEditState.Reference(2.0, VariableId.Parse(N)), 3.0).Error);
            Assert.Equal(3, draft.FrontCount(0));
            Assert.Equal(3, draft.Design.Bays.Count);
            Assert.True(draft.LinkedPropertyFinalStates[fronts].IsReference);

            var levels = PropertyId.Parse("selective.front.levels@1.3");
            Assert.Null(draft.SetLinkedSource(new[] { levels }, LinkedPropertyEditState.Reference(4.0, VariableId.Parse(N)), 2.0).Error);
            Assert.Equal(2, draft.LevelCount(0, 2));

            Assert.Null(draft.SetLinkedSource(SelectiveCountProperties.Fondos, LinkedPropertyEditState.Reference(1.0, VariableId.Parse(N)), 2.0).Error);
            Assert.Equal(2, draft.FondoCount);
            Assert.Equal(2.0, draft.ValueOf(SelectiveCountProperties.Fondos));
            Assert.Equal(2.0, draft.EffectiveOf(SelectiveCountProperties.Fondos));
        }

        [Fact]
        public void ACountThatGoesDownTakesTheLinksOfWhatLeavesAndOneOutOfItsDomainChangesNothing()
        {
            var draft = Draft();
            var fronts = PropertyId.Parse(Fronts1);
            var cell = PropertyId.Parse("selective.cell.palletFront@1.2.1");
            Assert.Null(draft.SetLinkedSource(new[] { cell }, LinkedPropertyEditState.Reference(40.0, VariableId.Parse(X)), 40.0).Error);
            Assert.True(draft.IsLinked(cell));

            Assert.Null(draft.SetLinkedSource(new[] { fronts }, LinkedPropertyEditState.Reference(2.0, VariableId.Parse(N)), 1.0).Error);
            Assert.Equal(1, draft.FrontCount(0));
            Assert.False(draft.IsLinked(cell));

            Assert.NotNull(draft.SetLinkedSource(new[] { fronts }, LinkedPropertyEditState.Reference(1.0, VariableId.Parse(N)), 1.5).Error);
            Assert.NotNull(draft.SetLinkedSource(SelectiveCountProperties.Fondos, LinkedPropertyEditState.Reference(1.0, VariableId.Parse(N)), 5.0).Error);
            Assert.Equal(1, draft.FrontCount(0));
            Assert.Equal(1, draft.FondoCount);
        }
    }
}
