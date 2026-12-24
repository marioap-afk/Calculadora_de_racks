#nullable enable
using System.Linq;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.PickTower;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-79 Lote 16, the review of the lot: the window brings the tower the templates of frames and beams of its drawing. A tower with steel opened reads them without a word, a
    /// template that changed in the drawing is something «Actualizar» and «Actualizar todo» write, and nothing is written with copies the drawing was not asked for.
    /// </summary>
    public sealed partial class RackCadPickTowerLinksTests
    {
        // A tower with the steel of the tunnels chosen from the templates of the page tests, as a page settles it.
        private static PickTowerRack SteelTower3()
        {
            var made = new Rig().New();
            made.SetSteelTemplates(RackCadPickTowerPageTests.SteelFrames, RackCadPickTowerPageTests.SteelBeams);
            RackCadPickTowerPageTests.ChooseSteel(made);
            Assert.True(made.IsValid, string.Join(" | ", made.Errors));
            return made.Rack! with { Name = "Torre 3" };
        }

        [Fact]
        public void ATowerWithSteelOpenedReadsItsTemplatesAndAChangedOneIsSomethingToUpdate()
        {
            var rig = new Rig();
            var reads = rig.Door.TemplatesReads.Count;
            var page = rig.Open(SteelTower3(), Register());

            // Opened with steel, the templates of its drawing are read without a word.
            Assert.Equal(reads + 1, rig.Door.TemplatesReads.Count);
            rig.Door.AnswerSteelTemplates(RackCadPickTowerPageTests.SteelFrames, RackCadPickTowerPageTests.SteelBeams);
            Assert.Equal("Plantillas del dibujo: 3 de marcos rígidos y 2 de vigas.", page.SteelTemplatesText);
            Assert.Equal((false, PickTowerPageViewModel.NothingToUpdateText), (page.CanUpdate, page.UpdateReason));

            // «Sí se cambia la plantilla, al actualizar»: one that changed in the drawing is something to write, with no other change.
            page.ReadSteelTemplates();
            var lighter = RackCadPickTowerPageTests.FrameTemplate("MR-21", "AISC-W-W18X35");
            rig.Door.AnswerSteelTemplates(new[] { lighter, RackCadPickTowerPageTests.SteelFrames[1], RackCadPickTowerPageTests.SteelFrames[2] }, RackCadPickTowerPageTests.SteelBeams);
            Assert.Equal("La plantilla «MR-21» cambió en el dibujo: la torre la toma al actualizar o insertar.", page.SteelChangedText);
            Assert.False(page.IsDirty);
            Assert.True(page.CanUpdate, page.UpdateReason);
            page.UpdateTower();
            Assert.Equal("AISC-W-W18X35", Assert.Single(rig.Door.Updates).Rack.Steel.Frame.Content.Beam.SectionId);
        }

        [Fact]
        public void UpdateAllWritesTheTowerWithTheTemplatesAsTheDrawingHasThemNow()
        {
            var rig = new Rig();
            var page = rig.Open(SteelTower3(), Register());
            var lighter = RackCadPickTowerPageTests.FrameTemplate("MR-21", "AISC-W-W18X35");
            rig.Door.AnswerSteelTemplates(new[] { lighter, RackCadPickTowerPageTests.SteelFrames[1], RackCadPickTowerPageTests.SteelFrames[2] }, RackCadPickTowerPageTests.SteelBeams);
            Assert.True(page.HasSteelChanged);

            rig.Window.RequestUpdateAll();
            var item = Assert.Single(rig.Door.UpdateAlls.Single().Items);
            Assert.Equal("AISC-W-W18X35", item.PickTower.Rack.Steel.Frame.Content.Beam.SectionId);
        }

        [Fact]
        public void UnreadTheTemplatesAreReadBeforeTheTowerIsWritten()
        {
            var rig = new Rig();
            var page = rig.Open(SteelTower3(), Register());
            rig.Door.RefuseTemplates(); // the read when it opened could not be done
            Assert.StartsWith(PickTowerPageViewModel.NoSteelTemplatesText, page.SteelTemplatesText);
            page.Levels[2].Elevation.Text = "270";
            Assert.True(page.CanUpdate, page.UpdateReason);

            // «Actualizar» reads them first and writes nothing yet; «Actualizar todo» cannot read them while it waits for AutoCAD, so it says so.
            var reads = rig.Door.TemplatesReads.Count;
            page.UpdateTower();
            Assert.Equal((reads + 1, 0), (rig.Door.TemplatesReads.Count, rig.Door.Updates.Count));
            Assert.Equal(PickTowerPageViewModel.SteelReadingText, page.StatusText);
            rig.Door.AnswerSteelTemplates(RackCadPickTowerPageTests.SteelFrames, RackCadPickTowerPageTests.SteelBeams);
            page.UpdateTower();
            Assert.Single(rig.Door.Updates);
        }

        [Fact]
        public void TheTabTunelesReadsTheTemplatesTheWindowCouldNotRead()
        {
            var rig = new Rig();
            var page = rig.New();
            rig.Window.Refresh();
            rig.Door.RefuseTemplates(); // the read after the variables could not be done
            var reads = rig.Door.TemplatesReads.Count;

            // Its tab asks for them without a word, once they are read it does not ask again.
            page.SelectedTab = PickTowerPageViewModel.TunnelsTabIndex;
            Assert.Equal(reads + 1, rig.Door.TemplatesReads.Count);
            rig.Door.AnswerSteelTemplates(RackCadPickTowerPageTests.SteelFrames, RackCadPickTowerPageTests.SteelBeams);
            Assert.Equal("Plantillas del dibujo: 3 de marcos rígidos y 2 de vigas.", page.SteelTemplatesText);
            page.SelectedTab = 0;
            page.SelectedTab = PickTowerPageViewModel.TunnelsTabIndex;
            Assert.Equal(reads + 1, rig.Door.TemplatesReads.Count);
        }

        [Fact]
        public void UpdateAllDoesNotWriteATowerWithSteelWhoseTemplatesWereNotRead()
        {
            var rig = new Rig();
            var page = rig.Open(SteelTower3(), Register());
            rig.Door.RefuseTemplates();
            page.Levels[2].Elevation.Text = "270";
            rig.Window.RequestUpdateAll();
            Assert.Empty(rig.Door.UpdateAlls);
            Assert.Equal(PickTowerPageViewModel.SteelUnreadText, page.StatusText);
        }
    }
}
