using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.RackFrames;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>One frente or cell of a Selectivo that uses a system template: fondo, frente and, for a level template, the level.</summary>
    public sealed record SelectiveSystemTemplatePlace(int Fondo, int Front, int? Level, DrawingSystemTemplate Template);

    /// <summary>
    /// I-76: the one rule of the frente and level templates of the drawing in a Selectivo (<see cref="DrawingSystemTemplate"/>). What a
    /// template gives is WRITTEN in the frente or the cell (<see cref="Give(DrawingSystemTemplate, SelectiveBayDesign)"/>), so the resolver,
    /// the views and the BOM read it as anything else; the id only says where it came from. The link HOLDS while the frente or the cell has
    /// exactly what the version of the template the rack carries gives (<see cref="Holds(DrawingSystemTemplate, SelectiveBayDesign)"/>): an
    /// edit that went another way leaves that frente or cell as its own, with what it has, and never brings the template back in silence.
    /// </summary>
    public static class SelectiveSystemTemplates
    {
        /// <summary>Two ids name the same template (compared without case, like every id of RackCad).</summary>
        public static bool SameId(string first, string second) => DrawingCabeceraTemplates.SameId(first, second);

        /// <summary>
        /// A template that can be used: an id, at least one level (a level template has exactly one), and every level with a pallet, a count
        /// and a larguero.
        /// </summary>
        public static bool IsUsable(DrawingSystemTemplate template)
            => template != null && !string.IsNullOrWhiteSpace(template.Id) && template.Levels.Count > 0
               && (template.Kind == DrawingSystemTemplateKind.Frente || template.Levels.Count == 1)
               && Enum.IsDefined(typeof(DrawingSystemTemplateKind), template.Kind)
               && !(template.FloorBeamRise < 0.0) && !double.IsNaN(template.FloorBeamRise) && !double.IsInfinity(template.FloorBeamRise)
               && template.Levels.All(IsUsableLevel);

        private static bool IsUsableLevel(SelectiveCell level)
            => level?.Pallet != null && level.Pallet.Frente > 0.0 && level.Pallet.Alto > 0.0 && level.PalletCount >= 1
               && !string.IsNullOrWhiteSpace(level.BeamId) && Finite(level.Pallet.Frente) && Finite(level.Pallet.Alto) && Finite(level.BeamPeralte);

        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        public static DrawingSystemTemplate Find(IEnumerable<DrawingSystemTemplate> templates, string id)
            => string.IsNullOrWhiteSpace(id) ? null : templates?.FirstOrDefault(t => IsUsable(t) && SameId(t.Id, id));

        public static DrawingSystemTemplate Find(IEnumerable<DrawingSystemTemplate> templates, string id, DrawingSystemTemplateKind kind)
            => Find(templates, id) is DrawingSystemTemplate found && found.Kind == kind ? found : null;

        /// <summary>An independent copy of a template (null for none).</summary>
        public static DrawingSystemTemplate CopyOf(DrawingSystemTemplate template)
        {
            if (template == null) return null;
            var copy = new DrawingSystemTemplate
            {
                Id = template.Id,
                Name = template.Name,
                Kind = template.Kind,
                FloorBeam = template.FloorBeam,
                FloorBeamRise = template.FloorBeamRise,
            };
            foreach (var level in template.Levels) copy.Levels.Add(CopyLevel(level));
            CopySafety(template, copy);
            return copy;
        }

        // The parrilla and the tope of each level, as many entries as levels, while some level says something (a template that says nothing
        // has none, as every template made before them).
        private static void CopySafety(DrawingSystemTemplate from, DrawingSystemTemplate to)
        {
            to.Safety.Clear();
            if (!SaysSafety(from)) return;
            for (var i = 0; i < from.Levels.Count; i++) to.Safety.Add(SafetyAt(from, i));
        }

        /// <summary>What level <paramref name="index"/> of the template says of its parrilla and its tope (a copy; both null when it says nothing).</summary>
        public static DrawingSystemTemplateSafety SafetyAt(DrawingSystemTemplate template, int index)
        {
            var entry = template != null && index >= 0 && index < template.Safety.Count && index < template.Levels.Count ? template.Safety[index] : null;
            return new DrawingSystemTemplateSafety { Parrilla = entry?.Parrilla, Tope = entry?.Tope };
        }

        /// <summary>Sets what level <paramref name="index"/> says of its parrilla and its tope, with an entry for every level before it.</summary>
        public static void SetSafety(DrawingSystemTemplate template, int index, bool? parrilla, bool? tope)
        {
            if (template == null || index < 0 || index >= template.Levels.Count) return;
            while (template.Safety.Count < template.Levels.Count) template.Safety.Add(new DrawingSystemTemplateSafety());
            while (template.Safety.Count > template.Levels.Count) template.Safety.RemoveAt(template.Safety.Count - 1);
            template.Safety[index] = new DrawingSystemTemplateSafety { Parrilla = parrilla, Tope = tope };
            if (!SaysSafety(template)) template.Safety.Clear();
        }

        /// <summary>Some level of the template says whether its larguero carries a parrilla or a tope.</summary>
        public static bool SaysSafety(DrawingSystemTemplate template)
            => template != null && template.Safety.Take(template.Levels.Count).Any(e => e != null && (e.Parrilla.HasValue || e.Tope.HasValue));

        /// <summary>Two levels of templates say the same of the parrilla and the tope.</summary>
        public static bool SameSafety(DrawingSystemTemplateSafety first, DrawingSystemTemplateSafety second)
            => first?.Parrilla == second?.Parrilla && first?.Tope == second?.Tope;

        /// <summary>
        /// A copy of what a level carries, without the link of the cell it came from. I-78: a template does not keep the sides of the larguero
        /// yet; its levels have it on both sides (a template is not made with a level that has one side, <see cref="HasOneSide"/>).
        /// </summary>
        public static SelectiveCell CopyLevel(SelectiveCell level)
            => level == null
                ? null
                : new SelectiveCell
                {
                    Pallet = new Tarima { Frente = level.Pallet?.Frente ?? 0.0, Alto = level.Pallet?.Alto ?? 0.0 },
                    PalletCount = level.PalletCount,
                    BeamId = level.BeamId?.Trim(),
                    BackBeamId = BackOf(level),
                    BeamPeralte = level.BeamPeralte,
                    BeamLengthOverride = level.BeamLengthOverride,
                    ClearOverride = level.ClearOverride,
                };

        // «Igual que el delantero» is written as nothing, whether it is blank or the front larguero itself (as BuildBayDesigns writes it).
        private static string BackOf(SelectiveCell level)
            => string.IsNullOrWhiteSpace(level.BackBeamId) || string.Equals(level.BackBeamId.Trim(), level.BeamId?.Trim(), StringComparison.OrdinalIgnoreCase)
                ? null
                : level.BackBeamId.Trim();

        /// <summary>
        /// Two levels carry the same: pallet, count, both largueros, peralte and the manual values (not the link, nor whether the drawing shows
        /// its pallets, which is of each place of a rack: ID2).
        /// </summary>
        public static bool SameLevel(SelectiveCell first, SelectiveCell second)
            => first != null && second != null
               && (first.Pallet?.Frente ?? 0.0) == (second.Pallet?.Frente ?? 0.0)
               && (first.Pallet?.Alto ?? 0.0) == (second.Pallet?.Alto ?? 0.0)
               && first.PalletCount == second.PalletCount
               && string.Equals(first.BeamId?.Trim(), second.BeamId?.Trim(), StringComparison.OrdinalIgnoreCase)
               && string.Equals(BackOf(first), BackOf(second), StringComparison.OrdinalIgnoreCase)
               && first.BeamPeralte == second.BeamPeralte
               && first.BeamLengthOverride == second.BeamLengthOverride
               && first.ClearOverride == second.ClearOverride
               && first.BeamSides == second.BeamSides; // I-78: a level with the larguero on one side is not what a template gives

        /// <summary>I-78: some level of <paramref name="bay"/> (or that <paramref name="level"/>) has the larguero on one side only, which a template does not keep yet.</summary>
        public static bool HasOneSide(SelectiveBayDesign bay, int? level = null)
            => bay?.Levels != null && bay.Levels.Where((cell, index) => (level == null || index == level) && (index > 0 || bay.FloorBeam))
                   .Any(cell => cell != null && cell.BeamSides != SelectiveBeamSides.Both); // N1 on the floor has no larguero: its sides do not count

        /// <summary>Two versions of a template give the same (its name is not of the version), the parrilla and the tope included.</summary>
        public static bool SameVersion(DrawingSystemTemplate first, DrawingSystemTemplate second)
            => first != null && second != null && first.Kind == second.Kind
               && (first.Kind == DrawingSystemTemplateKind.Nivel || (first.FloorBeam == second.FloorBeam && first.FloorBeamRise == second.FloorBeamRise))
               && first.Levels.Count == second.Levels.Count
               && first.Levels.Zip(second.Levels, SameLevel).All(same => same)
               && Enumerable.Range(0, first.Levels.Count).All(i => SameSafety(SafetyAt(first, i), SafetyAt(second, i)));

        /// <summary>The frente has exactly what the frente template gives: its «larguero a piso», its elevation and every level.</summary>
        public static bool Holds(DrawingSystemTemplate frente, SelectiveBayDesign bay)
            => frente?.Kind == DrawingSystemTemplateKind.Frente && bay != null && bay.FloorBeam == frente.FloorBeam
               && bay.FloorBeamRiseOverride == frente.FloorBeamRise
               && bay.Levels.Count == frente.Levels.Count && bay.Levels.Zip(frente.Levels, SameLevel).All(same => same);

        /// <summary>The cell has exactly what the level template gives.</summary>
        public static bool Holds(DrawingSystemTemplate nivel, SelectiveCell cell)
            => nivel?.Kind == DrawingSystemTemplateKind.Nivel && SameLevel(cell, nivel.Levels[0]);

        /// <summary>The frente template the bay really uses: the one its id names in the rack, while the link holds; else null.</summary>
        public static DrawingSystemTemplate FrenteOf(SelectivePalletDesign design, SelectiveBayDesign bay) => FrenteOf(design?.SystemTemplates, bay);

        /// <summary>The frente template the bay really uses among the rack's templates <paramref name="templates"/>.</summary>
        public static DrawingSystemTemplate FrenteOf(IEnumerable<DrawingSystemTemplate> templates, SelectiveBayDesign bay)
            => bay == null ? null
                : Find(templates, bay.FrenteTemplateId, DrawingSystemTemplateKind.Frente) is DrawingSystemTemplate t && Holds(t, bay) ? t : null;

        /// <summary>The level template the cell really uses: none in a frente that has a template, else the one its id names, while the link holds.</summary>
        public static DrawingSystemTemplate NivelOf(SelectivePalletDesign design, SelectiveBayDesign bay, SelectiveCell cell) => NivelOf(design?.SystemTemplates, bay, cell);

        /// <summary>The level template the cell really uses among the rack's templates <paramref name="templates"/>.</summary>
        public static DrawingSystemTemplate NivelOf(IEnumerable<DrawingSystemTemplate> templates, SelectiveBayDesign bay, SelectiveCell cell)
        {
            var list = templates?.ToList();
            return cell == null || FrenteOf(list, bay) != null ? null
                : Find(list, cell.NivelTemplateId, DrawingSystemTemplateKind.Nivel) is DrawingSystemTemplate t && Holds(t, cell) ? t : null;
        }

        /// <summary>Gives a frente what its template gives (levels, «larguero a piso», elevation) and the link.</summary>
        public static void Give(DrawingSystemTemplate frente, SelectiveBayDesign bay)
        {
            if (frente == null || bay == null) return;
            bay.FrenteTemplateId = frente.Id.Trim();
            bay.FloorBeam = frente.FloorBeam;
            bay.FloorBeamRiseOverride = frente.FloorBeamRise;
            var hidden = bay.Levels.Select(cell => cell?.HidePallets == true).ToList(); // ID2: not what a template gives, so each cell keeps its own
            bay.Levels.Clear();
            foreach (var level in frente.Levels) bay.Levels.Add(CopyLevel(level));
            for (var i = 0; i < bay.Levels.Count && i < hidden.Count; i++) bay.Levels[i].HidePallets = hidden[i];
        }

        /// <summary>Gives a cell what its level template gives, and the link.</summary>
        public static void Give(DrawingSystemTemplate nivel, SelectiveCell cell)
        {
            if (nivel == null || cell == null) return;
            var level = nivel.Levels[0];
            cell.Pallet = new Tarima { Frente = level.Pallet.Frente, Alto = level.Pallet.Alto };
            cell.PalletCount = level.PalletCount;
            cell.BeamId = level.BeamId?.Trim();
            cell.BackBeamId = BackOf(level);
            cell.BeamPeralte = level.BeamPeralte;
            cell.BeamLengthOverride = level.BeamLengthOverride;
            cell.ClearOverride = level.ClearOverride;
            cell.BeamSides = level.BeamSides; // I-78: both sides, as every level of a template
            cell.NivelTemplateId = nivel.Id.Trim();
        }

        /// <summary>The bays of each fondo of the design (a fondo without its own list shares those of fondo 0, as the resolver reads it).</summary>
        public static IReadOnlyList<IList<SelectiveBayDesign>> BaysByFondo(SelectivePalletDesign design)
        {
            if (design == null) return Array.Empty<IList<SelectiveBayDesign>>();
            var fondos = new List<IList<SelectiveBayDesign>> { design.Bays };
            for (var k = 1; k < Math.Max(1, design.DepthCount); k++)
            {
                var own = k - 1 < design.ExtraFondoBays.Count ? design.ExtraFondoBays[k - 1] : null;
                fondos.Add(own != null && own.Count > 0 ? own : design.Bays);
            }

            return fondos;
        }

        /// <summary>Every frente and cell of the design that really uses a template, fondo by fondo, front to back, bottom to top.</summary>
        public static IReadOnlyList<SelectiveSystemTemplatePlace> Places(SelectivePalletDesign design)
        {
            var places = new List<SelectiveSystemTemplatePlace>();
            if (design == null || design.SystemTemplates.Count == 0) return places;
            var fondos = BaysByFondo(design);
            for (var k = 0; k < fondos.Count; k++)
            {
                for (var f = 0; f < fondos[k].Count; f++)
                {
                    var bay = fondos[k][f];
                    if (FrenteOf(design, bay) is DrawingSystemTemplate frente)
                    {
                        places.Add(new SelectiveSystemTemplatePlace(k, f, null, frente));
                        continue;
                    }

                    for (var level = 0; level < (bay?.Levels.Count ?? 0); level++)
                    {
                        if (NivelOf(design, bay, bay.Levels[level]) is DrawingSystemTemplate nivel) places.Add(new SelectiveSystemTemplatePlace(k, f, level, nivel));
                    }
                }
            }

            return places;
        }

        /// <summary>The templates of the rack that some frente or cell really uses, as the rack has them (each once).</summary>
        public static IReadOnlyList<DrawingSystemTemplate> Used(SelectivePalletDesign design)
        {
            var used = new List<DrawingSystemTemplate>();
            foreach (var place in Places(design))
            {
                if (!used.Contains(place.Template)) used.Add(place.Template);
            }

            return used;
        }
    }
}
