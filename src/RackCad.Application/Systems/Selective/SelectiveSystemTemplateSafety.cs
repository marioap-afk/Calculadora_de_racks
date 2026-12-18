using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// I-76 (the Owner, 2026-12-14: «Sí, sigue»): the parrilla and the tope that the frente and level templates give. A level of a template
    /// says «con», «sin» or nothing (<see cref="DrawingSystemTemplateSafety"/>); the larguero of every frente or cell that uses it carries
    /// what it says, in the parrilla and the tope the rack chose (which piece is the rack's: a rack that chose none gets none). They are kept
    /// where every Selectivo keeps them, the cells WITHOUT parrilla or tope of its selection, by frente and larguero, the same in every fondo:
    /// two templates that ask different things of one larguero of a frente cannot both be used.
    /// <para>
    /// The editor imposes them on every recomposition (<see cref="Impose"/>), so a frente or cell that uses a template always has its
    /// parrilla and its tope, also after the rack chooses a piece; the matrix does not change them there (<see cref="Demanding"/>).
    /// </para>
    /// </summary>
    public static class SelectiveSystemTemplateSafety
    {
        /// <summary>One larguero of the rack that a template says carries (or not) a parrilla or a tope.</summary>
        public sealed record Demand(string Type, int Front, int Grid, bool On, int Fondo, int Level, DrawingSystemTemplate Template);

        /// <summary>
        /// The larguero (the grid level of the parrilla and the tope) of a level of the matrix in a frente: the same level with «Larguero a
        /// piso», one less when its first pallet rests on the floor (whose N1 then has no larguero: null), as the resolver lays them.
        /// </summary>
        public static int? GridLevel(SelectiveBayDesign bay, int level)
        {
            if (bay == null || level < 0 || level >= bay.Levels.Count) return null;
            var grid = bay.FloorBeam ? level : level - 1;
            return grid >= 0 ? grid : (int?)null;
        }

        /// <summary>What the templates the design really uses ask of its largueros, fondo by fondo (a larguero with no larguero is not asked).</summary>
        public static IReadOnlyList<Demand> Demands(SelectivePalletDesign design)
        {
            var demands = new List<Demand>();
            if (design == null || design.SystemTemplates.Count == 0) return demands;
            var fondos = SelectiveSystemTemplates.BaysByFondo(design);
            foreach (var place in SelectiveSystemTemplates.Places(design))
            {
                var bay = fondos[place.Fondo][place.Front];
                if (place.Level is int level) Add(demands, place, bay, level, SelectiveSystemTemplates.SafetyAt(place.Template, 0));
                else
                {
                    for (var l = 0; l < bay.Levels.Count; l++) Add(demands, place, bay, l, SelectiveSystemTemplates.SafetyAt(place.Template, l));
                }
            }

            return demands;
        }

        private static void Add(List<Demand> demands, SelectiveSystemTemplatePlace place, SelectiveBayDesign bay, int level, DrawingSystemTemplateSafety safety)
        {
            if (GridLevel(bay, level) is not int grid) return;
            if (safety.Parrilla is bool parrilla)
                demands.Add(new Demand(SelectiveSafetyDefaults.ParrillaType, place.Front, grid, parrilla, place.Fondo, level, place.Template));
            if (safety.Tope is bool tope)
                demands.Add(new Demand(SelectiveSafetyDefaults.TopeType, place.Front, grid, tope, place.Fondo, level, place.Template));
        }

        /// <summary>Why the templates cannot all be used: two of them ask different things of one larguero of a frente; null when they agree.</summary>
        public static string Conflict(SelectivePalletDesign design) => Conflict(Demands(design));

        private static string Conflict(IReadOnlyList<Demand> demands)
        {
            foreach (var group in demands.GroupBy(d => (d.Type, d.Front, d.Grid)))
            {
                var with = group.FirstOrDefault(d => d.On);
                var without = group.FirstOrDefault(d => !d.On);
                if (with == null || without == null) continue;
                var tope = string.Equals(group.Key.Type, SelectiveSafetyDefaults.TopeType, StringComparison.OrdinalIgnoreCase);
                var it = tope ? "lo" : "la";
                return (tope ? "El tope" : "La parrilla") + " va con el larguero en todos los fondos: en F" + Number(group.Key.Front)
                       + ", la plantilla «" + with.Template.Name + "» " + it + " pide en " + Where(with) + " y «" + without.Template.Name + "» no "
                       + it + " quiere en " + Where(without) + ".";
            }

            return null;
        }

        /// <summary>
        /// Gives the largueros of the design what its templates ask, in the parrilla and the tope of <paramref name="safety"/> (those the rack
        /// chose; a family the rack did not choose is left alone). True when something changed; false, with <paramref name="conflict"/>, when
        /// two templates disagree (nothing is changed then). <paramref name="leave"/>: the largueros left as they are, because a variable
        /// governs them (I-74 Lote 13).
        /// </summary>
        public static bool Impose(SelectivePalletDesign design, IList<SelectiveSafetySelection> safety, IEnumerable<SafetyElementCatalogEntry> elements, out string conflict,
            Func<Demand, bool> leave = null)
        {
            var demands = Demands(design);
            conflict = Conflict(demands);
            if (conflict != null || demands.Count == 0 || safety == null) return false;
            var elementList = elements?.ToList() ?? new List<SafetyElementCatalogEntry>();
            var changed = false;
            foreach (var type in new[] { SelectiveSafetyDefaults.ParrillaType, SelectiveSafetyDefaults.TopeType })
            {
                var selection = SelectiveSafetyFamilies.SelectedOfType(safety, elementList, type);
                if (selection == null) continue;
                var off = OffCells(selection, type);
                foreach (var demand in demands.Where(d => d.Type == type && leave?.Invoke(d) != true).GroupBy(d => (d.Front, d.Grid)).Select(g => g.First()))
                {
                    var existing = off.Where(c => c != null && c.Frente == demand.Front && c.Level == demand.Grid).ToList();
                    if (demand.On && existing.Count > 0)
                    {
                        foreach (var cell in existing) off.Remove(cell);
                        changed = true;
                    }
                    else if (!demand.On && existing.Count == 0)
                    {
                        off.Add(new SelectiveGridCell { Frente = demand.Front, Level = demand.Grid });
                        changed = true;
                    }
                }
            }

            return changed;
        }

        /// <summary>The template that gives the parrilla or the tope (<paramref name="type"/>) of that cell of that fondo; null when none says it.</summary>
        public static Demand Demanding(SelectivePalletDesign design, string type, int fondo, int front, int level)
            => Demands(design).FirstOrDefault(d => d.Type == type && d.Fondo == fondo && d.Front == front && d.Level == level);

        /// <summary>The families the templates of the design ask for that the rack did not choose: «parrilla», «tope».</summary>
        public static IReadOnlyList<string> Unchosen(SelectivePalletDesign design, IEnumerable<SelectiveSafetySelection> safety, IEnumerable<SafetyElementCatalogEntry> elements)
        {
            var demands = Demands(design);
            var elementList = elements?.ToList() ?? new List<SafetyElementCatalogEntry>();
            var selections = safety?.ToList() ?? new List<SelectiveSafetySelection>();
            return new[] { SelectiveSafetyDefaults.ParrillaType, SelectiveSafetyDefaults.TopeType }
                .Where(type => demands.Any(d => d.Type == type && d.On) && SelectiveSafetyFamilies.SelectedOfType(selections, elementList, type) == null)
                .Select(Word).ToList();
        }

        /// <summary>
        /// What that level of a frente carries now, as a template takes it: true or false in the parrilla or the tope the rack chose; null when
        /// the rack chose none or the level has no larguero.
        /// </summary>
        public static bool? Current(SelectiveSafetySelection selection, string type, SelectiveBayDesign bay, int front, int level)
        {
            if (selection == null || GridLevel(bay, level) is not int grid) return null;
            return !OffCells(selection, type).Any(c => c != null && c.Frente == front && c.Level == grid);
        }

        /// <summary>«parrilla» or «tope».</summary>
        public static string Word(string type) => string.Equals(type, SelectiveSafetyDefaults.TopeType, StringComparison.OrdinalIgnoreCase) ? "tope" : "parrilla";

        private static IList<SelectiveGridCell> OffCells(SelectiveSafetySelection selection, string type)
            => string.Equals(type, SelectiveSafetyDefaults.TopeType, StringComparison.OrdinalIgnoreCase) ? selection.TopeOffCells : selection.ParrillaOffCells;

        private static string Where(Demand demand) => "N" + Number(demand.Level) + " del fondo " + Number(demand.Fondo);

        private static string Number(int index) => (index + 1).ToString(CultureInfo.InvariantCulture);
    }
}
