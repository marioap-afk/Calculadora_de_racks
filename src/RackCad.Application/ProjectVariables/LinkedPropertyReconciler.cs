using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>Why a reconciliation did or did not produce a final state.</summary>
    public enum LinkedPropertyReconcileOutcome
    {
        /// <summary>A complete authored document and a complete effective design.</summary>
        Reconciled = 1,

        /// <summary>The register could not be used as an authority of identity.</summary>
        RegistryNotUsable = 2,

        /// <summary>A declared final state names something this build cannot honour.</summary>
        InvalidFinalState = 3,

        /// <summary>The rack does not resolve completely once reconciled. Zero mutation, no fallback.</summary>
        NotResolvable = 4,

        /// <summary>
        /// The INCOMING document binds the post peralte on a structural rack (I-74, <c>SelectiveFormedOnlyBinding</c>): refused before
        /// anything is applied, whatever the final state of the peralte. No document.
        /// </summary>
        IncompatibleHeaderConstruction = 5,

        /// <summary>
        /// A linked property the editor did NOT declare comes back in the edited design with a value that is neither
        /// its reconciled effective value nor, for the one property of the closed table, the value of the box of the
        /// classic editor (I-74, Proposal V5 §7.2). The whole write is refused. No document.
        /// </summary>
        IncompatibleUndeclaredEdit = 6,
    }

    /// <summary>The reconciled rack, or the visible reason there is none.</summary>
    public sealed class LinkedPropertyReconciliation
    {
        private LinkedPropertyReconciliation(
            LinkedPropertyReconcileOutcome outcome,
            SelectivePalletDesignDocument authored,
            SelectivePalletDesign effective,
            string error)
        {
            Outcome = outcome;
            Authored = authored;
            Effective = effective;
            Error = error;
        }

        public LinkedPropertyReconcileOutcome Outcome { get; }

        /// <summary>The document to persist. Null on every failure — there is no partial result.</summary>
        public SelectivePalletDesignDocument Authored { get; }

        /// <summary>The design the geometry must reflect. Null on every failure.</summary>
        public SelectivePalletDesign Effective { get; }

        public string Error { get; }

        /// <summary>The property whose link cannot be resolved; null when the failure is another one (CD-L03-104).</summary>
        internal PropertyId? Property { get; private init; }

        public bool IsSuccess => Outcome == LinkedPropertyReconcileOutcome.Reconciled;

        internal static LinkedPropertyReconciliation Success(
            SelectivePalletDesignDocument authored, SelectivePalletDesign effective)
            => new LinkedPropertyReconciliation(
                LinkedPropertyReconcileOutcome.Reconciled, authored, effective, null);

        internal static LinkedPropertyReconciliation Failed(LinkedPropertyReconcileOutcome outcome, string error, PropertyId? property = null)
            => new LinkedPropertyReconciliation(outcome, null, null, error) { Property = property };
    }

    /// <summary>
    /// Turns the editor's FINAL declared state into an authored document and an effective design
    /// (I-48 G4C, Proposal V2 R-03/R-10/R-14).
    ///
    /// <para>
    /// It receives a final state, never a sequence. The editor does NOT hand over
    /// <c>Unlink → SetLiteral → Link</c>: a session where the user links, unlinks and relinks would persist
    /// three intermediate documents, and the second of them freezes a literal nobody asked for. What the user
    /// expressed is where they ENDED, so that is what travels.
    /// </para>
    /// <para>
    /// The transitions it must honour, and each one is a test:
    /// </para>
    /// <list type="bullet">
    /// <item><c>Literal(a) → Literal(b)</c>: literal <c>b</c>, no binding, effective <c>b</c>.</item>
    /// <item><c>Literal(a) → Reference(X)</c>: binding X, frozen literal = the last COMMITTED literal,
    /// effective = value(X).</item>
    /// <item><c>Reference(X) → Reference(Y)</c>: binding Y, frozen literal preserved.</item>
    /// <item><c>Reference(X) → Reference(X)</c>: idempotent NO-OP for that property; the frozen literal is not
    /// rewritten.</item>
    /// <item><c>Reference(X) → Literal(b)</c>: binding removed, literal <c>b</c>, effective <c>b</c>.</item>
    /// </list>
    /// <para>
    /// It is ATOMIC and fail-closed. If ANY property of the rack — including one nobody edited — leaves the
    /// document unable to produce a complete effective design, nothing is returned at all. There is no
    /// fallback to a frozen literal, because a literal frozen when a binding was created is not the value in
    /// force (ADR-0034 §7, §8).
    /// </para>
    /// <para>
    /// A binding that was ALREADY broken when the editor opened never reaches here:
    /// <c>SelectiveEditorOpen</c> refuses to open, and repairing is an explicit rack-scoped operation.
    /// </para>
    /// <para>
    /// It is PURE (I-74, Proposal V5 §3): it changes nothing reachable from its inputs, neither when it succeeds nor
    /// when it refuses. The carrier hands it an independent document, and the final states are applied on that one.
    /// </para>
    /// </summary>
    public static class LinkedPropertyReconciler
    {
        public static LinkedPropertyReconciliation Reconcile(SelectivePalletDesignDocument initialAuthored, SelectivePalletDesign editedDesign,
            IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> finalStates, ProjectVariablesReadResult read, string id = null, string name = null)
            => Reconcile(initialAuthored, editedDesign, finalStates, read, id, name, SelectiveLinkedContext.WithoutProducts);

        /// <summary>
        /// The closed table of the properties whose UNDECLARED value may also be the value of the box of the classic
        /// editor, <c>R(e)</c> (Proposal V5 §7.2). One entry, named: the classic shows the effective peralte in its box
        /// with three decimals and hands it back in the design it builds. Any other property, present or future, uses
        /// only the general rule <c>v == e</c>, unless its own Proposal adds an entry here.
        /// </summary>
        internal static IReadOnlyList<PropertyId> BoxValueProperties { get; } =
            Array.AsReadOnly(new[] { ProjectPropertyIds.SelectivePostPeralte });

        /// <summary>
        /// Reconciles <paramref name="finalStates"/> onto <paramref name="initialAuthored"/> and resolves the
        /// result.
        /// </summary>
        /// <param name="initialAuthored">The document as it was when the editor opened.</param>
        /// <param name="editedDesign">
        /// The design the rest of the editor produced. Its value for a linked property never overwrites the frozen
        /// literal: for a DECLARED property the final state is the authority, and for a linked property the editor
        /// did not declare it is only checked against the reconciled effective value (V5 §7.2).
        /// </param>
        /// <param name="finalStates">
        /// The final declared state per property. A property is DECLARED by the editor when its key is here.
        /// </param>
        /// <param name="read">The register, which is accredited here.</param>
        /// <param name="id">The rack's identity. Null keeps the document's own, like the carrier's convention.</param>
        /// <param name="name">
        /// The rack's name, which the user can change while editing. Null keeps the document's own. It travels
        /// HERE rather than being patched onto the result, so the reconciled document is final and nobody has to
        /// run the carrier a second time — a second pass would be a second interpretation of the same value.
        /// </param>
        public static LinkedPropertyReconciliation Reconcile(
            SelectivePalletDesignDocument initialAuthored,
            SelectivePalletDesign editedDesign,
            IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> finalStates,
            ProjectVariablesReadResult read,
            string id, string name, SelectiveLinkedContext context)
        {
            if (initialAuthored == null)
            {
                throw new ArgumentNullException(nameof(initialAuthored));
            }

            if (editedDesign == null)
            {
                throw new ArgumentNullException(nameof(editedDesign));
            }

            var accreditation = UsableProjectVariablesRegistry.Accredit(read);

            if (!accreditation.IsUsable)
            {
                // Includes the ambiguous identity. Without an authority of identity there is no way to say what
                // a reference resolves to, so nothing is written.
                return LinkedPropertyReconciliation.Failed(
                    LinkedPropertyReconcileOutcome.RegistryNotUsable, accreditation.Error);
            }

            var registry = accreditation.Registry;

            // Site 6 of the formed-only rule (V5 §5.1): it is decided on the INCOMING document, before the carrier and
            // before any final state. A literal final would remove the entry before resolving, and the check of the
            // resolver would never see it; so an incoming structural rack with the entry is refused whatever the final.
            var refusal = Systems.Selective.SelectiveFormedOnlyBinding.Refusal(initialAuthored);
            if (refusal != null)
            {
                return LinkedPropertyReconciliation.Failed(
                    LinkedPropertyReconcileOutcome.IncompatibleHeaderConstruction, refusal);
            }

            // The authored carrier is UPDATED, never rebuilt: the trip through the domain would drop the schema
            // version, the bindings and any field a later build wrote. It is an independent document: what is applied
            // below never reaches the one that was read.
            var authored = initialAuthored.WithDesign(editedDesign, id, name, context);
            var finals = finalStates ?? new Dictionary<PropertyId, LinkedPropertyEditState>();

            var retired = Retire(authored, finals, context);
            if (retired != null)
            {
                return retired;
            }

            foreach (var pair in finals)
            {
                if (!context.Properties.TryGetDescriptor(pair.Key, out var descriptor))
                {
                    return LinkedPropertyReconciliation.Failed(
                        LinkedPropertyReconcileOutcome.InvalidFinalState,
                        "La propiedad '" + pair.Key + "' no es vinculable en esta version.");
                }

                if (pair.Value == null)
                {
                    return LinkedPropertyReconciliation.Failed(
                        LinkedPropertyReconcileOutcome.InvalidFinalState,
                        "La propiedad '" + pair.Key + "' no declara un estado final.");
                }

                if (!pair.Value.IsAbsent && !Apply(authored, descriptor, pair.Value, context, out var error))
                {
                    return LinkedPropertyReconciliation.Failed(
                        LinkedPropertyReconcileOutcome.InvalidFinalState, error);
                }
            }

            // The rack has to resolve COMPLETELY. A property nobody edited can still make it unresolvable, and
            // then there is no design to draw and nothing to persist — no fallback to a frozen literal.
            var resolution = Resolver.ResolveAgainst(authored, registry, context);

            if (!resolution.IsSuccess)
            {
                return LinkedPropertyReconciliation.Failed(
                    LinkedPropertyReconcileOutcome.NotResolvable, resolution.Error, resolution.PropertyId);
            }

            var undeclared = CheckUndeclared(authored, editedDesign, finals, resolution.Design, context);
            // A count a variable changed (a template, a copy) leaves the document with the structure it draws (I-74 Lote 08, ADR-0060 §4); from
            // the window the draft already has it, and the document is the same one.
            return undeclared == null
                ? LinkedPropertyReconciliation.Success(RackCad.Application.VentanaRackCad.SelectiveStructureCounts.Follow(authored, resolution.Design, context), resolution.Design)
                : LinkedPropertyReconciliation.Failed(LinkedPropertyReconcileOutcome.IncompatibleUndeclaredEdit, undeclared);
        }

        /// <summary>
        /// Taking an element out is ONE operation with its link (I-74 Lote 03, Proposal V3 §6.1): the entry goes only when the element is gone
        /// AND its final state is <see cref="LinkedPropertyEditState.Absent"/>. Any half alone is refused, with its reason; null when there
        /// is none. An editor that does not declare the row cannot take it out either (§7). Absent with no link and no element does nothing.
        /// </summary>
        private static LinkedPropertyReconciliation Retire(
            SelectivePalletDesignDocument authored, IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> finals, SelectiveLinkedContext context)
        {
            foreach (var row in context.Properties.RowsFor((authored.PropertyValues?.Keys ?? Enumerable.Empty<string>()).Concat(finals.Keys.Select(key => key.Value))))
            {
                var declared = finals.TryGetValue(row.PropertyId, out var final);
                var at = SelectiveLinkedValues.Locate(row, authored, context);
                var family = row.Target as SelectiveLinkedTarget.Family;
                if (at.Index >= 0 || (family == null && at.State == SelectiveLinkedTargetState.Present))
                {
                    if (final?.IsAbsent != true) continue;
                    if (row.ElementKind == SelectivePlaceKind.PostLevel)
                    {
                        // I-74 Lote 18: the levels of the desviador of a post are counted over the rack resolved; the document only bounds them, so
                        // the draft that says one is gone is the one that knows.
                        authored.PropertyValues?.Remove(row.PropertyId.Value);
                        continue;
                    }

                    return LinkedPropertyReconciliation.Failed(LinkedPropertyReconcileOutcome.InvalidFinalState,
                        "Se declaró ausente " + Of(row) + ", pero su elemento sigue en el diseño editado.");
                }

                // Without products nothing says that the element is gone: the resolver refuses the link with that reason.
                if (!authored.HasBindingEntry(row.PropertyId) || at.State == SelectiveLinkedTargetState.NoProducts) continue;
                if (!declared)
                {
                    return LinkedPropertyReconciliation.Failed(LinkedPropertyReconcileOutcome.IncompatibleUndeclaredEdit,
                        "El rack del dibujo tiene vinculad" + (row.Text?.Feminine == false ? "o " : "a ") + Of(row) + " y el diseño editado ya no "
                        + (family == null ? "lo tiene. Para quitarlo" : "tiene " + (family.Feminine ? "ninguna " : "ningún ") + family.Noun
                           + ". Para quitarl" + (family.Feminine ? "a" : "o"))
                        + ", edita el rack en la ventana RackCad.");
                }

                if (final?.IsAbsent != true) return LinkedPropertyReconciliation.Failed(LinkedPropertyReconcileOutcome.InvalidFinalState, at.Problem + ".");
                authored.PropertyValues.Remove(row.PropertyId.Value);
            }

            return null;
        }

        // «el saque del tope», as the row itself names it.
        private static string Of(SelectiveLinkedPropertyDescriptor row) => row.Text?.WithArticle ?? "la propiedad «" + row.PropertyId + "»";

        private static readonly Systems.Selective.SelectiveEffectiveDesignResolver Resolver =
            new Systems.Selective.SelectiveEffectiveDesignResolver();

        /// <summary>
        /// The rule of the linked property the editor did not declare (V5 §7.2), once the declared ones are applied and
        /// the rack resolves. With <c>e</c> the reconciled effective value and <c>v</c> the value of the edited design,
        /// it is compatible only when <c>v == e</c> exactly or, for a property of <see cref="BoxValueProperties"/>, when
        /// <c>v == R(e)</c>. Compatible leaves its source and its literal as they were, with effective <c>e</c>. Any
        /// other <c>v</c> is the reason the whole write is refused; null when there is none.
        /// </summary>
        private static string CheckUndeclared(
            SelectivePalletDesignDocument authored,
            SelectivePalletDesign editedDesign,
            IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> finals,
            SelectivePalletDesign effective,
            SelectiveLinkedContext context)
        {
            foreach (var descriptor in context.Properties.RowsFor(authored))
            {
                if (finals.ContainsKey(descriptor.PropertyId) || !authored.HasBindingEntry(descriptor.PropertyId))
                {
                    continue;
                }

                // The boxes of the classic editor that edit an element show three decimals too, every one of them (I-74 Lote 04, ADR-0056).
                var e = SelectiveLinkedValues.Value(descriptor, effective, context).Value;
                var v = SelectiveLinkedValues.Value(descriptor, editedDesign, context).Value;
                if (v == e || ((descriptor.Place.HasValue || BoxValueProperties.Contains(descriptor.PropertyId)) && TryBoxValue(e, out var boxValue) && v == boxValue))
                {
                    continue;
                }

                return Label(descriptor.PropertyId) + " tiene en el dibujo un vínculo que este editor no gestiona, pero el "
                       + "diseño editado trae " + Shown(descriptor, v) + " y el valor vigente es " + Shown(descriptor, e)
                       + ". Para cambiar ese valor, edita el rack en la ventana RackCad.";
            }

            return null;
        }

        // A yes/no is said «Sí» or «No» (I-74 Lote 06, ADR-0058), an option by its text (Lote 07, ADR-0059); a measure, as its number.
        private static string Shown(SelectiveLinkedPropertyDescriptor descriptor, double value)
            => LinkedPropertyDomains.InWords(descriptor.Domain) ? LinkedPropertyDomains.Text(descriptor.Domain, value) : Number(value);

        /// <summary>
        /// <c>R</c>, the contract of the box of the peralte of the classic editor: the value formatted <c>"0.###"</c> in
        /// the invariant culture and read back with <see cref="Formatting.LocalizedNumberParser"/>. The reading is the
        /// same in every culture (P-39), so it is read here in the invariant one. It exists only for this comparison:
        /// it is never persisted, drawn or used to resolve.
        /// </summary>
        private static bool TryBoxValue(double effective, out double boxValue)
            => Formatting.LocalizedNumberParser.TryDouble(
                effective.ToString("0.###", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, out boxValue);

        /// <summary>
        /// The property as the subject of a sentence, from the one table of labels (I-74 Lote 02, Proposal V3 §4.5): «La holgura
        /// vertical», «La holgura horizontal», «El peralte del poste»; «La propiedad «…»» for one the table does not name.
        /// </summary>
        private static string Label(PropertyId property)
        {
            var withArticle = SelectiveLinkedPropertyLabels.WithArticle(property);
            return string.IsNullOrEmpty(withArticle)
                ? "La propiedad «" + property + "»"
                : char.ToUpperInvariant(withArticle[0]) + withArticle.Substring(1);
        }

        private static string Number(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);

        /// <summary>
        /// Writes ONE property's final state onto the carrier.
        ///
        /// <para>
        /// The frozen literal is written through the descriptor in BOTH branches, which is what keeps the
        /// reconciler generic: the special case it replaces wrote <c>VerticalClearance</c> by name, so no other
        /// property could ever have been reconciled by it.
        /// </para>
        /// </summary>
        private static bool Apply(
            SelectivePalletDesignDocument authored,
            SelectiveLinkedPropertyDescriptor descriptor,
            LinkedPropertyEditState state,
            SelectiveLinkedContext context,
            out string error)
        {
            // The committed literal is the authority for this property, whatever the edited design carries: the
            // control shows the EFFECTIVE value of a bound property, so trusting the design here would copy a
            // variable's value over the literal the user froze.
            // The same source with the literal that already governs is a row nobody touched: what is stored, a sentinel or an empty field
            // too, stays as it is (I-74 Lote 03, Proposal V3 §3).
            // A literal that never was a link is already in the design: only a link, or its removal, needs the target.
            error = null;
            var bound = authored.HasBindingEntry(descriptor.PropertyId);
            var sameSource = state.Source.Equals(bound ? SourceOf(authored.PropertyValues[descriptor.PropertyId.Value]) : LinkedPropertySource.Literal);
            var untouched = sameSource && SelectiveLinkedValues.Value(descriptor, authored, context) == state.CommittedLiteral;
            // I-74 Lote 18 (revisión independiente, hallazgo 4): what the rack had behind a link may not go on the type of cabecera it has now (the
            // variant of a tope); nothing uses it while its variable governs, so the option of now stays in its place, the one the design has.
            var kept = state.Source.Kind != LinkedPropertySourceKind.Literal
                       && SelectiveLinkedValues.Locate(descriptor, authored, context).State == SelectiveLinkedTargetState.Present;
            if (!untouched && !SelectiveLinkedValues.TryWrite(descriptor, authored, state.CommittedLiteral, context, out error)
                && !kept && (bound || state.Source.Kind != LinkedPropertySourceKind.Literal))
            {
                error += ".";
                return false;
            }

            error = null;

            if (state.Source.Kind == LinkedPropertySourceKind.Literal)
            {
                authored.PropertyValues?.Remove(descriptor.PropertyId.Value);
                return true;
            }

            // The same final source keeps its entry AS IT IS, with the fields a later build wrote in it (V5 §3); a
            // different source replaces it.
            authored.PropertyValues ??= new Dictionary<string, SelectivePropertyValueDocument>();
            if (!sameSource)
            {
                authored.PropertyValues[descriptor.PropertyId.Value] =
                    state.IsReference
                        ? SelectivePropertyValueDocument.ToProjectVariable(state.Source.VariableId.Value)
                        : SelectivePropertyValueDocument.FromExpression(state.Source.Expression);
            }

            // A document that carries a binding is on the promoted line AT LEAST: an older build must refuse it
            // rather than read it as an unbound rack (I-47 G10). The rule is the sticky one, so a design that is
            // already on a higher line -- the structural one of ADR-0054 -- is not brought down by binding it.
            authored.SchemaVersion = SelectiveDesignSchema.ResolveWriteVersion(authored.SchemaVersion, true);
            return true;
        }

        // The source a stored entry declares, when this build can read it; null otherwise (then no final equals it).
        private static LinkedPropertySource SourceOf(SelectivePropertyValueDocument entry)
        {
            if (entry == null)
            {
                return null;
            }

            if (string.Equals(entry.Kind, SelectivePropertyValueDocument.ProjectVariableKind, StringComparison.Ordinal))
            {
                return VariableId.TryParse(entry.VariableId, out var variableId) && !variableId.IsEmpty && entry.Expression == null
                    ? LinkedPropertySource.Reference(variableId)
                    : null;
            }

            return string.Equals(entry.Kind, SelectivePropertyValueDocument.ExpressionKind, StringComparison.Ordinal)
                   && entry.Expression != null && entry.VariableId == null
                ? LinkedPropertySource.FromExpression(entry.Expression)
                : null;
        }
    }
}
