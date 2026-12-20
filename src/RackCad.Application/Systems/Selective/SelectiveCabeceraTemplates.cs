using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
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
                : DrawingCabeceraTemplates.Find(design.CabeceraTemplates, IdAt(design.PostCabeceraTemplateIds, fondo, post));

        /// <summary>
        /// I-74 Lote 25 (ADR-0078): the template that gives its peralte to the posts of that line, the one of the first fondo, from the front,
        /// whose post there uses a template with a peralte of its own (<see cref="DrawingCabeceraTemplates.GivenPostPeralte"/>); null = the
        /// peralte of the post, or of the rack. A post line has one peralte in every fondo, and a structural rack none to give: it is the channel.
        /// </summary>
        public static DrawingCabeceraTemplate PeralteOf(SelectivePalletDesign design, int post)
        {
            if (design == null || !HeaderConstructionRules.For(design.HeaderConstruction).TemplateGivesPostPeralte) return null;
            for (var k = 0; k < Math.Max(1, design.DepthCount); k++)
            {
                var template = At(design, k, post);
                if (DrawingCabeceraTemplates.GivenPostPeralte(template).HasValue) return template;
            }

            return null;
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
