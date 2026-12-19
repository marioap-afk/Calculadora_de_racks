using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Application.RackFrames;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>One line of «Qué lleva la plantilla».</summary>
    public sealed record DrawingTemplateFact(string Label, string Value);

    /// <summary>
    /// I-76: what a cabecera template carries, in words, and what changed between two versions of it. The depth and the peralte are not here:
    /// each rack puts its own. I-74 Lote 25 (ADR-0078): a peralte the template gives is, and going to the one of each rack or from it is a change.
    /// </summary>
    public static class DrawingTemplateFacts
    {
        private const string NoReinforcement = "Sin refuerzo";

        public static IReadOnlyList<DrawingTemplateFact> Of(DrawingCabeceraTemplate template, RackCatalog catalog)
        {
            var cabecera = template?.Cabecera;
            if (cabecera == null) return Array.Empty<DrawingTemplateFact>();
            var structural = cabecera.Construction == FrameConstruction.StructuralBolted;
            var facts = new List<DrawingTemplateFact>
            {
                new DrawingTemplateFact("Tipo", CabeceraDraftEditor.ConstructionLabel(cabecera.Construction)),
                new DrawingTemplateFact("Alto", DrawingTemplatesText.Height(template)),
            };
            if (DrawingCabeceraTemplates.GivenPostPeralte(template).HasValue) facts.Add(new DrawingTemplateFact(PeralteLabel, DrawingTemplatesText.Peralte(template)));
            facts.AddRange(new[]
            {
                // In a structural cabecera the post is the one of each rack (DrawingCabeceraTemplates.ForPlace).
                new DrawingTemplateFact("Postes", structural ? "Los de cada rack" : BySide(Name(catalog, cabecera.LeftPost?.PostCatalogId), Name(catalog, cabecera.RightPost?.PostCatalogId))),
            });
            if (!structural) facts.Add(new DrawingTemplateFact("Refuerzo", BySide(Reinforcement(template, cabecera.LeftPost), Reinforcement(template, cabecera.RightPost))));
            facts.Add(new DrawingTemplateFact("Paneles", Panels(cabecera)));
            facts.Add(new DrawingTemplateFact("Claros", string.Join(" · ", Runs(Clears(cabecera)).Select(r => r.Count > 1 ? Number(r.Count) + " de " + r.Text : r.Text)) + " in"));
            var doubles = cabecera.Horizontals.Count(h => h.Quantity > 1);
            facts.Add(new DrawingTemplateFact("Horizontales", Number(cabecera.Horizontals.Count)
                + (doubles == 0 ? string.Empty : " (" + Number(doubles) + (doubles == 1 ? " doble)" : " dobles)"))));
            facts.Add(new DrawingTemplateFact("Placas base", BySide(Name(catalog, cabecera.LeftBasePlate?.PlateCatalogId), Name(catalog, cabecera.RightBasePlate?.PlateCatalogId))));
            return facts;
        }

        /// <summary>The one line of the list: «240 in · 5 paneles · refuerzo hasta 120 in».</summary>
        public static string Summary(DrawingCabeceraTemplate template)
        {
            var cabecera = template?.Cabecera;
            if (cabecera == null) return string.Empty;
            var parts = new List<string> { DrawingTemplatesText.Height(template) };
            if (!template.EachPostHeight) parts.Add(Number(cabecera.BracingPanels.Count) + (cabecera.BracingPanels.Count == 1 ? " panel" : " paneles")); // each height has its own
            if (DrawingCabeceraTemplates.GivenPostPeralte(template) is double peralte) parts.Add("peralte de " + CabeceraDraftEditor.Inches(peralte)); // I-74 Lote 25
            if (cabecera.Construction == FrameConstruction.StructuralBolted) parts.Add("estructural");
            if (cabecera.LeftPost?.HasReinforcement == true || cabecera.RightPost?.HasReinforcement == true) parts.Add("con refuerzo");
            return string.Join(" · ", parts);
        }

        private const string PeralteLabel = "Peralte";

        /// <summary>What <paramref name="to"/> changes of <paramref name="from"/>, one line per fact; empty when they are the same template.</summary>
        public static IReadOnlyList<string> Changes(DrawingCabeceraTemplate from, DrawingCabeceraTemplate to, RackCatalog catalog)
        {
            if (from == null || to == null) return Array.Empty<string>();
            var changes = new List<string>();
            if (!string.Equals(from.Name?.Trim(), to.Name?.Trim(), StringComparison.Ordinal)) changes.Add("Nombre: " + from.Name + " → " + to.Name);
            if (DrawingCabeceraTemplates.SameVersion(from, to)) return changes;
            var before = Of(from, catalog);
            var after = Of(to, catalog).ToList();
            // I-74 Lote 25: the peralte of each rack has no fact (the rack puts it), and going to it or from it is a change all the same.
            var peralte = (Was: DrawingTemplatesText.Peralte(from), Is: DrawingTemplatesText.Peralte(to));
            if (after.All(f => f.Label != PeralteLabel) && !string.Equals(peralte.Was, peralte.Is, StringComparison.Ordinal))
                after.Insert(Math.Min(2, after.Count), new DrawingTemplateFact(PeralteLabel, peralte.Is));
            var recipe = after.Select(f => (f.Label, Was: f.Label == PeralteLabel ? peralte.Was : before.FirstOrDefault(b => b.Label == f.Label)?.Value ?? "—", Is: f.Value))
                .Where(f => !string.Equals(f.Was, f.Is, StringComparison.Ordinal)).Select(f => f.Label + ": " + f.Was + " → " + f.Is).ToList();
            changes.AddRange(recipe.Count > 0 ? recipe : new List<string> { "Detalles de la celosía, los perfiles o las conexiones" });
            return changes;
        }

        // With the height of each post, a reinforcement as tall as the recipe is as tall as every post (CabeceraHeightFit).
        private static string Reinforcement(DrawingCabeceraTemplate template, PostAssembly post)
            => post == null || !post.HasReinforcement ? NoReinforcement
                : template.EachPostHeight && post.ReinforcementHeight >= template.Cabecera.Height - 0.01 ? "Todo el poste"
                : "Hasta " + CabeceraDraftEditor.Inches(post.ReinforcementHeight);

        private static string Panels(RackFrameConfiguration cabecera)
        {
            var runs = cabecera.BracingPanels.GroupBy(p => p.Arrangement).Select(g => Number(g.Count()) + " " + Lower(CabeceraDraftEditor.ArrangementLabel(g.Key)));
            return cabecera.BracingPanels.Count == 0 ? "—" : Number(cabecera.BracingPanels.Count) + ": " + string.Join(", ", runs);
        }

        // A panel is where its horizontals are (BracingPanelSpan): its own elevations are derived, and the recipe of a template read back from the
        // drawing has not derived them («4 de 0 in»). One whose horizontals are not there says its own.
        private static IReadOnlyList<string> Clears(RackFrameConfiguration cabecera)
        {
            var horizontals = BracingPanelSpan.HorizontalsById(cabecera);
            return cabecera.BracingPanels.Select(panel => CabeceraDraftEditor.Num(Math.Round(
                BracingPanelSpan.TryGet(panel, horizontals, out var bottom, out var top) ? top.Elevation - bottom.Elevation : panel.ClearHeight, 3))).ToList();
        }

        private static string BySide(string left, string right) => string.Equals(left, right, StringComparison.Ordinal) ? left : "Izquierdo: " + left + " · Derecho: " + right;

        private static string Name(RackCatalog catalog, string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return "—";
            var text = catalog?.DescribeId(id);
            return string.IsNullOrWhiteSpace(text) ? id : string.Join(" ", text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)); // one line: the catalogue breaks some names
        }

        private static IEnumerable<(string Text, int Count)> Runs(IReadOnlyList<string> texts)
        {
            for (var i = 0; i < texts.Count;)
            {
                var last = i;
                while (last + 1 < texts.Count && texts[last + 1] == texts[i]) last++;
                yield return (texts[i], last - i + 1);
                i = last + 1;
            }
        }

        private static string Lower(string text) => text.Length == 0 ? text : char.ToLower(text[0], CultureInfo.CurrentCulture) + text.Substring(1);

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
