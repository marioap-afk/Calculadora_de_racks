using System;
using System.Collections.Generic;
using System.Globalization;
using RackCad.Application.Formatting;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>What the user has typed that is not committed yet.</summary>
    public enum LinkedPropertyDraftKind
    {
        /// <summary>Nothing pending: what is shown IS the committed state.</summary>
        Committed = 1,

        /// <summary>A number that parses, not committed yet.</summary>
        DraftLiteral = 2,

        /// <summary>A reference QUERY (it starts with '='). It filters; it resolves nothing.</summary>
        DraftReferenceQuery = 3,

        /// <summary>A formula beginning with '='; it remains text until Enter accepts the whole pipeline.</summary>
        DraftExpression = 5,

        /// <summary>Text that is neither a number nor a reference query.</summary>
        InvalidDraft = 4,
    }

    /// <summary>How a pending draft may be resolved at a write boundary.</summary>
    public enum LinkedPropertyStageOutcome
    {
        /// <summary>Nothing pending. The boundary proceeds and nothing is applied.</summary>
        Clean = 1,

        /// <summary>A draft that does NOT change the source and is ready to apply.</summary>
        Ready = 2,

        /// <summary>The boundary must BLOCK: the draft is invalid, or it would change the source silently.</summary>
        Blocked = 3,
    }

    /// <summary>The verdict of <see cref="LinkedPropertyEditSession.TryStage"/>.</summary>
    public sealed class LinkedPropertyStageResult
    {
        private LinkedPropertyStageResult(LinkedPropertyStageOutcome outcome, string error)
        {
            Outcome = outcome;
            Error = error;
        }

        public LinkedPropertyStageOutcome Outcome { get; }

        /// <summary>Why the boundary is blocked. Null otherwise.</summary>
        public string Error { get; }

        public bool CanProceed => Outcome != LinkedPropertyStageOutcome.Blocked;

        internal static LinkedPropertyStageResult Clean { get; } =
            new LinkedPropertyStageResult(LinkedPropertyStageOutcome.Clean, null);

        internal static LinkedPropertyStageResult Ready { get; } =
            new LinkedPropertyStageResult(LinkedPropertyStageOutcome.Ready, null);

        internal static LinkedPropertyStageResult Blocked(string error)
            => new LinkedPropertyStageResult(LinkedPropertyStageOutcome.Blocked, error);
    }

    /// <summary>
    /// The optional admission of a session (I-74, Proposal V5 §4): asked once for each confirmation that would commit
    /// <paramref name="candidate"/>, whose value in force would be <paramref name="effective"/>. It answers null to admit — and the owner
    /// applies the candidate with it, atomically — or the visible reason to refuse, and then nothing changes.
    /// </summary>
    public delegate string LinkedPropertyAdmission(LinkedPropertyEditState candidate, double effective);

    /// <summary>
    /// The editing semantics of ONE linked property, with no WPF in sight (I-48 G4C).
    ///
    /// <para>
    /// Every rule the reviews argued about lives here, which is the point: Enter, Escape, LostFocus, the
    /// bare <c>=</c>, the refusal to auto-select a single candidate, and the 20.13 freeze are all decidable
    /// from text plus a committed state. Putting them in a WPF control would make them unprovable without a
    /// message pump, and a rule nobody can exercise is a rule that drifts.
    /// </para>
    /// <para>
    /// The two asymmetries it exists to enforce:
    /// </para>
    /// <list type="bullet">
    /// <item><b><c>LostFocus</c> never changes <see cref="LinkedPropertySource"/></b> (V3-R06). It may commit a
    /// literal over a literal, because that keeps the source; it can never create, replace or remove a
    /// reference.</item>
    /// <item><b>A source is committed only by an explicit gesture.</b> Typing filters or creates a draft;
    /// Enter runs the expression pipeline and an explicit list selection preserves the direct-reference case.</item>
    /// </list>
    /// <para>
    /// It validates the SHAPE of a literal (a finite number) and not its domain range. The range belongs to
    /// whoever assembles the design and is still checked there, so this stays reusable by a property whose
    /// admissible values are not a clearance's.
    /// </para>
    /// <para>
    /// It never consults the register. The options arrive already accredited and type-compatible from
    /// Application; the expression binder resolves their presentation names to the identities carried by those options.
    /// </para>
    /// <para>
    /// The domain of the property (I-74 Lote 02, Proposal V3 §§2, 4.4, 9) travels with the accreditation: in its authoring context and
    /// in the options it produces, whose list carries it even when the register offers none (AR-L02-22). A session opened over either
    /// applies it where a linked value is judged: the authoring of a formula, the reading of the effective value of a committed
    /// reference and the choice of a reference. The list of options is never filtered
    /// by it: a variable is a valid operand even when its value alone is not admissible. A session whose options were built with the
    /// public constructor of <see cref="LinkedPropertyOption"/>, and no authoring context, has no accreditation and keeps the behaviour
    /// it always had (greater than zero in the authoring, no domain when reading or choosing).
    /// </para>
    /// </summary>
    public sealed class LinkedPropertyEditSession
    {
        private readonly IReadOnlyList<LinkedPropertyOption> _options;
        private readonly LinkedPropertyExpressionAuthoring _authoring;

        /// <summary>The domain of the accredited property, or null for a session without accreditation.</summary>
        private readonly LinkedPropertyDomain? _domain;

        /// <summary>The measure may be left empty, and then it is computed: its literal is <see cref="_automatic"/>, and an empty text is that literal (Lote 04).</summary>
        private readonly bool _emptyIsAutomatic;

        /// <summary>The literal of the empty field: 0, or another one where 0 is a value of the measure (Lote 16).</summary>
        private readonly double _automatic;

        /// <summary>«Desvincular» leaves the measure empty (Lote 16, ADR-0064 Q-3).</summary>
        private readonly bool _unlinksToAutomatic;

        /// <summary>A number by hand may be written with decimal comma (Lote 15).</summary>
        private readonly bool _readsDecimalComma;
        private readonly string _numberFormat = LinkedPropertyRow.DefaultNumberFormat;

        /// <summary>
        /// What the property is (I-74 Lote 26, ADR-0080): a measure in inches (<see cref="VariableType.Length"/>), which takes a number with its
        /// unit, «3[m]», in inches; a count or a scale (<see cref="VariableType.Number"/>), which has none. Null for a session without accreditation.
        /// </summary>
        private readonly VariableType? _type;
        private LinkedPropertyEditState _committed;
        private string _text;
        private bool _dirty;
        private double _stagedLiteral;
        private bool _staged;
        private IReadOnlyList<LinkedPropertyEditDiagnostic> _diagnostics = Array.Empty<LinkedPropertyEditDiagnostic>();

        /// <param name="committed">The state the property starts in.</param>
        /// <param name="options">
        /// The variables this property may be bound to, ALREADY accredited and type-compatible by Application.
        /// The session filters them by text; it never decides what is compatible and never resolves a name.
        /// </param>
        public LinkedPropertyEditSession(
            LinkedPropertyEditState committed, IReadOnlyList<LinkedPropertyOption> options)
        {
            _committed = committed ?? throw new ArgumentNullException(nameof(committed));
            _options = options ?? new LinkedPropertyOption[0];
            _authoring = new LinkedPropertyExpressionAuthoring(_options);
            _domain = LinkedPropertyOption.AccreditedDomainOf(_options);
            _text = DisplayOf(committed);
        }

        /// <summary>
        /// Opens over two deliberate projections of one accredited snapshot: healthy direct-reference choices and
        /// every expression-visible compatible symbol, including those whose G7 evaluation failed.
        /// </summary>
        public LinkedPropertyEditSession(
            LinkedPropertyEditState committed,
            IReadOnlyList<LinkedPropertyOption> options,
            LinkedPropertyAuthoringContext authoringContext)
        {
            _committed = committed ?? throw new ArgumentNullException(nameof(committed));
            _options = options ?? new LinkedPropertyOption[0];
            _authoring = new LinkedPropertyExpressionAuthoring(
                authoringContext ?? throw new ArgumentNullException(nameof(authoringContext)));
            _domain = authoringContext.Domain;
            _emptyIsAutomatic = authoringContext.EmptyIsAutomatic;
            _automatic = authoringContext.AutomaticValue;
            _unlinksToAutomatic = authoringContext.UnlinksToAutomatic;
            _readsDecimalComma = authoringContext.ReadsDecimalComma;
            _numberFormat = authoringContext.NumberFormat;
            _type = authoringContext.VariableType;
            _text = DisplayOf(committed);
        }

        /// <summary>
        /// The admission of the owner of this session (I-74), or null — the behaviour of every session before it, the classic editor's
        /// included: nothing is asked before a commit.
        /// </summary>
        public LinkedPropertyAdmission Admission { get; init; }

        /// <summary>The last COMMITTED state. A draft never shows through here.</summary>
        public LinkedPropertyEditState Committed => _committed;

        /// <summary>The text as it stands, committed or not.</summary>
        public string Text => _text;

        public LinkedPropertyDraftKind Draft
        {
            get
            {
                if (!_dirty)
                {
                    return LinkedPropertyDraftKind.Committed;
                }

                if (IsQuery(_text))
                {
                    return LooksLikeFormula(_text)
                        ? LinkedPropertyDraftKind.DraftExpression
                        : LinkedPropertyDraftKind.DraftReferenceQuery;
                }

                return TryParseLiteral(_text, out _)
                    ? LinkedPropertyDraftKind.DraftLiteral
                    : LinkedPropertyDraftKind.InvalidDraft;
            }
        }

        /// <summary>
        /// There is a human edit that has not been resolved. Retyping the SAME visible value counts: the user
        /// expressed an intention, and the inherited pending contract (I-43, O-43-02) respects it.
        /// </summary>
        public bool IsDirty => _dirty;

        public IReadOnlyList<LinkedPropertyEditDiagnostic> Diagnostics => _diagnostics;

        /// <summary>
        /// The pending draft would change <see cref="LinkedPropertySource"/>. It decides what
        /// <c>LostFocus</c> and a generic write boundary may do.
        /// </summary>
        public bool DraftChangesSource
        {
            get
            {
                switch (Draft)
                {
                    case LinkedPropertyDraftKind.DraftReferenceQuery:
                    case LinkedPropertyDraftKind.DraftExpression:
                        // It would create or replace a reference, whatever the committed source is.
                        return true;

                    case LinkedPropertyDraftKind.DraftLiteral:
                        // Over a literal it is the same source; over a reference it would unlink.
                        return _committed.Source.Kind != LinkedPropertySourceKind.Literal || _committed.VariesLinked;

                    default:
                        return false;
                }
            }
        }

        /// <summary>
        /// The options the current query filters to, in the order Application gave them. Outside a query it is
        /// the whole compatible set, so a surface can open the list without typing first.
        /// </summary>
        public IReadOnlyList<LinkedPropertyOption> Candidates
        {
            get
            {
                if (!IsQuerying)
                {
                    return _options;
                }

                var query = _text.Substring(_text.IndexOf('=') + 1).Trim();

                if (query.Length == 0)
                {
                    return _options;
                }

                var matches = new List<LinkedPropertyOption>();

                foreach (var option in _options)
                {
                    // The text FILTERS. It is compared against the label because that is what a person is
                    // typing; the match never becomes a resolution, because committing needs TrySelect.
                    if ((option.Name ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        Draft == LinkedPropertyDraftKind.DraftExpression &&
                        query.IndexOf(option.Name ?? string.Empty, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        matches.Add(option);
                    }
                }

                return matches;
            }
        }

        /// <summary>The reference query is open, so a surface should be offering candidates.</summary>
        public bool IsQuerying => Draft == LinkedPropertyDraftKind.DraftReferenceQuery ||
                                  Draft == LinkedPropertyDraftKind.DraftExpression;

        /// <summary>
        /// The value IN FORCE for the committed state: the literal itself, or the referenced variable's value.
        ///
        /// <para>
        /// It FAILS rather than falling back. A reference whose variable is not among the options has no
        /// effective value, and answering the frozen literal instead would let a rack be drawn with a number
        /// that is not the one governing it — the exact silent substitution the whole initiative forbids.
        /// </para>
        /// <para>
        /// In an accredited session (I-74 Lote 02), a reference whose variable is out of the domain of the property has no effective
        /// value either: the inspection would find the same binding broken (<c>RepairableDomain</c>).
        /// </para>
        /// </summary>
        public bool TryGetEffectiveValue(out double value)
        {
            if (_committed.IsExpression)
            {
                return _authoring.TryEvaluate(_committed.Source.Expression, out value);
            }

            if (!_committed.IsReference)
            {
                value = _committed.CommittedLiteral;
                return true;
            }

            var id = _committed.Source.VariableId;

            foreach (var option in _options)
            {
                if (option.VariableId.Equals(id))
                {
                    if (!AcceptsDomain(option.LiteralValue))
                    {
                        break;
                    }

                    value = option.LiteralValue;
                    return true;
                }
            }

            value = 0.0;
            return false;
        }

        /// <summary>The user typed. NOTHING is committed and no source changes.</summary>
        public void Type(string text)
        {
            _text = text ?? string.Empty;
            _dirty = !(_committed.IsVaried && string.IsNullOrWhiteSpace(_text)); // an empty box over «Varía» says nothing
            _staged = false;
            _diagnostics = Array.Empty<LinkedPropertyEditDiagnostic>();
        }

        /// <summary>
        /// Enter. Commits a valid literal draft — including <c>Reference → Literal</c>, the one transition that
        /// needs an explicit gesture. Returns false and keeps the draft pending otherwise.
        /// </summary>
        public bool TryCommitByEnter(out string error)
        {
            error = null;

            switch (Draft)
            {
                case LinkedPropertyDraftKind.Committed:
                    return true;

                case LinkedPropertyDraftKind.DraftLiteral:
                    // Enter is the explicit gesture, so it may change the source: this is the ONLY path from a
                    // reference back to a literal, and it deliberately needs no prior Unlink button.
                    TryParseLiteral(_text, out var value);
                    return CommitState(LinkedPropertyEditState.Literal(value), value, out error);

                case LinkedPropertyDraftKind.DraftReferenceQuery:
                case LinkedPropertyDraftKind.DraftExpression:
                    var authored = _authoring.Run(_text);
                    _diagnostics = authored.Diagnostics;
                    if (!authored.Succeeded)
                    {
                        error = authored.Diagnostics[0].Code == LinkedPropertyEditDiagnosticCode.NoUnit
                            ? NoUnitMessage // I-74 Lote 26: in words, not with the name of its code
                            : "La fórmula no es válida: " + authored.Diagnostics[0].Code + ".";
                        if (Draft == LinkedPropertyDraftKind.DraftReferenceQuery &&
                            authored.Diagnostics[0].Code == LinkedPropertyEditDiagnosticCode.UnknownSymbol)
                        {
                            error += " Elige una variable de la lista.";
                        }

                        return false;
                    }

                    // Preserve the inherited phrase-query interaction: a bare multi-word label remains an
                    // autocomplete query until the user explicitly selects its identity. This check happens only
                    // after the engine established that the whole input is one direct reference.
                    if (authored.Shape.Kind == RackCad.Application.Expressions.CanonicalShapeKind.DirectReference &&
                        Draft == LinkedPropertyDraftKind.DraftReferenceQuery &&
                        _text.Substring(_text.IndexOf('=') + 1).Trim().IndexOf(' ') >= 0)
                    {
                        error = "Elige una variable de la lista: el texto solo filtra, no la resuelve.";
                        return false;
                    }

                    switch (authored.Shape.Kind)
                    {
                        case RackCad.Application.Expressions.CanonicalShapeKind.Literal:
                            return CommitState(
                                LinkedPropertyEditState.Literal(authored.Shape.LiteralValue),
                                authored.Shape.LiteralValue,
                                out error);
                        case RackCad.Application.Expressions.CanonicalShapeKind.DirectReference:
                            return CommitState(
                                LinkedPropertyEditState.Reference(
                                    _committed.CommittedLiteral,
                                    VariableId.Parse(authored.Shape.Reference.Key)),
                                authored.Value,
                                out error);
                        default:
                            return CommitState(
                                LinkedPropertyEditState.Expression(
                                    _committed.CommittedLiteral,
                                    authored.Shape.Expression),
                                authored.Value,
                                out error);
                    }

                default:
                    error = InvalidLiteralMessage(_text);
                    return false;
            }
        }

        /// <summary>
        /// The COMPOSITE control lost focus. Commits only when the source does not change; a pending draft over
        /// a reference stays pending instead of silently unlinking.
        /// </summary>
        public bool TryCommitByLostFocus(out string error)
        {
            error = null;

            if (Draft == LinkedPropertyDraftKind.Committed)
            {
                return true;
            }

            if (DraftChangesSource)
            {
                // The general rule: LostFocus may commit a value only if it does NOT change the source.
                error = SourceChangeMessage;
                return false;
            }

            return TryCommitByEnter(out error);
        }

        /// <summary>
        /// Explicit selection of an option, by identity. The ONLY way a reference is ever committed.
        /// Freezes <see cref="LinkedPropertyEditState.CommittedLiteral"/> — the last literal COMMITTED, never
        /// the last text typed, which is what makes the 20.13 rule a single rule.
        /// </summary>
        public bool TrySelect(VariableId variableId, out string error)
        {
            error = null;

            if (!TryFindOption(variableId, out var option))
            {
                // Application decided what is compatible; the session does not re-decide it, but it will not
                // accept an identity nobody offered either.
                error = "La variable '" + variableId + "' no esta entre las que esta propiedad admite.";
                return false;
            }

            if (_committed.IsReference && _committed.Source.VariableId.Equals(variableId))
            {
                // Reference(X) -> Reference(X) is an idempotent NO-OP: the frozen literal is not rewritten and
                // the committed state is not replaced.
                Resolve();
                return true;
            }

            if (!AcceptsDomain(option.LiteralValue))
            {
                // I-74 Lote 02 (V3 §4.4): an accredited session does not commit a reference out of the domain of its property. The
                // option stays offered (the list is not filtered); choosing it is refused with its reason and changes nothing.
                error = OutOfDomainMessage(option);
                return false;
            }

            return CommitState(
                LinkedPropertyEditState.Reference(_committed.CommittedLiteral, variableId),
                option.LiteralValue,
                out error);
        }

        /// <summary>
        /// «Desvincular» (I-74, Proposal V5 §4): the explicit gesture that turns a healthy source back into a literal of its FULL
        /// effective value — never the frozen literal, never what the box shows rounded. It is a confirmation like any other, so it
        /// goes through the admission. A broken source has no effective value to materialize: it refuses, changes nothing and points
        /// to the repair. A literal has nothing to unlink: it refuses and changes nothing.
        /// </summary>
        public bool TryUnlink(out string error)
        {
            error = null;

            if (_committed.Source.Kind == LinkedPropertySourceKind.Literal)
            {
                error = NotLinkedMessage;
                return false;
            }

            if (!TryGetEffectiveValue(out var effective))
            {
                error = BrokenLinkMessage;
                return false;
            }

            if (_unlinksToAutomatic) effective = _automatic; // the measure is computed again (ADR-0064, Q-3)
            return CommitState(LinkedPropertyEditState.Literal(effective), effective, out error);
        }

        /// <summary>Escape: back to the last committed state, exactly. Zero semantic mutation.</summary>
        public void Cancel() => Resolve();

        /// <summary>
        /// Stage for a generic write boundary (C4). Validates; mutates nothing.
        /// <para>
        /// With an <see cref="Admission"/> (I-74, Proposal V5 §4) every text not confirmed is pending, valid or not and changing the
        /// source or not: it is <see cref="LinkedPropertyStageOutcome.Blocked"/>, never <see cref="LinkedPropertyStageOutcome.Ready"/>,
        /// so no boundary confirms on its own and <see cref="ApplyStaged"/> never commits anything.
        /// </para>
        /// </summary>
        public LinkedPropertyStageResult TryStage()
        {
            _staged = false;

            if (Admission != null && Draft != LinkedPropertyDraftKind.Committed)
            {
                return Draft == LinkedPropertyDraftKind.InvalidDraft
                    ? LinkedPropertyStageResult.Blocked(InvalidLiteralMessage(_text))
                    : LinkedPropertyStageResult.Blocked(ConfirmValueMessage);
            }

            switch (Draft)
            {
                case LinkedPropertyDraftKind.Committed:
                    return LinkedPropertyStageResult.Clean;

                case LinkedPropertyDraftKind.DraftLiteral when !DraftChangesSource:
                    TryParseLiteral(_text, out _stagedLiteral);
                    _staged = true;
                    return LinkedPropertyStageResult.Ready;

                case LinkedPropertyDraftKind.DraftLiteral:
                case LinkedPropertyDraftKind.DraftReferenceQuery:
                case LinkedPropertyDraftKind.DraftExpression:
                    // A generic boundary must never turn a source change into a commit on its own (V3-R07).
                    return LinkedPropertyStageResult.Blocked(SourceChangeMessage);

                default:
                    return LinkedPropertyStageResult.Blocked(InvalidLiteralMessage(_text));
            }
        }

        /// <summary>
        /// Applies what <see cref="TryStage"/> accepted. Does nothing when there was nothing staged — always, with an
        /// <see cref="Admission"/>, because then nothing is ever staged.
        /// </summary>
        public void ApplyStaged()
        {
            if (!_staged)
            {
                return;
            }

            _staged = false;
            CommitState(LinkedPropertyEditState.Literal(_stagedLiteral), _stagedLiteral, out _);
        }

        /// <summary>
        /// The text a committed state is shown as: a number, or <c>=Nombre</c>. A reference to a variable that
        /// is not on offer falls back to its IDENTITY rather than inventing a name or showing a gap — it cannot
        /// happen in production, because opening already requires the rack to resolve.
        /// </summary>
        public string DisplayOf(LinkedPropertyEditState state)
        {
            if (state == null)
            {
                return string.Empty;
            }

            if (state.IsExpression)
            {
                return "=" + _authoring.Format(state.Source.Expression);
            }

            if (!state.IsReference)
            {
                if (state.IsVaried || (_emptyIsAutomatic && state.CommittedLiteral == _automatic)) return string.Empty;
                if (_domain == LinkedPropertyDomain.YesNo && VariableTypes.YesNoText(state.CommittedLiteral) is { } yesNo) return yesNo;
                if (_domain == LinkedPropertyDomain.Choice) return string.Empty; // its value is in its list beside it (I-74 Lote 07)
                return state.CommittedLiteral.ToString(_numberFormat, CultureInfo.InvariantCulture);
            }

            var id = state.Source.VariableId;

            foreach (var option in _options)
            {
                if (option.VariableId.Equals(id) && !string.IsNullOrWhiteSpace(option.Name))
                {
                    var symbol = RackCad.Application.Expressions.SymbolId.ProjectVariable(option.VariableId.Value);
                    return "=" + RackCad.Application.Expressions.ExpressionFormatter.Format(
                        RackCad.Application.Expressions.BoundExpression.Reference(symbol), _authoring.Symbols);
                }
            }

            return "=" + id;
        }

        private const string SourceChangeMessage =
            "Confirma el cambio de fuente con Enter o cancelalo con Escape.";

        private const string ConfirmValueMessage = "Confirma el valor con Enter o cancélalo con Escape";

        private const string NotLinkedMessage = "Esta propiedad no está vinculada: no hay nada que desvincular.";

        private const string BrokenLinkMessage =
            "No se puede desvincular: el vínculo está roto y no hay valor efectivo que materializar. " +
            "Usa la reparación del rack en «Variables».";

        /// <summary>A 0 written in an optional measure (I-74 Lote 04): only the empty field means «automatic».</summary>
        public const string ZeroIsNotEmptyMessage = "Debe ser un número mayor que cero, o vacío para automático.";

        /// <summary>The same where 0 is a value of the measure (I-74 Lote 16): only the empty field means «automatic».</summary>
        public const string NegativeIsNotEmptyMessage = "Debe ser un número mayor o igual que cero, o vacío para automático.";

        private string InvalidLiteralMessage(string text)
            => _domain == LinkedPropertyDomain.YesNo ? YesNoLiteralMessage
                : _domain == LinkedPropertyDomain.Choice ? ChoiceLiteralMessage
                : _emptyIsAutomatic && IsNumber(text, out _) ? _automatic == 0.0 ? ZeroIsNotEmptyMessage : NegativeIsNotEmptyMessage
                : ProjectVariableUnits.WritesAUnit(text) && _type.HasValue ? UnitMessage(text)
                : "'" + text + "' no es un número válido.";

        /// <summary>A count or a scale where a unit was written (I-74 Lote 26, ADR-0080).</summary>
        public const string NoUnitMessage = "Este campo es una cantidad, sin unidad: escribe solo el número.";

        /// <summary>Why a text that writes a unit is no number of this field: a count has none, and a measure says what is wrong in it.</summary>
        public string UnitMessage(string text) => _type == VariableType.Length ? ProjectVariableUnits.Describe(text) : NoUnitMessage;

        /// <summary>What a yes/no admits when what was written is neither (I-74 Lote 06, ADR-0058; a condition, Lote 22, ADR-0067).</summary>
        public const string YesNoLiteralMessage = "Escribe Sí o No, o «=» y una condición: =ALTO > 200, o el nombre de una variable Sí/No.";

        /// <summary>What the field of a choice admits when what was written is not a link (I-74 Lote 07, ADR-0059).</summary>
        public const string ChoiceLiteralMessage = "Elige el valor en su lista, o escribe «=» y el nombre de una variable de esa lista.";

        /// <summary>The domain of an accredited session judges <paramref name="value"/>; a session without accreditation judges nothing.</summary>
        private bool AcceptsDomain(double value) => !_domain.HasValue || LinkedPropertyDomains.Accepts(_domain.Value, value);

        private string OutOfDomainMessage(LinkedPropertyOption option)
            => "La variable «" + (string.IsNullOrWhiteSpace(option.Name) ? option.VariableId.ToString() : option.Name.Trim()) + "» vale "
               + option.LiteralValue.ToString("0.###", CultureInfo.InvariantCulture)
               + ": el valor de esta propiedad " + LinkedPropertyDomains.Requirement(_domain);

        private bool TryFindOption(VariableId variableId, out LinkedPropertyOption found)
        {
            foreach (var option in _options)
            {
                if (option.VariableId.Equals(variableId))
                {
                    found = option;
                    return true;
                }
            }

            found = null;
            return false;
        }

        /// <summary>
        /// The ONE place a state is committed (I-74, Proposal V5 §4). With an <see cref="Admission"/> it is asked exactly once, with the
        /// candidate and the value it would put in force; a refusal returns false with its reason and changes nothing — committed
        /// state, text and pending draft stay as they were. Without one it commits, as it always did.
        /// </summary>
        private bool CommitState(LinkedPropertyEditState state, double effective, out string error)
        {
            error = null;

            var admission = Admission;

            if (admission != null)
            {
                error = admission(state, effective);

                if (error != null)
                {
                    return false;
                }
            }

            _committed = state;
            Resolve();
            return true;
        }

        /// <summary>The edit is RESOLVED: the text goes back to describing the committed state.</summary>
        private void Resolve()
        {
            _dirty = false;
            _staged = false;
            _diagnostics = Array.Empty<LinkedPropertyEditDiagnostic>();
            _text = DisplayOf(_committed);
        }

        private static bool IsQuery(string text)
            => text != null && text.TrimStart().StartsWith("=", StringComparison.Ordinal);

        private static bool LooksLikeFormula(string text)
        {
            var source = (text ?? string.Empty).TrimStart();
            source = source.StartsWith("=", StringComparison.Ordinal) ? source.Substring(1) : source;
            return source.IndexOfAny(new[] { '+', '-', '*', '/', '(', ')', ',', '[', ']', '{', '}', '#', '<', '>', '=', '≥', '≤', '≠' }) >= 0;
        }

        /// <summary>
        /// A literal is a finite number in the invariant culture. It deliberately does NOT judge the range: a
        /// clearance's admissible values are not every property's, and that rule already lives where the design
        /// is assembled. The empty field of an optional measure is 0, «automatic»; a 0 that was written is neither that nor a measure.
        /// </summary>
        private bool TryParseLiteral(string text, out double value)
        {
            value = 0.0;
            if (_domain == LinkedPropertyDomain.YesNo) return VariableTypes.TryParseYesNo(text, out value); // a yes/no is never a number
            if (_domain == LinkedPropertyDomain.Choice) return false; // a choice is chosen in its list, never written (I-74 Lote 07)
            if (_emptyIsAutomatic && string.IsNullOrWhiteSpace(text))
            {
                value = _automatic;
                return true;
            }

            return IsNumber(text, out value) && !(_emptyIsAutomatic && value == _automatic);
        }

        private bool IsNumber(string text, out double value)
            => (_readsDecimalComma && LocalizedNumberParser.TryDouble(text, out value))
               || double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && !double.IsNaN(value) && !double.IsInfinity(value)
               || IsMeasureWithUnit(text, out value);

        // A measure takes a number with its unit, «3[m]», and keeps it in inches: it is its number, not a formula (I-74 Lote 26, ADR-0080).
        private bool IsMeasureWithUnit(string text, out double value)
        {
            value = 0.0;
            return _type == VariableType.Length && ProjectVariableUnits.TryNumberWithUnit(text, out _, out value);
        }
    }
}
