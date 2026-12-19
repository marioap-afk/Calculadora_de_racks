using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;

namespace RackCad.Application.Systems.Dynamic
{
    /// <summary>
    /// I-76 (Owner, 2026-12-13: «Todo el rack»): the one rule of the cabecera template of the drawing in a Dinámico and in a Push Back, whose
    /// structure is a Dinámico. The rack has ONE choice: the calculated cabeceras, or a template that every calculated cabecera takes, each
    /// with its own depth, the peralte of the rack and, when the template says so, its own height. A cabecera of its own (a module that is not
    /// the calculated one, a line of a Push Back) keeps it. What the template gives is an ordinary cabecera in the place of the calculated
    /// one, so the views and the BOM read it where they read the calculated one (<see cref="DynamicFrontGeometry.HeaderConfigurationAtPost"/>).
    /// </summary>
    public static class DynamicCabeceraTemplate
    {
        /// <summary>The template the calculated cabeceras of the rack take; null for the calculated ones, or a template that cannot be used.</summary>
        public static DrawingCabeceraTemplate Of(DynamicRackSystem system)
            => DrawingCabeceraTemplates.IsUsable(system?.CabeceraTemplate) ? system.CabeceraTemplate : null;

        /// <summary>
        /// The height every cabecera of the rack has whatever its loads ask: a template of fixed height gives its own (the posts, the separators
        /// and the derived posts follow it, as they follow a manual height); otherwise the manual height of the rack, or null.
        /// </summary>
        public static double? HeightOverride(DrawingCabeceraTemplate template, double? manualHeight)
            => DrawingCabeceraTemplates.IsUsable(template) && !template.EachPostHeight ? template.Cabecera.Height : manualHeight;

        /// <summary>
        /// I-74 Lote 25 (ADR-0078): the peralte every post of the rack has whatever the rack says: the one of a template with a peralte of its
        /// own (<see cref="DrawingCabeceraTemplates.GivenPostPeralte"/>), in a formed rack; null = the peralte of the rack. A structural rack
        /// has the channel of its post.
        /// </summary>
        public static double? PeralteOverride(DrawingCabeceraTemplate template, FrameConstruction construction)
            => HeaderConstructionRules.For(construction).TemplateGivesPostPeralte ? DrawingCabeceraTemplates.GivenPostPeralte(template) : null;

        /// <summary>
        /// The cabecera the template of the rack gives a calculated cabecera of <paramref name="module"/> where the rack is
        /// <paramref name="height"/> tall (a template of fixed height ignores it); null when the rack has no template. In a structural rack,
        /// <paramref name="structuralPostId"/> is the post the rack has, which the template takes (<see cref="DrawingCabeceraTemplates.ForPlace"/>).
        /// </summary>
        public static RackFrameConfiguration ForModule(DynamicRackSystem system, DynamicRackModule module, RackCatalog catalog, double height,
            string structuralPostId)
        {
            var template = Of(system);
            return template == null || module == null
                ? null
                : DrawingCabeceraTemplates.ForPlace(template, module.Length, system.PostPeralte, height, structuralPostId, catalog);
        }

        /// <summary>
        /// The top load level of the rack: the highest elevation of a load beam of any front, at its exit or its entrance (the lane slopes).
        /// A cabecera below it cannot carry that level. Zero for a rack without levels.
        /// </summary>
        public static double TopLoadLevel(DynamicRackSystem system)
            => system?.Fronts == null
                ? 0.0
                : system.Fronts.Where(front => front != null)
                    .SelectMany(front => front.LoadBeamLevels)
                    .Concat(system.LoadBeamLevels)
                    .Where(level => level != null)
                    .Select(level => Math.Max(level.ExitElevation, level.EntranceElevation))
                    .DefaultIfEmpty(0.0)
                    .Max();

        /// <summary>
        /// Whether a template of fixed height ends below the top load level of the rack (the severe rule of the Selectivo,
        /// <see cref="SelectiveCabeceraHeightReview.IsBelowTopLoad"/>). A template with the height of each post always reaches.
        /// </summary>
        public static bool TooLow(DrawingCabeceraTemplate template, DynamicRackSystem system)
            => DrawingCabeceraTemplates.IsUsable(template) && !template.EachPostHeight
               && SelectiveCabeceraHeightReview.IsBelowTopLoad(template.Cabecera.Height, TopLoadLevel(system));

        /// <summary>
        /// What every calculated cabecera of the resolved rack has from its template, to keep as a cabecera of its own when the rack leaves
        /// the template («Dejar como está»): by module, the cabecera the template gives it. Null, with the reason, when a module has another
        /// height on some line (the zones of a Push Back): one cabecera of its own cannot keep both. Empty without a template.
        /// </summary>
        public static IReadOnlyList<(string ModuleId, RackFrameConfiguration Cabecera)> OwnCopies(DynamicRackSystem system, RackCatalog catalog,
            out string reason)
        {
            reason = null;
            var copies = new List<(string, RackFrameConfiguration)>();
            if (Of(system) == null) return copies;
            var lines = system.Fronts.Count + 1;
            foreach (var module in system.Modules.Where(m => m.IsHeader && m.UseCalculatedHeaderConfiguration && m.AssociatedFrameConfiguration != null))
            {
                var own = module.AssociatedFrameConfiguration;
                for (var line = 0; line < lines; line++)
                {
                    var at = DynamicFrontGeometry.LineOverride(system, module, line) != null
                        ? null
                        : DynamicFrontGeometry.HeaderConfigurationAtPost(system, module, catalog, line);
                    if (at == null || Math.Abs(at.Height - own.Height) <= 1e-6) continue;
                    reason = "Sus cabeceras tienen alturas distintas en cada línea y una cabecera propia tendría una sola: actualízalo o elige otra plantilla.";
                    return null;
                }

                copies.Add((module.ModuleId, new RackFrameProjectStore().DeepCopy(own)));
            }

            return copies;
        }

        /// <summary>
        /// Every calculated cabecera of a resolved rack becomes the one its template gives it at the height of the rack. Nothing changes
        /// without a template, nor in a cabecera of its own.
        /// </summary>
        public static void Apply(DynamicRackSystem system, RackCatalog catalog, double height, string structuralPostId)
        {
            if (Of(system) == null) return;
            foreach (var module in system.Modules.Where(m => m.IsHeader && m.UseCalculatedHeaderConfiguration))
            {
                module.AssociatedFrameConfiguration = ForModule(system, module, catalog, height, structuralPostId);
            }
        }
    }
}
