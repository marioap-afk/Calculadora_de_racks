using System;
using System.Linq;
using RackCad.Application.CustomProperties;
using RackCad.Application.Persistence;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// The text variables of a register, for the custom properties that follow them (I-74 Lote 19, ADR-0065). It is the only door from the
    /// variables to the properties: the properties never read a register, they are given these texts. PURE.
    /// </summary>
    public static class ProjectVariableTexts
    {
        /// <summary>The texts of a register already read; <see cref="PropertyTexts.Unknown"/> when this build cannot administer it.</summary>
        public static PropertyTexts Of(ProjectVariablesReadResult registry)
        {
            if (registry == null) return PropertyTexts.Unknown;
            var accreditation = UsableProjectVariablesRegistry.Accredit(registry);
            return accreditation.IsUsable ? Of(accreditation.Registry) : PropertyTexts.Unknown;
        }

        internal static PropertyTexts Of(UsableProjectVariablesRegistry registry)
            => registry == null
                ? PropertyTexts.Unknown
                : PropertyTexts.Known(registry.Targets()
                    .Where(target => target.VariableType == VariableType.Text && target.Definition.Kind == VariableDefinitionKind.Literal)
                    .Select(target => new TextVariable(target.VariableId.Value, target.Name, ChoiceCodes.TextOf(target.Definition.LiteralValue)))
                    .Where(variable => variable.Text != null)
                    .OrderBy(variable => variable.Name, StringComparer.OrdinalIgnoreCase).ToList());
    }
}
