using System;
using System.Collections.Generic;
using System.Text.Json;
using RackCad.Application.Persistence;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>What an operation does to the drawing's register.</summary>
    public enum RegistryMutationKind
    {
        /// <summary>Nothing. A blocked operation mutates neither the register nor a rack.</summary>
        None = 0,

        Add = 1,
        Rename = 2,
        ChangeValue = 3,
        Remove = 4,

        /// <summary>
        /// I-64 A-14, cuarta tanda (va), VA-02: the whole register is replaced by the result of a batch of the page «Variables»
        /// (<see cref="ProjectVariablesBatch"/>), and only over the register the batch was planned against. Declared change: before it,
        /// Application planned one operation at a time.
        /// </summary>
        Replace = 5,
    }

    /// <summary>
    /// The change one operation makes to the register, described rather than performed.
    ///
    /// <para><see cref="ApplyTo"/> is pure and returns a NEW document: nothing about planning may touch the
    /// register the caller handed in, because a plan that mutated its own input would already have committed
    /// half the operation before anyone decided to run it.</para>
    /// </summary>
    public sealed class RegistryMutation
    {
        private RegistryMutation(
            RegistryMutationKind kind,
            VariableId variableId,
            string name,
            VariableType type,
            VariableDefinition definition,
            VariableDefinition expectedDefinition = null)
        {
            Kind = kind;
            VariableId = variableId;
            Name = name;
            Type = type;
            Definition = definition;
            ExpectedDefinition = expectedDefinition;
        }

        public RegistryMutationKind Kind { get; }

        public VariableId VariableId { get; }

        /// <summary>The name to write. Set for <see cref="RegistryMutationKind.Add"/> and <see cref="RegistryMutationKind.Rename"/>.</summary>
        public string Name { get; }

        public VariableType Type { get; }

        /// <summary>The definition to write. Set for <see cref="RegistryMutationKind.Add"/> and <see cref="RegistryMutationKind.ChangeValue"/>.</summary>
        public VariableDefinition Definition { get; }

        internal VariableDefinition ExpectedDefinition { get; }

        /// <summary>The register a <see cref="RegistryMutationKind.Replace"/> writes. Null for every other kind.</summary>
        internal ProjectVariablesDocument Replacement { get; private set; }

        /// <summary>The register a <see cref="RegistryMutationKind.Replace"/> was planned against; the commit re-read must be it.</summary>
        internal ProjectVariablesDocument ExpectedBase { get; private set; }

        /// <summary>
        /// VA-02 (cuarta tanda, va): the register that a batch of the page «Variables» leaves, over the register it was planned against.
        /// Both are copies, so nothing the caller keeps reaches the plan.
        /// </summary>
        internal static RegistryMutation Replace(ProjectVariablesDocument replacement, ProjectVariablesDocument expectedBase)
            => new RegistryMutation(RegistryMutationKind.Replace, default, null, VariableType.Length, null)
            {
                Replacement = ProjectVariableCloning.Clone(replacement) ?? ProjectVariablesDocument.CreateNew(),
                ExpectedBase = ProjectVariableCloning.Clone(expectedBase),
            };

        public static RegistryMutation None { get; } =
            new RegistryMutation(RegistryMutationKind.None, default, null, VariableType.Length, null);

        public static RegistryMutation Add(ProjectVariable variable)
            => new RegistryMutation(
                RegistryMutationKind.Add,
                variable.Id,
                variable.Name,
                variable.Type,
                variable.Definition);

        public static RegistryMutation Rename(VariableId id, string name)
            => new RegistryMutation(RegistryMutationKind.Rename, id, name, VariableType.Length, null);

        public static RegistryMutation ChangeValue(VariableId id, VariableDefinition definition)
            => new RegistryMutation(RegistryMutationKind.ChangeValue, id, null, VariableType.Length, definition);

        internal static RegistryMutation ChangeValue(
            VariableId id, VariableDefinition definition, VariableDefinition expectedDefinition)
            => new RegistryMutation(
                RegistryMutationKind.ChangeValue, id, null, VariableType.Length, definition, expectedDefinition);

        public static RegistryMutation Remove(VariableId id)
            => new RegistryMutation(RegistryMutationKind.Remove, id, null, VariableType.Length, null);

        /// <summary>
        /// Applies this change to a COPY of <paramref name="registry"/>, leaving the original untouched.
        ///
        /// <para>
        /// INTERNAL since I-48 G4B, and that is the point. A raw read is not an authority: applying a change to
        /// one skips the identity precondition, and with a duplicated <see cref="VariableId"/> a Remove deletes
        /// BOTH entries. Making it internal means the executor cannot reach it at all — the guarantee is a
        /// compile error rather than a review habit. Commits go through
        /// <see cref="RegistryCommit.Prepare"/>, which accredits first.
        /// </para>
        /// </summary>
        internal ProjectVariablesDocument ApplyTo(ProjectVariablesDocument registry)
        {
            var next = ProjectVariableCloning.Clone(registry) ?? ProjectVariablesDocument.CreateNew();

            next.Variables ??= new List<ProjectVariableDocument>();

            switch (Kind)
            {
                case RegistryMutationKind.Replace:
                    // VA-02: the batch already decided the whole register; what it is applied over was checked by the commit.
                    return ProjectVariableCloning.Clone(Replacement) ?? ProjectVariablesDocument.CreateNew();

                case RegistryMutationKind.Add:
                    next.Variables.Add(new ProjectVariableDocument
                    {
                        VariableId = VariableId.Value,
                        Name = Name,
                        Type = Type.ToString(),
                        Definition = ProjectVariableDefinitionDocument.From(Definition, Type),
                    });
                    break;

                case RegistryMutationKind.Rename:
                    var toRename = Find(next);

                    if (toRename != null)
                    {
                        toRename.Name = Name;
                    }

                    break;

                case RegistryMutationKind.ChangeValue:
                    var toChange = Find(next);

                    if (toChange != null)
                    {
                        // A variable of a list writes the text of its option (I-74 Lote 07, ADR-0059); its type is the stored one.
                        toChange.Definition = VariableTypes.TryParseToken(toChange.Type, out var storedType)
                            ? ProjectVariableDefinitionDocument.From(Definition, storedType)
                            : ProjectVariableDefinitionDocument.From(Definition);
                    }

                    break;

                case RegistryMutationKind.Remove:
                    next.Variables.RemoveAll(
                        entry => string.Equals(entry?.VariableId, VariableId.Value, StringComparison.OrdinalIgnoreCase));
                    break;
            }

            return next;
        }

        private ProjectVariableDocument Find(ProjectVariablesDocument registry)
            => registry.Variables.Find(
                entry => string.Equals(entry?.VariableId, VariableId.Value, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>What one rack has to end up looking like.</summary>
    public sealed class RackMutation
    {
        public RackMutation(
            string rackId,
            SelectivePalletDesignDocument authoredOutput,
            SelectivePalletDesign effectiveOutput,
            IReadOnlyList<ProjectVariableScanEntry> destinations)
        {
            RackId = rackId;
            AuthoredOutput = authoredOutput;
            EffectiveOutput = effectiveOutput;
            Destinations = destinations;
        }

        public string RackId { get; }

        /// <summary>The authored document to persist. ONE per rack, not one per view.</summary>
        public SelectivePalletDesignDocument AuthoredOutput { get; }

        /// <summary>The effective design the geometry has to reflect.</summary>
        public SelectivePalletDesign EffectiveOutput { get; }

        /// <summary>
        /// Every present view of the rack. These are LOGICAL destinations: the plan says which views must end
        /// up carrying the result, not how a drawing reaches them.
        /// </summary>
        public IReadOnlyList<ProjectVariableScanEntry> Destinations { get; }
    }

    /// <summary>
    /// The SEMANTIC mutations an operation intends — and nothing else.
    ///
    /// <para>
    /// It carries no <c>ObjectId</c>, no <c>Database</c>, no <c>Transaction</c>, no <c>BlockTableRecord</c>
    /// and no <c>Editor</c>. That is what makes the promise "zero mutation on failure" provable in the Core
    /// suite instead of merely asserted: the plan says WHAT must change, and a later gate decides HOW it is
    /// written.
    /// </para>
    /// <para>
    /// The rule without exception: a failed preflight leaves an EMPTY plan. Not a partial one, not one with
    /// the racks that did pass.
    /// </para>
    /// </summary>
    public sealed class MutationPlan
    {
        private static readonly RackMutation[] NoRacks = new RackMutation[0];

        private MutationPlan(
            RegistryMutation registryMutation,
            IReadOnlyList<RackMutation> rackMutations,
            PlanReadSet planReadSet,
            IReadOnlyList<LinkedRackMutation> linkedMutations = null,
            IReadOnlyList<RackPropertiesMutation> propertyMutations = null)
        {
            RegistryMutation = registryMutation;
            RackMutations = rackMutations;
            PlanReadSet = planReadSet;
            LinkedMutations = linkedMutations ?? Array.Empty<LinkedRackMutation>();
            PropertyMutations = propertyMutations ?? Array.Empty<RackPropertiesMutation>();
        }

        /// <summary>
        /// The racks whose custom properties follow a text variable (I-74 Lote 19, ADR-0065). They are not drawn again, so they are not part of
        /// <see cref="RackCount"/>; a rack can be in both.
        /// </summary>
        public IReadOnlyList<RackPropertiesMutation> PropertyMutations { get; }

        /// <summary>The Dinámicos the plan writes (I-74 Lote 15, ADR-0064), beside the racks of the Selectivo in <see cref="RackMutations"/>.</summary>
        public IReadOnlyList<LinkedRackMutation> LinkedMutations { get; }

        /// <summary>How many racks the plan writes, of every system.</summary>
        public int RackCount => RackMutations.Count + LinkedMutations.Count;

        public RegistryMutation RegistryMutation { get; }

        public IReadOnlyList<RackMutation> RackMutations { get; }

        public PlanReadSet PlanReadSet { get; }

        public bool IsEmpty
            => RegistryMutation.Kind == RegistryMutationKind.None && RackCount == 0 && PropertyMutations.Count == 0;

        public static MutationPlan Empty { get; } = new MutationPlan(RegistryMutation.None, NoRacks, PlanReadSet.Empty);

        public static MutationPlan Of(RegistryMutation registry, IReadOnlyList<RackMutation> racks)
            => new MutationPlan(registry ?? RegistryMutation.None, racks ?? NoRacks, PlanReadSet.Empty);

        public static MutationPlan Of(
            RegistryMutation registry,
            IReadOnlyList<RackMutation> racks,
            PlanReadSet planReadSet,
            IReadOnlyList<LinkedRackMutation> linked = null,
            IReadOnlyList<RackPropertiesMutation> properties = null)
            => new MutationPlan(registry ?? RegistryMutation.None, racks ?? NoRacks, planReadSet ?? PlanReadSet.Empty, linked, properties);
    }

    /// <summary>
    /// A rack that stands in the way of deleting a variable, named the way a user can act on it. Listing them
    /// is what turns "no puedes borrarla" into something the user can resolve.
    /// </summary>
    public sealed class VariableConsumerSummary
    {
        public VariableConsumerSummary(string rackId, string rackName, IReadOnlyList<string> propertyIds, IReadOnlyList<string> formulaPropertyIds = null)
        {
            RackId = rackId;
            RackName = rackName;
            PropertyIds = propertyIds;
            FormulaPropertyIds = formulaPropertyIds ?? Array.Empty<string>();
        }

        public string RackId { get; }

        public string RackName { get; }

        /// <summary>The properties of that rack bound to the variable.</summary>
        public IReadOnlyList<string> PropertyIds { get; }

        /// <summary>
        /// The properties of that rack whose formula reads the variable (smoke of I-74 Lote 04, OV-06 and OV-10). They are not
        /// <see cref="PropertyIds"/>: «Desvincular todos y eliminar» cannot keep the value of a formula.
        /// </summary>
        public IReadOnlyList<string> FormulaPropertyIds { get; }

        /// <summary>
        /// The custom properties of that rack («Propiedades») linked to the variable, by their name (I-74 Lote 19, ADR-0065): only a variable of
        /// text has them.
        /// </summary>
        public IReadOnlyList<string> CustomProperties { get; init; } = Array.Empty<string>();

        /// <summary>The calculated items of the BOM of that rack whose formula reads the variable, by the name of their piece (I-77, ADR-0063).</summary>
        public IReadOnlyList<string> BomItems { get; init; } = Array.Empty<string>();

        internal VariableConsumerSummary WithBomItems(IReadOnlyList<string> pieces)
            => new VariableConsumerSummary(RackId, RackName, PropertyIds, FormulaPropertyIds) { CustomProperties = CustomProperties, BomItems = pieces };

        /// <summary>Whether the rack reads the variable inside a formula: of one of its properties, or of an item of its BOM.</summary>
        public bool UsesItInAFormula => FormulaPropertyIds.Count > 0 || BomItems.Count > 0;
    }

    /// <summary>
    /// Faithful copies of persisted documents, so planning never mutates what the caller owns.
    ///
    /// <para>It round-trips through the PERSISTED shape rather than the stores on purpose: the selective store
    /// stamps the sticky schema version as a side effect of writing, and a copy must not carry that.</para>
    /// </summary>
    internal static class ProjectVariableCloning
    {
        private static readonly JsonSerializerOptions Options = CreateOptions();

        private static JsonSerializerOptions CreateOptions()
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = false,
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
            };
            PersistedBoundExpressionJson.AddConverter(options);
            return options;
        }

        /// <summary>The persisted shape of a register, to compare two reads (VA-02). Null for a null document.</summary>
        internal static string Canonical(ProjectVariablesDocument document)
            => document == null ? null : JsonSerializer.Serialize(document, Options);

        internal static ProjectVariablesDocument Clone(ProjectVariablesDocument document)
            => document == null
                ? null
                : JsonSerializer.Deserialize<ProjectVariablesDocument>(JsonSerializer.Serialize(document, Options), Options);

        internal static SelectivePalletDesignDocument Clone(SelectivePalletDesignDocument document)
            => document == null
                ? null
                : JsonSerializer.Deserialize<SelectivePalletDesignDocument>(JsonSerializer.Serialize(document, Options), Options);
    }
}
