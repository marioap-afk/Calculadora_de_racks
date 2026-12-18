using System.Collections.Generic;
using System.Linq;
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
    /// I-74 Lote 12: the back larguero of each cell (I-75) links a variable of the list «Larguero». It names the one the cell draws on the back
    /// posts; the front one itself keeps none of its own. Like the list by hand, it must hold with the front larguero of its cell and the
    /// peralte: what does not is refused, by the window and by the variable. The front and the back larguero of a cell are not linked at once.
    /// </summary>
    public class LinkedBackBeamTests
    {
        /// <summary>A back larguero that holds with the front one of a new rack (the one of the tests of I-75).</summary>
        private const string Back = "LARGUERO_ESCALON_CON_ANGULO_3_REMACHES";

        /// <summary>A larguero with only a peralte of 1.9 in: as a back one, it does not hold with the peralte of a new rack.</summary>
        private const string Tube = "LARGUERO_TUBO_1_9_3_REMACHES";

        private static RackCad.Application.Catalogs.RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        private static SelectivePalletDesign NewRack()
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            if (draft.Design == null) Assert.True(draft.Recompose(), draft.LastError);
            return draft.Design;
        }

        private static PropertyId BackOf(int front, int level) => SelectivePlace.Cell(0, front, level).Of(SelectiveChoiceProperties.BackBeam);

        private static PropertyId FrontOf(int front, int level) => SelectivePlace.Cell(0, front, level).Of(SelectiveChoiceProperties.Beam);

        private static SelectiveLinkedPropertyDescriptor Row(PropertyId property)
        {
            Assert.True(Context.Properties.TryGetDescriptor(property, out var row), property.ToString());
            return row;
        }

        private static ProjectVariablesDocument Register(string beam)
            => G9ContractTestSupport.Registry(LinkedChoiceTests.ChoiceJson(H, "L", VariableType.ChoiceBeam, beam));

        private static SelectiveDraftEditor Draft(SelectivePalletDesign design)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.LoadFrom(design, new Dictionary<PropertyId, LinkedPropertyEditState>(), "Selectivo A"), draft.LastError);
            Assert.True(draft.Recompose(), draft.LastError);
            return draft;
        }

        // ------------------------------------------------------------------ the back larguero

        [Fact]
        public void ABackLargueroIsNamedByItsCellAndIsAChoiceOfTheListLarguero()
        {
            Assert.Equal("selective.cell.backBeam@1.1.2", BackOf(0, 1).Value);
            Assert.Equal(VariableType.ChoiceBeam, Row(BackOf(0, 1)).VariableType);
            Assert.Equal(LinkedPropertyDomain.Choice, Row(BackOf(0, 1)).Domain);
            Assert.Null(Row(BackOf(0, 1)).Fit);
            Assert.StartsWith("Larguero trasero de ", Row(BackOf(0, 1)).Text.Title);
            Assert.EndsWith(SelectivePlace.Cell(0, 0, 1).Name, Row(BackOf(0, 1)).Text.Title);
            Assert.False(Context.Properties.TryGetDescriptor(SelectiveChoiceProperties.BackBeam, out _));
        }

        [Fact]
        public void AVariableGivesTheBackLargueroAndTheFrontOneKeepsNoneOfItsOwn()
        {
            var design = NewRack();
            var front = design.Bays[0].Levels[1].BeamId;
            var rack = Rack(design, RackA, (BackOf(0, 1).Value, H));

            var back = new SelectiveEffectiveDesignResolver().Resolve(rack, Register(Back), Context);
            Assert.True(back.IsSuccess, back.Error);
            Assert.Equal(Back, back.Design.Bays[0].Levels[1].BackBeamId);
            Assert.Null(back.Design.Bays[0].Levels[2].BackBeamId); // the others keep theirs
            Assert.Equal(front, back.Design.Bays[0].Levels[1].BeamId); // the front one does not move

            var same = new SelectiveEffectiveDesignResolver().Resolve(rack, Register(front), Context);
            Assert.True(same.IsSuccess, same.Error);
            Assert.Null(same.Design.Bays[0].Levels[1].BackBeamId);
        }

        [Fact]
        public void ARackOfTheDrawingOpensWithWhatTheVariableOfItsBackLargueroSays()
        {
            var open = SelectiveEditorOpen.Resolve(Rack(NewRack(), RackA, (BackOf(0, 1).Value, H)), Read(Register(Back)), Context);

            Assert.True(open.IsOpen, open.Error);
            Assert.Equal(Back, open.Design.Bays[0].Levels[1].BackBeamId);
            Assert.True(open.LinkedPropertyStates[BackOf(0, 1)].IsReference);
        }

        [Fact]
        public void ABackLargueroThatDoesNotHoldWithTheFrontOneIsRefusedByItsVariable()
        {
            var rack = Rack(NewRack(), RackA, (BackOf(0, 1).Value, H));

            var refused = new SelectiveEffectiveDesignResolver().Resolve(rack, Register(Tube), Context);
            Assert.False(refused.IsSuccess);
            Assert.Contains("«" + Row(BackOf(0, 1)).Text.Title + "»: el larguero trasero «" + Tube + "» no admite un peralte de", refused.Error);

            // Linked with one that holds, and then the variable asks for one that does not: the change of the variables refuses it.
            var plan = ProjectVariablesBatch.Plan(Read(Register(Back)), new[] { View(rack) },
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(H, false, "L", Tube) }, System.Array.Empty<string>()), Context);
            var blocked = !plan.IsSuccess
                          || RegistryCommit.PrepareWith(plan.Plan, Read(Register(Back)), new[] { View(rack) }, Context).IsBlocked;
            Assert.True(blocked);
        }

        [Fact]
        public void TheWindowLinksAFrontLargueroOnlyIfItHoldsTheBackOneOfItsCell()
        {
            // The back one is the cell's own: the larguero of 1.9 in would take its peralte, and the back one does not admit it. By hand the
            // list refuses the same, and so does its variable in the window.
            var design = NewRack();
            design.Bays[0].Levels[1].BackBeamId = Back;
            var draft = Draft(design);
            var refused = draft.SetLinkedSource(new[] { FrontOf(0, 1) }, LinkedPropertyEditState.Reference(ChoiceCodes.Of(Tube), VariableId.Parse(H)), ChoiceCodes.Of(Tube));
            Assert.Contains("el larguero trasero «" + Back + "» no admite un peralte de 1.9 in", refused.Error);
            Assert.NotEqual(Tube, draft.Cell(0, 0, 1).BeamId);
        }

        [Fact]
        public void TheFrontAndTheBackLargueroOfACellAreNotLinkedAtOnce()
        {
            // Revisión independiente del Lote 12: the front one kept in the rack is the one it had before its variable, so the back one could not
            // be judged against it. The window does not link both, and a rack that has both does not resolve.
            var rack = Rack(NewRack(), RackA, (FrontOf(0, 1).Value, H), (BackOf(0, 1).Value, H));
            var resolution = new SelectiveEffectiveDesignResolver().Resolve(rack, Register(Tube), Context);
            Assert.False(resolution.IsSuccess);
            Assert.Contains("«" + Row(BackOf(0, 1)).Text.Title + "»: no se vincula mientras una variable gobierna el larguero de adelante de esa celda", resolution.Error);

            var draft = Draft(NewRack());
            var link = LinkedPropertyEditState.Reference(ChoiceCodes.Of(Back), VariableId.Parse(H));
            Assert.Null(draft.SetLinkedSource(new[] { BackOf(0, 1) }, link, ChoiceCodes.Of(Back)).Error);
            var front = draft.Cell(0, 0, 1).BeamId;
            var refused = draft.SetLinkedSource(new[] { FrontOf(0, 1) }, LinkedPropertyEditState.Reference(ChoiceCodes.Of(front), VariableId.Parse(X)), ChoiceCodes.Of(front));
            Assert.Contains("no se vincula mientras una variable gobierna el larguero trasero de esa celda", refused.Error);
        }

        [Fact]
        public void ABackLargueroOfAVariableEqualToTheFrontOneIsKeptAndJudgedWhenTheFrontOneChangesByHand()
        {
            // Revisión independiente del Lote 12: the list «Larguero» by hand does not clear a back larguero its variable governs, and a front
            // one it does not hold with is refused there, not later.
            var draft = Draft(NewRack());
            var front = draft.Cell(0, 0, 1).BeamId;
            Assert.Null(draft.SetLinkedSource(new[] { BackOf(0, 1) }, LinkedPropertyEditState.Reference(ChoiceCodes.Of(front), VariableId.Parse(H)), ChoiceCodes.Of(front)).Error);
            Assert.Equal(front, draft.Cell(0, 0, 1).BackBeamId);

            var cells = new[] { new SelectiveMatrixPosition(0, 1) };
            var refused = draft.SetBeam(cells, Tube);
            Assert.True(refused.Refused);
            Assert.Contains("trasero", refused.Error);
            Assert.Equal(front, draft.Cell(0, 0, 1).BeamId);
            Assert.Null(draft.SetBeam(cells, Back).Error); // one it holds with
            Assert.Equal(front, draft.Cell(0, 0, 1).BackBeamId);
            Assert.Null(draft.SetBeam(cells, front).Error); // the same as the back one: still what its variable says
            Assert.Equal(front, draft.Cell(0, 0, 1).BackBeamId);
            Assert.True(draft.Recompose(), draft.LastError);
        }

        [Fact]
        public void ALinkedBackLargueroIsJudgedAgainstTheFrontOneOfTheRack()
        {
            // The back one is written before the front one (the order of their tokens): it is kept as its variable says and judged at the end.
            var design = NewRack();
            var rack = Rack(design, RackA, (BackOf(0, 1).Value, H));
            var same = new SelectiveEffectiveDesignResolver().Resolve(rack, Register(design.Bays[0].Levels[1].BeamId), Context);
            Assert.True(same.IsSuccess, same.Error);
            var cell = same.Design.Bays[0].Levels[1];
            Assert.Equal(cell.BeamId, SelectiveBackBeam.Effective(Catalog, cell.BackBeamId, cell.BeamId, cell.BeamPeralte));
        }

        // ------------------------------------------------------------------ the draft

        [Fact]
        public void TheDraftWritesTheBackLargueroItLinksAndItsListDoesNotWriteItByHand()
        {
            var draft = Draft(NewRack());
            var cells = new[] { new SelectiveMatrixPosition(0, 1) };
            Assert.Null(draft.SetLinkedSource(new[] { BackOf(0, 1) }, LinkedPropertyEditState.Reference(ChoiceCodes.Of(Back), VariableId.Parse(H)), ChoiceCodes.Of(Back)).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(Back, draft.Cell(0, 0, 1).BackBeamId);
            Assert.Equal(Back, draft.Design.Bays[0].Levels[1].BackBeamId);
            Assert.True(draft.LinkedPropertyFinalStates[BackOf(0, 1)].IsReference);

            Assert.Equal(1, draft.GovernedBackBeams(cells));
            Assert.Equal(SelectiveDraftEditor.BackBeamLinkedText(1), draft.SetBackBeam(cells, null).Error);
            Assert.Equal(Back, draft.Cell(0, 0, 1).BackBeamId);

            // Unlinked, the list writes it again.
            Assert.Null(draft.Unlink(new[] { BackOf(0, 1) }).Error);
            Assert.Null(draft.SetBackBeam(cells, null).Error);
            Assert.Null(draft.Cell(0, 0, 1).BackBeamId);
        }

        [Fact]
        public void TheDraftRefusesABackLargueroThatDoesNotHold()
        {
            var draft = Draft(NewRack());
            var refused = draft.SetLinkedSource(new[] { BackOf(0, 1) }, LinkedPropertyEditState.Reference(ChoiceCodes.Of(Tube), VariableId.Parse(H)), ChoiceCodes.Of(Tube));
            Assert.Contains("el larguero trasero «" + Tube + "» no admite un peralte de", refused.Error);
            Assert.Null(draft.Cell(0, 0, 1).BackBeamId);
            Assert.False(draft.LinkedPropertyFinalStates.TryGetValue(BackOf(0, 1), out var state) && state.IsReference);
        }

        [Fact]
        public void ABackLargueroThatLeavesWithItsCellTakesItsLink()
        {
            // The last level leaves when a variable of number takes a level away: its back larguero leaves with it.
            var design = NewRack();
            var levels = design.Bays[0].Levels.Count;
            var rack = Rack(design, RackA, (BackOf(0, levels - 1).Value, X), ("selective.front.levels@1.1", H));
            var registry = G9ContractTestSupport.Registry(LinkedChoiceTests.ChoiceJson(X, "B", VariableType.ChoiceBeam, Back),
                LinkedNumberTests.NumberJson(H, "N", levels - 1));

            var resolution = new SelectiveEffectiveDesignResolver().Resolve(rack, registry, Context);
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Equal(levels - 1, resolution.Design.Bays[0].Levels.Count);
            var next = SelectiveStructureCounts.Follow(rack, resolution.Design, Context);
            Assert.Equal(new[] { "selective.front.levels@1.1" }, next.PropertyValues.Keys);
        }
    }
}
