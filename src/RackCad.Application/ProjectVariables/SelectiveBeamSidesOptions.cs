using System.Collections.Generic;
using System.Linq;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// I-78: the options of the list «Lados del larguero», with the words the window gives them: the larguero on both sides of the cell (what
    /// every cell had), only on the front posts, or only on the back ones. A variable stores the name of <see cref="SelectiveBeamSides"/>.
    /// </summary>
    public static class SelectiveBeamSidesOptions
    {
        private static readonly (SelectiveBeamSides Sides, string Label)[] All =
        {
            (SelectiveBeamSides.Both, "Los dos lados"),
            (SelectiveBeamSides.Front, "Solo adelante"),
            (SelectiveBeamSides.Back, "Solo atrás"),
        };

        public static IReadOnlyList<ChoiceOption> Options { get; } = All.Select(sides => new ChoiceOption(sides.Sides.ToString(), sides.Label)).ToList();

        /// <summary>The words of <paramref name="sides"/> («Solo adelante»); those of both for a value this build does not know.</summary>
        public static string Label(SelectiveBeamSides sides)
        {
            foreach (var (option, label) in All) if (option == sides) return label;
            return All[0].Label;
        }

        /// <summary>The number of the option of <paramref name="sides"/>.</summary>
        public static double Code(SelectiveBeamSides sides) => ChoiceCodes.Of(sides.ToString());

        /// <summary>The sides of an option; null for a number that is not one.</summary>
        public static SelectiveBeamSides? Of(double value)
        {
            var text = ChoiceCodes.TextOf(value);
            foreach (var (sides, _) in All) if (ChoiceCodes.Same(sides.ToString(), text)) return sides;
            return null;
        }
    }
}
