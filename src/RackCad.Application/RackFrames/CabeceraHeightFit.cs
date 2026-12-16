using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.RackFrames
{
    /// <summary>
    /// I-76: the SAME cabecera at another height, for a template whose height is the one of each post. It is not a regeneration from the
    /// catalog template (that loses what the user changed): the celosía of the recipe is kept from the floor up, and only its top is redone
    /// with the rule every cabecera is generated with (<see cref="RackFrameConfigurationFactory.ComputeFormedElevations"/>,
    /// <see cref="RackFrameConfigurationFactory.TryComputeStructuralElevations"/>). So a standard recipe fitted to a height IS the standard
    /// cabecera of that height.
    /// <list type="bullet">
    /// <item>Closing panels: the one or two last panels that together are shorter than a whole panel. They only fill the top, so they are
    /// redone for the new height; the panels below them keep their elevations, as many as fit.</item>
    /// <item>A panel or a travesaño that stays keeps its values; one that is added above takes those of the last one that is not a closing.
    /// The top is matched from the top down: the top travesaño takes the values of the top one of the recipe, and each closing those of the
    /// closing that is as far from the top; a closing the recipe does not have takes those of the last one that is not a closing.</item>
    /// <item>A recipe so short that it only has closings says nothing about a whole panel: the ones that are added take those of the standard of
    /// the new height, when whoever asks gives it (I-74 Lote 20: a height that went down and up again left the cabecera with no diagonals).</item>
    /// <item>A reinforcement as tall as the post stays as tall as the post; a shorter one keeps its height, up to the new post.</item>
    /// </list>
    /// Pure: the recipe is never touched, and what it answers is another instance.
    /// </summary>
    public static class CabeceraHeightFit
    {
        private const double Tolerance = 0.01;

        /// <summary>
        /// A copy of <paramref name="recipe"/> that is <paramref name="height"/> tall. Throws <see cref="RackOutputBlockedException"/> with
        /// its reason when a structural recipe does not fit in that height, as the calculated one does. <paramref name="standard"/> is the
        /// standard cabecera of that height, for a recipe with no whole panel.
        /// </summary>
        public static RackFrameConfiguration At(RackFrameConfiguration recipe, double height, RackCatalog catalog, RackFrameConfiguration standard = null)
        {
            if (recipe == null) throw new ArgumentNullException(nameof(recipe));
            var store = new RackFrameProjectStore();
            var copy = store.DeepCopy(recipe);
            if (!(height > 0.0) || Math.Abs(height - recipe.Height) < Tolerance || copy.Horizontals.Count == 0) return copy;

            var source = copy.Horizontals.OrderBy(h => h.Elevation).ToList();
            var panels = PanelsOf(copy, source);
            var clear = ClearOf(copy, source);
            var closings = ClosingPanels(source, clear);
            var regular = source.Count - closings; // the travesaños below the closings; at least one

            var structural = copy.Construction == FrameConstruction.StructuralBolted;
            var plate = structural ? LatticePlateHeight(copy, catalog) : 0.0;
            var limit = structural ? height - plate : height - RackFrameConfigurationFactory.PostTopRemate;
            var kept = Math.Max(1, source.Take(regular).Count(h => h.Elevation <= limit + Tolerance));

            var elevations = source.Take(kept - 1).Select(h => h.Elevation).ToList();
            elevations.AddRange(Above(copy, height, source[kept - 1].Elevation, clear, structural, plate, out var arrayCount));
            var regularNow = kept - 1 + arrayCount;

            var top = source.Count - 1;
            var lastRegular = Math.Max(0, Math.Min(regular, top) - 1);
            var model = regular > 1 || standard == null ? null : standard.Horizontals.OrderBy(h => h.Elevation).ToList();
            var modelPanels = model == null ? null : PanelsOf(standard, model);
            var horizontals = new List<FrameHorizontal>();
            for (var i = 0; i < elevations.Count; i++)
            {
                var down = elevations.Count - 1 - i; // how far from the top
                var from = down == 0 || (i >= regularNow && down < closings) ? source[top - down]
                    : i > 0 && i < regularNow && model?.ElementAtOrDefault(i) is { } added ? added : source[Math.Min(i, lastRegular)];
                horizontals.Add(Horizontal(from, i, elevations[i]));
            }

            var braced = new List<BracingPanel>();
            for (var i = 0; i < elevations.Count - 1; i++)
            {
                var closing = i >= regularNow - 1;
                var from = !closing
                    ? modelPanels?.ElementAtOrDefault(i) ?? (panels.Count == 0 ? null : panels[Math.Max(0, Math.Min(i, regular - 2))])
                    : closings == 0 ? panels.LastOrDefault() : panels[panels.Count - 1 - Math.Min(elevations.Count - 2 - i, closings - 1)];
                var panel = Panel(from, i, horizontals[i], horizontals[i + 1]);
                if (closing && closings == 0) panel.Arrangement = BracingPattern.NoBracing; // the rule of the closings of every cabecera
                braced.Add(panel);
            }

            copy.Horizontals.Clear();
            foreach (var horizontal in horizontals) copy.Horizontals.Add(horizontal);
            copy.BracingPanels.Clear();
            foreach (var panel in braced) copy.BracingPanels.Add(panel);
            foreach (var post in new[] { copy.LeftPost, copy.RightPost })
            {
                if (post == null || !(post.ReinforcementHeight > 0.0)) continue;
                post.ReinforcementHeight = post.ReinforcementHeight >= recipe.Height - Tolerance ? height : Math.Min(post.ReinforcementHeight, height);
            }

            copy.Height = height;
            return store.DeepCopy(copy); // the derived model (members, elevations of the panels) is rebuilt for the new celosía
        }

        // The elevations from the last travesaño that stays up to the top, with the rule of the construction.
        private static IReadOnlyList<double> Above(RackFrameConfiguration recipe, double height, double from, double clear, bool structural, double plate, out int arrayCount)
        {
            if (!structural)
                return RackFrameConfigurationFactory.ComputeFormedElevations(height, from, recipe.PasoTroquel, clear, RackFrameConfigurationFactory.PostTopRemate, out arrayCount);

            if (!RackFrameConfigurationFactory.TryComputeStructuralElevations(height, plate, from, clear, out var elevations, out arrayCount, out var reason))
                throw new RackOutputBlockedException(reason);
            return elevations;
        }

        // The clear the panels that are added take: the general one of the recipe when one of its panels has it; else, the one that repeats
        // the most (the user gave every panel another clear, and the general one stayed as it was). A recipe shorter than one panel says
        // nothing about its clear: the general one.
        private static double ClearOf(RackFrameConfiguration recipe, IReadOnlyList<FrameHorizontal> source)
        {
            var general = recipe.PanelClear > 0.0 ? recipe.PanelClear : 44.0;
            if (source[source.Count - 1].Elevation - source[0].Elevation < general - Tolerance) return general;
            var clears = Enumerable.Range(1, source.Count - 1).Select(i => source[i].Elevation - source[i - 1].Elevation).ToList();
            if (clears.Any(c => Math.Abs(c - general) < Tolerance)) return general;
            var repeated = clears.GroupBy(c => Math.Round(c, 2)).OrderByDescending(g => g.Count()).First();
            return repeated.Count() >= 2 && repeated.Key > 0.0 ? repeated.Key : general;
        }

        // How many of the last panels only fill the top: one or two that together are shorter than a whole panel.
        private static int ClosingPanels(IReadOnlyList<FrameHorizontal> source, double clear)
        {
            var count = 0;
            var sum = 0.0;
            for (var i = source.Count - 1; i >= 1 && count < 2; i--)
            {
                sum += source[i].Elevation - source[i - 1].Elevation;
                if (sum >= clear - Tolerance) break;
                count++;
            }

            return count;
        }

        // The panel over each travesaño but the last, in order; a recipe with a panel missing there gives null.
        private static List<BracingPanel> PanelsOf(RackFrameConfiguration recipe, IReadOnlyList<FrameHorizontal> ordered)
        {
            var list = new List<BracingPanel>();
            for (var i = 0; i < ordered.Count - 1; i++)
            {
                list.Add(recipe.BracingPanels.FirstOrDefault(p => p != null && string.Equals(p.LowerHorizontalId, ordered[i].Id, StringComparison.OrdinalIgnoreCase))
                         ?? recipe.BracingPanels.ElementAtOrDefault(i));
            }

            return list;
        }

        private static double LatticePlateHeight(RackFrameConfiguration recipe, RackCatalog catalog)
        {
            var id = recipe.LeftPost?.LatticePlateCatalogId ?? recipe.RightPost?.LatticePlateCatalogId;
            var plate = catalog?.LatticePlates.FindLatticePlate(id);
            if (plate == null) throw new RackOutputBlockedException("La placa de celosía «" + id + "» de la cabecera no está en el catálogo estructural.");
            return plate.Height;
        }

        private static FrameHorizontal Horizontal(FrameHorizontal from, int index, double elevation) => new FrameHorizontal
        {
            Id = "H" + (index + 1).ToString(CultureInfo.InvariantCulture),
            Number = index + 1,
            Elevation = elevation,
            ProfileId = from.ProfileId,
            Quantity = from.Quantity,
            MountingFace = from.MountingFace,
            UpperMountingFace = from.UpperMountingFace,
            State = from.State,
            Notes = from.Notes,
            IsStandard = from.IsStandard,
        };

        private static BracingPanel Panel(BracingPanel from, int index, FrameHorizontal lower, FrameHorizontal upper)
        {
            var panel = new BracingPanel
            {
                PanelId = "P" + (index + 1).ToString(CultureInfo.InvariantCulture),
                Number = index + 1,
                LowerHorizontalId = lower.Id,
                UpperHorizontalId = upper.Id,
                StartElevation = lower.Elevation,
                EndElevation = upper.Elevation,
            };
            if (from == null) return panel;
            panel.Arrangement = from.Arrangement;
            panel.MountingFace = from.MountingFace;
            panel.DiagonalProfileId = from.DiagonalProfileId;
            panel.DiagonalDirection = from.DiagonalDirection;
            panel.StartConnectionPointId = from.StartConnectionPointId;
            panel.EndConnectionPointId = from.EndConnectionPointId;
            panel.IsStandard = from.IsStandard;
            panel.IsException = from.IsException;
            return panel;
        }
    }
}
