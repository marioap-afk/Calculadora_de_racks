using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// The lists «Dónde va el tope» and «Contra qué fondo» of the tope of a Selectivo for a variable (I-74 Lote 18, decision 6 of the Owner):
    /// the choices of <see cref="SelectiveTopePosition"/>, with the gaps between fondos numbered from the left. A rack takes a gap only when it
    /// has it, and «Contra qué fondo» only while its tope goes in a gap: in a face there is one post.
    /// </summary>
    public static class TopePositions
    {
        private const string GapText = "TopeGap";

        private static readonly (string Text, string Code, string Label)[] Places = new[] { ("TopeLeft", SelectiveTopePosition.LeftFace, "Cara izquierda") }
            .Concat(Enumerable.Range(1, SelectiveRackDefaults.MaxDepthCount - 1).Select(gap => (GapText + N(gap), SelectiveTopePosition.Gap(gap),
                "Entre fondo " + N(gap) + " y fondo " + N(gap + 1))))
            .Concat(new[] { ("TopeRight", SelectiveTopePosition.RightFace, "Cara derecha"), ("TopeBothFaces", SelectiveTopePosition.BothFaces, "Las dos caras (rack de 1 fondo)") })
            .ToArray();

        // What a rack read may have and no list offers (I-73): kept behind a link as it was.
        private static readonly (string Text, string Code, string Label)[] OnlyRead =
        {
            ("TopeNone", SelectiveTopePosition.Nothing, "Ninguno (no se dibuja)"),
            ("TopeGapAndRight", SelectiveTopePosition.LegacyGapAndRight, "Entre los dos últimos fondos y cara derecha"),
        };

        private static readonly (string Text, string Code, string Label)[] Sides =
        {
            ("AgainstLeft", SelectiveTopePosition.AgainstLeft, "El fondo de la izquierda"),
            ("AgainstRight", SelectiveTopePosition.AgainstRight, "El fondo de la derecha"),
            ("AgainstBoth", SelectiveTopePosition.AgainstBoth, "Los dos"),
        };

        /// <summary>The options of «Dónde va el tope», left to right.</summary>
        public static IReadOnlyList<ChoiceOption> WhereOptions { get; } = Places.Select(place => new ChoiceOption(place.Text, place.Label)).ToList();

        /// <summary>The options of «Contra qué fondo».</summary>
        public static IReadOnlyList<ChoiceOption> AgainstOptions { get; } = Sides.Select(side => new ChoiceOption(side.Text, side.Label)).ToList();

        /// <summary>Why «Contra qué fondo» takes no variable now.</summary>
        internal const string OnAFace = "el tope va en una cara del rack, y «Contra qué fondo» solo se elige entre dos fondos";

        internal static double Where(SelectiveSafetySelection tope, int fondos)
        {
            var read = SelectiveTopePosition.Read(tope, fondos);
            return read.IsGap ? ChoiceCodes.Of(GapText + N(read.Gap)) : CodeOf(Places.Concat(OnlyRead), read.Where); // a rack read may have more fondos than the window gives
        }

        /// <summary>The side the tope goes against; 0 while it goes in a face, where there is nothing to choose.</summary>
        internal static double Against(SelectiveSafetySelection tope, int fondos)
            => SelectiveTopePosition.Read(tope, fondos) is { IsGap: true } reading ? CodeOf(Sides, reading.Against) : 0.0;

        /// <summary>Puts the place in the tope, also one that is only read (what a rack had before its link). Nothing when it already has it.</summary>
        internal static void PutWhere(SelectiveSafetySelection tope, int fondos, double value)
        {
            if (Where(tope, fondos) == value || (Code(Places.Concat(OnlyRead), value) ?? GapOf(value)) is not { } code) return;
            SelectiveTopePosition.Restore(tope, fondos, code);
        }

        /// <summary>Puts the side in the tope; in a face it is kept for the gap that the variable of «Dónde va el tope» may give.</summary>
        internal static void PutAgainst(SelectiveSafetySelection tope, int fondos, double value)
        {
            if (Against(tope, fondos) == value || Code(Sides, value) is not { } code) return;
            SelectiveTopePosition.KeepAgainst(tope, fondos, code);
        }

        /// <summary>Why a rack of <paramref name="fondos"/> fondos does not take that place from a variable; null when it does.</summary>
        internal static string WhereRefusal(int fondos, double value)
        {
            if (Code(Places, value) is not { } code) return NotAnOption(VariableType.ChoiceTopeWhere, value);
            if (code == SelectiveTopePosition.BothFaces && fondos > 1) return "«Las dos caras» solo existe en un rack de 1 fondo, y este tiene " + N(fondos);
            var gap = System.Array.IndexOf(Places.Select(place => place.Code).ToArray(), code);
            return gap >= 1 && gap < SelectiveRackDefaults.MaxDepthCount && gap > fondos - 1
                ? "el rack tiene " + N(fondos) + (fondos == 1 ? " fondo" : " fondos") + " y no tiene el hueco «" + Places[gap].Label + "»"
                : null;
        }

        /// <summary>Why the tope does not take that side from a variable; null when it does.</summary>
        internal static string AgainstRefusal(SelectiveSafetySelection tope, int fondos, double value)
            => Code(Sides, value) == null ? NotAnOption(VariableType.ChoiceTopeAgainst, value)
                : tope != null && !SelectiveTopePosition.Read(tope, fondos).IsGap ? OnAFace : null;

        // The gap of a rack read that the list does not name.
        private static string GapOf(double value)
            => ChoiceCodes.TextOf(value) is { } text && text.StartsWith(GapText, System.StringComparison.OrdinalIgnoreCase)
               && int.TryParse(text.Substring(GapText.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var gap)
                ? SelectiveTopePosition.Gap(gap) : null;

        private static string NotAnOption(VariableType type, double value)
            => "«" + (ChoiceCodes.TextOf(value) ?? string.Empty) + "» no es una opción de la lista «" + VariableTypes.ListName(type) + "»";

        private static double CodeOf(IEnumerable<(string Text, string Code, string Label)> options, string code)
            => ChoiceCodes.Of(options.First(option => option.Code == code).Text);

        private static string Code(IEnumerable<(string Text, string Code, string Label)> options, double value)
            => ChoiceCodes.TextOf(value) is { } text ? options.FirstOrDefault(option => ChoiceCodes.Same(option.Text, text)).Code : null;

        private static string N(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
