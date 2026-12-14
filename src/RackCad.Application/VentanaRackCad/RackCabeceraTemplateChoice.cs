using System.Globalization;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-76 (Owner, 2026-12-13: «Todo el rack»): choosing the cabecera template of a Dinámico or a Push Back, the same rule in both editors.
    /// A rack takes a template for all its calculated cabeceras (<see cref="DynamicCabeceraTemplate"/>), or none.
    /// </summary>
    public static class RackCabeceraTemplateChoice
    {
        /// <summary>
        /// Why the rack of <paramref name="construction"/>, resolved as <paramref name="system"/>, cannot take the template; null when it can,
        /// and for none (the calculated cabeceras). A template of fixed height must reach the top load level of the rack.
        /// </summary>
        public static string Refusal(DrawingCabeceraTemplate template, FrameConstruction construction, DynamicRackSystem system)
        {
            if (template == null) return null;
            if (!DrawingCabeceraTemplates.IsUsable(template)) return DrawingTemplatesText.NotUsable;
            if (template.Cabecera.Construction != construction) return DrawingTemplatesText.WrongType(template, construction);
            if (DynamicCabeceraTemplate.TooLow(template, system))
                return "La plantilla «" + template.Name + "» mide " + Inches(template.Cabecera.Height)
                       + " y queda por debajo del nivel de carga superior del rack (" + Inches(DynamicCabeceraTemplate.TopLoadLevel(system)) + ").";
            return null;
        }

        /// <summary>
        /// The post of the rack with the template: a formed template brings its own, so the load beams of the rack follow the punches of the
        /// cabeceras it draws; a structural one takes the post of the rack (<see cref="DrawingCabeceraTemplates.ForPlace"/>), and so does the
        /// rack without template.
        /// </summary>
        public static string PostOf(DrawingCabeceraTemplate template, string rackPost)
        {
            var own = template?.Cabecera?.Construction == FrameConstruction.Formed ? template.Cabecera.LeftPost?.PostCatalogId : null;
            return string.IsNullOrWhiteSpace(own) ? rackPost : own.Trim();
        }

        /// <summary>Whether the template gives the post of the rack, which then is not chosen apart.</summary>
        public static bool GivesPost(DrawingCabeceraTemplate template)
            => !string.IsNullOrWhiteSpace(template?.Cabecera?.Construction == FrameConstruction.Formed ? template.Cabecera.LeftPost?.PostCatalogId : null);

        private static string Inches(double value) => value.ToString("0.###", CultureInfo.InvariantCulture) + " in";
    }
}
