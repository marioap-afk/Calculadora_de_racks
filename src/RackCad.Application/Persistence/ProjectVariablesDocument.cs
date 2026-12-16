using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Expressions;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// The drawing-level register of project variables, as it is persisted (ADR-0034 / I-47 D-01-bis). One per
    /// DWG, with its own schema line — independent of the selective design's, because they are two different
    /// documents and their versions do not mix.
    ///
    /// <para>
    /// <b><see cref="SchemaVersion"/> has NO field initializer, and that is the contract, not a slip</b>
    /// (C4.8-1). Every other versioned DTO here declares
    /// <c>SchemaVersion { get; set; } = CurrentSchemaVersion</c>, and <c>System.Text.Json</c> does not touch a
    /// property missing from the JSON: it keeps the initializer. Under that pattern a register whose JSON
    /// never carried the field would deserialize as <c>"1.0"</c>, INDISTINGUISHABLE from one that declared
    /// it — a default value turning an UNKNOWN state into a success. This document is the one place where
    /// that distinction has to survive, because it is born in ID22A and therefore ALWAYS writes its version:
    /// a register without a readable version is not legacy, it is corruption.
    /// </para>
    /// <para>
    /// The rule is deliberately narrow. The historical documents were born before there was a version, for
    /// them a missing one correctly means legacy, and neither their pattern nor
    /// <see cref="SchemaVersionPolicy"/> changes.
    /// </para>
    /// <para>
    /// READ never invents a version; CREATE and WRITE stamp one explicitly
    /// (<see cref="CreateNew"/>, <see cref="ProjectVariablesStore.Serialize"/>).
    /// </para>
    /// </summary>
    public sealed class ProjectVariablesDocument
    {
        /// <summary>The version this build writes. The register is born here, so there is no legacy line below it.</summary>
        public const string CurrentSchemaVersion = "1.0";

        /// <summary>The highest MAJOR this build can read. A stored document above it is an error, never a downgrade.</summary>
        public const int SupportedMajor = 1;

        /// <summary>
        /// The stored schema version. <b>No initializer on purpose</b> (C4.8-1): <c>null</c> here means the
        /// JSON did not carry the property, and that has to stay distinguishable from an explicit
        /// <c>"1.0"</c>.
        /// </summary>
        public string SchemaVersion { get; set; }

        /// <summary>
        /// The variables of the drawing. This one DOES keep an initializer, and the asymmetry is intentional:
        /// an absent list is a register with zero variables, which is a perfectly valid state. It is the
        /// VERSION that carries authority, and only the version.
        /// </summary>
        public List<ProjectVariableDocument> Variables { get; set; } = new List<ProjectVariableDocument>();

        /// <summary>Whatever a later build of the same MAJOR wrote and this one does not understand, preserved verbatim.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement> ExtensionData { get; set; }

        /// <summary>A brand-new register, with its version STAMPED explicitly rather than defaulted into existence.</summary>
        public static ProjectVariablesDocument CreateNew()
            => new ProjectVariablesDocument { SchemaVersion = CurrentSchemaVersion };

        /// <summary>
        /// Projects the persisted entries onto the pure model. Only ever called on a document the store
        /// already accepted, so every entry is known to be valid here.
        ///
        /// <para>
        /// The type comes from what was PERSISTED, through the one shared mapping (I-48 G4D, Proposal V8
        /// R-04 / V7-R04). Until this gate it wrote <c>VariableType.Length</c> literally, which happened to
        /// agree with every readable document only because this build supports exactly one type — so the
        /// projection was not reading the register, it was asserting an assumption about it. The day a second
        /// type exists, a hardcode like that does not fail: it silently relabels every variable of the new type
        /// as a length, and the drawing takes a number whose meaning nobody declared.
        /// </para>
        /// <para>
        /// Sharing the mapping does NOT make this a second authority of readability: that verdict stays with
        /// <see cref="ProjectVariablesStore"/>. What it means is that all three surfaces — the store, the
        /// registry accreditation and this projection — answer "what is this token" from the same table, so
        /// they cannot drift apart.
        /// </para>
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// An entry declares a type this build does not support. That is an INVARIANT VIOLATION rather than a
        /// state to reinterpret: the store refuses such a document whole, so reaching here means the caller
        /// projected something it never accredited. Defaulting to a type, skipping the entry or reinterpreting
        /// the token would each turn an impossible state into a silent success.
        /// </exception>
        public IReadOnlyList<ProjectVariable> ToProjectVariables()
        {
            var variables = new List<ProjectVariable>();

            if (Variables == null)
            {
                return variables;
            }

            foreach (var entry in Variables)
            {
                if (!VariableTypes.TryParseToken(entry.Type, out var type))
                {
                    throw new InvalidOperationException(
                        "El registro de variables de proyecto se dio por legible pero la variable '" +
                        (entry.VariableId ?? "<null>") + "' declara un tipo que esta version no soporta ('" +
                        (entry.Type ?? "<null>") + "').");
                }

                var definition = entry.Definition.ToDefinition(type)
                    ?? throw new InvalidOperationException(
                        "El registro de variables de proyecto se dio por legible pero la definicion de la variable '" +
                        (entry.VariableId ?? "<null>") + "' no se puede proyectar.");

                variables.Add(ProjectVariable.Create(
                    VariableId.Parse(entry.VariableId),
                    entry.Name,
                    type,
                    definition));
            }

            return variables;
        }
    }

    /// <summary>One persisted project variable. The identity is the <see cref="VariableId"/>; the name is a label.</summary>
    public sealed class ProjectVariableDocument
    {
        public string VariableId { get; set; }

        public string Name { get; set; }

        /// <summary>The type token. A value this build does not know is a HARD error, never an ignored entry.</summary>
        public string Type { get; set; }

        public ProjectVariableDefinitionDocument Definition { get; set; }

        [JsonExtensionData]
        public IDictionary<string, JsonElement> ExtensionData { get; set; }
    }

    /// <summary>
    /// Where a variable's value comes from, discriminated by <see cref="Kind"/> from day one so a future
    /// case can be additive. ID22A writes and accepts exactly one kind.
    /// </summary>
    public sealed class ProjectVariableDefinitionDocument
    {
        /// <summary>The discriminator. An unknown kind is a HARD error: this build cannot resolve a value it does not understand.</summary>
        public string Kind { get; set; }

        public double? Value { get; set; }

        /// <summary>The persisted semantic tree for <c>Kind = expression</c>.</summary>
        public BoundExpression Expression { get; set; }

        /// <summary>
        /// The option of a variable of a list, for <c>Kind = choice</c> (I-74 Lote 07, ADR-0059 §2): the id of the catalog or the name of
        /// the option, never its place in the list. Inside RackCad it travels by its number (<see cref="ChoiceCodes"/>), which is never
        /// written here.
        /// </summary>
        public string Text { get; set; }

        /// <summary>The kind of the definition of a variable of a list (ADR-0059).</summary>
        public const string ChoiceKind = "choice";

        [JsonExtensionData]
        public IDictionary<string, JsonElement> ExtensionData { get; set; }

        /// <summary>
        /// The definition as the register stores it for a variable of <paramref name="type"/>: a variable of a list writes the TEXT of its
        /// option (ADR-0059 §2); every other type, as <see cref="From(VariableDefinition)"/>.
        /// </summary>
        public static ProjectVariableDefinitionDocument From(VariableDefinition definition, VariableType type)
        {
            if (definition == null)
            {
                throw new System.ArgumentNullException(nameof(definition));
            }

            if (!VariableTypes.StoresText(type))
            {
                return From(definition);
            }

            if (definition.Kind != VariableDefinitionKind.Literal || !ChoiceCodes.TryText(definition.LiteralValue, out var text))
            {
                throw new System.InvalidOperationException(
                    "Una variable de lista solo vale una opción de su lista: su definición no es una opción (" + definition + ").");
            }

            return new ProjectVariableDefinitionDocument { Kind = ChoiceKind, Text = text };
        }

        /// <summary>
        /// The definition this stored one is, read as a variable of <paramref name="type"/>; null when it is not one this build can read:
        /// a variable of a list reads only its option, and any other type never one.
        /// </summary>
        public VariableDefinition ToDefinition(VariableType type)
        {
            if (VariableTypes.StoresText(type))
            {
                return string.Equals(Kind, ChoiceKind, System.StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(Text)
                    ? VariableDefinition.Literal(ChoiceCodes.Of(type, Text))
                    : null;
            }

            if (string.Equals(Kind, "literal", System.StringComparison.OrdinalIgnoreCase))
            {
                return Value.HasValue && !double.IsNaN(Value.Value) && !double.IsInfinity(Value.Value) ? VariableDefinition.Literal(Value.Value) : null;
            }

            return string.Equals(Kind, "expression", System.StringComparison.OrdinalIgnoreCase) && Expression != null
                ? VariableDefinition.Expression(Expression)
                : null;
        }

        public static ProjectVariableDefinitionDocument From(VariableDefinition definition)
        {
            if (definition == null)
            {
                throw new System.ArgumentNullException(nameof(definition));
            }

            return definition.Kind == VariableDefinitionKind.Literal
                ? new ProjectVariableDefinitionDocument
                {
                    Kind = "literal",
                    Value = definition.LiteralValue,
                }
                : new ProjectVariableDefinitionDocument
                {
                    Kind = "expression",
                    Expression = definition.ExpressionValue,
                };
        }
    }
}
