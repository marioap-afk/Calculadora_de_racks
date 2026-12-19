using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.BomItems;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// The semantic preflight of the eight confirmed operations. PURE, and it produces either a COMPLETE plan
    /// or nothing at all.
    ///
    /// <para>
    /// The eight are the unit of atomicity — <c>Create</c>, <c>Rename</c>, <c>ChangeValue</c>, <c>Delete</c>,
    /// <c>Link</c>, <c>Unlink</c>, <c>RepairBroken</c>, <c>UnlinkAllAndDelete</c> — but they do not all do the
    /// same thing. Two are REGISTRY-ONLY: creating and renaming touch no rack, need no sweep and cause no
    /// redraw, because references travel by id and a name has no authority. The other six reason over racks,
    /// each through the family that fits it.
    /// </para>
    /// <para>
    /// Whatever fails, the answer is the same: <b>no registry mutation, no rack mutations, empty plan</b>.
    /// Never the racks that happened to pass. That is what makes "cero mutacion" a property this suite can
    /// check rather than a sentence in a document.
    /// </para>
    /// </summary>
    public static class ProjectVariableMutationPreflight
    {
        // ------------------------------------------------------------------ registry-only

        /// <summary>Creates a variable against an absent register. Retained for the original literal-only callers.</summary>
        public static VariableMutationPreflightResult Create(
            string name,
            VariableType type,
            VariableDefinition definition)
            => Create(null, name, type, definition);

        /// <summary>
        /// Creates a variable after evaluating the proposed addition in the current accredited register.
        /// It can have no consumers — it did not exist a moment ago — but its definition may read existing
        /// variables, so evaluating it in isolation would describe a different attempted state than the commit.
        /// </summary>
        public static VariableMutationPreflightResult Create(
            ProjectVariablesDocument registry,
            string name,
            VariableType type,
            VariableDefinition definition)
        {
            if (!TryAccredit(registry, out var usable, out var registryFailure))
            {
                return registryFailure;
            }

            // A new Sí/No has a condition and a new length a number (ADR-0058, ADR-0067 §5; the classic window creates lengths).
            if (TypeRefusal(usable, type, definition) is { } typeRefusal)
            {
                return VariableMutationPreflightResult.Failed(typeRefusal);
            }

            ProjectVariable variable;

            try
            {
                variable = ProjectVariable.Create(VariableId.New(), name, type, definition);
            }
            catch (ArgumentException ex)
            {
                return VariableMutationPreflightResult.Failed(ex.Message);
            }

            var mutation = RegistryMutation.Add(variable);
            if (!TryAccredit(mutation.ApplyTo(registry), out var attempted, out var attemptedFailure))
            {
                return attemptedFailure;
            }

            var evaluation = RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(attempted));
            var symbol = SymbolId.ProjectVariable(variable.Id.Value);
            var result = evaluation.Result(symbol);

            if (!result.Succeeded)
            {
                var codes = result.Diagnostics.Select(item => item.Code.ToString())
                    .Concat(result.RootCauses.Select(item => item.Code.ToString()))
                    .Distinct()
                    .ToArray();
                return VariableMutationPreflightResult.Failed(
                    "La definición de la nueva variable no se puede evaluar: " + string.Join(", ", codes) + ".",
                    new AttemptedStateFailure(symbol, "Evaluation", codes),
                    Array.Empty<string>());
            }

            if (!VariableTypes.Admits(type, result.Value))
            {
                return VariableMutationPreflightResult.Failed(
                    type == VariableType.Boolean
                        ? "Una variable Sí/No solo vale Sí o No."
                        : VariableTypes.IsChoice(type)
                        ? "Una variable de lista solo vale una opción de su lista."
                        : "El valor resultante de la nueva variable tiene que ser " + VariableTypes.Bound(type) + ".",
                    new AttemptedStateFailure(symbol, "Domain", new[] { "Domain" }),
                    Array.Empty<string>());
            }

            var reads = new PlanReadSet(
                new[] { SymbolResultObservation.Capture(symbol, SymbolObservationPhase.After, result) }, null);
            return VariableMutationPreflightResult.Success(
                MutationPlan.Of(mutation, null, reads));
        }

        /// <summary>
        /// Accredits the register handed in, so every operation below works over a proven identity authority.
        ///
        /// <para>
        /// A null document is the legacy "this drawing has no register" case and maps to an ABSENT read; a
        /// document with a duplicated <see cref="VariableId"/> fails HERE, before any operation could pick one.
        /// </para>
        /// </summary>
        private static bool TryAccredit(
            ProjectVariablesDocument registry,
            out UsableProjectVariablesRegistry usable,
            out VariableMutationPreflightResult failure)
        {
            var accreditation = UsableProjectVariablesRegistry.Accredit(
                registry == null
                    ? ProjectVariablesReadResult.Absent()
                    : ProjectVariablesReadResult.Readable(registry));

            usable = accreditation.Registry;
            failure = accreditation.IsUsable
                ? null
                : VariableMutationPreflightResult.Failed(accreditation.Error);

            return accreditation.IsUsable;
        }

        /// <summary>
        /// Renames a variable: the <see cref="VariableId"/> is untouched, so no consumer changes, nothing is
        /// swept and nothing is redrawn. That is the entire reason the identity is independent of the name.
        /// </summary>
        public static VariableMutationPreflightResult Rename(
            ProjectVariablesDocument registry,
            VariableId variableId,
            string newName)
        {
            if (!TryAccredit(registry, out var usable, out var failure))
            {
                return failure;
            }

            if (!usable.TryGetTarget(variableId, out var target))
            {
                return Missing(variableId);
            }

            try
            {
                ProjectVariable.Create(
                    variableId, newName, target.VariableType, target.Definition);
            }
            catch (ArgumentException ex)
            {
                return VariableMutationPreflightResult.Failed(ex.Message);
            }

            return VariableMutationPreflightResult.Success(
                MutationPlan.Of(RegistryMutation.Rename(variableId, newName), null));
        }

        // ------------------------------------------------------------------ target-variable (family A)

        /// <summary>
        /// Changes what a variable is worth and plans the redraw of every consumer. The authored literal of a
        /// consumer is NOT touched: propagation redraws, it does not rewrite the intention the user typed.
        ///
        /// <para>
        /// With one variable governing N properties of the same rack this still emits ONE
        /// <see cref="RackMutation"/> per rack: the effective design is resolved once, against the register as
        /// it will be, so every property that variable governs moves together.
        /// </para>
        /// </summary>
        public static VariableMutationPreflightResult ChangeValue(
            ProjectVariablesDocument registry,
            VariableId variableId,
            VariableDefinition definition,
            IReadOnlyList<ProjectVariableScanEntry> entries)
            => ChangeDefinition(registry, variableId, definition, entries);

        /// <summary>The same, with the context of the decision (I-74 Lote 03, Proposal V3 §2.3).</summary>
        internal static VariableMutationPreflightResult ChangeValue(
            ProjectVariablesDocument registry, VariableId variableId, VariableDefinition definition,
            IReadOnlyList<ProjectVariableScanEntry> entries, SelectiveLinkedContext context)
            => ChangeDefinition(registry, variableId, definition, entries, context);

        // Why a definition does not suit a variable of that type (ADR-0058 §§1-2, ADR-0059 §3, ADR-0067 §5); null when it does.
        private static string TypeRefusal(UsableProjectVariablesRegistry usable, VariableType type, VariableDefinition definition)
        {
            if (definition == null) return null;
            if (type == VariableType.Boolean && definition.Kind == VariableDefinitionKind.Literal)
            {
                return VariableTypes.Admits(type, definition.LiteralValue) ? null : "Una variable Sí/No solo vale Sí o No, o una condición.";
            }

            if (type == VariableType.Text) return TextElsewhereText; // I-74 Lote 19 (ADR-0065 with ADR-0052)

            if (VariableTypes.IsChoice(type))
            {
                if (definition.Kind != VariableDefinitionKind.Literal || !VariableTypes.Admits(type, definition.LiteralValue))
                    return "Una variable de lista solo vale una opción de su lista, sin fórmula.";
                // Here there are no products: only the list of «Cotas» is known (revisión única, hallazgo 3).
                return ChoiceCodes.TextOf(definition.LiteralValue) is { } text ? SelectiveChoiceOffers.NotAnOption(type, null, text) : null;
            }

            return definition.Kind == VariableDefinitionKind.Expression ? FormulaRefusal(usable, type, definition.ExpressionValue) : null;
        }

        /// <summary>
        /// Why a formula does not suit a variable of <paramref name="type"/>; null when it does: it reads a list or a text, which enter no
        /// formula, or it gives Sí or No where a number goes, or the reverse (ADR-0067 §5). <paramref name="written"/> is the formula as it is
        /// written; without it, the names of <paramref name="usable"/> write it.
        /// </summary>
        internal static string FormulaRefusal(UsableProjectVariablesRegistry usable, VariableType type, BoundExpression formula, string written = null)
        {
            var other = BoundExpressionDependencies.DirectDependencies(formula)
                .Select(symbol => usable != null && VariableId.TryParse(symbol.Key, out var id) && usable.TryGetTarget(id, out var target) ? target : null)
                .FirstOrDefault(target => target != null && VariableTypes.StoresText(target.VariableType));
            if (other != null) return NotInAFormulaText(other.Name, other.VariableType);
            if (VariableTypes.ResultKindOf(type) is not { } wanted) return null;

            var symbols = (usable == null ? ProjectVariablesExpressionAdapter.From(Array.Empty<ProjectVariable>()) : ProjectVariablesExpressionAdapter.From(usable)).Symbols;
            return ExpressionResultKinds.Gives(formula, symbols, wanted)
                ? null
                : ProjectVariableDiagnosticText.OtherKind(wanted, written ?? ExpressionFormatter.Format(formula, symbols));
        }

        /// <summary>
        /// Why a variable of a list or of text does not enter a formula: ««LARGUERO_A» es una variable de lista (Larguero): no entra en una
        /// fórmula.» (ADR-0059 §3, ADR-0065).
        /// </summary>
        internal static string NotInAFormulaText(string name, VariableType type)
            => "«" + name + "» es una variable " + (type == VariableType.Text ? "de texto" : "de lista (" + VariableTypes.ListName(type) + ")")
               + ": no entra en una fórmula.";

        /// <summary>
        /// I-74 Lote 19 (ADR-0065 with ADR-0052): the operations of this file are the ones of the classic window, which reads no property of a
        /// rack nor of the project. So a variable of text is changed and deleted only in the page «Variables», which does.
        /// </summary>
        internal const string TextElsewhereText = "Es una variable de texto: se cambia y se elimina en la página «Variables» de la ventana RackCad.";

        /// <summary>Changes either a literal or expression definition and validates its complete dependent closure.</summary>
        public static VariableMutationPreflightResult ChangeDefinition(
            ProjectVariablesDocument registry,
            VariableId variableId,
            VariableDefinition definition,
            IReadOnlyList<ProjectVariableScanEntry> entries)
            => ChangeDefinition(registry, variableId, definition, entries, SelectiveLinkedContext.WithoutProducts);

        /// <summary>The same, with the context of the decision (I-74 Lote 03, Proposal V3 §2.3).</summary>
        internal static VariableMutationPreflightResult ChangeDefinition(
            ProjectVariablesDocument registry, VariableId variableId, VariableDefinition definition,
            IReadOnlyList<ProjectVariableScanEntry> entries, SelectiveLinkedContext context)
        {
            if (!TryAccredit(registry, out var usable, out var failure))
            {
                return failure;
            }

            if (!usable.TryGetTarget(variableId, out var currentTarget))
            {
                return Missing(variableId);
            }

            // A Sí/No only ever holds Sí or No, or a condition, and a length or a number never a condition (ADR-0058, ADR-0067 §5).
            if (TypeRefusal(usable, currentTarget.VariableType, definition) is { } typeRefusal)
            {
                return VariableMutationPreflightResult.Failed(typeRefusal);
            }

            var mutation = RegistryMutation.ChangeValue(variableId, definition, currentTarget.Definition);

            if (!TryAccredit(mutation.ApplyTo(registry), out var after, out var afterFailure))
            {
                return afterFailure;
            }

            var beforeEvaluation = RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(usable));
            var afterEvaluation = RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(after));
            var changed = SymbolId.ProjectVariable(variableId.Value);
            var affected = new[] { changed }.Concat(afterEvaluation.DependencyGraph.TransitiveDependents(changed))
                .Distinct().OrderBy(symbol => symbol).ToArray();

            if (afterEvaluation.DependencyGraph.Cycles.Any(cycle => cycle.Members.Contains(changed)))
            {
                return VariableMutationPreflightResult.Failed("Cycle nueva en la definicion de " + variableId + ".");
            }

            foreach (var symbol in affected)
            {
                var beforeResult = beforeEvaluation.Result(symbol);
                var afterResult = afterEvaluation.Result(symbol);
                if (beforeResult.Succeeded && !afterResult.Succeeded)
                {
                    return VariableMutationPreflightResult.Failed(
                        "La definicion hace fallar a " + symbol + ": " +
                        string.Join(", ", afterResult.Diagnostics.Select(item => item.Code.ToString())));
                }
            }

            var closure = affected.Select(symbol => VariableId.Parse(symbol.Key)).ToArray();
            var discovery = ProjectVariableConsumerDiscovery.DiscoverConsumers(entries, closure, context);
            if (!discovery.IsSuccess)
            {
                return VariableMutationPreflightResult.Failed(discovery.Error);
            }

            if (ClassicLinkedRefusal(discovery) is { } linkedRefusal)
            {
                return VariableMutationPreflightResult.Failed(linkedRefusal);
            }

            var racks = new List<RackMutation>();
            var finalReads = new HashSet<SymbolId>();

            foreach (var consumer in discovery.Consumers)
            {
                var authored = ProjectVariableCloning.Clone(consumer.Authored);
                var failed = FirstFailedBinding(authored, context, after, afterEvaluation);
                if (failed != null)
                {
                    var prior = PriorReasons(consumer.Authored, context, usable, beforeEvaluation, failed.PropertyId);
                    return VariableMutationPreflightResult.Failed(
                        failed.Detail,
                        new AttemptedStateFailure(consumer.RackId, FailureCategory(failed), FailureCodes(failed)),
                        prior);
                }
                var effective = Resolver.ResolveAgainst(authored, after, context);

                if (!effective.IsSuccess)
                {
                    return VariableMutationPreflightResult.Failed(effective.Error);
                }

                if (Systems.Selective.SelectiveEffectiveDesignResolver.NewDrawProblem(effective.Design, consumer.Authored, usable, context) is { } undrawable)
                {
                    return VariableMutationPreflightResult.Failed(RackReasonText.Subject(authored.Id, authored.Name) + ": " + undrawable);
                }

                finalReads.UnionWith(ReadSymbols(authored));

                racks.Add(new RackMutation(consumer.RackId, SelectiveStructureCounts.Follow(authored, effective.Design, context), effective.Design, consumer.Siblings));
            }

            var observations = new List<SymbolResultObservation>();
            foreach (var symbol in affected.Where(symbol => !symbol.Equals(changed)))
            {
                observations.Add(SymbolResultObservation.Capture(symbol, SymbolObservationPhase.Before, beforeEvaluation.Result(symbol)));
            }
            foreach (var symbol in affected.Concat(finalReads).Distinct().OrderBy(symbol => symbol))
            {
                observations.Add(SymbolResultObservation.Capture(symbol, SymbolObservationPhase.After, afterEvaluation.Result(symbol)));
            }

            return VariableMutationPreflightResult.Success(
                MutationPlan.Of(mutation, racks, new PlanReadSet(observations, null)));
        }

        /// <summary>
        /// Deletes a variable, and REFUSES while anything still uses it - listing what does. Nothing broken is
        /// ever created: the user unlinks first, or uses the explicit unlink-all-and-delete.
        /// </summary>
        public static VariableMutationPreflightResult Delete(
            ProjectVariablesDocument registry,
            VariableId variableId,
            IReadOnlyList<ProjectVariableScanEntry> entries)
            => Delete(registry, variableId, entries, SelectiveLinkedContext.WithoutProducts);

        /// <summary>The same, with the context of the decision (I-74 Lote 03, Proposal V3 §2.3).</summary>
        internal static VariableMutationPreflightResult Delete(
            ProjectVariablesDocument registry, VariableId variableId, IReadOnlyList<ProjectVariableScanEntry> entries, SelectiveLinkedContext context)
        {
            if (!TryAccredit(registry, out var usable, out var failure))
            {
                return failure;
            }

            if (!usable.TryGetTarget(variableId, out var target))
            {
                return Missing(variableId);
            }

            if (target.VariableType == VariableType.Text) return VariableMutationPreflightResult.Failed(TextElsewhereText);

            var evaluation = RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(usable));
            var dependents = evaluation.DependencyGraph.DirectDependents(SymbolId.ProjectVariable(variableId.Value));
            if (dependents.Count > 0)
            {
                return VariableMutationPreflightResult.Blocked(
                    "No se puede borrar: las definiciones " + string.Join(", ", dependents) + " dependen de " + variableId + ".",
                    Array.Empty<VariableConsumerSummary>());
            }

            var discovery = ProjectVariableConsumerDiscovery.DiscoverConsumers(entries, new[] { variableId }, context);

            if (!discovery.IsSuccess)
            {
                return VariableMutationPreflightResult.Failed(discovery.Error);
            }

            if (ItemsRefusal(entries, variableId, context) is { } items)
            {
                return items;
            }

            if (discovery.Count > 0)
            {
                return VariableMutationPreflightResult.Blocked(
                    "No se puede borrar la variable " + variableId + ": todavia la usan " +
                    discovery.Count + " rack(s). Desvinculalos primero, o usa la accion explicita " +
                    "que desvincula todos materializando el valor y despues borra.",
                    Summarize(discovery, variableId));
            }

            return VariableMutationPreflightResult.Success(
                MutationPlan.Of(RegistryMutation.Remove(variableId), null));
        }

        /// <summary>
        /// The comfortable path, as ONE logical unit: every consumer is unlinked MATERIALIZING its current
        /// effective value - so no rack changes shape - and only then is the variable removed. All or nothing.
        ///
        /// <para>
        /// <b>N properties of the same rack may point at the same variable</b>, and this is where that used to
        /// break: materialising only one of them left the other pointing at a variable about to disappear, so
        /// the operation FABRICATED a broken binding - the exact damage <see cref="Delete"/> refuses to cause -
        /// and reported success. Now the whole set is derived from the single authored authority, materialised
        /// on ONE clone, and emitted as ONE <see cref="RackMutation"/>.
        /// </para>
        /// </summary>
        public static VariableMutationPreflightResult UnlinkAllAndDelete(
            ProjectVariablesDocument registry,
            VariableId variableId,
            IReadOnlyList<ProjectVariableScanEntry> entries)
            => UnlinkAllAndDelete(registry, variableId, entries, SelectiveLinkedContext.WithoutProducts);

        /// <summary>The same, with the context of the decision (I-74 Lote 03, Proposal V3 §2.3).</summary>
        internal static VariableMutationPreflightResult UnlinkAllAndDelete(
            ProjectVariablesDocument registry, VariableId variableId, IReadOnlyList<ProjectVariableScanEntry> entries, SelectiveLinkedContext context)
        {
            if (!TryAccredit(registry, out var usable, out var failure))
            {
                return failure;
            }

            if (!usable.TryGetTarget(variableId, out var target))
            {
                return Missing(variableId);
            }

            if (target.VariableType == VariableType.Text) return VariableMutationPreflightResult.Failed(TextElsewhereText);

            var beforeEvaluation = RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(usable));
            var symbol = SymbolId.ProjectVariable(variableId.Value);
            var definitionDependents = beforeEvaluation.DependencyGraph.DirectDependents(symbol);
            if (definitionDependents.Count > 0)
            {
                return VariableMutationPreflightResult.Blocked(
                    "No se puede borrar: las definiciones " + string.Join(", ", definitionDependents) + " dependen de " + variableId + ".",
                    Array.Empty<VariableConsumerSummary>());
            }

            var discovery = ProjectVariableConsumerDiscovery.DiscoverConsumers(entries, new[] { variableId }, context);

            if (!discovery.IsSuccess)
            {
                return VariableMutationPreflightResult.Failed(discovery.Error);
            }

            if (ClassicLinkedRefusal(discovery) is { } linkedRefusal)
            {
                return VariableMutationPreflightResult.Failed(linkedRefusal);
            }

            if (ItemsRefusal(entries, variableId, context) is { } items)
            {
                return items;
            }

            foreach (var consumer in discovery.Consumers)
            {
                if (consumer.Authored.PropertyValues != null && consumer.Authored.PropertyValues.Values.Any(source =>
                    source != null && string.Equals(source.Kind, SelectivePropertyValueDocument.ExpressionKind, StringComparison.Ordinal) &&
                    source.Expression != null && BoundExpressionDependencies.DirectDependencies(source.Expression).Contains(symbol)))
                {
                    return VariableMutationPreflightResult.Blocked(
                        "No se puede sustituir una dependencia dentro de una expresion de propiedad.",
                        new[] { new VariableConsumerSummary(consumer.RackId, consumer.Authored.Name, Array.Empty<string>()) });
                }
            }

            var mutation = RegistryMutation.Remove(variableId);

            if (!TryAccredit(mutation.ApplyTo(registry), out var after, out var afterFailure))
            {
                return afterFailure;
            }

            var racks = new List<RackMutation>();
            var retainedReads = new HashSet<SymbolId>();

            foreach (var consumer in discovery.Consumers)
            {
                // Effective values are read BEFORE the variable goes away, against the register as it is.
                var current = Resolver.ResolveAgainst(consumer.Authored, usable, context);

                if (!current.IsSuccess)
                {
                    return VariableMutationPreflightResult.Failed(current.Error);
                }

                // P, derived from the ONE authored authority this consumer was already proven to have.
                var properties = SelectiveLinkedPropertyKernel.PropertiesBoundTo(consumer.Authored, variableId);

                if (properties.Count == 0)
                {
                    return VariableMutationPreflightResult.Failed(
                        "El rack " + consumer.RackId + " se detecto como consumidor de " + variableId +
                        " pero no declara ninguna propiedad vinculada a ella.");
                }

                var authored = ProjectVariableCloning.Clone(consumer.Authored);

                foreach (var propertyId in properties)
                {
                    if (!context.Properties.TryGetDescriptor(propertyId, out var descriptor))
                    {
                        return VariableMutationPreflightResult.Failed(
                            "La propiedad '" + propertyId + "' del rack " + consumer.RackId +
                            " no es una que esta version conozca.");
                    }

                    if (!TryMaterialize(descriptor, authored, current.Design, context, out var problem))
                    {
                        return VariableMutationPreflightResult.Failed(problem);
                    }

                    authored.PropertyValues?.Remove(propertyId.Value);
                }

                var effective = Resolver.ResolveAgainst(authored, after, context);

                if (!effective.IsSuccess)
                {
                    return VariableMutationPreflightResult.Failed(effective.Error);
                }

                retainedReads.UnionWith(ReadSymbols(authored));
                racks.Add(new RackMutation(consumer.RackId, SelectiveStructureCounts.Follow(authored, effective.Design, context), effective.Design, consumer.Siblings));
            }

            var observations = new List<SymbolResultObservation>
            {
                SymbolResultObservation.Capture(symbol, SymbolObservationPhase.Before, beforeEvaluation.Result(symbol)),
            };
            var afterEvaluation = RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(after));
            observations.AddRange(retainedReads.Where(read => !read.Equals(symbol)).Select(read =>
                SymbolResultObservation.Capture(read, SymbolObservationPhase.After, afterEvaluation.Result(read))));
            var reads = new PlanReadSet(observations, null);
            return VariableMutationPreflightResult.Success(MutationPlan.Of(mutation, racks, reads));
        }

        // ------------------------------------------------------------------ target-rack (family B)

        /// <summary>
        /// Binds a property to a variable. The authored literal is FROZEN, not replaced; the schema is
        /// promoted; the effective value is the variable's from this moment on.
        ///
        /// <para>
        /// Compatibility is checked HERE, in Application, and not left to whatever the UI happened to offer: a
        /// filter is a convenience, never a boundary. A target of the wrong type is refused.
        /// </para>
        /// <para>
        /// If ANOTHER property of the same rack is broken the operation fails with an empty plan. That is
        /// deliberate: the executor redraws from a COMPLETE effective design, and while something else is
        /// unresolvable there is none.
        /// </para>
        /// </summary>
        public static VariableMutationPreflightResult Link(
            ProjectVariablesDocument registry,
            string rackId,
            PropertyId propertyId,
            VariableId variableId,
            IReadOnlyList<ProjectVariableScanEntry> entries)
            => Link(registry, rackId, propertyId, variableId, entries, SelectiveLinkedContext.WithoutProducts);

        /// <summary>The same, with the context of the decision (I-74 Lote 03, Proposal V3 §2.3).</summary>
        internal static VariableMutationPreflightResult Link(
            ProjectVariablesDocument registry, string rackId, PropertyId propertyId, VariableId variableId,
            IReadOnlyList<ProjectVariableScanEntry> entries, SelectiveLinkedContext context)
        {
            if (!TryAccredit(registry, out var usable, out var failure))
            {
                return failure;
            }

            if (!context.Properties.TryGetDescriptor(propertyId, out var descriptor))
            {
                return VariableMutationPreflightResult.Failed(
                    "La propiedad '" + propertyId + "' no es una que esta version conozca.");
            }

            if (!usable.TryGetTarget(variableId, out var target))
            {
                return Missing(variableId);
            }

            if (!VariableTypes.Takes(descriptor.VariableType, target.VariableType)) // a number takes any number (I-74 Lote 26, ADR-0080)
            {
                return VariableMutationPreflightResult.Failed(
                    "La propiedad '" + propertyId + "' exige una variable de tipo " + descriptor.VariableType +
                    ", pero '" + variableId + "' es de tipo " + target.VariableType + ".");
            }

            if (!TryRack(entries, rackId, out var consumer, out var rackFailure))
            {
                return rackFailure;
            }

            var authored = ProjectVariableCloning.Clone(consumer.Authored);

            authored.PropertyValues ??= new Dictionary<string, SelectivePropertyValueDocument>();
            authored.PropertyValues[propertyId.Value] =
                SelectivePropertyValueDocument.ToProjectVariable(variableId.Value);
            authored.SchemaVersion = SelectiveDesignSchema.ResolveWriteVersion(authored.SchemaVersion, true);

            var effective = Resolver.ResolveAgainst(authored, usable, context);
            var evaluation = RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(usable));
            var linkReads = new PlanReadSet(ReadSymbols(authored).Select(read =>
                SymbolResultObservation.Capture(read, SymbolObservationPhase.After, evaluation.Result(read))), null);

            return effective.IsSuccess
                ? VariableMutationPreflightResult.Success(
                    MutationPlan.Of(
                        RegistryMutation.None,
                        new[] { new RackMutation(consumer.RackId, SelectiveStructureCounts.Follow(authored, effective.Design, context), effective.Design, consumer.Siblings) },
                        linkReads))
                : VariableMutationPreflightResult.Failed(effective.Error);
        }

        /// <summary>
        /// Unbinds a HEALTHY binding by writing the CURRENT EFFECTIVE value into THAT property's literal, which
        /// is what makes the geometric effect nil. Writing the old literal back instead would make the rack
        /// jump, and that is the easy bug this step exists to avoid.
        ///
        /// <para>
        /// The value lands on the DESCRIBED property's field, not on a fixed one: before this gate the
        /// materialisation wrote a single hardcoded field regardless of which property was being unlinked.
        /// </para>
        /// <para>
        /// A broken reference does not come through here: there is no effective value to materialize, and
        /// pretending the frozen literal is one would be the silent fallback the contract forbids. That case is
        /// the rack-scoped repair.
        /// </para>
        /// </summary>
        public static VariableMutationPreflightResult Unlink(
            ProjectVariablesDocument registry,
            string rackId,
            PropertyId propertyId,
            IReadOnlyList<ProjectVariableScanEntry> entries)
            => Unlink(registry, rackId, propertyId, entries, SelectiveLinkedContext.WithoutProducts);

        /// <summary>The same, with the context of the decision (I-74 Lote 03, Proposal V3 §2.3).</summary>
        internal static VariableMutationPreflightResult Unlink(
            ProjectVariablesDocument registry, string rackId, PropertyId propertyId,
            IReadOnlyList<ProjectVariableScanEntry> entries, SelectiveLinkedContext context)
        {
            if (!TryAccredit(registry, out var usable, out var failure))
            {
                return failure;
            }

            if (!context.Properties.TryGetDescriptor(propertyId, out var descriptor))
            {
                return VariableMutationPreflightResult.Failed(
                    "La propiedad '" + propertyId + "' no es una que esta version conozca.");
            }

            if (!TryRack(entries, rackId, out var consumer, out var rackFailure))
            {
                return rackFailure;
            }

            if (!consumer.Authored.HasBindingEntry(propertyId))
            {
                return NotBound(rackId, propertyId);
            }

            var current = Resolver.ResolveAgainst(consumer.Authored, usable, context);

            if (!current.IsSuccess)
            {
                return VariableMutationPreflightResult.Failed(
                    current.Error + " Desvincular exige un valor efectivo que materializar; para un vinculo " +
                    "roto usa la reparacion explicita.");
            }

            var authored = ProjectVariableCloning.Clone(consumer.Authored);
            var removedSource = consumer.Authored.PropertyValues[propertyId.Value];

            // The ACTIVE step, now per property. Leaving the old literal here is the same as never having
            // bound the rack; writing another property's field would move the wrong geometry.
            if (!TryMaterialize(descriptor, authored, current.Design, context, out var problem))
            {
                return VariableMutationPreflightResult.Failed(problem);
            }

            authored.PropertyValues.Remove(propertyId.Value);

            var effective = Resolver.ResolveAgainst(authored, usable, context);
            var evaluation = RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(usable));
            var removedDocument = new SelectivePalletDesignDocument
            {
                PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
                {
                    [propertyId.Value] = removedSource,
                },
            };
            var unlinkObservations = ReadSymbols(removedDocument).Select(read =>
                    SymbolResultObservation.Capture(read, SymbolObservationPhase.Before, evaluation.Result(read)))
                .Concat(ReadSymbols(authored).Select(read =>
                    SymbolResultObservation.Capture(read, SymbolObservationPhase.After, evaluation.Result(read))));
            var unlinkReads = new PlanReadSet(unlinkObservations, null);

            return effective.IsSuccess
                ? VariableMutationPreflightResult.Success(
                    MutationPlan.Of(
                        RegistryMutation.None,
                        new[] { new RackMutation(consumer.RackId, SelectiveStructureCounts.Follow(authored, effective.Design, context), effective.Design, consumer.Siblings) },
                        unlinkReads))
                : VariableMutationPreflightResult.Failed(effective.Error);
        }

        /// <summary>
        /// Repairs the BROKEN references of a RACK, all of them, as one unit (I-48 G4B, Proposal V8 V3-R01).
        ///
        /// <para>
        /// <b>Repair is rack-scoped, and it has to be.</b> A <see cref="RackMutation"/> carries a COMPLETE
        /// effective design and the executor redraws every view from it, so while any other reference of the
        /// same rack is unresolvable there is nothing to hand it. That is why a per-property repair used to
        /// DEADLOCK a rack with two broken bindings: it removed one and then failed the whole-document check,
        /// leaving the rack neither editable nor repairable.
        /// </para>
        /// <para>
        /// Every guarantee of the accepted contract survives: a broken reference has NO effective value; there
        /// is no automatic fallback; the action is explicit and warned over the COMPLETE set; it uses the
        /// STORED literals and does not touch them; it removes the broken bindings; it keeps the promoted
        /// schema; and only AFTER they are gone do those literals govern again.
        /// </para>
        /// <para>
        /// ANY fatal state - unknown property, malformed reference, incompatible target - blocks the WHOLE
        /// rack. Those are not repairable, and offering a partial remedy would promise what the executor
        /// rejects.
        /// </para>
        /// </summary>
        public static VariableMutationPreflightResult RepairBrokenRack(
            ProjectVariablesDocument registry,
            string rackId,
            IReadOnlyList<ProjectVariableScanEntry> entries,
            bool confirmed)
            => RepairBrokenRack(registry, rackId, entries, confirmed, SelectiveLinkedContext.WithoutProducts);

        /// <summary>The same, with the context of the decision (I-74 Lote 03, Proposal V3 §2.3).</summary>
        internal static VariableMutationPreflightResult RepairBrokenRack(
            ProjectVariablesDocument registry, string rackId, IReadOnlyList<ProjectVariableScanEntry> entries, bool confirmed, SelectiveLinkedContext context)
        {
            if (!TryAccredit(registry, out var usable, out var failure))
            {
                return failure;
            }

            if (!TryRack(entries, rackId, out var consumer, out var rackFailure))
            {
                return rackFailure;
            }

            var assessment = SelectiveLinkedPropertyKernel.Assess(consumer.Authored, context, usable);

            if (assessment.IsBlocked)
            {
                return VariableMutationPreflightResult.Failed(
                    "El rack " + rackId + " no se puede reparar: " + assessment.BlockingReason +
                    " Mientras exista ese estado no hay diseno efectivo completo que dibujar.");
            }

            if (assessment.Missing.Count == 0)
            {
                return VariableMutationPreflightResult.Failed(
                    "El rack " + rackId + " no tiene vinculos rotos que reparar. Para quitar un vinculo sano " +
                    "sin cambiar la geometria, desvincula.");
            }

            if (!confirmed)
            {
                var detalle = new List<string>();

                foreach (var missing in assessment.Missing)
                {
                    var literal = SelectiveLinkedValues.IsEmpty(missing.PropertyId, consumer.Authored, context) ? "automatico"
                        : context.Properties.TryGetDescriptor(missing.PropertyId, out var descriptor)
                        ? SelectiveLinkedValues.Value(descriptor, consumer.Authored, context)?.ToString(
                            System.Globalization.CultureInfo.InvariantCulture) ?? "?"
                        : "?";

                    detalle.Add(
                        "'" + missing.PropertyId + "' -> '" + missing.RawVariableId +
                        "' (valor tras reparar " + literal + ")");
                }

                return VariableMutationPreflightResult.Failed(
                    "El rack " + rackId + " tiene " + assessment.Missing.Count + " vinculo(s) roto(s): " +
                    string.Join("; ", detalle) + ". NO hay valor efectivo que materializar; reparar usara esos " +
                    "valores y la geometria puede cambiar. Requiere confirmacion explicita del " +
                    "conjunto completo.");
            }

            var authored = ProjectVariableCloning.Clone(consumer.Authored);

            foreach (var missing in assessment.Missing)
            {
                // El literal almacenado NO se toca; lo que se retira es el binding. Solo entonces gobierna.
                authored.PropertyValues.Remove(missing.PropertyId.Value);
                // I-74 Lote 07 (re-revisión, A): un larguero que vuelve a gobernar lo hace con un peralte que admite.
                if (context.Properties.TryGetDescriptor(missing.PropertyId, out var row)) SelectiveLinkedValues.AdmitPeralte(row, authored, context);
            }

            // I-74 Lote 13 con I-76: un «larguero a piso» que vuelve a gobernar lleva el tope y la parrilla que dan las plantillas de su frente.
            if (authored.SystemTemplates is { Count: > 0 } && Resolver.ResolveAgainst(authored, usable, context) is { IsSuccess: true } repaired)
            {
                foreach (var missing in assessment.Missing)
                {
                    if (context.Properties.TryGetDescriptor(missing.PropertyId, out var row))
                        RackCad.Application.VentanaRackCad.SelectiveTemplateLinkGuard.KeepSafety(row, authored, repaired.Design, context);
                }
            }

            var effective = Resolver.ResolveAgainst(authored, usable, context);

            var decisions = assessment.Missing.Select(item => RepairDecisionObservation.Capture(
                consumer.RackId, item.PropertyId, consumer.Authored.PropertyValues[item.PropertyToken], item.RepairReason)).ToArray();
            var evaluation = RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(usable));
            var retainedObservations = ReadSymbols(authored).Select(read =>
                SymbolResultObservation.Capture(read, SymbolObservationPhase.After, evaluation.Result(read)));

            return effective.IsSuccess
                ? VariableMutationPreflightResult.Success(
                    MutationPlan.Of(
                        RegistryMutation.None,
                        new[] { new RackMutation(consumer.RackId, SelectiveStructureCounts.Follow(authored, effective.Design, context), effective.Design, consumer.Siblings) },
                        new PlanReadSet(retainedObservations, decisions)))
                : VariableMutationPreflightResult.Failed(effective.Error);
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Writes as the literal of <paramref name="authored"/> what the property is worth in <paramref name="effective"/>.</summary>
        internal static bool TryMaterialize(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, SelectivePalletDesign effective,
            SelectiveLinkedContext context, out string problem)
        {
            if (!SelectiveLinkedValues.TryWrite(row, authored, SelectiveLinkedValues.Value(row, effective, context).GetValueOrDefault(), context, out problem))
                return false;

            // I-74 Lote 07 (re-revisión, A): «conserva su valor de ahora» is the larguero with the peralte it has now.
            SelectiveLinkedValues.KeepPeralte(row, authored, effective);
            // I-74 Lote 13 with I-76: and a «larguero a piso» keeps the tope and the parrilla that the templates of its front give.
            RackCad.Application.VentanaRackCad.SelectiveTemplateLinkGuard.KeepSafety(row, authored, effective, context);
            return true;
        }

        internal static IReadOnlyList<SymbolId> ReadSymbols(SelectivePalletDesignDocument authored)
        {
            var symbols = new SortedSet<SymbolId>();
            if (authored?.PropertyValues == null)
            {
                return symbols.ToArray();
            }
            foreach (var source in authored.PropertyValues.Values)
            {
                if (source == null)
                {
                    continue;
                }
                if (string.Equals(source.Kind, SelectivePropertyValueDocument.ProjectVariableKind, StringComparison.Ordinal) &&
                    VariableId.TryParse(source.VariableId, out var variableId))
                {
                    symbols.Add(SymbolId.ProjectVariable(variableId.Value));
                }
                else if (string.Equals(source.Kind, SelectivePropertyValueDocument.ExpressionKind, StringComparison.Ordinal) &&
                         source.Expression != null)
                {
                    symbols.UnionWith(BoundExpressionDependencies.DirectDependencies(source.Expression));
                }
            }
            return symbols.ToArray();
        }

        private static BindingInspection FirstFailedBinding(
            SelectivePalletDesignDocument authored,
            SelectiveLinkedContext context,
            UsableProjectVariablesRegistry registry,
            RegistryEvaluation evaluation)
        {
            if (authored?.PropertyValues == null)
            {
                return null;
            }

            foreach (var entry in authored.PropertyValues.OrderBy(item => item.Key, StringComparer.Ordinal))
            {
                var inspection = LinkedPropertyInspection.InspectBinding(
                    entry.Key, entry.Value, authored, context, registry, evaluation);
                if (!inspection.IsHealthy)
                {
                    return inspection;
                }
            }
            return null;
        }

        private static IEnumerable<string> PriorReasons(
            SelectivePalletDesignDocument authored,
            SelectiveLinkedContext context,
            UsableProjectVariablesRegistry registry,
            RegistryEvaluation evaluation,
            PropertyId attemptedProperty)
        {
            if (authored?.PropertyValues == null)
            {
                return Array.Empty<string>();
            }
            var otherInvalid = authored.PropertyValues.Any(entry =>
            {
                var inspection = LinkedPropertyInspection.InspectBinding(
                    entry.Key, entry.Value, authored, context, registry, evaluation);
                return !inspection.PropertyId.Equals(attemptedProperty) && !inspection.IsHealthy;
            });
            return otherInvalid ? new[] { "OtherInvalidSources" } : Array.Empty<string>();
        }

        private static string FailureCategory(BindingInspection inspection)
        {
            if (inspection.Outcome == BindingInspectionOutcome.RepairableDomain)
            {
                return "OutOfRange";
            }
            if (inspection.RepairReason?.IntrinsicSignatures.Any(value =>
                value.Code == ExpressionDiagnosticCode.DivisionByZero) == true)
            {
                return "DivisionByZero";
            }
            if (inspection.RepairReason?.FailedReads.Values.SelectMany(value => value)
                .Any(root => root.Code == ExpressionDiagnosticCode.DivisionByZero) == true)
            {
                return "DivisionByZero";
            }
            return inspection.Outcome.ToString();
        }

        private static IEnumerable<string> FailureCodes(BindingInspection inspection)
        {
            if (inspection.Outcome == BindingInspectionOutcome.RepairableDomain)
            {
                return new[] { "OutOfRange" };
            }
            var intrinsic = inspection.RepairReason?.IntrinsicSignatures.Select(value => value.Code.ToString())
                ?? Array.Empty<string>();
            return intrinsic.Concat(inspection.RepairReason?.FailedReads.Values.SelectMany(value => value)
                .Select(root => root.Code.ToString()) ?? Array.Empty<string>());
        }

        private static readonly SelectiveEffectiveDesignResolver Resolver = new SelectiveEffectiveDesignResolver();

        private static bool TryRack(
            IReadOnlyList<ProjectVariableScanEntry> entries,
            string rackId,
            out ProjectVariableConsumer consumer,
            out VariableMutationPreflightResult failure)
        {
            consumer = null;
            failure = null;

            // I-74 Lote 15: the classic window of variables repairs and unlinks no rack whose links travel in its design, though it lists its broken links.
            var linked = entries?.FirstOrDefault(entry => entry is { HoldsItsLinks: true } && string.Equals(entry.RackId, rackId, StringComparison.OrdinalIgnoreCase));
            if (linked != null)
            {
                failure = VariableMutationPreflightResult.Failed(RackReasonText.Subject(rackId, linked.Envelope?.Name)
                    + " es " + linked.SystemName + ": haz el cambio en la página «Variables» de la ventana RackCad.");
                return false;
            }

            var resolved = ProjectVariableConsumerDiscovery.ResolveTargetRack(entries, rackId);

            if (!resolved.IsSuccess)
            {
                failure = VariableMutationPreflightResult.Failed(resolved.Error);
                return false;
            }

            consumer = resolved.Consumers[0];
            return true;
        }

        /// <summary>
        /// The consumers of a variable, named the way a user can act on them. Public since I-47 G16: the
        /// central window presents exactly this, and building a second version of it there would be a second
        /// answer to the same question.
        /// </summary>
        public static IReadOnlyList<VariableConsumerSummary> Summarize(
            IReadOnlyList<ProjectVariableConsumer> consumers,
            VariableId variableId)
        {
            var summaries = new List<VariableConsumerSummary>();
            var symbol = SymbolId.ProjectVariable(variableId.Value);

            foreach (var consumer in consumers)
            {
                var properties = new List<string>();
                var formulas = new List<string>();

                if (consumer.Authored.PropertyValues != null)
                {
                    foreach (var entry in consumer.Authored.PropertyValues)
                    {
                        if (entry.Value != null &&
                            VariableId.TryParse(entry.Value.VariableId, out var id) &&
                            id.Equals(variableId))
                        {
                            properties.Add(entry.Key);
                        }
                        else if (entry.Value != null
                                 && string.Equals(entry.Value.Kind, SelectivePropertyValueDocument.ExpressionKind, StringComparison.Ordinal)
                                 && entry.Value.Expression != null
                                 && BoundExpressionDependencies.DirectDependencies(entry.Value.Expression).Contains(symbol))
                        {
                            formulas.Add(entry.Key);
                        }
                    }
                }

                summaries.Add(new VariableConsumerSummary(consumer.RackId, consumer.Authored.Name, properties, formulas));
            }

            return summaries;
        }

        /// <summary>The racks of a discovery, of every system, with the fields of each one that use the variable (I-74 Lote 15).</summary>
        internal static IReadOnlyList<VariableConsumerSummary> Summarize(ConsumerDiscoveryResult discovery, VariableId variableId)
            => Summarize(discovery.Consumers, variableId).Concat(LinkedVariableRacks.Summarize(discovery.Linked, variableId)).ToList();

        // I-74 Lote 15 (ADR-0064 with ADR-0052): the classic window of variables writes no rack whose links travel in its design; the page «Variables» does.
        private static string ClassicLinkedRefusal(ConsumerDiscoveryResult discovery)
            => discovery.Linked.Count == 0 ? null
                : RackReasonText.Subject(discovery.Linked[0].RackId, discovery.Linked[0].Name)
                  + " es " + discovery.Linked[0].Design.SystemName + " y usa esta variable: haz el cambio en la página «Variables» de la ventana RackCad.";

        // I-77 (ADR-0063): the formula of an item of the BOM has no number to keep, so its variable is neither deleted nor unlinked.
        private static VariableMutationPreflightResult ItemsRefusal(
            IReadOnlyList<ProjectVariableScanEntry> entries, VariableId variableId, SelectiveLinkedContext context)
        {
            var uses = BomItemLinks.UsesOf(entries, variableId, context.Products);
            return BomItemLinks.RemovalRefusal(uses) is { } refusal
                ? VariableMutationPreflightResult.Blocked(refusal, BomItemLinks.With(Array.Empty<VariableConsumerSummary>(), uses))
                : null;
        }

        private static VariableMutationPreflightResult Missing(VariableId variableId)
            => VariableMutationPreflightResult.Failed(
                "La variable de proyecto '" + variableId + "' no existe en este dibujo.");

        private static VariableMutationPreflightResult NotBound(string rackId, PropertyId propertyId)
            => VariableMutationPreflightResult.Failed(
                "La propiedad '" + propertyId + "' del rack " + rackId + " no está vinculada a ninguna variable.");
    }

    /// <summary>Marker for a property expression that prevents destructive substitution during delete.</summary>
    public sealed class ExpressionDependent
    {
    }
}
