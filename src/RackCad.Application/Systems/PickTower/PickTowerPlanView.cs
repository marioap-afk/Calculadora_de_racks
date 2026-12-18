using System;
using System.Collections.Generic;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 2): the plan of one level, seen from above. X runs along the depth of the tower as in the lateral (the left face at X = 0),
    /// Y along its length (front 1 at Y = 0). It draws the outline of the tower and the edges of its blocks; per lane its outline, a line
    /// between two positions and a line between two fronts, so each cell is one pallet position; above the plan, the arrow of each lane
    /// (one head for Dinámico and the picking cell, two for Push Back), the count of the level and the title; at the left, the length; below,
    /// the depths, as the lateral. The lines are one per position and one per front, not a box per pallet, so a long tower stays light.
    /// </summary>
    public static class PickTowerPlanBuilder
    {
        private const double Tolerance = 1e-6;

        /// <summary>«Planta del nivel 1».</summary>
        public static string CaptionOf(int level) => "Planta del nivel " + level;

        /// <summary>The plan of level <paramref name="level"/> (1 at the floor) of a valid section.</summary>
        public static PickTowerSchematic Build(PickTowerSection section, int level)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));
            if (!PickTowerRules.IsValid(section)) throw new ArgumentException("El corte tiene errores: no se dibuja.", nameof(section));
            var levels = section.LevelsOrEmpty;
            if (level < 1 || level > levels.Count) throw new ArgumentOutOfRangeException(nameof(level));

            var data = levels[level - 1];
            var count = PickTowerCount.Of(section);
            var curves = new List<PickTowerCurve>();
            var texts = new List<PickTowerText>();
            var left = section.LeftBlockDepth;
            var tunnel = section.TunnelWidth;
            var right = section.RightBlockDepth;
            var depth = section.TotalDepth;
            var length = section.Length;
            var textHeight = PickTowerSchematicBuilder.TextHeight;

            // The tower and the edges of its blocks.
            curves.Add(PickTowerShapes.Box(PickTowerSchematicRole.Outline, 0, 0, depth, length));
            if (left > 0) curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Outline, left, 0, left, length));
            if (right > 0) curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Outline, left + tunnel, 0, left + tunnel, length));

            // The lanes, and their arrows above the plan.
            AddLane(curves, section, data, data.Left, fromLeft: true);
            AddLane(curves, section, data, data.Right, fromLeft: false);

            // The tunnel: under the beam it is the tunnel; above it and free of lanes, the level is over the tunnel.
            var leftLength = PickTowerRules.LaneLength(data, data.Left);
            var rightLength = PickTowerRules.LaneLength(data, data.Right);
            var under = PickTowerRules.IsUnderTunnelBeam(section, data);
            var free = leftLength <= left + Tolerance && rightLength <= right + Tolerance;
            if (under || free)
                texts.Add(new PickTowerText(new PickTowerPoint(left + tunnel / 2, length / 2), textHeight, under ? "Túnel de picking" : "Sobre el túnel",
                    PickTowerTextAlign.Center));

            // At the left: the length of the tower.
            curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Dimension, -12, 0, -12, length));
            curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Dimension, -16, 0, -8, 0));
            curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Dimension, -16, length, -8, length));
            texts.Add(new PickTowerText(new PickTowerPoint(-20, length / 2 + textHeight), textHeight, "Largo " + PickTowerNumbers.Inches(length), PickTowerTextAlign.Right));
            texts.Add(new PickTowerText(new PickTowerPoint(-20, length / 2 - textHeight), textHeight, PickTowerFaceBuilder.FrontsText(section), PickTowerTextAlign.Right));

            // Below: the depths, as the lateral.
            PickTowerSchematicBuilder.AddDimensions(curves, texts, section);

            // Above: the count of the level and the title.
            var levelCount = count.Levels[level - 1];
            texts.Add(new PickTowerText(new PickTowerPoint(depth / 2, length + 26), textHeight, levelCount.ShortText(section.Fronts), PickTowerTextAlign.Center));
            var title = PickTowerSchematicBuilder.NameOf(section) + ": planta del nivel " + level + " (" + PickTowerNumbers.Inches(data.Elevation) + ") · "
                        + PickTowerNumbers.Count(levelCount.Total) + " " + (levelCount.Total == 1 ? "posición" : "posiciones");
            texts.Add(new PickTowerText(new PickTowerPoint(depth / 2, length + 42), PickTowerSchematicBuilder.TitleHeight, title, PickTowerTextAlign.Center));

            return new PickTowerSchematic(section, count, title, curves, texts) { View = PickTowerViewKind.Plan, Level = level, Caption = CaptionOf(level) };
        }

        // One lane: its outline over the whole length, a line between two positions, a line between two fronts, and its arrow above the plan.
        private static void AddLane(List<PickTowerCurve> curves, PickTowerSection section, PickTowerLevel level, PickTowerLane lane, bool fromLeft)
        {
            var laneLength = PickTowerRules.LaneLength(level, lane);
            if (laneLength <= 0) return;

            var depth = section.TotalDepth;
            var length = section.Length;
            var pitch = level.PositionDepth;
            var start = fromLeft ? 0 : depth;
            var end = fromLeft ? laneLength : depth - laneLength;
            var low = Math.Min(start, end);
            var high = Math.Max(start, end);
            var direction = fromLeft ? 1 : -1;

            curves.Add(PickTowerShapes.Box(PickTowerSchematicRole.Bed, low, 0, high, length));
            for (var k = 1; k < lane.Positions; k++)
            {
                var x = start + direction * k * pitch;
                curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Pallet, x, 0, x, length));
            }

            for (var j = 1; j < section.Fronts; j++)
            {
                var y = j * section.FrontWidth;
                curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Pallet, low, y, high, y));
            }

            var inset = Math.Min(6, laneLength * 0.2);
            var from = start + direction * inset;
            var to = end - direction * inset;
            var arrowY = length + 12;
            curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Arrow, from, arrowY, to, arrowY));
            curves.Add(PickTowerShapes.Head(to, arrowY, direction));
            if (lane.Type == PickTowerLaneType.PushBack) curves.Add(PickTowerShapes.Head(from, arrowY, -direction));
        }
    }
}
