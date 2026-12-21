using System.Collections.Generic;

namespace RackCad.Application.Bom
{
    /// <summary>Renders a <see cref="ConsolidatedBom"/> as a real <c>.xlsx</c>: "Por rack" (each rack's componentes + piezas,
    /// a native Excel table) and "Total del dibujo" (the drawing-wide grand total, by component).
    /// <para>"Por rack" quantities are for ONE copy of the rack, so "Cantidad total" = Cantidad × Copias, computed here and
    /// nowhere else. "Total del dibujo" gets no such column: <see cref="ConsolidatedBomBuilder"/> already multiplied it.</para>
    /// <para>With calculated items (I-77) both tables have one more column at the end, «Calculadas»: how many of «Cantidad» come from them.</para>
    /// <para>With a rack that has parts (a picking tower, I-79 Lote 14) "Por rack" has «Parte» at the very end (a rack of another system says its
    /// system), "Resumen" filters by it too, and the sheet "Por parte" is the total of the drawing part by part, for the client.</para>
    /// <para>"Resumen" is a native PivotTable over that table. It opens with no filter selected, so a row can add a component
    /// and its own pieces when they share description and length; the sheet warns about it and nothing is hidden or merged.</para></summary>
    public static class ConsolidatedBomXlsxExporter
    {
        /// <summary>Stable name of the detail table in every exported workbook.</summary>
        public const string DetailTableName = "RackCadBOM";

        /// <summary>Stable name of the summary PivotTable.</summary>
        public const string SummaryPivotName = "ResumenBOM";

        /// <summary>The name of the sheet of the total part by part (I-79 Lote 14), only when some rack has parts.</summary>
        public const string PartsSheetName = "Por parte";

        public static byte[] ToXlsx(ConsolidatedBom consolidated)
        {
            var parts = consolidated?.HasParts == true;
            var sheets = new List<XlsxSheet>
            {
                new XlsxSheet("Por rack", PerRackRows(consolidated), new XlsxTableDefinition(DetailTableName)),
                new XlsxSheet("Total del dibujo", GrandTotalRows(consolidated)),
            };
            if (parts) sheets.Add(new XlsxSheet(PartsSheetName, PartRows(consolidated)));
            sheets.Add(new XlsxSheet("Resumen", SummaryPivot(parts)));
            return XlsxWriter.Build(sheets);
        }

        private static XlsxPivotDefinition SummaryPivot(bool parts)
            => new XlsxPivotDefinition(
                SummaryPivotName,
                DetailTableName,
                parts ? new[] { "Rack", "Parte", "Nivel" } : new[] { "Rack", "Nivel" },
                new[] { "Descripcion", "Longitud (in)" },
                "Cantidad total",
                "Suma de Cantidad total",
                "Descripcion / Longitud",
                "Total general",
                "(Todas)",
                new[]
                {
                    XlsxCell.Str("Atención: con Nivel en (Todas) la suma no representa necesariamente un total físico.", bold: true),
                    XlsxCell.Str("Pueden coexistir componentes y piezas relacionadas; usa el filtro Nivel para verlos por separado."),
                    XlsxCell.Str("Las camas de Dinámico y Push Back solo aparecen como Componente. Si los filtros salen vacíos, usa Datos > Actualizar todo.")
                });

        private static List<IReadOnlyList<XlsxCell>> PerRackRows(ConsolidatedBom consolidated)
        {
            var marks = consolidated?.HasCalculated == true;
            var parts = consolidated?.HasParts == true;
            var rows = new List<IReadOnlyList<XlsxCell>>
            {
                BomXlsxExporter.Header(BomXlsxExporter.Parted(parts,
                    BomXlsxExporter.Marked(marks, "Rack", "Tipo", "Copias", "Nivel", "Categoria", "Perfil", "Descripcion", "Longitud (in)", "Cantidad", "Cantidad total")))
            };

            if (consolidated == null)
            {
                return rows;
            }

            foreach (var rack in consolidated.Racks)
            {
                if (rack?.Bom == null)
                {
                    continue;
                }

                var copies = rack.Copies < 1 ? 1 : rack.Copies;
                if (rack.Bom.IsComponentBased)
                {
                    foreach (var component in rack.Bom.Components)
                    {
                        var part = parts ? ConsolidatedBom.PartOf(rack, component) : null;
                        rows.Add(BomXlsxExporter.WithPart(Row(rack.Name, rack.Kind, copies, "Componente", component.Category, component.ProfileId, component.Description, component.Length,
                            component.Quantity, marks ? component.Calculated : (int?)null), part));
                        foreach (var piece in component.Pieces)
                        {
                            rows.Add(BomXlsxExporter.WithPart(Row(rack.Name, rack.Kind, copies, "Pieza", piece.Category, piece.ProfileId, piece.Description, piece.Length,
                                piece.Quantity * component.Quantity, marks ? piece.Quantity * component.Calculated : (int?)null), part));
                        }
                    }
                }
                else
                {
                    var part = parts ? ConsolidatedBom.PartOf(rack, null) : null;
                    foreach (var line in rack.Bom.Lines)
                    {
                        rows.Add(BomXlsxExporter.WithPart(Row(rack.Name, rack.Kind, copies, "Pieza", line.Category, line.ProfileId, line.Description, line.Length, line.Quantity,
                            marks ? line.Calculated : (int?)null), part));
                    }
                }
            }

            return rows;
        }

        private static List<IReadOnlyList<XlsxCell>> GrandTotalRows(ConsolidatedBom consolidated)
        {
            var marks = consolidated?.HasCalculated == true;
            var rows = new List<IReadOnlyList<XlsxCell>>
            {
                BomXlsxExporter.Header(BomXlsxExporter.Marked(marks, "Nivel", "Categoria", "Perfil", "Descripcion", "Longitud (in)", "Cantidad"))
            };

            if (consolidated?.GrandTotal == null)
            {
                return rows;
            }

            foreach (var component in consolidated.GrandTotal.Components)
            {
                rows.Add(BomXlsxExporter.Row("Componente", component.Category, component.ProfileId, component.Description, component.Length, component.Quantity,
                    marks ? component.Calculated : (int?)null));
                foreach (var piece in component.Pieces)
                {
                    rows.Add(BomXlsxExporter.Row("Pieza", piece.Category, piece.ProfileId, piece.Description, piece.Length, piece.Quantity * component.Quantity,
                        marks ? piece.Quantity * component.Calculated : (int?)null));
                }
            }

            return rows;
        }

        // I-79 Lote 14: the total of the drawing part by part, each as the sheet "Total del dibujo" lists the whole one.
        private static List<IReadOnlyList<XlsxCell>> PartRows(ConsolidatedBom consolidated)
        {
            var marks = consolidated?.HasCalculated == true;
            var rows = new List<IReadOnlyList<XlsxCell>>
            {
                BomXlsxExporter.Header(BomXlsxExporter.Marked(marks, "Parte", "Nivel", "Categoria", "Perfil", "Descripcion", "Longitud (in)", "Cantidad"))
            };
            foreach (var part in consolidated?.Parts ?? new List<string>())
            {
                foreach (var component in ConsolidatedBomBuilder.OfPart(consolidated, part).GrandTotal.Components)
                {
                    rows.Add(PartRow(part, BomXlsxExporter.Row("Componente", component.Category, component.ProfileId, component.Description, component.Length, component.Quantity,
                        marks ? component.Calculated : (int?)null)));
                    foreach (var piece in component.Pieces)
                    {
                        rows.Add(PartRow(part, BomXlsxExporter.Row("Pieza", piece.Category, piece.ProfileId, piece.Description, piece.Length, piece.Quantity * component.Quantity,
                            marks ? piece.Quantity * component.Calculated : (int?)null)));
                    }
                }
            }

            return rows;
        }

        private static IReadOnlyList<XlsxCell> PartRow(string part, IReadOnlyList<XlsxCell> row)
        {
            var cells = new List<XlsxCell> { XlsxCell.Str(part) };
            cells.AddRange(row);
            return cells;
        }

        private static IReadOnlyList<XlsxCell> Row(string rack, string kind, int copies, string level, string category, string profileId, string description, double length, int quantity, int? calculated)
        {
            var cells = new List<XlsxCell>
            {
                XlsxCell.Str(rack),
                XlsxCell.Str(kind),
                XlsxCell.Num(copies),
                XlsxCell.Str(level),
                XlsxCell.Str(category),
                XlsxCell.Str(profileId),
                XlsxCell.Str(description),
                XlsxCell.Num(length),
                XlsxCell.Num(quantity),
                XlsxCell.Num((long)quantity * copies)
            };
            if (calculated.HasValue) cells.Add(XlsxCell.Num(calculated.Value));
            return cells;
        }
    }
}
