using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.G8ContractTestSupport;
using Fixture = RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 03 (P-L03-45, CD-L03-74; Proposal V3 §8.2): a repair is written only when it is the one the user confirmed. The page sends
    /// each decision with its source and its cause; the command compares them with the ones it has just planned, and the commit looks at the
    /// cause again whatever the register of the plan does.
    ///
    /// <para>
    /// The racks only carry the vertical clearance, which does not enter the fit of the «medios frentes», unless the case needs another
    /// link: without any property of <see cref="SelectiveSplitFitGuard.Inputs"/> the guard of the commit does not look at them, so nothing
    /// else could refuse what these tests ask to refuse. «combined» is the same repair with a change of another variable in the batch.
    /// </para>
    /// </summary>
    public class VariablesRepairAccreditationTests
    {
        private const string RackA = Fixture.RackA;
        private const string RackB = Fixture.RackB;
        private const string Missing = Fixture.Missing;

        /// <summary>A variable of the register that no rack of the case reads: the other change of a combined batch.</summary>
        private const string Other = IdA;

        /// <summary>The variable a repaired rack keeps using.</summary>
        private const string Kept = IdB;

        private const double Frozen = 6.0;

        private const string ClearanceToken = ProjectPropertyIds.SelectiveVerticalClearanceToken;
        private const string ToleranceToken = ProjectPropertyIds.SelectivePalletToleranceToken;

        private static readonly string ChangedRepairs =
            "Los vínculos por reparar" + VariablesDoorRules.ChangedSinceRead.Replace("cambió", "cambiaron");

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(LinkedPropertyContractCases.Catalog);

        private static ProjectVariablesReadResult Read(ProjectVariablesDocument document) => ProjectVariablesReadResult.Readable(document);

        private static ProjectVariablesDocument Register(double kept = 3.0)
            => ReadRegistry(RegistryJson(
                VariableJson(Other, "Otra", LiteralDefinition(3.0)),
                VariableJson(Kept, "Holgura de tarima", LiteralDefinition(kept))));

        private static BoundExpression X(string id) => BoundExpression.Reference(SymbolId.ProjectVariable(id));

        private static BoundExpression Plus(string id, double value)
            => BoundExpression.Binary(BoundBinaryOperator.Add, X(id), BoundExpression.Number(value));

        private static SelectivePropertyValueDocument Formula(BoundExpression expression) => SelectivePropertyValueDocument.FromExpression(expression);

        private static SelectivePropertyValueDocument Linked(string id) => SelectivePropertyValueDocument.ToProjectVariable(id);

        /// <summary>A new rack of the real catalogue with each property bound to its source.</summary>
        private static SelectivePalletDesignDocument Rack(string rackId, params (string Token, SelectivePropertyValueDocument Source)[] sources)
        {
            var draft = SelectiveDraftEditor.CreateNew(LinkedPropertyContractCases.Catalog);
            Assert.True(draft.Design != null, draft.LastError);
            draft.Design.VerticalClearance = Frozen;
            var document = Fixture.Rack(draft.Design, rackId, sources.Select(source => (source.Token, Other)).ToArray());
            foreach (var (token, source) in sources) document.PropertyValues[token] = source;
            return document;
        }

        private static IReadOnlyList<ProjectVariableScanEntry> Drawing(params SelectivePalletDesignDocument[] racks)
            => racks.Select(Fixture.View).ToList();

        private static ProjectVariablesBatchRequest Request(bool combined, params string[] racks)
            => new(combined ? new[] { new ProjectVariableDraftRow(Other, false, "Otra", "4") } : Array.Empty<ProjectVariableDraftRow>(), racks);

        private static ProjectVariablesBatchResult Batch(ProjectVariablesDocument register, IReadOnlyList<ProjectVariableScanEntry> drawing,
            ProjectVariablesBatchRequest request)
        {
            var batch = ProjectVariablesBatch.Plan(Read(register), drawing, request, Context);
            Assert.True(batch.IsSuccess, string.Join(" | ", batch.Errors.Select(error => error.Text)));
            return batch;
        }

        /// <summary>What the page sends: its draft, over what it read, with the repairs the user confirmed on that read.</summary>
        private static VariablesDoorWrite Confirm(ProjectVariablesDocument register, IReadOnlyList<ProjectVariableScanEntry> read,
            ProjectVariablesBatchRequest request)
            => new(1, new SessionId(7), VariablesDoorRules.RegistryFingerprint(Read(register)), request, null, null,
                Batch(register, read, request).Plan.PlanReadSet.RepairDecisionObservations);

        /// <summary>The command: the same register, the drawing as it is now.</summary>
        private static VariablesWritePlan PlanNow(IReadOnlyList<ProjectVariableScanEntry> now, VariablesDoorWrite write)
            => VariablesDoorRules.PlanWrite(Read(Register()), now, null, write, Context);

        private static void AssertNothingIsWritten(VariablesWritePlan plan)
        {
            Assert.False(plan.CanWrite, "A refusal was expected and the plan can be written.");
            Assert.True(plan.Variables.IsEmpty);
            Assert.Equal(RegistryMutationKind.None, plan.Variables.RegistryMutation.Kind);
            Assert.Empty(plan.RedrawnRackIds);
        }

        private static void AssertTheRepairsChanged(VariablesWritePlan plan)
        {
            AssertNothingIsWritten(plan);
            Assert.Equal(ChangedRepairs, plan.Reason);
            Assert.StartsWith("Los vínculos por reparar cambiaron en el dibujo", plan.Reason);
        }

        private static RegistryCommitPreparation Commit(MutationPlan plan, ProjectVariablesDocument register, IReadOnlyList<ProjectVariableScanEntry> now)
            => RegistryCommit.Prepare(plan, Read(register), now, LinkedPropertyContractCases.Catalog);

        /// <summary>The commit of a plan that must be written, with the writes it lets through.</summary>
        private static RegistryCommitPreparation AssertWritten(VariablesWritePlan plan, IReadOnlyList<ProjectVariableScanEntry> now, bool combined)
        {
            Assert.True(plan.CanWrite, plan.Reason);
            var commit = Commit(plan.Variables, Register(), now);
            Assert.False(commit.IsBlocked, commit.Error);
            Assert.Equal(combined ? RegistryCommitOutcome.Ready : RegistryCommitOutcome.Unchanged, commit.Outcome);
            Assert.Equal(combined ? 1 : 0, commit.RegistryWrites);
            Assert.Equal(plan.Variables.RackMutations.Count, commit.RackWrites);
            return commit;
        }

        // ------------------------------------------------------------------ the plan of the batch

        [Fact]
        public void TheBatchKeepsEveryRepairDecisionOfTheRack()
        {
            var formula = Formula(Plus(Missing, 1));
            var drawing = Drawing(Rack(RackA, (ClearanceToken, Linked(Missing)), (ToleranceToken, formula)));

            var decisions = Batch(Register(), drawing, Request(false, RackA)).Plan.PlanReadSet.RepairDecisionObservations;

            Assert.Equal(new[] { ToleranceToken, ClearanceToken }, decisions.Select(decision => decision.PropertyId.Value));
            Assert.All(decisions, decision => Assert.Equal(RackA, decision.RackId));
            Assert.All(decisions, decision => Assert.Equal("MissingTarget", decision.ExpectedRepairReason.Kind));
            Assert.Same(formula, decisions[0].Source);
            Assert.Equal(Missing, decisions[1].Source.VariableId);
            Assert.Contains(Missing, decisions[1].SourceText);
        }

        // ------------------------------------------------------------------ what changed between the question and the write

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ASourceChangedToAnotherBrokenOneWithTheSameCauseWritesNothing(bool combined)
        {
            var read = Drawing(Rack(RackA, (ClearanceToken, Formula(X(Missing)))));
            var now = Drawing(Rack(RackA, (ClearanceToken, Formula(Plus(Missing, 1)))));
            var write = Confirm(Register(), read, Request(combined, RackA));

            AssertTheRepairsChanged(PlanNow(now, write));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ACauseThatChangedWritesNothing(bool combined)
        {
            // The register is pinned by its fingerprint, so only another broken source can bring another cause (D-20).
            var read = Drawing(Rack(RackA, (ClearanceToken, Formula(X(Missing)))));
            var now = Drawing(Rack(RackA, (ClearanceToken,
                Formula(BoundExpression.Binary(BoundBinaryOperator.Divide, X(Kept), BoundExpression.Number(0))))));
            var write = Confirm(Register(), read, Request(combined, RackA));
            Assert.Equal("Intrinsic",
                ProjectVariableMutationPreflight.RepairBrokenRack(Register(), RackA, now, true).Plan.PlanReadSet
                    .RepairDecisionObservations.Single().ExpectedRepairReason.Kind);

            AssertTheRepairsChanged(PlanNow(now, write));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AnotherBrokenLinkThatAppearedWritesNothing(bool combined)
        {
            var read = Drawing(Rack(RackA, (ClearanceToken, Linked(Missing))));
            var now = Drawing(Rack(RackA, (ClearanceToken, Linked(Missing)), (ToleranceToken, Linked(Missing))));
            var write = Confirm(Register(), read, Request(combined, RackA));

            AssertTheRepairsChanged(PlanNow(now, write));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AFatalLinkThatAppearedBlocksTheWholeRack(bool combined)
        {
            var read = Drawing(Rack(RackA, (ClearanceToken, Linked(Missing))));
            var now = Drawing(Rack(RackA, (ClearanceToken, Linked(Missing)), ("selective.noExiste", Linked(Kept))));
            var write = Confirm(Register(), read, Request(combined, RackA));

            AssertNothingIsWritten(PlanNow(now, write));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AHealthyLinkThatAppearedStaysInTheWrittenDocument(bool combined)
        {
            var read = Drawing(Rack(RackA, (ClearanceToken, Linked(Missing))));
            var now = Drawing(Rack(RackA, (ClearanceToken, Linked(Missing)), (ToleranceToken, Linked(Kept))));
            var write = Confirm(Register(), read, Request(combined, RackA));

            var plan = PlanNow(now, write);

            AssertWritten(plan, now, combined);
            var rack = Assert.Single(plan.Variables.RackMutations);
            Assert.Equal(new[] { ToleranceToken }, rack.AuthoredOutput.PropertyValues.Keys);
            Assert.Equal(Kept, rack.AuthoredOutput.PropertyValues[ToleranceToken].VariableId);
            Assert.Equal(3.0, rack.EffectiveOutput.PalletTolerance);
            Assert.Equal(Frozen, rack.EffectiveOutput.VerticalClearance);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void WithoutChangesTheConfirmedRepairIsWritten(bool combined)
        {
            SelectivePalletDesignDocument Drawn() => Rack(RackA, (ClearanceToken, Formula(Plus(Missing, 1))));
            var write = Confirm(Register(), Drawing(Drawn()), Request(combined, RackA));

            // The command reads the drawing again: the same source, another object.
            var now = Drawing(Drawn());
            var plan = PlanNow(now, write);

            AssertWritten(plan, now, combined);
            var rack = Assert.Single(plan.Variables.RackMutations);
            Assert.False(rack.AuthoredOutput.HasPropertyValues);
            Assert.Equal(Frozen, rack.AuthoredOutput.VerticalClearance);
        }

        [Fact]
        public void ARepairWithoutItsConfirmedSetIsRefused()
        {
            var drawing = Drawing(Rack(RackA, (ClearanceToken, Linked(Missing))));
            var write = Confirm(Register(), drawing, Request(false, RackA)) with { ConfirmedRepairs = null };

            AssertTheRepairsChanged(PlanNow(drawing, write));
        }

        // ------------------------------------------------------------------ the identity of a source

        private static SelectivePropertyValueDocument WithUnknownData(string json)
        {
            var source = Linked(Missing);
            using var document = JsonDocument.Parse(json);
            source.ExtensionData = new Dictionary<string, JsonElement> { ["nota"] = document.RootElement.Clone() };
            return source;
        }

        /// <summary>The decision over <paramref name="source"/> as a reader of the drawing captures it, always with the same cause.</summary>
        private static RepairDecisionObservation Decision(SelectivePropertyValueDocument source)
        {
            var store = new SelectivePalletDesignStore();
            var document = store.Deserialize(store.Serialize(Rack(RackA, (ClearanceToken, source))));
            return RepairDecisionObservation.Capture(RackA, ProjectPropertyIds.SelectiveVerticalClearance,
                document.PropertyValues[ClearanceToken], RepairDecisionReason.MissingTarget(new[] { SymbolId.ProjectVariable(Missing) }));
        }

        [Theory]
        [InlineData("the same one, read twice", true)]
        [InlineData("=X and =X+1", false)]
        [InlineData("=A+1 and =B+2", false)]
        [InlineData("the same variable with other unknown data", false)]
        [InlineData("a reference and a formula", false)]
        public void TwoSourcesAreTheSameOnlyWhenTheirPersistedContentIs(string pair, bool same)
        {
            var (confirmed, now) = pair switch
            {
                "the same one, read twice" => (Formula(Plus(Missing, 1)), Formula(Plus(Missing, 1))),
                "=X and =X+1" => (Formula(X(Missing)), Formula(Plus(Missing, 1))),
                // Two trees of the same shape: only their content tells them apart.
                "=A+1 and =B+2" => (Formula(Plus(IdC, 1)), Formula(Plus(IdD, 2))),
                "the same variable with other unknown data" => (WithUnknownData("\"uno\""), WithUnknownData("\"dos\"")),
                _ => (Linked(Missing), Formula(X(Missing))),
            };

            Assert.Equal(same, Decision(confirmed).IsSameDecision(Decision(now)));
            Assert.Equal(same, Decision(now).IsSameDecision(Decision(confirmed)));
        }

        [Fact]
        public void TheDecisionKeepsTheSourceItSaw()
        {
            var source = Linked(Missing);
            var decision = RepairDecisionObservation.Capture(RackA, ProjectPropertyIds.SelectiveVerticalClearance, source,
                RepairDecisionReason.MissingTarget(new[] { SymbolId.ProjectVariable(Missing) }));
            var seen = decision.SourceText;
            Assert.NotNull(seen);
            Assert.Contains(Missing, seen);

            source.VariableId = IdC; // the document the page holds goes on being edited

            Assert.Equal(seen, decision.SourceText);
            Assert.True(decision.IsSameDecision(Decision(Linked(Missing))));
            Assert.False(decision.IsSameDecision(Decision(Linked(IdC))));
        }

        // ------------------------------------------------------------------ the commit

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheCommitChecksTheCauseAlsoWhenTheRegisterIsReplaced(bool replaced)
        {
            var drawing = Drawing(Rack(RackA, (ClearanceToken, Linked(IdC))));
            var plan = Batch(Register(), drawing, Request(replaced, RackA)).Plan;
            var reread = Register();
            if (replaced)
            {
                // A replaced register must be the one the batch was planned against, so the other cause has to be in the plan (D-20): the
                // decision was taken when the variable existed and could not be computed.
                var broken = ReadRegistry(RegistryJson(VariableJson(IdC, "Holgura", ExpressionDefinition(Reference(Missing)))));
                var decisions = ProjectVariableMutationPreflight.RepairBrokenRack(broken, RackA, drawing, true).Plan.PlanReadSet.RepairDecisionObservations;
                Assert.Equal("Upstream", Assert.Single(decisions).ExpectedRepairReason.Kind);
                plan = MutationPlan.Of(plan.RegistryMutation, plan.RackMutations, new PlanReadSet(null, decisions));
                Assert.Equal(RegistryMutationKind.Replace, plan.RegistryMutation.Kind);
            }
            else
            {
                // Someone created the missing variable after the plan: the link the batch would remove is healthy now.
                reread = ReadRegistry(RegistryJson(VariableJson(IdC, "Holgura", LiteralDefinition(8.0))));
            }

            var commit = Commit(plan, reread, drawing);

            Assert.True(commit.IsBlocked, "A refusal was expected and the outcome was " + commit.Outcome);
            Assert.Equal("La razon de reparacion cambio antes del commit.", commit.Error);
            Assert.Null(commit.Changed);
            Assert.Equal((0, 0), (commit.RegistryWrites, commit.RackWrites));
        }

        // ------------------------------------------------------------------ CD-L03-74: the variables a repaired rack keeps

        private static SymbolResultObservation Observed(MutationPlan plan, string variable)
            => Assert.Single(plan.PlanReadSet.SymbolResultObservations, observation => observation.SymbolId == variable);

        [Fact]
        public void TwoRepairedRacksThatKeepTheSameVariableObserveItOnce()
        {
            var drawing = Drawing(
                Rack(RackA, (ClearanceToken, Linked(Missing)), (ToleranceToken, Linked(Kept))),
                Rack(RackB, (ClearanceToken, Linked(Missing)), (ToleranceToken, Linked(Kept))));

            var plan = Batch(Register(), drawing, Request(false, RackA, RackB)).Plan;

            Assert.Equal(2, plan.RackMutations.Count);
            Assert.Equal(2, plan.PlanReadSet.RepairDecisionObservations.Count);
            var observation = Observed(plan, Kept);
            Assert.Equal((SymbolObservationPhase.After, 3.0), (observation.Phase, observation.ExpectedResult.Value));
            var commit = Commit(plan, Register(), drawing);
            Assert.False(commit.IsBlocked, commit.Error);
            Assert.Equal(2, commit.RackWrites);
        }

        [Fact]
        public void ARepairCombinedWithAChangeOfAVariableTheRackKeepsIsMeasuredOverTheRegisterItLeaves()
        {
            var drawing = Drawing(Rack(RackA, (ClearanceToken, Linked(Missing)), (ToleranceToken, Linked(Kept))));
            var request = new ProjectVariablesBatchRequest(
                new[] { new ProjectVariableDraftRow(Kept, false, "Holgura de tarima", "3.5") }, new[] { RackA });

            var plan = Batch(Register(), drawing, request).Plan;

            Assert.Equal(3.5, Assert.Single(plan.RackMutations).EffectiveOutput.PalletTolerance);
            var observation = Observed(plan, Kept);
            Assert.Equal((SymbolObservationPhase.After, 3.5), (observation.Phase, observation.ExpectedResult.Value));
            var commit = Commit(plan, Register(), drawing);
            Assert.True(commit.IsReady, commit.Error);
            Assert.Equal(1, commit.RackWrites);
        }

        [Fact]
        public void ARepairCombinedWithTheRemovalOfTheVariableTheRackKeptDoesNotObserveIt()
        {
            var drawing = Drawing(Rack(RackA, (ClearanceToken, Linked(Missing)), (ToleranceToken, Linked(Kept))));
            var request = new ProjectVariablesBatchRequest(
                new[] { new ProjectVariableDraftRow(Kept, false, "Holgura de tarima", null, ProjectVariableDraftRemoval.UnlinkAllAndDelete) },
                new[] { RackA });

            var plan = Batch(Register(), drawing, request).Plan;

            Assert.DoesNotContain(plan.PlanReadSet.SymbolResultObservations, observation => observation.SymbolId == Kept);
            var rack = Assert.Single(plan.RackMutations);
            Assert.False(rack.AuthoredOutput.HasPropertyValues);
            Assert.Equal(3.0, rack.AuthoredOutput.PalletTolerance);
            var commit = Commit(plan, Register(), drawing);
            Assert.True(commit.IsReady, commit.Error);
        }
    }
}
