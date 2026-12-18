#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.UI.Controls;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 06 (ADR-0058) in the window: beside «Dibujar placa base» the field of its variable Sí/No is drawn with the control of every
    /// linkable field; «=PLACA» and Enter link it, and the box shows what the variable says and turns grey. In the collection of the real
    /// focus, as every test that types in a shown window (<see cref="RealFocusWindowCollection"/>).
    /// </summary>
    [Collection(RealFocusWindowCollection.Name)]
    public sealed class SelectiveYesNoLinksWindowTests
    {
        private const string VarPlaca = "3f6c1a20-5b7e-4c1d-9a2e-0c4b8d7e1f0d";

        private static ProjectVariablesReadResult WithPlaca(bool placa) => Variables(Length(VarA, "A", 3.0), new ProjectVariableDocument
        {
            VariableId = VarPlaca,
            Name = "PLACA",
            Type = VariableType.Boolean.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = placa ? 1.0 : 0.0 },
        });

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

        [Fact]
        public void TheFieldBesideTheBoxLinksItAndTheBoxTurnsGrey()
        {
            var vm = Linkable(register: WithPlaca(false));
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
                    var expander = (Expander)view.FindName("PostExpander");
                    expander.IsExpanded = true;
                    Pump();

                    var check = (CheckBox)view.FindName("BasePlateCheck");
                    var host = (ContentControl)view.FindName("BasePlateLink");
                    Assert.Same(vm.DrawBasePlateLink, host.Content);
                    var editor = Assert.Single(Descendants<LinkedPropertyEditor>(host));
                    Assert.Same(vm.DrawBasePlateLink!.Session, editor.Session);
                    Assert.True(check.IsEnabled);
                    Assert.True(check.IsChecked);

                    // I-74 Lote 23: the box stays; its button «Variable…» opens the field, and the box has the focus to its box.
                    var open = Assert.Single(Descendants<Button>(host), button => button.Name == "OpenButton");
                    Assert.True(open.IsVisible);
                    open.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                    Pump();
                    Assert.True(vm.DrawBasePlateLink.IsOpen);
                    Assert.True(editor.Box.IsVisible);

                    editor.Box.Focus();
                    editor.Box.Text = "=PLACA";
                    Pump();
                    editor.Box.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(editor.Box)!, 0, Key.Enter)
                    {
                        RoutedEvent = Keyboard.PreviewKeyDownEvent,
                    });
                    Pump();

                    Assert.True(vm.DrawBasePlateLink.IsLinked);
                    Assert.False(check.IsChecked);
                    Assert.False(check.IsEnabled);
                    Assert.False(vm.Draft.Design!.DrawBasePlate);
                }
                finally
                {
                    window.Close();
                }
            });
        }
    }
}
