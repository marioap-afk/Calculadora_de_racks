using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using RackCad.Application.Expressions;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>Typed findings produced while a linked-property formula is still a draft.</summary>
    public enum LinkedPropertyEditDiagnosticCode
    {
        UnknownSymbol,
        AmbiguousName,
        InvalidQualifier,
        UnterminatedName,
        ResourceLimit,
        DependencyFailed,
        Domain,
        Syntax,
        Evaluation,

        /// <summary>A choice takes only the name of a variable of its list, never a formula or a number (I-74 Lote 07, ADR-0059).</summary>
        OnlyAVariable,

        /// <summary>
        /// The name alone of a variable of another type. Before the Lote 26 a length where a number is asked, or the reverse (ADR-0060 §2);
        /// since it a number takes any number (ADR-0080), and a list only a variable of its list.
        /// </summary>
        OtherType,

        /// <summary>The formula of a yes/no gives a number, or the one of a number gives Sí or No (I-74 Lote 22, ADR-0067 §5).</summary>
        OtherResultKind,

        /// <summary>A count or a scale writes a unit in its own formula: it has none (I-74 Lote 26, ADR-0080).</summary>
        NoUnit,

        /// <summary>The formula mixes numbers and conditions, or writes a condition or a function wrong (I-74 Lote 22, ADR-0067 §3).</summary>
        Condition,
    }

    public sealed class LinkedPropertyEditDiagnostic
    {
        internal LinkedPropertyEditDiagnostic(LinkedPropertyEditDiagnosticCode code, string words = null)
            : this(code, null, null)
        {
            Words = words;
        }

        internal LinkedPropertyEditDiagnostic(
            LinkedPropertyEditDiagnosticCode code,
            SymbolId failedSymbol,
            RegistrySymbolResult registryResult)
        {
            Code = code;
            FailedSymbol = failedSymbol;
            RegistryResult = registryResult;
        }

        public LinkedPropertyEditDiagnosticCode Code { get; }

        public SymbolId FailedSymbol { get; }

        /// <summary>The original G7 result; diagnostics and root causes are never reconstructed from text.</summary>
        public RegistrySymbolResult RegistryResult { get; }

        /// <summary>
        /// What to write instead, with the piece of the formula that does not fit, in the words of the page «Variables»; null for a finding each
        /// field says in its own words.
        /// </summary>
        public string Words { get; }
    }

    /// <summary>
    /// One coherent authoring pipeline for linked properties: parse, bind, canonicalize, evaluate and validate the
    /// property domain. The UI only supplies text and renders this result.
    ///
    /// <para>
    /// The domain is data (I-74 Lote 02, Proposal V3 §§2, 4.4): built from an accredited authoring context, it is the domain of the
    /// property that context was accredited for (<see cref="LinkedPropertyAuthoringContext.Domain"/>); built from options, the domain
    /// those options carry when they come out of an accreditation (<see cref="LinkedPropertyOption.AccreditedDomainOf"/>: the list of
    /// an accreditation carries it even when it is empty), and otherwise <see cref="LinkedPropertyDomain.Positive"/>, the behaviour every
    /// linked editor had before the domain was data.
    /// </para>
    /// </summary>
    internal sealed class LinkedPropertyExpressionAuthoring
    {
        private readonly IReadOnlyList<LinkedPropertyOption> _options;
        private readonly LinkedPropertyDomain _domain;
        private readonly ExpressionContext _context;
        private readonly IReadOnlyDictionary<SymbolId, double> _values;
        private readonly HashSet<SymbolId> _failed;
        private readonly IReadOnlyDictionary<SymbolId, RegistrySymbolResult> _failedResults;

        // I-74 Lote 08 (ADR-0060 §2): the type the property asks of a direct reference, and the type of each variable; empty when unknown.
        private readonly VariableType? _type;
        private readonly bool _judgesUnits = true;
        private readonly Dictionary<SymbolId, VariableType> _types = new Dictionary<SymbolId, VariableType>();

        internal LinkedPropertyExpressionAuthoring(IReadOnlyList<LinkedPropertyOption> options)
        {
            _options = options ?? Array.Empty<LinkedPropertyOption>();
            _domain = LinkedPropertyOption.AccreditedDomainOf(_options) ?? LinkedPropertyDomain.Positive;
            var entries = new List<SymbolEntry>();
            var values = new Dictionary<SymbolId, double>();
            _failed = new HashSet<SymbolId>();

            foreach (var option in _options)
            {
                var id = SymbolId.ProjectVariable(option.VariableId.Value);
                entries.Add(new SymbolEntry(
                    id,
                    SymbolScope.Project,
                    option.Name ?? string.Empty,
                    SymbolDefinition.FromLiteral(option.LiteralValue),
                    VariableTypes.ResultKindOf(option.VariableType)));
                values.Add(id, option.LiteralValue);
            }

            _context = ExpressionContext.Create(SymbolTable.Create(entries));
            _values = new ReadOnlyDictionary<SymbolId, double>(values);
            _failedResults = new ReadOnlyDictionary<SymbolId, RegistrySymbolResult>(
                new Dictionary<SymbolId, RegistrySymbolResult>());
        }

        /// <param name="authoringContext">The field and the variables of the drawing.</param>
        /// <param name="judgesUnits">
        /// False for a formula saved before, typed again (a template): the rule of the Lote 26 that a count has no unit never drops a link
        /// saved before it (ADR-0080).
        /// </param>
        internal LinkedPropertyExpressionAuthoring(LinkedPropertyAuthoringContext authoringContext, bool judgesUnits = true)
        {
            if (authoringContext == null) throw new ArgumentNullException(nameof(authoringContext));
            _judgesUnits = judgesUnits;

            _options = Array.Empty<LinkedPropertyOption>();
            _domain = authoringContext.Domain;
            _type = authoringContext.VariableType;
            _context = authoringContext.ExpressionContext;
            var values = new Dictionary<SymbolId, double>();
            _failed = new HashSet<SymbolId>();
            var failedResults = new Dictionary<SymbolId, RegistrySymbolResult>();
            foreach (var symbol in authoringContext.Symbols)
            {
                var id = SymbolId.ProjectVariable(symbol.VariableId.Value);
                _types[id] = symbol.VariableType;
                if (symbol.Evaluation.Succeeded)
                {
                    values.Add(id, symbol.Evaluation.Value);
                }
                else
                {
                    _failed.Add(id);
                    failedResults.Add(id, symbol.Evaluation);
                }
            }

            _values = new ReadOnlyDictionary<SymbolId, double>(values);
            _failedResults = new ReadOnlyDictionary<SymbolId, RegistrySymbolResult>(failedResults);
        }

        internal SymbolTable Symbols => _context.Symbols;

        /// <summary>The domain every value this authoring produces must satisfy (<see cref="LinkedPropertyDomains.Accepts"/>).</summary>
        internal LinkedPropertyDomain Domain => _domain;

        // «3[m]», «-3[m]»: the whole formula is a number with its unit (I-74 Lote 26).
        private static bool IsOnlyANumberWithUnit(BoundExpression expression)
        {
            while (expression is BoundNegate negate) expression = negate.Operand;
            return expression is BoundNumber { Unit: not null };
        }

        internal LinkedPropertyAuthoringResult Run(string text)
        {
            var source = (text ?? string.Empty).TrimStart();
            if (source.StartsWith("=", StringComparison.Ordinal))
            {
                source = source.Substring(1);
            }

            var parsed = ExpressionParser.Parse(source);
            if (!parsed.Succeeded)
            {
                return LinkedPropertyAuthoringResult.Failure(parsed.Diagnostics.Select(found => Map(found, source)));
            }

            var bound = ExpressionBinder.Bind(parsed.Syntax, _context, SymbolScope.Rack);
            if (!bound.Succeeded)
            {
                return LinkedPropertyAuthoringResult.Failure(bound.Diagnostics.Select(found => Map(found, source)));
            }

            var expression = bound.Expression;
            var shape = CanonicalShape.Classify(expression);

            // A choice is governed by a variable of its list by its name, and by nothing else (ADR-0059 §4).
            if (_domain == LinkedPropertyDomain.Choice && shape.Kind != CanonicalShapeKind.DirectReference)
            {
                return LinkedPropertyAuthoringResult.Failure(LinkedPropertyEditDiagnosticCode.OnlyAVariable);
            }

            // A yes/no takes a condition and the others a number (ADR-0067 §5), also when what is written is only the name of a variable.
            if (LinkedPropertyDomains.ResultKindOf(_domain) is { } wanted && !ExpressionResultKinds.Gives(expression, _context.Symbols, wanted))
            {
                return LinkedPropertyAuthoringResult.Failure(new LinkedPropertyEditDiagnostic(
                    LinkedPropertyEditDiagnosticCode.OtherResultKind, ProjectVariableDiagnosticText.OtherKind(wanted, source)));
            }

            // A count or a scale has no unit (I-74 Lote 26, ADR-0080): a formula that is only a number with its unit, «=3[m]» or «=-3[m]», is
            // refused. A unit inside a larger formula, «=SI(Alto > 2[m], 3, 2)» or «=Alto / 1[m]», is not the unit of the count, and a variable
            // it names is not judged.
            if (_judgesUnits && _type == VariableType.Number && IsOnlyANumberWithUnit(expression))
            {
                return LinkedPropertyAuthoringResult.Failure(LinkedPropertyEditDiagnosticCode.NoUnit);
            }

            // The name alone of a variable asks for the type of the property, and a number takes any number (ADR-0060 §2, ADR-0080).
            if (_type.HasValue && shape.Kind == CanonicalShapeKind.DirectReference && _types.TryGetValue(shape.Reference, out var named) && !VariableTypes.Takes(_type.Value, named))
            {
                return LinkedPropertyAuthoringResult.Failure(LinkedPropertyEditDiagnosticCode.OtherType);
            }

            var failedDependency = BoundExpressionDependencies.DirectDependencies(expression)
                .FirstOrDefault(id => _failed.Contains(id));
            if (failedDependency != null)
            {
                return _failedResults.TryGetValue(failedDependency, out var failedResult)
                    ? LinkedPropertyAuthoringResult.Failure(
                        new LinkedPropertyEditDiagnostic(
                            LinkedPropertyEditDiagnosticCode.DependencyFailed,
                            failedDependency,
                            failedResult))
                    : LinkedPropertyAuthoringResult.Failure(LinkedPropertyEditDiagnosticCode.DependencyFailed);
            }

            var evaluated = ExpressionEvaluator.Evaluate(expression, _context, _values);
            if (!evaluated.Succeeded)
            {
                return LinkedPropertyAuthoringResult.Failure(evaluated.Diagnostics.Select(found => Map(found, null)));
            }

            // The domain of the property (I-74 Lote 02, V3 §4.4). Keep this boundary check here so a semantically valid
            // expression cannot bypass the same domain the literal path must ultimately satisfy.
            if (!LinkedPropertyDomains.Accepts(_domain, evaluated.Value))
            {
                return LinkedPropertyAuthoringResult.Failure(LinkedPropertyEditDiagnosticCode.Domain);
            }

            return LinkedPropertyAuthoringResult.Success(expression, evaluated.Value, shape);
        }

        internal string Format(BoundExpression expression) => ExpressionFormatter.Format(expression, _context.Symbols);

        internal bool TryEvaluate(BoundExpression expression, out double value)
        {
            value = 0.0;
            if (expression == null ||
                BoundExpressionDependencies.DirectDependencies(expression).Any(id => _failed.Contains(id)))
            {
                return false;
            }

            var evaluated = ExpressionEvaluator.Evaluate(expression, _context, _values);
            if (!evaluated.Succeeded || !LinkedPropertyDomains.Accepts(_domain, evaluated.Value))
            {
                return false;
            }

            value = evaluated.Value;
            return true;
        }

        private static LinkedPropertyEditDiagnostic Map(ExpressionDiagnostic diagnostic, string source)
            => CodeOf(diagnostic.Code) is var code && (code == LinkedPropertyEditDiagnosticCode.Condition || diagnostic.Code == ExpressionDiagnosticCode.AmbiguousDecimalComma)
                ? new LinkedPropertyEditDiagnostic(code, ProjectVariableDiagnosticText.Describe(new[] { diagnostic.Code }, source, new[] { diagnostic.Span }))
                : new LinkedPropertyEditDiagnostic(code);

        private static LinkedPropertyEditDiagnosticCode CodeOf(ExpressionDiagnosticCode code)
        {
            switch (code)
            {
                case ExpressionDiagnosticCode.UnknownSymbol: return LinkedPropertyEditDiagnosticCode.UnknownSymbol;
                case ExpressionDiagnosticCode.AmbiguousName: return LinkedPropertyEditDiagnosticCode.AmbiguousName;
                case ExpressionDiagnosticCode.InvalidQualifier: return LinkedPropertyEditDiagnosticCode.InvalidQualifier;
                case ExpressionDiagnosticCode.UnterminatedName: return LinkedPropertyEditDiagnosticCode.UnterminatedName;
                case ExpressionDiagnosticCode.LimitExceeded: return LinkedPropertyEditDiagnosticCode.ResourceLimit;
                case ExpressionDiagnosticCode.DependencyFailed: return LinkedPropertyEditDiagnosticCode.DependencyFailed;
                case ExpressionDiagnosticCode.DivisionByZero:
                case ExpressionDiagnosticCode.NonFiniteResult:
                    return LinkedPropertyEditDiagnosticCode.Evaluation;
                case ExpressionDiagnosticCode.ChainedComparison:
                case ExpressionDiagnosticCode.ConditionNeededByIf:
                case ExpressionDiagnosticCode.ConditionNeeded:
                case ExpressionDiagnosticCode.NumberNeeded:
                case ExpressionDiagnosticCode.NumberNeededByComparison:
                case ExpressionDiagnosticCode.BranchesOfDifferentKind:
                case ExpressionDiagnosticCode.UnknownFunction:
                case ExpressionDiagnosticCode.InvalidArguments:
                    return LinkedPropertyEditDiagnosticCode.Condition;
                default:
                    return LinkedPropertyEditDiagnosticCode.Syntax;
            }
        }
    }

    internal sealed class LinkedPropertyAuthoringResult
    {
        private LinkedPropertyAuthoringResult(
            BoundExpression expression,
            double value,
            CanonicalShape shape,
            IReadOnlyList<LinkedPropertyEditDiagnostic> diagnostics)
        {
            Expression = expression;
            Value = value;
            Shape = shape;
            Diagnostics = diagnostics;
        }

        internal bool Succeeded => Expression != null;
        internal BoundExpression Expression { get; }
        internal double Value { get; }
        internal CanonicalShape Shape { get; }
        internal IReadOnlyList<LinkedPropertyEditDiagnostic> Diagnostics { get; }

        internal static LinkedPropertyAuthoringResult Success(BoundExpression expression, double value, CanonicalShape shape)
            => new LinkedPropertyAuthoringResult(expression, value, shape, Array.Empty<LinkedPropertyEditDiagnostic>());

        internal static LinkedPropertyAuthoringResult Failure(LinkedPropertyEditDiagnosticCode code)
            => Failure(new LinkedPropertyEditDiagnostic(code));

        internal static LinkedPropertyAuthoringResult Failure(LinkedPropertyEditDiagnostic diagnostic)
            => Failure(new[] { diagnostic });

        internal static LinkedPropertyAuthoringResult Failure(IEnumerable<LinkedPropertyEditDiagnostic> diagnostics)
            => new LinkedPropertyAuthoringResult(
                null,
                0.0,
                null,
                new ReadOnlyCollection<LinkedPropertyEditDiagnostic>(diagnostics.ToArray()));
    }
}
