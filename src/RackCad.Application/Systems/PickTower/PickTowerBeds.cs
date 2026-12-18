using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.FlowBed;
using RackCad.Domain.Systems.FlowBed;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>I-79 (Lote 6): the side of the tower a lane is on; the left lane is loaded at the left outer face.</summary>
    public enum PickTowerSide
    {
        Left,
        Right,
    }

    /// <summary>
    /// I-79 (Lote 6, decisions D-45 to D-48): the roller bed of one lane of one level, the cama of RackCad: a Dinámico lane is a Dinámico bed,
    /// a Push Back lane a Push Back bed, and a picking cell a Push Back bed with no slope. Nothing of it is saved: it comes from the lane (its
    /// type and positions), the depth of a position of its level and the roller of every bed (decision D-49), so a tower saved before this lot
    /// has its beds too.
    /// </summary>
    public sealed record PickTowerBed(int Level, PickTowerSide Side, PickTowerLaneType Type, int Positions, double Length, double PalletDepth)
    {
        /// <summary>The bed as the cama of RackCad builds it: the same rules of rollers, brakes, rail and tope as a loose cama.</summary>
        public FlowBedConfiguration Configuration() => new()
        {
            BedType = Type == PickTowerLaneType.Dynamic ? FlowBedType.Dynamic : FlowBedType.Pushback,
            LaneDepth = Length,
            PalletDepth = PalletDepth,
            RollerId = FlowBedDefaults.RollerId,
        };
    }

    /// <summary>
    /// I-79 (Lote 6): the beds of a tower and their pieces. The pieces are the ones of the cama of RackCad (<see cref="FlowBedLateralBuilder"/>
    /// and <see cref="FlowBedBomBuilder"/>): one rail, its tope, the rollers and, on a Dinámico, the brakes.
    /// </summary>
    public static class PickTowerBeds
    {
        /// <summary>A Dinámico bed is this much shorter than its lane, as the bed of a Dinámico is its span less 4" (decision D-46).</summary>
        public const double DynamicClearance = 4;

        /// <summary>
        /// The beds of a section, level by level and the left before the right. A lane whose bed has no length (a Dinámico lane of 4" or less)
        /// has none.
        /// </summary>
        public static IReadOnlyList<PickTowerBed> Of(PickTowerSection section)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));
            var beds = new List<PickTowerBed>();
            var levels = section.LevelsOrEmpty;
            for (var i = 0; i < levels.Count; i++)
            {
                var level = levels[i];
                if (level == null) continue;
                Add(beds, i + 1, PickTowerSide.Left, level, level.Left);
                Add(beds, i + 1, PickTowerSide.Right, level, level.Right);
            }

            return beds;
        }

        /// <summary>The length of the bed of a lane: a Dinámico, its lane less <see cref="DynamicClearance"/>; a Push Back or a cell, its lane.</summary>
        public static double LengthOf(PickTowerLaneType type, double laneLength) =>
            type == PickTowerLaneType.Dynamic ? laneLength - DynamicClearance : laneLength;

        /// <summary>
        /// The depth of the pallet a Dinámico bed brakes by: the depth of a position less the 1" a brake clears the pallet by, so the cama puts a
        /// brake about every position, one less than its positions (decision D-47). A Push Back or a cell has no brakes.
        /// </summary>
        public static double PalletDepthOf(PickTowerLaneType type, double positionDepth) =>
            type == PickTowerLaneType.Dynamic ? Math.Max(0, positionDepth - FlowBedDefaults.BrakeClearanceOverPallet) : 0;

        /// <summary>The name of a bed in the BOM.</summary>
        public static string NameOf(PickTowerLaneType type) => type switch
        {
            PickTowerLaneType.Dynamic => "Cama de Dinámico",
            PickTowerLaneType.PushBack => "Cama de Push Back",
            PickTowerLaneType.PickCell => "Cama de célula de picking",
            _ => "Cama",
        };

        /// <summary>The pieces of ONE bed; none without a catalog (the BOM then counts the bed alone, as the Dinámico and the Push Back do).</summary>
        public static IReadOnlyList<BomLine> PiecesOf(PickTowerBed bed, RackCatalog catalog)
        {
            if (bed == null || catalog == null || !(bed.Length > 0)) return new List<BomLine>();
            return FlowBedBomBuilder.Build(new FlowBedLateralBuilder().Build(bed.Configuration(), catalog), catalog).Lines;
        }

        /// <summary>
        /// The components of the BOM of the beds: one per kind of bed (its type and length, and the depth it brakes by), as many as fronts × the
        /// lanes that have it, in the order of the levels. Each one says where it goes: «Cama de Push Back de 294" (niveles 2 y 3, los dos lados)».
        /// </summary>
        public static IReadOnlyList<BomComponent> Components(PickTowerSection section, RackCatalog catalog)
        {
            var groups = Of(section)
                .GroupBy(bed => (bed.Type, Length: Math.Round(bed.Length, 4), PalletDepth: Math.Round(bed.PalletDepth, 4)))
                .ToList();
            return groups
                .Select(group =>
                {
                    var beds = group.ToList();
                    return new BomComponent
                    {
                        Category = SystemBomBuilder.Cama,
                        ProfileId = null,
                        Description = NameOf(group.Key.Type) + " de " + PickTowerNumbers.Inches(beds[0].Length) + " (" + WhereText(beds) + ")",
                        Length = beds[0].Length,
                        Quantity = section.Fronts * beds.Count,
                        Pieces = PiecesOf(beds[0], catalog),
                    };
                })
                .ToList();
        }

        /// <summary>Where the beds of a kind go: «nivel 1, los dos lados», «niveles 2 y 3, los dos lados», «nivel 4, izquierda».</summary>
        public static string WhereText(IReadOnlyList<PickTowerBed> beds)
        {
            if (beds == null || beds.Count == 0) return string.Empty;
            var byLevel = beds.GroupBy(bed => bed.Level).OrderBy(group => group.Key)
                .Select(group => (Level: group.Key, Sides: SidesText(group.Select(bed => bed.Side))))
                .ToList();

            // The same sides in every level: the levels together; otherwise each level with its sides.
            if (byLevel.All(entry => entry.Sides == byLevel[0].Sides))
                return LevelsText(byLevel.Select(entry => entry.Level).ToList()) + ", " + byLevel[0].Sides;
            return string.Join("; ", byLevel.Select(entry => LevelsText(new[] { entry.Level }) + ", " + entry.Sides));
        }

        private static string SidesText(IEnumerable<PickTowerSide> sides)
        {
            var set = sides.Distinct().ToList();
            if (set.Count == 2) return "los dos lados";
            return set[0] == PickTowerSide.Left ? "izquierda" : "derecha";
        }

        private static string LevelsText(IReadOnlyList<int> levels)
        {
            var numbers = levels.Select(level => PickTowerNumbers.Count(level)).ToList();
            if (numbers.Count == 1) return "nivel " + numbers[0];
            return "niveles " + string.Join(", ", numbers.Take(numbers.Count - 1)) + " y " + numbers[numbers.Count - 1];
        }

        private static void Add(List<PickTowerBed> beds, int level, PickTowerSide side, PickTowerLevel row, PickTowerLane lane)
        {
            var laneLength = PickTowerRules.LaneLength(row, lane);
            if (laneLength <= 0) return;
            var length = LengthOf(lane.Type, laneLength);
            if (!(length > 0)) return;
            beds.Add(new PickTowerBed(level, side, lane.Type, lane.Positions, length, PalletDepthOf(lane.Type, row.PositionDepth)));
        }
    }
}
