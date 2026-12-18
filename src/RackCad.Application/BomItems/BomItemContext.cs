using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;

namespace RackCad.Application.BomItems
{
    /// <summary>
    /// The formula of one item in one rack (I-77, ADR-0063): the pieces it counts, or why there is no count. <see cref="Stored"/> is the
    /// formula as the rack keeps it; null when the text is not a formula.
    /// </summary>
    public sealed record BomItemCount(int? Quantity, double? Result, string Error, JsonElement? Stored = null)
    {
        public bool IsCounted => Quantity.HasValue;
    }

    /// <summary>
    /// What the formulas of the calculated items of one rack read (I-77, ADR-0063 §3): the variables of the project and the metrics of that rack
    /// (<see cref="RackItemMetrics"/>), with the one engine of formulas. It types a formula, writes it back and counts; it stores nothing.
    /// </summary>
    public sealed class BomItemContext
    {
        // A quantity is a whole number of pieces and a drawing multiplies it by its copies: past this, the formula is wrong.
        private const int MostPieces = 100_000;

        // What a division or a decimal leaves past the whole number (0.1 * 30 = 3.0000000000000004) is not one more piece. It is of the size of
        // the result, as that remainder is.
        private const double Noise = 1e-9;

        private readonly RackComputedExpressionContext _context;
        private readonly RackItemSource _rack;
        private readonly RackMetricResults _metrics;
        private readonly UsableProjectVariablesRegistry _registry;
        private readonly RegistryEvaluation _variables;

        private BomItemContext(RackItemSource rack, RackMetricResults metrics, UsableProjectVariablesRegistry registry)
        {
            _registry = registry;
            _rack = rack;
            _metrics = metrics;
            var variables = ProjectVariablesExpressionAdapter.From(registry);
            _variables = RegistryEvaluation.Evaluate(variables);
            _context = RackComputedExpressionContext.Create(metrics, variables.Symbols.Entries);
        }

        /// <summary>
        /// The context of a rack; one that cannot be counted as it is gives its measures no value, and only a formula without them counts. Null, with
        /// the reason, when the variables cannot be read.
        /// </summary>
        internal static BomItemContext For(string rackId, RackItemSource rack, ProjectVariablesReadResult variables, out string error)
        {
            var accreditation = UsableProjectVariablesRegistry.Accredit(variables);
            error = accreditation.IsUsable ? null : accreditation.Error;
            return accreditation.IsUsable ? new BomItemContext(rack, rack.MeasuresOf(rackId), accreditation.Registry) : null;
        }

        /// <summary>How many of that piece the rack already counts with a number written by hand in its safety; 0 when it counts none.</summary>
        public int CountedByHand(string pieceId) => _rack.ByHand.TryGetValue((pieceId ?? string.Empty).Trim(), out var quantity) ? quantity : 0;

        /// <summary>The names a formula may use: the variables of the drawing that are a number or a Sí/No, as they are written.</summary>
        public IReadOnlyList<string> VariableNames => _registry.Targets()
            .Where(target => VariableTypes.ResultKindOf(target.VariableType).HasValue && !string.IsNullOrWhiteSpace(target.Name))
            .Select(target => target.Name).OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase).ToList();

        /// <summary>The measures of the rack as a formula writes them, what each one counts and what it is worth now; null without a value.</summary>
        public IReadOnlyList<(string Written, string Meaning, double? Value)> Measures
            => RackItemMetrics.ListOf(_rack.Kind).Select(row => (row.Written, row.Meaning,
                _metrics[row.Metric] is { Status: MetricStatus.Available } value ? value.Value : (double?)null)).ToList();

        /// <summary>The formula as it is written, with or without «=» in front.</summary>
        public BomItemCount Type(string text)
        {
            var source = (text ?? string.Empty).Trim();
            if (source.StartsWith("=", StringComparison.Ordinal)) source = source.Substring(1);
            if (source.Trim().Length == 0) return Without("Falta la fórmula de la cantidad.");

            var parsed = ExpressionParser.Parse(source);
            if (!parsed.Succeeded) return Without(Describe(parsed.Diagnostics, source));
            var bound = ExpressionBinder.Bind(parsed.Syntax, _context.Expressions, SymbolScope.Rack);
            return bound.Succeeded ? Count(bound.Expression) : Without(Describe(bound.Diagnostics, source));
        }

        /// <summary>The count of a stored formula.</summary>
        public BomItemCount Count(JsonElement? stored)
            => stored == null ? Without("Está sin corregir en «Partidas del BOM».") // a draft that is being written
                : PersistedBoundExpressionJson.ReadBomItem(stored) is { } expression
                ? Count(expression)
                : Without("Esta versión de RackCad no puede leer su fórmula.");

        /// <summary>A stored formula as it is written, with «=» in front; null when it cannot be written (this build cannot read it, or a name is missing).</summary>
        public string Write(JsonElement? stored)
        {
            var expression = PersistedBoundExpressionJson.ReadBomItem(stored);
            var symbols = _context.Expressions.Symbols;
            return expression == null || BoundExpressionDependencies.DirectDependencies(expression).Any(symbol => !symbols.TryGet(symbol, out _))
                ? null
                : "=" + ExpressionFormatter.Format(expression, symbols);
        }

        private BomItemCount Count(BoundExpression expression)
        {
            var stored = PersistedBoundExpressionJson.WriteBomItem(expression);
            BomItemCount Not(string error) => new BomItemCount(null, null, error, stored);

            var values = new Dictionary<SymbolId, double>();
            foreach (var symbol in BoundExpressionDependencies.DirectDependencies(expression))
            {
                if (symbol.Namespace == SymbolNamespace.Rack)
                {
                    if (!_context.Expressions.Symbols.TryGet(symbol, out _)) return Not("Su fórmula usa una medida del rack que esta versión de RackCad no conoce.");
                    continue;
                }

                if (!VariableId.TryParse(symbol.Key, out var id) || !_registry.TryGetTarget(id, out var variable))
                    return Not("Su fórmula usa una variable que ya no está en el dibujo.");
                if (VariableTypes.StoresText(variable.VariableType))
                    return Not(ProjectVariableMutationPreflight.NotInAFormulaText(variable.Name, variable.VariableType));
                var value = _variables.Result(symbol);
                if (!value.Succeeded) return Not("Su fórmula depende de «" + variable.Name + "», que no tiene valor.");
                values[symbol] = value.Value;
            }

            // A quantity is a number (I-74 Lote 22, ADR-0067 §5): a condition alone would count one piece or none without saying it.
            if (!ExpressionResultKinds.Gives(expression, _context.Expressions.Symbols, ExpressionResultKind.Number))
                return Not(ProjectVariableDiagnosticText.OtherKind(ExpressionResultKind.Number, ExpressionFormatter.Format(expression, _context.Expressions.Symbols)));

            var evaluated = _context.Evaluate(expression, values);
            switch (evaluated.Outcome)
            {
                case RackComputedEvaluationOutcome.Evaluated: break;
                case RackComputedEvaluationOutcome.ComputedReferencesNotAvailable:
                    return Not("Su fórmula usa medidas del rack, y el rack no se puede calcular como está.");
                default: return Not(Describe(evaluated.Diagnostics, null));
            }

            var result = evaluated.Value;
            var noise = Noise * Math.Max(1.0, Math.Abs(result));
            if (result < -noise) return Not("Su fórmula da un número negativo (" + Number(result) + ").");
            if (result > MostPieces) return Not("Su fórmula da más de cien mil piezas (" + Number(result) + ").");
            return new BomItemCount((int)Math.Ceiling(Math.Max(0.0, result - noise)), result, null, stored); // always up (P-3): never one piece short
        }

        private static BomItemCount Without(string error) => new BomItemCount(null, null, error);

        // The words of the page «Variables», except where a formula of an item reads the rack.
        private static string Describe(IReadOnlyList<ExpressionDiagnostic> diagnostics, string source)
        {
            var first = diagnostics.FirstOrDefault();
            var piece = source != null && first?.Span is SourceSpan at && at.Start >= 0 && at.End <= source.Length ? source.Substring(at.Start, at.Length).Trim() : null;
            if (first?.Code == ExpressionDiagnosticCode.UnknownNamespace || first?.Code == ExpressionDiagnosticCode.ScopeViolation)
                return "Antes del punto solo puede ir «Rack», por ejemplo Rack.Frentes.";
            if (first?.Code == ExpressionDiagnosticCode.UnknownSymbol && piece != null && piece.StartsWith("Rack.", StringComparison.OrdinalIgnoreCase))
                return "El rack no tiene la medida «" + piece + "».";
            return ProjectVariableDiagnosticText.Describe(diagnostics.Select(diagnostic => diagnostic.Code), source, diagnostics.Select(diagnostic => diagnostic.Span));
        }

        private static string Number(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);
    }
}
