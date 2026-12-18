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
    /// redone for the new height; the panels below them keep their elevations, as many as fit. When the user made the panels as short as a
    /// closing, a closing is still not a whole panel: the ones that are added take their clear and their celosía from the last one that has it.</item>
    /// <item>A panel or a travesaño that stays keeps its values; one that is added above takes those of the last one that is not a closing.
    /// The top is matched from the top down: the top travesaño takes the values of the top one of the recipe, and each closing those of the
    /// closing that is as far from the top; a closing the recipe does not have takes those of the last one that is not a closing.</item>
    /// <item>A recipe so short that it only has closings says nothing about a whole panel: with the height of a variable, the ones that are added
    /// take those of the standard of the new height (I-74 Lote 20: one that went down and up again left the cabecera with no diagonals). Of a
    /// template, they are like its first panel, with the celosía of the standard it was made from.</item>
    /// <item>A reinforcement as tall as the post stays as tall as the post; a shorter one keeps its height, up to the new post.</item>
    /// </list>
    /// Pure: the recipe is never touched, and what it answers is another instance.
    /// </summary>
    public static class CabeceraHeightFit
    {
        private const double Tolerance = 0.01;

        /// <summary>
        /// A copy of <paramref name="recipe"/> that is <paramref name="height"/> tall. Throws <see cref="RackOutputBlockedException"/> with
        /// its reason when a structural recipe does not fit in that height, as the calculated one does.
        /// </summary>
        public static RackFrameConfiguration At(RackFrameConfiguration recipe, double height, RackCatalog catalog)
        {
            if (recipe == null) throw new ArgumentNullException(nameof(recipe));
            if (!(height > 0.0) || Math.Abs(height - recipe.Height) < Tolerance || recipe.Horizontals.Count == 0) return new RackFrameProjectStore().DeepCopy(recipe);
            return Fit(recipe, height, catalog, null, ofVariable: false);
        }

        /// <summary>
        /// A loose cabecera whose height a variable gives (I-74 Lote 20). It goes up and down by itself, so it asks for more than a template: the
        /// panels a recipe with no whole one adds are those of <paramref name="standard"/>, the standard cabecera of that height; and the closings
        /// say nothing about the clear, because the next height would take theirs. At its own height it only makes its closings again.
        /// </summary>
        internal static RackFrameConfiguration OfVariable(RackFrameConfiguration cabecera, double height, RackCatalog catalog, RackFrameConfiguration standard)
            => height > 0.0 && cabecera.Horizontals.Count > 0 ? Fit(cabecera, height, catalog, standard, ofVariable: true) : new RackFrameProjectStore().DeepCopy(cabecera);

        /// <summary>
        /// The first closing of a loose cabecera that the rule does not give (its index, from the floor), or -1 (I-74 Lote 20): someone moved it. What
        /// was changed below does not make them of someone: a clear takes with it all that is above, and a travesaño that moves alone leaves them where
        /// they were, so they are the ones the rule gave to the last whole panel before that. And when every whole panel has another clear, the
        /// closings are still the ones of the general one, which is the clear they were made with.
        /// </summary>
        internal static int ClosingByHand(RackFrameConfiguration cabecera, RackCatalog catalog)
        {
            var source = cabecera.Horizontals.OrderBy(h => h.Elevation).ToList();
            if (source.Count == 0) return -1;
            var clear = ClearOf(cabecera, source, ofVariable: true);
            var closings = ClosingPanelsOfVariable(cabecera, source, clear);
            if (closings == 0) return -1;
            var other = ClosingByHand(cabecera, catalog, source, closings, clear);
            return other < 0 || ClosingByHand(cabecera, catalog, source, closings, GeneralOf(cabecera)) < 0 ? -1 : other;
        }

        private static int ClosingByHand(RackFrameConfiguration cabecera, RackCatalog catalog, IReadOnlyList<FrameHorizontal> source, int closings, double clear)
        {
            var regular = source.Count - closings;
            var structural = cabecera.Construction == FrameConstruction.StructuralBolted;
            var plate = structural ? LatticePlateHeight(cabecera, catalog) : 0.0;

            // The closings the rule gives over a last whole panel that ended «before» higher, taken down «with it» (or not).
            int FirstOther(double before, double with)
            {
                IReadOnlyList<double> rule;
                try
                {
                    rule = Above(cabecera, cabecera.Height, source[regular - 1].Elevation + before, clear, structural, plate, out _);
                }
                catch (RackOutputBlockedException)
                {
                    return regular; // out of the post: it did not end there
                }

                for (var i = regular; i < source.Count; i++)
                {
                    if (i - regular + 1 >= rule.Count || Math.Abs(rule[i - regular + 1] - with - source[i].Elevation) >= Tolerance) return i;
                }

                return rule.Count > closings + 1 ? source.Count - 1 : -1;
            }

            var changed = new HashSet<double> { 0.0 };
            for (var i = 1; i < regular; i++)
            {
                var moved = Math.Round(clear - (source[i].Elevation - source[i - 1].Elevation), 2);
                if (Math.Abs(moved) >= Tolerance) changed.UnionWith(changed.Select(sum => Math.Round(sum + moved, 2)).ToList());
            }

            return changed.Any(sum => FirstOther(sum, 0.0) < 0 || FirstOther(sum, sum) < 0) ? -1 : FirstOther(0.0, 0.0);
        }

        private static RackFrameConfiguration Fit(RackFrameConfiguration recipe, double height, RackCatalog catalog, RackFrameConfiguration standard, bool ofVariable)
        {
            var store = new RackFrameProjectStore();
            var copy = store.DeepCopy(recipe);
            var source = copy.Horizontals.OrderBy(h => h.Elevation).ToList();
            var panels = PanelsOf(copy, source);
            var structural = copy.Construction == FrameConstruction.StructuralBolted;
            var plate = structural ? LatticePlateHeight(copy, catalog) : 0.0;
            var limit = structural ? height - plate : height - RackFrameConfigurationFactory.PostTopRemate;

            var clear = ClearOf(copy, source, ofVariable);
            var closings = ofVariable ? ClosingPanelsOfVariable(copy, source, clear) : ClosingPanels(source, clear);
            if (!ofVariable && GrowsFromAClosing(copy, source, panels, closings, limit, out var whole, out var all)) (clear, closings) = (whole, all);
            var regular = source.Count - closings; // the travesaños below the closings; at least one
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

            // A template shorter than a whole panel: the one the added panels are like has no celosía because the rule gives none to what fills the top.
            var fromFiller = !ofVariable && regularNow > regular && source[top].Elevation - source[0].Elevation < GeneralOf(copy) - Tolerance
                && panels.ElementAtOrDefault(Math.Max(0, regular - 2))?.Arrangement == BracingPattern.NoBracing;
            var celosia = fromFiller ? CelosiaOfStandard(copy, catalog) : BracingPattern.NoBracing;

            var braced = new List<BracingPanel>();
            for (var i = 0; i < elevations.Count - 1; i++)
            {
                var closing = i >= regularNow - 1;
                var from = !closing
                    ? modelPanels?.ElementAtOrDefault(i) ?? (panels.Count == 0 ? null : panels[Math.Max(0, Math.Min(i, regular - 2))])
                    : closings == 0 ? panels.LastOrDefault() ?? modelPanels?.LastOrDefault() : panels[panels.Count - 1 - Math.Min(elevations.Count - 2 - i, closings - 1)];
                var panel = Panel(from, i, horizontals[i], horizontals[i + 1]);
                if (closing && closings == 0) panel.Arrangement = BracingPattern.NoBracing; // the rule of the closings of every cabecera
                if (!closing && fromFiller && i >= regular - 1) panel.Arrangement = celosia;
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
        // nothing about its clear: the general one. With the height of a variable, the closings are not counted: two equal ones are no clear.
        private static double ClearOf(RackFrameConfiguration recipe, IReadOnlyList<FrameHorizontal> source, bool ofVariable)
            => ClearOf(recipe, source, ofVariable ? ClosingPanels(source, GeneralOf(recipe)) : 0);

        private static double ClearOf(RackFrameConfiguration recipe, IReadOnlyList<FrameHorizontal> source, int closings)
        {
            var general = GeneralOf(recipe);
            if (source[source.Count - 1].Elevation - source[0].Elevation < general - Tolerance) return general;
            var clears = Enumerable.Range(1, source.Count - 1).Select(i => source[i].Elevation - source[i - 1].Elevation).ToList();
            if (clears.Any(c => Math.Abs(c - general) < Tolerance)) return general;
            clears.RemoveRange(clears.Count - closings, closings);
            if (clears.Count == 0) return general;
            var repeated = clears.GroupBy(c => Math.Round(c, 2)).OrderByDescending(g => g.Count()).First();
            return repeated.Count() >= 2 && repeated.Key > 0.0 ? repeated.Key : general;
        }

        private static double GeneralOf(RackFrameConfiguration recipe) => recipe.PanelClear > 0.0 ? recipe.PanelClear : 44.0;

        // With the height of a variable: two closings that together are as tall as the panels the user made shorter are still two closings, so a whole
        // panel is the taller of the two clears, or one with celosía that has the clear of the others. Else, the panels that are added would have none.
        private static int ClosingPanelsOfVariable(RackFrameConfiguration recipe, IReadOnlyList<FrameHorizontal> source, double clear)
        {
            var panels = PanelsOf(recipe, source);
            var whole = Math.Max(clear, GeneralOf(recipe));
            var (count, sum) = (0, 0.0);
            for (var i = source.Count - 1; i >= 1 && count < 2; i--)
            {
                var size = source[i].Elevation - source[i - 1].Elevation;
                sum += size;
                if (sum >= whole - Tolerance || (size >= clear - Tolerance && panels[i - 1]?.Arrangement != BracingPattern.NoBracing)) break;
                count++;
            }

            return count;
        }

        // For a template: ClosingPanels takes a closing for a whole panel when the user made the panels as short as it, and the panels that are added
        // would have no celosía, as it. Then «all» are the closings: also the next panel with none that is as short as the rule makes them. Only where a
        // whole panel is added over one with celosía: where none fits, or the user took the celosía of the last one away, the top is the one the
        // template has always given.
        private static bool GrowsFromAClosing(RackFrameConfiguration recipe, IReadOnlyList<FrameHorizontal> source, IReadOnlyList<BracingPanel> panels, int closings,
            double limit, out double clear, out int all)
        {
            bool IsBare(int panel) => panels[panel]?.Arrangement == BracingPattern.NoBracing;
            double Size(int panel) => source[panel + 1].Elevation - source[panel].Elevation;

            // The rule makes one closing, up to SingleClosingMaxGap, or two: half of what they fill down to a troquel, and the rest over it.
            var troquel = recipe.PasoTroquel > 0.0 ? recipe.PasoTroquel : 2.0;
            var tallest = Math.Max(RackFrameConfigurationFactory.SingleClosingMaxGap, GeneralOf(recipe) / 2.0 + troquel);

            // A panel with the clear of the one with celosía under it is a whole one the user took it away from, unless the rule makes that closing:
            // alone, up to SingleClosingMaxGap; with another over it that is as tall or less than two troqueles taller.
            bool IsWhole(int panel)
            {
                if (panel == 0 || IsBare(panel - 1) || Math.Abs(Size(panel) - Size(panel - 1)) >= Tolerance) return false;
                if (panel == panels.Count - 1) return Size(panel) > RackFrameConfigurationFactory.SingleClosingMaxGap + Tolerance;
                var more = Size(panel + 1) - Size(panel);
                return more < -Tolerance || more >= 2.0 * troquel - Tolerance;
            }

            all = closings;
            while (all < Math.Min(2, panels.Count) && panels.Count - 1 - all is var next && IsBare(next) && Size(next) <= tallest + Tolerance && !IsWhole(next)) all++;
            clear = ClearOf(recipe, source, all);
            var last = panels.Count - 1 - all; // the last whole panel
            return all > closings && last >= 0 && !IsBare(last) && limit - source[last + 1].Elevation >= clear - Tolerance;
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

        // The celosía of the whole panels of the standard a recipe says it was made from. Only of those RackCad ships: a template gives the same on
        // every computer, and the own standards of the user are of one. With none of them, a diagonal, as almost every standard.
        private static BracingPattern CelosiaOfStandard(RackFrameConfiguration recipe, RackCatalog catalog)
        {
            bool IsOf(string id) => !string.IsNullOrWhiteSpace(id) && new[] { id, "TEMPLATE-" + id }.Contains(recipe.StandardBaselineId?.Trim(), StringComparer.OrdinalIgnoreCase);
            var celosia = recipe.Construction == FrameConstruction.StructuralBolted
                ? catalog?.StructuralHeaderTemplates?.FirstOrDefault(t => IsOf(t?.Id))?.DefaultArrangement
                : HeaderTemplateLibrary.Shipped().FirstOrDefault(t => IsOf(t.Id))?.DefaultArrangement;
            return celosia ?? BracingPattern.SingleDiagonal;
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
