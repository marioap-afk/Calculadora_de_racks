#nullable enable
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-79 Lote 15, what the Owner asked with the DLL of the Lote 14: the length of the beams is the front of the pallet and 8 in until it is written,
    /// the derived posts go reinforced unless somebody asks otherwise, and the tower opened in its page is shown there when it is chosen in the list or
    /// selected in the drawing, as the other editors of the window show their rack.
    /// </summary>
    public partial class RackCadPickTowerPageTests
    {
        // «El frente se tiene que calcular automáticamente, recuerda que es el frente de la tarima + 8"».
        [Fact]
        public void TheLengthOfTheBeamsFollowsThePalletUntilItIsWrittenByHand()
        {
            var page = new Rig().Page;
            Assert.Equal((string.Empty, "48", 48.0, true), (page.FrontWidth.Text, page.FrontWidth.Placeholder, page.Rack!.FrontWidth, page.Rack.IsFrontWidthCalculated));
            Assert.Equal("Frente de tarima + 8 in; escribe una medida para fijarlo.", page.FrontWidth.Note);

            page.PalletFront.Text = "42";
            Assert.Equal((string.Empty, "50", 50.0), (page.FrontWidth.Text, page.FrontWidth.Placeholder, page.Rack!.FrontWidth));
            page.ChooseCell(3, 1, extend: false);
            Assert.Equal((string.Empty, "50"), (page.Width.Text, page.Width.Placeholder)); // a front with none of its own has the one of the tower

            // By hand: the pallet does not move it any more, and the page says what it asks for.
            page.FrontWidth.Text = "54";
            page.PalletFront.Text = "44";
            Assert.Equal(("54", string.Empty, 54.0, false), (page.FrontWidth.Text, page.FrontWidth.Placeholder, page.Rack!.FrontWidth, page.Rack.IsFrontWidthCalculated));
            Assert.Equal("Fijo. La tarima pide 52\": bórralo para que se calcule.", page.FrontWidth.Note);
            page.FrontWidth.Text = "52";
            Assert.Equal(("52", false, "Fijo, y es el de la tarima + 8 in: bórralo para que la siga."), (page.FrontWidth.Text, page.Rack!.IsFrontWidthCalculated, page.FrontWidth.Note));
            page.FrontWidth.Text = string.Empty;
            Assert.Equal((52.0, true, "52"), (page.Rack!.FrontWidth, page.Rack.IsFrontWidthCalculated, page.FrontWidth.Placeholder));
        }

        // «Postes derivados siempre van reforzados, a menos que se pida lo contrario».
        [Fact]
        public void TheDerivedPostsGoReinforcedUnlessTheBoxOfAvanzadoIsCleared()
        {
            var rig = new Rig();
            var page = rig.Page;
            Assert.True(page.DerivedPostReinforced);
            Assert.True(page.CanWriteReinforced);

            page.DerivedPostReinforced = false;
            Assert.Equal((false, true), (page.Rack!.DerivedPostReinforced, page.IsDirty));
            page.DerivedPostReinforced = true;
            Assert.True(page.Rack!.DerivedPostReinforced);

            // The box is the one of «Avanzado», bound to the page.
            StaTestRunner.Run(() =>
            {
                var shown = new Rig();
                var view = new RackCadWindowView(shown.Window);
                shown.Window.OpenPickTowerPage();
                var tower = (PickTowerPageView)view.PickTowerPage.Content;
                See(shown, tower, view, PickTowerPageViewModel.AdvancedTabIndex);
                var box = Descendants<CheckBox>(tower).Single(check => check.Name == "TowerReinforcedBox");
                Assert.Equal((true, true), (box.IsChecked, box.IsEnabled));
                box.IsChecked = false;
                Assert.False(shown.Page.Rack!.DerivedPostReinforced);
            });
        }

        // «Observa como se dibujan las cotas en los otros sistemas, debe de haber opción de poner o no y cuantas».
        [Fact]
        public void TheDimensionsHaveTheListAndTheBoxesOfTheOtherSystems()
        {
            var page = new Rig().Page;
            var list = Assert.Single(page.DimensionChoices);
            Assert.Equal(("Cotas", "Standard"), (list.Label, list.SelectedValue));
            Assert.Equal(new[] { "Ninguna", "Mínimo", "Estándar", "Detallado" }, list.Options.Select(option => option.Label));
            Assert.Equal((true, true, true), (page.DimensionsFrontal, page.DimensionsLateral, page.DimensionsPlanta));
            Assert.Equal((true, true, true), (page.CanWriteDimensionsFrontal, page.CanWriteDimensionsLateral, page.CanWriteDimensionsPlanta));

            list.SelectedValue = "Detailed";
            Assert.Equal((DimensionDetail.Detailed, true), (page.Rack!.Dimensions, page.IsDirty));
            Assert.Same(list, Assert.Single(page.DimensionChoices)); // a ComboBox whose list is replaced from its own commit aborts AutoCAD
            Assert.Equal("Detailed", list.SelectedValue);
            page.DimensionsLateral = false;
            Assert.Equal((DimensionViewVisibility?)(DimensionViewVisibility.Frontal | DimensionViewVisibility.Planta), page.Rack!.DimensionViews);
            Assert.Equal((true, false, true), (page.DimensionsFrontal, page.DimensionsLateral, page.DimensionsPlanta));
            page.DimensionsLateral = true;
            Assert.True(page.DimensionsLateral);

            // The list and the boxes are the ones of «Rack», bound to the page.
            StaTestRunner.Run(() =>
            {
                var shown = new Rig();
                var view = new RackCadWindowView(shown.Window);
                shown.Window.OpenPickTowerPage();
                var tower = (PickTowerPageView)view.PickTowerPage.Content;
                See(shown, tower, view, PickTowerPageViewModel.RackTabIndex);
                var boxes = Descendants<CheckBox>(tower).Where(check => check.Name.StartsWith("TowerDimensions", System.StringComparison.Ordinal)).ToList();
                Assert.Equal(new[] { "TowerDimensionsFrontal", "TowerDimensionsLateral", "TowerDimensionsPlanta" }, boxes.Select(box => box.Name));
                Assert.All(boxes, box => Assert.Equal((true, true), (box.IsChecked, box.IsEnabled)));
                boxes[2].IsChecked = false;
                Assert.False(shown.Page.DimensionsPlanta);
                shown.Page.DimensionsFrontal = false; // and the page tells its boxes
                Assert.Equal((false, true, false), (boxes[0].IsChecked, boxes[1].IsChecked, boxes[2].IsChecked));
                var choices = Descendants<ItemsControl>(tower).Single(items => items.Name == "TowerDimensionChoices");
                Assert.Same(shown.Page.DimensionChoices, choices.ItemsSource);

                // Through the ComboBox itself: the item and the list stay, and the box shows the option.
                var item = Assert.Single(shown.Page.DimensionChoices);
                var combo = Assert.Single(Descendants<ComboBox>(choices));
                combo.SelectedValue = "Minimal";
                Lay(view);
                Assert.Equal(DimensionDetail.Minimal, shown.Page.Rack!.Dimensions);
                Assert.Same(item, Assert.Single(shown.Page.DimensionChoices));
                Assert.Same(shown.Page.DimensionChoices, choices.ItemsSource);
                Assert.Equal(("Minimal", "Mínimo"), ((string)combo.SelectedValue, ((SelectiveChoiceOption)combo.SelectedItem).Label));
            });
        }

        // The review (m-1): «Ver su BOM» of the page of the tower, only when the tower is the one opened in it; it goes to its BOM.
        [Fact]
        public void TheButtonOfItsBomIsOnThePageOfATowerOpenedThere()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                rig.Window.OpenPickTowerPage(); // a new tower, in no drawing
                Lay(view);
                var button = (Button)view.FindName("ShowBomOfTowerButton");
                Assert.Equal((RackCadWindowPage.TorrePicking, Visibility.Collapsed), (rig.Window.Page, button.Visibility));
                OpenTower(rig);
                Lay(view);
                Assert.Equal((RackCadWindowPage.TorrePicking, Visibility.Visible), (rig.Window.Page, button.Visibility));
                Click(button);
                Assert.Equal((RackCadWindowPage.Bom, "TOR-1"), (rig.Window.Page, rig.Panel.Browser.ActiveRackId));
            });
        }

        // The review (m-2.2): «Cerrar» of a tab whose draft is protected keeps the tab, and its question is in the page of the rack; the page of
        // the tower, where the window goes after closing another tab, would hide it.
        [Fact]
        public void ClosingTheTabOfATowerWhoseDraftAsksShowsThePageOfTheRackWhereItAsks()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Pilot.Set(new SessionId(7), "TOR-1", WorkspacePilotEditPortDouble.View(PilotFieldState.Dirty, isProtected: true));
            rig.Window.RackList.Close("TOR-1");
            Assert.Contains(rig.Panel.Browser.Tabs, tab => tab.RackId == "TOR-1");
            Assert.Equal((RackCadWindowPage.Rack, "TOR-1"), (rig.Window.Page, rig.Panel.Browser.ActiveRackId));
            Assert.True(rig.Page.IsEditingTower); // nothing was discarded
        }

        // «Al seleccionar el rack no aparece en RackCad automáticamente como en los otros sistemas».
        [Fact]
        public void TheTowerOpenedInItsPageIsShownThereWhenItIsChosenOrSelected()
        {
            var rig = new Rig();
            void Select(string? rack)
            {
                rig.Host.Snapshot = WorkspacePanelFixtures.Ready(session: 7, selection: rack == null ? SelectionContext.None : SelectionContext.One(rack));
                rig.Window.Refresh();
            }

            OpenTower(rig);
            Assert.Equal((RackCadWindowPage.TorrePicking, "TOR-1", true), (rig.Window.Page, rig.Page.OpenedRackId, rig.Window.ShowBomOfTower));

            // Selecting it again in the drawing while it is edited keeps its page, which used to give way to the page of the rack and its «Editar aquí».
            Select(null);
            Select("TOR-1");
            Assert.Equal(RackCadWindowPage.TorrePicking, rig.Window.Page);

            // Another rack has the page of the rack; the tower again, its page, with nothing read again.
            Select("DIN-1");
            Assert.Equal((RackCadWindowPage.Rack, "DIN-1", false), (rig.Window.Page, rig.Panel.Browser.ActiveRackId, rig.Window.ShowBomOfTower));
            var reads = rig.Door.TowerReads.Count;
            Select("TOR-1");
            Assert.Equal((RackCadWindowPage.TorrePicking, "TOR-1", reads, true), (rig.Window.Page, rig.Panel.Browser.ActiveRackId, rig.Door.TowerReads.Count, rig.Window.ShowBomOfTower));
            Assert.True(rig.Page.IsEditingTower);

            // And from the list, the same.
            rig.Window.OpenRack("DIN-1");
            Assert.Equal(RackCadWindowPage.Rack, rig.Window.Page);
            rig.Window.OpenRack("TOR-1");
            Assert.Equal(RackCadWindowPage.TorrePicking, rig.Window.Page);

            // With two tabs kept (a preview gives way to the next rack): the tab of the tower, chosen in the browser, shows its page; closing another
            // tab leaves the tower active, in its page; «Ver su BOM» of its page goes to its BOM, as the one of the page of a rack.
            rig.Panel.Browser.PinTab("TOR-1");
            rig.Window.OpenRack("DIN-1");
            rig.Panel.Browser.PinTab("DIN-1");
            Assert.Equal(new[] { "DIN-1", "TOR-1" }, rig.Panel.Browser.Tabs.Select(tab => tab.RackId).OrderBy(id => id));
            Assert.Equal(RackCadWindowPage.Rack, rig.Window.Page);
            rig.Panel.Browser.ActivateTab("TOR-1");
            Assert.Equal(RackCadWindowPage.TorrePicking, rig.Window.Page);
            rig.Window.RackList.Close("DIN-1");
            Assert.Equal(new[] { "TOR-1" }, rig.Panel.Browser.Tabs.Select(tab => tab.RackId));
            Assert.Equal((RackCadWindowPage.TorrePicking, "TOR-1"), (rig.Window.Page, rig.Panel.Browser.ActiveRackId));
            rig.Window.ShowBomOfActiveRack();
            Assert.Equal(RackCadWindowPage.Bom, rig.Window.Page);
            rig.Window.OpenRack("TOR-1");
            Assert.Equal(RackCadWindowPage.TorrePicking, rig.Window.Page);

            // Closed in its page, the tower has the page of the rack again, without «Ver su BOM» of the page of the tower.
            rig.Page.RequestClose();
            Assert.Equal((RackCadWindowPage.Rack, false), (rig.Window.Page, rig.Window.ShowBomOfTower));
            rig.Window.OpenRack("TOR-1");
            Assert.Equal((RackCadWindowPage.Rack, true), (rig.Window.Page, rig.Window.ShowPickTowerOffer));
            OpenTower(rig);
            reads = rig.Door.TowerReads.Count; // «Editar aquí» reads it again

            // A tower that is not the one opened has the page of the rack and offers «Editar aquí», as a Dinámico that is not open in the window.
            Select("TOR-2");
            Assert.Equal((RackCadWindowPage.Rack, true), (rig.Window.Page, rig.Window.ShowPickTowerOffer));
            Assert.Equal(reads, rig.Door.TowerReads.Count);
        }
    }
}
