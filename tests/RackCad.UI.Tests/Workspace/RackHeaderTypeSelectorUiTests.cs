#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Threading;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-72 A-9 (H-1 and H-2 of the smoke of A-8): what the SELECTORS of «Tipo de cabecera» and «Poste» show, on the real
    /// controls of the view. The tests of A-8 asked the view-model, and the view-model was right while the ComboBox showed
    /// something else: a refused type stayed selected on the screen, and the post went blank after the type changed.
    /// What is asked here is the option the control has SELECTED, which is what the user reads; its <c>SelectedValue</c>
    /// alone can already be the right one with another option, or none, selected.
    /// </summary>
    public class RackHeaderTypeSelectorUiTests
    {
        private const string Formed = nameof(FrameConstruction.Formed);
        private const string Structural = nameof(FrameConstruction.StructuralBolted);

        [Fact]
        public void ARefusedTypeGoesBackOnTheSelectorOfTheSelectivoToo()
        {
            StaTestRunner.Run(() =>
            {
                var vm = SelectiveEditor();
                vm.EditCabecera(0, 0);
                Choice(vm.EmbeddedCabecera!.PanelFields, "pArr").SelectedValue = BracingPattern.XBracing.ToString();
                vm.EmbeddedCabecera!.Apply();
                Assert.True(vm.Draft.HasCustomCabecera(0, 0), vm.Message);
                var view = Shown(vm);
                Assert.Equal(Formed, Selected(view, "Tipo de cabecera"));

                Pick(Combo(view, "Tipo de cabecera"), Structural);
                Settle(view);

                Assert.Contains("Un rack usa un solo tipo de cabecera", vm.Message);
                Assert.Equal(FrameConstruction.Formed, vm.Draft.HeaderConstruction);
                Assert.Equal(Formed, Selected(view, "Tipo de cabecera"));
                Assert.Equal(vm.Draft.PostId, Selected(view, "Poste"));

                // The way out the message names: «Volver a la calculada», and the same pick now changes the type.
                vm.ResetCabecera(0, 0);
                Settle(view);
                Pick(Combo(view, "Tipo de cabecera"), Structural);
                Settle(view);

                Assert.Equal(FrameConstruction.StructuralBolted, vm.Draft.HeaderConstruction);
                Assert.Equal(Structural, Selected(view, "Tipo de cabecera"));
                Assert.Equal(vm.Draft.PostId, Selected(view, "Poste"));
            });
        }

        [Fact]
        public void ThePostOfTheSelectivoIsShownAfterTheTypeChangesInBothDirections()
        {
            StaTestRunner.Run(() =>
            {
                var vm = SelectiveEditor();
                var view = Shown(vm);
                var formedPost = vm.Draft.PostId;
                Assert.Equal(formedPost, Selected(view, "Poste"));

                Pick(Combo(view, "Tipo de cabecera"), Structural);
                Settle(view);

                Assert.Equal(FrameConstruction.StructuralBolted, vm.Draft.HeaderConstruction);
                Assert.NotEqual(formedPost, vm.Draft.PostId);
                Assert.Equal(Structural, Selected(view, "Tipo de cabecera"));
                Assert.Equal(vm.Draft.PostId, Selected(view, "Poste"));

                Pick(Combo(view, "Tipo de cabecera"), Formed);
                Settle(view);

                Assert.Equal(FrameConstruction.Formed, vm.Draft.HeaderConstruction);
                Assert.Equal(Formed, Selected(view, "Tipo de cabecera"));
                Assert.Equal(vm.Draft.PostId, Selected(view, "Poste"));
            });
        }

        [Fact]
        public void APostPickedByHandInAStructuralRackStaysSelected()
        {
            StaTestRunner.Run(() =>
            {
                var vm = SelectiveEditor();
                var view = Shown(vm);
                Pick(Combo(view, "Tipo de cabecera"), Structural);
                Settle(view);
                var other = Combo(view, "Poste").Items.Cast<SelectiveChoiceOption>().Select(option => option.Value)
                    .First(value => value != vm.Draft.PostId);

                Pick(Combo(view, "Poste"), other);
                Settle(view);

                Assert.Equal(other, vm.Draft.PostId);
                Assert.Equal(other, Selected(view, "Poste"));
                Assert.Equal(Structural, Selected(view, "Tipo de cabecera"));
            });
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ThePostOfDinamicoAndPushBackIsShownAfterTheTypeChangesInBothDirections(bool pushBack)
        {
            // The same item of the same two selectors (SystemCabeceraChoices.Rack) on the views of the other two systems: the
            // content of their tab «Rack», laid out as RackCadSelectiveFidelityTests does.
            StaTestRunner.Run(() =>
            {
                var catalog = UiSupport.LoadCatalogSafe();
                FrameworkElement view;
                Func<string?> postId;
                if (pushBack)
                {
                    var draft = PushBackDraftEditor.CreateNew(catalog);
                    var editor = new PushBackEditorView(new PushBackEditorViewModel(draft, "PB", isNewRack: true));
                    editor.Tabs.SelectedItem = editor.RackTab;
                    view = (FrameworkElement)editor.RackTab.Content;
                    postId = () => draft.Design.Structure.HeaderPostCatalogId;
                }
                else
                {
                    var draft = DynamicDraftEditor.CreateNew(catalog);
                    var editor = new DynamicEditorView(new DynamicEditorViewModel(draft, "DIN", isNewRack: true));
                    editor.Tabs.SelectedItem = editor.RackTab;
                    view = (FrameworkElement)editor.RackTab.Content;
                    postId = () => draft.Design.HeaderPostCatalogId;
                }

                Settle(view);
                var formedPost = postId();
                Assert.False(string.IsNullOrEmpty(formedPost));
                Assert.Equal(formedPost, SelectedOf(view, "post"));

                Pick(Box(view, "headerConstruction"), Structural);
                Settle(view);

                Assert.NotEqual(formedPost, postId());
                Assert.Equal(Structural, SelectedOf(view, "headerConstruction"));
                Assert.Equal(postId(), SelectedOf(view, "post"));

                Pick(Box(view, "headerConstruction"), Formed);
                Settle(view);

                Assert.Equal(formedPost, postId());
                Assert.Equal(Formed, SelectedOf(view, "headerConstruction"));
                Assert.Equal(formedPost, SelectedOf(view, "post"));
            });
        }

        /// <summary>The selector of one of the two choices of the cabecera of the rack, by the key of its item.</summary>
        private static ComboBox Box(DependencyObject root, string key)
            => Descendants<ComboBox>(root).Single(combo => combo.DataContext is SelectiveChoiceItem choice && choice.Key == key);

        private static string? SelectedOf(DependencyObject root, string key)
            => (Box(root, key).SelectedItem as SelectiveChoiceOption)?.Value;

        // ---- H-3: two texts ---------------------------------------------------------------------------------------------

        [Fact]
        public void TheNoteOfTheCabeceraOfAStructuralRackDoesNotNameAFieldOfTypeItDoesNotHave()
        {
            StaTestRunner.Run(() =>
            {
                var vm = SelectiveEditor();
                var view = Shown(vm);
                Pick(Combo(view, "Tipo de cabecera"), Structural);
                Settle(view);
                vm.EditCabecera(0, 0);
                var cabecera = vm.EmbeddedCabecera!;

                Assert.True(cabecera.IsStructural);
                Assert.DoesNotContain(cabecera.Essentials.OfType<SelectiveChoiceItem>(), field => field.Key == "tipo");
                Assert.Equal("Cambiar la plantilla o el alto regenera la cabecera. La plantilla conserva los perfiles de poste y la profundidad. "
                             + "El peralte lo da el canal. El tipo de cabecera es el del rack y se elige en el rack.", cabecera.EssentialsNote);
            });
        }

        [Fact]
        public void TheMessageOfAnAppliedCabeceraReadsDelRackWhenTheRackHasNoName()
        {
            StaTestRunner.Run(() =>
            {
                var vm = SelectiveEditor();
                vm.Name = string.Empty;
                vm.EditCabecera(0, 1);
                Choice(vm.EmbeddedCabecera!.PanelFields, "pArr").SelectedValue = BracingPattern.XBracing.ToString();
                vm.EmbeddedCabecera!.Apply();

                Assert.True(vm.Draft.HasCustomCabecera(0, 1), vm.Message);
                Assert.StartsWith("Cabecera de P2 aplicada al borrador del rack, que queda «Modificado».", vm.Message);

                vm.ResetCabecera(0, 1);
                vm.Name = "Rack A";
                vm.EditCabecera(0, 1);
                Choice(vm.EmbeddedCabecera!.PanelFields, "pArr").SelectedValue = BracingPattern.XBracing.ToString();
                vm.EmbeddedCabecera!.Apply();

                Assert.True(vm.Draft.HasCustomCabecera(0, 1), vm.Message);
                Assert.StartsWith("Cabecera de P2 aplicada al borrador de Rack A, que queda «Modificado».", vm.Message);
            });
        }

        private static SelectiveEditorView Shown(SelectiveEditorViewModel vm)
        {
            var view = new SelectiveEditorView(vm);
            Lay(view);
            view.Tabs.SelectedItem = view.RackTab;
            Settle(view);
            return view;
        }

        /// <summary>What a pick of the user does: the control takes the option and its binding writes it.</summary>
        private static void Pick(ComboBox combo, string value)
            => combo.SelectedItem = combo.Items.Cast<SelectiveChoiceOption>().Single(option => option.Value == value);

        /// <summary>The value of the option the control shows as selected; null when it shows none.</summary>
        private static string? Selected(DependencyObject root, string name)
            => (Combo(root, name).SelectedItem as SelectiveChoiceOption)?.Value;

        private static ComboBox Combo(DependencyObject root, string name)
            => Descendants<ComboBox>(root).Single(combo => Name(combo) == name);

        /// <summary>The screen as the user sees it: the layout done and nothing left in the queue of the dispatcher.</summary>
        private static void Settle(FrameworkElement view)
        {
            Lay(view);
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
            Lay(view);
        }

        private static void Lay(FrameworkElement view)
        {
            view.Measure(new Size(1200, 900));
            view.Arrange(new Rect(0, 0, 1200, 900));
            view.UpdateLayout();
        }

        private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
        {
            var count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
            for (var i = 0; i < count; i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
                if (child is T match) yield return match;
                foreach (var nested in Descendants<T>(child)) yield return nested;
            }
        }

        private static string Name(UIElement element) => UIElementAutomationPeer.CreatePeerForElement(element).GetName();
    }
}
