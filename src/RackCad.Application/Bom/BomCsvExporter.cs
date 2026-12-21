using System.Globalization;
using System.Text;

namespace RackCad.Application.Bom
{
    /// <summary>Renders a <see cref="BillOfMaterials"/> as RFC-4180 CSV (InvariantCulture numbers). A component BOM
    /// exports two levels (a "Componente" row per component, then its "Pieza" rows with TOTAL quantities = per-unit ×
    /// component qty); a flat/piece BOM keeps the classic single-level columns. A BOM with calculated items (I-77) has
    /// one more column at the end, «Calculadas»: how many of «Cantidad» come from them. A BOM with parts (I-79 Lote 14) has «Parte» at the very end.</summary>
    public static class BomCsvExporter
    {
        // RFC-4180 mandates CRLF; use it explicitly for header AND rows (AppendLine is OS-dependent).
        private const string NewLine = "\r\n";

        public static string ToCsv(BillOfMaterials bom)
        {
            var builder = new StringBuilder();

            if (bom != null && bom.IsComponentBased)
            {
                var marks = bom.HasCalculated;
                var parts = bom.HasParts;
                builder.Append("Nivel,Categoria,Perfil,Descripcion,Longitud_in,Cantidad").Append(marks ? ",Calculadas" : string.Empty).Append(parts ? ",Parte" : string.Empty)
                    .Append(NewLine);
                foreach (var component in bom.Components)
                {
                    var part = parts ? bom.PartOf(component) : null;
                    AppendRow(builder, "Componente", component.Category, component.ProfileId, component.Description, component.Length, component.Quantity, marks ? component.Calculated : (int?)null,
                        part);
                    foreach (var piece in component.Pieces)
                    {
                        AppendRow(builder, "Pieza", piece.Category, piece.ProfileId, piece.Description, piece.Length, piece.Quantity * component.Quantity,
                            marks ? piece.Quantity * component.Calculated : (int?)null, part);
                    }
                }

                return builder.ToString();
            }

            builder.Append("Categoria,Perfil,Descripcion,Longitud_in,Cantidad").Append(NewLine);
            if (bom != null)
            {
                foreach (var line in bom.Lines)
                {
                    builder.Append(Escape(line.Category)).Append(',')
                        .Append(Escape(line.ProfileId)).Append(',')
                        .Append(Escape(line.Description)).Append(',')
                        .Append(line.Length.ToString("0.##", CultureInfo.InvariantCulture)).Append(',')
                        .Append(line.Quantity.ToString(CultureInfo.InvariantCulture))
                        .Append(NewLine);
                }
            }

            return builder.ToString();
        }

        private static void AppendRow(StringBuilder builder, string level, string category, string profileId, string description, double length, int quantity, int? calculated,
            string part)
        {
            builder.Append(Escape(level)).Append(',')
                .Append(Escape(category)).Append(',')
                .Append(Escape(profileId)).Append(',')
                .Append(Escape(description)).Append(',')
                .Append(length.ToString("0.##", CultureInfo.InvariantCulture)).Append(',')
                .Append(quantity.ToString(CultureInfo.InvariantCulture))
                .Append(calculated.HasValue ? "," + calculated.Value.ToString(CultureInfo.InvariantCulture) : string.Empty)
                .Append(part != null ? "," + Escape(part) : string.Empty)
                .Append(NewLine);
        }

        private static string Escape(string value)
        {
            value ??= string.Empty;

            if (value.IndexOf(',') < 0 && value.IndexOf('"') < 0 && value.IndexOf('\n') < 0 && value.IndexOf('\r') < 0)
            {
                return value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
