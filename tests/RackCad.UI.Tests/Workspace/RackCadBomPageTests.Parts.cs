#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using RackCad.Application.Bom;
using RackCad.Application.Persistence;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-79 Lote 14: the page «BOM y lista de racks» with a picking tower, whose BOM is part by part. The Owner: «poder filtrar para saber
    /// cuantas piezas ocupa el pushback, cuantas el dinámico y así, es para poder presentar al cliente un mejor desglose». The inspector shows
    /// one part or all of them under their titles; the total, the one of one part; a drawing without towers has neither.
    /// </summary>
    public partial class RackCadBomPageTests
    {
        private const string TowerId = "TORRE-1";
        private const string PushBackPart = "Push Back de 4 de fondo";

        private static BomComponent In(string part, BomComponent component)
        {
            component.Part = part;
            return component;
        }

        // A tower of 3 copies: 10 headers, a Push Back of 4 deep with its largueros, and the same larguero in the floors of its aisles.
        private static BillOfMaterials Tower() => new(new List<BomComponent>
        {
            In(BomParts.Structure, Comp("Cabecera", 324, 10, "Cabecera 324\" · fondo 40\"", Line("Poste", "POSTE", 2, 324))),
            In(PushBackPart, Comp("Larguero", 96, 6, "Larguero escalón · P4", Line("Perfil", "LARG", 1, 96), Line("Ménsula", "MEN", 2))),
            In(PushBackPart, Comp("Cama", 160, 4, "Cama · Push Back")),
            In(BomParts.Walkway, Comp("Larguero", 96, 2, "Larguero escalón · P4", Line("Perfil", "LARG", 1, 96), Line("Ménsula", "MEN", 2))),
        });

        private static RackBomReading WithTower() => Reading(@"C:\Proyectos\Planta ejemplo.dwg",
            Rack("DIN-1", "Dinámico 1", "dynamic", 3, Dinamico(), views: "lateral, planta"),
            Rack(RackId, "Selectivo A", "selective", 1, Selectivo(), views: "frontal"),
            Rack("PB-1", "Push Back 1", "pushback", 1, PushBack(), views: "lateral"),
            Rack(TowerId, "Torre 1", RackEmbedDocument.KindPickTower, 3, Tower(), views: "corte F1, planta N1"));

        private static Rig TowerRig()
        {
            var rig = new Rig();
            rig.Summary.ListResponder = (_, _) => BrowserRackList.Ready(new[]
            {
                new BrowserRackListEntry(RackId, "Selectivo A", "selective", new[] { "frontal" }),
                new BrowserRackListEntry("DIN-1", "Dinámico 1", "dynamic", new[] { "lateral", "planta" }),
                new BrowserRackListEntry("PB-1", "Push Back 1", "pushback", new[] { "lateral" }),
                new BrowserRackListEntry(TowerId, "Torre 1", RackEmbedDocument.KindPickTower, new[] { "corte F1", "planta N1" }),
            });
            rig.Window.Refresh();
            rig.Open(WithTower());
            return rig;
        }

        [Fact]
        public void ATowerShowsItsBomUnderTheTitlesOfItsPartsAndOnePartWhenItIsChosen()
        {
            var rig = TowerRig();
            rig.Bom.Select(TowerId);

            Assert.True(rig.Bom.HasParts);
            Assert.Equal(new[] { "Todas las partes", BomParts.Structure, PushBackPart, BomParts.Walkway }, rig.Bom.PartOptions.Select(o => o.Label));
            Assert.Equal(new[] { "Estructura · 10 componentes, 20 piezas por copia", "Push Back de 4 de fondo · 10 componentes, 18 piezas por copia", "Paso de gato · 2 componentes, 6 piezas por copia" },
                rig.Bom.Components.Where(c => c.HasPartHead).Select(c => c.PartHead));
            Assert.Equal(4, rig.Bom.Components.Count);
            Assert.Equal("Desplegar componente 2: Larguero Larguero escalón · P4, de «Push Back de 4 de fondo»", rig.Bom.Components[1].ToggleName);
            Assert.StartsWith("22 componentes y 44 piezas por copia", rig.Bom.RackSummary);

            // One part: its components, with their positions in the whole BOM, and its own count.
            rig.Bom.Components[1].IsExpanded = true;
            var options = rig.Bom.PartOptions;
            rig.Bom.SelectedPart = PushBackPart;
            Assert.Equal(new[] { 2, 3 }, rig.Bom.Components.Select(c => c.Position));
            Assert.DoesNotContain(rig.Bom.Components, c => c.HasPartHead);
            Assert.True(rig.Bom.Components[0].IsExpanded);
            Assert.Equal("«Push Back de 4 de fondo»: 10 componentes y 18 piezas por copia · × 3 copias = 54 piezas en el dibujo.", rig.Bom.RackSummary);
            Assert.Same(options, rig.Bom.PartOptions); // choosing does not replace the list of its own box

            // A rack without parts shows all of it; back on the tower, the part is still the one chosen.
            rig.Bom.Select(RackId);
            Assert.False(rig.Bom.HasParts);
            Assert.Empty(rig.Bom.PartOptions);
            Assert.Equal(string.Empty, rig.Bom.SelectedPart);
            Assert.Equal(2, rig.Bom.Components.Count);
            Assert.DoesNotContain(rig.Bom.Components, c => c.HasPartHead || c.Part.Length > 0);
            Assert.Equal("Desplegar componente 1: Cabecera Cabecera 216\" · fondo 42\"", rig.Bom.Components[0].ToggleName);
            rig.Bom.Select(TowerId);
            Assert.Equal(PushBackPart, rig.Bom.SelectedPart);
            rig.Bom.SelectedPart = string.Empty;
            Assert.Equal(4, rig.Bom.Components.Count);
        }

        [Fact]
        public void TheTotalOfOnePartSaysItsPiecesAndWhereTheyComeFrom()
        {
            var rig = TowerRig();
            rig.Bom.ShowTotalTab();

            Assert.True(rig.Bom.HasTotalParts);
            var parts = rig.Bom.TotalPartOptions.Select(o => o.Label).ToList();
            Assert.Equal("Todo el dibujo", parts[0]);
            Assert.Equal(new[] { "Dinámico", "Selectivo", "Push Back", BomParts.Structure, PushBackPart, BomParts.Walkway }, parts.Skip(1));
            // The whole total is the one of always: the larguero of the Selectivo and of the two parts of the tower is one partida.
            var whole = rig.Bom.TotalItems.Single(t => t.Category == "Larguero" && t.Racks.Contains("Torre 1"));
            Assert.Equal(("36", "Selectivo A, Torre 1"), (whole.Quantity, whole.Racks));

            rig.Bom.SelectedTotalPart = PushBackPart;
            Assert.Equal(new[] { ("Larguero", "18"), ("Cama", "12") }, rig.Bom.TotalItems.Select(t => (t.Category, t.Quantity)));
            Assert.Equal("Torre 1", rig.Bom.TotalItems[0].Racks);
            Assert.Equal("Sale de: Torre 1: 6 × 3 copias = 18", rig.Bom.TotalItems[0].From);
            Assert.Equal("2 partidas", rig.Bom.TotalShownText);
            Assert.Equal("54 piezas de «Push Back de 4 de fondo» en 3 copias de 1 racks", rig.Bom.TotalFooterText);
            Assert.Equal("30", rig.Bom.TotalFooterQuantity);

            // The part of another system is its rack; the components of a part can be chosen too.
            rig.Bom.SelectedTotalPart = "Push Back";
            Assert.Equal("Push Back 1", Assert.Single(rig.Bom.TotalItems, t => t.Category == "Larguero").Racks);
            rig.Bom.SelectedTotalPart = BomParts.Walkway;
            rig.Bom.SelectedCategory = "Larguero";
            Assert.Equal("6", Assert.Single(rig.Bom.TotalItems).Quantity);
            rig.Bom.SelectedTotalPart = string.Empty;
            Assert.Equal(new[] { "36", "9" }, rig.Bom.TotalItems.Select(t => t.Quantity));
            Assert.Contains("piezas en 8 copias de 4 racks", rig.Bom.TotalFooterText);
        }

        [Fact]
        public void TheFilesOfADrawingWithATowerSayTheyHaveTheParts()
        {
            var rig = TowerRig();
            var reading = WithTower();

            rig.Bom.ExportDrawing(excel: true);
            Assert.Equal(ConsolidatedBomXlsxExporter.ToXlsx(reading.Total), rig.Files.Written[@"C:\Proyectos\Planta ejemplo - BOM.xlsx"]);
            Assert.Equal("Junto al dibujo. Cuatro hojas: «Por rack» (tabla RackCadBOM, con «Cantidad total» y «Parte»), «Total del dibujo», «Por parte» y «Resumen» (tabla dinámica ResumenBOM, con el filtro «Parte»). Del BOM de las 10:42.",
                rig.Bom.ExportedDetail);
            rig.Bom.ExportDrawing(excel: false);
            Assert.Equal("Junto al dibujo. Un archivo con cada rack (cantidades de una copia y «Cantidad_total» y «Parte») y las filas «TOTAL DEL DIBUJO». Del BOM de las 10:42.",
                rig.Bom.ExportedDetail);
        }

        [Fact]
        public void TheRowsUnfoldedInTheTotalOfOnePartAreNotUnfoldedInAnother()
        {
            var rig = TowerRig();
            rig.Bom.ShowTotalTab();
            rig.Bom.SelectedTotalPart = PushBackPart;
            rig.Bom.TotalItems[0].IsExpanded = true;
            rig.Bom.SelectedTotalPart = BomParts.Walkway; // its first row is the same larguero, in the same place
            Assert.Equal("Larguero", rig.Bom.TotalItems[0].Category);
            Assert.False(rig.Bom.TotalItems[0].IsExpanded);
            rig.Bom.SelectedTotalPart = PushBackPart;
            Assert.True(rig.Bom.TotalItems[0].IsExpanded);
        }

        [Fact]
        public void ADrawingWithoutTowersHasNoParts()
        {
            var rig = new Rig();
            rig.Open();
            rig.Bom.Select(RackId);
            Assert.False(rig.Bom.HasParts);
            rig.Bom.ShowTotalTab();
            Assert.False(rig.Bom.HasTotalParts);
            Assert.Empty(rig.Bom.TotalPartOptions);
            Assert.DoesNotContain(rig.Bom.TotalFooterText, "«");
        }

        [Fact]
        public void TheViewShowsTheBoxesOfThePartsOnlyForATowerAndTheTitlesOfItsParts()
        {
            StaTestRunner.Run(() => WithBindingErrors(() =>
            {
                var rig = TowerRig();
                var view = new RackBomPageView(rig.Bom);
                Lay(view);
                view.RackTable.SelectedValue = TowerId;
                Lay(view);
                Assert.Equal(Visibility.Visible, view.PartPanel.Visibility);
                Assert.Equal("Ver una parte del BOM del rack", Name(view.PartFilter));
                Assert.Equal(4, view.PartFilter.Items.Count);
                Assert.Contains("Push Back de 4 de fondo · 10 componentes, 18 piezas por copia",
                    Descendants<TextBlock>(view.ComponentList).Where(t => t.Visibility == Visibility.Visible).Select(t => t.Text));
                var box = view.PartFilter;
                box.SelectedValue = PushBackPart;
                Lay(view);
                Assert.Equal(PushBackPart, rig.Bom.SelectedPart);
                Assert.Same(box, view.PartFilter);
                Assert.Equal(4, box.Items.Count);

                view.RackTable.SelectedValue = RackId;
                Lay(view);
                Assert.Equal(Visibility.Collapsed, view.PartPanel.Visibility);

                rig.Bom.ShowTotalTab();
                Lay(view);
                Assert.Equal(Visibility.Visible, view.TotalPartPanel.Visibility);
                Assert.Equal("Filtrar el total por parte", Name(view.TotalPartFilter));
                view.TotalPartFilter.SelectedValue = BomParts.Walkway;
                Lay(view);
                Assert.Equal(BomParts.Walkway, rig.Bom.SelectedTotalPart);
                Assert.Single(view.TotalList.Items); // the larguero of its floors
            }));
        }
    }
}
