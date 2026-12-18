using System.Collections.Generic;
using System.Linq;
using RackCad.Domain.Systems.Cantilever;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// The fixed lists of a Cantilever (I-74 Lote 20), with the words its editor already gives them: the window and the variables read them from
    /// here. The text of an option is the name of its value in the design.
    /// </summary>
    public static class CantileverChoices
    {
        /// <summary>«Lado de los brazos».</summary>
        public static IReadOnlyList<ChoiceOption> Sides { get; } = new[]
        {
            new ChoiceOption(nameof(CantileverArmSide.PositiveY), "+Y"),
            new ChoiceOption(nameof(CantileverArmSide.NegativeY), "−Y"),
        };

        /// <summary>«Arreglo».</summary>
        public static IReadOnlyList<ChoiceOption> Bodies { get; } = new[]
        {
            new ChoiceOption(nameof(CantileverArmBodyArrangement.Single), "Sencillo"),
            new ChoiceOption(nameof(CantileverArmBodyArrangement.DoubleChannelFacing), "Canal doble enfrentada"),
            new ChoiceOption(nameof(CantileverArmBodyArrangement.DoubleChannelBackToBack), "Canal doble espalda con espalda"),
        };

        /// <summary>«Placa de extremo: tipo».</summary>
        public static IReadOnlyList<ChoiceOption> Ends { get; } = new[]
        {
            new ChoiceOption(nameof(CantileverArmEndPlateMode.None), "Ninguna"),
            new ChoiceOption(nameof(CantileverArmEndPlateMode.Cap), "Placa"),
            new ChoiceOption(nameof(CantileverArmEndPlateMode.Stop), "Placa con tope"),
        };

        /// <summary>«Tipo de tensor».</summary>
        public static IReadOnlyList<ChoiceOption> Braces { get; } = new[]
        {
            new ChoiceOption(nameof(CantileverBraceBodyKind.ColdRolledRound), "Varilla (cold rolled)"),
            new ChoiceOption(nameof(CantileverBraceBodyKind.StructuralSection), "Perfil (estructural)"),
        };

        internal static IEnumerable<ChoiceOption> All => Sides.Concat(Bodies).Concat(Ends).Concat(Braces);

        /// <summary>The options of one of these lists; null for any other type.</summary>
        internal static IReadOnlyList<ChoiceOption> Of(VariableType type)
            => type switch
            {
                VariableType.ChoiceArmSide => Sides,
                VariableType.ChoiceArmBody => Bodies,
                VariableType.ChoiceArmEnd => Ends,
                VariableType.ChoiceBraceKind => Braces,
                _ => null,
            };

        /// <summary>The value of an option of one of these lists; null for a number that is not one.</summary>
        internal static T? ValueOf<T>(double value)
            where T : struct, System.Enum
            => ChoiceCodes.TextOf(value) is { } text && System.Enum.GetNames<T>().FirstOrDefault(name => ChoiceCodes.Same(name, text)) is { } known ? System.Enum.Parse<T>(known) : null;
    }
}
