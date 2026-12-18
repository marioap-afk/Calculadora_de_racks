using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace RackCad.Application.Expressions
{
    /// <summary>
    /// The closed set of functions (I-49, Proposal V6 P3.4 and P10.3; ADR-0040 D7). <c>ROUND</c>, <c>CEILING</c> and
    /// <c>FLOOR</c> are deferred (P10.6); lookup, arrays, strings, trigonometry and macros are excluded (P10.7). The conditions
    /// P10.7 excluded «salvo nueva razón aprobada» came with I-74 Lote 22 (ADR-0067), written in Spanish: <c>SI</c>, <c>Y</c>,
    /// <c>O</c> and <c>NO</c>. Adding a member is a code change with review and, for earlier builds, a change of what they can
    /// read (P10.8).
    /// </summary>
    public enum FunctionId
    {
        Min = 1,
        Max = 2,
        Abs = 3,

        /// <summary><c>SI(condición, valor si se cumple, valor si no)</c>: only the branch it chooses is evaluated.</summary>
        If = 4,

        /// <summary><c>Y(…)</c>: every condition is met.</summary>
        And = 5,

        /// <summary><c>O(…)</c>: at least one condition is met.</summary>
        Or = 6,

        /// <summary><c>NO(…)</c>: the condition is not met.</summary>
        Not = 7,
    }

    /// <summary>
    /// The closed, immutable function registry with ONE productive instance (P10.1–P10.5, P10.9).
    ///
    /// <para>
    /// No runtime registration, reflection, injection, plugins, user functions or scripting. Each function has a canonical
    /// upper-case token from an explicit two-way table compared ordinally, minimum and maximum arity, and a pure,
    /// deterministic implementation over finite doubles. A name typed by a user is looked up ignoring case; the token in
    /// the tree and in the formatter is upper case.
    /// </para>
    /// </summary>
    public sealed class FunctionRegistry
    {
        private static readonly IReadOnlyList<FunctionId> DeclaredFunctions =
            new ReadOnlyCollection<FunctionId>(new[]
            {
                FunctionId.Min, FunctionId.Max, FunctionId.Abs, FunctionId.If, FunctionId.And, FunctionId.Or, FunctionId.Not,
            });

        /// <summary><c>SÍ(</c>, with its accent, is read as <c>SI(</c>: the name the formatter writes has none.</summary>
        private const string AccentedIf = "SÍ";

        private FunctionRegistry()
        {
        }

        public static FunctionRegistry Productive { get; } = new FunctionRegistry();

        /// <summary>The closed table, in declaration order.</summary>
        public IReadOnlyList<FunctionId> Functions => DeclaredFunctions;

        public string Token(FunctionId function)
        {
            switch (function)
            {
                case FunctionId.Min: return "MIN";
                case FunctionId.Max: return "MAX";
                case FunctionId.Abs: return "ABS";
                case FunctionId.If: return "SI";
                case FunctionId.And: return "Y";
                case FunctionId.Or: return "O";
                case FunctionId.Not: return "NO";
                default: throw new ArgumentOutOfRangeException(nameof(function), function, "Undeclared function.");
            }
        }

        /// <summary>A canonical token, compared ordinally: the reading rule of a persisted tree (P17.10).</summary>
        public bool TryParseToken(string token, out FunctionId function)
        {
            switch (token)
            {
                case "MIN":
                    function = FunctionId.Min;
                    return true;

                case "MAX":
                    function = FunctionId.Max;
                    return true;

                case "ABS":
                    function = FunctionId.Abs;
                    return true;

                case "SI":
                    function = FunctionId.If;
                    return true;

                case "Y":
                    function = FunctionId.And;
                    return true;

                case "O":
                    function = FunctionId.Or;
                    return true;

                case "NO":
                    function = FunctionId.Not;
                    return true;

                default:
                    function = default;
                    return false;
            }
        }

        /// <summary>A name as a user wrote it, ignoring case ordinally (P10.5): <c>max</c> and <c>Max</c> are MAX.</summary>
        public bool TryResolveName(string name, out FunctionId function)
        {
            foreach (var candidate in DeclaredFunctions)
            {
                if (string.Equals(Token(candidate), name, StringComparison.OrdinalIgnoreCase))
                {
                    function = candidate;
                    return true;
                }
            }

            if (string.Equals(AccentedIf, name, StringComparison.OrdinalIgnoreCase))
            {
                function = FunctionId.If;
                return true;
            }

            function = default;
            return false;
        }

        public int MinimumArity(FunctionId function)
        {
            switch (function)
            {
                case FunctionId.Min:
                case FunctionId.Max:
                case FunctionId.And:
                case FunctionId.Or:
                    return 2;

                case FunctionId.Abs:
                case FunctionId.Not:
                    return 1;

                case FunctionId.If:
                    return 3;

                default:
                    throw new ArgumentOutOfRangeException(nameof(function), function, "Undeclared function.");
            }
        }

        public int MaximumArity(FunctionId function)
        {
            switch (function)
            {
                case FunctionId.Min:
                case FunctionId.Max:
                case FunctionId.And:
                case FunctionId.Or:
                    return 16;

                case FunctionId.Abs:
                case FunctionId.Not:
                    return 1;

                case FunctionId.If:
                    return 3;

                default:
                    throw new ArgumentOutOfRangeException(nameof(function), function, "Undeclared function.");
            }
        }

        internal bool AcceptsArity(FunctionId function, int count)
            => count >= MinimumArity(function) && count <= MaximumArity(function);

        /// <summary>
        /// The pure implementation. The caller has already checked the arity; the result of finite arguments is finite for
        /// every function, and the evaluator checks it anyway (P10.2). <c>SI</c> is not here: the evaluator chooses its branch
        /// before evaluating it (ADR-0067 §4).
        /// </summary>
        internal double Invoke(FunctionId function, IReadOnlyList<double> arguments)
        {
            switch (function)
            {
                case FunctionId.Min:
                {
                    var result = arguments[0];
                    for (var index = 1; index < arguments.Count; index++)
                    {
                        result = Math.Min(result, arguments[index]);
                    }

                    return result;
                }

                case FunctionId.Max:
                {
                    var result = arguments[0];
                    for (var index = 1; index < arguments.Count; index++)
                    {
                        result = Math.Max(result, arguments[index]);
                    }

                    return result;
                }

                case FunctionId.Abs:
                    return Math.Abs(arguments[0]);

                case FunctionId.And:
                    return ExpressionConditions.Of(arguments.All(ExpressionConditions.IsMet));

                case FunctionId.Or:
                    return ExpressionConditions.Of(arguments.Any(ExpressionConditions.IsMet));

                case FunctionId.Not:
                    return ExpressionConditions.Of(!ExpressionConditions.IsMet(arguments[0]));

                default:
                    throw new ArgumentOutOfRangeException(nameof(function), function, "Undeclared function.");
            }
        }
    }

    /// <summary>
    /// The words a bare name cannot be (P1.7, P10.9, P25.3; ADR-0040 D6): <c>MIN</c>, <c>MAX</c> and <c>ABS</c>, plus
    /// <c>Rack</c> and <c>Project</c>, reserved for ID20. All compared ignoring case ordinally, on the WHOLE bare name. They are
    /// written with braces (<c>{MIN}</c>, <c>{Rack}</c>), which are ordinary variable names.
    ///
    /// <para>
    /// <c>SI</c>, <c>Y</c>, <c>O</c> and <c>NO</c> are NOT reserved (I-74 Lote 22, ADR-0067 §2): a drawing may already have a variable
    /// called «Y» or «No», and a bare <c>Y</c> keeps naming it. Only followed by <c>(</c> is it the function, which a bare name
    /// never is, so there is nothing to confuse and no formula written before changes its text.
    /// </para>
    /// </summary>
    internal static class ExpressionReservedNames
    {
        internal static bool IsReserved(string bareName)
        {
            if (bareName == null)
            {
                return false;
            }

            return (FunctionRegistry.Productive.TryResolveName(bareName, out var function) && function <= FunctionId.Abs)
                   || string.Equals(bareName, "Rack", StringComparison.OrdinalIgnoreCase)
                   || string.Equals(bareName, "Project", StringComparison.OrdinalIgnoreCase);
        }
    }
}
