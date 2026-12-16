#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-73, INV-16 (A-1), from the smoke of the Candidate <c>3098b580</c>: «Dónde va el tope» chosen in the real list of the window, with the
    /// mouse in the open list as in AutoCAD (the item gets the mouse-up) and with the keyboard. «Contra qué fondo» comes and goes with that
    /// choice. The inspector replaced its whole list of fields while WPF was still applying the choice, the window threw («Can only change
    /// SelectedItems collection in multiple selection modes») and AutoCAD aborted. Now the fields that stay are kept: the same list is still
    /// there and the draft has the choice. Generic sample racks of <see cref="SelectiveWindowFixtures"/>, no data of a client.
    /// In the collection of the real focus (<see cref="RealFocusWindowCollection"/>): its keyboard case asks where the focus is, and the CI of
    /// the Candidate <c>7b5aa55e</c> of I-74 Lote 12 failed there when a window of another class took it.
    /// </summary>
    [Collection(RealFocusWindowCollection.Name)]
    public sealed class SelectiveTopeWhereMouseTests
    {
        private static string Tope => SelectiveSafetyDefaults.TopeType;

        private static readonly string[] Face = { "saque", "donde", "frontal" };
        private static readonly string[] Gap = { "saque", "donde", "contra", "frontal" };

        // A rack of 1, 2 or 3 fondos with a tope as it was read: the default one, «Ninguno» or the combination of before («Fondo 2» +
        // «Ambos», one per fondo, read as «gR»).
        private static SelectivePalletDesign Rack(int fondos, string read)
        {
            var design = fondos == 1 ? Structure() : TwoFondos();
            if (fondos == 3)
            {
                design.DepthCount = 3;
                design.SeparatorLengths.Add(10.0);
                design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { Bay(3, floor: true, frente: 40.0), Bay(3, frente: 44.0, alto: 55.0), Bay(3) });
                design.ExtraFondoDepths.Add(40.0);
                design.CabeceraFondoOverrides.Add(0.0);
            }

            var tope = new SelectiveSafetySelection
            {
                ElementId = SelectiveSafetyFamilies.VariantsOfType(UiSupport.LoadCatalogSafe().SafetyElements, Tope).First().Id,
                Quantity = 1,
            };
            if (read == "N") tope.Side = SafetySide.None;
            if (read == "gR")
            {
                tope.TopeShared = false;
                tope.TopeFondo = 1;
                tope.Side = SafetySide.Both;
            }

            design.SafetySelections.Add(tope);
            return design;
        }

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

        private static ComboBox Where(SelectiveEditorView view)
            => Descendants<ComboBox>(view.SafetyInspector).Single(c => AutomationProperties.GetName(c) == "Dónde va el tope");

        private static string FieldKey(object field) => field switch
        {
            DynamicFieldItem number => number.Key,
            SelectiveChoiceItem list => list.Key,
            RackCadSafetyCheckField box => box.Key,
            _ => "?"
        };

        private static SelectiveTopeFace FaceOf(string value)
            => value == "L" ? SelectiveTopeFace.Left : value == "R" ? SelectiveTopeFace.Right : value == "LR" ? SelectiveTopeFace.Both : SelectiveTopeFace.None;

        // The list is opened and its item gets the mouse-up of the left button, as the click of the user: the path of the crash.
        private static void ChooseWithTheMouse(ComboBox list, string value)
        {
            list.Focus();
            list.IsDropDownOpen = true;
            Pump();
            var index = list.Items.Cast<SelectiveChoiceOption>().ToList().FindIndex(o => o.Value == value);
            Assert.True(index >= 0, value);
            var item = Assert.IsType<ComboBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(index));
            item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
            Pump();
        }

        private static void Press(ComboBox list, Key key)
        {
            list.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(list)!, 0, key) { RoutedEvent = Keyboard.KeyDownEvent });
            Pump();
        }

        // The editor in a window shown, on «Extremos y seguridad», family Topes.
        private static void InTheWindow(SelectivePalletDesign design, Action<SelectiveEditorViewModel, SelectiveEditorView> body)
        {
            StaTestRunner.Run(() =>
            {
                var vm = SelectiveEditor(design);
                var view = new SelectiveEditorView(vm);
                var window = new Window { Content = view, Width = 1500, Height = 900, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
                window.Show();
                try
                {
                    Pump();
                    view.Tabs.SelectedItem = view.SafetyTab;
                    Pump();
                    vm.SafetyPanel.Pick(Tope);
                    Pump();
                    body(vm, view);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        private static void Holds(SelectiveEditorViewModel vm, SelectiveEditorView view, ComboBox where, string value)
        {
            Assert.Same(where, Where(view)); // the same list: not one made again under the choice
            Assert.Equal(value, where.SelectedValue);
            Assert.False(where.IsDropDownOpen);
            Assert.Equal(FaceOf(value), SelectiveSafetyView.Selected(vm.Draft, Tope)!.Tope.Face);
            Assert.Equal(value.StartsWith("g", StringComparison.Ordinal) && value != "gR" ? Gap : Face, vm.SafetyPanel.Inspector.Fields.Select(FieldKey));
        }

        // From the gap by default to a face, to the other face and back to the gap (AR-34; the crash: 2 fondos, gap → «Cara izquierda»);
        // from «gR» and «Ninguno», which are only offered when read, to a gap (the path of OV-6 and OV-7 on a rack of before); and 1 fondo,
        // with no «Contra qué fondo», as the control.
        [Theory]
        [InlineData(2, "", "g1", "L,R,g1")]
        [InlineData(3, "", "g2", "L,R,g2")]
        [InlineData(2, "gR", "gR", "g1,L")]
        [InlineData(2, "N", "N", "g1,R")]
        [InlineData(1, "", "LR", "L,R,LR")]
        public void Choosing_where_the_tope_goes_with_the_mouse_keeps_the_list_and_the_draft_takes_it(int fondos, string read, string shown, string choices)
        {
            InTheWindow(Rack(fondos, read), (vm, view) =>
            {
                var where = Where(view);
                Assert.Equal(shown, where.SelectedValue);
                foreach (var value in choices.Split(','))
                {
                    ChooseWithTheMouse(where, value);
                    Holds(vm, view, where, value);
                }
            });
        }

        // The keyboard goes through the same selection of WPF: the arrows with the list closed, and Enter on the item marked in the open list.
        // The keyboard stays in the list after each key (AR-32, AR-36): the user goes on choosing with it.
        [Fact]
        public void Choosing_where_the_tope_goes_with_the_keyboard_keeps_the_list_and_the_draft_takes_it()
        {
            InTheWindow(Rack(2, ""), (vm, view) =>
            {
                var where = Where(view);
                where.Focus();
                Pump();
                Assert.True(where.IsKeyboardFocusWithin);
                Assert.Equal("g1", where.SelectedValue); // L, g1, R

                Press(where, Key.Up);
                Holds(vm, view, where, "L");
                Assert.True(where.IsKeyboardFocusWithin);
                Press(where, Key.Down);
                Holds(vm, view, where, "g1");
                Assert.True(where.IsKeyboardFocusWithin);
                Press(where, Key.Down);
                Holds(vm, view, where, "R");
                Assert.True(where.IsKeyboardFocusWithin);

                where.IsDropDownOpen = true;
                Pump();
                Press(where, Key.Up);
                Assert.True(where.IsKeyboardFocusWithin); // also between the keys, with the list open (AR-36)
                Press(where, Key.Enter);
                Holds(vm, view, where, "g1");
                Assert.True(where.IsKeyboardFocusWithin);
            });
        }

        // The number of fondos changes with the list of the topes shown (AR-33): with 1 fondo the gap of the center is read on the faces
        // («Las dos caras», V4 §3.6) and «Contra qué fondo» goes; with 2 again it is the gap of the center and it comes back. The list is
        // the same and its options follow the number of fondos.
        [Fact]
        public void Changing_the_fondos_with_the_topes_shown_keeps_the_list_and_its_options_follow()
        {
            // What is stored is not written again (V4 §3.6, «lo demás no se toca»): only what the list shows is checked here.
            void Shows(SelectiveEditorViewModel vm, SelectiveEditorView view, ComboBox where, string value, string[] keys)
            {
                Assert.Same(where, Where(view));
                Assert.Equal(value, where.SelectedValue);
                Assert.Equal(keys, vm.SafetyPanel.Inspector.Fields.Select(FieldKey));
            }

            InTheWindow(Rack(2, ""), (vm, view) =>
            {
                var where = Where(view);
                Shows(vm, view, where, "g1", Gap);

                Write(Field(vm.Essentials, "fondos"), "1");
                Pump();
                Assert.Equal(1, vm.Draft.FondoCount);
                Shows(vm, view, where, "LR", Face);
                Assert.DoesNotContain(where.Items.Cast<SelectiveChoiceOption>(), o => o.Value.StartsWith("g", StringComparison.Ordinal));

                Write(Field(vm.Essentials, "fondos"), "2");
                Pump();
                Assert.Equal(2, vm.Draft.FondoCount);
                Shows(vm, view, where, "g1", Gap);
                Assert.Contains(where.Items.Cast<SelectiveChoiceOption>(), o => o.Value == "g1");
            });
        }
    }
}
