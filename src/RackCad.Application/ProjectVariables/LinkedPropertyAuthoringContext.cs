using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using RackCad.Application.Expressions;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// One expression-visible project variable from a single accredited registry snapshot. Visibility is independent
    /// from current numeric usability: a failed symbol must still bind by identity so its structured failure survives.
    /// </summary>
    public sealed class LinkedPropertyAuthoringSymbol
    {
        internal LinkedPropertyAuthoringSymbol(
            VariableId variableId,
            string name,
            VariableType variableType,
            RegistrySymbolResult evaluation)
        {
            VariableId = variableId;
            Name = name ?? string.Empty;
            VariableType = variableType;
            Evaluation = evaluation ?? throw new ArgumentNullException(nameof(evaluation));
        }

        public VariableId VariableId { get; }

        public string Name { get; }

        public VariableType VariableType { get; }

        /// <summary>The G7 result, including diagnostics and root causes when this symbol failed.</summary>
        public RegistrySymbolResult Evaluation { get; }
    }

    /// <summary>
    /// Expression authoring authority for one linked-property type. It carries every compatible symbol from one
    /// accredited snapshot, while direct-reference choices remain a separate healthy-only projection.
    /// </summary>
    public sealed class LinkedPropertyAuthoringContext
    {
        private LinkedPropertyAuthoringContext(
            ExpressionContext expressionContext,
            IReadOnlyList<LinkedPropertyAuthoringSymbol> symbols,
            LinkedPropertyDomain domain,
            bool emptyIsAutomatic,
            double automaticValue,
            bool unlinksToAutomatic,
            bool readsDecimalComma,
            string numberFormat,
            VariableType variableType)
        {
            ExpressionContext = expressionContext ?? throw new ArgumentNullException(nameof(expressionContext));
            Symbols = symbols ?? throw new ArgumentNullException(nameof(symbols));
            Domain = domain;
            EmptyIsAutomatic = emptyIsAutomatic;
            AutomaticValue = automaticValue;
            UnlinksToAutomatic = unlinksToAutomatic;
            ReadsDecimalComma = readsDecimalComma;
            NumberFormat = numberFormat;
            VariableType = variableType;
        }

        /// <summary>
        /// The type the property asks of the variable a direct reference names (I-74 Lote 08, ADR-0060 §2). A formula may also use the other
        /// numeric type: <see cref="Symbols"/> has both, and only this one is offered.
        /// </summary>
        public VariableType VariableType { get; }

        public IReadOnlyList<LinkedPropertyAuthoringSymbol> Symbols { get; }

        /// <summary>
        /// The domain of the accredited property this context authors for (I-74 Lote 02, Proposal V3 §2): it travels as data with the
        /// accreditation, and the session and the authoring read it from here.
        /// </summary>
        public LinkedPropertyDomain Domain { get; }

        /// <summary>The measure may be left empty, and then it is computed (I-74 Lote 04, ADR-0056).</summary>
        public bool EmptyIsAutomatic { get; }

        /// <summary>The number that stands for the empty field of an optional measure (I-74 Lote 16).</summary>
        public double AutomaticValue { get; }

        /// <summary>«Desvincular» leaves the optional measure empty, and not with the number it had (I-74 Lote 16, ADR-0064 Q-3).</summary>
        public bool UnlinksToAutomatic { get; }

        /// <summary>A number by hand may be written with decimal comma (I-74 Lote 15: the fields of a Dinámico).</summary>
        public bool ReadsDecimalComma { get; }

        /// <summary>How the field writes a number (I-74 Lote 20: the plates of a Cantilever go to the sixteenth, 0.1875).</summary>
        public string NumberFormat { get; }

        internal ExpressionContext ExpressionContext { get; }

        internal static LinkedPropertyAuthoringContext For(
            LinkedPropertyRow descriptor,
            UsableProjectVariablesRegistry registry)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            if (registry == null) throw new ArgumentNullException(nameof(registry));

            var registryContext = ProjectVariablesExpressionAdapter.From(registry);
            var evaluation = RegistryEvaluation.Evaluate(registryContext);
            var symbols = new List<LinkedPropertyAuthoringSymbol>();
            var authoringEntries = new List<SymbolEntry>();
            foreach (var target in registry.Targets())
            {
                if (!VariableTypes.EntersFormulaOf(descriptor.VariableType, target.VariableType)) // numbers and conditions combine (ADR-0060 §1, ADR-0067 §5)
                {
                    continue;
                }

                var id = SymbolId.ProjectVariable(target.VariableId.Value);
                var result = evaluation.Result(id);
                symbols.Add(new LinkedPropertyAuthoringSymbol(
                    target.VariableId,
                    target.Name,
                    target.VariableType,
                    result));
                // The binder context deliberately contains only compatible symbols. The definition is a neutral
                // placeholder: property evaluation consumes the G7 snapshot values/results carried alongside it.
                authoringEntries.Add(new SymbolEntry(
                    id,
                    SymbolScope.Project,
                    target.Name ?? string.Empty,
                    SymbolDefinition.FromLiteral(result.Succeeded ? result.Value : 0.0),
                    VariableTypes.ResultKindOf(target.VariableType)));
            }

            return new LinkedPropertyAuthoringContext(
                ExpressionContext.Create(SymbolTable.Create(authoringEntries)),
                new ReadOnlyCollection<LinkedPropertyAuthoringSymbol>(symbols),
                descriptor.Domain,
                descriptor.EmptyIsAutomatic,
                descriptor.AutomaticValue,
                descriptor.EmptyIsAutomatic && descriptor.UnlinksToAutomatic,
                descriptor.ReadsDecimalComma,
                descriptor.NumberFormat,
                descriptor.VariableType);
        }

        /// <summary>
        /// The healthy direct-reference choices, as a list that carries the domain of the accredited property even when it is empty
        /// (AR-L02-22).
        /// </summary>
        internal IReadOnlyList<LinkedPropertyOption> DirectSelectionOptions()
        {
            var options = new List<LinkedPropertyOption>();
            foreach (var symbol in Symbols)
            {
                if (!symbol.Evaluation.Succeeded || !VariableTypes.Takes(VariableType, symbol.VariableType)) // its own type; a number, any number (ADR-0080)
                {
                    continue;
                }

                // The options of an accreditation carry the domain of its property (I-74 Lote 02, V3 §9).
                options.Add(new LinkedPropertyOption(
                    symbol.VariableId,
                    symbol.Name,
                    symbol.VariableType,
                    symbol.Evaluation.Value,
                    Domain));
            }

            return new AccreditedLinkedPropertyOptions(options, Domain);
        }
    }
}
