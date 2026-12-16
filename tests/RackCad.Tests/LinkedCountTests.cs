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
            Assert.Equal("Cambia su estructura: pasa de 3 frentes a 2 frentes. Lo que se quita se va con sus vínculos y con sus vistas colocadas.",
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

        // ------------------------------------------------------------------ revisión única: los tramos, el retroceso y el entero

        // Un rack nuevo con su F1 partido en dos tramos medidos con su nivel más ancho, N4 (3 tarimas; los demás tienen 2): al tramo que se
        // calcula le quedan 0.6 in. Quitar N4 estrecha el frente y el tramo deja de caber.
        private static SelectivePalletDesign SplitByItsWidestLevel()
        {
            var draft = Draft();
            var design = draft.Design;
            design.Bays[0].Levels[3].PalletCount = 3;
            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);
            var probe = SelectiveSegmentFit.Of(system, Catalog, new[] { 0 }, 0, new[] { 10.0 }, 2);
            design.Bays[0].Segments.Clear();
            design.Bays[0].Segments.Add(new SelectiveSegment { Length = probe.Width - probe.PostOverhead - 0.6, Loaded = true });
            design.Bays[0].Segments.Add(new SelectiveSegment { Loaded = true });
            Assert.Equal(0.6, FitOf(design, Catalog).Entries.Single().Result.Remainder, 6);
            return design;
        }

        [Fact]
        public void ACountThatNarrowsASplitFrontIsRefusedByTheCommitAsTheWindowRefusesIt()
        {
            // Only the levels of F1 follow N (no other link puts the rack in the guard): N = 3 takes N4 away and F1 stops fitting. The window
            // refuses that number; a change of variables refuses it too, and writes nothing (ADR-0060 §4).
            var design = SplitByItsWidestLevel();
            var rack = Rack(design, RackA, ("selective.front.levels@1.1", N));
            var register = Register(4.0);
            var result = ProjectVariablesBatch.Plan(Read(register), new[] { View(rack) },
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(N, false, "N", "3") }, Array.Empty<string>()), Context);
            Assert.True(result.IsSuccess, string.Join(" | ", result.Errors.Select(error => error.Text)));

            var preparation = RegistryCommit.Prepare(result.Plan, Read(register), new[] { View(rack) }, Catalog);

            Assert.True(preparation.IsBlocked);
            Assert.StartsWith(RackReasonText.Subject(RackA, rack.Name) + " no admite el cambio de variables: con la estructura que le daría (F1 pasa de "
                              + "4 niveles a 3 niveles), el medio frente de F1 dejaría de caber. ", preparation.Error);
            Assert.EndsWith(" No se escribió nada: ajusta antes sus tramos.", preparation.Error);

            // The same rack with N = 5 grows a level (a copy of N4): F1 keeps its width and the commit passes.
            var grows = ProjectVariablesBatch.Plan(Read(register), new[] { View(rack) },
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(N, false, "N", "5") }, Array.Empty<string>()), Context);
            Assert.True(grows.IsSuccess, string.Join(" | ", grows.Errors.Select(error => error.Text)));
            var passes = RegistryCommit.Prepare(grows.Plan, Read(register), new[] { View(rack) }, Catalog);
            Assert.False(passes.IsBlocked, passes.Error);
        }

        [Fact]
        public void AStructureThatChangesWithAnotherInputNamesBoth()
        {
            // Re-revisión, 5: the peralte grows by 1 in (the tramo stops fitting) and N grows a level (that alone would fit): the refusal names
            // the peralte and the structure, not only the structure.
            var design = SplitByItsWidestLevel();
            var peralte = design.PostPeralte;
            var rack = Rack(design, RackA, ("selective.front.levels@1.1", N), (PeralteToken, X));
            var register = Register(4.0, peralte);
            var rows = new[]
            {
                new ProjectVariableDraftRow(X, false, "Peralte", (peralte + 1.0).ToString(System.Globalization.CultureInfo.InvariantCulture)),
                new ProjectVariableDraftRow(N, false, "N", "5"),
            };
            var result = ProjectVariablesBatch.Plan(Read(register), new[] { View(rack) }, new ProjectVariablesBatchRequest(rows, Array.Empty<string>()), Context);
            Assert.True(result.IsSuccess, string.Join(" | ", result.Errors.Select(error => error.Text)));

            var preparation = RegistryCommit.Prepare(result.Plan, Read(register), new[] { View(rack) }, Catalog);

            Assert.True(preparation.IsBlocked);
            Assert.StartsWith(RackReasonText.Subject(RackA, rack.Name) + " no admite el cambio de variables: con el peralte del poste y la estructura que le "
                              + "daría (F1 pasa de 4 niveles a 5 niveles), el medio frente de F1 dejaría de caber, porque cada poste intermedio ocupa más "
                              + "con más peralte. ", preparation.Error);
        }

        [Fact]
        public void ACountRefusedAfterTheRecompositionPutsTheWholeDraftBack()
        {
            // The draft of the window: the guard refuses N4 leaving, and everything comes back as it was, with the fondo in view.
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.LoadFrom(SplitByItsWidestLevel(), new Dictionary<PropertyId, LinkedPropertyEditState>(), "S"), draft.LastError);
            Assert.Null(draft.SetFondoCount(2).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            draft.SetFondoScope(1);
            var levels = PropertyId.Parse("selective.front.levels@1.1");
            var before = new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(draft.Design, RackA, "S"));

            var edit = draft.SetLinkedSource(new[] { levels }, LinkedPropertyEditState.Reference(4.0, VariableId.Parse(N)), 3.0);

            Assert.NotNull(edit.Error);
            // The second fondo is a copy of the first, and the fronts of a rack of several fondos are as wide as those of its master.
            Assert.StartsWith("No se aplicó el número de niveles de F1 del fondo 1 de 3: los medios frentes de F1 del fondo 1 y F1 del fondo 2 "
                              + "dejarían de caber.", edit.Error);
            Assert.Equal(4, draft.LevelCount(0, 0));
            Assert.False(draft.IsLinked(levels));
            Assert.Equal(1, draft.FondoScope);
            Assert.Equal(before, new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(draft.Design, RackA, "S")));

            // A count out of its domain is refused before anything moves (the rollback after the recomposition, for fondos, is the next test).
            Assert.NotNull(draft.SetLinkedSource(SelectiveCountProperties.Fondos, LinkedPropertyEditState.Reference(2.0, VariableId.Parse(N)), 5.0).Error);
            Assert.Equal(1, draft.FondoScope);
        }

        // Un rack de 2 fondos cuyo F1 del fondo 2 tiene su N4 con 3 tarimas, y cuyo F1 del fondo 1 está partido con lo que ese ancho le deja:
        // al tramo que se calcula le quedan 0.6 in. El fondo 2 ensancha el frente de los dos; quitarlo lo estrecha.
        private static SelectivePalletDesign SplitByTheWidestFondo()
        {
            var draft = Draft(fondos: 2);
            Assert.Null(draft.WithinScope(1, () => draft.SetFrontCount(3)).Error); // the longest fondo is the master
            Assert.True(draft.Recompose(), draft.LastError);
            var design = draft.Design;
            SelectivePlaces.Bay(design, SelectivePlace.Front(1, 0)).Levels[3].PalletCount = 3;
            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);
            var probe = SelectiveSegmentFit.Of(system, Catalog, new[] { 0 }, 0, new[] { 10.0 }, 2);
            var bay = SelectivePlaces.Bay(design, SelectivePlace.Front(0, 0));
            bay.Segments.Clear();
            bay.Segments.Add(new SelectiveSegment { Length = probe.Width - probe.PostOverhead - 0.6, Loaded = true });
            bay.Segments.Add(new SelectiveSegment { Loaded = true });
            Assert.Equal(0.6, FitOf(design, Catalog).Entries.Single(entry => entry.Key == new SelectiveSplitKey(0, 0)).Result.Remainder, 6);
            return design;
        }

        [Fact]
        public void ACountOfFondosRefusedAfterTheRecompositionGivesBackTheFondoInView()
        {
            // Re-revisión, 3: the count of fondos leaves the fondo in view, and the guard refuses it after recomposing; the fondo comes back.
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.LoadFrom(SplitByTheWidestFondo(), new Dictionary<PropertyId, LinkedPropertyEditState>(), "S"), draft.LastError);
            Assert.True(draft.Recompose(), draft.LastError);
            draft.SetFondoScope(1);
            var before = new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(draft.Design, RackA, "S"));

            var edit = draft.SetLinkedSource(SelectiveCountProperties.Fondos, LinkedPropertyEditState.Reference(2.0, VariableId.Parse(N)), 1.0);

            Assert.StartsWith("No se aplicó el número de fondos de 1: el medio frente de F1 dejaría de caber.", edit.Error);
            Assert.Equal(2, draft.FondoCount);
            Assert.Equal(1, draft.FondoScope); // SetFondoCount(1) had taken it off the fondo that left
            Assert.False(draft.IsLinked(SelectiveCountProperties.Fondos));
            Assert.Equal(before, new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(draft.Design, RackA, "S")));
        }

        [Fact]
        public void AFormulaOfLengthsThatGivesAWholeNumberByAHairIsThatNumber()
        {
            // 1219.2 mm / 24 in = 2.0000000000000004 with doubles; the page shows 2, and a count takes 2 (ADR-0060 §3: «=LARGO/ANCHO»).
            var value = 1219.2 / 25.4 / 24.0;
            Assert.NotEqual(2.0, value);
            Assert.True(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.WholeAtLeast1, value));
            Assert.True(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.FondoCount, value));
            Assert.False(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.WholeAtLeast1, 2.001));
            Assert.False(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.FondoCount, double.NaN));

            // Re-revisión, 2: its bounds are those of that whole number. (0.7 + 0.1) / 0.8 = 0.9999999999999999 is 1, and 4.0000000000000001 fondos are 4.
            var one = (0.7 + 0.1) / 0.8;
            Assert.True(one < 1.0);
            Assert.True(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.WholeAtLeast1, one));
            Assert.True(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.FondoCount, one));
            Assert.True(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.FondoCount, 4.0 + 4e-9));
            Assert.False(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.FondoCount, 5.0 - 4e-9));
            Assert.False(LinkedPropertyDomains.Accepts(LinkedPropertyDomain.WholeAtLeast1, 4e-9));

            var resolution = Resolve(Rack(Draft().Design, RackA, (Fronts1, N)), value);
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Equal(2, resolution.Design.Bays.Count);
        }
    }
}
