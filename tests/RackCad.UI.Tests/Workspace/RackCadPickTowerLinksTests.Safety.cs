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
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.Domain.Systems.PickTower.PickTowerSide;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-79 Lote 10: the safety of the tower takes variables where the one of a Dinámico does (I-74 Lote 16): in the inspector of each family, by post
    /// with the list that asks which one, and the guide of the entrance in the inspector of «Matriz»; with the words and the rules of the tower.
    /// And the number with its unit, «3[m]», in every measure of the page.
    /// </summary>
    public sealed partial class RackCadPickTowerLinksTests
    {
        /// <summary>LADO (left), LARGO (24), LLEVA (no), BOTA (the second one of the catalog) and AUTO (automatic).</summary>
        private static ProjectVariablesReadResult SafetyRegister(string side = "SideLeft", double length = 24.0, bool yes = false) => Variables(
            Variable(1, "LADO", VariableType.ChoiceSide, null, side), Variable(2, "LARGO", VariableType.Length, length), Variable(3, "LLEVA", VariableType.Boolean, yes ? 1.0 : 0.0),
            Variable(4, "BOTA", VariableType.ChoiceBotaVariant, null, SelectiveChoiceOffers.Options(VariableType.ChoiceBotaVariant, Catalog.Value)[1].Text),
            Variable(5, "AUTO", VariableType.ChoiceSide, null, "SideAuto"));

        private static PickTowerPageViewModel SafetyPage(string? family = null, Rig? rig = null)
        {
            var page = (rig ?? new Rig()).New(SafetyRegister());
            page.SelectedTab = PickTowerPageViewModel.SafetyTabIndex;
            if (family != null) page.SafetyPanel.Pick(family);
            return page;
        }

        private static IReadOnlyList<object> SafetyFields(PickTowerPageViewModel page) => page.SafetyPanel.Inspector.Fields;

        private static SelectiveLinkedFieldItem SafetyField(PickTowerPageViewModel page, string key) => Assert.Single(
            SafetyFields(page).OfType<SelectiveLinkedFieldItem>().Concat(ListVariables.Under(SafetyFields(page).Append(page.SafetyPanel.Inspector.Variant))),
            field => field.Key == "s:" + key);

        private static SelectiveChoiceItem SafetyList(PickTowerPageViewModel page, string key) =>
            Assert.Single(SafetyFields(page).OfType<SelectiveChoiceItem>(), field => field.Key == key);

        private static void AtPost(PickTowerPageViewModel page, int post)
        {
            var posts = SafetyList(page, RackCadSafetyPanelViewModel.LinkPostKey);
            posts.SelectedValue = posts.Options[post - 1].Value;
        }

        private static void Enter(SelectiveLinkedFieldItem field, string text)
        {
            field.Type(text);
            Assert.True(field.CommitByEnter(), field.Error);
        }

        private static string Refused(SelectiveLinkedFieldItem field, string text)
        {
            field.Type(text);
            Assert.False(field.CommitByEnter());
            var error = field.Error;
            field.Cancel();
            return error;
        }

        private static string[] Links(PickTowerPageViewModel page) => page.Rack!.ValueLinks.Keys.OrderBy(key => key, StringComparer.Ordinal).ToArray();

        private static string[] Keys(PickTowerPageViewModel page) => ListVariables.Keys(new object?[] { page.SafetyPanel.Inspector.Variant })
            .Concat(SafetyFields(page).SelectMany(field => new[] { field switch
            {
                SelectiveLinkedFieldItem linked => linked.Key, SelectiveChoiceItem list => list.Key, DynamicFieldItem number => number.Key,
                RackCadSafetyTextField text => text.Key, _ => "?",
            } }.Concat(ListVariables.Keys(new[] { field })))).ToArray();

        // ------------------------------------------------------------------ the fields of each family

        [Fact]
        public void EachFamilyOfTheTowerHasItsFieldsInThePlaceOfTheOnesByHand()
        {
            var levels = new[] { "piso", "N1", "N2", "N3" };
            Assert.Equal(new[] { "s:bota:variante", "side", "s:bota:side", "linkPost", "s:bota:P1" }, Keys(SafetyPage(SelectiveSafetyDefaults.BotaType)));
            Assert.Equal(new[] { "s:lateral:variante", "how", "linkPost", "s:lateral:P1" }, Keys(SafetyPage(SelectiveSafetyDefaults.LateralType)));
            var deflector = Keys(SafetyPage(SelectiveSafetyDefaults.DesviadorType));
            Assert.Equal(new[] { "s:desviador:variante", "side", "s:desviador:side", "s:desviador:length", "s:desviador:first", "linkPost" }, deflector.Take(6));
            Assert.NotEmpty(deflector.Skip(6));
            Assert.All(deflector.Skip(6), key => Assert.Contains(key, levels.Select(level => "s:desviador:P1 · " + level)));
            Assert.Equal(new[] { "linkPost", "s:defensa:P1.A", "s:defensa:P1.B" }, Keys(SafetyPage(SelectiveSafetyDefaults.DefensaType)));
            Assert.Empty(Keys(SafetyPage(SelectiveSafetyDefaults.GuiaType))); // its cells are in «Matriz»

            // Until the variables of the drawing are read, the fields are the ones by hand.
            var rig = new Rig();
            rig.Window.OpenPickTowerPage();
            rig.Page.SelectedTab = PickTowerPageViewModel.SafetyTabIndex;
            foreach (var family in RackCadSafetyEdit.FamiliesOf(RackCadSafetySystem.PickTower))
            {
                rig.Page.SafetyPanel.Pick(family);
                Assert.DoesNotContain(Keys(rig.Page), key => key.StartsWith("s:", StringComparison.Ordinal) || key == "linkPost");
            }

            Assert.Null(rig.Page.GuideLink);
        }

        [Fact]
        public void TheSideAndTheVariantOfAVariableAreShownInTheirListsWithTheWordsOfTheTower()
        {
            var page = SafetyPage(SelectiveSafetyDefaults.BotaType);
            Enter(SafetyField(page, "bota:side"), "=LADO");
            var side = SafetyList(page, "side");
            Assert.Equal(SafetySide.Left, RackCadSafetyEdit.BootGeneral(Safety(page, SelectiveSafetyDefaults.BotaType)));
            Assert.Equal(ListVariable.Value, side.SelectedValue);
            Assert.Equal("Lado A", side.Options.Single(option => option.Value == side.ValueInForce).Label);
            Assert.Equal("Lado A", SafetyField(page, "bota:side").EffectiveText);
            Assert.Contains("el lado general no puede ser «Automático»", Refused(SafetyField(page, "bota:side"), "=AUTO"));

            Enter(SafetyField(page, "bota:variante"), "=BOTA");
            Assert.Equal(SelectiveChoiceOffers.Options(VariableType.ChoiceBotaVariant, Catalog.Value)[1].Text, Safety(page, SelectiveSafetyDefaults.BotaType)!.ElementId);
            Assert.Equal(new[] { "picktower.safety.botaLado", "picktower.safety.botaVariante" }, Links(page));
            Assert.True(page.IsDirty);

            // By hand, what a variable gives is not changed round it; unlinked, it is again the one of always.
            page.SafetyPanel.Inspector.Variant.SelectedValue = RackCadSafetyPanelViewModel.NoVariant;
            Assert.Equal(RackCadSafetyPanelViewModel.NoVariantWhileLinkedText, page.SafetyPanel.Inspector.Variant.Error);
            SafetyField(page, "bota:side").Unlink();
            SafetyField(page, "bota:variante").Unlink();
            Assert.Empty(Links(page));
            Assert.Equal(SafetySide.Left, RackCadSafetyEdit.BootGeneral(Safety(page, SelectiveSafetyDefaults.BotaType)));
        }

        [Fact]
        public void TheListOfThePostGivesTheFieldsOfItsTwoSides()
        {
            var page = SafetyPage(SelectiveSafetyDefaults.DefensaType);
            AtPost(page, 2);
            Enter(SafetyField(page, "defensa:P2.A"), "=LARGO");
            Enter(SafetyField(page, "defensa:P2.B"), "0.5[m]"); // a measure with its unit
            double At(PickTowerSide side) => PickTowerSafetyRules.DefenseAt(Safety(page, SelectiveSafetyDefaults.DefensaType), page.Rack!, 1, side);
            Assert.Equal((24.0, 19.685), (At(A), Math.Round(At(B), 3)));
            Assert.Equal("Defensa en el lado A de P2", SafetyField(page, "defensa:P2.A").Label);
            Enter(SafetyField(page, "defensa:P2.B"), "0");
            Assert.Equal((24.0, 0.0), (At(A), At(B)));
            Assert.Equal("Sin defensa", page.SafetyPanel.Table[1].DefenseEntrance.Sub);
            Assert.Equal(new[] { "picktower.safetyPost.defensaA@2" }, Links(page));

            // What the variable gives is not taken away in the table, whose box stays as it was; unlinked, it is the automatic one.
            page.SafetyPanel.Table[1].DefenseExit.IsOn = false;
            Assert.Equal((true, true, 24.0), (page.StatusFailed, page.SafetyPanel.Table[1].DefenseExit.IsOn, At(A)));
            Assert.StartsWith("Defensa en el lado A de P2: la gobierna la variable de proyecto «LARGO».", page.StatusText);
            SafetyField(page, "defensa:P2.A").Unlink();
            Assert.Equal((36.0, 0), (At(A), Links(page).Length));
            page.SafetyPanel.Table[1].DefenseExit.IsOn = false;
            Assert.Equal((false, 0.0), (page.SafetyPanel.Table[1].DefenseExit.IsOn, At(A)));
        }

        [Fact]
        public void APostOverATunnelOffersOnlyTheSideThatStandsOnTheFloorAndAnyLinkItHas()
        {
            var page = SafetyPage(SelectiveSafetyDefaults.DefensaType);
            AtPost(page, 11); // the first tunnel across of the example passes under its side B
            Assert.Equal(new[] { "linkPost", "s:defensa:P11.A" }, Keys(page));

            // Linked before the tunnel was there, it stays in sight to unlink it.
            page.RemoveTunnel(page.Tunnels[0]);
            page.SafetyPanel.Pick(SelectiveSafetyDefaults.DefensaType);
            Enter(SafetyField(page, "defensa:P11.B"), "=LARGO");
            page.AddTunnel();
            var tunnel = page.Tunnels.Last();
            tunnel.Side = tunnel.Sides.Single(option => option.Value == B);
            tunnel.To.Text = "13";
            tunnel.From.Text = "9";
            Assert.False(PickTowerSafetyRules.StandsOnFloor(page.Rack!, 10, B));
            Assert.Equal("=LARGO", SafetyField(page, "defensa:P11.B").Text);
            SafetyField(page, "defensa:P11.B").Unlink();
            Assert.DoesNotContain("s:defensa:P11.B", Keys(page));
        }

        [Fact]
        public void AVariableInALateralGuardSaysThatTheRuleOfTheEndsIsLeft()
        {
            var page = SafetyPage(SelectiveSafetyDefaults.LateralType);
            Enter(SafetyField(page, "lateral:P1"), "=LADO");
            Assert.Equal((RackCadSafetyPanelViewModel.TowerGuardByPostText, false), (page.StatusText, page.StatusFailed));
            Assert.Equal("Lado A", page.SafetyPanel.Table[0].SideGuard.Choice!.Options.Single(option => option.Value == page.SafetyPanel.Table[0].SideGuard.Choice!.SelectedValue).Label);
            AtPost(page, 2);
            Enter(SafetyField(page, "lateral:P2"), "=LADO"); // it was said once: the rule was already left
            Assert.Empty(page.StatusText);

            // A front left blank takes the post away and not its variable.
            page.ChooseFront(1, extend: false);
            page.FrontUse = page.FrontUses.Single(option => option.Value == PickTowerFrontUse.Blank);
            Assert.False(page.StatusFailed, page.StatusText);
            Assert.Equal(PickTowerFrontUse.Blank, page.Rack!.FrontAt(1).Use);
            Assert.Contains("picktower.safetyPost.lateralLado@1", Links(page));
        }

        [Fact]
        public void TheDeflectorsOfAPostAreByLevelAndTheFloorIsOne()
        {
            var page = SafetyPage(SelectiveSafetyDefaults.DesviadorType);
            AtPost(page, 3);
            Enter(SafetyField(page, "desviador:P3 · N2"), "=LLEVA");
            Enter(SafetyField(page, "desviador:length"), "=LARGO");
            Assert.Equal(new[] { "picktower.safety.desviadorLongitud", "picktower.safetyPostLevel.desviador@3.3" }, Links(page));
            var off = Assert.Single(Safety(page, SelectiveSafetyDefaults.DesviadorType)!.DesviadorOffCells);
            Assert.Equal((2, 2), (off.Frente, off.Level));
            Assert.Contains("debe ser un entero par mayor de 8", Refused(SafetyField(page, "desviador:length"), "9"));

            // «En todos los niveles» would put it: it is not done, and it says why.
            page.SafetyPanel.Inspector.Actions.Single(action => action.Key == "all").Run();
            Assert.Contains("P3 · N2", page.StatusText);
            Assert.Single(Safety(page, SelectiveSafetyDefaults.DesviadorType)!.DesviadorOffCells);

            // The level under it leaves: its variable goes down with it, and what was written and not confirmed is said, also in a level that is another one now.
            SafetyField(page, "desviador:P3 · N1").Type("=LLE");
            SafetyField(page, "desviador:P3 · N3").Type("=LLE");
            page.RemoveLevel(page.Levels[0]);
            Assert.Contains("Se descartó lo escrito sin confirmar en «Desviador de P3 · N1»", page.StatusText);
            Assert.Equal(new[] { "picktower.safety.desviadorLongitud", "picktower.safetyPostLevel.desviador@3.2" }, Links(page));
            Assert.True(page.StatusText.Contains("Se descartó lo escrito sin confirmar en «Desviador de P3 · N3»", StringComparison.Ordinal), page.StatusText);
            Assert.DoesNotContain(SafetyFields(page).OfType<SelectiveLinkedFieldItem>(), field => field.IsPending);
        }

        [Fact]
        public void RemovingAFamilySaysWhichLinksLeaveWithIt()
        {
            var page = SafetyPage(SelectiveSafetyDefaults.BotaType);
            AtPost(page, 2);
            Enter(SafetyField(page, "bota:P2"), "=AUTO");
            Enter(SafetyField(page, "bota:side"), "=LADO");
            page.SafetyPanel.Inspector.Variant.SelectedValue = RackCadSafetyPanelViewModel.NoVariant;
            Assert.Contains("el vínculo de «Lado de las botas de P2»", page.SafetyPanel.Inspector.AskLoss);
            Assert.Contains("el vínculo del lado general de las botas a «LADO»", page.SafetyPanel.Inspector.AskLoss);
            page.SafetyPanel.Inspector.ConfirmRemove();
            Assert.Empty(Links(page));
            Assert.Null(Safety(page, SelectiveSafetyDefaults.BotaType));
            Assert.False(page.StatusFailed, page.StatusText);
        }

        [Fact]
        public void WithAGuardOfAVariableTheTowerDoesNotGoBackToTheRuleOfTheEnds()
        {
            var page = SafetyPage(SelectiveSafetyDefaults.LateralType);
            void Rule() => page.SafetyPanel.Inspector.Actions.Single(action => action.Key == "rule").Run();
            var both = new Rig().New(SafetyRegister("SideBoth"));
            both.SelectedTab = PickTowerPageViewModel.SafetyTabIndex;
            both.SafetyPanel.Pick(SelectiveSafetyDefaults.LateralType);
            Enter(SafetyField(both, "lateral:P1"), "=LADO"); // the same the rule gives
            both.SafetyPanel.Inspector.Actions.Single(action => action.Key == "rule").Run();
            Assert.Equal((true, false), (both.StatusFailed, PickTowerSafetyRules.GuardFollowsRule(Safety(both, SelectiveSafetyDefaults.LateralType))));
            Assert.StartsWith("Lado del protector lateral de P1: lo gobierna la variable de proyecto «LADO».", both.StatusText);

            page.SafetyPanel.Table[1].SideGuard.Choice!.SelectedValue = "B";
            Rule();
            Assert.True(PickTowerSafetyRules.GuardFollowsRule(Safety(page, SelectiveSafetyDefaults.LateralType)), page.StatusText);
            SafetyField(both, "lateral:P1").Unlink();
            both.SafetyPanel.Inspector.Actions.Single(action => action.Key == "rule").Run();
            Assert.True(PickTowerSafetyRules.GuardFollowsRule(Safety(both, SelectiveSafetyDefaults.LateralType)), both.StatusText);
        }

        [Theory]
        [InlineData(SelectiveSafetyDefaults.BotaType, 1, "bota:P1")]
        [InlineData(SelectiveSafetyDefaults.LateralType, 1, "lateral:P1")]
        [InlineData(SelectiveSafetyDefaults.DefensaType, 1, "defensa:P1.A")]
        [InlineData(SelectiveSafetyDefaults.DesviadorType, 1, "desviador:P1 · N3")]
        [InlineData(SelectiveSafetyDefaults.DefensaType, 11, "defensa:P11.B")]
        public void WhatWasWrittenWhereAPostHasNothingNowIsDropped(string family, int post, string key)
        {
            var page = SafetyPage(family);
            if (post > 1) page.RemoveTunnel(page.Tunnels[0]);
            page.SafetyPanel.Pick(family);
            AtPost(page, post);
            var field = SafetyField(page, key);
            field.Type("=LAR");
            Assert.False(field.CommitByEnter());
            Assert.False(page.CanInsert);

            page.ChooseFront(1, extend: false);
            if (post == 1) page.FrontUse = page.FrontUses.Single(option => option.Value == PickTowerFrontUse.Blank);
            else
            {
                page.AddTunnel();
                var tunnel = page.Tunnels.Last();
                tunnel.Side = tunnel.Sides.Single(option => option.Value == B);
                tunnel.To.Text = "13";
                tunnel.From.Text = "9";
            }

            Assert.Contains("Se descartó lo escrito sin confirmar en «" + field.NamedLabel + "»", page.StatusText);
            Assert.True(page.CanInsert, page.InsertReason);
        }

        [Fact]
        public void TheBoxesByHandOfTheSafetyTakeTheirUnitToo()
        {
            var page = SafetyPage(SelectiveSafetyDefaults.DefensaType);
            Write(page.SafetyPanel.Table[1].DefenseExit.Length, "0.5[m]");
            Assert.Equal(19.685, Math.Round(PickTowerSafetyRules.DefenseAt(Safety(page, SelectiveSafetyDefaults.DefensaType), page.Rack!, 1, A), 3));
            page.SafetyPanel.Table[1].DefenseExit.Length.Text = "-0.5[m]";
            page.SafetyPanel.Table[1].DefenseExit.Length.Commit();
            Assert.Contains("mayor que cero", page.SafetyPanel.Table[1].DefenseExit.Length.Error);
        }

        // ------------------------------------------------------------------ the guide, in «Matriz»

        [Fact]
        public void TheGuideSaysWhichBedsTakeIt()
        {
            // Lote 13: the bed from face to face is a Dinámico, as the Owner says; it was «cama corrida».
            var page = SafetyPage(SelectiveSafetyDefaults.GuiaType);
            Assert.Contains("La llevan los dinámicos, también los de lado a lado; Push Back y picking a piso, no.", page.SafetyPanel.Inspector.Notes);
            Assert.DoesNotContain(page.SafetyPanel.Inspector.Notes, note => note.Contains("corrida", StringComparison.Ordinal));
        }

        [Fact]
        public void TheGuideOfTheCellsChosenTakesAVariable()
        {
            var page = new Rig().New(SafetyRegister());
            page.ChooseCell(1, 1, extend: false); // a Push Back has no entrance of its own
            Assert.Null(page.GuideLink);
            page.ChooseCell(2, 3, extend: false);
            Assert.Equal((true, true), (page.ChosenGuide, page.CanEditChosenGuide));
            Enter(page.GuideLink!, "=LLEVA");
            Assert.Equal(new[] { "picktower.cell.guia@2.4" }, Links(page));
            Assert.Equal((false, false, false), (page.ChosenGuide, page.CanEditChosenGuide, page.MatrixCell(2, 3).HasGuide));
            page.ChooseCell(3, 3, extend: false);
            Assert.Equal((true, "Sí", false), (page.CanEditChosenGuide, page.GuideLink!.Text, page.GuideLink.IsGoverned));

            // «En todas»: the one of a variable is not changed round it.
            page.GuideEverywhere();
            Assert.Equal((true, true), (page.StatusFailed, page.StatusText.Contains("F2 · N3", StringComparison.Ordinal)));
            Assert.False(page.MatrixCell(2, 3).HasGuide);

            // «En ninguna» in the inspector of the safety, with a variable that puts it: why it was not done, and not «en ninguna celda».
            var put = new Rig().New(SafetyRegister(yes: true));
            put.ChooseCell(2, 3, extend: false);
            Enter(put.GuideLink!, "=LLEVA");
            put.SelectedTab = PickTowerPageViewModel.SafetyTabIndex;
            put.SafetyPanel.Pick(SelectiveSafetyDefaults.GuiaType);
            put.SafetyPanel.Inspector.Actions.Single(action => action.Key == "none").Run();
            Assert.True(put.StatusFailed && put.StatusText.Contains("gobierna la variable de proyecto «LLEVA»", StringComparison.Ordinal), put.StatusText);
            Assert.True(put.MatrixCell(3, 3).HasGuide);


            // The whole level with one variable, and unlinked from there.
            page.ChooseLevel(3, extend: false);
            Enter(page.GuideLink, "=LLEVA");
            Assert.Equal(page.MatrixFronts - page.Rack!.Fronts.Count(front => front.Use != PickTowerFrontUse.Loaded), Links(page).Length);
            page.GuideLink.Unlink();
            Assert.Empty(Links(page));

            // A cell whose bed takes no guide any more keeps its link in sight, so that it can be unlinked.
            page.ChooseCell(2, 3, extend: false);
            Enter(page.GuideLink, "=LLEVA");
            page.CellLoad = page.Loads.Single(option => option.Value == PickTowerLoad.PushBack);
            Assert.Equal((false, "=LLEVA"), (page.CanEditChosenGuide, page.GuideLink?.Text));
        }

        [Fact]
        public void TheButtonOfTheVariableIsUnderTheBoxOfTheGuide()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new PickTowerPageView(rig.New(SafetyRegister()));
                view.Refresh(evenUnseen: true);
                Lay(view);
                view.CellButton(1, 1).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Lay(view);
                Assert.Equal(Visibility.Collapsed, view.TowerGuideLink.Visibility);
                view.CellButton(2, 3).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Lay(view);
                Assert.True(view.TowerGuideLink.IsVisibleIn(view));
                Assert.Single(Descendants<SelectiveLinkedFieldControl>(view.TowerGuideLink));

                // The fields of the safety are the controls of the other editors.
                rig.Page.SafetyPanel.Pick(SelectiveSafetyDefaults.DesviadorType);
                view.Tabs.SelectedItem = view.SafetyTab;
                Lay(view);
                Assert.True(Descendants<SelectiveLinkedFieldControl>(view.SafetyInspector).Count(control => control.IsVisibleIn(view)) >= 3);
                Enter(SafetyField(rig.Page, "desviador:length"), "=LARGO");
                Lay(view);
                Assert.Contains(Descendants<TextBlock>(view.SafetyInspector), text => text.Text == "Variable de proyecto «LARGO»" && text.IsVisibleIn(view));
            });
        }

        // ------------------------------------------------------------------ a tower of the drawing

        [Fact]
        public void ATowerOpensWithTheSafetyItsVariablesGiveNow()
        {
            var made = SafetyPage(SelectiveSafetyDefaults.BotaType);
            Enter(SafetyField(made, "bota:side"), "=LADO");
            var stored = made.Rack! with { Name = "Torre 3" };

            Assert.Equal("Limpio", new Rig().Open(stored, SafetyRegister()).StateText);
            var rig = new Rig();
            var page = rig.Open(stored, SafetyRegister(side: "SideRight"));
            Assert.Equal(("Modificado", SafetySide.Right), (page.StateText, RackCadSafetyEdit.BootGeneral(Safety(page, SelectiveSafetyDefaults.BotaType))));
            page.UpdateTower();
            var sent = rig.Door.Updates.Single().Rack;
            Assert.Null(RackDoorRules.PickTowerWriteRefusal(sent, SafetyRegister(side: "SideRight"), Catalog.Value));
            Assert.Equal("picktower.safety.botaLado", Assert.Single(sent.ValueLinks).Key);
            rig.Door.AnswerUpdate();
            Assert.Equal("Limpio", page.StateText);

            // The catalog is read again for each tower: a variable may give an element just added to it.
            var current = new RackCatalog();
            var late = new Rig(() => current);
            Enter(SafetyField(made, "bota:variante"), "=BOTA");
            var variant = made.Rack! with { Name = "Torre 3" };
            late.Open(variant, SafetyRegister());
            Assert.False(late.Page.IsEditingTower);
            current = Catalog.Value;
            Assert.True(late.Open(variant, SafetyRegister()).IsEditingTower, late.Window.ActionMessage);

            // A side its field does not have opens nothing, and it says where to repair it.
            var broken = new Rig();
            broken.Open(stored, SafetyRegister(side: "SideAuto"));
            Assert.False(broken.Page.IsEditingTower);
            Assert.Contains("el lado general no puede ser «Automático»", broken.Window.ActionMessage);
        }

        // ------------------------------------------------------------------ a number with its unit (I-74 Lote 26)

        [Fact]
        public void AMeasureTakesItsUnitAndACountDoesNot()
        {
            // Before the variables are read, and in «Avanzado», whose boxes take none: as in a linkable box.
            var rig = new Rig();
            rig.Window.OpenPickTowerPage();
            rig.Page.HeaderDepth.Text = "1[m]";
            Assert.Equal(("39.37", "1 m", false), (rig.Page.HeaderDepth.Text, rig.Page.HeaderDepth.MetersText, rig.Page.HeaderDepth.HasProblem));
            Assert.Equal(39.3701, Math.Round(rig.Page.Rack!.HeaderDepth, 4));
            rig.Page.HeadersA.Text = "3[m]";
            Assert.Equal(LinkedPropertyEditSession.NoUnitMessage, rig.Page.HeadersA.Problem);
            rig.Page.HeadersA.Text = "3";
            rig.Page.SeparatorDepth.Text = "3[M]";
            Assert.True(rig.Page.SeparatorDepth.HasProblem);
            Assert.NotEqual("escribe una medida en pulgadas.", rig.Page.SeparatorDepth.Problem);
            rig.Page.SeparatorDepth.Text = "40";
            Assert.True(rig.Page.IsValid);

            var page = new Rig().New();
            Put(page.HeaderDepth, "1[m]");
            Assert.Equal(39.3701, Math.Round(page.Rack!.HeaderDepth, 4));
            page.Modules[0].Depth.Text = "1.1[m]";
            Assert.Equal((false, 43.3071), (page.Modules[0].Depth.HasProblem, Math.Round(page.Rack!.ModuleDepths.Single(depth => depth.Index == 0).Depth, 4)));
            page.HeadersA.Text = "3[m]";
            Assert.Equal(LinkedPropertyEditSession.NoUnitMessage, page.HeadersA.Linked.Error);
            page.HeadersA.Linked.Cancel();

            // One kind of number: a count takes a variable of a measure, and a measure one of a count.
            Put(page.HeadersA, "=T / 2");
            Put(page.HeaderDepth, "=N + 10");
            Assert.Equal((4, 40.0), (page.Rack!.HeadersA, page.Rack.HeaderDepth));
        }
    }
}
