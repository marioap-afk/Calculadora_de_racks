using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using RackCad.Application.Bom;
using Xunit;
using static RackCad.Tests.BomExcelTestKit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 Lote 14: the total of the drawing and its files with the parts of a tower: the page and the Excel can show the pieces of one part
    /// («Push Back de 4 de fondo», «Paso de gato»…), a rack of another system is its system, and a drawing without towers is the one of always.
    /// </summary>
    public class BomPartsFilesTests
    {
        private const string PushBack = "Push Back de 4 de fondo";

        private static BomComponent In(string part, BomComponent component)
        {
            component.Part = part;
            return component;
        }

        private static BomComponent Beam(int quantity) => Comp("Larguero", "L1", "Larguero 96", 96, quantity, Line("Perfil", "L1", "Larguero 96", 96, 1), Line("Ménsula", "M", "Ménsula", 0, 2));

        private static ConsolidatedRackBom Tower() => new ConsolidatedRackBom
        {
            Name = "Torre 1",
            Kind = "Torre de picking",
            Copies = 3,
            Bom = new BillOfMaterials(new List<BomComponent>
            {
                In(BomParts.Structure, Comp("Cabecera", "C", "Cabecera 324", 324, 10, Line("Poste", "P", "Poste 324", 324, 2))),
                In(PushBack, Beam(6)),
                In(PushBack, Comp("Cama", "PB", "Cama Push Back", 160, 4)),
                In(BomParts.Walkway, Beam(2)),
            }),
        };

        private static ConsolidatedBom Sample() => Drawing(
            Tree("R-A", "Selectivo", 2, Beam(8)),
            Tower(),
            Flat("R-C", "Cama", 1, Line("Rodillo", "RD", "Rodillo", 40.5, 30)));

        private static int Quantity(ConsolidatedBom total, string category) => total.GrandTotal.Components.Where(c => c.Category == category).Sum(c => c.Quantity);

        [Fact]
        public void TheTotalOfOnePartIsItsComponentsTimesTheCopiesAndTheWholeTotalDoesNotChange()
        {
            var drawing = Sample();

            Assert.True(drawing.HasParts);
            Assert.Equal(new[] { "Selectivo", BomParts.Structure, PushBack, BomParts.Walkway, "Cama" }, drawing.Parts);
            Assert.Equal((6 * 3, 4 * 3), (Quantity(ConsolidatedBomBuilder.OfPart(drawing, PushBack), "Larguero"), Quantity(ConsolidatedBomBuilder.OfPart(drawing, PushBack), "Cama")));
            Assert.Equal(2 * 3, Quantity(ConsolidatedBomBuilder.OfPart(drawing, BomParts.Walkway), "Larguero"));
            Assert.Equal(8 * 2, Quantity(ConsolidatedBomBuilder.OfPart(drawing, "Selectivo"), "Larguero"));
            Assert.Equal(30, ConsolidatedBomBuilder.OfPart(drawing, "Cama").GrandTotal.TotalPieces);
            Assert.Equal(new[] { "Torre 1" }, ConsolidatedBomBuilder.OfPart(drawing, PushBack).Racks.Select(rack => rack.Name));

            // The whole total is the one of always: the same larguero of three parts is one line.
            Assert.Equal(8 * 2 + 6 * 3 + 2 * 3, Quantity(drawing, "Larguero"));
            Assert.Single(drawing.GrandTotal.Components, c => c.Category == "Larguero");
            Assert.Equal(drawing.GrandTotal.TotalPieces, drawing.Parts.Sum(part => ConsolidatedBomBuilder.OfPart(drawing, part).GrandTotal.TotalPieces));
            Assert.Equal("Selectivo", ConsolidatedBom.PartOf(drawing.Racks[0], drawing.Racks[0].Bom.Components[0]));

            var plain = Drawing(Tree("R-A", "Selectivo", 2, Beam(8)));
            Assert.False(plain.HasParts);
            Assert.Empty(plain.Parts);
        }

        [Fact]
        public void TheExcelOfTheDrawingHasThePartAtTheEndASheetPartByPartAndTheSummaryFiltersByIt()
        {
            var bytes = ConsolidatedBomXlsxExporter.ToXlsx(Sample());
            var parts = Unzip(bytes);

            var workbook = XDocument.Parse(parts["xl/workbook.xml"]).Root;
            Assert.Equal(new[] { "Por rack", "Total del dibujo", "Por parte", "Resumen" }, workbook.Descendants(N("sheet")).Select(s => (string)s.Attribute("name")));

            var detail = Rows(parts["xl/worksheets/sheet1.xml"]);
            Assert.Equal("Parte", Col(detail[0], "K").Raw);
            Assert.Equal(11, detail[0].Count);
            string PartOf(string rack, string level, string category) => Col(detail.Skip(1).First(r => Col(r, "A").Raw == rack && Col(r, "D").Raw == level && Col(r, "E").Raw == category), "K").Raw;
            Assert.Equal("Selectivo", PartOf("R-A", "Componente", "Larguero"));
            Assert.Equal(PushBack, PartOf("Torre 1", "Componente", "Cama"));
            Assert.Equal(BomParts.Structure, PartOf("Torre 1", "Pieza", "Poste"));
            Assert.Equal("Cama", PartOf("R-C", "Pieza", "Rodillo"));

            // «Por parte»: each part as «Total del dibujo» lists the whole one.
            var byPart = Rows(parts["xl/worksheets/sheet3.xml"]);
            Assert.Equal(new[] { "Parte", "Nivel", "Categoria", "Perfil", "Descripcion", "Longitud (in)", "Cantidad" }, byPart[0].Select(c => c.Raw));
            Assert.Equal(new[] { "Selectivo", BomParts.Structure, PushBack, BomParts.Walkway, "Cama" }, byPart.Skip(1).Select(r => Col(r, "A").Raw).Distinct());
            Assert.Equal(18, Col(byPart.Single(r => Col(r, "A").Raw == PushBack && Col(r, "B").Raw == "Componente" && Col(r, "C").Raw == "Larguero"), "G").Number);
            Assert.Equal(36, Col(byPart.Single(r => Col(r, "A").Raw == PushBack && Col(r, "B").Raw == "Pieza" && Col(r, "C").Raw == "Ménsula"), "G").Number);

            var cacheNames = XDocument.Parse(parts["xl/pivotCache/pivotCacheDefinition1.xml"]).Root.Element(N("cacheFields")).Elements(N("cacheField")).Select(f => (string)f.Attribute("name")).ToList();
            Assert.Equal("Parte", cacheNames.Last());
            Assert.Equal(new[] { cacheNames.IndexOf("Rack"), cacheNames.IndexOf("Parte"), cacheNames.IndexOf("Nivel") },
                XDocument.Parse(parts["xl/pivotTables/pivotTable1.xml"]).Root.Element(N("pageFields")).Elements(N("pageField")).Select(f => (int)f.Attribute("fld")));

            using var stream = new MemoryStream(bytes);
            using var document = SpreadsheetDocument.Open(stream, false);
            var errors = new OpenXmlValidator(FileFormatVersions.Office2016).Validate(document).ToList();
            Assert.True(errors.Count == 0, string.Join("\n", errors.Select(e => e.Path?.PartUri + " " + e.Id + " " + e.Description)));
        }

        [Fact]
        public void TheCsvOfTheDrawingAndTheFilesOfTheTowerHaveThePartAtTheEnd()
        {
            var csv = ConsolidatedBomCsvExporter.ToCsv(Sample()).Split("\r\n");
            Assert.EndsWith(",Cantidad_total,Parte", csv[0]);
            Assert.EndsWith(",Selectivo", csv.First(line => line.StartsWith("R-A,")));
            Assert.EndsWith("," + PushBack, csv.First(line => line.StartsWith("Torre 1,") && line.Contains(",Cama,")));
            Assert.EndsWith(",Cama", csv.First(line => line.StartsWith("R-C,")));
            Assert.All(csv.Where(line => line.StartsWith("TOTAL DEL DIBUJO,")), line => Assert.EndsWith(",", line));

            var tower = Tower().Bom;
            var rack = BomCsvExporter.ToCsv(tower).Split("\r\n");
            Assert.Equal("Nivel,Categoria,Perfil,Descripcion,Longitud_in,Cantidad,Parte", rack[0]);
            Assert.Equal("Componente,Cama,PB,Cama Push Back,160,4," + PushBack, rack.Single(line => line.Contains(",Cama,")));

            var sheet = Rows(Unzip(BomXlsxExporter.ToXlsx(tower))["xl/worksheets/sheet1.xml"]);
            Assert.Equal("Parte", Col(sheet[0], "G").Raw);
            Assert.Equal(BomParts.Walkway, Col(sheet.Last(), "G").Raw);

            // Without parts, the files are the ones of always.
            Assert.Equal("Nivel,Categoria,Perfil,Descripcion,Longitud_in,Cantidad", BomCsvExporter.ToCsv(new BillOfMaterials(new List<BomComponent> { Beam(1) })).Split("\r\n")[0]);
            Assert.EndsWith(",Cantidad_total", ConsolidatedBomCsvExporter.ToCsv(Drawing(Tree("R-A", "Selectivo", 2, Beam(8)))).Split("\r\n")[0]);
        }
    }
}
