#nullable enable
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.LinkedSafetyFixture;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 18: in «Extremos y seguridad» of a Selectivo, the side of the botas, of the protector lateral and of the desviador, its levels
    /// by post and the place of the tope have the field of their variable. Generic sample racks, no data of a client.
    /// </summary>
    public sealed class SelectiveSafetyFieldLinksTests
    {
        private static string Id(int n) => "5c1d7a3e-2b4f-4d8c-9e6a-0b3d5f7a9c1" + n;

        private static ProjectVariableDocument Option(int n, string name, VariableType type, string text) => new ProjectVariableDocument
        {
            VariableId = Id(n), Name = name, Type = type.ToString(), Definition = new ProjectVariableDefinitionDocument { Kind = "choice", Text = text },
        };

        private static ProjectVariablesReadResult Register(string side = "SideLeft", string where = "TopeGap1") => Variables(
            Option(1, "LADO", VariableType.ChoiceSide, side), Option(2, "AUTO", VariableType.ChoiceSide, "SideAuto"), Option(3, "DONDE", VariableType.ChoiceTopeWhere, where),
            Option(4, "CONTRA", VariableType.ChoiceTopeAgainst, "AgainstRight"), new ProjectVariableDocument
            {
                VariableId = Id(5), Name = "LLEVA", Type = VariableType.Boolean.ToString(), Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = 0.0 },
            });

        private static string Bota => SelectiveSafetyDefaults.BotaType;

        private static string Lateral => SelectiveSafetyDefaults.LateralType;

        private static string Desviador => SelectiveSafetyDefaults.DesviadorType;

        private static SelectiveEditorViewModel Editor(string type, SelectivePalletDesign? design = null, ProjectVariablesReadResult? register = null)
        {
            var vm = Linkable(Carrying(type, design), register ?? Register());
            Inspect(vm, type);
            return vm;
        }

        // I-74 Lote 23: the field of the variable of a list is under it, right after it.
        private static string[] Keys(SelectiveEditorViewModel vm) => vm.SafetyPanel.Inspector.Fields
            .SelectMany(field => ListVariables.Of(field) is { } under ? new[] { KeyOf(field), under.Key } : new[] { KeyOf(field) }).ToArray();

        private static SelectiveLinkedFieldItem Link(SelectiveEditorViewModel vm, string key)
            => Assert.Single(vm.SafetyPanel.Inspector.Fields.OfType<SelectiveLinkedFieldItem>()
                .Concat(ListVariables.Under(vm.SafetyPanel.Inspector.Fields.Cast<object?>().Append(vm.SafetyPanel.Inspector.Variant))), field => field.Key == key);

        private static SelectiveChoiceItem List(SelectiveEditorViewModel vm, string key) => Choice(vm.SafetyPanel.Inspector.Fields, key);

        private static void Post(SelectiveEditorViewModel vm, int post)
            => List(vm, RackCadSafetyPanelViewModel.LinkPostKey).SelectedValue = List(vm, RackCadSafetyPanelViewModel.LinkPostKey).Options[post].Value;

        private static string Refused(SelectiveLinkedFieldItem field, string text)
        {
            field.Type(text);
            Assert.False(field.CommitByEnter());
            var error = field.Error;
            field.Cancel();
            return error;
        }

        private static string Shown(SelectiveChoiceItem list) => list.Options.Single(option => option.Value == list.ValueInForce).Label;

        [Fact]
        public void EachFamilyHasItsFieldsNextToTheOnesByHand()
        {
            Assert.Equal(new[] { "side", "bota:side", "linkPost", "s:bota:P1" }, Keys(Editor(Bota)));
            Assert.Equal(new[] { "linkPost", "s:lateral:P1" }, Keys(Editor(Lateral)).Where(key => key != "how").ToArray());
            var desviador = Keys(Editor(Desviador));
            Assert.Equal(new[] { "side", "desviador:side" }, desviador.Take(2));
            // The variable of the variant is under its list (I-74 Lote 23).
            foreach (var (type, key) in new[] { (Bota, "botaVariante"), (Lateral, "lateralVariante"), (Desviador, "desviadorVariante") })
                Assert.Equal(key, Editor(type).SafetyPanel.Inspector.Variant.Variable?.Key);
            Assert.Equal(new[] { "linkPost", "s:desviador:P1 · N1" }, desviador.SkipWhile(key => key != "linkPost").Take(2));
            var tope = Keys(Editor(Tope, TwoFondos()));
            Assert.Equal(new[] { "donde", "tope:donde", "contra", "tope:contra" }, tope.SkipWhile(key => key != "donde").Take(4));
            Assert.DoesNotContain("linkPost", tope);
        }

        [Fact]
        public void WithoutTheVariablesTheFieldsAreTheOnesOfAlways()
        {
            foreach (var type in new[] { Bota, Lateral, Desviador, Tope })
            {
                var vm = SelectiveEditor(Carrying(type));
                Inspect(vm, type);
                Assert.Empty(vm.SafetyPanel.Inspector.Fields.OfType<SelectiveLinkedFieldItem>());
                Assert.DoesNotContain("linkPost", Keys(vm));
            }
        }

        [Fact]
        public void TheGeneralSideOfItsVariableIsShownInItsListAndNotInTheVariant()
        {
            var vm = Editor(Bota);
            Enter(Link(vm, "bota:side"), "=LADO");
            Assert.Equal(SafetySide.Left, RackCadSafetyEdit.BootGeneral(Selected(vm, Bota)));
            Assert.Equal(ListVariable.Value, List(vm, "side").SelectedValue);
            Assert.Equal(RackCadSafetyWords.Side(RackCadSafetySystem.Selective, SafetySide.Left), Shown(List(vm, "side")));
            Assert.Equal(RackCadSafetyWords.Side(RackCadSafetySystem.Selective, SafetySide.Left), Link(vm, "bota:side").EffectiveText);
            Assert.False(vm.SafetyPanel.Inspector.Variant.IsReadOnly);
            Assert.NotEqual(ListVariable.Value, vm.SafetyPanel.Inspector.Variant.SelectedValue);
            Assert.Contains("postes que van en automático", Refused(Link(vm, "bota:side"), "=AUTO"));
            Assert.Equal(SafetySide.Left, RackCadSafetyEdit.BootGeneral(Selected(vm, Bota)));

            Link(vm, "bota:side").Unlink();
            Assert.False(List(vm, "side").IsReadOnly);
            Assert.Equal(SafetySide.Left, RackCadSafetyEdit.BootGeneral(Selected(vm, Bota)));
            Assert.NotEqual(ListVariable.Value, List(vm, "side").SelectedValue);
        }

        /// <summary>The panel draws the boxes of one post at a time: what is linked or half written in another one stays.</summary>
        [Fact]
        public void TheListOfThePostGivesItsFieldsAndKeepsTheOthers()
        {
            var vm = Editor(Bota);
            var posts = List(vm, RackCadSafetyPanelViewModel.LinkPostKey);
            Assert.Equal(vm.Draft.Design!.Bays.Count + 1, posts.Options.Count);
            Post(vm, 1);
            Assert.Same(posts, List(vm, RackCadSafetyPanelViewModel.LinkPostKey));
            Enter(Link(vm, "s:bota:P2"), "=LADO");
            Assert.Equal(SafetySide.Left, RackCadSafetyEdit.BootOwn(Selected(vm, Bota)!, 1));
            Post(vm, 0);
            Link(vm, "s:bota:P1").Type("=LAD");
            Post(vm, 1);
            Assert.Equal("=LADO", Link(vm, "s:bota:P2").Text);
            Assert.Equal("Automático (el lado general)", OptionOf(vm, "=AUTO"));
            Post(vm, 0);
            Assert.Equal("=LAD", Link(vm, "s:bota:P1").Text);

            string OptionOf(SelectiveEditorViewModel editor, string text)
            {
                Enter(Link(editor, "s:bota:P2"), text);
                return Link(editor, "s:bota:P2").EffectiveText;
            }
        }

        [Fact]
        public void TheProtectorLateralOfAPostSaysItsWords()
        {
            var vm = Editor(Lateral);
            Enter(Link(vm, "s:lateral:P1"), "=LADO");
            Assert.Equal(RackCadSafetyWords.SideGuard(RackCadSafetySystem.Selective, SafetySide.Left), Link(vm, "s:lateral:P1").EffectiveText);
            Assert.Equal(SafetySide.Left, RackCadSafetyEdit.LateralAt(Selected(vm, Lateral)!, 0, vm.Draft.Design!.Bays.Count + 1, RackCadSafetySystem.Selective));
            Assert.Contains("no tiene lado «Automático»", Refused(Link(vm, "s:lateral:P1"), "=AUTO"));
        }

        [Fact]
        public void ALevelOfTheDesviadorIsGovernedAndItsTableDoesNotChangeIt()
        {
            var vm = Editor(Desviador);
            Post(vm, 1);
            Enter(Link(vm, "s:desviador:P2 · N1"), "=LLEVA");
            var off = Assert.Single(Selected(vm, Desviador)!.DesviadorOffCells);
            Assert.Equal((1, 0), (off.Frente, off.Level));

            vm.SafetyPanel.Inspector.Actions.Single(action => action.Key == "all").Run(); // «En todos los niveles» would put it
            Assert.Contains("esviador de P2 · N1", vm.Message);
            Assert.Single(Selected(vm, Desviador)!.DesviadorOffCells);
            Assert.DoesNotContain(vm.SafetyPanel.Inspector.Fields.OfType<SelectiveLinkedFieldItem>(), field => field.Key == "s:desviador:P2 · N9");
        }

        [Fact]
        public void TheTopeOfItsVariableIsShownInItsListsAndAFaceHasNoFondoToChoose()
        {
            var vm = Editor(Tope, TwoFondos());
            Enter(Link(vm, "tope:contra"), "=CONTRA");
            Enter(Link(vm, "tope:donde"), "=DONDE");
            Assert.Equal((ListVariable.Value, ListVariable.Value), (List(vm, "donde").SelectedValue, List(vm, "contra").SelectedValue));
            Assert.Equal("Entre fondo 1 y fondo 2", Link(vm, "tope:donde").EffectiveText);
            Assert.Equal((1, SelectiveTopePosition.AgainstRight), (SelectiveTopePosition.Read(Selected(vm, Tope)!, 2).Gap, SelectiveTopePosition.Read(Selected(vm, Tope)!, 2).Against));

            Link(vm, "tope:contra").Unlink();
            Link(vm, "tope:donde").Unlink();
            List(vm, "donde").SelectedValue = SelectiveTopePosition.LeftFace;
            Assert.Equal(string.Empty, vm.MessageIsError ? vm.Message : string.Empty);
            Assert.DoesNotContain("contra", Keys(vm));
            Assert.DoesNotContain("tope:contra", Keys(vm));
        }

        [Fact]
        public void FewerFondosThatTakeTheGapOfTheVariableAwayAreRefusedAndSayWhy()
        {
            var vm = Editor(Tope, TwoFondos());
            Enter(Link(vm, "tope:donde"), "=DONDE");
            vm.SelectedTab = 0;
            Assert.NotNull(vm.Draft.SetFondoCount(1).Error);
            Assert.Contains("con 1 fondo el tope no puede ir en «Entre fondo 1 y fondo 2»", vm.Draft.SetFondoCount(1).Error);
            Assert.Equal(2, vm.Draft.FondoCount);
        }

        [Fact]
        public void RemovingTheFamilyNamesTheLinksThatLeaveWithIt()
        {
            var vm = Editor(Bota);
            Post(vm, 1);
            Enter(Link(vm, "s:bota:P2"), "=LADO");
            Enter(Link(vm, "bota:side"), "=LADO");
            vm.SafetyPanel.Inspector.Variant.SelectedValue = RackCadSafetyPanelViewModel.NoVariant;
            Assert.True(vm.SafetyPanel.Inspector.IsAsking);
            Assert.Contains(vm.SafetyPanel.Inspector.AskLoss, line => line.Contains("lado de las botas de P2") && line.Contains("«LADO»"));
            Assert.Contains(vm.SafetyPanel.Inspector.AskLoss, line => line.Contains("lado general") && line.Contains("«LADO»"));
            vm.SafetyPanel.Inspector.ConfirmRemove();
            Assert.Null(Selected(vm, Bota));
            Assert.Empty(vm.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates.Where(pair => pair.Value.IsReference));
        }
    }
}
