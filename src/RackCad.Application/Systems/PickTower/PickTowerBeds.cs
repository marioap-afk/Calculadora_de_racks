using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.FlowBed;
using RackCad.Domain.Systems.Dynamic;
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
        /// <summary>A Dinámico bed is this much shorter than its lane: the same 4" a bed of a Dinámico is shorter than its span (decision D-46).</summary>
        public const double DynamicClearance = DynamicRackDefaults.FlowBedLengthClearance;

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
        /// brake about every position: one less than its positions with whole-inch depths of 40" to 60" and up to 20 positions. The cama places
        /// its brakes on its troqueles, so with a depth with a fraction, or a very long lane, it can put one less; never more (decision D-47,
        /// review of Lote 6). A Push Back or a cell has no brakes.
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
        /// The components of the BOM of the beds: one per kind of bed, as many as fronts × the lanes that have it, in the order of the levels, each
        /// with the pieces of one bed. A kind is its type and its length and, in a Dinámico, its positions (they set its brakes). Its category is
        /// its type and its description says only what it is, «Cama de Dinámico de 192" (4 posiciones)», so the total of the drawing, which joins
        /// equal components of every rack by category, length and pieces, never mixes a cell with a Push Back nor labels the beds of one tower
        /// with the levels of another (review of Lote 6, D-52). An invalid section throws <see cref="ArgumentException"/>, as its BOM does.
        /// </summary>
        public static IReadOnlyList<BomComponent> Components(PickTowerSection section, RackCatalog catalog)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));
            if (!PickTowerRules.IsValid(section)) throw new ArgumentException("El corte tiene errores: no se cuenta.", nameof(section));

            return Of(section)
                .GroupBy(bed => (bed.Type, Length: Math.Round(bed.Length, 2), Positions: bed.Type == PickTowerLaneType.Dynamic ? bed.Positions : 0))
                .Select(group =>
                {
                    var beds = group.ToList();
                    return new BomComponent
                    {
                        Category = NameOf(group.Key.Type),
                        ProfileId = null,
                        Description = DescriptionOf(beds[0]),
                        Length = beds[0].Length,
                        Quantity = section.Fronts * beds.Count,
                        Pieces = PiecesOf(beds[0], catalog),
                    };
                })
                .ToList();
        }

        /// <summary>«Cama de Dinámico de 192" (4 posiciones)», «Cama de Push Back de 294"».</summary>
        public static string DescriptionOf(PickTowerBed bed)
        {
            if (bed == null) return string.Empty;
            var text = NameOf(bed.Type) + " de " + PickTowerNumbers.Inches(bed.Length);
            if (bed.Type != PickTowerLaneType.Dynamic) return text;
            return text + " (" + PickTowerNumbers.Count(bed.Positions) + " " + (bed.Positions == 1 ? "posición" : "posiciones") + ")";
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
