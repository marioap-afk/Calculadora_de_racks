using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using RackCad.Application.Bom;
using Xunit;
using static RackCad.Tests.BomExcelTestKit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-83. H81: the grand total of the drawing joins only components that are the same commercial item (category, profile, description, length
    /// and recipe with the description of each piece), and still joins the ones that are. H82: the Excel of one rack is a native Excel table.
    /// </summary>
    public sealed class I83BomTotalAndRackTableTests
    {
        private static readonly BomLine Rodillo = Line("Rodillo", "R2", "Rodillo 2\"", 40, 22);

        // ------------------------------------------------------------------ H81: what is not the same item is not joined

        [Fact]
        public void H81_ComponentsWithDifferentProfileAreNotJoined()
        {
            var total = Drawing(
                Tree("S1", "Selectivo", 1, Comp("Larguero", "L-4", "Larguero 96", 96, 4, Line("Perfil", "PL", "Perfil larguero", 96, 1))),
                Tree("S2", "Selectivo", 1, Comp("Larguero", "L-5", "Larguero 96", 96, 6, Line("Perfil", "PL", "Perfil larguero", 96, 1))));

            Assert.Equal(new[] { ("L-4", 4), ("L-5", 6) }, total.GrandTotal.Components.Select(c => (c.ProfileId, c.Quantity)));
        }

        [Fact]
        public void H81_CamasOfDifferentBfrAreNotJoined()
        {
            var total = Drawing(
                Tree("Dinámico 1", "Dinámico", 2, Comp("Cama", "", "Cama · BFR 2\"", 144, 6)),
                Tree("Push Back 1", "Push Back", 1, Comp("Cama", "", "Cama · BFR 2.5\"", 144, 9)));

            Assert.Equal(new[] { ("Cama · BFR 2\"", 12), ("Cama · BFR 2.5\"", 9) }, total.GrandTotal.Components.Select(c => (c.Description, c.Quantity)));
            Assert.All(ConsolidatedBomBuilder.Provenance(total), p => Assert.False(p.JoinsDescriptions));
        }

        [Fact]
        public void H81_ComponentsWhosePiecesHaveDifferentDescriptionsAreNotJoined()
        {
            var total = Drawing(
                Tree("D1", "Dinámico", 1, Comp("Cama", "C", "Cama 144", 144, 2, Line("Rodillo", "R", "Rodillo con freno", 40, 1))),
                Tree("D2", "Dinámico", 1, Comp("Cama", "C", "Cama 144", 144, 3, Line("Rodillo", "R", "Rodillo sin freno", 40, 1))));

            Assert.Equal(2, total.GrandTotal.Components.Count);
        }

        [Fact]
        public void H81_LengthsThatDifferAreNotJoinedAndRoundingNoiseIs()
        {
            var total = Drawing(
                Tree("S1", "Selectivo", 1, Comp("Larguero", "L", "Larguero", 96, 1), Comp("Larguero", "L", "Larguero", 96.5, 1)),
                Tree("S2", "Selectivo", 1, Comp("Larguero", "L", "Larguero", 96.00001, 1)));

            Assert.Equal(new[] { (96.0, 2), (96.5, 1) }, total.GrandTotal.Components.Select(c => (c.Length, c.Quantity)));
        }

        // ------------------------------------------------------------------ H81: what is the same item is still joined, once per copy

        [Fact]
        public void H81_TheSameItemIsJoinedEvenWithItsPiecesInOtherOrderSplitOrWithSpacesAround()
        {
            var a = Line("Poste", "P", "Poste 132", 132, 2);
            var b = Line("Diagonal", "D", "Diagonal 40", 40, 4);
            var total = Drawing(
                Tree("S1", "Selectivo", 3, Comp("Cabecera", "CAB", "Cabecera 132", 132, 2, a, b)),
                Tree("S2", "Selectivo", 1, Comp("Cabecera", " CAB", "Cabecera 132 ", 132, 4, b, Line("Poste", "P", "Poste 132", 132, 1), Line("Poste", "P", "Poste 132", 132, 1))));

            var only = Assert.Single(total.GrandTotal.Components);
            Assert.Equal(2 * 3 + 4, only.Quantity);
            Assert.Equal("Cabecera 132", only.Description); // the first, as today
            Assert.Equal(10 * 2, total.GrandTotal.Lines.Single(l => l.Category == "Poste").Quantity);
            Assert.Equal(10 * 4, total.GrandTotal.Lines.Single(l => l.Category == "Diagonal").Quantity);
        }

        [Fact]
        public void H81_CaseAndInnerSpacingDoNotMakeAnotherItem()
        {
            // A drawn piece keeps the catalog label as it is; the same piece as an item has it collapsed (BomPieces.OneLine): one item.
            var total = Drawing(
                Tree("S1", "Selectivo", 2, Comp("Separador", "SEP", "Separador  de\nfondo", 12, 3, Line("Separador", "SEP", "Separador  de\nfondo", 12, 1))),
                Tree("S2", "Selectivo", 1, Comp("Separador", "sep", "SEPARADOR de fondo", 12, 4, Line("Separador", "sep", "separador de fondo", 12, 1))));

            var only = Assert.Single(total.GrandTotal.Components);
            Assert.Equal(3 * 2 + 4, only.Quantity);
            var provenance = Assert.Single(ConsolidatedBomBuilder.Provenance(total));
            Assert.Equal(2, provenance.Sources.Count);
            Assert.False(provenance.JoinsDescriptions); // the page must not say «son racks sueltos» of it
        }

        [Fact]
        public void H81_CopiesAreAppliedOnceAndCalculatedPiecesAddLikeTheQuantity()
        {
            var drawn = Comp("Larguero", "L", "Larguero 96", 96, 2, Line("Perfil", "PL", "Perfil", 96, 1));
            drawn.Calculated = 1;
            var other = Comp("Larguero", "L", "Larguero 96", 96, 4, Line("Perfil", "PL", "Perfil", 96, 1));
            var total = Drawing(Tree("S1", "Selectivo", 3, drawn), Tree("S2", "Selectivo", 1, other));

            var only = Assert.Single(total.GrandTotal.Components);
            Assert.Equal(2 * 3 + 4, only.Quantity);
            Assert.Equal(1 * 3, only.Calculated);

            var rows = Rows(Unzip(ConsolidatedBomXlsxExporter.ToXlsx(total))["xl/worksheets/sheet2.xml"]);
            Assert.Equal("Componente|Larguero|L|Larguero 96|96|10|3", string.Join("|", rows[1].Select(c => c.Raw)));
            Assert.Equal("Pieza|Perfil|PL|Perfil|96|10|3", string.Join("|", rows[2].Select(c => c.Raw)));
            Assert.All(rows.Skip(1), row => Assert.True(Col(row, "E").IsNumber && Col(row, "F").IsNumber));
        }

        [Fact]
        public void H81_LooseRacksWithTheSamePiecesAreStillOneItemUnderTheFirstName()
        {
            // Invariant 5: the name of a loose rack is not a commercial identity; the page keeps saying that the item joins names.
            var total = Drawing(Flat("Cama 1", "Cama", 2, Rodillo), Flat("Cama 2", "Cama", 3, Rodillo));

            var only = Assert.Single(total.GrandTotal.Components);
            Assert.Equal(("Cama 1", 5), (only.Description, only.Quantity));
            Assert.True(Assert.Single(ConsolidatedBomBuilder.Provenance(total)).JoinsDescriptions);
        }

        [Fact]
        public void H81_TheCsvTheExcelAndTheProvenanceSayTheSameItems()
        {
            var total = Drawing(
                Tree("Dinámico 1", "Dinámico", 2, Comp("Cama", "", "Cama · BFR 2\"", 144, 6, Rodillo)),
                Tree("Push Back 1", "Push Back", 1, Comp("Cama", "", "Cama · BFR 2.5\"", 144, 9, Rodillo)),
                Flat("Cama 1", "Cama", 4, Rodillo));

            var csv = ConsolidatedBomCsvExporter.ToCsv(total).Split("\r\n", StringSplitOptions.RemoveEmptyEntries)
                .Where(l => l.StartsWith("TOTAL DEL DIBUJO,", StringComparison.Ordinal) && l.Contains(",Componente,", StringComparison.Ordinal)).ToList();
            var excel = Rows(Unzip(ConsolidatedBomXlsxExporter.ToXlsx(total))["xl/worksheets/sheet2.xml"]).Skip(1).Where(r => Col(r, "A").Raw == "Componente").ToList();

            Assert.Equal(3, total.GrandTotal.Components.Count);
            Assert.Equal(3, csv.Count);
            Assert.Equal(3, excel.Count);
            Assert.Equal(3, ConsolidatedBomBuilder.Provenance(total).Count);
            Assert.Equal(new[] { 12.0, 9.0, 4.0 }, excel.Select(r => Col(r, "F").Number));
        }

        // ------------------------------------------------------------------ H82: the Excel of one rack is a native table

        [Fact]
        public void H82_TheRackSheetIsANativeTableWithFiltersOverAllItsRows()
        {
            var bom = new BillOfMaterials(new List<BomComponent>
            {
                Comp("Cabecera", "CAB", "Cabecera 132", 132, 4, Line("Poste", "P", "Poste 132", 132, 2), Line("Diagonal", "D", "Diagonal 40", 40, 4)),
                Comp("Larguero", "L", "Larguero 96", 96, 8, Line("Perfil", "PL", "Perfil", 96, 1)),
            });

            var table = Table(BomXlsxExporter.ToXlsx(bom), out var rows);

            Assert.Equal("A1:F6", table.Reference.Value);
            Assert.Equal(table.Reference.Value, table.AutoFilter.Reference.Value);
            Assert.Equal(BomXlsxExporter.TableName, table.Name.Value);
            Assert.Equal(rows[0].Select(c => c.Raw), table.TableColumns.Elements<DocumentFormat.OpenXml.Spreadsheet.TableColumn>().Select(c => c.Name.Value));
            Assert.Equal(new[] { "Nivel", "Categoria", "Perfil", "Descripcion", "Longitud (in)", "Cantidad" }, rows[0].Select(c => c.Raw));
            Assert.Equal(new[] { 4.0, 8, 16, 8, 8 }, rows.Skip(1).Select(r => Col(r, "F").Number));
            Assert.All(rows.Skip(1), r => Assert.True(Col(r, "E").IsNumber && Col(r, "F").IsNumber));
        }

        [Fact]
        public void H82_ARackWithNoRowsOrNoBomStillOpensAsATable()
        {
            foreach (var bom in new[] { null, new BillOfMaterials(new List<BomLine>()), new BillOfMaterials(new List<BomComponent>()) })
            {
                var table = Table(BomXlsxExporter.ToXlsx(bom), out var rows);
                Assert.Single(rows);
                Assert.Equal("A1:E2", table.Reference.Value);
            }
        }

        [Fact]
        public void H82_OneFlatRowWithAccentsKeepsItsTextAndItsNumbers()
        {
            var bom = new BillOfMaterials(new List<BomLine> { Line("Ménsula", "MÑ-1", "Ménsula «añadida» & <ñ>", 12.5, 3) });

            var table = Table(BomXlsxExporter.ToXlsx(bom), out var rows);

            Assert.Equal("A1:E2", table.Reference.Value);
            Assert.Equal(new[] { "Ménsula", "MÑ-1", "Ménsula «añadida» & <ñ>" }, rows[1].Take(3).Select(c => c.Raw));
            Assert.Equal((12.5, 3.0), (Col(rows[1], "D").Number, Col(rows[1], "E").Number));
        }

        [Fact]
        public void H82_ManyRowsWithCalculatedItemsHaveTheColumnInTheTable()
        {
            var components = Enumerable.Range(1, 250).Select(i =>
            {
                var c = Comp("Larguero", "L" + i, "Larguero " + i, 48 + i, i, Line("Perfil", "PL", "Perfil", 48 + i, 1));
                c.Calculated = i % 2;
                return c;
            }).ToList();

            var table = Table(BomXlsxExporter.ToXlsx(new BillOfMaterials(components)), out var rows);

            Assert.Equal("A1:G501", table.Reference.Value);
            Assert.Equal("Calculadas", table.TableColumns.Elements<DocumentFormat.OpenXml.Spreadsheet.TableColumn>().Last().Name.Value);
            Assert.Equal(501, rows.Count);
        }

        [Fact]
        public void H82_TheTotalsOfEachRackAddUpToTheTotalOfTheDrawing()
        {
            var s1 = Tree("S1", "Selectivo", 3, Comp("Larguero", "L", "Larguero 96", 96, 2, Line("Perfil", "PL", "Perfil", 96, 1)));
            var s2 = Tree("S2", "Selectivo", 1, Comp("Larguero", "L", "Larguero 96", 96, 4, Line("Perfil", "PL", "Perfil", 96, 1)),
                Comp("Larguero", "L", "Larguero 120", 120, 5, Line("Perfil", "PL", "Perfil", 120, 1)));
            var total = Drawing(s1, s2);

            double PiecesOf(ConsolidatedRackBom rack)
            {
                Table(BomXlsxExporter.ToXlsx(rack.Bom), out var rows);
                return rows.Skip(1).Where(r => Col(r, "A").Raw == "Pieza").Sum(r => Col(r, "F").Number) * rack.Copies;
            }

            var drawing = Rows(Unzip(ConsolidatedBomXlsxExporter.ToXlsx(total))["xl/worksheets/sheet2.xml"]).Skip(1)
                .Where(r => Col(r, "A").Raw == "Pieza").Sum(r => Col(r, "F").Number);
            Assert.Equal(PiecesOf(s1) + PiecesOf(s2), drawing);
            Assert.Equal(2 * 3 + 4 + 5, drawing);
        }

        /// <summary>Reopens the workbook with the Open XML SDK, validates it and returns its only table and the rows of its sheet.</summary>
        private static DocumentFormat.OpenXml.Spreadsheet.Table Table(byte[] bytes, out List<List<SheetCell>> rows)
        {
            rows = Rows(Unzip(bytes)["xl/worksheets/sheet1.xml"]);
            using (var stream = new MemoryStream(bytes))
            using (var document = SpreadsheetDocument.Open(stream, false))
            {
                var errors = new OpenXmlValidator(FileFormatVersions.Office2016).Validate(document).ToList();
                Assert.True(errors.Count == 0, string.Join("\n", errors.Select(e => e.Path?.PartUri + " " + e.Id + " " + e.Description)));
                var sheet = Assert.Single(document.WorkbookPart.WorksheetParts);
                Assert.Empty(document.WorkbookPart.PivotTableCacheDefinitionParts);
                var part = Assert.Single(sheet.TableDefinitionParts);
                return (DocumentFormat.OpenXml.Spreadsheet.Table)part.Table.CloneNode(true);
            }
        }
    }
}
