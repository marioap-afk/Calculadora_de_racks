#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.PickTower;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-79 Lote 11 (ADR-0082): the height of each header of each line of posts in «Avanzado», the post of the headers and the floors of the aisles in
    /// «Rack», and the floor of each level of each aisle in «Matriz»; all of them with the variables of the drawing.
    /// </summary>
    public sealed partial class RackCadPickTowerLinksTests
    {
        private const string Omega = "POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_GOTA_DE_AGUA";

        // The example: front 7 is an aisle, between the lines P7 and P8; 8 headers in a line, two of them over the tunnel.
        private const int AisleLine = 6;

        private static SelectiveChoiceItem ListOf(IEnumerable<SelectiveChoiceItem> lists, string label) => lists.Single(list => list.Label == label);

        private static void Pick(SelectiveChoiceItem list, string label) => list.SelectedValue = list.Options.Single(option => option.Label == label).Value;

        // ------------------------------------------------------------------ «Altura por cabecera y línea»

        [Fact]
        public void EachHeaderOfEachLineTakesItsHeight()
        {
            var page = new Rig().New();
            Assert.Equal((35, 8, false), (page.HeaderLines, page.HeaderRows, page.HasOwnHeights));
            Assert.Equal(new[] { "P1", "P7\npasillo", "P8\npasillo", "P9" }, new[] { 0, AisleLine, AisleLine + 1, 8 }.Select(page.HeaderLineHead));
            Assert.Equal(new[] { "Cabecera 1", "Cabecera 4\nsobre el túnel", "Cabecera 8" }, new[] { 0, 3, 7 }.Select(page.HeaderRowHead));
            Assert.Equal(new PickTowerHeaderCell("324", true, false, false, "Cabecera 1 de P7, 324 in, la de la torre"), page.HeaderCell(AisleLine, 0));

            // Nothing is chosen at first, and the box waits.
            Assert.Equal((false, false, "Elige una o varias cabeceras de la tabla."), (page.HeaderHeight.IsEnabled, page.HeaderHeight.HasLink, page.ChosenHeadersText));
            page.ChooseHeader(AisleLine, 0, extend: false);
            Assert.Equal((true, "", "324", "Cabecera 1 de P7"), (page.HeaderHeight.IsEnabled, page.HeaderHeight.Text, page.HeaderHeight.Placeholder, page.ChosenHeadersText));
            Put(page.HeaderHeight, "372");
            Assert.Equal(new[] { new PickTowerHeaderHeight(new PickTowerHeaderKey(AisleLine, PickTowerHeaderZone.A, 1), 372) }, page.Rack!.HeaderHeights);
            Assert.Equal(("372", true, true), (page.HeaderCell(AisleLine, 0).Text, page.HeaderCell(AisleLine, 0).IsOwn, page.HeaderCell(AisleLine, 0).IsSelected));
            Assert.Equal(("324", false), (page.HeaderCell(AisleLine, 1).Text, page.HeaderCell(AisleLine + 1, 0).IsOwn));
            Assert.True(page.CanInsert || page.Errors.Count == 0);

            // All of both lines of the aisles, with one click and one number.
            page.ChooseAisleHeaders();
            Assert.Equal((4 * 8, "32 cabeceras elegidas, de P7, P8, P21 y P22"), (page.ChosenHeaders.Count, page.ChosenHeadersText));
            Assert.Equal(("", "Varía"), (page.HeaderHeight.Text, page.HeaderHeight.Placeholder)); // one of them has its own
            Put(page.HeaderHeight, "384");
            Assert.Equal((32, "384"), (page.Rack!.HeaderHeights.Count, page.HeaderHeight.Text));
            Assert.Contains(page.Calculated, item => item.Label == "Cabeceras con altura propia" && item.Value == "32");
            Assert.All(new[] { AisleLine, AisleLine + 1, 20, 21 }, line => Assert.All(Enumerable.Range(0, 8), row => Assert.Equal("384", page.HeaderCell(line, row).Text)));

            // A row, a line, a range, and one more with «Ctrl»; emptied, they have the one of the tower again.
            page.ChooseHeaderRow(0, extend: false);
            Assert.Equal(35, page.ChosenHeaders.Count);
            page.ChooseHeaderLine(AisleLine, extend: false);
            Assert.Equal(8, page.ChosenHeaders.Count);
            page.ChooseHeader(AisleLine, 0, extend: false);
            page.ChooseHeaderRange(AisleLine + 1, 2);
            Assert.Equal(6, page.ChosenHeaders.Count);
            page.ChooseHeader(AisleLine, 0, extend: true);
            Assert.Equal(5, page.ChosenHeaders.Count);
            Put(page.HeaderHeight, "");
            Assert.Equal((27, "324"), (page.Rack!.HeaderHeights.Count, page.HeaderCell(AisleLine + 1, 0).Text));
            page.ResetHeights();
            Assert.Equal((0, false), (page.Rack!.HeaderHeights.Count, page.HasOwnHeights));

            // «3» by mistake in «Frentes», and «34» again: the heights come back with their lines, as the rest of each front.
            page.ChooseAisleHeaders();
            Put(page.HeaderHeight, "372");
            var written = page.Rack!.HeaderHeights;
            Put(page.FrontCount, "3");
            Assert.Empty(page.Rack!.HeaderHeights);
            Put(page.FrontCount, "10");
            Assert.Equal(new[] { AisleLine, AisleLine + 1 }, page.Rack!.HeaderHeights.Select(own => own.Header.Line).Distinct());
            Put(page.FrontCount, "34");
            Assert.Equal(written, page.Rack!.HeaderHeights);

            // «Restablecer alturas» is for them too.
            Put(page.FrontCount, "10");
            page.ResetHeights();
            Put(page.FrontCount, "34");
            Assert.Empty(page.Rack!.HeaderHeights);

            // Another tunnel, and so other headers: the ones that are not there are not chosen.
            page.ChooseHeader(AisleLine, 3, extend: false);
            page.HasTunnel = false;
            Assert.Empty(page.ChosenHeaders);
            Assert.False(page.HeaderHeight.IsEnabled);
        }

        [Fact]
        public void TheCutOfAvanzadoIsTheOneOfTheLineChosen()
        {
            var page = new Rig().New();
            Assert.Equal(page.SectionCaption, page.AdvancedCaption);
            Assert.Same(page.SectionView, page.AdvancedView);

            page.ChooseHeader(AisleLine, 0, extend: false);
            var key = page.AdvancedView.Key;
            Assert.Equal((PickTowerViewKind.Section, AisleLine), (key.Kind, PickTowerLayout.Of(page.Rack!).CutLineOf(key.Number)));
            Assert.StartsWith("Corte del frente " + key.Number, page.AdvancedCaption, StringComparison.Ordinal);
            Assert.Equal(1, page.SectionView.Key.Number); // the one of «Matriz» stays

            double Tallest() => page.AdvancedView.Plan.Flatten().Instances.Where(piece => piece.Role == Application.Drawing.HeaderBlockRole.Post)
                .Max(piece => piece.Insertion.Y + (piece.DynamicParameters.TryGetValue("LONGITUD", out var length) ? length : 0));
            var before = Tallest();
            Put(page.HeaderHeight, "372");
            Assert.Equal(48, Tallest() - before, 3);

            // The last line is in no cut while it is as the others; with a height of its own, the cut of the last front turns to show it.
            page.ChooseHeader(34, 1, extend: false);
            Assert.Equal(before, Tallest(), 3);
            Assert.DoesNotContain("Ningún corte", page.AdvancedCaption, StringComparison.Ordinal);
            Put(page.HeaderHeight, "400");
            Assert.StartsWith("Corte del frente 34", page.AdvancedCaption, StringComparison.Ordinal);
            Assert.Equal(76, Tallest() - before, 3);

            // With two fronts and three lines of three heights, one is left out, and it says which.
            Put(page.FrontCount, "2");
            foreach (var line in new[] { 0, 1, 2 })
            {
                page.ChooseHeader(line, 1, extend: false);
                Put(page.HeaderHeight, (350 + 10 * line).ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            var hidden = Assert.Single(PickTowerLayout.Of(page.Rack!).LinesInNoCut);
            page.ChooseHeader(hidden, 1, extend: false);
            Assert.EndsWith(" Ningún corte muestra P" + (hidden + 1) + ".", page.AdvancedCaption, StringComparison.Ordinal);
            Assert.Contains(page.Warnings, text => text.Contains("ningún corte muestra las alturas de P" + (hidden + 1), StringComparison.Ordinal));
        }

        [Fact]
        public void AVariableGivesTheHeightOfAllTheHeadersChosen()
        {
            var rack = Linked(page =>
            {
                page.ChooseAisleHeaders();
                Put(page.HeaderHeight, "=ALTO + 183");
                Assert.Equal((372.0, 32), (page.Rack!.HeaderHeights[0].Height, page.Rack!.ValueLinks.Count));
                Assert.Equal("=ALTO + 183", page.HeaderHeight.Text);

                // One of them by hand: only that one lets go of the variable.
                page.ChooseHeader(AisleLine, 0, extend: false);
                Assert.True(page.HeaderHeight.Linked.Unlink());
                Put(page.HeaderHeight, "360");
                Assert.Equal(31, page.Rack!.ValueLinks.Count);
            });

            var rig = new Rig();
            var opened = rig.Open(rack, Register(alto: 201));
            Assert.Equal((360.0, 384.0), (opened.Rack!.HeaderHeights.Min(own => own.Height), opened.Rack!.HeaderHeights.Max(own => own.Height)));
            Assert.True(opened.IsDirty);
        }

        // ------------------------------------------------------------------ «Pisos en los pasillos»

        [Fact]
        public void TheFloorsOfTheAislesHaveTheirFields()
        {
            var page = new Rig().New();
            Assert.True(page.HasFloors); // the example has them
            Assert.Equal(("4", "3", "3", "48"), (page.FloorPeralte.Text, page.FloorJoists.Text, page.FloorRails.Text, page.FloorRailHeight.Text));
            Assert.Equal(new[] { "Cubierta", "Larguero de las orillas", "Larguero de en medio" }, page.FloorChoices.Select(list => list.Label));

            // The covers of the mezzanine, and how much is walked on.
            Assert.Equal(new[] { "Rejilla", "Aglomerado 38 mm", "MDF", "Resindek", "Lámina antiderrapante", "Losacero", "Sin cubierta" },
                ListOf(page.FloorChoices, "Cubierta").Options.Select(option => option.Label));
            Assert.Matches("^1[0-9]{2}(\\.[0-9])? m²$", page.Calculated.Single(item => item.Label == "Piso de los pasillos").Value);

            // «Automático» says which one it takes, and when the catalog still has none of that shape for the troquel of the post.
            // The pieces of round troquel of docs/guias/piezas-troquel-redondo.md change it by themselves the day they are in the catalog.
            var catalog = Catalog.Value;
            var round = RackTroqueles.BeamsFor(catalog, RackTroquel.Redondo).Select(beam => beam.Label).ToList();
            var hasAngle = RackTroqueles.BeamFor(catalog, RackTroquel.Redondo, RackLargueroShape.EscalonConAngulo) != null;
            var inner = ListOf(page.FloorChoices, "Larguero de en medio");
            Assert.Contains("Larguero escalon troquel redondo", round);
            Assert.Equal(round.Prepend("Automático"), inner.Options.Select(option => option.Label));
            Assert.Equal(!hasAngle, inner.Hint.Contains("el catálogo todavía no tiene el larguero escalón con ángulo de troquel redondo", StringComparison.Ordinal));
            Assert.DoesNotContain("todavía", ListOf(page.FloorChoices, "Larguero de las orillas").Hint, StringComparison.Ordinal);

            Put(page.FloorPeralte, "5");
            Put(page.FloorJoists, "0");
            Put(page.FloorRails, "2");
            Put(page.FloorRailHeight, "42");
            Pick(ListOf(page.FloorChoices, "Cubierta"), "Lámina antiderrapante");
            Pick(ListOf(page.FloorChoices, "Larguero de las orillas"), "Larguero escalon troquel redondo");
            Assert.Equal(new PickTowerFloors { IsOn = true, BeamPeralte = 5, Joists = 0, Rails = 2, RailHeight = 42, Deck = PickTowerDeck.Sheet, EdgeBeamId = "LARGUERO_ESCALON_TROQUEL_REDONDO" }, page.Rack!.Floors);
            Pick(ListOf(page.FloorChoices, "Larguero de las orillas"), "Automático");
            Assert.Null(page.Rack!.Floors.EdgeBeamId);

            // Each level may have its own elevation; empty, the one of its beds.
            Assert.Equal(("Piso del nivel 2", "", "189"), (page.Levels[1].Floor.Name, page.Levels[1].Floor.Text, page.Levels[1].Floor.Placeholder));
            Put(page.Levels[1].Floor, "193.8");
            Assert.Equal(193.8, page.Rack!.Floors.ElevationAt(2));
            Put(page.Levels[1].Floor, "");
            Assert.Null(page.Rack!.Floors.ElevationAt(2));

            // What cannot be is said; off, nothing of it is asked.
            page.FloorJoists.Text = "21";
            Assert.True(page.FloorJoists.HasProblem || page.FloorJoists.Linked.Error.Length > 0);
            page.FloorJoists.Linked.Cancel();
            page.HasFloors = false;
            Assert.False(page.Rack!.Floors.IsOn);
            Assert.All(new[] { page.FloorPeralte, page.FloorJoists, page.FloorRails, page.FloorRailHeight, page.Levels[0].Floor }, field => Assert.False(field.IsEnabled, field.Name));
        }

        [Fact]
        public void EachLevelOfEachAisleHasItsFloorInMatriz()
        {
            var page = new Rig().New();
            page.ChooseCell(1, 1, extend: false);
            Assert.False(page.OffersChosenFloor); // a front with beds

            page.ChooseCell(7, 1, extend: false);
            Assert.Equal((true, true, (bool?)true, ""), (page.OffersChosenFloor, page.CanEditChosenFloor, page.ChosenFloor, page.ChosenFloorNote));
            Assert.Equal("piso", page.MatrixCell(7, 1).Text);
            page.ChosenFloor = false;
            Assert.Equal(new[] { new PickTowerFloorCell(7, 1) }, page.Rack!.Floors.Without);
            Assert.NotEqual("piso", page.MatrixCell(7, 1).Text);

            // Some do and some do not: a click puts it in all of them.
            page.ChooseFront(7, extend: false);
            Assert.Null(page.ChosenFloor);
            Assert.Contains("Unos lo llevan", page.ChosenFloorNote, StringComparison.Ordinal);
            page.ChosenFloor = true;
            Assert.Empty(page.Rack!.Floors.Without);

            // The floor of the building is not one of these, nor is there any with the floors off.
            page.ChooseCell(7, 0, extend: false);
            Assert.Equal((true, false), (page.OffersChosenFloor, page.CanEditChosenFloor));
            Assert.Contains("piso del edificio", page.ChosenFloorNote, StringComparison.Ordinal);
            page.ChooseCell(7, 2, extend: false);
            page.HasFloors = false;
            Assert.False(page.CanEditChosenFloor);
            Assert.Contains("actívalo en «Rack»", page.ChosenFloorNote, StringComparison.Ordinal);
        }

        [Fact]
        public void TheFloorsTakeTheVariablesOfTheDrawing()
        {
            var rack = Linked(page =>
            {
                Enter(page.HasFloorsLink, "=SI");
                Put(page.FloorJoists, "=T - 5");
                Put(page.FloorRailHeight, "=FONDO");
                Put(page.Levels[1].Floor, "=ALTO + 4");
                Assert.False(page.CanWriteHasFloors);
                Assert.Equal((true, 3, 44.0, (double?)193), (page.Rack!.Floors.IsOn, page.Rack!.Floors.Joists, page.Rack!.Floors.RailHeight, page.Rack!.Floors.ElevationAt(2)));
            });

            var opened = new Rig().Open(rack, Register(fondo: 40, alto: 191, t: 9));
            Assert.Equal((4, 40.0, (double?)195), (opened.Rack!.Floors.Joists, opened.Rack!.Floors.RailHeight, opened.Rack!.Floors.ElevationAt(2)));
            Assert.False(new Rig().Open(rack, Register(yes: false)).Rack!.Floors.IsOn);

            // A level taken away takes its variable; the one over it keeps its own.
            opened.RemoveLevel(opened.Levels[0]);
            Assert.Equal((double?)195, opened.Rack!.Floors.ElevationAt(1));
            Assert.Contains("picktower.level.floor@1", opened.Rack!.ValueLinks.Keys);
        }

        // ------------------------------------------------------------------ «Poste»

        [Fact]
        public void ThePostIsChosenBesideTheTypeAndDecidesTheLargueros()
        {
            var page = new Rig().New();
            var post = ListOf(page.HeaderChoices, "Poste");
            Assert.Equal(3, post.Options.Count); // the two channels of the catalog, and «Variable…», which says why it cannot be here
            Assert.Equal("De troquel redondo.", post.Hint);
            var narrow = Catalog.Value.StructuralPostProfiles.Single(one => one.Width == 3);
            Pick(post, narrow.Label);
            Assert.Equal(narrow.Id, page.Rack!.PostId);
            Pick(ListOf(page.FloorChoices, "Larguero de las orillas"), "Larguero escalon troquel redondo");

            // Another type of header: its post, and the larguero that does not go on it goes back to «Automático», and it is said.
            Pick(ListOf(page.HeaderChoices, "Tipo de cabecera"), "Formada");
            Assert.Equal((FrameConstruction.Formed, (string?)null, (string?)null), (page.Rack!.Construction, page.Rack!.PostId, page.Rack!.Floors.EdgeBeamId));
            Assert.Equal(PickTowerPageViewModel.BeamsTakenBackText, page.StatusText);
            Assert.Equal(("De troquel gota de agua.", Omega), (ListOf(page.HeaderChoices, "Poste").Hint, ListOf(page.HeaderChoices, "Poste").SelectedValue));
            Assert.Equal(6, ListOf(page.FloorChoices, "Larguero de en medio").Options.Count); // «Automático» and the five of three rivets
            Assert.DoesNotContain("todavía", ListOf(page.FloorChoices, "Larguero de en medio").Hint, StringComparison.Ordinal);
            Put(page.FloorJoists, "4");
            Assert.NotEqual(PickTowerPageViewModel.BeamsTakenBackText, page.StatusText); // the next change takes the notice away
        }

        [Fact]
        public void AVariableGivesThePostOfAFormedCabecera()
        {
            var register = Variables(Variable(1, "POSTE", VariableType.ChoicePost, null, Omega));
            var page = new Rig().New(register);
            var locked = Assert.Single(ListVariables.Under(new object?[] { ListOf(page.HeaderChoices, "Poste") })); // as in a Dinámico
            Assert.Equal((true, SelectiveEditorViewModel.StructuralPostText), (locked.IsReadOnly, locked.Hint));
            Pick(ListOf(page.HeaderChoices, "Tipo de cabecera"), "Formada");
            var field = Assert.Single(ListVariables.Under(new object?[] { ListOf(page.HeaderChoices, "Poste") }));
            Enter(field, "=POSTE");
            Assert.Equal((Omega, "picktower.post"), (page.Rack!.PostId, Assert.Single(page.Rack!.ValueLinks.Keys)));
        }

        [Fact]
        public void ATowerSavedWithALargueroThatDoesNotGoSaysItAndIsNotInserted()
        {
            var rack = Tower3 with { Floors = Tower3.Floors with { EdgeBeamId = "LARGUERO_ESCALON_CAL14_3_REMACHES" } };
            var page = new Rig().Open(rack, Register());
            Assert.Contains("no va en troquel redondo", Assert.Single(page.Errors), StringComparison.Ordinal);
            Assert.Equal((false, false), (page.IsValid, page.CanUpdate));
            Assert.NotNull(page.SectionView); // the rest of the tower is still seen
            Assert.Contains("sin el piso de los pasillos", page.SectionCaption, StringComparison.Ordinal);
            var edge = ListOf(page.FloorChoices, "Larguero de las orillas");
            Assert.Equal("LARGUERO_ESCALON_CAL14_3_REMACHES", edge.SelectedValue);
            Pick(edge, "Automático");
            Assert.Equal((0, true), (page.Errors.Count, page.IsValid));
        }

        // ------------------------------------------------------------------ the view (WPF in STA, no window shown)

        [Fact]
        public void TheTableOfHeightsIsChosenWithItsButtonsAndItsCutIsDrawn()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var page = rig.New();
                var view = new PickTowerPageView(page);
                void See(int tab)
                {
                    page.SelectedTab = tab;
                    view.Refresh(evenUnseen: true);
                    Lay(view);
                }

                static void Click(ButtonBase button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                static string Says(Button button) => Descendants<TextBlock>(button).First().Text;
                See(PickTowerPageViewModel.AdvancedTabIndex);
                Assert.Equal("324", Says(view.HeaderButton(AisleLine, 0)));
                Assert.False(Descendants<TextBox>(view.TowerHeaderHeightField).First().IsEnabled);

                var other = view.HeaderButton(0, 0);
                Click(view.HeaderButton(AisleLine, 0));
                Put(page.HeaderHeight, "372");
                See(PickTowerPageViewModel.AdvancedTabIndex);
                Assert.Equal(("372", "324"), (Says(view.HeaderButton(AisleLine, 0)), Says(other)));
                Assert.Equal((2.0, 1.0), (view.HeaderButton(AisleLine, 0).BorderThickness.Left, other.BorderThickness.Left));
                Assert.Same(other, view.HeaderButton(0, 0)); // the same buttons
                Assert.NotSame(view.HeaderButton(AisleLine, 0).Background, other.Background);
                Assert.Equal("Cabecera 1 de P7", view.TowerChosenHeadersText.Text, ignoreCase: true);
                Assert.True(view.AdvancedPainted.Pieces > 0);
                Click(view.TowerAisleHeadersButton);
                Assert.Equal(32, page.ChosenHeaders.Count);
                Click(view.LineButton(0));
                Assert.Equal(8, page.ChosenHeaders.Count);
                Assert.True(view.TowerResetHeightsButton.IsEnabled);
                Click(view.TowerResetHeightsButton);
                Assert.Empty(page.Rack!.HeaderHeights);

                // A blank front at the end: its line has no posts and its buttons are off.
                page.ChooseFront(34, extend: false);
                page.FrontUse = page.FrontUses.Single(use => use.Value == PickTowerFrontUse.Blank);
                See(PickTowerPageViewModel.AdvancedTabIndex);
                Assert.Equal((false, true), (view.HeaderButton(34, 0).IsEnabled, view.HeaderButton(33, 0).IsEnabled));

                // «Rack» hides the fields of the floors with the box off, and «Matriz» has the one of the aisle.
                See(PickTowerPageViewModel.RackTabIndex);
                Assert.Equal(Visibility.Visible, view.TowerFloorsPanel.Visibility);
                view.TowerHasFloors.IsChecked = false;
                See(PickTowerPageViewModel.RackTabIndex);
                Assert.Equal((false, Visibility.Collapsed), (page.Rack!.Floors.IsOn, view.TowerFloorsPanel.Visibility));
                page.HasFloors = true;
                page.ChooseCell(7, 2, extend: false);
                See(PickTowerPageViewModel.MatrixTabIndex);
                Assert.Equal((Visibility.Visible, (bool?)true, "piso"), (view.TowerChosenFloorPanel.Visibility, view.TowerChosenFloorBox.IsChecked, Says(view.CellButton(7, 2))));
                view.TowerChosenFloorBox.IsChecked = false;
                Assert.Equal(new[] { new PickTowerFloorCell(7, 2) }, page.Rack!.Floors.Without);
                page.ChooseCell(1, 2, extend: false);
                See(PickTowerPageViewModel.MatrixTabIndex);
                Assert.Equal(Visibility.Collapsed, view.TowerChosenFloorPanel.Visibility);
            });
        }
    }
}
