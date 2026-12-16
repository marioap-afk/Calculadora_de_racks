using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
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
    /// I-74 Lote 13: the peralte of the larguero of each cell links a variable of length. Like the list by hand, its larguero must admit it in
    /// the catalog and its back larguero hold with it: what does not is refused, by the window and by the variable. While a variable governs
    /// it, the list «Peralte del larguero» does not write it, and the list «Larguero» keeps it.
    /// </summary>
    public class LinkedBeamPeralteTests
    {
        /// <summary>A larguero that admits the peraltes from 3 to 6 in, as the one of a new rack.</summary>
        private const string Back = "LARGUERO_ESCALON_CON_ANGULO_3_REMACHES";

        /// <summary>A larguero with only a peralte of 1.9 in.</summary>
        private const string Tube = "LARGUERO_TUBO_1_9_3_REMACHES";

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        private static SelectivePalletDesign NewRack()
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            if (draft.Design == null) Assert.True(draft.Recompose(), draft.LastError);
            return draft.Design;
        }

        private static PropertyId PeralteOf(int front, int level) => SelectivePlace.Cell(0, front, level).Of(SelectiveElementMeasures.BeamPeralte);

        private static PropertyId FrontOf(int front, int level) => SelectivePlace.Cell(0, front, level).Of(SelectiveChoiceProperties.Beam);

        private static SelectiveLinkedPropertyDescriptor Row(PropertyId property)
        {
            Assert.True(Context.Properties.TryGetDescriptor(property, out var row), property.ToString());
            return row;
        }

        private static ProjectVariablesDocument Register(double peralte)
            => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(H, "P", peralte));

        private static SelectiveDraftEditor Draft(SelectivePalletDesign design)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.LoadFrom(design, new Dictionary<PropertyId, LinkedPropertyEditState>(), "Selectivo A"), draft.LastError);
            Assert.True(draft.Recompose(), draft.LastError);
            return draft;
        }

        private static readonly SelectiveMatrixPosition[] Cell01 = { new SelectiveMatrixPosition(0, 1) };

        // ------------------------------------------------------------------ the peralte

        [Fact]
        public void APeralteIsNamedByItsCellAndIsALength()
        {
            Assert.Equal("selective.cell.beamPeralte@1.1.2", PeralteOf(0, 1).Value);
            Assert.Equal(VariableType.Length, Row(PeralteOf(0, 1)).VariableType);
            Assert.Equal(LinkedPropertyDomain.Positive, Row(PeralteOf(0, 1)).Domain);
            Assert.Null(Row(PeralteOf(0, 1)).Fit);
            Assert.StartsWith("Peralte del larguero de ", Row(PeralteOf(0, 1)).Text.Title);
            Assert.False(Context.Properties.TryGetDescriptor(SelectiveElementMeasures.BeamPeralte, out _));
        }

        [Fact]
        public void AVariableGivesThePeralteOfTheLargueroOfItsCell()
        {
            var design = NewRack();
            var others = design.Bays[0].Levels[2].BeamPeralte;
            var rack = Rack(design, RackA, (PeralteOf(0, 1).Value, H));

            var resolution = new SelectiveEffectiveDesignResolver().Resolve(rack, Register(5.5), Context);
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Equal(5.5, resolution.Design.Bays[0].Levels[1].BeamPeralte);
            Assert.Equal(others, resolution.Design.Bays[0].Levels[2].BeamPeralte); // the others keep theirs

            var open = SelectiveEditorOpen.Resolve(rack, Read(Register(5.5)), Context);
            Assert.True(open.IsOpen, open.Error);
            Assert.Equal(5.5, open.Design.Bays[0].Levels[1].BeamPeralte);
            Assert.True(open.LinkedPropertyStates[PeralteOf(0, 1)].IsReference);
        }

        [Fact]
        public void APeralteTheLargueroDoesNotAdmitIsRefusedByItsVariable()
        {
            var design = NewRack();
            var beam = design.Bays[0].Levels[1].BeamId;
            var rack = Rack(design, RackA, (PeralteOf(0, 1).Value, H));

            var refused = new SelectiveEffectiveDesignResolver().Resolve(rack, Register(7.0), Context);
            Assert.False(refused.IsSuccess);
            Assert.Contains("«" + Row(PeralteOf(0, 1)).Text.Title + "»: el larguero «" + beam + "» no admite un peralte de 7 in en el catálogo", refused.Error);

            // Linked with one it admits, and then the variable asks for one it does not: the change of the variables refuses it.
            var plan = ProjectVariablesBatch.Plan(Read(Register(5.0)), new[] { View(rack) },
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(H, false, "P", "7") }, System.Array.Empty<string>()), Context);
            var blocked = !plan.IsSuccess
                          || RegistryCommit.PrepareWith(plan.Plan, Read(Register(5.0)), new[] { View(rack) }, Context).IsBlocked;
            Assert.True(blocked);
        }

        [Fact]
        public void APeralteTheBackLargueroDoesNotHoldWithIsRefused()
        {
            // A catalog where the back larguero admits only 3 and 4 in: a peralte of 3.5 in goes with the front one, not with the back one.
            var narrow = Narrow(Back, "3;4");
            var design = NewRack();
            design.Bays[0].Levels[1].BackBeamId = Back;
            var rack = Rack(design, RackA, (PeralteOf(0, 1).Value, H));

            var refused = new SelectiveEffectiveDesignResolver().Resolve(rack, Register(3.5), SelectiveLinkedContext.Of(narrow));
            Assert.False(refused.IsSuccess);
            Assert.Contains("«" + Row(PeralteOf(0, 1)).Text.Title + "»: el larguero trasero «" + Back + "» no admite un peralte de 3.5 in", refused.Error);

            var held = new SelectiveEffectiveDesignResolver().Resolve(rack, Register(4.0), SelectiveLinkedContext.Of(narrow));
            Assert.True(held.IsSuccess, held.Error);
        }

        [Fact]
        public void ALargueroOfAVariableIsJudgedWithThePeralteOfAnother()
        {
            // The larguero is written before its peralte (the order of their tokens), and takes the first peralte it admits; the peralte of its
            // variable is written after, and judged against it.
            var rack = Rack(NewRack(), RackA, (FrontOf(0, 1).Value, X), (PeralteOf(0, 1).Value, H));
            ProjectVariablesDocument Both(string beam) => G9ContractTestSupport.Registry(
                LinkedChoiceTests.ChoiceJson(X, "L", VariableType.ChoiceBeam, beam), G9ContractTestSupport.Literal(H, "P", 5.0));

            var held = new SelectiveEffectiveDesignResolver().Resolve(rack, Both(Back), Context);
            Assert.True(held.IsSuccess, held.Error);
            Assert.Equal(Back, held.Design.Bays[0].Levels[1].BeamId);
            Assert.Equal(5.0, held.Design.Bays[0].Levels[1].BeamPeralte);

            var refused = new SelectiveEffectiveDesignResolver().Resolve(rack, Both(Tube), Context);
            Assert.False(refused.IsSuccess);
            Assert.Contains("el larguero «" + Tube + "» no admite un peralte de 5 in", refused.Error);
        }

        // ------------------------------------------------------------------ the draft

        [Fact]
        public void TheDraftWritesThePeralteItLinksAndItsListDoesNotWriteItByHand()
        {
            var draft = Draft(NewRack());
            Assert.Null(draft.SetLinkedSource(new[] { PeralteOf(0, 1) }, LinkedPropertyEditState.Reference(5.5, VariableId.Parse(H)), 5.5).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(5.5, draft.Cell(0, 0, 1).BeamPeralte);
            Assert.Equal(5.5, draft.Design.Bays[0].Levels[1].BeamPeralte);
            Assert.True(draft.LinkedPropertyFinalStates[PeralteOf(0, 1)].IsReference);

            Assert.Equal(1, draft.GovernedPeraltes(Cell01));
            Assert.Equal(SelectiveDraftEditor.PeralteLinkedText(1), draft.SetBeamPeralte(Cell01, 4.0).Error);
            Assert.Equal(5.5, draft.Cell(0, 0, 1).BeamPeralte);

            // Unlinked, the list writes it again.
            Assert.Null(draft.Unlink(new[] { PeralteOf(0, 1) }).Error);
            Assert.Null(draft.SetBeamPeralte(Cell01, 4.0).Error);
            Assert.Equal(4.0, draft.Cell(0, 0, 1).BeamPeralte);
        }

        [Fact]
        public void TheDraftRefusesAPeralteTheLargueroDoesNotAdmit()
        {
            var draft = Draft(NewRack());
            var before = draft.Cell(0, 0, 1).BeamPeralte;
            var refused = draft.SetLinkedSource(new[] { PeralteOf(0, 1) }, LinkedPropertyEditState.Literal(7.0), 7.0);
            Assert.Contains("no admite un peralte de 7 in en el catálogo", refused.Error);
            Assert.Equal(before, draft.Cell(0, 0, 1).BeamPeralte);
        }

        [Fact]
        public void TheListLargueroKeepsALinkedPeralteAndRefusesALargueroThatDoesNotAdmitIt()
        {
            var draft = Draft(NewRack());
            Assert.Null(draft.SetLinkedSource(new[] { PeralteOf(0, 1) }, LinkedPropertyEditState.Reference(5.5, VariableId.Parse(H)), 5.5).Error);
            var front = draft.Cell(0, 0, 1).BeamId;

            var refused = draft.SetBeam(Cell01, Tube);
            Assert.True(refused.Refused);
            Assert.Equal(SelectiveDraftEditor.LinkedPeralteText(Tube, 5.5), refused.Error);
            Assert.Equal(front, draft.Cell(0, 0, 1).BeamId);

            Assert.Null(draft.SetBeam(Cell01, Back).Error); // one that admits it: the peralte stays
            Assert.Equal(Back, draft.Cell(0, 0, 1).BeamId);
            Assert.Equal(5.5, draft.Cell(0, 0, 1).BeamPeralte);
            Assert.True(draft.Recompose(), draft.LastError);
        }

        [Fact]
        public void TheWindowLinksALargueroOnlyIfItAdmitsTheLinkedPeralteOfItsCell()
        {
            var draft = Draft(NewRack());
            Assert.Null(draft.SetLinkedSource(new[] { PeralteOf(0, 1) }, LinkedPropertyEditState.Reference(5.5, VariableId.Parse(H)), 5.5).Error);
            var front = draft.Cell(0, 0, 1).BeamId;

            var refused = draft.SetLinkedSource(new[] { FrontOf(0, 1) }, LinkedPropertyEditState.Reference(ChoiceCodes.Of(Tube), VariableId.Parse(X)), ChoiceCodes.Of(Tube));
            Assert.Contains("el larguero «" + Tube + "» no admite un peralte de 5.5 in", refused.Error);
            Assert.Equal(front, draft.Cell(0, 0, 1).BeamId);

            Assert.Null(draft.SetLinkedSource(new[] { FrontOf(0, 1) }, LinkedPropertyEditState.Reference(ChoiceCodes.Of(Back), VariableId.Parse(X)), ChoiceCodes.Of(Back)).Error);
            Assert.Equal(Back, draft.Cell(0, 0, 1).BeamId);
            Assert.Equal(5.5, draft.Cell(0, 0, 1).BeamPeralte);
            Assert.True(draft.Recompose(), draft.LastError);
        }

        [Fact]
        public void APeralteThatLeavesWithItsCellTakesItsLink()
        {
            var design = NewRack();
            var levels = design.Bays[0].Levels.Count;
            var rack = Rack(design, RackA, (PeralteOf(0, levels - 1).Value, X), ("selective.front.levels@1.1", H));
            var registry = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "P", 5.0), LinkedNumberTests.NumberJson(H, "N", levels - 1));

            var resolution = new SelectiveEffectiveDesignResolver().Resolve(rack, registry, Context);
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Equal(levels - 1, resolution.Design.Bays[0].Levels.Count);
            var next = SelectiveStructureCounts.Follow(rack, resolution.Design, Context);
            Assert.Equal(new[] { "selective.front.levels@1.1" }, next.PropertyValues.Keys);
        }

        // ------------------------------------------------------------------ revisión independiente

        [Fact]
        public void ARepairedPeralteGovernsAgainWithOneItsLargueroAdmits()
        {
            // Hallazgo 1. The document keeps the peralte from before its variable (4 in), and meanwhile the larguero of its cell changed by
            // hand to one that admits only 6 in. The variable is gone; repaired, the peralte governs again with one its larguero admits.
            var design = NewRack();
            var at = SelectivePlace.Cell(0, 0, 1);
            var beam = SelectivePlaces.Cell(design, at).BeamId;
            var narrow = SelectiveLinkedContext.Of(Narrow(beam, "6"));
            var authored = Rack(design, RackA, (PeralteOf(0, 1).Value, PostPeralteCommitFixture.Missing));
            foreach (var other in authored.Bays.SelectMany(bay => bay.Levels)) other.BeamPeralte = 6.0;
            SelectivePlaces.Cell(authored, at).BeamPeralte = 4.0;

            var repaired = ProjectVariableMutationPreflight.RepairBrokenRack(Register(5.0), RackA, new[] { View(authored) }, true, narrow);
            Assert.True(repaired.IsSuccess, repaired.Error);
            var rack = Assert.Single(repaired.Plan.RackMutations);
            Assert.Equal(6.0, SelectivePlaces.Cell(rack.AuthoredOutput, at).BeamPeralte);
            Assert.Equal(6.0, SelectivePlaces.Cell(rack.EffectiveOutput, at).BeamPeralte);
        }

        [Fact]
        public void APeralteDoesNotRefuseABackLargueroTheFrontOneOfAVariableLeavesWithoutItsMensula()
        {
            // Hallazgo 2. A larguero of a variable with another ménsula leaves the back larguero of the cell drawn as the front one (Lote 12,
            // §5); a peralte of a variable that both admit does not turn that into a refusal of the peralte.
            const string round = "LARGUERO_ESCALON_TROQUEL_REDONDO"; // 3 to 6 in, another ménsula
            var design = NewRack();
            design.Bays[0].Levels[1].BackBeamId = Back;
            ProjectVariablesDocument Variables(bool peralte) => peralte
                ? G9ContractTestSupport.Registry(LinkedChoiceTests.ChoiceJson(X, "L", VariableType.ChoiceBeam, round), G9ContractTestSupport.Literal(H, "P", 5.0))
                : G9ContractTestSupport.Registry(LinkedChoiceTests.ChoiceJson(X, "L", VariableType.ChoiceBeam, round));

            var withoutPeralte = new SelectiveEffectiveDesignResolver().Resolve(Rack(design, RackA, (FrontOf(0, 1).Value, X)), Variables(false), Context);
            Assert.True(withoutPeralte.IsSuccess, withoutPeralte.Error);
            var withPeralte = new SelectiveEffectiveDesignResolver().Resolve(
                Rack(design, RackA, (FrontOf(0, 1).Value, X), (PeralteOf(0, 1).Value, H)), Variables(true), Context);
            Assert.True(withPeralte.IsSuccess, withPeralte.Error);
            Assert.Equal(5.0, withPeralte.Design.Bays[0].Levels[1].BeamPeralte);
        }

        [Fact]
        public void TheTypeOfCabeceraLeavesACellWhosePeralteItsLargueroWouldNotAdmit()
        {
            // Hallazgo 3. A catalog where the larguero that bolts admits only 3 in: a cell whose peralte a variable governs at 5.5 in keeps
            // its larguero; the others take the one that bolts.
            var narrow = Narrow(SelectiveStructuralBeams.DefaultBeamId, "3");
            var draft = SelectiveDraftEditor.CreateNew(narrow);
            Assert.True(draft.Recompose(), draft.LastError);
            var formed = draft.Cell(0, 0, 1).BeamId;
            Assert.Null(draft.SetLinkedSource(new[] { PeralteOf(0, 1) }, LinkedPropertyEditState.Reference(5.5, VariableId.Parse(H)), 5.5).Error);

            var structural = RackHeaderPosts.For(narrow, RackCad.Domain.RackFrames.FrameConstruction.StructuralBolted).First();
            Assert.Null(draft.ChangeHeaderType(RackCad.Domain.RackFrames.FrameConstruction.StructuralBolted, structural, new RackHeaderTypeMemory(), out _).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal((formed, 5.5), (draft.Cell(0, 0, 1).BeamId, draft.Cell(0, 0, 1).BeamPeralte));
            Assert.Equal(SelectiveStructuralBeams.DefaultBeamId, draft.Cell(0, 0, 2).BeamId?.Trim());
            Assert.True(draft.Recompose(), draft.LastError);
        }

        [Fact]
        public void ARefusalOfALargueroNamesThePeralteItsVariableGives()
        {
            // Hallazgo 4. With a back larguero of its own and the peralte linked at 5.5 in, a larguero of a variable that does not admit
            // 5.5 in is refused for that peralte, not for the first one it would have taken (1.9 in, which the back one does not admit).
            var design = NewRack();
            design.Bays[0].Levels[1].BackBeamId = Back;
            var draft = Draft(design);
            Assert.Null(draft.SetLinkedSource(new[] { PeralteOf(0, 1) }, LinkedPropertyEditState.Reference(5.5, VariableId.Parse(H)), 5.5).Error);
            var refused = draft.SetLinkedSource(new[] { FrontOf(0, 1) }, LinkedPropertyEditState.Reference(ChoiceCodes.Of(Tube), VariableId.Parse(X)), ChoiceCodes.Of(Tube));
            Assert.Contains("no admite un peralte de 5.5 in", refused.Error);
            Assert.DoesNotContain("1.9", refused.Error);
        }

        // A copy of the catalog where «beam» admits only «peraltes».
        private static RackCatalog Narrow(string beam, string peraltes)
        {
            var copy = (RackCatalog)typeof(object).GetMethod("MemberwiseClone", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(Catalog, null);
            copy.BeamProfiles = Catalog.BeamProfiles.Select(entry =>
            {
                if (entry?.Id != beam) return entry;
                var narrowed = JsonSerializer.Deserialize<BeamProfileCatalogEntry>(JsonSerializer.Serialize(entry));
                narrowed.Peraltes = peraltes;
                return narrowed;
            }).ToList();
            return copy;
        }
    }
}
