using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using Xunit;
using static RackCad.Tests.ExpressionSemanticTestSupport;
using static RackCad.Tests.ExpressionSyntaxTestSupport;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 22 (ADR-0067): conditions in the engine of formulas. The comparisons and their grammar, <c>SI</c>, <c>Y</c>, <c>O</c> and <c>NO</c>,
    /// the two kinds of result and the text of each mistake, the evaluation (only the branch chosen, and the noise of the decimals), how they are
    /// written back and how they are stored. Where each kind goes is in <see cref="ConditionFormulaTests"/>.
    /// </summary>
    public class ExpressionConditionTests
    {
        // ALTO and N are numbers; REFUERZO and Y, two Sí/No; ESTILO, a list, which enters no formula.
        private static readonly ExpressionContext Names = Context(
            Variable(1, "ALTO"), Variable(2, "N"), Kind(3, "REFUERZO", ExpressionResultKind.Condition), Kind(4, "Y", ExpressionResultKind.Condition), Kind(5, "ESTILO", null));

        private static SymbolEntry Kind(int id, string name, ExpressionResultKind? kind)
            => new SymbolEntry(Id(id), SymbolScope.Project, name, SymbolDefinition.FromLiteral(1), kind);

        private static BoundExpression Compare(BoundBinaryOperator comparison, BoundExpression left, BoundExpression right) => BoundExpression.Binary(comparison, left, right);

        private static double Value(string text, double alto = 0, double n = 0, bool refuerzo = false, bool y = false)
            => EvaluateOk(BindOk(text, Names), Names, Values((Id(1), alto), (Id(2), n), (Id(3), refuerzo ? 1 : 0), (Id(4), y ? 1 : 0)));

        // ------------------------------------------------------------------ the grammar

        [Theory]
        [InlineData("1 > 2", "(> (num 1) (num 2))")]
        [InlineData("1 < 2", "(< (num 1) (num 2))")]
        [InlineData("1 >= 2", "(>= (num 1) (num 2))")]
        [InlineData("1 <= 2", "(<= (num 1) (num 2))")]
        [InlineData("1 = 2", "(= (num 1) (num 2))")]
        [InlineData("1 <> 2", "(<> (num 1) (num 2))")]
        [InlineData("1≥2", "(>= (num 1) (num 2))")]
        [InlineData("1 ≤ 2", "(<= (num 1) (num 2))")]
        [InlineData("1 ≠ 2", "(<> (num 1) (num 2))")]
        [InlineData("1 + 2 * 3 > 4 - 5", "(> (+ (num 1) (* (num 2) (num 3))) (- (num 4) (num 5)))")] // the last of all
        [InlineData("(1 > 2) = (3 > 4)", "(= (paren (> (num 1) (num 2))) (paren (> (num 3) (num 4))))")]
        public void AComparisonIsReadAfterEveryOtherOperation(string text, string tree) => Assert.Equal(tree, Dump(ParseOk(text)));

        [Theory]
        [InlineData("1 < 2 < 3", ExpressionDiagnosticCode.ChainedComparison, 6, 1)]
        [InlineData("1 < 2 >= 3", ExpressionDiagnosticCode.ChainedComparison, 6, 2)]
        [InlineData("MAX(1, 2 = 3 = 4)", ExpressionDiagnosticCode.ChainedComparison, 13, 1)]
        [InlineData("1 >", ExpressionDiagnosticCode.UnexpectedToken, 3, 0)]
        [InlineData("> 1", ExpressionDiagnosticCode.UnexpectedToken, 0, 1)]
        [InlineData("1 == 2", ExpressionDiagnosticCode.UnexpectedToken, 3, 1)]
        [InlineData("1 > < 2", ExpressionDiagnosticCode.UnexpectedToken, 4, 1)]
        public void AComparisonIsNotChainedAndNeedsItsTwoSides(string text, ExpressionDiagnosticCode code, int start, int length)
        {
            var found = ParseFails(text)[0];
            Assert.Equal((code, start, length), (found.Code, found.Span.Value.Start, found.Span.Value.Length));
        }

        /// <summary>The new names are not reserved: «Y» alone is the variable of the drawing, and only «Y(» the function (ADR-0067 §2).</summary>
        [Fact]
        public void AVariableCalledAsAFunctionKeepsItsName()
        {
            Assert.Equal(Ref(4), BindOk("Y", Names));
            var mixed = BindOk("y(Y, ALTO > 1, NO(Y))", Names);
            Assert.Equal(Call(FunctionId.And, Ref(4), Compare(BoundBinaryOperator.GreaterThan, Ref(1), Num(1)), Call(FunctionId.Not, Ref(4))), mixed);
            Assert.Equal("Y(Y, ALTO > 1, NO(Y))", ExpressionFormatter.Format(mixed, Names.Symbols));
            Assert.Equal("Y", ExpressionFormatter.Format(Ref(4), Names.Symbols)); // and it is written as before, without braces
        }

        [Fact]
        public void ANameWithAComparisonGoesBetweenBraces()
        {
            var context = Context(Variable(1, "A>B"), Variable(2, "A"), Variable(3, "B"));
            Assert.Equal(Ref(1), BindOk("{A>B}", context));
            Assert.Equal("{A>B}", ExpressionFormatter.Format(Ref(1), context.Symbols));
            Assert.Equal(Compare(BoundBinaryOperator.GreaterThan, Ref(2), Ref(3)), BindOk("{A} > {B}", context));
        }

        // ------------------------------------------------------------------ the two kinds, and the text of each mistake

        [Theory]
        [InlineData("ALTO > 200", ExpressionResultKind.Condition)]
        [InlineData("REFUERZO", ExpressionResultKind.Condition)]
        [InlineData("Y(ALTO > 200, REFUERZO)", ExpressionResultKind.Condition)]
        [InlineData("SI(REFUERZO, ALTO > 1, Y)", ExpressionResultKind.Condition)]
        [InlineData("NO(REFUERZO)", ExpressionResultKind.Condition)]
        [InlineData("ALTO", ExpressionResultKind.Number)]
        [InlineData("SI(ALTO > 200, 3, 2) * 2", ExpressionResultKind.Number)]
        [InlineData("MAX(SI(O(REFUERZO, Y), ALTO, N), 1)", ExpressionResultKind.Number)]
        public void AFormulaGivesANumberOrACondition(string text, ExpressionResultKind kind)
        {
            Assert.True(ExpressionResultKinds.TryOf(BindOk(text, Names), Names.Symbols, out var given));
            Assert.Equal(kind, given);
        }

        [Theory]
        [InlineData("SI(ALTO, 3, 2)", "SI necesita una condición en su primer lugar, por ejemplo ALTO > 200, y «ALTO» da un número.")]
        [InlineData("SI(ALTO > 2, 3, REFUERZO)", "Los dos valores de SI tienen que ser de la misma clase: dos números o dos condiciones.")]
        [InlineData("SI(ALTO > 2, 3)", "SI lleva tres argumentos: SI(condición, valor si se cumple, valor si no).")]
        [InlineData("Y(ALTO > 2, N)", "Y, O y NO necesitan condiciones, y «N» da un número: compáralo, por ejemplo N > 0.")]
        [InlineData("NO((N + 1))", "Y, O y NO necesitan condiciones, y «N + 1» da un número: compáralo, por ejemplo N + 1 > 0.")]
        [InlineData("O(REFUERZO)", "Y y O llevan dos condiciones o más, separadas por «, ».")]
        [InlineData("NO(REFUERZO, Y)", "NO lleva una sola condición.")]
        [InlineData("ABS(1, 2)", "MIN y MAX llevan dos argumentos o más, y ABS uno, separados por «, ».")]
        [InlineData("REFUERZO * 12", "«REFUERZO» da Sí o No, y ahí va un número: usa SI(REFUERZO, 1, 0).")]
        [InlineData("-(ALTO > 2)", "«ALTO > 2» da Sí o No, y ahí va un número: usa SI(ALTO > 2, 1, 0).")]
        [InlineData("MAX(ALTO, REFUERZO)", "«REFUERZO» da Sí o No, y ahí va un número: usa SI(REFUERZO, 1, 0).")]
        [InlineData("REFUERZO = 1", "Compara dos números: «REFUERZO» ya da Sí o No. Escríbelo solo, o NO(REFUERZO).")]
        [InlineData("ALTO > 2 > 1", "No se encadenan comparaciones: en vez de A < B < C, escribe Y(A < B, B < C).")]
        [InlineData("SI(ALTO > 2, Sí, No)", "No hay ninguna variable llamada «Sí». Una condición ya da Sí o No ella sola: =ALTO > 200.")]
        [InlineData("IF(ALTO > 2, 3, 2)", "Función desconocida «IF»: solo hay MIN, MAX, ABS, SI, Y, O y NO.")]
        public void EachMistakeSaysWhatToWrite(string text, string says)
        {
            var parsed = ExpressionParser.Parse(text);
            var found = parsed.Succeeded ? BindFails(text, Names) : parsed.Diagnostics;
            Assert.Equal(says, ProjectVariableDiagnosticText.Describe(found.Select(one => one.Code), text, found.Select(one => one.Span)));
        }

        /// <summary>A formula read from a file has no text to quote: it still says something of its own for every code.</summary>
        [Fact]
        public void EveryCodeHasItsTextWithoutAPiece()
        {
            var said = Enum.GetValues<ExpressionDiagnosticCode>().Where(code => code >= ExpressionDiagnosticCode.ChainedComparison)
                .Select(code => ProjectVariableDiagnosticText.Describe(new[] { code }, null, null)).ToList();
            Assert.Equal(7, said.Distinct().Count());
            Assert.DoesNotContain("La fórmula no es válida.", said);
        }

        /// <summary>A list enters no formula: whoever asked for it says so by its name, and the engine adds no other reason.</summary>
        [Fact]
        public void AListIsNotCalledANumberNorACondition()
        {
            Assert.Equal(Compare(BoundBinaryOperator.GreaterThan, Ref(5), Num(2)), BindOk("ESTILO > 2", Names));
            Assert.False(ExpressionResultKinds.Gives(BindOk("ESTILO > 2", Names), Names.Symbols, ExpressionResultKind.Condition));
            Assert.False(ExpressionResultKinds.Gives(Ref(5), Names.Symbols, ExpressionResultKind.Number));
        }

        // ------------------------------------------------------------------ the evaluation

        [Theory]
        [InlineData("ALTO > 200", 200, 0)]
        [InlineData("ALTO > 200", 201, 1)]
        [InlineData("ALTO >= 200", 200, 1)]
        [InlineData("ALTO < 200", 200, 0)]
        [InlineData("ALTO < 200", 199, 1)]
        [InlineData("ALTO <= 200", 200, 1)]
        [InlineData("ALTO = 200", 200, 1)]
        [InlineData("ALTO <> 200", 200, 0)]
        [InlineData("SI(ALTO > 200, 3, 2)", 240, 3)]
        [InlineData("SI(ALTO > 200, 3, 2)", 120, 2)]
        [InlineData("SI(ALTO > 200, 3, SI(ALTO > 100, 2, 1))", 60, 1)]
        [InlineData("SI(ALTO > 200, ALTO > 1, ALTO > 1000)", 120, 0)]
        public void AConditionIsWorthOneOrZeroAndSiChooses(string text, double alto, double value) => Assert.Equal(value, Value(text, alto));

        [Theory]
        [InlineData(true, true, 1, 1, 0)]
        [InlineData(true, false, 0, 1, 0)]
        [InlineData(false, true, 0, 1, 1)]
        [InlineData(false, false, 0, 0, 1)]
        public void YOAndNoAreTheOnesOfAlways(bool first, bool second, double and, double or, double not)
        {
            Assert.Equal(and, Value("Y(REFUERZO, Y)", refuerzo: first, y: second));
            Assert.Equal(or, Value("O(REFUERZO, Y)", refuerzo: first, y: second));
            Assert.Equal(not, Value("NO(REFUERZO)", refuerzo: first));
        }

        /// <summary><c>0.1 * 3</c> is not 0.3 for the machine, and for whoever writes it, it is.</summary>
        [Theory]
        [InlineData("0.1 * 3 = 0.3", 1)]
        [InlineData("0.1 * 3 > 0.3", 0)]
        [InlineData("0.1 * 3 <= 0.3", 1)]
        [InlineData("0.1 * 3 <> 0.3", 0)]
        [InlineData("ALTO / 3 * 3 >= ALTO", 1)]
        [InlineData("0.3 < 0.3001", 1)] // a difference that can be written is one
        [InlineData("1000000.001 > 1000000", 1)]
        [InlineData("0.0000001 > 0", 1)]
        public void TheNoiseOfTheDecimalsIsNotADifference(string text, double value) => Assert.Equal(value, Value(text, alto: 133.7));

        [Fact]
        public void OnlyTheBranchThatIsChosenIsEvaluated()
        {
            Assert.Equal(0, Value("SI(N > 0, ALTO / N, 0)", alto: 12, n: 0));
            Assert.Equal(4, Value("SI(N > 0, ALTO / N, 0)", alto: 12, n: 3));
            Assert.Equal(7, Value("SI(N = 0, 7, SI(N > 0, ALTO / N, ALTO / 0))", alto: 12, n: 0));

            // Y and O look at all of theirs, and a condition that has no value gives none to the whole.
            foreach (var text in new[] { "SI(N > 0, 1, ALTO / N)", "O(N = 0, ALTO / N > 1)", "SI(ALTO / N > 1, 1, 2)" })
            {
                var failed = ExpressionEvaluator.Evaluate(BindOk(text, Names), Names, Values((Id(1), 12), (Id(2), 0)));
                Assert.False(failed.Succeeded, text);
                Assert.Equal(ExpressionDiagnosticCode.DivisionByZero, failed.Diagnostics[0].Code);
            }
        }

        // ------------------------------------------------------------------ the register

        private static RegistryEvaluation Register(params (int Id, string Name, ExpressionResultKind? Kind, string Text)[] variables)
        {
            var names = Context(variables.Select(one => Kind(one.Id, one.Name, one.Kind)).ToArray());
            return RegistryEvaluation.Evaluate(ExpressionContext.Create(Table(variables.Select(one => new SymbolEntry(
                Id(one.Id), SymbolScope.Project, one.Name,
                double.TryParse(one.Text, out var literal) ? SymbolDefinition.FromLiteral(literal) : SymbolDefinition.FromExpression(BindOk(one.Text, names)), one.Kind)).ToArray())));
        }

        private const ExpressionResultKind Number = ExpressionResultKind.Number;
        private const ExpressionResultKind Condition = ExpressionResultKind.Condition;

        /// <summary>A dependency with no value stops the formula though its branch is not the chosen one, and a cycle is one over both branches.</summary>
        [Fact]
        public void TheDependenciesAreTheOnesOfBothBranches()
        {
            var failed = Register((1, "A", Number, "1"), (2, "MALA", Number, "A / 0"), (3, "B", Number, "SI(A > 0, 5, MALA)"));
            Assert.Equal(ExpressionDiagnosticCode.DependencyFailed, failed.Result(Id(3)).Diagnostics[0].Code);

            var cycle = Register((1, "A", Number, "SI(B, 1, 2)"), (2, "B", Condition, "SI(1 > 0, 2 > 1, A > 1)"));
            Assert.Contains(cycle.Result(Id(1)).Diagnostics, one => one.Code == ExpressionDiagnosticCode.Cycle);
            Assert.Contains(cycle.Result(Id(2)).Diagnostics, one => one.Code == ExpressionDiagnosticCode.Cycle);
        }

        /// <summary>Only a file edited by hand has a Sí/No with the formula of a number, or a length with the one of a condition: neither has a value.</summary>
        [Fact]
        public void AStoredFormulaOfTheOtherKindHasNoValue()
        {
            var evaluation = Register((1, "A", Number, "3"), (2, "MAL", Condition, "A * 2"), (3, "PEOR", Number, "A > 2"), (4, "BIEN", Condition, "A > 2"), (5, "USA", Number, "PEOR + 1"));
            Assert.Equal(1, evaluation.Result(Id(4)).Value);
            foreach (var wrong in new[] { 2, 3 })
            {
                Assert.False(evaluation.Result(Id(wrong)).Succeeded);
                Assert.Equal(ExpressionDiagnosticCode.ResultKindMismatch, evaluation.Result(Id(wrong)).Diagnostics.Single().Code);
            }

            Assert.Equal(new[] { ExpressionDiagnosticCode.ResultKindMismatch }, evaluation.Result(Id(5)).RootCauses.Select(root => root.Code));
        }

        // ------------------------------------------------------------------ written back

        [Theory]
        [InlineData("alto>200", "ALTO > 200")]
        [InlineData("ALTO ≥ 200", "ALTO >= 200")]
        [InlineData("(ALTO + 2) > (N * 3)", "ALTO + 2 > N * 3")]
        [InlineData("sí(alto<>2 , 3 , 2)", "SI(ALTO <> 2, 3, 2)")]
        [InlineData("y(refuerzo, (alto = 2))", "Y(REFUERZO, ALTO = 2)")]
        [InlineData("(SI(ALTO > 2, 3, 2)) * -1", "SI(ALTO > 2, 3, 2) * -1")]
        public void AConditionIsWrittenWithTheParenthesesItNeeds(string text, string written)
            => Assert.Equal(written, ExpressionFormatter.Format(BindOk(text, Names), Names.Symbols));

        /// <summary>
        /// P2.5 of I-49 with conditions: whatever the tree, what is written back is read as the same tree. The trees are built at random with a fixed
        /// seed, well formed as the binder asks; the shapes that only a file has (a comparison inside another) are below.
        /// </summary>
        [Fact]
        public void WhatIsWrittenBackIsReadAsTheSameTree()
        {
            var random = new Random(22);
            var comparisons = Enum.GetValues<BoundBinaryOperator>().Where(ExpressionResultKinds.IsComparison).ToArray();
            BoundExpression Numeric(int depth) => depth == 0
                ? random.Next(3) switch { 0 => Ref(1), 1 => Ref(2), _ => Num(random.Next(1, 400) / 8.0) }
                : random.Next(8) switch
                {
                    0 => Neg(Numeric(depth - 1)),
                    1 => Add(Numeric(depth - 1), Numeric(depth - 1)),
                    2 => Sub(Numeric(depth - 1), Numeric(depth - 1)),
                    3 => Mul(Numeric(depth - 1), Numeric(depth - 1)),
                    4 => Div(Numeric(depth - 1), Numeric(depth - 1)),
                    5 => Call(FunctionId.Max, Numeric(depth - 1), Numeric(depth - 1)),
                    _ => Call(FunctionId.If, Conditional(depth - 1), Numeric(depth - 1), Numeric(depth - 1)),
                };
            BoundExpression Conditional(int depth) => depth == 0
                ? random.Next(2) == 0 ? Ref(3) : Ref(4)
                : random.Next(6) switch
                {
                    0 => Call(FunctionId.And, Conditional(depth - 1), Conditional(depth - 1)),
                    1 => Call(FunctionId.Or, Conditional(depth - 1), Conditional(depth - 1), Conditional(depth - 1)),
                    2 => Call(FunctionId.Not, Conditional(depth - 1)),
                    3 => Call(FunctionId.If, Conditional(depth - 1), Conditional(depth - 1), Conditional(depth - 1)),
                    _ => Compare(comparisons[random.Next(comparisons.Length)], Numeric(depth - 1), Numeric(depth - 1)),
                };

            for (var round = 0; round < 400; round++)
            {
                var tree = round % 2 == 0 ? Conditional(round % 5) : Numeric(round % 5);
                if (tree.NodeCount > ExpressionLimits.MaxNodeCount || tree is BoundNegate { Operand: BoundNumber }) continue;
                if (BoundExpressionSemanticValidation.IsNonCanonical(tree)) continue; // «-(2)» is read as the number -2
                var text = ExpressionFormatter.Format(tree, Names.Symbols);
                Assert.True(tree.Equals(BindOk(text, Names)), text);
                Assert.True(ExpressionResultKinds.Gives(tree, Names.Symbols, round % 2 == 0 ? Condition : Number), text);
                Assert.InRange(TokenCount(text), 1, 6 * tree.NodeCount - 3); // the bound of A1 §4
            }
        }

        [Fact]
        public void AComparisonInsideAnotherTakesParenthesesOnBothSides()
        {
            var inner = Compare(BoundBinaryOperator.LessThan, Ref(1), Ref(2));
            Assert.Equal("(ALTO < N) = 1", ExpressionFormatter.Format(Compare(BoundBinaryOperator.Equal, inner, Num(1)), Names.Symbols));
            Assert.Equal("1 = (ALTO < N)", ExpressionFormatter.Format(Compare(BoundBinaryOperator.Equal, Num(1), inner), Names.Symbols));
            Assert.Equal("(ALTO < N) * 2", ExpressionFormatter.Format(Mul(inner, Num(2)), Names.Symbols));
        }

        // ------------------------------------------------------------------ stored

        [Fact]
        public void AConditionIsStoredWithItsOwnTokensAndComesBackTheSame()
        {
            var tree = BindOk("SI(Y(ALTO > 200, NO(REFUERZO)), N, SI(O(ALTO <= 1, ALTO <> N), 2, 3))", Names);
            var stored = PersistedBoundExpressionJson.WriteBomItem(tree);
            Assert.Equal(tree, PersistedBoundExpressionJson.ReadBomItem(stored));

            string Ref(int n) => G8ContractTestSupport.Reference(Key(n));
            string Num(double n) => G8ContractTestSupport.Number(n);
            Assert.Equal(
                G8ContractTestSupport.Call("SI",
                    G8ContractTestSupport.Call("Y", G8ContractTestSupport.Binary("gt", Ref(1), Num(200)), G8ContractTestSupport.Call("NO", Ref(3))), Ref(2),
                    G8ContractTestSupport.Call("SI", G8ContractTestSupport.Call("O", G8ContractTestSupport.Binary("le", Ref(1), Num(1)), G8ContractTestSupport.Binary("ne", Ref(1), Ref(2))),
                        Num(2), Num(3))),
                stored.GetRawText());
        }

        /// <summary>The same formula as before this lote is written byte by byte as before, so an older RackCad keeps reading it.</summary>
        [Fact]
        public void AFormulaWithoutConditionsIsStoredAsBefore()
        {
            var tree = BindOk("MAX(ALTO * 2, -N, ABS(3.5)) + 100[mm]", Names);
            Assert.Equal(
                "{\"Node\":\"add\",\"Left\":{\"Node\":\"call\",\"Function\":\"MAX\",\"Arguments\":["
                + "{\"Node\":\"mul\",\"Left\":{\"Node\":\"ref\",\"Namespace\":\"projectVariable\",\"Id\":\"" + Key(1) + "\"},\"Right\":{\"Node\":\"number\",\"Value\":2}},"
                + "{\"Node\":\"neg\",\"Operand\":{\"Node\":\"ref\",\"Namespace\":\"projectVariable\",\"Id\":\"" + Key(2) + "\"}},"
                + "{\"Node\":\"call\",\"Function\":\"ABS\",\"Arguments\":[{\"Node\":\"number\",\"Value\":3.5}]}]},"
                + "\"Right\":{\"Node\":\"number\",\"Value\":100,\"Unit\":\"mm\"}}",
                PersistedBoundExpressionJson.WriteBomItem(tree).GetRawText());
        }

        /// <summary>The world of the tokens is closed: what this version does not know, it refuses; as an older one does with these (ADR-0067 §6).</summary>
        [Theory]
        [InlineData("{\"Node\":\"if\",\"Left\":{\"Node\":\"number\",\"Value\":1},\"Right\":{\"Node\":\"number\",\"Value\":1}}")]
        [InlineData("{\"Node\":\"GT\",\"Left\":{\"Node\":\"number\",\"Value\":1},\"Right\":{\"Node\":\"number\",\"Value\":1}}")]
        [InlineData("{\"Node\":\"call\",\"Function\":\"si\",\"Arguments\":[{\"Node\":\"number\",\"Value\":1}]}")]
        [InlineData("{\"Node\":\"call\",\"Function\":\"AND\",\"Arguments\":[{\"Node\":\"number\",\"Value\":1}]}")]
        [InlineData("{\"Node\":\"gt\",\"Left\":{\"Node\":\"number\",\"Value\":1}}")]
        public void ATokenItDoesNotKnowIsNotRead(string json)
            => Assert.Null(PersistedBoundExpressionJson.ReadBomItem(JsonDocument.Parse(json).RootElement));
    }
}
