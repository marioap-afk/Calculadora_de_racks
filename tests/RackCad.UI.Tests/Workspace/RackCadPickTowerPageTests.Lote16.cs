#nullable enable
using System.Linq;
using System.Windows.Controls;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelFrames;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-79 Lote 16, «Empieza» to the prototype of the tunnels: the steel of the tunnels is chosen in «Túneles» from the templates of frames and beams of the drawing, it governs the
    /// boxes of «Rack» it computes, and «Insertar» writes the tower with the templates as the drawing has them then.
    /// </summary>
    public partial class RackCadPickTowerPageTests
    {
        private static readonly StructuralSectionCatalog Sections = StructuralSectionCatalogSource.Load();

        internal static SteelFrameTemplate FrameTemplate(string name, string beam)
        {
            var side = new SteelFrameSide { Column = SteelFrameEditing.ColumnOf("AISC-W-W12X65", Sections), Above = SteelFrameEditing.StartAbove };
            return new SteelFrameTemplate(name + "-id", name, new SteelFrameContent { Left = side, Right = side, Beam = SteelFrameEditing.BeamOf(beam) });
        }

        internal static SteelBeamTemplate BeamTemplate(string name, string section, double plateHeight)
        {
            var plate = new SteelBeamPlate { Width = 6, Height = plateHeight, Thickness = 0.375, Holes = new SteelBeamHoles(0.8125, 2, 2, 3, 3.5) };
            return new SteelBeamTemplate(name + "-id", name, new SteelBeamContent
            {
                SectionId = section,
                Left = new SteelBeamEnd(SteelBeamEndKind.EndPlate, plate),
                Right = new SteelBeamEnd(SteelBeamEndKind.EndPlate, plate),
            });
        }

        internal static readonly SteelFrameTemplate[] SteelFrames =
        {
            FrameTemplate("MR-21", "AISC-W-W21X44"), FrameTemplate("MT-24", "AISC-W-W24X55"), FrameTemplate("MR-18", "AISC-W-W18X35"),
        };

        internal static readonly SteelBeamTemplate[] SteelBeams = { BeamTemplate("SEP-8", "AISC-W-W8X18", 7), BeamTemplate("PUNTA-21", "AISC-W-W21X44", 14) };

        // The example with its first level at 124 in: at 109 its Push Back would bring the tunnels across down, under the transfer frames.
        private static PickTowerPageViewModel WithSteel(Rig rig)
        {
            rig.Page.SetSteelTemplates(SteelFrames, SteelBeams);
            return ChooseSteel(rig.Page);
        }

        // The templates of the steel chosen in «Túneles», from the ones the page has.
        internal static PickTowerPageViewModel ChooseSteel(PickTowerPageViewModel page)
        {
            page.Levels[0].Elevation.Text = "124";
            page.HasSteel = true;
            page.SteelChoices.Single(choice => choice.Key == "steelFrame").SelectedValue = "MR-21-id";
            page.SteelChoices.Single(choice => choice.Key == "steelTie").SelectedValue = "SEP-8-id";
            var row = page.SteelCross[0];
            row.Choices.Single(choice => choice.Key == "crossFrame0").SelectedValue = "MR-18-id";
            row.Choices.Single(choice => choice.Key == "crossTransfer0").SelectedValue = "MT-24-id";
            row.Choices.Single(choice => choice.Key == "crossTip0").SelectedValue = "PUNTA-21-id";
            row.Choices.Single(choice => choice.Key == "crossTie0").SelectedValue = "SEP-8-id";
            return page;
        }

        [Fact]
        public void TheSteelOfTheTunnelsIsChosenInItsTabFromTheTemplatesOfTheDrawing()
        {
            var rig = new Rig();
            var page = rig.Page;
            Assert.False(page.HasSteel);
            Assert.StartsWith(PickTowerPageViewModel.NoSteelTemplatesText, page.SteelTemplatesText);

            page.SetSteelTemplates(SteelFrames, SteelBeams);
            Assert.Equal("Plantillas del dibujo: 3 de marcos rígidos y 2 de vigas.", page.SteelTemplatesText);
            page.HasSteel = true;
            Assert.True(page.Rack!.Steel.IsOn);
            Assert.Equal(new[] { "Cómo se carga (túnel central)", "Marco rígido (túnel central)", "Ancho (túnel central)", "Separador de marco (túnel central)", "Bajo los marcos de transferencia" },
                page.SteelChoices.Select(choice => choice.Label).ToArray());
            Assert.Equal(new[] { "none", "MR-18-id", "MR-21-id", "MT-24-id" }, page.SteelChoices[1].Options.Select(option => option.Value).ToArray());
            // Without its templates the tower says which ones it lacks, and it is not drawn.
            Assert.Contains(page.Errors, error => error.Contains("elige la plantilla del marco rígido del túnel central"));

            page = WithSteel(rig);
            Assert.True(page.IsValid, string.Join(" | ", page.Errors));
            // The second tunnel across takes the steel of the first until it has its own.
            Assert.Equal(("MR-18-id", "MT-24-id"), (page.SteelCross[1].Choices[0].SelectedValue, page.SteelCross[1].Choices[1].SelectedValue));
            Assert.Equal(new[] { "Túnel transversal 1, lado B, frentes 9 a 13", "Túnel transversal 2, lado B, frentes 23 a 27" }, page.SteelCross.Select(row => row.Name).ToArray());

            // It governs the beams of the tunnels of «Rack»: the deepest of what keeps the free height, the W24X55 of the transfer frames.
            Assert.Equal((false, false, "La da el acero de los túneles, en «Túneles»."), (page.TunnelBeam.IsEnabled, page.CrossTunnelBeam.IsEnabled, page.TunnelBeam.Note));
            Assert.Equal(23.6, page.Rack!.TunnelBeam, 6);
            Assert.Equal(1.25, page.Rack.Steel.Cross[0].Drop);
            Assert.Contains(page.SteelLines, line => line.StartsWith("Se dibujan y se cuentan ", System.StringComparison.Ordinal));
            Assert.Contains(page.SteelLines, line => line == "Túnel transversal 1: las vigas del túnel central y sus postes bajan 1.25\" en su marco de transferencia.");
            // The review of the lot: the room left between the columns of the frames, from the prototype.
            Assert.Contains(page.SteelLines, line => line == "Paso libre entre las columnas de los marcos del túnel central: 267.8\".");
            Assert.Contains(page.SteelLines, line => line.StartsWith("Túnel transversal 1: paso libre entre las columnas de sus marcos, ", System.StringComparison.Ordinal));

            // Measured inside the frames, the width of the tunnel is computed and its box of «Rack» says so. Changing how it is measured does not move the tower: the width
            // between the columns starts as the one it has.
            page.SteelChoices.Single(choice => choice.Key == "steelMeasure").SelectedValue = nameof(PickTowerTunnelMeasure.InsideFrames);
            Assert.Equal((292 - 2 * 12.1, 292.0), (page.Rack!.Steel.InsideWidth, page.Rack.TunnelWidth));
            Assert.Equal("267.8", page.SteelInsideWidth.Text);
            page.SteelInsideWidth.Text = "280";
            Assert.Equal((280 + 2 * 12.1, false), (page.Rack!.TunnelWidth, page.TunnelWidth.IsEnabled)); // and a W12X65 at each side
            Assert.Equal("Lo da el ancho libre entre columnas, en «Túneles».", page.TunnelWidth.Note);

            // Off, the boxes are the ones of always.
            page.HasSteel = false;
            Assert.Equal((true, string.Empty), (page.TunnelBeam.IsEnabled, page.TunnelBeam.Note));
        }

        // «Sí se cambia la plantilla, al actualizar.»
        [Fact]
        public void InsertWritesTheTowerWithTheTemplatesAsTheDrawingHasThemNow()
        {
            var rig = new Rig();
            rig.Open();
            var page = WithSteel(rig);
            Assert.Empty(page.SteelChangedText);

            var lighter = FrameTemplate("MR-21", "AISC-W-W18X35");
            page.SetSteelTemplates(new[] { lighter, SteelFrames[1], SteelFrames[2] }, SteelBeams);
            Assert.Equal("La plantilla «MR-21» cambió en el dibujo: la torre la toma al actualizar o insertar.", page.SteelChangedText);
            Assert.Equal("AISC-W-W21X44", page.Rack!.Steel.Frame.Content.Beam.SectionId); // not before

            page.Insert();
            var sent = Assert.Single(rig.Door.Inserts).Rack;
            Assert.Equal("AISC-W-W18X35", sent.Steel.Frame.Content.Beam.SectionId);
            Assert.Empty(page.SteelChangedText);
        }

        // The review of the lot: the templates of another drawing are not offered, nor taken by «Insertar».
        [Fact]
        public void TheTemplatesOfOneDrawingAreNotThoseOfAnother()
        {
            var rig = new Rig();
            var page = WithSteel(rig);
            Assert.True(page.IsValid, string.Join(" | ", page.Errors));
            rig.Present(8);
            Assert.StartsWith(PickTowerPageViewModel.NoSteelTemplatesText, page.SteelTemplatesText);
            Assert.Equal(new[] { "none", "MR-21-id" }, page.SteelChoices.Single(choice => choice.Key == "steelFrame").Options.Select(option => option.Value).ToArray());
            Assert.Equal("MR-21 (la que lleva la torre)", page.SteelChoices.Single(choice => choice.Key == "steelFrame").Options[1].Label);

            // Unread, «Insertar» does not write it with the copies it carries: it asks for them first (this window cannot read them).
            page.Insert();
            Assert.Empty(rig.Door.Inserts);
        }

        [Fact]
        public void TheTabTunelesShowsTheSteelOfTheTowerBoundToThePage()
        {
            StaTestRunner.Run(() =>
            {
                var shown = new Rig();
                var view = new RackCadWindowView(shown.Window);
                shown.Window.OpenPickTowerPage();
                WithSteel(shown);
                var tower = (PickTowerPageView)view.PickTowerPage.Content;
                See(shown, tower, view, PickTowerPageViewModel.TunnelsTabIndex);
                Assert.Equal(true, tower.TowerHasSteel.IsChecked);
                Assert.Equal(5, tower.TowerSteelChoices.Items.Count);
                Assert.Equal(2, tower.TowerSteelCrossList.Items.Count);
                Assert.True(tower.TowerSteelLines.Items.Count >= 3);
                var lists = Descendants<ComboBox>(tower.TowerSteelPanel).ToList();
                Assert.Equal(5 + 2 * 5, lists.Count);
                tower.TowerHasSteel.IsChecked = false;
                Assert.False(shown.Page.Rack!.Steel.IsOn);
            });
        }
    }
}
