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
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.Controls;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 02 (Proposal V3 §4.1): «Holgura horizontal» and «Holgura vertical» of a Selectivo of the drawing, in a window shown and at the
    /// boundaries of the editor and of the window: the <see cref="LinkedPropertyEditor"/> of each field with the keyboard and the mouse, the
    /// text still live (it counts for «Modificado», stops every write with the title of its field, and Escape, «Descartar» and the close deal
    /// with it as with the peralte), and «Actualizar todo» (map, D-15: its rig is in this class). The keyboard focus is real: the class is in
    /// <see cref="RealFocusWindowCollection"/>.
    /// </summary>
    [Collection(RealFocusWindowCollection.Name)]
    public sealed class SelectiveHolguraLinkWindowTests
    {
        private const string ConfirmValue = "Confirma el valor con Enter o cancélalo con Escape";
        private static readonly RackViewAddress Planta = RackViewAddress.Whole(DimensionViewKind.Planta);

        /// <summary>The committed text of each holgura of <see cref="Structure"/>: 4 in at the sides, 6 in above.</summary>
        private static string CommittedText(string key) => key == ToleranceKey ? "4" : "6";

        // ------------------------------------------------------------------ a door of the Selectivo and of «Actualizar todo»

        private sealed class Door : IRackCadSelectiveDoorPort, IRackCadUpdateAllDoorPort
        {
            public List<RackDoorRequest> SelectiveReads { get; } = new();

            public List<SelectiveDoorWrite> SelectiveWrites { get; } = new();

            public List<UpdateAllWrite> UpdateAll { get; } = new();

            public event Action<RackDesignRead>? DesignRead { add { } remove { } }

            public event Action<RackDesignWritten>? DesignWritten { add { } remove { } }

            public event Action<long>? RequestStarted { add { } remove { } }

            public event Action<SelectiveDesignRead>? SelectiveRead;

            public event Action<UpdateAllWritten>? UpdateAllWritten { add { } remove { } }

            public RackCadClassicResult RequestDesign(RackDoorRequest request) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestSelectiveDesign(RackDoorRequest request)
            {
                SelectiveReads.Add(request);
                return RackCadClassicResult.Started();
            }

            public RackCadClassicResult RequestSelectiveUpdate(SelectiveDoorWrite write)
            {
                SelectiveWrites.Add(write);
                return RackCadClassicResult.Started();
            }

            public RackCadClassicResult RequestUpdateAll(UpdateAllWrite write)
            {
                UpdateAll.Add(write);
                return RackCadClassicResult.Started();
            }

            public void Abandon(long requestId)
            {
            }

            // What RACKSELECTIVOABRIR answers to the last read: linkable = the read carries the options of the register of the holguras.
            public void AnswerLastSelectiveRead(bool linkable)
            {
                var request = SelectiveReads.Last();
                SelectiveRead?.Invoke(Read(request.RequestId, request.RackId, register: linkable ? Holguras() : null, linkable: linkable));
            }
        }

        private sealed class Rig
        {
            public Rig()
            {
                var host = new WorkspacePortDouble { Snapshot = WorkspacePanelFixtures.Ready(session: 7) };
                var summary = new WorkspaceBrowserSummaryPortDouble
                {
                    ListResponder = (_, _) => BrowserRackList.Ready(new[]
                    {
                        new BrowserRackListEntry("SEL-1", "Selectivo A", "selective", new[] { "frontal" }),
                        new BrowserRackListEntry("SEL-2", "Selectivo B", "selective", new[] { "frontal" }),
                    }),
                };
                var panel = new WorkspacePanelViewModel(host, _ => { }, new WorkspaceNavigationPortDouble(), summary, new WorkspacePilotEditPortDouble());
                Window = new RackCadWindowViewModel(panel, null, null, Door, UiSupport.LoadCatalogSafe);
                Window.Refresh();
            }

            public Door Door { get; } = new();

            public RackCadWindowViewModel Window { get; }

            // «Editar aquí» on that rack and the answer of AutoCAD with the rack of the drawing.
            public SelectiveEditorViewModel OpenSelective(string rackId, bool linkable)
            {
                Window.OpenRack(rackId);
                Window.EditSelectiveHere();
                Door.AnswerLastSelectiveRead(linkable);
                Assert.True(Window.ActiveSelectiveEditor != null, Window.ActionMessage);
                return Window.ActiveSelectiveEditor!;
            }
        }

        // ------------------------------------------------------------------ the window (as SelectivePostPeralteLinkWindowTests)

        // What is waiting in the dispatcher runs, as between two actions of the user.
        internal static void Pump()
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
        }

        internal static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
        {
            for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
                if (child is T match) yield return match;
                foreach (var nested in Descendants<T>(child)) yield return nested;
            }
        }

        // A key of the user on the box of the field: the control reads it in PreviewKeyDown.
        internal static void Press(TextBox box, Key key)
        {
            box.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(box)!, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
            Pump();
        }

        // The user types in the box (the text replaced at once, as a paste or a selection typed over).
        internal static void Type(TextBox box, string text)
        {
            box.Focus();
            box.Text = text;
            Pump();
        }

        // A click on the option of that variable in the list of the field: the mouse selects it and its button goes up on it.
        internal static void Click(LinkedPropertyEditor editor, string variableId)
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

        // The editor in a window shown, on the tab «Rack», with the field of that holgura: the editor whose session is the one of its item.
        private static void InTheWindow(SelectiveEditorViewModel vm, string key, Action<SelectiveEditorView, LinkedPropertyEditor, SelectiveLinkedFieldItem> body)
        {
            StaTestRunner.Run(() =>
            {
                var item = HolguraItem(vm, key); // before any window: where the field is not linkable, the row falls here (R-1)
                var view = new SelectiveEditorView(vm);
                var window = new Window { Content = view, Width = 1500, Height = 900, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
                window.Show();
                try
                {
                    Pump();
                    view.Tabs.SelectedItem = view.RackTab;
                    Pump();
                    var editor = Assert.Single(Descendants<LinkedPropertyEditor>(view), e => ReferenceEquals(e.Session, item.Session));
                    body(view, editor, item);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        // ------------------------------------------------------------------ P-L02-08: Enter and Tab

        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        public void EnterAndTabInTheFieldOfAHolguraCommitAsTheViewModelDoes(string key)
        {
            var vm = Linkable(register: Holguras());
            InTheWindow(vm, key, (view, editor, item) =>
            {
                var box = editor.Box;
                Type(box, "3.5");
                Assert.True(item.IsPending);
                Assert.True(vm.IsDirty);

                Press(box, Key.Enter);
                Assert.Equal(3.5, ValueOf(vm, key));
                Assert.Equal(LinkedPropertyEditState.Literal(3.5), LinkedState(vm, key));
                Assert.False(item.IsPending);
                Assert.Equal("3.5", box.Text);

                // Tab: the focus leaves the field, and a literal over a literal is committed.
                Type(box, "3.25");
                Assert.True(box.IsKeyboardFocused);
                box.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                Pump();
                Assert.False(box.IsKeyboardFocused);
                Assert.Equal(3.25, ValueOf(vm, key));
                Assert.False(item.IsPending);
                Assert.Equal("3.25", box.Text);
                Assert.Same(editor, Assert.Single(Descendants<LinkedPropertyEditor>(view), e => ReferenceEquals(e.Session, item.Session)));
            });
        }

        // ------------------------------------------------------------------ P-L02-09: the text still live

        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        public void LiveTextInAHolguraIsModifiedAndBlocksUpdateInsertViewAndTheHeaderChangeWithItsTitle(string key)
        {
            var rig = new Rig();
            var vm = rig.OpenSelective("SEL-1", linkable: true);
            var item = HolguraItem(vm, key);
            var before = Json(vm.Draft.Design);
            var blocked = TitleOf(key) + ": " + ConfirmValue;

            item.Type("3.5"); // valid, and not confirmed

            Assert.Equal("3.5", item.Text);
            Assert.True(item.IsPending);
            Assert.Equal(blocked, item.PendingText);
            Assert.Equal(before, Json(vm.Draft.Design));
            Assert.True(vm.IsDirty);
            Assert.Equal("Modificado", vm.StatusText);
            Assert.False(vm.CanUpdate);
            Assert.Equal(blocked, vm.UpdateBlockedText);
            Assert.False(vm.CanInsertView);
            Assert.Equal(blocked, vm.InsertViewBlockedText);
            vm.RequestWrite();
            vm.InsertWith(Planta);
            Assert.Empty(rig.Door.SelectiveWrites);

            var header = Choice(vm.Essentials, "headerConstruction");
            header.SelectedValue = nameof(FrameConstruction.StructuralBolted);
            Assert.Equal(FrameConstruction.Formed, vm.Draft.HeaderConstruction);
            Assert.Equal(blocked, header.Error);
            Assert.Same(item, HolguraItem(vm, key));
            Assert.Equal("3.5", item.Text);
        }

        /// <summary>The boundaries name the first field with a live text in the order of the window: holgura horizontal, holgura vertical, peralte.</summary>
        [Fact]
        public void WithBothHolgurasPendingTheTextNamesTheFirstInTheOrderOfTheWindow()
        {
            var rig = new Rig();
            var vm = rig.OpenSelective("SEL-1", linkable: true);

            PeralteItem(vm).Type("3.5");
            HolguraItem(vm, ClearanceKey).Type("2,5");
            Assert.Equal("Holgura vertical: '2,5' no es un numero valido.", vm.UpdateBlockedText);

            HolguraItem(vm, ToleranceKey).Type("=A");
            var blocked = "Holgura horizontal: " + ConfirmValue;
            Assert.False(vm.CanUpdate);
            Assert.Equal(blocked, vm.UpdateBlockedText);
            Assert.Equal(blocked, vm.InsertViewBlockedText);
            var header = Choice(vm.Essentials, "headerConstruction");
            header.SelectedValue = nameof(FrameConstruction.StructuralBolted);
            Assert.Equal(FrameConstruction.Formed, vm.Draft.HeaderConstruction);
            Assert.Equal(blocked, header.Error);
        }

        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        public void EscapeInTheFieldOfAHolguraRestoresTheCommittedText(string key)
        {
            var vm = Linkable(register: Holguras());
            var committed = ValueOf(vm, key);
            InTheWindow(vm, key, (view, editor, item) =>
            {
                Type(editor.Box, "3.5");
                Assert.True(vm.IsDirty);

                Press(editor.Box, Key.Escape);

                Assert.Equal(CommittedText(key), editor.Box.Text);
                Assert.False(item.IsPending);
                Assert.False(vm.IsDirty);
                Assert.Equal("Limpio", vm.StatusText);
                Assert.Equal(committed, ValueOf(vm, key));
            });
        }

        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        public void EscapeAfterRetypingTheCommittedTextOfAHolguraClearsThePendingAndModified(string key)
        {
            var vm = Linkable(register: Holguras());
            var committed = ValueOf(vm, key);
            InTheWindow(vm, key, (view, editor, item) =>
            {
                Type(editor.Box, "3.5");
                Type(editor.Box, CommittedText(key)); // the committed text again: the session is still live
                Assert.True(vm.IsDirty);

                Press(editor.Box, Key.Escape);

                Assert.Equal(CommittedText(key), editor.Box.Text);
                Assert.False(item.IsPending);
                Assert.False(vm.IsDirty);
                Assert.Equal("Limpio", vm.StatusText);
                Assert.Equal(committed, ValueOf(vm, key));
            });
        }

        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        public void DescartarWithLiveTextInAHolguraGoesBackToWhatWasCommitted(string key)
        {
            var vm = Linkable(register: Holguras());
            var item = HolguraItem(vm, key);
            var committed = ValueOf(vm, key);
            item.Type("3.5");
            Assert.True(vm.IsDirty);

            vm.Discard();

            Assert.Same(item, HolguraItem(vm, key));
            Assert.Equal(CommittedText(key), item.Text);
            Assert.False(item.IsPending);
            Assert.Equal(string.Empty, item.Error);
            Assert.Equal(committed, ValueOf(vm, key));
            Assert.Equal(LinkedPropertyEditState.Literal(committed), LinkedState(vm, key));
            Assert.False(vm.IsDirty);
            Assert.Equal("Limpio", vm.StatusText);
        }

        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        public void ClosingWithLiveTextInAHolguraAsks(string key)
        {
            var vm = Linkable(register: Holguras());
            var closed = 0;
            vm.CloseRequested += _ => closed++;
            var item = HolguraItem(vm, key);
            item.Type("3.5");

            vm.RequestClose();

            Assert.True(vm.IsConfirmingClose);
            Assert.Equal(0, closed);
            Assert.Equal("3.5", item.Text);

            // «Cancelar», Escape in the field, and then it closes at once.
            vm.CancelClose();
            item.Cancel();
            Assert.False(vm.IsDirty);
            vm.RequestClose();
            Assert.Equal(1, closed);
        }

        /// <summary>As <c>RackCadUpdateAllTests.UpdateAllNamesTheDraftWithLiveTextOfThePeralteAndSendsNothingForAnyDraft</c>, with a holgura.</summary>
        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        public void UpdateAllNamesTheDraftWithLiveTextOfAHolguraAndSendsNothingForAnyDraft(string key)
        {
            var rig = new Rig();
            var other = rig.OpenSelective("SEL-2", linkable: false);
            Write(Field(other.CellFields, "cHeight"), "72");
            var editor = rig.OpenSelective("SEL-1", linkable: true);
            var item = HolguraItem(editor, key);
            item.Type("3.5"); // valid, and not confirmed

            Assert.Equal("Modificado", editor.StatusText);
            Assert.False(rig.Window.CanUpdateAll);
            Assert.Contains("Selectivo A", rig.Window.UpdateAllBlockedText);
            Assert.Contains(TitleOf(key) + ": " + ConfirmValue, rig.Window.UpdateAllBlockedText);

            rig.Window.RequestUpdateAll();

            Assert.Empty(rig.Door.UpdateAll);
            Assert.Empty(rig.Door.SelectiveWrites);
            Assert.Equal("3.5", item.Text);
            Assert.True(item.IsPending);
            Assert.Equal("Modificado", other.StatusText);

            // Confirmed, both drafts go.
            Assert.True(item.CommitByEnter(), item.Error);
            Assert.True(rig.Window.CanUpdateAll, rig.Window.UpdateAllBlockedText);
            rig.Window.RequestUpdateAll();
            Assert.Equal(2, Assert.Single(rig.Door.UpdateAll).Items.Count);
        }

        // ------------------------------------------------------------------ P-L02-17: the list with the mouse (I-73)

        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        public void AClickOnAReferenceOfTheListOfAHolguraCommitsItWithoutException(string key)
        {
            var vm = Linkable(register: Holguras(a: 3.5));
            InTheWindow(vm, key, (view, editor, item) =>
            {
                Type(editor.Box, "=");
                Assert.True(editor.Candidates.Items.Count >= 2);

                Click(editor, VarA);

                Assert.Equal(VariableId.Parse(VarA), LinkedState(vm, key).Source.VariableId);
                Assert.Equal(3.5, ValueOf(vm, key));
                Assert.True(item.IsLinked);
                Assert.Equal("=A", editor.Box.Text);
                Assert.Equal("Variable de proyecto «A»", item.SourceText);
                Assert.Same(editor, Assert.Single(Descendants<LinkedPropertyEditor>(view), e => ReferenceEquals(e.Session, item.Session)));
            });
        }

        /// <summary>
        /// F2 split with 0.6 in of room left at 4 in of holgura horizontal; A = 3 in shortens the beam and that «medio frente» no longer fits:
        /// the guard of the draft refuses it, with no exception, and the control raises <see cref="LinkedPropertyEditor.Refused"/>.
        /// </summary>
        [Fact]
        public void AReferenceOfTheToleranceChosenWithTheMouseThatLeavesAMedioFrenteWithNoRoomIsRefusedWithoutException()
        {
            const string refused = "No se aplicó la holgura horizontal de 3 in: el medio frente de F2 dejaría de caber, porque el largo del larguero depende de "
                                   + "la holgura horizontal.";
            var vm = Linkable(SplitSecondFront(rest: 0.6), Holguras());
            InTheWindow(vm, ToleranceKey, (view, editor, item) =>
            {
                var refusals = new List<string>();
                editor.Refused += (_, reason) => refusals.Add(reason);

                Type(editor.Box, "=");
                Click(editor, VarA);

                Assert.StartsWith(refused, Assert.Single(refusals));
                Assert.Equal(LinkedPropertyEditState.Literal(4.0), LinkedState(vm, ToleranceKey));
                Assert.Equal(4.0, ValueOf(vm, ToleranceKey));
                Assert.StartsWith(refused, item.Error);
                Assert.Same(editor, Assert.Single(Descendants<LinkedPropertyEditor>(view), e => ReferenceEquals(e.Session, item.Session)));
            });
        }

        /// <summary>
        /// AR-L02-21: «Histórica» (−1 in the register) chosen with the mouse is refused by the session before the admission; the field says the
        /// reason of that choice, also right after an Enter refused that left a diagnostic in the session. Nothing changes.
        /// </summary>
        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        public void AVariableOutOfTheDomainOfAHolguraChosenWithTheMouseSaysTheReasonOfThatChoiceEvenAfterARefusedEnter(string key)
        {
            const string reason = "La variable «Histórica» vale -1: el valor de esta propiedad debe ser un número mayor o igual que cero.";
            var vm = Linkable(register: Holguras(historic: -1.0));
            var committed = ValueOf(vm, key);
            InTheWindow(vm, key, (view, editor, item) =>
            {
                // (control) The list, with nothing refused before.
                Type(editor.Box, "=");
                Click(editor, VarHistoric);
                Assert.Equal(reason, item.Error);

                // An Enter refused (a name that does not exist), and then the choice.
                Type(editor.Box, "=Hist");
                Press(editor.Box, Key.Enter);
                Assert.Equal("La fórmula nombra una variable que no existe: elige una de la lista.", item.Error);
                Click(editor, VarHistoric);

                Assert.Equal(reason, item.Error);
                Assert.Equal("=Hist", editor.Box.Text);
                Assert.True(item.IsPending);
                Assert.Equal(LinkedPropertyEditState.Literal(committed), LinkedState(vm, key));
                Assert.Equal(committed, ValueOf(vm, key));
            });
        }

        /// <summary>
        /// AR-L02-21: A = 3 in chosen with the mouse right after an Enter refused (a formula that does not parse) leaves the «medio frente» of F2
        /// with no room: the field says the reason of the guard, not the diagnostic of the Enter. Nothing changes.
        /// </summary>
        [Fact]
        public void AReferenceOfTheToleranceChosenWithTheMouseAfterARefusedEnterSaysTheReasonOfTheGuard()
        {
            const string refused = "No se aplicó la holgura horizontal de 3 in: el medio frente de F2 dejaría de caber, porque el largo del larguero depende de "
                                   + "la holgura horizontal.";
            var vm = Linkable(SplitSecondFront(rest: 0.6), Holguras());
            InTheWindow(vm, ToleranceKey, (view, editor, item) =>
            {
                Type(editor.Box, "=A +");
                Press(editor.Box, Key.Enter);
                Assert.Equal("La fórmula no es válida: revisa lo escrito.", item.Error);

                Click(editor, VarA);

                Assert.StartsWith(refused, item.Error);
                Assert.Equal("=A +", editor.Box.Text);
                Assert.Equal(LinkedPropertyEditState.Literal(4.0), LinkedState(vm, ToleranceKey));
                Assert.Equal(4.0, ValueOf(vm, ToleranceKey));
            });
        }

        // ------------------------------------------------------------------ L02-OVP-01: «Desvincular» names its property

        /// <summary>
        /// L02-OVP-01 (L-03, Proposal V3 §4.5): the template of the linkable item is shared by the peralte and the two holguras; the button
        /// «Desvincular» of a linked holgura, in a window shown, names in its name of automation and in its tooltip the holgura it unlinks, with
        /// the words of the one table of labels (the one of the peralte is pinned in SelectivePostPeralteLinkWindowTests).
        /// </summary>
        [Theory]
        [InlineData(ToleranceKey, "Desvincular la holgura horizontal", "La holgura horizontal queda como un número: el valor en vigor, completo.")]
        [InlineData(ClearanceKey, "Desvincular la holgura vertical", "La holgura vertical queda como un número: el valor en vigor, completo.")]
        public void TheButtonDesvincularOfALinkedHolguraNamesThatHolgura(string key, string name, string toolTip)
        {
            var vm = LinkableWith(key, LinkedTo(VarA));
            InTheWindow(vm, key, (view, editor, item) =>
            {
                Assert.True(item.CanUnlink);
                var unlink = Assert.Single(Descendants<Button>(view), button => ReferenceEquals(button.DataContext, item) && Equals(button.Content, "Desvincular"));
                Assert.Equal(Visibility.Visible, unlink.Visibility);

                Assert.Equal(name, AutomationProperties.GetName(unlink));
                Assert.Equal(toolTip, unlink.ToolTip as string);
            });
        }
    }
}
