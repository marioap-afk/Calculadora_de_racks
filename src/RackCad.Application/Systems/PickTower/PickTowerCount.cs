using System.Collections.Generic;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 1): the positions of one level: the left and right lanes (per front), their sum per front and, times the fronts, the
    /// positions of the level in the whole tower.
    /// </summary>
    public sealed record PickTowerLevelCount(int Number, PickTowerLevel Level, int Left, int Right, int PerFront, long Total)
    {
        /// <summary>
        /// The line of the page and of the drawing: «Nivel 1 (6"): Dinámico 4 a la izquierda + Dinámico 4 a la derecha = 8 por frente × 20
        /// frentes = 160 posiciones».
        /// </summary>
        public string Text(int fronts)
        {
            var head = "Nivel " + Number + " (" + PickTowerNumbers.Inches(Level?.Elevation ?? 0) + "): ";
            var lanes = new List<string>();
            if (Left > 0) lanes.Add(PickTowerNumbers.LaneTypeText(Level.Left.Type) + " " + Left + " a la izquierda");
            if (Right > 0) lanes.Add(PickTowerNumbers.LaneTypeText(Level.Right.Type) + " " + Right + " a la derecha");
            if (lanes.Count == 0) return head + "sin carriles.";
            return head + string.Join(" + ", lanes) + " = " + PerFront + " por frente × " + PickTowerNumbers.Count(fronts) + " "
                   + (fronts == 1 ? "frente" : "frentes") + " = " + PickTowerNumbers.Count(Total) + " " + (Total == 1 ? "posición" : "posiciones") + ".";
        }

        /// <summary>The short line of the drawing, beside the level: «N1 · 6" · Dinámico 4 + Dinámico 4 = 8 × 20 = 160».</summary>
        public string ShortText(int fronts)
        {
            var head = "N" + Number + " · " + PickTowerNumbers.Inches(Level?.Elevation ?? 0) + " · ";
            var lanes = new List<string>();
            if (Left > 0) lanes.Add(PickTowerNumbers.LaneTypeText(Level.Left.Type) + " " + Left);
            if (Right > 0) lanes.Add(PickTowerNumbers.LaneTypeText(Level.Right.Type) + " " + Right);
            if (lanes.Count == 0) return head + "sin carriles";
            return head + string.Join(" + ", lanes) + " = " + PerFront + " × " + PickTowerNumbers.Count(fronts) + " = " + PickTowerNumbers.Count(Total);
        }
    }

    /// <summary>I-79 (Lote 1): the positions of the tower of one type of lane, as the quotes count them («Push Back: 480»).</summary>
    public sealed record PickTowerTypeCount(PickTowerLaneType Type, long Total)
    {
        public string Text => PickTowerNumbers.LaneTypeText(Type) + ": " + PickTowerNumbers.Count(Total);
    }

    /// <summary>
    /// I-79 (Lote 1): the positions of the tower: per level, per type of lane, per front and in total. A side with no lane, or with a number
    /// of positions the rules refuse (below 1), counts 0; the page shows the count beside the findings of <see cref="PickTowerRules"/>.
    /// </summary>
    public sealed record PickTowerCount(IReadOnlyList<PickTowerLevelCount> Levels, IReadOnlyList<PickTowerTypeCount> ByType, int Fronts, long PerFront, long Total)
    {
        /// <summary>«Total de la torre: 900 posiciones (45 por frente × 20 frentes).»</summary>
        public string TotalText =>
            "Total de la torre: " + PickTowerNumbers.Count(Total) + " " + (Total == 1 ? "posición" : "posiciones") + " (" + PickTowerNumbers.Count(PerFront)
            + " por frente × " + PickTowerNumbers.Count(Fronts) + " " + (Fronts == 1 ? "frente" : "frentes") + ").";

        /// <summary>«Dinámico: 420 · Push Back: 480», only the types the tower has; empty when it has none.</summary>
        public string ByTypeText
        {
            get
            {
                var parts = new List<string>();
                foreach (var type in ByType) parts.Add(type.Text);
                return string.Join(" · ", parts);
            }
        }

        public static PickTowerCount Of(PickTowerSection section)
        {
            var levels = new List<PickTowerLevelCount>();
            var byType = new Dictionary<PickTowerLaneType, long>();
            var fronts = section == null ? 0 : (section.Fronts < 0 ? 0 : section.Fronts);
            long perFront = 0;
            if (section != null)
            {
                var list = section.LevelsOrEmpty;
                for (var i = 0; i < list.Count; i++)
                {
                    var level = list[i];
                    if (level == null) continue;
                    var left = Positions(level.Left);
                    var right = Positions(level.Right);
                    var sum = left + right;
                    levels.Add(new PickTowerLevelCount(i + 1, level, left, right, sum, (long)sum * fronts));
                    perFront += sum;
                    Add(byType, level.Left, left, fronts);
                    Add(byType, level.Right, right, fronts);
                }
            }

            var types = new List<PickTowerTypeCount>();
            foreach (var type in new[] { PickTowerLaneType.Dynamic, PickTowerLaneType.PushBack, PickTowerLaneType.PickCell })
                if (byType.TryGetValue(type, out var total)) types.Add(new PickTowerTypeCount(type, total));

            return new PickTowerCount(levels, types, fronts, perFront, perFront * fronts);
        }

        private static int Positions(PickTowerLane lane) =>
            lane == null || lane.IsEmpty || lane.Positions < 1 || lane.Positions > PickTowerRules.MaxPositions ? 0 : lane.Positions;

        private static void Add(Dictionary<PickTowerLaneType, long> byType, PickTowerLane lane, int positions, int fronts)
        {
            if (positions <= 0) return;
            byType.TryGetValue(lane.Type, out var total);
            byType[lane.Type] = total + (long)positions * fronts;
        }
    }
}
