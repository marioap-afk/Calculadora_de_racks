using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.RackFrames
{
    /// <summary>
    /// I-76: the rules of a cabecera template of the drawing that are the same in every system: its identity, whether it can be used, its
    /// copies and versions, and the cabecera it gives a place. Where a system puts a template (a post of a Selectivo, every cabecera of a
    /// Dinámico or a Push Back) is the rule of that system.
    /// </summary>
    public static class DrawingCabeceraTemplates
    {
        /// <summary>Two ids name the same template (compared without case, like every id of RackCad).</summary>
        public static bool SameId(string first, string second)
            => !string.IsNullOrWhiteSpace(first) && !string.IsNullOrWhiteSpace(second)
               && string.Equals(first.Trim(), second.Trim(), StringComparison.OrdinalIgnoreCase);

        /// <summary>A template that can be used: it has an id and a recipe with a height.</summary>
        public static bool IsUsable(DrawingCabeceraTemplate template)
            => template?.Cabecera != null && !string.IsNullOrWhiteSpace(template.Id) && template.Cabecera.Height > 0.0;

        public static DrawingCabeceraTemplate Find(IEnumerable<DrawingCabeceraTemplate> templates, string id)
            => string.IsNullOrWhiteSpace(id) ? null : templates?.FirstOrDefault(t => IsUsable(t) && SameId(t.Id, id));

        /// <summary>
        /// An independent copy of a template (null for none). A template is plain numbers: the variables that govern it are in the register of the
        /// drawing, and a recipe that comes from where it was edited with them leaves them there (I-74 Lote 21, ADR-0066).
        /// </summary>
        public static DrawingCabeceraTemplate CopyOf(DrawingCabeceraTemplate template)
        {
            if (template == null) return null;
            var cabecera = new RackFrameProjectStore().DeepCopy(template.Cabecera);
            cabecera?.ValueLinks.Clear();
            return new DrawingCabeceraTemplate
            {
                Id = template.Id, Name = template.Name, EachPostHeight = template.EachPostHeight, OwnPostPeralte = template.OwnPostPeralte, Cabecera = cabecera,
            };
        }

        /// <summary>
        /// I-74 Lote 25 (ADR-0078): whether the template can have a peralte of its own: a formed cabecera. In a structural one the peralte is
        /// the channel, and the post is the one each rack has (<see cref="StructuralPostRule"/>).
        /// </summary>
        public static bool CanOwnPostPeralte(DrawingCabeceraTemplate template)
            => template?.Cabecera != null && HeaderConstructionRules.For(template.Cabecera.Construction).TemplateGivesPostPeralte;

        /// <summary>
        /// I-74 Lote 25 (ADR-0078): the peralte a recipe has when it is taken as its own: the one it says, or, when it says 0 («the width of its
        /// post», <see cref="RackFrameConfiguration.PostPeralte"/>), the width of its post in the catalog; the peralte of RackCad without it.
        /// </summary>
        public static double PeralteOfRecipe(RackFrameConfiguration cabecera, RackCatalog catalog)
        {
            if (cabecera == null) return 0.0;
            if (cabecera.PostPeralte > 0.0 && !double.IsInfinity(cabecera.PostPeralte)) return cabecera.PostPeralte;
            var post = cabecera.LeftPost?.PostCatalogId ?? cabecera.RightPost?.PostCatalogId;
            var width = catalog?.PostProfiles?.FirstOrDefault(p => p != null && SameId(p.Id, post))?.Width ?? 0.0;
            return width > 0.0 ? width : RackCad.Domain.Systems.Dynamic.DynamicRackDefaults.DefaultPostPeralte;
        }

        /// <summary>
        /// I-74 Lote 25 (ADR-0078): the peralte the template gives every post that uses it: the one of its recipe when it says so; null when
        /// each rack gives it (the default), in a structural cabecera, or in a template that cannot be used.
        /// </summary>
        public static double? GivenPostPeralte(DrawingCabeceraTemplate template)
            => IsUsable(template) && template.OwnPostPeralte && CanOwnPostPeralte(template) && template.Cabecera.PostPeralte > 0.0 && !double.IsInfinity(template.Cabecera.PostPeralte)
                ? template.Cabecera.PostPeralte
                : (double?)null;

        /// <summary>
        /// Whether two cabeceras are the same recipe: what is persisted of them but the name, the depth and the peralte (those two are of each
        /// fondo and post, not of the recipe).
        /// </summary>
        public static bool SameRecipe(RackFrameConfiguration first, RackFrameConfiguration second)
            => first != null && second != null && string.Equals(RecipeKey(first), RecipeKey(second), StringComparison.Ordinal);

        /// <summary>
        /// Whether two versions of a template give every post the same cabecera (its name is not of the version). I-74 Lote 25: with a peralte
        /// of its own, that peralte too.
        /// </summary>
        public static bool SameVersion(DrawingCabeceraTemplate first, DrawingCabeceraTemplate second)
            => first != null && second != null && first.EachPostHeight == second.EachPostHeight && first.OwnPostPeralte == second.OwnPostPeralte
               && SameRecipe(first.Cabecera, second.Cabecera)
               && (!first.OwnPostPeralte || Math.Abs(first.Cabecera.PostPeralte - second.Cabecera.PostPeralte) < 1e-9);

        private static string RecipeKey(RackFrameConfiguration cabecera)
        {
            var document = RackFrameProjectDocument.FromConfiguration(cabecera);
            document.Name = null;
            document.Depth = 0.0;
            document.PostPeralte = 0.0;
            return JsonSerializer.Serialize(document);
        }

        /// <summary>
        /// The cabecera a template gives a place: the recipe with the depth of the fondo and the peralte of the post (a template owns neither;
        /// I-74 Lote 25: a peralte of its own goes instead of <paramref name="peralte"/>, <see cref="GivenPostPeralte"/>),
        /// fitted to the height of the post when the template says so (<see cref="CabeceraHeightFit"/>). In a structural cabecera the peralte
        /// IS the channel, so the post is the one the rack has there (<paramref name="structuralPost"/>; a formed one ignores it), with
        /// the celosía it takes (<see cref="StructuralPostRule"/>): otherwise the template would change the width of the fronts of the rack.
        /// </summary>
        public static RackFrameConfiguration ForPlace(DrawingCabeceraTemplate template, double depth, double peralte, double postHeight, string structuralPost,
            RackCatalog catalog)
        {
            var copy = template.EachPostHeight && postHeight > 0.0
                ? CabeceraHeightFit.At(template.Cabecera, postHeight, catalog)
                : new RackFrameProjectStore().DeepCopy(template.Cabecera);
            StructuralPostRule.PutPost(copy, structuralPost, catalog);
            copy.PostPeralte = GivenPostPeralte(template) ?? peralte;
            SelectiveCabeceraAuthority.ImposeFondoDepth(copy, depth);
            return copy;
        }
    }
}
