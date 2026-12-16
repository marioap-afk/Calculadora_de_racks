using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// The list «Estilo de cota» for a variable (I-74 Lote 18, decision 8 of the Owner): «(Automático)» and the dimension styles of the drawing,
    /// the same list of the field. It is the only list that belongs to a drawing and not to the products, so it is judged only where the styles
    /// of the drawing are known (<see cref="SelectiveLinkedContext.DimensionStyles"/>).
    ///
    /// <para>
    /// A rack whose variable names a style the drawing does not have (any more: PURGE takes away one nobody uses) still opens, or its variable
    /// could not be put right. What is refused is to give a variable that style and to draw a rack with it, with the styles of that moment.
    /// </para>
    /// </summary>
    public static class DrawingDimensionStyles
    {
        /// <summary>The first option of the list, as the field says it: the style AutoCAD has current when it draws.</summary>
        public const string Automatic = "(Automático)";

        /// <summary>The options for a drawing with those styles; only «(Automático)» when they are not known.</summary>
        public static IReadOnlyList<ChoiceOption> Options(IReadOnlyList<string> styles)
            => new[] { Automatic }.Concat((styles ?? Array.Empty<string>()).Where(style => !string.IsNullOrWhiteSpace(style)).Select(style => style.Trim()))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(style => new ChoiceOption(style, style))
                .ToList();

        /// <summary>The number the style of a rack travels with; a blank one is «(Automático)».</summary>
        internal static double Code(string style) => ChoiceCodes.Exact(Named(style) ?? Automatic);

        /// <summary>The style a rack keeps for that number: null for «(Automático)», as a rack with none.</summary>
        internal static string Of(double code) => Named(ChoiceCodes.TextOf(code));

        /// <summary>A style with a name, trimmed; null for a blank one and for «(Automático)».</summary>
        public static string Named(string style)
        {
            var trimmed = style?.Trim();
            return string.IsNullOrEmpty(trimmed) || string.Equals(trimmed, Automatic, StringComparison.OrdinalIgnoreCase) ? null : trimmed;
        }

        /// <summary>
        /// «el dibujo no tiene el estilo de cota «X»»; null when it has it, for «(Automático)», and when the styles of the drawing are not known.
        /// AutoCAD compares the names of its styles without regard to case.
        /// </summary>
        public static string Missing(IReadOnlyList<string> styles, string style)
            => styles == null || styles.Count == 0 || Named(style) is not { } named || styles.Any(one => ChoiceCodes.Same(one, named))
                ? null
                : "el dibujo no tiene el estilo de cota «" + named + "»";

        /// <summary>
        /// Why a rack is not written with the style its variable gives; null when the drawing has it, and for a rack whose style is chosen by hand:
        /// that one is written as always.
        /// </summary>
        internal static string Refusal(SelectivePalletDesignDocument authored, SelectivePalletDesign effective, SelectiveLinkedContext context)
            => authored != null && effective != null && authored.HasBindingEntry(SelectiveChoiceProperties.DimensionStyle)
               && Missing(context?.DimensionStyles, effective.DimensionStyle) is { } missing
                ? missing + ", que es el de su variable. Crea ese estilo en el dibujo o elige otro en la variable."
                : null;
    }
}
