using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// I-76: the one rule of the cabecera templates of the drawing in a Selectivo. A post uses, in this order: its own custom cabecera; the
    /// template its id names; the calculated cabecera. What a template gives a post is an ordinary cabecera (the resolver puts it where a
    /// custom would be), so the drawing and the BOM read it as they read any other.
    /// </summary>
    public static class SelectiveCabeceraTemplates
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

        /// <summary>The id stored at that post of that fondo, or null.</summary>
        public static string IdAt(IList<IList<string>> rows, int fondo, int post)
        {
            if (rows == null || fondo < 0 || fondo >= rows.Count || post < 0) return null;
            var row = rows[fondo];
            return row == null || post >= row.Count || string.IsNullOrWhiteSpace(row[post]) ? null : row[post];
        }

        /// <summary>The template the post really uses: null with a custom cabecera of its own, without an id, or when the rack lacks that template.</summary>
        public static DrawingCabeceraTemplate At(SelectivePalletDesign design, int fondo, int post)
            => design == null || SelectiveCabeceraAuthority.CustomAt(design, fondo, post) != null
                ? null
                : Find(design.CabeceraTemplates, IdAt(design.PostCabeceraTemplateIds, fondo, post));

        /// <summary>An independent copy of a template (null for none).</summary>
        public static DrawingCabeceraTemplate CopyOf(DrawingCabeceraTemplate template)
            => template == null
                ? null
                : new DrawingCabeceraTemplate
                {
                    Id = template.Id,
                    Name = template.Name,
                    EachPostHeight = template.EachPostHeight,
                    Cabecera = new RackFrameProjectStore().DeepCopy(template.Cabecera),
                };

        /// <summary>
        /// Whether two cabeceras are the same recipe: what is persisted of them but the name, the depth and the peralte (those two are of each
        /// fondo and post, not of the recipe).
        /// </summary>
        public static bool SameRecipe(RackFrameConfiguration first, RackFrameConfiguration second)
            => first != null && second != null && string.Equals(RecipeKey(first), RecipeKey(second), StringComparison.Ordinal);

        /// <summary>Whether two versions of a template give every post the same cabecera (its name is not of the version).</summary>
        public static bool SameVersion(DrawingCabeceraTemplate first, DrawingCabeceraTemplate second)
            => first != null && second != null && first.EachPostHeight == second.EachPostHeight && SameRecipe(first.Cabecera, second.Cabecera);

        private static string RecipeKey(RackFrameConfiguration cabecera)
        {
            var document = RackFrameProjectDocument.FromConfiguration(cabecera);
            document.Name = null;
            document.Depth = 0.0;
            document.PostPeralte = 0.0;
            return JsonSerializer.Serialize(document);
        }

        /// <summary>
        /// The cabecera a template gives a place: the recipe with the depth of the fondo and the peralte of the post (a template owns neither),
        /// fitted to the height of the post when the template says so (<see cref="CabeceraHeightFit"/>). In a structural cabecera the peralte
        /// IS the channel, so the post is the one the rack has there (<paramref name="structuralPost"/>; null in a formed one), with the
        /// celosía it takes (<see cref="StructuralPostRule"/>): otherwise the template would change the width of the fronts of the rack.
        /// </summary>
        public static RackFrameConfiguration ForPlace(DrawingCabeceraTemplate template, double depth, double peralte, double postHeight, string structuralPost,
            RackCatalog catalog)
        {
            var copy = template.EachPostHeight && postHeight > 0.0
                ? CabeceraHeightFit.At(template.Cabecera, postHeight, catalog)
                : new RackFrameProjectStore().DeepCopy(template.Cabecera);
            if (copy.Construction == FrameConstruction.StructuralBolted) StructuralPostRule.PutPost(copy, structuralPost, catalog);
            copy.PostPeralte = peralte;
            SelectiveCabeceraAuthority.ImposeFondoDepth(copy, depth);
            return copy;
        }

        /// <summary>The height of a post in a fondo of a resolved system, the one its calculated cabecera has.</summary>
        public static double PostHeight(SelectiveRackSystem system, int fondo, int post)
        {
            var bays = SelectiveDepthLayout.BaysOfFondo(system, fondo);
            if (bays == null || post < 0 || post > bays.Count) return 0.0;
            var height = SelectivePostGeometry.PostHeight(bays, post, SelectivePostGeometry.FallbackHeight(bays, system.Height));
            return height > 0.0 ? height : system.Height;
        }

        // ------------------------------------------------------------------ the «cabecera tipo» of I-75

        /// <summary>
        /// The id of the template a «cabecera tipo» of I-75 becomes. Those racks were linked by the NAME of the type, without case, so the
        /// name gives the id, always the same: every rack of the drawing with the same type ends with the same template.
        /// </summary>
        public static string LegacyTypeId(string name)
        {
            var key = "RackCad.CabeceraTipo:" + (name ?? string.Empty).Trim().ToUpperInvariant();
            return new Guid(SHA256.HashData(Encoding.UTF8.GetBytes(key)).Take(16).ToArray()).ToString("N");
        }

        /// <summary>
        /// Reads a design of I-75 with a «cabecera tipo» as what it drew: a template of fixed height in every post, of every fondo, that has no
        /// custom cabecera of its own.
        /// </summary>
        public static void TakeLegacyType(SelectivePalletDesign design, string name, RackFrameConfiguration recipe)
        {
            if (design == null || string.IsNullOrWhiteSpace(name) || recipe == null || !(recipe.Height > 0.0)) return;
            var template = new DrawingCabeceraTemplate { Id = LegacyTypeId(name), Name = name.Trim(), Cabecera = recipe };
            design.CabeceraTemplates.Add(template);
            design.PostCabeceraTemplateIds.Clear();
            for (var k = 0; k < Math.Max(1, design.DepthCount); k++)
            {
                var own = k > 0 && k - 1 < design.ExtraFondoBays.Count && design.ExtraFondoBays[k - 1]?.Count > 0 ? design.ExtraFondoBays[k - 1] : design.Bays;
                var row = new List<string>();
                for (var post = 0; post <= own.Count; post++)
                    row.Add(SelectiveCabeceraAuthority.CustomAt(design, k, post) == null ? template.Id : null);
                design.PostCabeceraTemplateIds.Add(row);
            }
        }
    }
}
