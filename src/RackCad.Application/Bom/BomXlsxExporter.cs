using System.Collections.Generic;

namespace RackCad.Application.Bom
{
    /// <summary>Renders a <see cref="BillOfMaterials"/> as a real <c>.xlsx</c> (one sheet, written as a native Excel table with filters,
    /// I-83 H82; no PivotTable). A component BOM exports two
    /// levels (a "Componente" row per component, then its "Pieza" rows with TOTAL quantities = per-unit × component qty);
    /// a flat/piece BOM keeps the classic single-level columns. Same data as <see cref="BomCsvExporter"/>, in Excel,
    /// with the same «Calculadas» when there are calculated items (I-77).</summary>
    public static class BomXlsxExporter
    {
        /// <summary>Stable name of the native table of the sheet (I-83, H82). Distinct from the consolidated one, so both can be told apart.</summary>
        public const string TableName = "RackCadBOMRack";

        public static byte[] ToXlsx(BillOfMaterials bom)
            => XlsxWriter.Build(new[] { new XlsxSheet("Lista de materiales", Rows(bom), new XlsxTableDefinition(TableName)) });

        /// <summary>The BOM sheet rows (header + data), reused by the consolidated exporter's per-rack blocks.</summary>
        internal static List<IReadOnlyList<XlsxCell>> Rows(BillOfMaterials bom)
        {
            var rows = new List<IReadOnlyList<XlsxCell>>();

            if (bom != null && bom.IsComponentBased)
            {
                var marks = bom.HasCalculated;
                rows.Add(Header(Marked(marks, "Nivel", "Categoria", "Perfil", "Descripcion", "Longitud (in)", "Cantidad")));
                foreach (var component in bom.Components)
                {
                    rows.Add(Row("Componente", component.Category, component.ProfileId, component.Description, component.Length, component.Quantity,
                        marks ? component.Calculated : (int?)null));
                    foreach (var piece in component.Pieces)
                    {
                        rows.Add(Row("Pieza", piece.Category, piece.ProfileId, piece.Description, piece.Length, piece.Quantity * component.Quantity,
                            marks ? piece.Quantity * component.Calculated : (int?)null));
                    }
                }

                return rows;
            }

            rows.Add(Header("Categoria", "Perfil", "Descripcion", "Longitud (in)", "Cantidad"));
            if (bom != null)
            {
                foreach (var line in bom.Lines)
                {
                    rows.Add(new List<XlsxCell>
                    {
                        XlsxCell.Str(line.Category),
                        XlsxCell.Str(line.ProfileId),
                        XlsxCell.Str(line.Description),
                        XlsxCell.Num(line.Length),
                        XlsxCell.Num(line.Quantity)
                    });
                }
            }

            return rows;
        }

        internal static IReadOnlyList<XlsxCell> Header(params string[] titles)
        {
            var cells = new List<XlsxCell>(titles.Length);
            foreach (var title in titles) cells.Add(XlsxCell.Str(title, bold: true));
            return cells;
        }

        /// <summary>The titles, with «Calculadas» at the end when the BOM has calculated items (I-77): with none, the file is the one of always.</summary>
        internal static string[] Marked(bool marks, params string[] titles)
        {
            if (!marks) return titles;
            var all = new List<string>(titles) { "Calculadas" };
            return all.ToArray();
        }

        /// <summary>A row of two levels, with how many of its quantity are calculated when the table says it.</summary>
        internal static IReadOnlyList<XlsxCell> Row(string level, string category, string profileId, string description, double length, int quantity, int? calculated)
        {
            var cells = new List<XlsxCell>
            {
                XlsxCell.Str(level),
                XlsxCell.Str(category),
                XlsxCell.Str(profileId),
                XlsxCell.Str(description),
                XlsxCell.Num(length),
                XlsxCell.Num(quantity)
            };
            if (calculated.HasValue) cells.Add(XlsxCell.Num(calculated.Value));
            return cells;
        }
    }
}
