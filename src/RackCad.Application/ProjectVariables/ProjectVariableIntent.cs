using System.Collections.Generic;
using RackCad.Application.Persistence;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>What the user asked the central window to do.</summary>
    public enum ProjectVariableIntentKind
    {
        Create = 1,

        Rename = 2,

        ChangeValue = 3,

        Delete = 4,

        UnlinkAllAndDelete = 5,

        RepairBroken = 6,

        ChangeDefinition = 7,
    }

    /// <summary>
    /// One request from the window, addressed by IDENTITY (I-47 G16).
    ///
    /// <para>
    /// The name never addresses anything. It is the one field a user edits freely, so an operation routed by
    /// name would move the moment somebody renamed a variable — and a rename would stop being the harmless,
    /// registry-only change that the id being independent of the name exists to make it.
    /// </para>
    /// <para>
    /// <see cref="Create"/> carries no id on purpose: minting one is the preflight's job, so the window cannot
    /// invent an identity the register never agreed to.
    /// </para>
    /// </summary>
    public sealed class ProjectVariableIntent
    {
        private ProjectVariableIntent(
            ProjectVariableIntentKind kind,
            VariableId variableId,
            string name,
            double value,
            string rackId,
            string propertyId,
            bool confirmed,
            VariableDefinition definition = null)
        {
            Kind = kind;
            VariableId = variableId;
            Name = name;
            Value = value;
            RackId = rackId;
            PropertyId = propertyId;
            Confirmed = confirmed;
            Definition = definition;
        }

        public ProjectVariableIntentKind Kind { get; }

        /// <summary>The variable the operation is about. Default for <see cref="Create"/> and repairs.</summary>
        public VariableId VariableId { get; }

        public string Name { get; }

        public double Value { get; }

        /// <summary>The rack, for a repair. Null otherwise.</summary>
        public string RackId { get; }

        /// <summary>The bound property, for a repair. Null otherwise.</summary>
        public string PropertyId { get; }

        /// <summary>Whether the user confirmed an irreversible action. False by default, always.</summary>
        public bool Confirmed { get; }

        public VariableDefinition Definition { get; }

        public static ProjectVariableIntent Create(string name, double value)
            => new ProjectVariableIntent(ProjectVariableIntentKind.Create, default, name, value, null, null, false);

        public static ProjectVariableIntent Create(string name, VariableDefinition definition)
            => new ProjectVariableIntent(
                ProjectVariableIntentKind.Create,
                default,
                name,
                definition != null && definition.Kind == VariableDefinitionKind.Literal
                    ? definition.LiteralValue
                    : 0.0,
                null,
                null,
                false,
                definition ?? throw new System.ArgumentNullException(nameof(definition)));

        public static ProjectVariableIntent Rename(VariableId variableId, string name)
            => new ProjectVariableIntent(ProjectVariableIntentKind.Rename, variableId, name, 0.0, null, null, false);

        public static ProjectVariableIntent ChangeValue(VariableId variableId, double value)
            => new ProjectVariableIntent(ProjectVariableIntentKind.ChangeValue, variableId, null, value, null, null, false);

        public static ProjectVariableIntent ChangeDefinition(VariableId variableId, VariableDefinition definition)
            => new ProjectVariableIntent(
                ProjectVariableIntentKind.ChangeDefinition,
                variableId,
                null,
                definition != null && definition.Kind == VariableDefinitionKind.Literal
                    ? definition.LiteralValue
                    : 0.0,
                null,
                null,
                false,
                definition ?? throw new System.ArgumentNullException(nameof(definition)));

        public static ProjectVariableIntent Delete(VariableId variableId)
            => new ProjectVariableIntent(ProjectVariableIntentKind.Delete, variableId, null, 0.0, null, null, false);

        public static ProjectVariableIntent UnlinkAllAndDelete(VariableId variableId, bool confirmed)
            => new ProjectVariableIntent(
                ProjectVariableIntentKind.UnlinkAllAndDelete, variableId, null, 0.0, null, null, confirmed);

        /// <summary>
        /// Asks to repair a RACK. There is no property parameter on purpose: the unit of repair is the rack,
        /// and accepting one would invite a caller to believe it narrows the set.
        /// </summary>
        public static ProjectVariableIntent RepairBroken(string rackId, bool confirmed)
            => new ProjectVariableIntent(
                ProjectVariableIntentKind.RepairBroken, default, null, 0.0, rackId, null, confirmed);
    }

    /// <summary>
    /// The single mapping from an intent to the semantic preflight that already exists (I-47 G16).
    ///
    /// <para>
    /// It is one <c>switch</c> and nothing else, and that is the whole point: G16 adds a surface, not a second
    /// set of rules. Finding consumers, resolving effective values, materialising an unlink, refusing a delete
    /// and repairing are all G5/G6 answers, and a loop in the Plugin re-deriving any of them would be a rule
    /// that nobody can prove.
    /// </para>
    /// <para>
    /// The one decision made here is the confirmation gate on unlink-all-and-delete: it removes every binding
    /// in the drawing, and the preflight has no way to know whether the user was told.
    /// </para>
    /// </summary>
    public static class ProjectVariableIntentPreflight
    {
        public static VariableMutationPreflightResult Run(
            ProjectVariableIntent intent,
            ProjectVariablesDocument registry,
            IReadOnlyList<ProjectVariableScanEntry> entries)
            => Run(intent, registry, entries, SelectiveLinkedContext.WithoutProducts);

        /// <summary>The same, with the context of the decision (I-74 Lote 03, Proposal V3 §2.3).</summary>
        public static VariableMutationPreflightResult Run(
            ProjectVariableIntent intent, ProjectVariablesDocument registry, IReadOnlyList<ProjectVariableScanEntry> entries,
            SelectiveLinkedContext context)
        {
            if (intent == null)
            {
                return VariableMutationPreflightResult.Failed("No hay ninguna operación que ejecutar.");
            }

            switch (intent.Kind)
            {
                case ProjectVariableIntentKind.Create:
                    return ProjectVariableMutationPreflight.Create(
                        registry,
                        intent.Name,
                        VariableType.Length,
                        intent.Definition ?? VariableDefinition.Literal(intent.Value));

                case ProjectVariableIntentKind.Rename:
                    return ProjectVariableMutationPreflight.Rename(registry, intent.VariableId, intent.Name);

                case ProjectVariableIntentKind.ChangeValue:
                    return ProjectVariableMutationPreflight.ChangeValue(
                        registry, intent.VariableId, VariableDefinition.Literal(intent.Value), entries, context);

                case ProjectVariableIntentKind.ChangeDefinition:
                    return ProjectVariableMutationPreflight.ChangeDefinition(
                        registry, intent.VariableId, intent.Definition, entries, context);

                case ProjectVariableIntentKind.Delete:
                    return ProjectVariableMutationPreflight.Delete(registry, intent.VariableId, entries, context);

                case ProjectVariableIntentKind.UnlinkAllAndDelete:
                    if (!intent.Confirmed)
                    {
                        return VariableMutationPreflightResult.Failed(
                            "Desvincular todos y eliminar quita el vínculo de TODOS los racks que usan la " +
                            "variable y después la borra. Hace falta confirmarlo explícitamente.");
                    }

                    return ProjectVariableMutationPreflight.UnlinkAllAndDelete(registry, intent.VariableId, entries, context);

                case ProjectVariableIntentKind.RepairBroken:
                    // RACK-SCOPED (I-48 G4B). The PropertyId a diagnostic row happens to carry is provenance
                    // metadata for the message, never the scope: repair acts on EVERY broken reference of the
                    // rack, because a partial repair cannot produce the complete effective design the executor
                    // redraws from.
                    return ProjectVariableMutationPreflight.RepairBrokenRack(
                        registry, intent.RackId, entries, intent.Confirmed, context);

                default:
                    return VariableMutationPreflightResult.Failed("Operación no reconocida.");
            }
        }
    }
}
