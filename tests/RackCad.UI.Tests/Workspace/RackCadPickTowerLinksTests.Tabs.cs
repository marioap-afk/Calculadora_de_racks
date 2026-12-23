#nullable enable
using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using RackCad.Application.BomItems;
using RackCad.Application.CustomProperties;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.Domain.Systems.PickTower.PickTowerSide;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-79 Lote 9 (ADR-0081): the page «Torre de picking» has the tabs of the other editors: Rack, Matriz, Extremos y seguridad, Avanzado, Partidas
    /// del BOM and Propiedades. «Extremos y seguridad» is the shared table by post and its inspector, with the guide of the entrance by cell; the
    /// items of the BOM and the properties go with the insertion, with «Actualizar» and with «Actualizar todo».
    /// </summary>
    public sealed partial class RackCadPickTowerLinksTests
    {
        private static readonly string Spacer = BomPieces.Of(Catalog.Value).First(piece => piece.Category == SelectiveBomBuilder.Separador).Id;

        private static SelectiveSafetySelection? Safety(PickTowerPageViewModel page, string family) =>
            page.Rack!.Safety.SingleOrDefault(selection => RackCadSafetyEdit.Selected(new[] { selection }, Catalog.Value, family) != null);

        private static RackCadSafetyPanelViewModel SafetyOf(PickTowerPageViewModel page)
        {
            page.SelectedTab = PickTowerPageViewModel.SafetyTabIndex;
            return page.SafetyPanel;
        }

        private static BomItemRowItem AddItem(PickTowerPageViewModel page, string formula, string? piece = null)
        {
            page.SelectedTab = PickTowerPageViewModel.ItemsTabIndex;
            page.ItemsTab.AddItem();
            var row = page.ItemsTab.Items.Last();
            row.PieceId = piece ?? Spacer;
            row.Formula = formula;
            page.ItemsTab.CommitItems();
            return row;
        }

        private static void AddProperty(PickTowerPageViewModel page, string name, string value)
        {
            page.PropertiesTab.AddProperty();
            var row = page.PropertiesTab.Properties.Last();
            row.Name = name;
            row.Value = value;
            page.PropertiesTab.CommitProperties();
        }

        private static RackPropertiesRead Properties(params (string Name, string Value)[] rows) => new(true, false, null,
            rows.Select((row, i) => new CustomPropertyDraftEntry("6f1c2a3b-0000-4000-8000-0000000000" + (i + 10), row.Name, row.Value)).ToList(),
            Array.Empty<RackPropertiesViewSummary>(), 1, "fp");

        private static PickTowerPageViewModel OpenWith(Rig rig, RackPropertiesRead? properties, params BomItemDocument[] items)
        {
            rig.Window.OpenRack("TOR-1");
            rig.Window.EditPickTowerHere();
            rig.Door.AnswerRead(new PickTowerDesignRead(rig.Door.TowerReads.Last().RequestId, "TOR-1", true, "Torre 3", SafeTower3, null)
            {
                Variables = Register(), Templates = Array.Empty<DrawingCabeceraTemplate>(), Properties = properties, BomItems = items,
            });
            return rig.Page;
        }

        private static PickTowerRack SafeTower3 => PickTowerExample.Create(Catalog.Value) with { Name = "Torre 3" };

        // ------------------------------------------------------------------ the tabs

        [Fact]
        public void TheTabsAreTheOnesOfTheOtherEditorsAndTheFirstSeenIsMatriz()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new PickTowerPageView(rig.New());
                Lay(view);
                Assert.Equal(new[] { "Rack", "Matriz", "Extremos y seguridad", "Avanzado", "Túneles", "Partidas del BOM", "Propiedades" }, // Lote 16: «Túneles»
                    view.Tabs.Items.Cast<TabItem>().Select(tab => tab.Header as string ?? string.Empty));
                Assert.Same(view.MatrixTab, view.Tabs.SelectedItem);

                // What each tab has is only in it: one thing at a time.
                (TabItem Tab, FrameworkElement[] Has)[] places =
                {
                    (view.RackTab, new FrameworkElement[] { view.TowerIntroText, view.TowerLevelsList, view.TowerPreviewViewBox, view.TowerCalculatedList }),
                    (view.MatrixTab, new FrameworkElement[] { view.TowerMatrix, view.TowerLoadBox, view.TowerGuideBox, view.InspectorPanel }),
                    (view.SafetyTab, new FrameworkElement[] { view.SafetyTable, view.SafetyInspector, view.ExtremeList, view.TowerGuideEverywhereButton }),
                    (view.AdvancedTab, new FrameworkElement[] { view.TowerModulesList, view.TowerBothSidesBox, view.TowerAdvancedCanvas }),
                    (view.TunnelsTab, new FrameworkElement[] { view.TowerHasSteel, view.TowerSteelTemplatesText, view.TowerReadSteelButton }),
                };
                foreach (var (tab, _) in places)
                {
                    view.Tabs.SelectedItem = tab;
                    Assert.Equal(view.Tabs.Items.IndexOf(tab), rig.Page.SelectedTab);
                    view.Refresh(evenUnseen: true);
                    Lay(view);
                    foreach (var (other, has) in places)
                        foreach (var element in has)
                            Assert.True(view.IsAncestorOf(element) == ReferenceEquals(tab, other), element.Name + " in " + tab.Name);
                }

                Assert.NotEmpty(view.TowerAdvancedCanvas.Children); // the cut beside the list of modules

                // A measure that does not fit is said over the tabs, in whichever is seen; a text that is no number, in the head, with its field.
                rig.Page.HeaderDepth.Text = "1";
                view.Refresh(evenUnseen: true);
                Lay(view);
                Assert.True(view.IsAncestorOf(view.TowerErrorsPanel) && !view.Tabs.IsAncestorOf(view.TowerErrorsPanel));
                Assert.Equal(Visibility.Visible, view.TowerErrorsPanel.Visibility);
                rig.Page.HeaderDepth.Text = "x";
                Lay(view);
                Assert.Contains("Fondo de cabecera", view.TowerHeadReasonText.Text, StringComparison.Ordinal);
            });
        }

        [Fact]
        public void AnotherTowerOpensInMatrizAndTheSameOneStaysWhereItWas()
        {
            var rig = new Rig();
            rig.New();
            rig.Page.SelectedTab = PickTowerPageViewModel.AdvancedTabIndex;
            rig.Open(Tower3, Register());
            Assert.Equal(PickTowerPageViewModel.MatrixTabIndex, rig.Page.SelectedTab);

            rig.Page.SelectedTab = PickTowerPageViewModel.AdvancedTabIndex;
            rig.Window.OpenRack("TOR-1");
            rig.Window.EditPickTowerHere();
            rig.Door.AnswerTower(Tower3, Register());
            Assert.Equal(PickTowerPageViewModel.AdvancedTabIndex, rig.Page.SelectedTab);

            // Closed, the page starts over with a new one, in «Matriz».
            rig.Page.RequestClose();
            Assert.Equal((true, PickTowerPageViewModel.MatrixTabIndex), (rig.Page.IsNewTower, rig.Page.SelectedTab));
        }

        [Fact]
        public void ShiftChoosesARangeOfCellsFrontsOrLevels()
        {
            var page = new Rig().New();
            page.ChooseCell(2, 1, extend: false);
            page.ChooseCellRange(4, 2);
            Assert.Equal(6, Enumerable.Range(1, 34).Sum(front => Enumerable.Range(0, 4).Count(level => page.MatrixCell(front, level).IsSelected)));
            Assert.True(page.MatrixCell(3, 2).IsSelected && !page.MatrixCell(5, 1).IsSelected && !page.MatrixCell(3, 3).IsSelected);

            // Another «Mayús+clic» starts from the same first cell, also when the range went back from it.
            page.ChooseCell(4, 2, extend: false);
            page.ChooseCellRange(2, 1);
            page.ChooseCellRange(5, 3);
            Assert.Equal(4, Enumerable.Range(1, 34).Sum(front => Enumerable.Range(0, 4).Count(level => page.MatrixCell(front, level).IsSelected)));
            Assert.True(page.MatrixCell(4, 2).IsSelected && page.MatrixCell(5, 3).IsSelected);

            page.ChooseFront(3, extend: false);
            page.ChooseFrontRange(5);
            Assert.True(page.MatrixCell(4, 0).IsSelected && page.MatrixCell(5, 3).IsSelected && !page.MatrixCell(6, 3).IsSelected && !page.MatrixCell(2, 3).IsSelected);
        }

        // ------------------------------------------------------------------ «Extremos y seguridad»

        [Fact]
        public void ANewTowerBringsItsSafetyAndAnOldOneOpensWithNone()
        {
            var page = new Rig().New();
            Assert.Equal(RackCadSafetyEdit.FamiliesOf(RackCadSafetySystem.Dynamic), page.SafetyPanel.Families); // the botas, the guards, the deflectors, the defenses and the guides
            Assert.Equal(5, page.SafetyPanel.Families.Count);
            Assert.All(page.SafetyPanel.Families, family => Assert.NotNull(Safety(page, family)));
            Assert.False(page.IsDirty);

            // A tower drawn before this lot: nothing of it appears by opening it, and each family is added in the inspector.
            var rig = new Rig();
            var old = rig.Open(Tower3, Register());
            Assert.Empty(Tower3.Safety);
            var panel = SafetyOf(old);
            Assert.Empty(old.ExtremeLines);
            Assert.Equal((false, "Limpio"), (old.IsDirty, old.StateText));
            panel.Pick(SelectiveSafetyDefaults.BotaType);
            Assert.True(panel.Inspector.HasNoVariant);
            panel.Inspector.Variant.SelectedValue = panel.Inspector.Variant.Options.First(option => option.Value != RackCadSafetyPanelViewModel.NoVariant).Value;
            Assert.Equal((1, true), (old.Rack!.Safety.Count, old.IsDirty));
            Assert.StartsWith("Botas: ", Assert.Single(old.ExtremeLines), StringComparison.Ordinal);
            old.Discard();
            Assert.Empty(old.Rack!.Safety);
        }

        [Fact]
        public void TheTableByPostTalksOfTheSidesOfTheTowerAndWritesItsSafety()
        {
            var page = new Rig().New();
            var panel = SafetyOf(page);
            Assert.Equal((35 + 1, "P1", "extremo", "P2", "intermedio"), (panel.Table.Count, panel.Table[0].Post, panel.Table[0].Kind, panel.Table[1].Post, panel.Table[1].Kind));
            Assert.Equal(("Defensa lado A (in)", "Defensa lado B (in)", true, true), (panel.DefenseExitHeader, panel.DefenseEntranceHeader, panel.ShowsDefense, panel.ShowsGuides));
            Assert.Equal(new[] { "Piso", "N1", "N2", "N3" }, panel.Table[1].Deflectors.Levels.Select(level => level.Text));

            // The bota of a post.
            Assert.False(panel.Table[0].Boots.HasChoice); // the lateral guard replaces it, at the two sides
            var boots = page.Rack!.Safety;
            var boot = panel.Table[1].Boots.Choice!;
            Assert.Contains(boot.Options, option => option.Label == "Lado A");
            boot.SelectedValue = boot.Options.Single(option => option.Label == "Lado A").Value;
            Assert.Contains("1 pieza", panel.Table[1].Boots.Sub, StringComparison.Ordinal);
            Assert.True(panel.Table[1].Boots.IsOwn);
            Assert.NotSame(boots, page.Rack!.Safety); // the tower took a copy
            Assert.True(page.IsDirty);

            // The guard of the ends: by the rule, until a post has its own.
            Assert.Equal("Regla de los extremos", panel.Table[0].SideGuard.Sub);
            Assert.True(PickTowerSafetyRules.GuardFollowsRule(Safety(page, SelectiveSafetyDefaults.LateralType)));
            var guard = panel.Table[0].SideGuard.Choice!;
            guard.SelectedValue = guard.Options.Single(option => option.Label == "No lleva").Value;
            Assert.False(PickTowerSafetyRules.GuardFollowsRule(Safety(page, SelectiveSafetyDefaults.LateralType)));
            Assert.Equal(RackCadSafetyPanelViewModel.TowerGuardByPostText, page.StatusText);
            Assert.True(panel.Table[0].Boots.HasChoice);

            // The deflector of a level of a post.
            var level = panel.Table[1].Deflectors.Levels[0];
            Assert.True(level.IsOn && level.IsEnabled);
            level.Toggle();
            Assert.False(panel.Table[1].Deflectors.Levels[0].IsOn);

            // The defense of a post: 12 in by itself at the ends, the one written anywhere.
            Assert.True(panel.Table[0].DefenseExit.IsOn);
            Assert.Equal("Automática · 12 in", panel.Table[0].DefenseExit.Sub);
            Assert.Equal("Automática · 36 in", panel.Table[1].DefenseEntrance.Sub);
            Assert.Equal(36, PickTowerSafetyRules.DefenseAt(Safety(page, SelectiveSafetyDefaults.DefensaType), page.Rack!, 1, B));
            var length = panel.Table[1].DefenseEntrance.Length;
            length.Text = "50";
            length.Commit();
            Assert.Equal((string.Empty, "50", "Propia"), (length.Error, length.Text, panel.Table[1].DefenseEntrance.Sub));
            Assert.Equal(50, PickTowerSafetyRules.DefenseAt(Safety(page, SelectiveSafetyDefaults.DefensaType), page.Rack!, 1, B));
            panel.Table[1].DefenseExit.IsOn = false;
            Assert.Equal("Sin defensa", panel.Table[1].DefenseExit.Sub);
            Assert.Equal((0.0, 50.0), (PickTowerSafetyRules.DefenseAt(Safety(page, SelectiveSafetyDefaults.DefensaType), page.Rack!, 1, A),
                PickTowerSafetyRules.DefenseAt(Safety(page, SelectiveSafetyDefaults.DefensaType), page.Rack!, 1, B)));
            EveryPostSaysWhatIsDrawn(page);
        }

        // What each row says it has is what the plans put at its post, in every column.
        private static void EveryPostSaysWhatIsDrawn(PickTowerPageViewModel page)
        {
            var pieces = new PickTowerPlans(page.Rack!, Catalog.Value).Safety.Pieces;
            var rows = SafetyOf(page).Table.Where(row => !row.IsTotal).ToList();
            foreach (var row in rows)
            {
                var line = int.Parse(row.Post.Substring(1)) - 1;
                int At(string family, PickTowerSide? side = null) => pieces.Count(piece => piece.Line == line && piece.Family == family && (side == null || piece.Side == side));
                Assert.Equal((row.Post, At(SelectiveSafetyDefaults.DefensaType, A) > 0, At(SelectiveSafetyDefaults.DefensaType, B) > 0), (row.Post, row.DefenseExit.IsOn, row.DefenseEntrance.IsOn));
                Assert.Equal((row.Post, At(SelectiveSafetyDefaults.DesviadorType) > 0), (row.Post, row.Deflectors.Levels.Any(level => level.IsOn && level.IsEnabled)));
                var guards = At(SelectiveSafetyDefaults.LateralType);
                Assert.Equal((row.Post, guards > 0), (row.Post, row.SideGuard.Choice != null && row.SideGuard.Choice.Options.Single(o => Equals(o.Value, row.SideGuard.Choice.SelectedValue)).Label != "No lleva"));
                Assert.True(At(SelectiveSafetyDefaults.BotaType) > 0 || !row.Boots.HasChoice || row.Boots.Sub.StartsWith("0", StringComparison.Ordinal), row.Post + ": " + row.Boots.Sub);
            }
        }

        [Fact]
        public void EveryPostOfATowerWithTunnelsAislesAndGapsSaysWhatIsDrawn()
        {
            var page = new Rig().New();
            EveryPostSaysWhatIsDrawn(page);
            foreach (var front in new[] { 1, 15 })
            {
                page.ChooseFront(front, extend: false);
                page.FrontUse = page.FrontUses.Single(use => use.Label == "En blanco");
            }

            Assert.True(page.IsValid, string.Join(" ", page.Errors));
            EveryPostSaysWhatIsDrawn(page);
            page.RemoveTunnel(page.Tunnels[0]);
            Assert.True(page.IsValid, string.Join(" ", page.Errors));
            EveryPostSaysWhatIsDrawn(page);
        }

        [Fact]
        public void OverATunnelAcrossTheTableOffersNothingOfTheFloor()
        {
            var page = new Rig().New();
            var panel = SafetyOf(page);

            // The tunnels of the example go from the fronts 9 to 13 and 23 to 27 of side B: the posts 10 to 13 stand on the first one there.
            var over = panel.Table[10];
            Assert.Equal((false, false), (PickTowerSafetyRules.StandsOnFloor(page.Rack!, 10, B), over.DefenseEntrance.IsEnabled));
            Assert.Equal("—Sobre el túnel", over.DefenseEntrance.Text + over.DefenseEntrance.Sub);
            Assert.True(over.DefenseExit.IsEnabled);
            Assert.StartsWith("1 ", over.Boots.Sub, StringComparison.Ordinal);
        }

        [Fact]
        public void TheGuideIsOfTheCellsChosenAndTheMatrixMarksIt()
        {
            var page = new Rig().New();
            Assert.True(page.MatrixCell(1, 3).HasGuide);  // a bed from side to side
            Assert.False(page.MatrixCell(1, 1).HasGuide); // a Push Back has no entrance of its own
            page.ChooseCell(1, 1, extend: false);
            Assert.Equal((false, false), (page.CanEditChosenGuide, page.ChosenGuide));
            Assert.Equal("La llevan los dinámicos, también los de lado a lado, en el lado por donde se cargan.", page.ChosenGuideNote); // Lote 13

            page.ChooseLevel(3, extend: false);
            Assert.Equal((true, true, "Guía de entrada"), (page.CanEditChosenGuide, page.ChosenGuide, page.ChosenGuideLabel));
            page.ChooseCell(2, 3, extend: false);
            page.ChosenGuide = false;
            Assert.Equal((false, true, false), (page.ChosenGuide, page.MatrixCell(1, 3).HasGuide, page.MatrixCell(2, 3).HasGuide));
            Assert.Equal("Guía de entrada en 31 de 32 camas.", page.GuideSummary);

            // With some on and some off, a click puts it in all of them.
            page.ChooseLevel(3, extend: false);
            Assert.Null(page.ChosenGuide);
            Assert.Contains("varía", page.ChosenGuideLabel, StringComparison.Ordinal);
            page.ChosenGuide = false;
            Assert.Equal((true, "Guía de entrada en todas las camas que la llevan (32)."), (page.ChosenGuide, page.GuideSummary));

            page.GuideNowhere();
            Assert.Equal(("Guía de entrada en ninguna cama.", false), (page.GuideSummary, page.MatrixCell(1, 3).HasGuide));
            Assert.DoesNotContain(SafetyOf(page).Table, row => row.Guides.Any(digit => digit is >= '1' and <= '9'));
            page.GuideEverywhere();
            Assert.True(page.MatrixCell(1, 3).HasGuide);

            // With no bed that takes it, the summary says which ones do (Lote 13: the bed from face to face is a Dinámico).
            page.ChooseLevel(3, extend: false);
            page.CellLoad = page.Loads.Single(o => o.Value == PickTowerLoad.Nothing);
            Assert.Equal("Ninguna cama la lleva: la llevan los dinámicos, también los de lado a lado.", page.GuideSummary);
        }

        [Fact]
        public void TheViewShowsTheTableTheInspectorAndTheMarkOfTheGuide()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new PickTowerPageView(rig.New());
                view.Refresh(evenUnseen: true);
                Lay(view);
                bool Marked(int front, int level) => Descendants<TextBlock>(view.CellButton(front, level)).Any(text => text.Text == "G" && text.IsVisibleIn(view));
                Assert.True(Marked(1, 3) && !Marked(1, 1));
                Assert.EndsWith(", con guía de entrada", AutomationProperties.GetName(view.CellButton(1, 3)), StringComparison.Ordinal);

                view.CellButton(2, 3).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                view.TowerGuideBox.IsChecked = false;
                view.Refresh(evenUnseen: true);
                Lay(view);
                Assert.False(Marked(2, 3));

                view.Tabs.SelectedItem = view.SafetyTab;
                Lay(view);
                Assert.Equal(35 + 1, Descendants<ContentPresenter>(view.SafetyTable).Select(item => item.Content).OfType<RackCadSafetyRowItem>().Distinct().Count());
                Assert.Contains(Descendants<TextBlock>(view.SafetyInspector), text => text.Text == "Variante y medidas");
                Assert.Equal("Guía de entrada en 31 de 32 camas.", view.TowerGuideSummaryText.Text);
                view.TowerGuideNowhereButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.False(rig.Page.MatrixCell(1, 3).HasGuide);
                view.TowerGuidePickButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Equal(SelectiveSafetyDefaults.GuiaType, rig.Page.SafetyPanel.Family);
                view.TowerGuideEverywhereButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.True(rig.Page.MatrixCell(2, 3).HasGuide);
            });
        }

        // The table is made again with the tower: a front more is a post more, and a tower with an error keeps the last one, which is not edited.
        [Fact]
        public void TheTableFollowsTheTower()
        {
            var page = new Rig().New();
            var panel = SafetyOf(page);
            page.FrontCount.Text = "36";
            Assert.Equal(37 + 1, panel.Table.Count);
            Assert.Equal(("P37", "extremo"), (panel.Table[36].Post, panel.Table[36].Kind));
            page.HeaderDepth.Text = "1";
            Assert.False(page.IsValid);
            Assert.DoesNotContain(panel.Table, row => row.DefenseExit.IsEnabled);
        }

        // ------------------------------------------------------------------ «Partidas del BOM» and «Propiedades»

        [Fact]
        public void TheItemsAndThePropertiesOfANewTowerGoWithItsInsertion()
        {
            var rig = new Rig();
            var page = rig.New();
            var row = AddItem(page, "=Rack.Frentes * N");
            Assert.Equal("1,020", row.Quantity); // 34 fronts and N = 30
            AddProperty(page, "Zona", "A");
            Assert.True(page.CanInsert, page.InsertReason);

            page.Insert();
            var insert = rig.Door.Inserts.Single();
            Assert.Equal((Spacer, "Zona"), (Assert.Single(insert.BomItems!.Items).PieceId, Assert.Single(insert.Properties!.Entries).Name));
            Assert.False(page.ItemsTab.CanEditItems || page.PropertiesTab.CanEditProperties); // while AutoCAD draws it

            // It is in the drawing: the rows are its own, with nothing to write.
            rig.Door.AnswerInsert(new PickTowerInserted(insert.RequestId, true, false, "ok", RackName: "Torre 1") { RackId = "TOR-9", Properties = Properties(("Zona", "A")) });
            Assert.Equal((true, false, 1, 1), (page.IsEditingTower, page.IsDirty, page.ItemsTab.Items.Count, page.PropertiesTab.Properties.Count));
            Assert.True(page.ItemsTab.CanEditItems && page.PropertiesTab.CanEditProperties);

            // «Insertar vista…» writes no properties, as in the other editors; and no items, as nobody changed them.
            page.Insert();
            Assert.Equal((2, (RackBomItemsWrite?)null, (RackPropertiesWrite?)null), (rig.Door.Inserts.Count, rig.Door.Inserts[1].BomItems, rig.Door.Inserts[1].Properties));
        }

        [Fact]
        public void ATowerInsertedWithoutLookingAtItsTabsTakesItemsAndPropertiesLater()
        {
            var rig = new Rig();
            var page = rig.New();
            page.Insert();
            var insert = rig.Door.Inserts.Single();
            Assert.Equal(((RackBomItemsWrite?)null, (RackPropertiesWrite?)null), (insert.BomItems, insert.Properties));
            rig.Door.AnswerInsert(new PickTowerInserted(insert.RequestId, true, false, "ok", RackName: "Torre 1") { RackId = "TOR-9", Properties = Properties() });
            Assert.Equal((false, "Limpio"), (page.IsDirty, page.StateText));

            Assert.Equal("68", AddItem(page, "=Rack.Frentes*2").Quantity);
            AddProperty(page, "Zona", "A");
            Assert.True(page.CanUpdate, page.UpdateReason);
            page.UpdateTower();
            var update = rig.Door.Updates.Single();
            Assert.Equal((Spacer, "Zona", "fp"), (Assert.Single(update.BomItems!.Items).PieceId, Assert.Single(update.Properties!.Entries).Name, update.Properties.Fingerprint));
        }

        // Review of Lote 9: the tab kept the ids of the drawing that was closed, and the insertion in another one left the properties out.
        [Theory]
        [InlineData("closed")]
        [InlineData("closed while a tower of another drawing is read")]
        [InlineData("gone")]
        public void ATowerThatLosesItsDrawingKeepsItsItemsAndPropertiesAsItsOwn(string how)
        {
            var item = new Rig().New();
            AddItem(item, "=Rack.Niveles");
            var rig = new Rig();
            var page = OpenWith(rig, Properties(("Zona", "A"), ("Nave", "2")), item.ItemsTab.Draft().Single());
            void Read()
            {
                rig.Window.OpenRack("TOR-1");
                rig.Window.EditPickTowerHere();
                Assert.True(page.IsWaiting);
            }

            void Refuse() => rig.Door.AnswerRead(PickTowerDesignRead.Refused(rig.Door.TowerReads.Last().RequestId, "TOR-1", "Torre 3", PickTowerEditRules.GoneText));
            if (how == "gone")
            {
                Read();
                Refuse();
            }
            else
            {
                rig.Present(8);
                if (how != "closed") Read();
                rig.Summary.Dead.Add(Session);
                rig.Window.Refresh();
                if (how != "closed") Refuse(); // the one of the other drawing
            }

            Assert.False(page.IsWaiting);
            Assert.Equal((true, "Nueva · modificada", 1, 2), (page.IsNewTower, page.StateText, page.ItemsTab.Items.Count, page.PropertiesTab.Properties.Count));
            Assert.True(page.ItemsTab.CanEditItems && page.PropertiesTab.CanEditProperties);
            AddProperty(page, "Cliente", "X");
            if (rig.Window.IsWaitingForAutoCad) rig.Door.RefuseTemplates(); // the ones of the other drawing
            Assert.True(page.CanInsert, page.InsertReason);
            page.Insert();
            var insert = rig.Door.Inserts.Single();
            Assert.Single(insert.BomItems!.Items);
            Assert.Equal(new[] { "Zona", "Nave", "Cliente" }, insert.Properties!.Entries.Select(entry => entry.Name));
            Assert.All(insert.Properties.Entries, entry => Assert.Null(entry.Id));
            Assert.NotEqual("fp", insert.Properties.Fingerprint);
        }

        [Fact]
        public void TheOnesOfATowerOfTheDrawingAreEditedWithItAndDiscarded()
        {
            var item = new Rig().New();
            AddItem(item, "=N");
            var stored = item.ItemsTab.Draft().Single();

            var rig = new Rig();
            var page = OpenWith(rig, Properties(("Zona", "A")), stored);
            Assert.Equal((false, "=N", "30"), (page.IsDirty, page.ItemsTab.Items.Single().Formula, page.ItemsTab.Items.Single().Quantity));

            // Each makes the tower «Modificado», and «Descartar» goes back to what the drawing has.
            AddItem(page, "=Rack.Niveles");
            AddProperty(page, "Cliente", "X");
            Assert.Equal(("Modificado", true), (page.StateText, page.CanUpdate));
            page.Discard();
            Assert.Equal((false, 1, 1), (page.IsDirty, page.ItemsTab.Items.Count, page.PropertiesTab.Properties.Count));

            // Wrong ones stop the write, and it says where.
            var wrong = AddItem(page, "=Rack.Nada");
            Assert.False(page.CanUpdate);
            Assert.Contains("Partidas del BOM", page.UpdateReason, StringComparison.Ordinal);
            page.ItemsTab.RemoveItem(wrong);
            AddProperty(page, "Zona", "repetida");
            Assert.False(page.CanUpdate);
            Assert.Contains("Propiedades", page.UpdateReason, StringComparison.Ordinal);
            page.PropertiesTab.Properties.Last().Name = "Nave";
            page.PropertiesTab.CommitProperties();
            AddItem(page, "=Rack.Niveles");

            page.UpdateTower();
            var update = rig.Door.Updates.Single();
            Assert.Equal((2, 2), (update.BomItems!.Items.Count, update.Properties!.Entries.Count));
            rig.Door.AnswerUpdate(new PickTowerUpdated(update.RequestId, "TOR-1", true, "ok", "Torre 3", 9) { Properties = Properties(("Zona", "A"), ("Nave", "repetida")) });
            Assert.Equal((false, "Limpio", 2, 2), (page.IsDirty, page.StateText, page.ItemsTab.Items.Count, page.PropertiesTab.Properties.Count));

            // Properties that were not written stay to write, with the tower already in its place.
            AddProperty(page, "Turno", "1");
            page.UpdateTower();
            update = rig.Door.Updates.Last();
            Assert.Null(update.BomItems);
            rig.Door.AnswerUpdate(new PickTowerUpdated(update.RequestId, "TOR-1", true, "ok", "Torre 3", 9) { PropertiesError = "la capa está bloqueada" });
            Assert.True(page.IsDirty);
            Assert.Equal(3, page.PropertiesTab.Properties.Count);
        }

        [Fact]
        public void ACopyTakesThemAndUpdateAllWritesThem()
        {
            var made = new Rig().New();
            AddItem(made, "=N");
            var stored = made.ItemsTab.Draft().Single();

            var rig = new Rig();
            var page = OpenWith(rig, Properties(("Zona", "A")), stored);
            AddProperty(page, "Nave", "2");
            rig.Window.RequestUpdateAll();
            var item = Assert.Single(rig.Door.UpdateAlls.Single().Items);
            Assert.Equal(2, item.PickTower.Properties!.Entries.Count);
            Assert.Null(item.PickTower.BomItems);
            rig.Door.AnswerUpdateAll(new UpdateAllWritten(rig.Door.UpdateAlls.Single().RequestId, true, "ok", new[]
            {
                new UpdateAllItemResult(UpdateAllSystem.PickTower, "TOR-1", "Torre 3", UpdateAllOutcome.Applied, null,
                    new RackDesignWritten(rig.Door.UpdateAlls.Single().RequestId, "TOR-1", true, "ok", "Torre 3", null, Properties(("Zona", "A"), ("Nave", "2")))),
            }));
            Assert.Equal((false, 2), (page.IsDirty, page.PropertiesTab.Properties.Count));

            page.StopEditing();
            Assert.Equal((true, "=N", 2), (page.IsNewTower, page.ItemsTab.Items.Single().Formula, page.PropertiesTab.Properties.Count));
            Assert.All(page.PropertiesTab.Properties, row => Assert.True(row.IsNew));
            page.Insert();
            var insert = rig.Door.Inserts.Single();
            Assert.Equal((1, 2, (string?)null), (insert.BomItems!.Items.Count, insert.Properties!.Entries.Count, insert.RackId));

            // With a change in its items, «Actualizar todo» writes them too.
            var changed = new Rig();
            AddItem(OpenWith(changed, Properties(), stored), "=Rack.Niveles");
            changed.Window.RequestUpdateAll();
            Assert.Equal(2, Assert.Single(changed.Door.UpdateAlls.Single().Items).PickTower.BomItems!.Items.Count);
        }

        [Fact]
        public void TheItemsTakeTheVariablesReadBeforeAndAfterTheirTabIsSeen()
        {
            var rig = new Rig();
            var page = rig.New(); // the variables came before anybody looked at the tab
            page.SelectedTab = PickTowerPageViewModel.ItemsTabIndex;
            Assert.Equal((true, string.Empty), (page.ItemsTab.CanAddItem, page.ItemsTab.ReadOnlyText));
            Assert.Equal("34", page.ItemsTab.Measures.Single(measure => measure.Written == "Rack.Frentes").Value);

            var row = AddItem(page, "=N");
            Assert.Equal("30", row.Quantity);
            page.FrontCount.Text = "30";
            page.SelectedTab = PickTowerPageViewModel.RackTabIndex;
            page.SelectedTab = PickTowerPageViewModel.ItemsTabIndex;
            Assert.Equal("30", page.ItemsTab.Measures.Single(measure => measure.Written == "Rack.Frentes").Value);
        }

        // The door gets the tower, its items and its properties: the views of the tower with a new front have the items too.
        [Fact]
        public void ANewTowerOfTheFormedHeadersKeepsItsSafety()
        {
            var page = new Rig().New();
            var type = page.HeaderChoices[0];
            type.SelectedValue = type.Options.Single(option => option.Label == "Formada").Value;
            Assert.Equal((FrameConstruction.Formed, 5), (page.Rack!.Construction, page.Rack.Safety.Count));
            Assert.Equal(5, SafetyOf(page).Families.Count);
            Assert.Equal(5, page.ExtremeLines.Count);
        }
    }
}
