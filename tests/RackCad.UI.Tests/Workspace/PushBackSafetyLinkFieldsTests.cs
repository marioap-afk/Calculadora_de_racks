#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 17 (ADR-0064): the safety of a Push Back governed by variables in «Extremos y seguridad», each side with its own link: the type
    /// and the place of the botas, the defense of each post in its aisle, the side guard, and the desviador with its levels.
    /// </summary>
    public sealed class PushBackSafetyLinkFieldsTests
    {
        private static string Id(int n) => "7b2e1d4f-3c5a-4f9b-8d2e-1a4c6e8b3e0" + n;

        private static ProjectVariableDocument Variable(int n, string name, VariableType type, double? value, string? text = null) => new ProjectVariableDocument
        {
            VariableId = Id(n), Name = name, Type = type.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = text == null ? "literal" : "choice", Value = value, Text = text },
        };

        private static string Option(VariableType type, int at) => SelectiveChoiceOffers.Options(type, UiSupport.LoadCatalogSafe())[at].Text;

        private static ProjectVariablesReadResult Register(string side = "SideRight", double length = 24.0, bool yes = false) => Variables(
            Variable(1, "LADO", VariableType.ChoiceSide, null, side), Variable(2, "LARGO", VariableType.Length, length), Variable(3, "LLEVA", VariableType.Boolean, yes ? 1.0 : 0.0),
            Variable(4, "BOTA", VariableType.ChoiceBotaVariant, null, Option(VariableType.ChoiceBotaVariant, 1)), Variable(5, "AUTO", VariableType.ChoiceSide, null, "SideAuto"));

        private static PushBackEditorViewModel Editor(string? family = null, bool twoWay = false, bool linkable = true)
        {
            var draft = PushBackDraftEditor.CreateNew(UiSupport.LoadCatalogSafe());
            draft.SetSlotCount(2);
            foreach (var type in new[] { SelectiveSafetyDefaults.LateralType, SelectiveSafetyDefaults.DesviadorType })
            {
                if (PushBackSafetyEdit.Of(draft.State.SafetySelections, draft.Catalog, type) == null)
                    PushBackSafetyEdit.SetVariant(draft.State.SafetySelections, draft.Catalog, type, PushBackSafetyEdit.Variants(draft.Catalog, type)[0].Id, 3, draft.DesviadorLevelsPerPost());
            }

            if (twoWay) draft.PutTwoWay(true);
            Assert.True(draft.Recompose(), draft.LastError);
            var vm = new PushBackEditorViewModel(draft, "PB-1", _ => { }, linked: linkable ? LinkedPropertyOptions.ForPushBack(Register(), out _) : null);
            if (family != null) vm.SafetyPanel.Pick(family);
            return vm;
        }

        private static IReadOnlyList<object> Fields(PushBackEditorViewModel vm) => vm.SafetyPanel.Inspector.Fields;

        // I-74 Lote 23: the field of the variable of a list is under it; the one of the variant, under its list.
        private static SelectiveLinkedFieldItem Field(PushBackEditorViewModel vm, string key)
            => Assert.Single(Fields(vm).OfType<SelectiveLinkedFieldItem>().Concat(ListVariables.Under(Fields(vm).Append(vm.SafetyPanel.Inspector.Variant))),
                field => field.Key == "s:" + key);

        private static string Refused(SelectiveLinkedFieldItem field, string text)
        {
            field.Type(text);
            Assert.False(field.CommitByEnter());
            var error = field.Error;
            field.Cancel();
            return error;
        }

        private static SelectiveChoiceItem List(PushBackEditorViewModel vm, string key) => Assert.Single(Fields(vm).OfType<SelectiveChoiceItem>(), field => field.Key == key);

        private static void Post(PushBackEditorViewModel vm, int post)
            => List(vm, RackCadSafetyPanelViewModel.LinkPostKey).SelectedValue = List(vm, RackCadSafetyPanelViewModel.LinkPostKey).Options[post].Value;

        private static string[] Linked(PushBackEditorViewModel vm) => PushBackLinkFieldsTests.Linked(vm);

        // The field of the variable of a list right after it (under it, I-74 Lote 23); the one of the variant first, under its list.
        private static string[] Keys(PushBackEditorViewModel vm) => ListVariables.Keys(new object?[] { vm.SafetyPanel.Inspector.Variant }).Concat(Fields(vm).SelectMany(field => new[]
        {
            field switch
            {
                SelectiveLinkedFieldItem linked => linked.Key, SelectiveChoiceItem list => list.Key, DynamicFieldItem number => number.Key, RackCadSafetyTextField text => text.Key, _ => "?",
            },
        }.Concat(ListVariables.Keys(new[] { field })))).ToArray();

        [Fact]
        public void WithNoVariablesReadTheFieldsAreTheOnesOfAlways()
        {
            foreach (var type in RackCadSafetyEdit.FamiliesOf(RackCadSafetySystem.PushBack))
            {
                var vm = Editor(type, twoWay: true, linkable: false);
                Assert.Empty(Fields(vm).OfType<SelectiveLinkedFieldItem>());
                Assert.DoesNotContain(Fields(vm).OfType<SelectiveChoiceItem>(), list => list.Key == RackCadSafetyPanelViewModel.LinkPostKey);
            }
        }

        [Fact]
        public void EachFamilyHasItsFieldsInEachSide()
        {
            Assert.Equal(new[] { "s:bota:variant", "generalA", "s:bota:generalA", "linkPost", "s:bota:A.P1" }, Keys(Editor(SelectiveSafetyDefaults.BotaType)));
            Assert.Equal(new[] { "s:bota:variant", "typeB", "s:bota:typeB", "generalA", "s:bota:generalA", "generalB", "s:bota:generalB", "linkPost", "s:bota:A.P1", "s:bota:B.P1" },
                Keys(Editor(SelectiveSafetyDefaults.BotaType, twoWay: true)));
            Assert.Equal(new[] { "linkPost", "s:defensa:P1.S", "s:defensa:P1.E" }, Keys(Editor(SelectiveSafetyDefaults.DefensaType)));
            Assert.Equal(new[] { "typeB", "linkPost", "s:defensa:A.P1", "s:defensa:B.P1" }, Keys(Editor(SelectiveSafetyDefaults.DefensaType, twoWay: true)));
            Assert.Equal(new[] { "s:lateral:variant", "how", "linkPost", "s:lateral:P1" }, Keys(Editor(SelectiveSafetyDefaults.LateralType)));
            var deflector = Keys(Editor(SelectiveSafetyDefaults.DesviadorType));
            Assert.Equal(new[] { "s:desviador:variant", "s:desviador:length", "s:desviador:first", "linkPost", "s:desviador:P1 · N1" }, deflector.Take(5).ToArray());
            Assert.All(deflector.Skip(4), key => Assert.StartsWith("s:desviador:P1 · N", key));
        }

        [Fact]
        public void TheBotasOfEachSideAreGovernedApart()
        {
            var vm = Editor(SelectiveSafetyDefaults.BotaType, twoWay: true);
            Enter(Field(vm, "bota:typeB"), "=BOTA");
            Assert.Equal(ListVariable.Value, List(vm, "typeB").SelectedValue);
            Assert.NotEqual(ListVariable.Value, vm.SafetyPanel.Inspector.Variant.SelectedValue);
            // «Ninguno» of the side is not given by a variable: «Desvincular» first (the review of the Lote 23).
            List(vm, "typeB").SelectedValue = PushBackDefaults.NonePieceId;
            Assert.Equal(ListVariable.NoneWhileLinkedText, List(vm, "typeB").Error);
            Assert.True(Field(vm, "bota:typeB").IsLinked);
            Enter(Field(vm, "bota:generalA"), "=LADO");
            Assert.Equal(ListVariable.Value, List(vm, "generalA").SelectedValue);
            Assert.NotEqual(ListVariable.Value, List(vm, "generalB").SelectedValue);
            Assert.Equal("Posterior", List(vm, "generalA").Options.Single(option => option.Value == List(vm, "generalA").ValueInForce).Label); // the words of Push Back
            Assert.Equal(new[] { "pushback.side.botaLado@1", "pushback.side.botaVariante@2" }, Linked(vm));

            var copy = vm.Draft.CopySafety();
            Assert.Equal(Option(VariableType.ChoiceBotaVariant, 1), PushBackSafetyEdit.BootSide(copy, vm.Draft.Catalog, PushBackSide.B).PieceId);
            Assert.NotEqual(Option(VariableType.ChoiceBotaVariant, 1), PushBackSafetyEdit.BootSide(copy, vm.Draft.Catalog, PushBackSide.A).PieceId);

            // «Automático» is the aisle of the side.
            Enter(Field(vm, "bota:generalA"), "=AUTO");
            Assert.False(PushBackSafetyEdit.BootSide(vm.Draft.CopySafety(), vm.Draft.Catalog, PushBackSide.A).Explicit);

            Field(vm, "bota:generalA").Unlink();
            Field(vm, "bota:typeB").Unlink();
            Assert.Empty(Linked(vm));
            Assert.NotEqual(ListVariable.Value, List(vm, "typeB").SelectedValue);
        }

        /// <summary>The list of the post changes the fields under it in their place: what was being chosen from is never replaced (I-73, A-1).</summary>
        [Fact]
        public void TheDefenseOfAPostIsGovernedInTheAisleOfItsSide()
        {
            var vm = Editor(SelectiveSafetyDefaults.DefensaType, twoWay: true);
            var fields = Fields(vm);
            var posts = List(vm, RackCadSafetyPanelViewModel.LinkPostKey);
            Assert.Equal(new[] { "P1", "P2", "P3" }, posts.Options.Select(option => option.Label));
            Post(vm, 1);
            Assert.Same(fields, Fields(vm));
            Assert.Same(posts, List(vm, RackCadSafetyPanelViewModel.LinkPostKey));
            Enter(Field(vm, "defensa:B.P2"), "=LARGO");
            Post(vm, 0);
            Assert.Empty(Field(vm, "defensa:B.P1").Text);
            Post(vm, 1);
            Assert.Equal(("=LARGO", string.Empty), (Field(vm, "defensa:B.P2").Text, Field(vm, "defensa:A.P2").Text));
            Assert.Equal(new[] { "pushback.sidePost.defensa@2.2" }, Linked(vm));
            Assert.Equal(24.0, vm.Draft.ValueOf(PropertyId.Parse("pushback.sidePost.defensa@2.2")));

            Field(vm, "defensa:B.P2").Unlink();
            Assert.Empty(Linked(vm));
            Assert.Empty(Field(vm, "defensa:B.P2").Text); // automatic again (Q-3)
        }

        [Fact]
        public void AVariableInASideGuardSaysThatTheRuleOfTheEndsIsLeft()
        {
            var vm = Editor(SelectiveSafetyDefaults.LateralType);
            Enter(Field(vm, "lateral:P1"), "=LADO");
            Assert.Contains(RackCadSafetyPanelViewModel.LateralByPostText, vm.Message);
            Assert.False(vm.MessageIsError);
            Assert.False(string.IsNullOrWhiteSpace(Refused(Field(vm, "lateral:P1"), "=AUTO")));

            Post(vm, 1);
            Enter(Field(vm, "lateral:P2"), "=LADO"); // it was said once: the rule was already left
            Assert.DoesNotContain(RackCadSafetyPanelViewModel.LateralByPostText, vm.Message);
            Assert.Equal(new[] { "pushback.safetyPost.lateralLado@1", "pushback.safetyPost.lateralLado@2" }, Linked(vm));
        }

        [Fact]
        public void TheDesviadorTakesItsMeasuresAndItsLevels()
        {
            var vm = Editor(SelectiveSafetyDefaults.DesviadorType);
            Post(vm, 2);
            Enter(Field(vm, "desviador:P3 · N2"), "=LLEVA");
            Enter(Field(vm, "desviador:length"), "=LARGO");
            Assert.Equal(new[] { "pushback.safety.desviadorLongitud", "pushback.safetyPostLevel.desviador@3.2" }, Linked(vm));
            Assert.Contains("debe ser un entero par mayor de 8", Refused(Field(vm, "desviador:length"), "9"));

            // «En todos los niveles» would put it: it is not done, and it says why.
            vm.SafetyPanel.Inspector.Actions.Single(action => action.Key == "all").Run();
            Assert.Contains("LLEVA", vm.Message);
            Assert.Equal(0.0, vm.Draft.ValueOf(PropertyId.Parse("pushback.safetyPostLevel.desviador@3.2")));

            // A measure by hand in its field is the one of always.
            Enter(Field(vm, "desviador:length"), "20");
            Assert.Equal(new[] { "pushback.safetyPostLevel.desviador@3.2" }, Linked(vm));
        }

        [Fact]
        public void RemovingAFamilySaysWhichLinksLeaveWithItAndNingunoInASideToo()
        {
            var lateral = Editor(SelectiveSafetyDefaults.LateralType);
            Post(lateral, 1);
            Enter(Field(lateral, "lateral:P2"), "=LADO");
            lateral.SafetyPanel.Inspector.Variant.SelectedValue = RackCadSafetyPanelViewModel.NoVariant;
            Assert.True(lateral.SafetyPanel.Inspector.IsAsking);
            Assert.Contains("el vínculo de «Lado del protector lateral de P2»", lateral.SafetyPanel.Inspector.AskLoss);
            lateral.SafetyPanel.Inspector.ConfirmRemove();
            Assert.Empty(Linked(lateral));

            // «Ninguno» of a side asks nothing and is done: what leaves is said.
            var boots = Editor(SelectiveSafetyDefaults.BotaType, twoWay: true);
            Post(boots, 1);
            Enter(Field(boots, "bota:B.P2"), "=LADO");
            Enter(Field(boots, "bota:A.P2"), "=LADO");
            List(boots, "typeB").SelectedValue = List(boots, "typeB").Options.Single(option => PushBackDefenseSides.IsNone(option.Value)).Value;
            Assert.Equal(new[] { "pushback.sidePost.botaLado@1.2" }, Linked(boots));
            Assert.Contains("Se fue el vínculo de «", boots.Message);
            Assert.DoesNotContain(Keys(boots), key => key == "s:bota:B.P2");
        }

        [Fact]
        public void TheLabelsFollowTheSidesOfTheRackAndAPendingTextOfAPostThatLeavesIsSaid()
        {
            var vm = Editor(SelectiveSafetyDefaults.BotaType);
            Assert.Equal("Ubicación general", List(vm, "generalA").Label);
            vm.TwoWay = true;
            Assert.Equal("Ubicación general · lado A", List(vm, "generalA").Label);
            vm.TwoWay = false;
            Assert.Equal("Ubicación general", List(vm, "generalA").Label);

            Post(vm, 2);
            Field(vm, "bota:A.P3").Type("=LA");
            PushBackLinkFieldsTests.Element(vm, "fronts").Type("1");
            Assert.True(PushBackLinkFieldsTests.Element(vm, "fronts").CommitByEnter(), PushBackLinkFieldsTests.Element(vm, "fronts").Error);
            Assert.Equal(1, vm.Draft.SlotCount);
            Assert.Contains("Se descartó lo escrito sin confirmar en «", vm.Message);
            Assert.DoesNotContain(Fields(vm).OfType<SelectiveLinkedFieldItem>(), field => field.IsPending);
        }
    }
}
