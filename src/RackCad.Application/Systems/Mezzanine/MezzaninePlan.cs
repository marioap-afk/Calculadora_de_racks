using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.Shared.Access;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>
    /// I-78 Lote 2: the plan of a floor as a sketch (<see cref="AccessSketch"/>), the very object the page previews and AutoCAD inserts: the
    /// edge, the joints of the panels, the main beams and the columns (own structure), the barandal with its posts, the accesses (gates and
    /// ladders as blocks, stairs with their flights, treads, landings and the arrow «SUBE») and the two overall dimensions. The origin is the
    /// front-left corner of the floor; X runs along its length and Y along its width. The secondary beams are only counted, not drawn: in
    /// plan the panels cover them.
    /// </summary>
    public static class MezzaninePlan
    {
        /// <summary>A column of a floor with its own structure, in plan: 6" x 6" with a diagonal, centered on its point.</summary>
        public const string ColumnBlock = "MEZZANINE_COLUMNA_PLANTA";

        public const double ColumnSide = 6.0;

        /// <summary>How far the dimension lines stand from what they measure (and from the accesses outside the edge).</summary>
        public const double DimensionGap = 24.0;

        /// <summary>The definition of the column, with its provisional geometry.</summary>
        public static AccessBlockDefinition ColumnDefinition { get; } = new AccessBlockDefinition(ColumnBlock,
            "Columna del mezzanine de estructura propia (planta), 6\" x 6\" con una diagonal, al centro de la columna.",
            new[]
            {
                AccessCurve.Box(AccessSketchRole.Structure, -ColumnSide / 2, -ColumnSide / 2, ColumnSide / 2, ColumnSide / 2),
                AccessCurve.Line(AccessSketchRole.Structure, new AccessPoint(-ColumnSide / 2, -ColumnSide / 2), new AccessPoint(ColumnSide / 2, ColumnSide / 2)),
            });

        /// <summary>The height of the texts of a floor: a thirtieth of its shorter side, between 4" and 18".</summary>
        public static double TextHeight(MezzanineFloor floor) => Math.Clamp(Math.Min(floor.Length, floor.Width) / 30.0, 4.0, 18.0);

        /// <summary>The plan of the layout; null without a layout.</summary>
        public static AccessSketch Build(MezzanineLayout layout)
        {
            if (layout == null) return null;
            var floor = layout.Floor;
            var curves = new List<AccessCurve>();
            var texts = new List<AccessText>();
            var blocks = new List<AccessBlockPlacement>();
            var h = TextHeight(floor);

            curves.Add(AccessCurve.Box(AccessSketchRole.Outline, 0, 0, floor.Length, floor.Width));
            foreach (var x in layout.Deck.JointsX) curves.Add(AccessCurve.Line(AccessSketchRole.Joint, new AccessPoint(x, 0), new AccessPoint(x, floor.Width)));
            foreach (var y in layout.Deck.JointsY) curves.Add(AccessCurve.Line(AccessSketchRole.Joint, new AccessPoint(0, y), new AccessPoint(floor.Length, y)));

            if (layout.Structure is MezzanineStructure structure)
            {
                foreach (var y in structure.ColumnYs)
                    curves.Add(AccessCurve.Line(AccessSketchRole.Structure, new AccessPoint(0, y), new AccessPoint(floor.Length, y)));
                foreach (var x in structure.ColumnXs)
                    foreach (var y in structure.ColumnYs)
                        blocks.Add(new AccessBlockPlacement(ColumnBlock, new AccessPoint(x, y)));
            }

            foreach (var guardrail in layout.Guardrails)
                foreach (var segment in guardrail.Run.Segments)
                    curves.Add(AccessCurve.Line(AccessSketchRole.Guardrail, guardrail.Line.At(segment.Start), guardrail.Line.At(segment.End)));
            foreach (var post in layout.Posts) blocks.Add(new AccessBlockPlacement(AccessBlocks.GuardrailPost, post));

            var outside = MezzanineText.Sides.ToDictionary(s => s, _ => 0.0);
            foreach (var placed in layout.Accesses)
            {
                var access = placed.Access;
                switch (access.Type)
                {
                    case MezzanineAccessType.PalletGate:
                        blocks.Add(OnEdge(AccessBlocks.PalletGate, placed, access.Width / AccessBlocks.PalletGateNominal));
                        break;
                    case MezzanineAccessType.Ladder:
                        blocks.Add(OnEdge(AccessBlocks.Ladder, placed, access.Width / AccessBlocks.LadderNominal));
                        outside[access.Side] = Math.Max(outside[access.Side], 24.0);
                        break;
                    case MezzanineAccessType.Stair when placed.Stair != null:
                        outside[access.Side] = Math.Max(outside[access.Side], AddStair(curves, texts, placed, h));
                        break;
                    case MezzanineAccessType.Opening:
                        texts.Add(new AccessText(placed.Edge.At(access.Offset + access.Width / 2, h * 1.5), h * 0.8, "HUECO", AccessTextAlign.Center));
                        break;
                }
            }

            // The name, the height of the walking surface and the floor, in the middle.
            var middle = new AccessPoint(floor.Length / 2, floor.Width / 2);
            var title = string.IsNullOrWhiteSpace(floor.Name) ? "MEZZANINE" : floor.Name.Trim();
            texts.Add(new AccessText(middle.Plus(0, h * 1.6), h * 1.2, title, AccessTextAlign.Center));
            texts.Add(new AccessText(middle, h, "NPT +" + AccessNumbers.Inches(floor.Elevation) + " (" + AccessNumbers.Metres(floor.Elevation) + ")", AccessTextAlign.Center));
            texts.Add(new AccessText(middle.Plus(0, -h * 1.6), h * 0.8, MezzanineText.Deck(floor.Deck) + ", " + MezzanineText.Support(floor.Support).ToLowerInvariant(),
                AccessTextAlign.Center));

            // The two overall dimensions: the length under the front, the width left of the left side, beyond what stands outside.
            var below = -(outside[MezzanineSide.Front] + DimensionGap);
            AddDimension(curves, texts, new AccessPoint(0, below), new AccessPoint(floor.Length, below), h, rotation: 0);
            var left = -(outside[MezzanineSide.Left] + DimensionGap);
            AddDimension(curves, texts, new AccessPoint(left, 0), new AccessPoint(left, floor.Width), h, rotation: 90);

            var definitions = AccessBlocks.All.Concat(new[] { ColumnDefinition })
                .Where(d => blocks.Any(b => string.Equals(b.BlockName, d.Name, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            return new AccessSketch(title, curves, texts, blocks, definitions);
        }

        /// <summary>
        /// A block of an edge (gate, ladder) on its opening: its X along the edge and its +Y into the floor, so it turns 0°, 90°, 180° or
        /// 270° as it walks the edge counterclockwise (front, right, back, left), and starts at the end of the opening it meets first.
        /// </summary>
        public static AccessBlockPlacement OnEdge(string block, MezzaninePlacedAccess placed, double scaleX)
        {
            var access = placed.Access;
            return access.Side switch
            {
                MezzanineSide.Front => new AccessBlockPlacement(block, placed.Edge.At(access.Offset), 0, scaleX),
                MezzanineSide.Right => new AccessBlockPlacement(block, placed.Edge.At(access.Offset), 90, scaleX),
                MezzanineSide.Back => new AccessBlockPlacement(block, placed.Edge.At(access.Offset + access.Width), 180, scaleX),
                _ => new AccessBlockPlacement(block, placed.Edge.At(access.Offset + access.Width), 270, scaleX),
            };
        }

        // The stair outside the edge: from the edge out, the top flight, a landing, the next flight down... Each flight is a box with a line
        // between two treads; the arrow runs up the middle to the edge, with «SUBE» and the steps beyond its foot. Returns how far out the
        // stair and its notes reach, so the overall dimensions stand beyond them.
        private static double AddStair(List<AccessCurve> curves, List<AccessText> texts, MezzaninePlacedAccess placed, double h)
        {
            var stair = placed.Stair;
            var edge = placed.Edge;
            var a = placed.Access.Offset;
            var b = a + placed.Access.Width;
            AccessPoint At(double along, double outward) => edge.At(along, -outward);
            AccessCurve Box(double from, double to) =>
                new AccessCurve(AccessSketchRole.Access, new[] { At(a, from), At(b, from), At(b, to), At(a, to) }, true);

            var d = 0.0;
            for (var i = stair.Flights.Count - 1; i >= 0; i--)
            {
                var flight = stair.Flights[i];
                curves.Add(Box(d, d + flight.Run));
                for (var k = 1; k < flight.Treads; k++)
                    curves.Add(AccessCurve.Line(AccessSketchRole.Access, At(a, d + k * stair.Spec.Tread), At(b, d + k * stair.Spec.Tread)));
                d += flight.Run;
                if (i > 0)
                {
                    curves.Add(Box(d, d + stair.LandingDepth));
                    d += stair.LandingDepth;
                }
            }

            var middle = (a + b) / 2;
            var head = Math.Min(placed.Access.Width / 4, 6.0);
            var tip = At(middle, Math.Min(stair.Spec.Tread / 2, d));
            var foot = At(middle, Math.Max(0, d - stair.Spec.Tread / 2));
            curves.Add(AccessCurve.Line(AccessSketchRole.Arrow, foot, tip));
            curves.Add(new AccessCurve(AccessSketchRole.Arrow, new[] { At(middle - head, Math.Min(stair.Spec.Tread / 2, d) + head), tip, At(middle + head, Math.Min(stair.Spec.Tread / 2, d) + head) }, false));
            var up = new AccessText(default, h * 0.8, "SUBE", AccessTextAlign.Center);
            var steps = new AccessText(default, h * 0.7,
                stair.Risers + " P x " + AccessNumbers.Inches(stair.Riser) + ", H " + AccessNumbers.Inches(stair.Spec.Tread), AccessTextAlign.Center);
            var side = placed.Access.Side;
            if (side == MezzanineSide.Front || side == MezzanineSide.Back)
            {
                // Beyond the foot, one under the other, centered on the stair.
                texts.Add(up with { Position = At(middle, d + h) });
                texts.Add(steps with { Position = At(middle, d + h * 2.4) });
                return d + h * 2.4 + steps.Height / 2;
            }

            // On the left and the right the notes run across the stair: beside its foot, side by side along the edge, starting at the foot
            // and reading away from the floor, so they never cross the stair nor the dimension of the width.
            var away = side == MezzanineSide.Left ? AccessTextAlign.Right : AccessTextAlign.Left;
            texts.Add(up with { Position = At(middle + h * 0.6, d + h / 2), Align = away });
            texts.Add(steps with { Position = At(middle - h * 0.6, d + h / 2), Align = away });
            return d + h / 2 + Math.Max(Width(up), Width(steps));
        }

        // The width of a text as the sketch estimates it (AccessSketch.Bounds).
        private static double Width(AccessText text) => text.Height * 0.8 * (text.Text?.Length ?? 0);

        // A dimension line with a tick at each end and its length (inches and metres) beside it.
        private static void AddDimension(List<AccessCurve> curves, List<AccessText> texts, AccessPoint from, AccessPoint to, double h, double rotation)
        {
            var length = Math.Sqrt((to.X - from.X) * (to.X - from.X) + (to.Y - from.Y) * (to.Y - from.Y));
            if (!(length > 0)) return;
            var ux = (to.X - from.X) / length;
            var uy = (to.Y - from.Y) / length;
            var tick = h * 0.5;
            curves.Add(AccessCurve.Line(AccessSketchRole.Dimension, from, to));
            foreach (var end in new[] { from, to })
                curves.Add(AccessCurve.Line(AccessSketchRole.Dimension, end.Plus(-uy * tick, ux * tick), end.Plus(uy * tick, -ux * tick)));
            var center = new AccessPoint((from.X + to.X) / 2 - uy * h, (from.Y + to.Y) / 2 + ux * h);
            texts.Add(new AccessText(center, h * 0.8, AccessNumbers.Inches(length) + " (" + AccessNumbers.Metres(length) + ")", AccessTextAlign.Center, rotation));
        }
    }
}
