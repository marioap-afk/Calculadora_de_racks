using System;
using System.Collections.Generic;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 1): what a curve of a schematic is. The structure (floor, posts, beam, beds and pallets) goes to layer 0 «por bloque»; the
    /// arrows of the flow and the dimension lines are annotation (decision D-08). Lote 2 appends <see cref="Outline"/> (the edges of the tower
    /// and of its blocks in a plan: structure) and <see cref="Table"/> (the lines of the table of positions: annotation).
    /// </summary>
    public enum PickTowerSchematicRole
    {
        Floor,
        Post,
        Beam,
        Bed,
        Pallet,
        Arrow,
        Dimension,
        Outline,
        Table,
    }

    /// <summary>
    /// I-79 (Lote 2): which view of the tower a schematic is: the lateral (the cross-section, Lote 1), the face of the left or right block seen
    /// from outside, the plan of one level, or the table of positions. Lote 3: the table of the pieces of the structure. Appended values only: the
    /// order is the one of the sheet.
    /// </summary>
    public enum PickTowerViewKind
    {
        Lateral,
        LeftFace,
        RightFace,
        Plan,
        Table,
        Pieces,
    }

    /// <summary>I-79 (Lote 1): where a text of the schematic hangs from its point: its left end, its middle or its right end.</summary>
    public enum PickTowerTextAlign
    {
        Left,
        Center,
        Right,
    }

    /// <summary>I-79 (Lote 1): a point of the schematic, in inches; X along the depth of the tower from its left face, Y up from the floor.</summary>
    public readonly record struct PickTowerPoint(double X, double Y);

    /// <summary>I-79 (Lote 1): one polyline of the schematic.</summary>
    public sealed record PickTowerCurve(PickTowerSchematicRole Role, IReadOnlyList<PickTowerPoint> Points, bool IsClosed);

    /// <summary>
    /// I-79 (Lote 1): one text of the schematic. <see cref="Position"/> is its alignment point: the text is centered on it vertically and
    /// hangs from it as <see cref="Align"/> says.
    /// </summary>
    public sealed record PickTowerText(PickTowerPoint Position, double Height, string Text, PickTowerTextAlign Align);

    /// <summary>
    /// I-79 (Lote 1): one view of a tower as a schematic: the polylines and texts the preview of the page draws and AutoCAD inserts, the very
    /// same object (as the plan of «Perfil estructural»). <see cref="Section"/> is the cross-section it was built from; the door checks that
    /// the two travel together.
    ///
    /// Lote 2: <see cref="View"/> says which view it is, <see cref="Level"/> the number of the level of a plan (0 otherwise) and
    /// <see cref="Caption"/> its name in the list of the preview. Each view has its own coordinates, Y up; the floor of the elevations is Y = 0.
    /// </summary>
    public sealed record PickTowerSchematic(
        PickTowerSection Section,
        PickTowerCount Count,
        string Title,
        IReadOnlyList<PickTowerCurve> Curves,
        IReadOnlyList<PickTowerText> Texts)
    {
        /// <summary>Which view of the tower this is (Lote 2); the lateral by default.</summary>
        public PickTowerViewKind View { get; init; } = PickTowerViewKind.Lateral;

        /// <summary>The number of the level of a plan, 1 at the floor; 0 for the other views.</summary>
        public int Level { get; init; }

        /// <summary>The name of the view in the list of the preview: «Lateral (corte)», «Cara izquierda», «Planta del nivel 1»…</summary>
        public string Caption { get; init; } = PickTowerSchematicBuilder.LateralCaption;

        /// <summary>
        /// Lote 3: the pieces of the structure the view places as blocks (the lateral: headers, separators, posts, beam), each at its corner;
        /// never null. The preview draws their provisional geometry; AutoCAD draws the block of their name.
        /// </summary>
        public IReadOnlyList<PickTowerPiece> Pieces { get; init; } = Array.Empty<PickTowerPiece>();

        /// <summary>The pieces, never null.</summary>
        public IReadOnlyList<PickTowerPiece> PiecesOrEmpty => Pieces ?? Array.Empty<PickTowerPiece>();

        /// <summary>
        /// What the name of the block of this view adds to the name of the tower (<c>RACKCAD_TORRE_&lt;nombre&gt;</c>): nothing for the lateral,
        /// so its block keeps the name of Lote 1; «_CARA_IZQUIERDA», «_CARA_DERECHA», «_PLANTA_N1»… and «_POSICIONES» for the others.
        /// </summary>
        public string BlockSuffix => View switch
        {
            PickTowerViewKind.LeftFace => "_CARA_IZQUIERDA",
            PickTowerViewKind.RightFace => "_CARA_DERECHA",
            PickTowerViewKind.Plan => "_PLANTA_N" + Level.ToString(System.Globalization.CultureInfo.InvariantCulture),
            PickTowerViewKind.Table => "_POSICIONES",
            PickTowerViewKind.Pieces => "_ESTRUCTURA",
            _ => string.Empty,
        };

        /// <summary>
        /// The box that holds every curve and every text (a text's width estimated from its length), so a preview can fit it: min X, min Y,
        /// max X, max Y.
        /// </summary>
        public (double MinX, double MinY, double MaxX, double MaxY) Bounds()
        {
            double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
            void Take(double x, double y)
            {
                minX = Math.Min(minX, x);
                minY = Math.Min(minY, y);
                maxX = Math.Max(maxX, x);
                maxY = Math.Max(maxY, y);
            }

            foreach (var curve in Curves)
                foreach (var point in curve.Points) Take(point.X, point.Y);

            foreach (var piece in PiecesOrEmpty)
            {
                Take(piece.Corner.X, piece.Corner.Y);
                Take(piece.Corner.X + piece.Width, piece.Corner.Y + piece.Height);
            }

            foreach (var text in Texts)
            {
                var width = EstimatedWidth(text);
                var left = text.Align == PickTowerTextAlign.Left ? text.Position.X
                    : text.Align == PickTowerTextAlign.Right ? text.Position.X - width
                    : text.Position.X - width / 2;
                Take(left, text.Position.Y - text.Height / 2);
                Take(left + width, text.Position.Y + text.Height / 2);
            }

            return minX > maxX ? (0, 0, 0, 0) : (minX, minY, maxX, maxY);
        }

        /// <summary>
        /// The width a text takes, estimated on the generous side (0.8 of its height per character): AutoCAD's fonts and the font of the preview
        /// both stay inside it, so the frame of the preview holds every text.
        /// </summary>
        public static double EstimatedWidth(PickTowerText text) => (text?.Text?.Length ?? 0) * (text?.Height ?? 0) * 0.8;
    }

    /// <summary>
    /// I-79 (Lote 1): builds the lateral schematic of a valid cross-section (no error of <see cref="PickTowerRules"/>): the floor, the posts at
    /// the two outer faces and at the two edges of the tunnel, the beam over the tunnel, and per level the bed and the pallets of each lane,
    /// with an arrow for the flow (one head for Dinámico and the picking cell, two for Push Back), the number of the level at its left and its
    /// count at the right; below, the depths of the blocks, the tunnel and the tower; above, the title with the total of positions.
    /// Lote 3: the posts and the beam are now the pieces of the structure (<see cref="PickTowerStructure"/>), placed as blocks.
    /// </summary>
    public static class PickTowerSchematicBuilder
    {
        /// <summary>The width of a post in the schematic (inches).</summary>
        public const double PostWidth = 3;

        /// <summary>The height of the texts (inches).</summary>
        public const double TextHeight = 6;

        /// <summary>The height of the title (inches).</summary>
        public const double TitleHeight = 9;

        /// <summary>The name of a tower with no name.</summary>
        public const string DefaultName = "Torre de picking";

        /// <summary>The name of the lateral in the list of the preview.</summary>
        public const string LateralCaption = "Lateral (corte)";

        /// <summary>The name of the tower as the titles say it: its name, or <see cref="DefaultName"/>.</summary>
        public static string NameOf(PickTowerSection section) =>
            string.IsNullOrWhiteSpace(section?.Name) ? DefaultName : section.Name.Trim();

        /// <summary>The height of the posts of the elevations: up to the beam of the tunnel or to the top of the load of the last level.</summary>
        public static double PostHeight(PickTowerSection section)
        {
            var levels = section.LevelsOrEmpty;
            var top = levels.Count == 0 ? null : levels[levels.Count - 1];
            return Math.Max(section.TunnelTop, top == null ? 0 : top.Elevation + section.LoadHeight);
        }

        /// <summary>The schematic of <paramref name="section"/>; it refuses a section with errors, since its lanes would not fit.</summary>
        public static PickTowerSchematic Build(PickTowerSection section)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));
            if (!PickTowerRules.IsValid(section)) throw new ArgumentException("El corte tiene errores: no se dibuja.", nameof(section));

            var count = PickTowerCount.Of(section);
            var curves = new List<PickTowerCurve>();
            var texts = new List<PickTowerText>();

            var left = section.LeftBlockDepth;
            var tunnel = section.TunnelWidth;
            var depth = section.TotalDepth;
            var levels = section.LevelsOrEmpty;
            var postHeight = PostHeight(section);

            // The floor, a little wider than the tower.
            curves.Add(Line(PickTowerSchematicRole.Floor, -24, 0, depth + 24, 0));

            // Lote 3 (decisions D-17, D-18): the structure of a line of headers, as blocks: the headers with their separators in each block, the
            // posts at the edges of the tunnel, its beam and the headers over it. They replace the plain posts and beam of Lote 1.
            var structure = PickTowerStructure.Of(section);

            // The tunnel.
            var tunnelMiddle = left + tunnel / 2;
            texts.Add(new PickTowerText(new PickTowerPoint(tunnelMiddle, section.TunnelClearHeight / 2 + TextHeight), TextHeight, "Túnel de picking",
                PickTowerTextAlign.Center));
            texts.Add(new PickTowerText(new PickTowerPoint(tunnelMiddle, section.TunnelClearHeight / 2 - TextHeight), TextHeight,
                "ancho " + PickTowerNumbers.Inches(tunnel) + " · libre " + PickTowerNumbers.Inches(section.TunnelClearHeight), PickTowerTextAlign.Center));

            // The levels.
            for (var i = 0; i < levels.Count; i++)
            {
                var level = levels[i];
                AddLane(curves, section, level, level.Left, fromLeft: true);
                AddLane(curves, section, level, level.Right, fromLeft: false);
                var middle = level.Elevation + section.LoadHeight / 2;
                texts.Add(new PickTowerText(new PickTowerPoint(-12, middle), TextHeight, "N" + (i + 1), PickTowerTextAlign.Right));
                texts.Add(new PickTowerText(new PickTowerPoint(depth + 24, middle), TextHeight, count.Levels[i].ShortText(section.Fronts), PickTowerTextAlign.Left));
            }

            AddDimensions(curves, texts, section);

            var title = NameOf(section) + ": corte esquemático · " + PickTowerNumbers.Count(count.Total) + " posiciones (" + PickTowerNumbers.Count(count.PerFront)
                        + " por frente × " + PickTowerNumbers.Count(section.Fronts) + " " + (section.Fronts == 1 ? "frente" : "frentes") + ")";
            texts.Add(new PickTowerText(new PickTowerPoint(depth / 2, postHeight + 18), TitleHeight, title, PickTowerTextAlign.Center));

            return new PickTowerSchematic(section, count, title, curves, texts) { Pieces = structure.Pieces };
        }

        // One lane: its bed, a box per pallet position and the arrow of its flow. The left lane starts at the left face and runs right; the
        // right lane starts at the right face and runs left.
        private static void AddLane(List<PickTowerCurve> curves, PickTowerSection section, PickTowerLevel level, PickTowerLane lane, bool fromLeft)
        {
            var length = PickTowerRules.LaneLength(level, lane);
            if (length <= 0) return;

            var depth = section.TotalDepth;
            var pitch = level.PositionDepth;
            var y = level.Elevation;
            var start = fromLeft ? 0 : depth;
            var end = fromLeft ? length : depth - length;
            curves.Add(Line(PickTowerSchematicRole.Bed, Math.Min(start, end), y, Math.Max(start, end), y));

            var margin = Math.Min(1, pitch * 0.1);
            for (var k = 0; k < lane.Positions; k++)
            {
                var cell = fromLeft ? k * pitch : depth - (k + 1) * pitch;
                curves.Add(Box(PickTowerSchematicRole.Pallet, cell + margin, y, cell + pitch - margin, y + section.LoadHeight));
            }

            // The arrow, at the middle of the load: from the loading face into the lane; Push Back goes in and out by the same face.
            var direction = fromLeft ? 1 : -1;
            var inset = Math.Min(6, length * 0.2);
            var from = start + direction * inset;
            var to = end - direction * inset;
            var middle = y + section.LoadHeight / 2;
            curves.Add(Line(PickTowerSchematicRole.Arrow, from, middle, to, middle));
            curves.Add(Head(to, middle, direction));
            if (lane.Type == PickTowerLaneType.PushBack) curves.Add(Head(from, middle, -direction));
        }

        // Below the floor: the depths of the two blocks and of the tunnel, then the depth of the tower. The plans of the levels share it.
        internal static void AddDimensions(List<PickTowerCurve> curves, List<PickTowerText> texts, PickTowerSection section)
        {
            var left = section.LeftBlockDepth;
            var tunnel = section.TunnelWidth;
            var right = section.RightBlockDepth;
            var depth = section.TotalDepth;

            curves.Add(Line(PickTowerSchematicRole.Dimension, 0, -12, depth, -12));
            foreach (var x in Distinct(new[] { 0, left, left + tunnel, depth }))
                curves.Add(Line(PickTowerSchematicRole.Dimension, x, -16, x, -8));
            if (left > 0) texts.Add(new PickTowerText(new PickTowerPoint(left / 2, -20), TextHeight, PickTowerNumbers.Inches(left), PickTowerTextAlign.Center));
            texts.Add(new PickTowerText(new PickTowerPoint(left + tunnel / 2, -20), TextHeight, PickTowerNumbers.Inches(tunnel), PickTowerTextAlign.Center));
            if (right > 0)
                texts.Add(new PickTowerText(new PickTowerPoint(left + tunnel + right / 2, -20), TextHeight, PickTowerNumbers.Inches(right), PickTowerTextAlign.Center));

            curves.Add(Line(PickTowerSchematicRole.Dimension, 0, -36, depth, -36));
            curves.Add(Line(PickTowerSchematicRole.Dimension, 0, -40, 0, -32));
            curves.Add(Line(PickTowerSchematicRole.Dimension, depth, -40, depth, -32));
            texts.Add(new PickTowerText(new PickTowerPoint(depth / 2, -44), TextHeight, "Fondo total " + PickTowerNumbers.Inches(depth), PickTowerTextAlign.Center));
        }

        private static IEnumerable<double> Distinct(IEnumerable<double> values) => PickTowerShapes.Distinct(values);

        private static PickTowerCurve Line(PickTowerSchematicRole role, double x0, double y0, double x1, double y1) => PickTowerShapes.Line(role, x0, y0, x1, y1);

        private static PickTowerCurve Box(PickTowerSchematicRole role, double x0, double y0, double x1, double y1) => PickTowerShapes.Box(role, x0, y0, x1, y1);

        private static PickTowerCurve Head(double x, double y, int direction) => PickTowerShapes.Head(x, y, direction);
    }

    /// <summary>
    /// I-79 (Lote 1, decision D-07): the cross-section the page starts with: a generic tower, with no data of any project, that shows how the
    /// page is filled. Two blocks of 196" beside a tunnel of 292" (87" clear, beam of 14"), 20 fronts, a load of 60" and four levels:
    /// Dinámico 4 + 4 on the floor, Push Back 6 + 6 on the second and third, and a Dinámico of 13 that crosses the tower on the fourth.
    /// </summary>
    public static class PickTowerExample
    {
        /// <summary>
        /// The name the page starts with. It only stands for the automatic name (I-79 Lote 4, review): a tower inserted with it is named
        /// «Torre N», the next free one, as a cabecera named like a template (<see cref="Persistence.RackLogicalNameAllocator.IsUnassigned"/>).
        /// </summary>
        public const string Name = "Torre 1";

        public static PickTowerSection Create() =>
            new PickTowerSection(
                Name,
                20,
                60,
                196,
                292,
                87,
                14,
                196,
                new[]
                {
                    new PickTowerLevel(6, 49, new PickTowerLane(PickTowerLaneType.Dynamic, 4), new PickTowerLane(PickTowerLaneType.Dynamic, 4)),
                    new PickTowerLevel(105, 49, new PickTowerLane(PickTowerLaneType.PushBack, 6), new PickTowerLane(PickTowerLaneType.PushBack, 6)),
                    new PickTowerLevel(175, 49, new PickTowerLane(PickTowerLaneType.PushBack, 6), new PickTowerLane(PickTowerLaneType.PushBack, 6)),
                    new PickTowerLevel(245, 49, new PickTowerLane(PickTowerLaneType.Dynamic, 13), PickTowerLane.Empty),
                });
    }
}
