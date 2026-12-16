using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>What the commit re-read decided about a planned register change.</summary>
    public enum RegistryCommitOutcome
    {
        /// <summary>The plan changes no variable. Nothing is read, accredited or written.</summary>
        Unchanged = 1,

        /// <summary>The re-read was accredited and the changed document is ready to write.</summary>
        Ready = 2,

        /// <summary>The re-read is not a usable authority. Nothing is applied and nothing is written.</summary>
        Blocked = 3,
    }

    /// <summary>
    /// The document a commit may write, or the visible reason there is none.
    ///
    /// <para>
    /// <see cref="Changed"/> is non-null ONLY for <see cref="RegistryCommitOutcome.Ready"/>. On every other
    /// outcome there is no product at all, which is also the evidence that the change was never applied: a
    /// changed document can only come out of <see cref="RegistryMutation.ApplyTo"/>.
    /// </para>
    /// </summary>
    public sealed class RegistryCommitPreparation
    {
        private RegistryCommitPreparation(
            RegistryCommitOutcome outcome, ProjectVariablesDocument changed, string error,
            int registryWrites = 0, int rackWrites = 0, int semanticReads = 0)
        {
            Outcome = outcome;
            Changed = changed;
            Error = error;
            RegistryWrites = registryWrites;
            RackWrites = rackWrites;
            SemanticReads = semanticReads;
        }

        public RegistryCommitOutcome Outcome { get; }

        /// <summary>The document to write. Null unless <see cref="IsReady"/>.</summary>
        public ProjectVariablesDocument Changed { get; }

        /// <summary>The visible reason nothing may be written. Null unless <see cref="IsBlocked"/>.</summary>
        public string Error { get; }

        public bool IsReady => Outcome == RegistryCommitOutcome.Ready;

        public bool IsBlocked => Outcome == RegistryCommitOutcome.Blocked;

        public bool Succeeded => !IsBlocked;
        public int RegistryWrites { get; }
        public int RackWrites { get; }
        public int SemanticReads { get; }

        internal static RegistryCommitPreparation Unchanged()
            => new RegistryCommitPreparation(RegistryCommitOutcome.Unchanged, null, null);

        internal static RegistryCommitPreparation Ready(ProjectVariablesDocument changed)
            => new RegistryCommitPreparation(RegistryCommitOutcome.Ready, changed, null, 1);

        internal static RegistryCommitPreparation Completed(
            RegistryCommitOutcome outcome, ProjectVariablesDocument changed, int registryWrites, int rackWrites, int semanticReads)
            => new RegistryCommitPreparation(outcome, changed, null, registryWrites, rackWrites, semanticReads);

        internal static RegistryCommitPreparation Blocked(string error)
            => new RegistryCommitPreparation(RegistryCommitOutcome.Blocked, null, error);
    }

    /// <summary>
    /// The ONE seam through which a register change reaches the drawing (I-48 G4B, Proposal V8 R-01).
    ///
    /// <para>
    /// A plan is decided against the register that was read when the window opened; a commit writes against the
    /// register that is there NOW. Those are two different documents, so the re-read is a genuinely new one and
    /// needs its own accreditation — an accreditation belongs to the read it was given. Before this seam existed
    /// the executor re-read and applied the change straight to the raw result, which meant the whole identity
    /// precondition was enforced only on the planning path: a register that grew a duplicated
    /// <see cref="VariableId"/> in between was mutated anyway, and a Remove over a duplicated id deletes BOTH
    /// entries.
    /// </para>
    /// <para>
    /// The order is <b>read, accredit that read, validate repair decisions and Before observations, apply purely,
    /// validate After observations, write</b>. It is enforced by construction and not by comment:
    /// <see cref="RegistryMutation.ApplyTo"/> is internal, so the Plugin cannot call it, and the document it is
    /// applied to here is the one the accreditation vouches for.
    /// </para>
    /// <para>
    /// A plan with <see cref="RegistryMutationKind.None"/> returns <see cref="RegistryCommitOutcome.Unchanged"/>
    /// without touching the read. A rack-only operation must not acquire a new failure mode — and must not force
    /// a re-read it has no use for. The exception is a rack in scope of the guard of the «medios frentes» (I-74,
    /// <see cref="RequiresReread"/>): the values of <see cref="SelectiveSplitFitGuard.Inputs"/> it would get depend on the register
    /// as it is now, so it is accredited against the re-read like any other.
    /// </para>
    /// </summary>
    public static class RegistryCommit
    {
        /// <summary>
        /// Accredits the commit re-read and produces the document to write, or blocks with the reason.
        /// </summary>
        /// <param name="mutation">The planned register change. Null or <c>None</c> means there is nothing to do.</param>
        /// <param name="lastRead">The register as it is NOW, read inside the write transaction.</param>
        public static RegistryCommitPreparation Prepare(
            RegistryMutation mutation, ProjectVariablesReadResult lastRead)
        {
            if (mutation == null || mutation.Kind == RegistryMutationKind.None)
            {
                return RegistryCommitPreparation.Unchanged();
            }

            var accreditation = UsableProjectVariablesRegistry.Accredit(lastRead);

            if (!accreditation.IsUsable)
            {
                // Fail-closed BEFORE applying anything. There is no changed document to hand back, so a caller
                // cannot write "most of" the operation: the transaction unwinds with the drawing untouched.
                return RegistryCommitPreparation.Blocked(accreditation.Error);
            }

            return RegistryCommitPreparation.Ready(mutation.ApplyTo(accreditation.Document));
        }

        /// <summary>Reaccredits every semantic observation before exposing the first permitted write.</summary>
        public static RegistryCommitPreparation Prepare(
            MutationPlan plan,
            ProjectVariablesDocument currentRegistry,
            IReadOnlyList<ProjectVariableScanEntry> currentRacks)
            => Prepare(
                plan,
                currentRegistry == null ? ProjectVariablesReadResult.Absent() : ProjectVariablesReadResult.Readable(currentRegistry),
                currentRacks);

        /// <summary>
        /// Whether the executor must re-read the register and the racks inside its transaction and hand them to
        /// <see cref="Prepare(MutationPlan, ProjectVariablesReadResult, IReadOnlyList{ProjectVariableScanEntry}, RackCatalog)"/>
        /// (I-74, Proposal V5 §8). The executor uses this predicate to decide the re-read and decides nothing else.
        ///
        /// <para>
        /// True when the plan changes the register, when it carries semantic reads, or when any of its racks is IN SCOPE: its authored
        /// output, or the authored of any of its destinations, has the entry of some property of
        /// <see cref="SelectiveSplitFitGuard.Inputs"/> (by presence; I-74 Lote 02, Proposal V3 §8: the post peralte or the horizontal
        /// holgura). A plan that only touches racks (the batch that only repairs, link and unlink from the classic window) is
        /// accredited too when a rack in scope is in it, because the values of the inputs that rack would get depend on the register as
        /// it is now.
        /// </para>
        /// </summary>
        public static bool RequiresReread(MutationPlan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            return plan.RegistryMutation.Kind != RegistryMutationKind.None
                   || !plan.PlanReadSet.IsEmpty
                   || plan.DynamicMutations.Count > 0 // I-74 Lote 15: a Dinámico is written only over the design the plan was made from
                   || plan.RackMutations.Any(IsInScope);
        }

        /// <summary>
        /// The read-result form with the product catalog the executor loaded to draw (I-74, Proposal V5 §8): the catalog the guard of the
        /// «medios frentes» resolves the racks in scope with.
        ///
        /// <para>
        /// No branch returns a result that can be written before the racks in scope are accredited (<see cref="AccreditRacksInScope"/>):
        /// neither the one with no register change, nor the one of a replaced register. A refusal is <see cref="RegistryCommitOutcome.Blocked"/>
        /// with no document, so the executor writes neither the register nor a view.
        /// </para>
        /// </summary>
        public static RegistryCommitPreparation Prepare(
            MutationPlan plan,
            ProjectVariablesReadResult lastRead,
            IReadOnlyList<ProjectVariableScanEntry> currentRacks,
            RackCatalog catalog)
            => PrepareWith(plan, lastRead, currentRacks, SelectiveLinkedContext.Of(catalog));

        /// <summary>
        /// The same accreditation with ONE context (I-74 Lote 03, Proposal V3 §8.2): the products the executor loaded to draw are the ones
        /// every step of the commit judges with.
        /// </summary>
        internal static RegistryCommitPreparation PrepareWith(
            MutationPlan plan, ProjectVariablesReadResult lastRead, IReadOnlyList<ProjectVariableScanEntry> currentRacks,
            SelectiveLinkedContext context)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            if (!RequiresReread(plan))
            {
                return RegistryCommitPreparation.Completed(
                    RegistryCommitOutcome.Unchanged, null, 0, plan.RackCount, 0);
            }

            var accreditation = UsableProjectVariablesRegistry.Accredit(lastRead);
            if (!accreditation.IsUsable)
            {
                return RegistryCommitPreparation.Blocked(accreditation.Error);
            }

            // VA-02 (cuarta tanda, va): a batch of the page «Variables» replaces the whole register, and only the one it was planned
            // against. The re-read is accredited above; here it must BE that register, or nothing is written.
            if (plan.RegistryMutation.Kind == RegistryMutationKind.Replace)
            {
                var expected = plan.RegistryMutation.ExpectedBase ?? ProjectVariablesDocument.CreateNew();
                var current = accreditation.Document ?? ProjectVariablesDocument.CreateNew();
                if (!string.Equals(ProjectVariableCloning.Canonical(current), ProjectVariableCloning.Canonical(expected), StringComparison.Ordinal))
                {
                    return RegistryCommitPreparation.Blocked(
                        "El registro de variables cambió en el dibujo desde que se planeó el cambio: no se escribió nada.");
                }
            }

            if (plan.RegistryMutation.Kind == RegistryMutationKind.ChangeValue &&
                plan.RegistryMutation.ExpectedDefinition != null &&
                (!accreditation.Registry.TryGetTarget(plan.RegistryMutation.VariableId, out var currentTarget) ||
                 !plan.RegistryMutation.ExpectedDefinition.Equals(currentTarget.Definition)))
            {
                return RegistryCommitPreparation.Blocked(
                    "La definicion objetivo cambio despues de crear el plan.");
            }

            // From here on, the same for every plan (I-74 Lote 03, Proposal V3 §8.2): the causes of the repairs and the results the plan
            // started from, over the register as it is; then the racks in scope and the results it arrives at, over the one it will write.
            var repairObservations = plan.PlanReadSet.RepairDecisionObservations;
            var beforeObservations = plan.PlanReadSet.SymbolResultObservations
                .Where(observation => observation.Phase == SymbolObservationPhase.Before).ToArray();
            var afterObservations = plan.PlanReadSet.SymbolResultObservations
                .Where(observation => observation.Phase == SymbolObservationPhase.After).ToArray();
            RegistryEvaluation before = null;
            if (repairObservations.Count > 0 || beforeObservations.Length > 0)
            {
                before = RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(accreditation.Registry));
            }

            foreach (var observation in repairObservations)
            {
                if (DynamicVariableRacks.Find(currentRacks, observation.RackId) is { } broken)
                {
                    var now = DynamicLinks.Assess(broken.Design, accreditation.Registry, context?.Products).Inspections
                        .FirstOrDefault(link => link.PropertyToken == observation.PropertyId.Value);
                    if (now?.RepairReason == null || !observation.Matches(now.RepairReason))
                    {
                        return RegistryCommitPreparation.Blocked("La razon de reparacion cambio antes del commit.");
                    }

                    continue;
                }

                var target = ProjectVariableConsumerDiscovery.ResolveTargetRack(currentRacks, observation.RackId);
                if (!target.IsSuccess || target.Consumers.Count != 1 ||
                    target.Consumers[0].Authored.PropertyValues == null ||
                    !target.Consumers[0].Authored.PropertyValues.TryGetValue(observation.PropertyId.Value, out var source))
                {
                    return RegistryCommitPreparation.Blocked("El origen reparado cambio antes del commit.");
                }
                var inspection = LinkedPropertyInspection.InspectBinding(
                    observation.PropertyId.Value, source, target.Consumers[0].Authored, context, accreditation.Registry, before);
                if (inspection.RepairReason == null || !observation.Matches(inspection.RepairReason))
                {
                    return RegistryCommitPreparation.Blocked("La razon de reparacion cambio antes del commit.");
                }
            }

            foreach (var observation in beforeObservations)
            {
                if (!before.Results.TryGetValue(observation.Symbol, out var actual) || !observation.Matches(actual))
                {
                    return RegistryCommitPreparation.Blocked(
                        "El estado semantico observado cambio antes del commit: " + observation.SymbolId + ".");
                }
            }

            ProjectVariablesDocument changed = accreditation.Document;
            UsableProjectVariablesRegistry afterRegistry = accreditation.Registry;
            if (plan.RegistryMutation.Kind != RegistryMutationKind.None)
            {
                changed = plan.RegistryMutation.ApplyTo(accreditation.Document);
                var afterAccreditation = UsableProjectVariablesRegistry.Accredit(ProjectVariablesReadResult.Readable(changed));
                if (!afterAccreditation.IsUsable)
                {
                    return RegistryCommitPreparation.Blocked(afterAccreditation.Error);
                }
                afterRegistry = afterAccreditation.Registry;
            }

            // The candidate is the register the commit will write: the accredited product of the mutation, or the re-read itself for
            // None (nothing is written and TryWrite is not called).
            var refusal = AccreditRacksInScope(plan, accreditation.Registry, afterRegistry, currentRacks, context)
                          ?? TemplateRefusal(plan, accreditation.Registry, context)
                          ?? DynamicRefusal(plan, afterRegistry, currentRacks, context);
            if (refusal != null)
            {
                return RegistryCommitPreparation.Blocked(refusal);
            }

            if (afterObservations.Length > 0)
            {
                var after = plan.RegistryMutation.Kind == RegistryMutationKind.None && before != null
                    ? before
                    : RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(afterRegistry));
                foreach (var observation in afterObservations)
                {
                    if (!after.Results.TryGetValue(observation.Symbol, out var actual) || !observation.Matches(actual))
                    {
                        return RegistryCommitPreparation.Blocked(
                            "El estado semantico observado cambio antes del commit: " + observation.SymbolId + ".");
                    }
                }
            }

            var registryWrites = plan.RegistryMutation.Kind == RegistryMutationKind.None ? 0 : 1;
            var outcome = registryWrites == 0 ? RegistryCommitOutcome.Unchanged : RegistryCommitOutcome.Ready;
            return RegistryCommitPreparation.Completed(
                outcome, registryWrites == 0 ? null : changed,
                registryWrites, plan.RackCount, plan.PlanReadSet.IsEmpty ? 0 : 1);
        }

        /// <summary>
        /// Read-result form without a product catalog. It is the same commit: a rack in scope is refused with
        /// <see cref="SelectiveSplitFitGuard.MissingCatalogText"/>, because the guard never accepts what it could not measure.
        /// </summary>
        public static RegistryCommitPreparation Prepare(
            MutationPlan plan,
            ProjectVariablesReadResult lastRead,
            IReadOnlyList<ProjectVariableScanEntry> currentRacks)
            => Prepare(plan, lastRead, currentRacks, (RackCatalog)null);

        /// <summary>
        /// Whether <paramref name="rack"/> is in scope of the guard (I-74 Lote 02, Proposal V3 §8): its authored output, or the authored
        /// of any of its destinations, has the entry of some property of <see cref="SelectiveSplitFitGuard.Inputs"/>, by presence (an
        /// entry this build cannot resolve counts too). The same for every plan, whatever its <see cref="RegistryMutationKind"/>.
        /// </summary>
        private static bool IsInScope(RackMutation rack)
            => rack != null
               && (HasInputEntry(rack.AuthoredOutput)
                   || (rack.Destinations != null && rack.Destinations.Any(destination => HasInputEntry(destination?.Authored))));

        // The width of the parrilla is guarded too, by its own rule (I-74 Lote 04, ADR-0056), and so is its count (Lote 08, ADR-0060 §6); and a
        // count of the structure, whose fronts and levels the splits measure (ADR-0060 §4: what the window refuses, a variable refuses too).
        private static bool HasInputEntry(SelectivePalletDesignDocument authored)
            => authored?.PropertyValues != null
               && authored.PropertyValues.Keys.Any(token => SelectiveSplitFitGuard.Enters(token) || token == SelectiveLinkedProperties.ParrillaWidth.Value
                                                            || token == SelectiveNumberProperties.ParrillaCount.Value
                                                            || PropertyId.TryParse(token, out var property) && SelectiveCountProperties.IsCount(property));

        /// <summary>
        /// The accreditation of every rack in scope (Proposal V5 §8), in order of <see cref="RackMutation.RackId"/>; the first failure
        /// refuses the commit. Null when every rack passes (or none is in scope).
        /// <list type="number">
        /// <item>With a null or empty product catalog, it refuses.</item>
        /// <item>The re-read authored must be the authored base of the destinations of the plan; otherwise the plan is stale.</item>
        /// <item><c>C</c>, the authored output resolved against the candidate register, must resolve and equal <c>E</c>, the effective
        /// output of the plan, exactly in the effective values of the property catalogue; otherwise the plan is stale.</item>
        /// <item><c>A</c>, the re-read resolved against the re-read register. When it does not resolve and the rack is repairable, the
        /// previous state is <c>A₀</c>: the re-read without its failing repairable sources, the frozen literals the repair would let
        /// govern (ADR-0043 D18). A rack that is not repairable, or an <c>A₀</c> that does not resolve, refuses.</item>
        /// <item>The trigger (I-74 Lote 02, Proposal V3 §8): for each property of <see cref="SelectiveSplitFitGuard.Inputs"/>, in its
        /// order, the effective value of the previous state and that of <c>C</c>, compared exactly through its descriptor. With no change
        /// the rack passes; the vertical clearance does not enter the fit and never triggers.</item>
        /// <item>With the trigger, <c>E</c> and <c>C</c> must fit the same (otherwise stale), and no split that fitted in the previous
        /// state may stop fitting in <c>E</c> (otherwise <see cref="SelectiveSplitFitGuard.PropagationRefusal(string, string, IReadOnlyList{SelectiveSplitKey}, SelectiveSplitFitMap, IReadOnlyList{PropertyId}, IReadOnlyList{PropertyId})"/>,
        /// which names what changed and, from <c>A₀</c>, the sources the repair would retire).</item>
        /// </list>
        /// Every system is resolved with <see cref="SelectiveGeometryResolver"/> and the catalog of the executor. Nothing it reads is
        /// changed: the re-read is cloned before its sources are removed.
        /// </summary>
        private static string AccreditRacksInScope(
            MutationPlan plan,
            UsableProjectVariablesRegistry reread,
            UsableProjectVariablesRegistry candidate,
            IReadOnlyList<ProjectVariableScanEntry> currentRacks,
            SelectiveLinkedContext context)
        {
            var inScope = plan.RackMutations.Where(IsInScope)
                .OrderBy(rack => rack.RackId ?? string.Empty, StringComparer.Ordinal)
                .ToList();
            if (inScope.Count == 0)
            {
                return null;
            }

            if (!SelectiveSplitFitGuard.HasCatalog(context.Products))
            {
                return SelectiveSplitFitGuard.MissingCatalogText;
            }

            var resolver = new SelectiveEffectiveDesignResolver();
            var racks = currentRacks ?? Array.Empty<ProjectVariableScanEntry>();

            foreach (var rack in inScope)
            {
                // 2. The re-read authored is the authored base of the destinations the plan was built from.
                var target = ProjectVariableConsumerDiscovery.ResolveTargetRack(racks, rack.RackId);
                if (!target.IsSuccess || target.Consumers.Count != 1 || target.Consumers[0].Authored == null ||
                    rack.Destinations == null || rack.Destinations.Count == 0 || rack.Destinations.Any(destination => destination == null))
                {
                    return SelectiveSplitFitGuard.StalePlanText;
                }

                var drawn = target.Consumers[0].Authored;
                var authorities = new List<SelectivePalletDesignDocument> { drawn };
                authorities.AddRange(rack.Destinations.Select(destination => destination.Authored));
                if (!SelectiveAuthoredAuthority.IsSameAuthority(authorities))
                {
                    return SelectiveSplitFitGuard.StalePlanText;
                }

                // 3. C resolves against the candidate register and equals E in every effective value.
                if (rack.AuthoredOutput == null || rack.EffectiveOutput == null)
                {
                    return SelectiveSplitFitGuard.StalePlanText;
                }

                var candidateDesign = resolver.ResolveAgainst(rack.AuthoredOutput, candidate, context);
                if (!candidateDesign.IsSuccess || !SameEffectives(candidateDesign.Design, rack.EffectiveOutput, context))
                {
                    return SelectiveSplitFitGuard.StalePlanText;
                }

                // 4. A, from the same re-read; A₀ when A does not resolve and the rack is repairable.
                var previous = PreviousOf(drawn, reread, context, out var retired, out var reason);
                if (previous == null)
                {
                    return Unresolvable(rack, reason);
                }

                // 5. The trigger: some property of Inputs, in its order, would get an effective value that is not the one it has.
                var changed = ChangedInputs(previous, candidateDesign.Design, context, context.Properties.RowsFor(drawn, rack.AuthoredOutput));
                var width = SelectiveChangeReview.ParrillaWidthMoved(previous, rack.EffectiveOutput, context);
                var structure = RackCad.Application.VentanaRackCad.SelectiveStructureCounts.Changes(previous, candidateDesign.Design); // I-74 Lote 08
                if (changed.Count == 0 && !width && structure.Count == 0)
                {
                    continue;
                }

                // 6. E fits as C does, and nothing that fitted before stops fitting in E.
                SelectiveChangeState StateOf(SelectivePalletDesign design)
                    => new SelectiveChangeState(design, new SelectiveGeometryResolver().Resolve(design, context.Products));
                var effective = StateOf(rack.EffectiveOutput);
                var effectiveFit = SelectiveSplitFitGuard.Fit(effective.System, context.Products);
                var candidateFit = SelectiveSplitFitGuard.Fit(StateOf(candidateDesign.Design).System, context.Products);
                if (!SelectiveSplitFitGuard.SameFit(effectiveFit, candidateFit))
                {
                    return SelectiveSplitFitGuard.StalePlanText;
                }

                var broken = SelectiveChangeReview.Blocks(StateOf(previous), effective, context).Select(finding => finding.Split.Value).ToList();
                if (broken.Count > 0)
                {
                    return structure.Count > 0
                        ? SelectiveSplitFitGuard.StructureRefusal(rack.RackId, rack.AuthoredOutput.Name, structure, broken, effectiveFit, changed, retired)
                        : SelectiveSplitFitGuard.PropagationRefusal(rack.RackId, rack.AuthoredOutput.Name, broken, effectiveFit, changed, retired);
                }

                var parrillas = width ? SelectiveChangeReview.ParrillaWidthRefusal(StateOf(previous), effective, context) : null;
                if (parrillas != null)
                {
                    return RackReasonText.Subject(rack.RackId, rack.AuthoredOutput.Name)
                           + " no admite el cambio de variables: " + parrillas + " No se escribió nada.";
                }
            }

            return null;
        }

        /// <summary>
        /// Why a rack of the plan is refused for its frente or level templates (I-76; <see cref="SelectiveTemplateLinkGuard"/>): a variable
        /// does not change what a template gives, as the window does not. Null when every rack keeps them.
        /// </summary>
        // I-74 Lote 15 (ADR-0064): each Dinámico of the plan is still the one it was made from, and the variables that will be written give exactly
        // the numbers of the design its views will hold.
        private static string DynamicRefusal(
            MutationPlan plan, UsableProjectVariablesRegistry candidate, IReadOnlyList<ProjectVariableScanEntry> currentRacks, SelectiveLinkedContext context)
        {
            foreach (var rack in plan.DynamicMutations)
            {
                var drawn = DynamicVariableRacks.Find(currentRacks, rack.RackId);
                if (drawn == null || !Same(drawn.Design, rack.Before))
                {
                    return SelectiveSplitFitGuard.StalePlanText;
                }

                var resolution = RackCad.Application.Systems.Dynamic.DynamicEffectiveDesign.ResolveAgainst(rack.Output, candidate, context.Products);
                if (!resolution.IsSuccess || resolution.Changed)
                {
                    return SelectiveSplitFitGuard.StalePlanText;
                }
            }

            return null;
        }

        private static bool Same(RackCad.Domain.Systems.Dynamic.DynamicRackDesign a, RackCad.Domain.Systems.Dynamic.DynamicRackDesign b)
            => RackCad.Application.Systems.Shared.AuthoredTypedValues.Same(DynamicRackSystemDocument.From(a), DynamicRackSystemDocument.From(b));

        private static string TemplateRefusal(MutationPlan plan, UsableProjectVariablesRegistry reread, SelectiveLinkedContext context)
        {
            foreach (var rack in plan.RackMutations.Where(rack => rack?.AuthoredOutput != null && rack.Destinations is { Count: > 0 })
                         .OrderBy(rack => rack.RackId ?? string.Empty, StringComparer.Ordinal))
            {
                if (rack.Destinations[0]?.Authored is not { SystemTemplates.Count: > 0 } drawn) continue;
                if (PreviousOf(drawn, reread, context, out _, out _) is not { } previous) continue;
                if (RackCad.Application.VentanaRackCad.SelectiveTemplateLinkGuard.Refusal(previous, rack.EffectiveOutput, rack.AuthoredOutput, context) is { } reason)
                    return RackReasonText.Subject(rack.RackId, rack.AuthoredOutput.Name) + " no admite el cambio de variables: " + reason + " No se escribió nada.";
            }

            return null;
        }

        /// <summary>
        /// The previous state of a rack (I-74 Lote 03, Proposal V3 §8.2), the one the commit and the notices of the batch compare against:
        /// <paramref name="drawn"/> resolved against <paramref name="registry"/> or, when it does not resolve and the rack can be repaired,
        /// without its failing sources, which go in <paramref name="retired"/>. Null, with its <paramref name="reason"/>, when there is none.
        /// </summary>
        internal static SelectivePalletDesign PreviousOf(
            SelectivePalletDesignDocument drawn, UsableProjectVariablesRegistry registry, SelectiveLinkedContext context,
            out IReadOnlyList<PropertyId> retired, out string reason)
        {
            retired = Array.Empty<PropertyId>();
            var resolver = new SelectiveEffectiveDesignResolver();
            var current = resolver.ResolveAgainst(drawn, registry, context);
            reason = current.Error;
            if (current.IsSuccess)
            {
                return current.Design;
            }

            var assessment = SelectiveLinkedPropertyKernel.Assess(drawn, context, registry);
            if (!assessment.CanRepair)
            {
                reason = assessment.BlockingReason ?? current.Error;
                return null;
            }

            var frozen = ProjectVariableCloning.Clone(drawn);
            foreach (var missing in assessment.Missing)
            {
                frozen.PropertyValues?.Remove(missing.PropertyToken);
            }

            retired = assessment.Missing.Select(missing => missing.PropertyId).Distinct().ToList();
            var governed = resolver.ResolveAgainst(frozen, registry, context);
            reason = governed.Error;
            return governed.IsSuccess ? governed.Design : null;
        }

        /// <summary>
        /// The properties of <see cref="SelectiveSplitFitGuard.Inputs"/>, in its order, whose effective value differs EXACTLY between
        /// <paramref name="previous"/> and <paramref name="candidate"/>, each read through its descriptor.
        /// </summary>
        private static IReadOnlyList<PropertyId> ChangedInputs(
            SelectivePalletDesign previous, SelectivePalletDesign candidate, SelectiveLinkedContext context,
            IReadOnlyList<SelectiveLinkedPropertyDescriptor> rows)
            => SelectiveSplitFitGuard.InputsOf(rows)
                .Where(row => !SelectiveLinkedValues.Value(row, previous, context).Equals(SelectiveLinkedValues.Value(row, candidate, context)))
                .Select(row => row.PropertyId).ToList();

        /// <summary>Exactly the same value of every effective field of the property catalogue.</summary>
        internal static bool SameEffectives(SelectivePalletDesign candidate, SelectivePalletDesign effective, SelectiveLinkedContext context)
            => SelectiveLinkedValues.SameValues(candidate, effective, context);

        /// <summary>A rack in scope whose current state has no previous one to measure against: it names the rack and sends to the repair.</summary>
        private static string Unresolvable(RackMutation rack, string reason)
        {
            var who = RackReasonText.Subject(rack.RackId, rack.AuthoredOutput?.Name);
            var why = (reason ?? string.Empty).Trim().TrimEnd('.');
            return who + " no admite el cambio de variables: su estado actual no se puede resolver"
                   + (why.Length == 0 ? string.Empty : " (" + why + ")")
                   + ". No se escribió nada: revisa sus vínculos en la reparación de «Variables» antes de volver a aplicarlo.";
        }
    }
}
