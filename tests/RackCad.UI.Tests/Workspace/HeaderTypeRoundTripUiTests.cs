#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-72, R-8 of the independent review (decisions §35): changing the type of cabecera of a rack and going back leaves the rack as it
    /// was. The type that is left keeps its post and its peralte while the rack is open, and takes them again when the rack goes back to
    /// it; and the editor says what the change did. Before, a formed rack of a post of 5 in came back with the peralte of the channel.
    /// </summary>
    [Collection(RealFocusWindowCollection.Name)] // I-74: P-15 keeps a list open with the real focus across frames of the dispatcher
    public class HeaderTypeRoundTripUiTests
    {
        private const string Formed = nameof(FrameConstruction.Formed);
        private const string Structural = nameof(FrameConstruction.StructuralBolted);
        private const string FourInchPost = "POSTE_CPS_4_X_6.7_TROQUEL_REDONDO";

        private static SelectiveChoiceItem Of(IEnumerable<SelectiveChoiceItem> choices, string key) => choices.Single(choice => choice.Key == key);

        private static IEnumerable<SelectiveChoiceItem> Structure(SelectiveEditorViewModel vm)
            => vm.EssentialGroups.Single(group => group.Title == "Estructura").Fields.OfType<SelectiveChoiceItem>();

        private static string Widths(SelectiveEditorViewModel vm)
            => string.Join(" ", SelectiveDepthLayout.MasterGrid(vm.Draft.System!, vm.Draft.Catalog).PostXs.Select(x => Math.Round(x, 4)));

        [Fact]
        public void ASelectivoGoesBackToItsFormedPostAndPeralte()
        {
            var design = SelectiveWindowFixtures.Structure();
            design.PostPeralte = 5.0;
            var vm = SelectiveEditor(design);
            var post = vm.Draft.PostId;
            var widths = Widths(vm);
            var beams = Enumerable.Range(0, vm.Draft.LevelCount(0, 0)).Select(level => vm.Draft.Cell(0, 0, level).BeamId).ToArray();
            Assert.Equal(5.0, vm.Draft.PostPeralte);

            Of(Structure(vm), "headerConstruction").SelectedValue = Structural;

            Assert.Equal(FrameConstruction.StructuralBolted, vm.Draft.HeaderConstruction);
            Assert.NotEqual(post, vm.Draft.PostId);
            Assert.NotEqual(5.0, vm.Draft.PostPeralte);
            // The editor says what the change did: the post and the peralte the rack takes.
            Assert.Contains("Tipo de cabecera: Estructural atornillada.", vm.Message);
            Assert.Contains("peralte", vm.Message);

            Of(Structure(vm), "headerConstruction").SelectedValue = Formed;

            Assert.Equal(FrameConstruction.Formed, vm.Draft.HeaderConstruction);
            Assert.Equal(post, vm.Draft.PostId);
            Assert.Equal(5.0, vm.Draft.PostPeralte);
            Assert.Equal(widths, Widths(vm));
            Assert.Equal(beams, Enumerable.Range(0, vm.Draft.LevelCount(0, 0)).Select(level => vm.Draft.Cell(0, 0, level).BeamId).ToArray());
            Assert.Contains("Tipo de cabecera: Formada.", vm.Message);
        }

        [Fact]
        public void AStructuralSelectivoGoesBackToTheChannelItHad()
        {
            var vm = SelectiveEditor();
            Of(Structure(vm), "headerConstruction").SelectedValue = Structural;
            Of(Structure(vm), "post").SelectedValue = FourInchPost;
            Assert.Equal(FourInchPost, vm.Draft.PostId);
            Assert.Equal(4.0, vm.Draft.PostPeralte);

            Of(Structure(vm), "headerConstruction").SelectedValue = Formed;
            Assert.Equal(FrameConstruction.Formed, vm.Draft.HeaderConstruction);
            Assert.Equal(3.0, vm.Draft.PostPeralte); // the peralte the formed rack had

            Of(Structure(vm), "headerConstruction").SelectedValue = Structural;
            Assert.Equal(FourInchPost, vm.Draft.PostId);
            Assert.Equal(4.0, vm.Draft.PostPeralte);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ADinamicoAndAPushBackGoBackToTheirFormedPostAndPeralte(bool pushBack)
        {
            StaTestRunner.Run(() =>
            {
                var catalog = UiSupport.LoadCatalogSafe();
                IReadOnlyList<SelectiveChoiceItem> Choices;
                Func<string?> post;
                Func<double> peralte;
                Func<string> message;
                if (pushBack)
                {
                    var draft = PushBackDraftEditor.CreateNew(catalog);
                    draft.State.PostPeralte = 4.5;
                    Assert.True(draft.Recompose(), draft.LastError);
                    var vm = new PushBackEditorViewModel(draft, "PB", isNewRack: true);
                    Choices = vm.HeaderChoices;
                    post = () => draft.State.PostCatalogId;
                    peralte = () => draft.State.PostPeralte;
                    message = () => vm.Message;
                }
                else
                {
                    var draft = DynamicDraftEditor.CreateNew(catalog);
                    draft.PostPeralte = 4.5;
                    Assert.True(draft.Recompose(), draft.LastError);
                    var vm = new DynamicEditorViewModel(draft, "DIN", isNewRack: true);
                    Choices = vm.HeaderChoices;
                    post = () => draft.PostCatalogId;
                    peralte = () => draft.PostPeralte;
                    message = () => vm.Message;
                }

                var formedPost = post();
                Assert.Equal(4.5, peralte());

                Of(Choices, "headerConstruction").SelectedValue = Structural;
                Assert.NotEqual(formedPost, post());
                Assert.NotEqual(4.5, peralte());
                Assert.Contains("Tipo de cabecera: Estructural atornillada.", message());

                Of(Choices, "headerConstruction").SelectedValue = Formed;
                Assert.Equal(formedPost, post());
                Assert.Equal(4.5, peralte());
                Assert.Contains("Tipo de cabecera: Formada.", message());
            });
        }

        [Fact]
        public void APushBackWhosePeralteIsTheOneOfTheCabeceraGoesBackToIt()
        {
            StaTestRunner.Run(() =>
            {
                // A new formed Push Back holds 0 as the peralte of its posts: «el de la cabecera». It is what it takes again.
                var draft = PushBackDraftEditor.CreateNew(UiSupport.LoadCatalogSafe());
                Assert.True(draft.Recompose(), draft.LastError);
                var vm = new PushBackEditorViewModel(draft, "PB", isNewRack: true);
                var formedPost = draft.State.PostCatalogId;
                Assert.Equal(0.0, draft.State.PostPeralte);

                Of(vm.HeaderChoices, "headerConstruction").SelectedValue = Structural;
                Assert.True(draft.State.PostPeralte > 0.0); // the peralte of the channel

                Of(vm.HeaderChoices, "headerConstruction").SelectedValue = Formed;
                Assert.Equal(formedPost, draft.State.PostCatalogId);
                Assert.Equal(0.0, draft.State.PostPeralte);
                Assert.Contains("peralte: el de la cabecera.", vm.Message);
            });
        }

        // ---- I-74 (Proposal V5 §4, P-15): the linkable peralte and the type of cabecera ---------------------------------------------

        [Fact]
        public void TheLinkedPeralteOfAStructuralSelectivoIsReadOnlyAndSaysThePostGivesIt()
        {
            var vm = Linkable();
            var item = PeralteItem(vm);
            Assert.False(item.IsReadOnly);

            Of(Structure(vm), "headerConstruction").SelectedValue = Structural;

            Assert.Equal(FrameConstruction.StructuralBolted, vm.Draft.HeaderConstruction);
            Assert.Same(item, PeralteItem(vm)); // the field does not change of type between the modes
            Assert.True(item.IsReadOnly);
            Assert.False(item.IsEditable);
            Assert.False(item.CanUnlink);
            Assert.Contains("Lo da el poste seleccionado", item.Hint);
            Assert.Equal(vm.Draft.PostPeralte.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + " in", item.EffectiveText);
            item.Type("4");
            Assert.False(item.CommitByEnter());
            Assert.NotEqual(4.0, vm.Draft.PostPeralte);

            Of(Structure(vm), "headerConstruction").SelectedValue = Formed;

            Assert.Same(item, PeralteItem(vm));
            Assert.False(item.IsReadOnly);
            Assert.Equal(3.0, vm.Draft.PostPeralte);
        }

        [Fact]
        public void ChoosingStructuralWithTheMouseWithThePeralteLinkedIsRefusedAndTheItemIsTheSame()
        {
            StaTestRunner.Run(() =>
            {
                var vm = Linkable(peralte: LinkedTo(VarA));
                var item = PeralteItem(vm);
                var view = new SelectiveEditorView(vm);
                var window = new Window { Content = view, Width = 1500, Height = 900, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
                window.Show();
                try
                {
                    Pump();
                    view.Tabs.SelectedItem = view.RackTab;
                    Pump();
                    var list = Descendants<ComboBox>(view).Single(c => System.Windows.Automation.AutomationProperties.GetName(c) == "Tipo de cabecera");

                    // The list is opened and its item gets the mouse-up of the left button, as the click of the user (the path of I-73).
                    list.Focus();
                    list.IsDropDownOpen = true;
                    Pump();
                    var index = list.Items.Cast<SelectiveChoiceOption>().ToList().FindIndex(o => o.Value == Structural);
                    Assert.True(index >= 0);
                    var option = Assert.IsType<ComboBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(index));
                    option.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0,
                        System.Windows.Input.MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
                    Pump();
                    Pump();

                    Assert.Equal(FrameConstruction.Formed, vm.Draft.HeaderConstruction);
                    Assert.True(item.IsLinked);
                    Assert.Same(item, PeralteItem(vm));
                    Assert.EndsWith(" Desvincula primero el peralte del poste.", Of(Structure(vm), "headerConstruction").Error);
                    Assert.StartsWith(SelectiveFormedOnlyBinding.RefusalText, Of(Structure(vm), "headerConstruction").Error);
                    Assert.Equal(Formed, Of(Structure(vm), "headerConstruction").SelectedValue);
                    Assert.Same(list, Descendants<ComboBox>(view).Single(c => System.Windows.Automation.AutomationProperties.GetName(c) == "Tipo de cabecera"));
                }
                finally
                {
                    window.Close();
                }
            });
        }

        // What is waiting in the dispatcher runs, as between two actions of the user.
        private static void Pump()
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
        }

        // ---- the hint of the selector, in the three editors (the Dinámico did not show it) ---------------------------------

        [Theory]
        [InlineData("Selectivo")]
        [InlineData("Dinámico")]
        [InlineData("Push Back")]
        public void TheSelectorOfTheTypeShowsItsHintInTheThreeEditors(string system)
        {
            StaTestRunner.Run(() =>
            {
                var catalog = UiSupport.LoadCatalogSafe();
                FrameworkElement view;
                switch (system)
                {
                    case "Selectivo":
                    {
                        var editor = new SelectiveEditorView(SelectiveEditor());
                        Lay(editor);
                        editor.Tabs.SelectedItem = editor.RackTab;
                        view = editor;
                        break;
                    }
                    case "Dinámico":
                    {
                        var editor = new DynamicEditorView(new DynamicEditorViewModel(DynamicDraftEditor.CreateNew(catalog), "DIN", isNewRack: true));
                        editor.Tabs.SelectedItem = editor.RackTab;
                        view = (FrameworkElement)editor.RackTab.Content;
                        break;
                    }
                    default:
                    {
                        var editor = new PushBackEditorView(new PushBackEditorViewModel(PushBackDraftEditor.CreateNew(catalog), "PB", isNewRack: true));
                        editor.Tabs.SelectedItem = editor.RackTab;
                        view = (FrameworkElement)editor.RackTab.Content;
                        break;
                    }
                }

                Lay(view);
                Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
                Lay(view);

                Assert.Contains(Descendants<TextBlock>(view), text => text.Text == "El de todas las cabeceras del rack." && Shown(text));
            });
        }

        // Not collapsed, nor inside something that is: the view is laid out with no window, so IsVisible says nothing here.
        private static bool Shown(DependencyObject element)
        {
            for (var current = element; current != null; current = System.Windows.Media.VisualTreeHelper.GetParent(current))
            {
                if (current is UIElement ui && ui.Visibility != Visibility.Visible) return false;
            }

            return true;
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
    }
}
