using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>The fronts of a Selectivo that have the same levels, or a front template, that a type of front can take its levels from.</summary>
    public sealed record MezzanineLevelSet(MezzanineLevelSource Source, IReadOnlyList<MezzanineSourceLevel> Levels)
    {
        /// <summary>All the fronts of the Selectivo with these levels (1-based); <see cref="Source"/> says the first. Empty in a template.</summary>
        public IReadOnlyList<int> Fronts { get; init; } = Array.Empty<int>();
    }

    /// <summary>
    /// I-78 (Lote 5, ADR-0077): the levels a type of front takes from the drawing. They are COPIED into the type with the link they came from, so
    /// the mezzanine always reads whole by itself; taking them again brings what the source says now.
    /// </summary>
    public static class MezzanineSources
    {
        /// <summary>The fronts of a resolved Selectivo that have levels: one set for the ones that have the same.</summary>
        public static IReadOnlyList<MezzanineLevelSet> OfSelective(string rackId, string name, SelectiveRackSystem system, RackCatalog catalog)
        {
            var sets = new List<(IReadOnlyList<MezzanineSourceLevel> Levels, List<int> Fronts)>();
            for (var front = 0; front < (system?.Bays.Count ?? 0); front++)
            {
                var levels = LevelsOf(system, front, catalog);
                if (levels.Count == 0) continue;
                var same = sets.FindIndex(set => set.Levels.SequenceEqual(levels));
                if (same < 0) sets.Add((levels, new List<int> { front }));
                else sets[same].Fronts.Add(front);
            }

            return sets.Select(set => new MezzanineLevelSet(new MezzanineLevelSource(MezzanineSourceKind.Selective, rackId, set.Fronts[0] + 1,
                "Selectivo «" + name + "», frente" + (set.Fronts.Count == 1 ? " " : "s ") + MezzanineRules.CellsText(set.Fronts)), set.Levels)
            {
                Fronts = set.Fronts.Select(front => front + 1).ToArray(),
            }).ToList();
        }

        /// <summary>A front template of the drawing; null when it has no levels. Its heights are the ones of a Selectivo of one front that uses it.</summary>
        public static MezzanineLevelSet OfTemplate(DrawingSystemTemplate template, RackCatalog catalog)
        {
            if (!SelectiveSystemTemplates.IsUsable(template) || template.Kind != DrawingSystemTemplateKind.Frente) return null;
            var bay = new SelectiveBayDesign();
            SelectiveSystemTemplates.Give(template, bay);
            var design = new SelectivePalletDesign { PostId = catalog?.Defaults?.Post };
            design.Bays.Add(bay);
            var system = new SelectiveGeometryResolver().Resolve(design, catalog);
            var levels = LevelsOf(system, 0, catalog).Select((level, index) => level with
            {
                Surface = SelectiveSystemTemplates.SafetyAt(template, index + (template.FloorBeam ? 0 : 1)).Parrilla == true ? MezzanineSurface.Grating : MezzanineSurface.None,
            }).ToArray();
            return levels.Length == 0 ? null
                : new MezzanineLevelSet(new MezzanineLevelSource(MezzanineSourceKind.Template, template.Id.Trim(), 0, "Plantilla de frente «" + template.Name + "»"), levels);
        }

        /// <summary>
        /// What a drawing offers: its front templates, the ones its Selectivos bring that the drawing does not have, by name, and then the fronts of its Selectivos, with the
        /// value in force of their linked properties. Of a template that two Selectivos bring different, the one of the first by id: a new name changes nothing. A Selectivo that cannot be read, or whose variables are missing, offers nothing: it is said where it is
        /// edited, not here.
        /// </summary>
        public static IReadOnlyList<MezzanineLevelSet> OfDrawing(IReadOnlyList<RackEmbedDocument> racks, ProjectVariablesDocument variables, DrawingTemplatesRegister templates, RackCatalog catalog)
        {
            var (sets, fronts) = (new List<MezzanineLevelSet>(), new List<MezzanineLevelSet>());
            var brought = new List<(string RackId, DrawingSystemTemplate Template)>();
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void AddTemplates(IEnumerable<DrawingSystemTemplate> ones)
            {
                foreach (var template in ones.Where(one => !string.IsNullOrWhiteSpace(one?.Id) && known.Add(one.Id.Trim())))
                    if (OfTemplate(template, catalog) is MezzanineLevelSet set) sets.Add(set);
            }

            AddTemplates(templates?.Systems ?? Array.Empty<DrawingSystemTemplate>());
            foreach (var rack in racks.Where(rack => string.Equals(rack?.Kind, RackEmbedDocument.KindSelective, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(rack.Id))
                         .GroupBy(rack => rack.Id.Trim(), StringComparer.OrdinalIgnoreCase).Select(views => views.First()).OrderBy(rack => rack.Name, StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    var authored = new SelectivePalletDesignStore().Deserialize(rack.Design);
                    var resolution = authored == null ? null : new SelectiveEffectiveDesignResolver().Resolve(authored, variables, SelectiveLinkedContext.Of(catalog));
                    if (resolution?.IsSuccess != true) continue;
                    fronts.AddRange(OfSelective(rack.Id.Trim(), rack.Name, new SelectiveGeometryResolver().Resolve(resolution.Design, catalog), catalog));
                    brought.AddRange((resolution.Design.SystemTemplates ?? Enumerable.Empty<DrawingSystemTemplate>()).Select(template => (rack.Id.Trim(), template)));
                }
                catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException || ex is NullReferenceException || ex is System.Text.Json.JsonException)
                {
                }
            }

            var own = sets.Count;
            // H264: the copy of a rack does not take the place of the template of the drawing that is not read. The front that has it is still offered as a front.
            AddTemplates(brought.Where(one => templates?.IsUnread(one.Template?.Id) != true).OrderBy(one => one.RackId, StringComparer.OrdinalIgnoreCase).Select(one => one.Template));
            sets.Sort(own, sets.Count - own, Comparer<MezzanineLevelSet>.Create((one, other) => string.Compare(one.Source.Name, other.Source.Name, StringComparison.OrdinalIgnoreCase)));
            sets.AddRange(fronts);
            return sets;
        }

        /// <summary>The front templates that the types of front of a mezzanine take their levels from, by the design of its envelope; none when it cannot be read.</summary>
        public static IReadOnlyList<string> TemplatesOf(string designJson)
        {
            try
            {
                return MezzanineDesign.Read(designJson).Mezzanine.Types.Select(type => type.Source).Where(source => source?.Kind == MezzanineSourceKind.Template).Select(source => source.Id)
                    .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException || ex is System.Text.Json.JsonException)
            {
                return Array.Empty<string>();
            }
        }

        /// <summary>The set a link points to, with the front the link says; null when the drawing no longer has it.</summary>
        public static MezzanineLevelSet Find(IEnumerable<MezzanineLevelSet> sets, MezzanineLevelSource source) =>
            Offered(sets, source) is MezzanineLevelSet set ? set.Source.Front == source.Front ? set : set with { Source = set.Source with { Front = source.Front } } : null;

        /// <summary>The set of the list that has the front a link points to, as it is offered; null when none has.</summary>
        public static MezzanineLevelSet Offered(IEnumerable<MezzanineLevelSet> sets, MezzanineLevelSource source) => source == null ? null
            : sets?.FirstOrDefault(set => set.Source.Kind == source.Kind && (set.Source.Front == source.Front || set.Fronts.Contains(source.Front)) && string.Equals(set.Source.Id, source.Id, StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// The sections of a type of front with the levels of a source. A source that fits under the first floor is repeated in every section but the one above
        /// the last floor, starting over each floor at <see cref="MezzanineRules.SeparationOverFloor"/>; a taller one is cut by the floors: each level goes to
        /// the section it is in, and the largueros at the height of a floor are the ones of the floor, which the mezzanine already has. Each level goes to the
        /// troquel closest to its height, at least one over the larguero below.
        /// </summary>
        public static IReadOnlyList<IReadOnlyList<MezzanineLevel>> SectionsOf(MezzanineRack rack, MezzanineGrid grid, IReadOnlyList<MezzanineSourceLevel> levels)
        {
            var sections = Enumerable.Range(0, rack.FloorCount + 1).Select(_ => new List<MezzanineLevel>()).ToArray();
            var sorted = levels.OrderBy(level => level.Y).ToList();
            if (sorted.Count == 0) return sections;

            MezzanineLevel Level(MezzanineSourceLevel level, double separation) => new MezzanineLevel(Math.Max(grid.Pitch, Math.Round(separation, 2)), level.Beam, level.BeamPeralte, level.Surface);
            double Apart(int at) => grid.Nearest(sorted[at].Y) - grid.Nearest(sorted[at - 1].Y);
            var floors = Enumerable.Range(0, rack.FloorCount).Select(floor => MezzanineRules.FloorY(rack, grid, floor)).ToList();
            if (sorted[sorted.Count - 1].Y < floors[0] - grid.Pitch / 2)
            {
                Place(sections[0], sorted, grid.Base);
                for (var section = 1; section < rack.FloorCount; section++)
                    for (var i = 0; i < sorted.Count; i++)
                        sections[section].Add(Level(sorted[i], i > 0 ? Apart(i) : MezzanineRules.SeparationOverFloor));
                return sections;
            }

            for (var section = 0; section <= floors.Count; section++)
            {
                var (from, to) = (section == 0 ? double.MinValue : floors[section - 1], section == floors.Count ? double.MaxValue : floors[section]);
                Place(sections[section], sorted.Where(level => level.Y > from && level.Y < to && !floors.Any(floor => Math.Abs(floor - level.Y) < grid.Pitch / 2)), section == 0 ? grid.Base : from);
            }

            return sections;

            // From where the one below ended, so a level that had to go up (the first troquel is already one) does not take the others with it.
            void Place(List<MezzanineLevel> section, IEnumerable<MezzanineSourceLevel> those, double below)
            {
                foreach (var one in those)
                {
                    var level = Level(one, grid.Nearest(one.Y) - below);
                    section.Add(level);
                    below += level.Separation;
                }
            }
        }

        // The largueros of a front, one per height: the front one, or the back one where the level has only that.
        private static IReadOnlyList<MezzanineSourceLevel> LevelsOf(SelectiveRackSystem system, int front, RackCatalog catalog)
        {
            var decks = new HashSet<int>();
            foreach (var element in SelectiveSafetyPlacement.EnabledOfType(system, catalog, SelectiveRackDefaults.View, SelectiveSafetyPlacement.ParrillaType))
                foreach (var cell in SelectiveParrillaPlan.OnCells(SelectiveParrillaPlan.Cells(system, catalog), element.Selection))
                    if (cell.Frente == front) decks.Add(cell.Level);

            return system.Bays[front].Levels.Select((level, index) => new MezzanineSourceLevel(level.Y, MezzanineCatalog.BeamOf(level.HasFrontBeam ? level.BeamId : level.BackBeamOrFront),
                level.BeamPeralte, decks.Contains(index) ? MezzanineSurface.Grating : MezzanineSurface.None)).GroupBy(level => Math.Round(level.Y, 2)).Select(group => group.First()).OrderBy(level => level.Y).ToList();
        }
    }
}
