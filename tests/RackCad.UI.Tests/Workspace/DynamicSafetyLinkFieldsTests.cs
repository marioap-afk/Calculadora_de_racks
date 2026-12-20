#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 16 (ADR-0064): the safety of a Dinámico governed by variables in «Extremos y seguridad»: the fields of the family beside the ones
    /// by hand, the ones of each post with the list that asks which, and the guide in the inspector of «Matriz».
    /// </summary>
    public sealed class DynamicSafetyLinkFieldsTests
    {
        private static string Id(int n) => "7b2e1d4f-3c5a-4f9b-8d2e-1a4c6e8b1e0" + n;

        private static ProjectVariableDocument Variable(int n, string name, VariableType type, double? value, string? text = null) => new ProjectVariableDocument
        {
            VariableId = Id(n), Name = name, Type = type.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = text == null ? "literal" : "choice", Value = value, Text = text },
        };

        private static string Option(VariableType type, int at) => SelectiveChoiceOffers.Options(type, UiSupport.LoadCatalogSafe())[at].Text;

        private static ProjectVariablesReadResult Register(string side = "SideLeft", double length = 24.0, bool yes = false) => Variables(
            Variable(1, "LADO", VariableType.ChoiceSide, null, side), Variable(2, "LARGO", VariableType.Length, length), Variable(3, "LLEVA", VariableType.Boolean, yes ? 1.0 : 0.0),
            Variable(4, "BOTA", VariableType.ChoiceBotaVariant, null, Option(VariableType.ChoiceBotaVariant, 1)), Variable(5, "AUTO", VariableType.ChoiceSide, null, "SideAuto"));

        private static DynamicEditorViewModel Editor(bool linkable = true, string? family = null)
        {
            var draft = new DynamicDraftEditor(UiSupport.LoadCatalogSafe());
            Assert.True(draft.Recompose(), draft.LastError);
            draft.Matrix.SetFrontCount(2, 0);
            Assert.True(draft.Recompose(), draft.LastError);
            var vm = new DynamicEditorViewModel(draft, "DIN-1", _ => { }, linked: linkable ? LinkedPropertyOptions.ForDynamic(Register(), out _) : null);
            if (family != null) vm.PickSafetyFamily(family);
            return vm;
        }

        private static IReadOnlyList<object> Fields(DynamicEditorViewModel vm) => vm.SafetyPanel.Inspector.Fields;

        // I-74 Lote 23: the field of the variable of a list is under it; the one of the variant, under its list.
        private static SelectiveLinkedFieldItem Field(DynamicEditorViewModel vm, string key)
            => Assert.Single(Fields(vm).OfType<SelectiveLinkedFieldItem>().Concat(ListVariables.Under(Fields(vm).Append(vm.SafetyPanel.Inspector.Variant))),
                field => field.Key == "s:" + key);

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

        private static SelectiveChoiceItem List(DynamicEditorViewModel vm, string key) => Assert.Single(Fields(vm).OfType<SelectiveChoiceItem>(), field => field.Key == key);

        private static void Post(DynamicEditorViewModel vm, int post) => List(vm, RackCadSafetyPanelViewModel.LinkPostKey).SelectedValue = List(vm, RackCadSafetyPanelViewModel.LinkPostKey).Options[post].Value;

        private static string[] Linked(DynamicEditorViewModel vm) => vm.Draft.Design.ValueLinks.Keys.OrderBy(token => token, StringComparer.Ordinal).ToArray();

        private static SelectiveSafetySelection Family(DynamicEditorViewModel vm, string type)
            => RackCadSafetyEdit.Selected(vm.Draft.Design.SafetySelections, vm.Draft.Catalog, type);

        [Fact]
        public void WithNoVariablesReadTheFieldsAreTheOnesOfAlways()
        {
            foreach (var type in RackCadSafetyEdit.FamiliesOf(RackCadSafetySystem.Dynamic))
            {
                var vm = Editor(linkable: false, type);
                Assert.Empty(Fields(vm).OfType<SelectiveLinkedFieldItem>());
                Assert.DoesNotContain(Fields(vm).OfType<SelectiveChoiceItem>(), list => list.Key == RackCadSafetyPanelViewModel.LinkPostKey);
            }

            Assert.Null(Editor(linkable: false).GuideLink);
        }

        [Fact]
        public void EachFamilyHasItsFieldsInThePlaceOfTheOnesByHand()
        {
            // The field of the variable of a list right after it (under it, I-74 Lote 23); the one of the variant first, under its list.
            string[] Keys(string type)
            {
                var vm = Editor(family: type);
                return ListVariables.Keys(new object?[] { vm.SafetyPanel.Inspector.Variant }).Concat(Fields(vm).SelectMany(field => new[] { field switch
                {
                    SelectiveLinkedFieldItem linked => linked.Key, SelectiveChoiceItem list => list.Key, DynamicFieldItem number => number.Key,
                    RackCadSafetyTextField text => text.Key, _ => "?",
                } }.Concat(ListVariables.Keys(new[] { field })))).ToArray();
            }

            Assert.Equal(new[] { "s:bota:variante", "side", "s:bota:side", "linkPost", "s:bota:P1" }, Keys(SelectiveSafetyDefaults.BotaType));
            Assert.Equal(new[] { "s:lateral:variante", "how", "linkPost", "s:lateral:P1" }, Keys(SelectiveSafetyDefaults.LateralType));
            Assert.Equal(new[] { "s:desviador:variante", "side", "s:desviador:side", "s:desviador:length", "s:desviador:first", "linkPost", "s:desviador:P1 · N1",
                "s:desviador:P1 · N2", "s:desviador:P1 · N3" }, Keys(SelectiveSafetyDefaults.DesviadorType));
            Assert.Equal(new[] { "linkPost", "s:defensa:P1.S", "s:defensa:P1.E" }, Keys(SelectiveSafetyDefaults.DefensaType));
            Assert.Empty(Keys(SelectiveSafetyDefaults.GuiaType)); // its cells are in «Matriz»
        }

        [Fact]
        public void TheVariantOfItsVariableIsShownInItsListAndAsksNothing()
        {
            var vm = Editor(family: SelectiveSafetyDefaults.BotaType);
            Enter(Field(vm, "bota:variante"), "=BOTA");
            Assert.Equal(Option(VariableType.ChoiceBotaVariant, 1), Family(vm, SelectiveSafetyDefaults.BotaType).ElementId);
            Assert.Equal(ListVariable.Value, vm.SafetyPanel.Inspector.Variant.SelectedValue);
            Assert.Equal(new[] { "dynamic.safety.botaVariante" }, Linked(vm));
            Assert.True(vm.IsDirty);

            // «Sin variante» while a variable gives it is not written, nor asked: first «Desvincular» (supuesto 11, ADR-0068).
            vm.SafetyPanel.Inspector.Variant.SelectedValue = RackCadSafetyPanelViewModel.NoVariant;
            Assert.False(vm.SafetyPanel.Inspector.IsAsking);
            Assert.Equal(RackCadSafetyPanelViewModel.NoVariantWhileLinkedText, vm.SafetyPanel.Inspector.Variant.Error);
            Assert.True(Field(vm, "bota:variante").ShowsUnlink);
            Assert.Equal(new[] { "dynamic.safety.botaVariante" }, Linked(vm));

            // Another variant by hand takes the variable away.
            var other = Option(VariableType.ChoiceBotaVariant, 0);
            var option = vm.SafetyPanel.Inspector.Variant.Options.First(candidate => ChoiceCodes.Same(candidate.Value, other)).Value;
            vm.SafetyPanel.Inspector.Variant.SelectedValue = option;
            Assert.Empty(Linked(vm));
            Assert.True(ChoiceCodes.Same(other, Family(vm, SelectiveSafetyDefaults.BotaType).ElementId));
        }

        [Fact]
        public void TheGeneralSideOfItsVariableIsShownInItsListAndNotInTheVariant()
        {
            var vm = Editor(family: SelectiveSafetyDefaults.BotaType);
            Enter(Field(vm, "bota:side"), "=LADO");
            Assert.Equal(SafetySide.Left, RackCadSafetyEdit.BootGeneral(Family(vm, SelectiveSafetyDefaults.BotaType)));
            Assert.Equal(ListVariable.Value, List(vm, "side").SelectedValue);
            Assert.Equal("Salida", List(vm, "side").Options.Single(option => option.Value == List(vm, "side").ValueInForce).Label); // the words of the Dinámico
            Assert.False(vm.SafetyPanel.Inspector.Variant.IsReadOnly);
            Assert.Contains("el lado general no puede ser «Automático»", Refused(Field(vm, "bota:side"), "=AUTO"));
            Assert.Equal(SafetySide.Left, RackCadSafetyEdit.BootGeneral(Family(vm, SelectiveSafetyDefaults.BotaType)));

            Field(vm, "bota:side").Unlink();
            Assert.Empty(Linked(vm));
            Assert.False(List(vm, "side").IsReadOnly);
        }

        /// <summary>The list of the post changes the fields under it in their place: what was being chosen from is never replaced (I-73, A-1).</summary>
        [Fact]
        public void TheListOfThePostGivesItsFields()
        {
            var vm = Editor(family: SelectiveSafetyDefaults.DefensaType);
            var fields = Fields(vm);
            var posts = List(vm, RackCadSafetyPanelViewModel.LinkPostKey);
            Assert.Equal(new[] { "P1", "P2", "P3" }, posts.Options.Select(option => option.Label));
            Post(vm, 1);
            Assert.Same(fields, Fields(vm));
            Assert.Same(posts, List(vm, RackCadSafetyPanelViewModel.LinkPostKey));
            Enter(Field(vm, "defensa:P2.S"), "=LARGO");
            Enter(Field(vm, "defensa:P2.E"), "0");
            Post(vm, 0);
            Assert.Empty(Field(vm, "defensa:P1.S").Text);
            Post(vm, 1);
            Assert.Equal("=LARGO", Field(vm, "defensa:P2.S").Text);

            Assert.Equal(new[] { "dynamic.safetyPost.defensaSalida@2" }, Linked(vm));
            var defense = Family(vm, SelectiveSafetyDefaults.DefensaType);
            Assert.Equal(24.0, RackCadSafetyEdit.DefenseAt(defense, 1, RackCadDefenseEnd.Exit, 3).Resolved);
            var box = vm.SafetyPanel.Table[1].DefenseExit;
            box.IsOn = false; // a variable gives it: it is refused, and the box says what there is
            Assert.Equal((true, true), (vm.MessageIsError, box.IsOn));
            Assert.False(RackCadSafetyEdit.DefenseAt(defense, 1, RackCadDefenseEnd.Entrance, 3).On);
            Field(vm, "defensa:P2.S").Unlink();
            Assert.True(RackCadSafetyEdit.DefenseAt(Family(vm, SelectiveSafetyDefaults.DefensaType), 1, RackCadDefenseEnd.Exit, 3).IsAutomatic);
        }

        [Fact]
        public void AVariableInASideGuardSaysThatTheRuleOfTheEndsIsLeft()
        {
            var vm = Editor(family: SelectiveSafetyDefaults.LateralType);
            Enter(Field(vm, "lateral:P1"), "=LADO");
            Assert.Contains("ya no se recalcula al añadir o quitar frentes", vm.Message);
            Assert.False(vm.MessageIsError);

            Post(vm, 1);
            Enter(Field(vm, "lateral:P2"), "=LADO"); // it was said once: the rule was already left
            Assert.DoesNotContain("ya no se recalcula", vm.Message);
        }

        [Fact]
        public void TheLevelsOfTheDesviadorOfAPostAreItsOwn()
        {
            var vm = Editor(family: SelectiveSafetyDefaults.DesviadorType);
            Post(vm, 2);
            Enter(Field(vm, "desviador:P3 · N2"), "=LLEVA");
            Enter(Field(vm, "desviador:length"), "=LARGO");
            Assert.Equal(new[] { "dynamic.safety.desviadorLongitud", "dynamic.safetyPostLevel.desviador@3.2" }, Linked(vm));
            var off = Assert.Single(Family(vm, SelectiveSafetyDefaults.DesviadorType).DesviadorOffCells);
            Assert.Equal((2, 1), (off.Frente, off.Level));
            Assert.Contains("debe ser un entero par mayor de 8", Refused(Field(vm, "desviador:length"), "9"));

            // «En todos los niveles» would put it: it is not done, and it says why.
            vm.SafetyPanel.Inspector.Actions.Single(action => action.Key == "all").Run();
            Assert.Contains("«Desviador» de P3 · N2", vm.Message.Replace("Desviador de P3 · N2", "«Desviador» de P3 · N2"));
            Assert.Single(Family(vm, SelectiveSafetyDefaults.DesviadorType).DesviadorOffCells);
        }

        [Fact]
        public void RemovingTheFamilySaysWhichLinksLeaveWithIt()
        {
            var vm = Editor(family: SelectiveSafetyDefaults.BotaType);
            Post(vm, 1);
            Enter(Field(vm, "bota:P2"), "=AUTO");
            Enter(Field(vm, "bota:side"), "=LADO");
            vm.SafetyPanel.Inspector.Variant.SelectedValue = RackCadSafetyPanelViewModel.NoVariant;
            Assert.True(vm.SafetyPanel.Inspector.IsAsking);
            Assert.Contains("el vínculo de «Lado de las botas de P2»", vm.SafetyPanel.Inspector.AskLoss);
            Assert.Contains("el vínculo del lado general de las botas a «LADO»", vm.SafetyPanel.Inspector.AskLoss);
            vm.SafetyPanel.Inspector.ConfirmRemove();
            Assert.Empty(Linked(vm));
            Assert.False(vm.SafetyPanel.Inspector.HasVariant);
            Assert.False(vm.MessageIsError, vm.Message);
        }

        [Fact]
        public void APendingTextOfAPostThatLeavesIsSaidAndStopsNothing()
        {
            var vm = Editor(family: SelectiveSafetyDefaults.DefensaType);
            Post(vm, 2);
            Field(vm, "defensa:P3.S").Type("=LAR");
            var fronts = Assert.Single(vm.Essentials, field => field.Key == "fronts");
            fronts.Text = "1";
            fronts.Commit();
            Assert.Equal(1, vm.Draft.Matrix.Count);
            Assert.Contains("Se descartó lo escrito sin confirmar en «Defensa en salida en P3»", vm.Message);
            Assert.DoesNotContain(Fields(vm).OfType<SelectiveLinkedFieldItem>(), field => field.IsPending);
        }

        [Fact]
        public void TheGuideOfTheSelectionIsGovernedInTheInspectorOfTheMatrix()
        {
            var vm = Editor();
            vm.ClickCell(1, 0, false, false);
            var guide = Assert.IsType<SelectiveElementFieldItem>(vm.GuideLink).Linked;
            Assert.True(vm.SelectionGuide);
            Enter(guide, "=LLEVA");
            Assert.Equal(new[] { "dynamic.cell.guia@2.1" }, Linked(vm));
            Assert.False(vm.SelectionGuide);
            Assert.False(vm.CanEditSelectionGuide);
            vm.ClickCell(0, 0, false, false);
            Assert.True(vm.CanEditSelectionGuide);
        }
    }
}
