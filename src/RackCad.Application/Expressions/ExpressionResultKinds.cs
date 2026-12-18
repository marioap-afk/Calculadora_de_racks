using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.Application.Expressions
{
    /// <summary>
    /// What a formula, or a piece of it, gives (I-74 Lote 22, ADR-0067 §3): a number —a length, a count— or a condition, which is met or not, as a
    /// variable Sí/No. Both travel as a double: a condition is 1 or 0.
    /// </summary>
    public enum ExpressionResultKind
    {
        Number = 1,
        Condition = 2,
    }

    /// <summary>
    /// The rules of the two kinds, in one place: what each operator and each function gives, and what each of its places takes. The binder reads
    /// them while a formula is written, to point at the piece that does not fit, and <see cref="TryOf(BoundExpression, SymbolTable, out ExpressionResultKind?)"/> reads
    /// them on a stored tree. The evaluator never does: by then the answer is known.
    /// </summary>
    internal static class ExpressionResultKinds
    {
        internal static bool IsComparison(BoundBinaryOperator binaryOperator)
            => binaryOperator >= BoundBinaryOperator.GreaterThan && binaryOperator <= BoundBinaryOperator.NotEqual;

        /// <summary>A comparison gives a condition and any other operation a number; the two sides of both are numbers.</summary>
        internal static ExpressionResultKind Of(BoundBinaryOperator binaryOperator)
            => IsComparison(binaryOperator) ? ExpressionResultKind.Condition : ExpressionResultKind.Number;

        /// <summary>What a place of a function takes; null for the two values of <c>SI</c>, which only have to be of the same kind.</summary>
        internal static ExpressionResultKind? WantedBy(FunctionId function, int argument)
        {
            switch (function)
            {
                case FunctionId.If:
                    return argument == 0 ? ExpressionResultKind.Condition : (ExpressionResultKind?)null;

                case FunctionId.And:
                case FunctionId.Or:
                case FunctionId.Not:
                    return ExpressionResultKind.Condition;

                default:
                    return ExpressionResultKind.Number;
            }
        }

        /// <summary>What a call gives; for <c>SI</c>, what its values give, or null when neither is known.</summary>
        internal static ExpressionResultKind? Of(FunctionId function, IReadOnlyList<ExpressionResultKind?> arguments)
            => function != FunctionId.If
                ? WantedBy(function, 0) // MIN, MAX and ABS take and give numbers; Y, O and NO, conditions
                : arguments.Skip(1).FirstOrDefault(kind => kind.HasValue);

        /// <summary>
        /// What a whole bound tree gives. False when it mixes the two kinds or reads a symbol that enters no formula; <paramref name="kind"/> is
        /// null when only a reference to an absent symbol would tell, which is already a finding of its own.
        /// </summary>
        internal static bool TryOf(BoundExpression expression, SymbolTable symbols, out ExpressionResultKind? kind)
        {
            if (expression == null)
            {
                throw new ArgumentNullException(nameof(expression));
            }

            if (symbols == null)
            {
                throw new ArgumentNullException(nameof(symbols));
            }

            kind = null;
            var work = new Stack<(BoundExpression Node, bool Expanded)>();
            var kinds = new Stack<ExpressionResultKind?>();
            work.Push((expression, false));

            while (work.Count > 0)
            {
                var (node, expanded) = work.Pop();

                switch (node)
                {
                    case BoundNumber _:
                        kinds.Push(ExpressionResultKind.Number);
                        continue;

                    case BoundReference reference:
                        if (!symbols.TryGet(reference.Symbol, out var entry))
                        {
                            kinds.Push(null);
                            continue;
                        }

                        if (!entry.ResultKind.HasValue)
                        {
                            return false;
                        }

                        kinds.Push(entry.ResultKind);
                        continue;
                }

                var children = ChildrenOf(node);

                if (!expanded)
                {
                    work.Push((node, true));
                    for (var index = children.Count - 1; index >= 0; index--)
                    {
                        work.Push((children[index], false));
                    }

                    continue;
                }

                var given = new ExpressionResultKind?[children.Count];
                for (var index = given.Length - 1; index >= 0; index--)
                {
                    given[index] = kinds.Pop();
                }

                var function = (node as BoundCall)?.Function;
                for (var index = 0; index < given.Length; index++)
                {
                    var wanted = function.HasValue ? WantedBy(function.Value, index) : ExpressionResultKind.Number;
                    if (wanted.HasValue && given[index].HasValue && given[index] != wanted)
                    {
                        return false;
                    }
                }

                if (function == FunctionId.If && given.Skip(1).Where(value => value.HasValue).Distinct().Count() > 1)
                {
                    return false;
                }

                kinds.Push(function.HasValue ? Of(function.Value, given)
                    : node is BoundBinary binary ? Of(binary.Operator)
                    : ExpressionResultKind.Number);
            }

            kind = kinds.Pop();
            return true;
        }

        /// <summary>Whether a tree is well formed and gives <paramref name="wanted"/>; a tree whose absent symbol hides its kind is not refused here.</summary>
        internal static bool Gives(BoundExpression expression, SymbolTable symbols, ExpressionResultKind? wanted)
            => TryOf(expression, symbols, out var kind) && wanted.HasValue && (!kind.HasValue || kind == wanted);

        private static IReadOnlyList<BoundExpression> ChildrenOf(BoundExpression node)
        {
            switch (node)
            {
                case BoundNegate negate: return new[] { negate.Operand };
                case BoundBinary binary: return new[] { binary.Left, binary.Right };
                case BoundCall call: return call.Arguments;
                default: throw new InvalidOperationException("Unknown bound node " + node.GetType().Name + ".");
            }
        }
    }

    /// <summary>
    /// How the engine computes with conditions (ADR-0067 §4): met is 1, not met is 0, and two numbers closer than the noise of their own
    /// decimals are the same number, so <c>ALTO / 3 * 3 = ALTO</c> is true and <c>ALTO &gt; 200</c> is false at 200.00000000001.
    /// </summary>
    internal static class ExpressionConditions
    {
        /// <summary>Relative to the size of the numbers, and never below this for small ones.</summary>
        internal const double Tolerance = 1e-9;

        internal static bool IsMet(double value) => value != 0;

        internal static double Of(bool met) => met ? 1.0 : 0.0;

        internal static bool AreEqual(double left, double right)
            => Math.Abs(left - right) <= Tolerance * Math.Max(1.0, Math.Max(Math.Abs(left), Math.Abs(right)));

        internal static bool Compare(BoundBinaryOperator comparison, double left, double right)
        {
            switch (comparison)
            {
                case BoundBinaryOperator.GreaterThan: return left > right && !AreEqual(left, right);
                case BoundBinaryOperator.LessThan: return left < right && !AreEqual(left, right);
                case BoundBinaryOperator.GreaterThanOrEqual: return left >= right || AreEqual(left, right);
                case BoundBinaryOperator.LessThanOrEqual: return left <= right || AreEqual(left, right);
                case BoundBinaryOperator.Equal: return AreEqual(left, right);
                case BoundBinaryOperator.NotEqual: return !AreEqual(left, right);
                default: throw new ArgumentOutOfRangeException(nameof(comparison), comparison, "Not a comparison.");
            }
        }
    }
}
