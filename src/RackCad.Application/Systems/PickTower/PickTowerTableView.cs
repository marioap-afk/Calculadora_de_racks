using System;
using System.Collections.Generic;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 2, decision D-15): the table of positions of the tower, as the requests for quotation count them but with no price and no
    /// pallet: a row per level and side with a lane (a level with no lane gets one row that says so), then a row per type of lane and the
    /// total of the tower. <see cref="Rows"/> are its texts, the same the drawing writes.
    /// </summary>
    public static class PickTowerTableBuilder
    {
        public const string Caption = "Tabla de posiciones";

        /// <summary>The heads of the columns.</summary>
        public static IReadOnlyList<string> Heads { get; } = new[] { "Nivel", "Elevación", "Lado", "Tipo", "Frentes", "Fondo", "Total" };

        /// <summary>The height of a row (inches): two and a half texts.</summary>
        public const double RowHeight = PickTowerSchematicBuilder.TextHeight * 2.5;

        /// <summary>The room at each side of the text of a cell (inches).</summary>
        public const double CellPadding = 6;

        /// <summary>
        /// The width of a character in a cell, in text heights (review of Lote 2): a whole height, the width of the capitals of txt.shx, the font
        /// of the style «Standard», and wider than the 0.8 the other views estimate; the texts of the table take the current style of the
        /// drawing, so their cells are sized for the widest usual font.
        /// </summary>
        public const double CharWidth = 1.0;

        /// <summary>The width the text of a cell may take: its characters at <see cref="CharWidth"/>.</summary>
        public static double TextWidth(string text, double height) => (text?.Length ?? 0) * height * CharWidth;

        /// <summary>The rows of the table under its heads: per level and side, then per type and the total of the tower.</summary>
        public static IReadOnlyList<IReadOnlyList<string>> Rows(PickTowerSection section)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));
            var count = PickTowerCount.Of(section);
            var fronts = PickTowerNumbers.Count(count.Fronts);
            var rows = new List<IReadOnlyList<string>>();
            foreach (var level in count.Levels)
            {
                var number = "N" + level.Number;
                var elevation = PickTowerNumbers.Inches(level.Level.Elevation);
                if (level.Left > 0)
                    rows.Add(new[] { number, elevation, "Izquierda", PickTowerNumbers.LaneTypeText(level.Level.Left.Type), fronts, Plain(level.Left), Plain((long)level.Left * count.Fronts) });
                if (level.Right > 0)
                    rows.Add(new[] { number, elevation, "Derecha", PickTowerNumbers.LaneTypeText(level.Level.Right.Type), fronts, Plain(level.Right), Plain((long)level.Right * count.Fronts) });
                if (level.Left <= 0 && level.Right <= 0)
                    rows.Add(new[] { number, elevation, "—", "Sin carriles", fronts, "0", "0" });
            }

            foreach (var type in count.ByType)
                rows.Add(new[] { "Total", string.Empty, string.Empty, PickTowerNumbers.LaneTypeText(type.Type), string.Empty, string.Empty, Plain(type.Total) });
            rows.Add(new[] { "Total", string.Empty, string.Empty, "Toda la torre", string.Empty, string.Empty, Plain(count.Total) });
            return rows;
        }

        /// <summary>The table of a valid section: its grid, a text centered in each cell, and the title above.</summary>
        public static PickTowerSchematic Build(PickTowerSection section)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));
            if (!PickTowerRules.IsValid(section)) throw new ArgumentException("El corte tiene errores: no se dibuja.", nameof(section));

            var count = PickTowerCount.Of(section);
            var textHeight = PickTowerSchematicBuilder.TextHeight;
            var all = new List<IReadOnlyList<string>> { Heads };
            all.AddRange(Rows(section));

            // Each column as wide as its widest text, with its padding.
            var widths = new double[Heads.Count];
            foreach (var row in all)
                for (var c = 0; c < widths.Length; c++)
                {
                    widths[c] = Math.Max(widths[c], TextWidth(row[c], textHeight) + 2 * CellPadding);
                }

            var edges = new double[widths.Length + 1];
            for (var c = 0; c < widths.Length; c++) edges[c + 1] = edges[c] + widths[c];
            var width = edges[edges.Length - 1];
            var height = all.Count * RowHeight;

            var curves = new List<PickTowerCurve>();
            var texts = new List<PickTowerText>();
            for (var r = 0; r <= all.Count; r++)
                curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Table, 0, height - r * RowHeight, width, height - r * RowHeight));
            foreach (var x in edges)
                curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Table, x, 0, x, height));

            for (var r = 0; r < all.Count; r++)
            {
                var y = height - (r + 0.5) * RowHeight;
                for (var c = 0; c < widths.Length; c++)
                {
                    var text = all[r][c];
                    if (string.IsNullOrEmpty(text)) continue;
                    texts.Add(new PickTowerText(new PickTowerPoint((edges[c] + edges[c + 1]) / 2, y), textHeight, text, PickTowerTextAlign.Center));
                }
            }

            var title = PickTowerSchematicBuilder.NameOf(section) + ": posiciones por nivel · " + PickTowerNumbers.Count(count.Total) + " "
                        + (count.Total == 1 ? "posición" : "posiciones");
            texts.Add(new PickTowerText(new PickTowerPoint(width / 2, height + 18), PickTowerSchematicBuilder.TitleHeight, title, PickTowerTextAlign.Center));

            return new PickTowerSchematic(section, count, title, curves, texts) { View = PickTowerViewKind.Table, Caption = Caption };
        }

        private static string Plain(long value) => PickTowerNumbers.Count(value);
    }
}
