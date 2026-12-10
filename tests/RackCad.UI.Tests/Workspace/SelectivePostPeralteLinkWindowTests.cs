#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.Controls;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// Serializes the I-74 tests that keep the REAL keyboard focus, or an open list, of a window shown across nested frames of the dispatcher
    /// (<see cref="SelectivePostPeralteLinkWindowTests"/>, P-11 and P-14; <see cref="HeaderTypeRoundTripUiTests"/>, P-15). Every test body
    /// of this suite runs on ONE STA thread (<see cref="StaTestRunner"/>), and the frame a test pushes between two actions of the user runs
    /// inside itself the bodies of OTHER test classes of the parallel collections, which show and activate their own windows. Each such
    /// activation takes the focus from the field: the control does what its contract says when the focus leaves with a live text, and raises
    /// one more refusal (measured: four activations, five refusals). That is how the CI of <c>86d6cf94</c> failed with five refusals where
    /// the gesture gives one. Alone, the frame only has the work of the test. It is the remedy and the idiom of
    /// <see cref="RackModalHostWindowCollection"/>: two classes; the rest of the suite keeps its parallelism.
    /// </summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class RealFocusWindowCollection
    {
        public const string Name = "rackcad-real-focus-window";
    }

    /// <summary>
    /// I-74 (Proposal V5 §4, P-11, P-14): «Peralte del poste» of a Selectivo of the drawing on the view, in a window shown: the
    /// <see cref="LinkedPropertyEditor"/> of the field with the keyboard and the mouse, as the user reaches it. The view model decides; the
    /// view only forwards what the control did.
    /// </summary>
    [Collection(RealFocusWindowCollection.Name)]
    public sealed class SelectivePostPeralteLinkWindowTests
    {
        private const string TooBigFor = "No se aplicó el peralte de 4 in: el medio frente de F2 dejaría de caber";

        // What is waiting in the dispatcher runs, as between two actions of the user.
        private static void Pump()
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
        }

        private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
        {
            for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
                if (child is T match) yield return match;
                foreach (var nested in Descendants<T>(child)) yield return nested;
            }
        }

        // A key of the user on the box of the field: the control reads it in PreviewKeyDown.
        private static void Press(TextBox box, Key key)
        {
            box.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(box)!, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
            Pump();
        }

        // The user types in the box (the text replaced at once, as a paste or a selection typed over).
        private static void Type(TextBox box, string text)
        {
            box.Focus();
            box.Text = text;
            Pump();
        }

        // A click on the option of that variable in the list of the field: the mouse selects it and its button goes up on it.
        private static void Click(LinkedPropertyEditor editor, string variableId)
        {
            var list = editor.Candidates;
            Pump();
            var index = list.Items.Cast<LinkedPropertyOption>().ToList().FindIndex(o => o.VariableId.Value == variableId);
            Assert.True(index >= 0, variableId);
            list.SelectedIndex = index;
            Pump();
            var item = list.ItemContainerGenerator.ContainerFromIndex(index) as ListBoxItem;
            UIElement target = item ?? (UIElement)list;
            target.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.PreviewMouseUpEvent });
            Pump();
        }

        // The editor in a window shown, on the tab «Rack», with the field of the peralte.
        private static void InTheWindow(SelectiveEditorViewModel vm, Action<SelectiveEditorView, LinkedPropertyEditor, SelectiveLinkedFieldItem> body)
        {
            StaTestRunner.Run(() =>
            {
                var view = new SelectiveEditorView(vm);
                var window = new Window { Content = view, Width = 1500, Height = 900, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
                window.Show();
                try
                {
                    Pump();
                    view.Tabs.SelectedItem = view.RackTab;
                    Pump();
                    // I-74 Lote 02 (map, D-17): the tab «Rack» has the editors of the holguras too; the one of the peralte is the one with its session.
                    var editor = Assert.Single(Descendants<LinkedPropertyEditor>(view), e => ReferenceEquals(e.Session, PeralteItem(vm).Session));
                    Assert.Same(PeralteItem(vm).Session, editor.Session);
                    body(view, editor, PeralteItem(vm));
                }
                finally
                {
                    window.Close();
                }
            });
        }

        [Fact]
        public void EnterAndTabInTheFieldCommitAsTheViewModelDoes()
        {
            var vm = Linkable();
            InTheWindow(vm, (view, editor, item) =>
            {
                var box = editor.Box;
                Type(box, "3.5");
                Assert.True(item.IsPending);
                Assert.True(vm.IsDirty);

                Press(box, Key.Enter);
                Assert.Equal(3.5, vm.Draft.PostPeralte);
                Assert.Equal(LinkedPropertyEditState.Literal(3.5), PeralteState(vm));
                Assert.False(item.IsPending);
                Assert.Equal("3.5", box.Text);

                // Tab: the focus leaves the field, and a literal over a literal is committed.
                Type(box, "3.25");
                Assert.True(box.IsKeyboardFocused);
                box.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                Pump();
                Assert.False(box.IsKeyboardFocused);
                Assert.Equal(3.25, vm.Draft.PostPeralte);
                Assert.False(item.IsPending);
                Assert.Equal("3.25", box.Text);
                Assert.Same(editor, Assert.Single(Descendants<LinkedPropertyEditor>(view), e => ReferenceEquals(e.Session, item.Session)));
            });
        }

        [Fact]
        public void AClickOnAReferenceOfTheListCommitsItWithoutException()
        {
            var vm = Linkable(register: Peraltes(a: 3.5));
            InTheWindow(vm, (view, editor, item) =>
            {
                Type(editor.Box, "=");
                Assert.True(editor.Candidates.Items.Count >= 2);

                Click(editor, VarA);

                Assert.Equal(VariableId.Parse(VarA), PeralteState(vm).Source.VariableId);
                Assert.Equal(3.5, vm.Draft.PostPeralte);
                Assert.True(item.IsLinked);
                Assert.Equal("=A", editor.Box.Text);
                Assert.Equal("Variable de proyecto «A»", item.SourceText);
                Assert.Same(editor, Assert.Single(Descendants<LinkedPropertyEditor>(view), e => ReferenceEquals(e.Session, item.Session)));
            });
        }

        [Fact]
        public void ARefusalOfTheAdmissionKeepsTheTextInTheFieldAndTheControlRaisesRefused()
        {
            var vm = Linkable(SplitSecondFront(rest: 0.6));
            InTheWindow(vm, (view, editor, item) =>
            {
                var refusals = new List<string>();
                editor.Refused += (_, reason) => refusals.Add(reason);

                Type(editor.Box, "4");
                Press(editor.Box, Key.Enter);

                Assert.StartsWith(TooBigFor, Assert.Single(refusals));
                Assert.Equal("4", editor.Box.Text);
                Assert.True(item.IsPending);
                Assert.StartsWith(TooBigFor, item.Error);
                Assert.Equal(3.0, vm.Draft.PostPeralte);
                Assert.True(vm.IsDirty);
            });
        }

        [Fact]
        public void EscapeInTheFieldRestoresTheCommittedText()
        {
            var vm = Linkable();
            InTheWindow(vm, (view, editor, item) =>
            {
                Type(editor.Box, "3.5");
                Assert.True(vm.IsDirty);

                Press(editor.Box, Key.Escape);

                Assert.Equal("3", editor.Box.Text);
                Assert.False(item.IsPending);
                Assert.False(vm.IsDirty);
                Assert.Equal("Limpio", vm.StatusText);
                Assert.Equal(3.0, vm.Draft.PostPeralte);
            });
        }

        [Fact]
        public void AReferenceChosenWithTheMouseThatLeavesAMedioFrenteWithNoRoomIsRefusedWithoutException()
        {
            var vm = Linkable(SplitSecondFront(rest: 0.6)); // B = 4 in
            InTheWindow(vm, (view, editor, item) =>
            {
                var refusals = new List<string>();
                editor.Refused += (_, reason) => refusals.Add(reason);

                Type(editor.Box, "=");
                Click(editor, VarB);

                Assert.StartsWith(TooBigFor, Assert.Single(refusals));
                Assert.Equal(LinkedPropertyEditState.Literal(3.0), PeralteState(vm));
                Assert.Equal(3.0, vm.Draft.PostPeralte);
                Assert.StartsWith(TooBigFor, item.Error);
                Assert.Same(editor, Assert.Single(Descendants<LinkedPropertyEditor>(view), e => ReferenceEquals(e.Session, item.Session)));
            });
        }

        /// <summary>
        /// I-74 Lote 02 (AR-L02-21): «Histórica» (0 in the register, not a valid peralte) chosen with the mouse is refused by the session before
        /// the admission; the field says it with the text of the Lote 01 (L-06), also right after an Enter refused that left a diagnostic in the
        /// session. Nothing changes.
        /// </summary>
        [Fact]
        public void AVariableThatIsNotAValidPeralteChosenWithTheMouseSaysTheTextOfTodayEvenAfterARefusedEnter()
        {
            var vm = Linkable(register: Holguras(historic: 0.0));
            InTheWindow(vm, (view, editor, item) =>
            {
                Type(editor.Box, "=");
                Click(editor, VarHistoric);
                Assert.Equal(SelectiveDraftEditor.InvalidAllPostsPeralteText, item.Error);

                // An Enter refused (a name that does not exist), and then the choice.
                Type(editor.Box, "=Hist");
                Press(editor.Box, Key.Enter);
                Assert.Equal("La fórmula nombra una variable que no existe: elige una de la lista.", item.Error);
                Click(editor, VarHistoric);

                Assert.Equal(SelectiveDraftEditor.InvalidAllPostsPeralteText, item.Error);
                Assert.Equal("=Hist", editor.Box.Text);
                Assert.True(item.IsPending);
                Assert.Equal(LinkedPropertyEditState.Literal(3.0), PeralteState(vm));
                Assert.Equal(3.0, vm.Draft.PostPeralte);
            });
        }

        /// <summary>
        /// I-74 (Proposal V5 §§4, 6.2, AR-I74-13): Escape after typing the committed text again. The session was live with the same text,
        /// so putting it back changes no text and raises no TextChanged; the field still says it was cancelled, and the pending and
        /// «Modificado» go away without asking the admission nor writing.
        /// </summary>
        [Fact]
        public void EscapeAfterRetypingTheCommittedTextClearsThePendingAndModified()
        {
            var vm = Linkable();
            InTheWindow(vm, (view, editor, item) =>
            {
                Type(editor.Box, "3.5");
                Type(editor.Box, "3"); // the committed text again: the session is still live
                Assert.True(vm.IsDirty);

                Press(editor.Box, Key.Escape);

                Assert.Equal("3", editor.Box.Text);
                Assert.False(item.IsPending);
                Assert.False(vm.IsDirty);
                Assert.Equal("Limpio", vm.StatusText);
                Assert.Equal(3.0, vm.Draft.PostPeralte);
            });
        }

        /// <summary>
        /// L02-OVP-01 (control, L-06): the button «Desvincular» of the linked peralte, in a window shown, keeps the name of automation and the
        /// tooltip of the Lote 01, word for word, now that the template of the item is shared with the holguras.
        /// </summary>
        [Fact]
        public void TheButtonDesvincularOfTheLinkedPeralteKeepsItsTextsOfTheLote01()
        {
            var vm = Linkable(peralte: LinkedTo(VarA));
            InTheWindow(vm, (view, editor, item) =>
            {
                Assert.True(item.CanUnlink);
                var unlink = Assert.Single(Descendants<Button>(view), button => ReferenceEquals(button.DataContext, item) && Equals(button.Content, "Desvincular"));
                Assert.Equal(Visibility.Visible, unlink.Visibility);

                Assert.Equal("Desvincular el peralte del poste", AutomationProperties.GetName(unlink));
                Assert.Equal("El peralte queda como un número: el valor en vigor, completo.", unlink.ToolTip as string);
            });
        }
    }
}
