using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.Application.CustomProperties
{
    /// <summary>A text variable of the drawing, as a property offers it (I-74 Lote 19, ADR-0065): its identity, its name and its text.</summary>
    public sealed record TextVariable(string VariableId, string Name, string Text);

    /// <summary>
    /// The text variables a custom property can be linked to (I-74 Lote 19, ADR-0065). PURE: whoever read the register gives them, and it says
    /// only the text each variable has there. The properties know nothing else of the variables.
    ///
    /// <para>
    /// <see cref="Unknown"/> is not «there is none»: the register was not read, or this build cannot administer it. With it nothing is linked
    /// and no linked property changes its text.
    /// </para>
    /// </summary>
    public sealed class PropertyTexts
    {
        private PropertyTexts(bool isKnown, IReadOnlyList<TextVariable> variables)
        {
            IsKnown = isKnown;
            Variables = variables;
        }

        public static PropertyTexts Unknown { get; } = new PropertyTexts(false, Array.Empty<TextVariable>());

        public bool IsKnown { get; }

        /// <summary>The text variables, by their name.</summary>
        public IReadOnlyList<TextVariable> Variables { get; }

        /// <summary>The text variables of a register that was read, also when it has none.</summary>
        public static PropertyTexts Known(IReadOnlyList<TextVariable> variables) => new PropertyTexts(true, variables ?? Array.Empty<TextVariable>());

        public TextVariable Find(string variableId)
            => string.IsNullOrWhiteSpace(variableId) ? null
                : Variables.FirstOrDefault(variable => string.Equals(variable.VariableId, variableId.Trim(), StringComparison.OrdinalIgnoreCase));

        /// <summary>Whether a text can be the id of a variable: the same rule of the register, a GUID.</summary>
        internal static bool IsVariableId(string text) => !string.IsNullOrWhiteSpace(text) && Guid.TryParse(text, out _);

        /// <summary>The text of a variable; null when it is not a text variable of this register.</summary>
        public string TextOf(string variableId) => Find(variableId)?.Text;
    }
}
