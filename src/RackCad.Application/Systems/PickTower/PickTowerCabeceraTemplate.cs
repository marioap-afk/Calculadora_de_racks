using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 8, ADR-0079): the cabecera template of the drawing (I-76) in a picking tower, with the rule of a Dinámico and a Push Back: one
    /// choice for the whole tower, the calculated headers or a template that every header takes with its own depth. The headers over a tunnel stand
    /// on its beam, so they take the recipe at the height that is left for them, also when the template has a fixed height, which is the one of the
    /// headers that stand on the floor.
    /// </summary>
    public static class PickTowerCabeceraTemplate
    {
        /// <summary>The template the headers of the tower take; null for the calculated ones, or a template that cannot be used.</summary>
        public static DrawingCabeceraTemplate Of(PickTowerRack rack)
            => DrawingCabeceraTemplates.IsUsable(rack?.CabeceraTemplate) ? rack.CabeceraTemplate : null;

        /// <summary>The template as the engine takes it for the headers of that height; null without one.</summary>
        internal static DrawingCabeceraTemplate At(PickTowerRack rack, double height)
            => Of(rack) is not { } template ? null
                : template.EachPostHeight || Math.Abs(template.Cabecera.Height - height) < 1e-6 ? template
                : new DrawingCabeceraTemplate
                {
                    Id = template.Id, Name = template.Name, EachPostHeight = true, OwnPostPeralte = template.OwnPostPeralte, Cabecera = template.Cabecera,
                };

        /// <summary>
        /// The peralte the template gives every post of the tower (I-74 Lote 25, ADR-0078), also to the line of posts its beds are hung from; null when
        /// the post has the one of its catalog.
        /// </summary>
        internal static double? PeralteOf(PickTowerRack rack) => DynamicCabeceraTemplate.PeralteOverride(Of(rack), rack.Construction);

        /// <summary>
        /// The tower with a template, or with none. One of fixed height gives the height, so the one written by hand goes: without it, the levels
        /// give it again.
        /// </summary>
        public static PickTowerRack With(PickTowerRack rack, DrawingCabeceraTemplate template)
        {
            var with = rack with { CabeceraTemplate = DrawingCabeceraTemplates.CopyOf(template) };
            return PickTowerHeights.Settled(PickTowerHeights.FixedBy(with) == null ? with : with with { IsHeightCalculated = true });
        }

        /// <summary>
        /// Why the tower cannot take the template; null when it can, and for none. It must be of the type of the tower, reach its top load level, and
        /// fit in every height the tower has headers of.
        /// </summary>
        public static string Refusal(DrawingCabeceraTemplate template, PickTowerRack rack, RackCatalog catalog)
        {
            if (template == null) return null;
            if (!DrawingCabeceraTemplates.IsUsable(template)) return DrawingTemplatesText.NotUsable;
            if (template.Cabecera.Construction != rack.Construction) return DrawingTemplatesText.WrongType(template, rack.Construction);
            if (!template.EachPostHeight && SelectiveCabeceraHeightReview.IsBelowTopLoad(template.Cabecera.Height, PickTowerHeights.TopLoadLevel(rack)))
                return "La plantilla «" + template.Name + "» mide " + PickTowerNumbers.Inches(template.Cabecera.Height)
                       + " y queda por debajo de la cama más alta de la torre (" + PickTowerNumbers.Inches(PickTowerHeights.TopLoadLevel(rack)) + ").";

            var with = With(rack, template);
            var before = new HashSet<string>(PickTowerRules.Check(rack).Where(issue => issue.IsError).Select(issue => issue.Text), StringComparer.Ordinal);
            if (PickTowerRules.Check(with).FirstOrDefault(issue => issue.IsError && !before.Contains(issue.Text)) is { } problem)
                return "Con la plantilla «" + template.Name + "»: " + problem.Text;

            return Misfit(with, catalog);
        }

        /// <summary>Why the template of the tower does not go in one of its heights; null when it goes in all of them, or when the headers are calculated.</summary>
        public static string Misfit(PickTowerRack rack, RackCatalog catalog)
        {
            if (Of(rack) is not { } template) return null;
            foreach (var height in HeightsOf(rack))
            {
                try
                {
                    CabeceraHeightFit.At(template.Cabecera, height, catalog);
                }
                catch (RackOutputBlockedException ex)
                {
                    return "La plantilla «" + template.Name + "» no queda en una cabecera de " + PickTowerNumbers.Inches(height) + ": " + ex.Message;
                }
            }

            return null;
        }

        // The headers on the floor, those over each kind of tunnel and the ones with a height of their own.
        private static IEnumerable<double> HeightsOf(PickTowerRack rack)
        {
            var layout = PickTowerLayout.Of(rack);
            return layout.Lines.SelectMany(line => layout.Modules.Where(module => module.IsHeader).Select(module => line.Spans[module.Index].Height))
                .Where(height => height > 0).Distinct().ToList();
        }
    }
}
