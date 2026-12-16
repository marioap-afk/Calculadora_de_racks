using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// The list «Tipo de cabecera» for a variable (I-74 Lote 18, decision 7 of the Owner): the type of every cabecera of the rack, the same words
    /// in the three systems. A variable gives the type, and the rack takes the post a new rack of that type has with its peralte; with the type it
    /// already has nothing changes, so a post chosen by hand stays.
    /// </summary>
    public static class HeaderTypes
    {
        public static IReadOnlyList<ChoiceOption> Options { get; } = new[]
        {
            new ChoiceOption(nameof(FrameConstruction.Formed), "Formada"),
            new ChoiceOption(nameof(FrameConstruction.StructuralBolted), "Estructural atornillada"),
        };

        /// <summary>The number the option of a type travels with.</summary>
        public static double Of(FrameConstruction construction) => ChoiceCodes.Of(construction.ToString());

        /// <summary>The type of an option; null for a number that is not one.</summary>
        public static FrameConstruction? Of(double value)
        {
            var text = ChoiceCodes.TextOf(value);
            return Options.FirstOrDefault(option => ChoiceCodes.Same(option.Text, text)) is { } known ? Enum.Parse<FrameConstruction>(known.Text) : null;
        }

        public static string Label(FrameConstruction construction) => Options.First(option => option.Text == construction.ToString()).Label;

        /// <summary>
        /// Why a rack does not take that option: it is not one of the list, or the catalog has no post for a cabecera of that type; null when it
        /// does. With no catalog only the list is judged.
        /// </summary>
        internal static string Refusal(double value, string text, RackCatalog catalog)
            => Of(value) is not { } type ? "«" + text + "» no es una opción de la lista «" + VariableTypes.ListName(VariableType.ChoiceHeaderType) + "»"
                : catalog != null && RackHeaderPosts.Default(catalog, type) == null ? "el catálogo no tiene postes para una cabecera «" + Label(type) + "»"
                : null;

        /// <summary>
        /// Why that type does not go with the template of cabecera of a Dinámico or of a Push Back (I-76), which gives its own; null when it does.
        /// </summary>
        internal static string Misfit(DrawingCabeceraTemplate template, FrameConstruction type)
            => template?.Cabecera is { } cabecera && cabecera.Construction != type
                ? "lo da la plantilla de cabecera «" + template.Name + "». Desvincula el tipo de cabecera, o elige «Calculadas» en «Plantilla de cabecera»."
                : null;

        /// <summary>The words of a change of the type, for the notice of a rack.</summary>
        internal static string Change(FrameConstruction before, FrameConstruction after)
            => before == after ? null : "la cabecera pasa de «" + Label(before) + "» a «" + Label(after) + "», con el poste de ese tipo";
    }
}
