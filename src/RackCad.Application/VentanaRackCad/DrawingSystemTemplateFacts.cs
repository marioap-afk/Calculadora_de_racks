using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-76: the words of a frente or level template in the page «Plantillas de dibujo»: what it carries, in one line for the list, and what a
    /// draft changes of the version of the drawing.
    /// </summary>
    public static class DrawingSystemTemplateFacts
    {
        /// <summary>«3 niveles · 42×60 · 2 tarimas · LG-100 · larguero a piso»; «42×60 · 2 tarimas · LG-100» for a level.</summary>
        public static string Summary(DrawingSystemTemplate template)
        {
            if (template == null || template.Levels.Count == 0) return string.Empty;
            var parts = new List<string>();
            if (template.Kind == DrawingSystemTemplateKind.Frente) parts.Add(Levels(template.Levels.Count));
            var first = template.Levels[0];
            var same = template.Levels.All(l => SelectiveSystemTemplates.SameLevel(l, first));
            if (same) parts.Add(Level(first));
            else parts.Add("tarimas o largueros distintos por nivel");
            if (template.Kind == DrawingSystemTemplateKind.Frente && template.FloorBeam) parts.Add("larguero a piso");
            return string.Join(" · ", parts);
        }

        /// <summary>«42×60 · 2 tarimas · LG-100».</summary>
        public static string Level(SelectiveCell level)
            => level == null ? string.Empty
                : Num(level.Pallet?.Frente ?? 0) + "×" + Num(level.Pallet?.Alto ?? 0) + " · " + Pallets(level.PalletCount) + " · " + (level.BeamId?.Trim() ?? string.Empty)
                  + (string.IsNullOrWhiteSpace(level.BackBeamId) ? string.Empty : " / " + level.BackBeamId.Trim());

        public static string Levels(int count) => count.ToString(CultureInfo.InvariantCulture) + (count == 1 ? " nivel" : " niveles");

        public static string Pallets(int count) => count.ToString(CultureInfo.InvariantCulture) + (count == 1 ? " tarima" : " tarimas");

        /// <summary>What <paramref name="shown"/> changes of <paramref name="drawn"/>, one item per thing; none when they are the same.</summary>
        public static IReadOnlyList<string> Changes(DrawingSystemTemplate drawn, DrawingSystemTemplate shown)
        {
            var changes = new List<string>();
            if (drawn == null || shown == null) return changes;
            if (!string.Equals(drawn.Name?.Trim(), shown.Name?.Trim(), StringComparison.Ordinal)) changes.Add("nombre «" + drawn.Name + "» → «" + shown.Name + "»");
            if (shown.Kind == DrawingSystemTemplateKind.Frente)
            {
                if (drawn.Levels.Count != shown.Levels.Count) changes.Add(Levels(drawn.Levels.Count) + " → " + Levels(shown.Levels.Count));
                if (drawn.FloorBeam != shown.FloorBeam) changes.Add(shown.FloorBeam ? "con larguero a piso" : "sin larguero a piso");
                if (!drawn.FloorBeamRise.Equals(shown.FloorBeamRise)) changes.Add("elevación del larguero a piso " + Num(drawn.FloorBeamRise) + " → " + Num(shown.FloorBeamRise) + " in");
            }

            for (var i = 0; i < Math.Min(drawn.Levels.Count, shown.Levels.Count); i++)
            {
                var level = LevelChanges(drawn.Levels[i], shown.Levels[i]);
                level.AddRange(SafetyChanges(SelectiveSystemTemplates.SafetyAt(drawn, i), SelectiveSystemTemplates.SafetyAt(shown, i)));
                if (level.Count > 0) changes.Add((shown.Kind == DrawingSystemTemplateKind.Frente ? "N" + (i + 1).ToString(CultureInfo.InvariantCulture) + ": " : string.Empty) + string.Join(", ", level));
            }

            return changes;
        }

        private static List<string> LevelChanges(SelectiveCell was, SelectiveCell now)
        {
            var changes = new List<string>();
            if (!(was.Pallet?.Frente ?? 0).Equals(now.Pallet?.Frente ?? 0) || !(was.Pallet?.Alto ?? 0).Equals(now.Pallet?.Alto ?? 0))
                changes.Add("tarima " + Num(was.Pallet?.Frente ?? 0) + "×" + Num(was.Pallet?.Alto ?? 0) + " → " + Num(now.Pallet?.Frente ?? 0) + "×" + Num(now.Pallet?.Alto ?? 0));
            if (was.PalletCount != now.PalletCount) changes.Add(Pallets(was.PalletCount) + " → " + now.PalletCount.ToString(CultureInfo.InvariantCulture));
            if (!string.Equals(was.BeamId?.Trim(), now.BeamId?.Trim(), StringComparison.OrdinalIgnoreCase)) changes.Add("larguero " + was.BeamId + " → " + now.BeamId);
            if (!string.Equals(Back(was), Back(now), StringComparison.OrdinalIgnoreCase)) changes.Add("trasero " + (Back(was) ?? "igual") + " → " + (Back(now) ?? "igual"));
            if (!was.BeamPeralte.Equals(now.BeamPeralte)) changes.Add("peralte " + Num(was.BeamPeralte) + " → " + Num(now.BeamPeralte));
            if (!Nullable.Equals(was.BeamLengthOverride, now.BeamLengthOverride)) changes.Add("largo de larguero " + Manual(was.BeamLengthOverride) + " → " + Manual(now.BeamLengthOverride));
            if (!Nullable.Equals(was.ClearOverride, now.ClearOverride)) changes.Add("claro " + Manual(was.ClearOverride) + " → " + Manual(now.ClearOverride));
            return changes;
        }

        // I-76: «parrilla con → sin», «tope cada rack → con».
        private static IEnumerable<string> SafetyChanges(DrawingSystemTemplateSafety was, DrawingSystemTemplateSafety now)
        {
            if (was.Parrilla != now.Parrilla) yield return "parrilla " + SafetyWord(was.Parrilla) + " → " + SafetyWord(now.Parrilla);
            if (was.Tope != now.Tope) yield return "tope " + SafetyWord(was.Tope) + " → " + SafetyWord(now.Tope);
        }

        /// <summary>«con», «sin» or «cada rack».</summary>
        public static string SafetyWord(bool? value) => value == true ? "con" : value == false ? "sin" : "cada rack";

        private static string Back(SelectiveCell cell) => string.IsNullOrWhiteSpace(cell.BackBeamId) ? null : cell.BackBeamId.Trim();

        private static string Manual(double? value) => value.HasValue ? Num(value.Value) : "auto";

        public static string Num(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
