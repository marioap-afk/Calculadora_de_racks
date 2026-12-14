#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-76: the cabecera templates of the drawing in the editor of a Selectivo of the window («Avanzado» › «Postes y cabeceras»): what each
    /// post uses, several posts at once, and a template made from the cabecera of a post. Generic sample racks, no data of a client.
    /// </summary>
    public sealed class SelectiveTemplatesEditorTests
    {
        internal const string ReinforcedId = "t-1";
        internal const string ReinforcedKey = "tpl:T-1";

        internal static DrawingCabeceraTemplate Reinforced(double height = 240.0, string name = "Cabecera reforzada", string id = ReinforcedId)
        {
            var cabecera = new RackFrameConfigurationFactory(UiSupport.LoadCatalogSafe()).Build(RackFrameTemplateCatalog.FindStandardOrDefault(), PostId, height, 42.0);
            cabecera.BracingPanels[0].Arrangement = BracingPattern.XBracing;
            return new DrawingCabeceraTemplate { Id = id, Name = name, Cabecera = cabecera };
        }

        private static SelectiveEditorViewModel Editor(SelectivePalletDesign? design = null, params DrawingCabeceraTemplate[] templates)
        {
            var vm = SelectiveEditor(design ?? Structure());
            vm.SetDrawingTemplates(templates.Length == 0 ? new[] { Reinforced() } : templates);
            return vm;
        }

        private static string?[] Uses(SelectiveEditorViewModel vm) => vm.PostRows.Select(r => r.Cabeceras[0].Use.SelectedValue).ToArray();

        private static string Shown(SelectiveChoiceItem use) => use.Options.Single(o => o.Value == use.SelectedValue).Label;

        // ------------------------------------------------------------------ one post

        [Fact]
        public void EachPostOffersTheCalculatedOneTheTemplatesOfTheDrawingAndOneOfItsOwn()
        {
            var vm = Editor(null, Reinforced(), Reinforced(200.0, "Cabecera alta", "t-2"));

            var use = vm.PostRows[0].Cabeceras[0].Use;
            Assert.Equal(new[] { "Calculada", "Cabecera alta", "Cabecera reforzada", "Propia, solo aquí" }, use.Options.Select(o => o.Label).ToArray());
            Assert.Equal("calc", use.SelectedValue);
            Assert.False(vm.IsDirty);

            use.SelectedValue = ReinforcedKey;

            Assert.Equal(string.Empty, use.Error);
            Assert.Equal(ReinforcedKey, use.SelectedValue);
            Assert.Equal(ReinforcedId, vm.Draft.CabeceraTemplateAt(0, 0).Id);
            Assert.True(vm.IsDirty);
            Assert.Equal("Cabecera reforzada", Shown(use));
            Assert.Contains("1 con plantilla", vm.PostsSummary);
            Assert.True(vm.PostRows[0].Cabeceras[0].UsesTemplate);
            Assert.Equal(240.0, vm.Draft.System!.PostCabeceras[0]!.Height);

            // Back to the calculated one: the rack is as it was read.
            use.SelectedValue = "calc";
            Assert.Null(vm.Draft.CabeceraTemplateAt(0, 0));
            Assert.False(vm.IsDirty);
        }

        [Fact]
        public void ACabeceraOfItsOwnStartsAsTheOneThePostHadAndLeavesTheTemplate()
        {
            var vm = Editor();
            var cell = vm.PostRows[1].Cabeceras[0];
            cell.Use.SelectedValue = ReinforcedKey;

            cell.Use.SelectedValue = "own";

            Assert.True(vm.Draft.HasCustomCabecera(0, 1));
            Assert.True(cell.IsCustom);
            Assert.True(cell.UsesNoTemplate);
            Assert.Equal(240.0, vm.Draft.System!.PostCabeceras[1]!.Height);
            Assert.Equal(BracingPattern.XBracing, vm.Draft.System.PostCabeceras[1]!.BracingPanels[0].Arrangement);
            Assert.Empty(vm.Draft.CabeceraTemplates);
        }

        [Fact]
        public void TryingATemplateOverAnOwnCabeceraSaysHowToTakeItBack()
        {
            var vm = Editor();
            var use = vm.PostRows[1].Cabeceras[0].Use;
            use.SelectedValue = "own";
            var own = vm.Draft.System!.PostCabeceras[1]!.Height;
            Assert.Empty(vm.Message); // a copy of the one it had: nothing to tell

            use.SelectedValue = ReinforcedKey;
            Assert.Contains("P2 tenía una cabecera propia", vm.Message);
            Assert.Contains("«Propia, solo aquí» la recupera", vm.Message);
            Assert.Equal(240.0, vm.Draft.System!.PostCabeceras[1]!.Height);

            use.SelectedValue = "own";
            Assert.Contains("P2 recupera la cabecera propia que tenía", vm.Message);
            Assert.Equal(own, vm.Draft.System!.PostCabeceras[1]!.Height);

            // «Aplicar a N» says it too, and how many.
            vm.MarkPosts(SelectivePostMarks.All);
            vm.BulkCabecera.SelectedValue = ReinforcedKey;
            vm.ApplyToMarked();
            Assert.Contains("3 postes usan ahora: Cabecera reforzada", vm.Message);
            Assert.Contains("P2 tenía una cabecera propia", vm.Message);
            vm.BulkCabecera.SelectedValue = "calc";
            vm.ApplyToMarked();
            Assert.DoesNotContain("propia", vm.Message); // none had one now
        }

        [Fact]
        public void ATemplateTooLowForAPostIsRefusedInItsListAndNothingChanges()
        {
            var vm = Editor(null, Reinforced(90.0));
            var use = vm.PostRows[0].Cabeceras[0].Use;

            use.SelectedValue = ReinforcedKey;

            Assert.Contains("por debajo del nivel de carga", use.Error);
            Assert.Null(vm.Draft.CabeceraTemplateAt(0, 0));
            Assert.False(vm.IsDirty);
        }

        [Fact]
        public void TheNameOfTheDrawingIsTheOneShownWhenTheRackStillHasTheOldOne()
        {
            var first = Editor();
            first.PostRows[0].Cabeceras[0].Use.SelectedValue = ReinforcedKey;

            var vm = Editor(first.Draft.Design, Reinforced(name: "Cabecera de pasillo"));

            Assert.Equal("Cabecera de pasillo", Shown(vm.PostRows[0].Cabeceras[0].Use));
            Assert.Equal(ReinforcedKey, vm.PostRows[0].Cabeceras[0].Use.SelectedValue);
            Assert.False(vm.IsDirty);
        }

        // ------------------------------------------------------------------ several posts

        [Fact]
        public void TheMarksChangeSeveralPostsAtOnce()
        {
            var vm = Editor();
            Assert.False(vm.CanApplyMarked);

            vm.MarkPosts(SelectivePostMarks.Ends);
            Assert.Equal(new[] { true, false, true }, vm.PostRows.Select(r => r.Cabeceras[0].IsMarked).ToArray());
            Assert.Equal("Aplicar a 2", vm.ApplyMarkedLabel);
            Assert.Equal(new[] { "Calculada", "Cabecera reforzada" }, vm.BulkCabecera.Options.Select(o => o.Label).ToArray());

            vm.BulkCabecera.SelectedValue = ReinforcedKey;
            Assert.False(vm.IsDirty); // the list only says what «Aplicar» will put
            vm.ApplyToMarked();

            Assert.Equal(new[] { ReinforcedKey, "calc", ReinforcedKey }, Uses(vm));
            Assert.Contains("2 postes usan ahora: Cabecera reforzada", vm.Message);

            vm.MarkPosts(SelectivePostMarks.Middle);
            Assert.Equal(new[] { false, true, false }, vm.PostRows.Select(r => r.Cabeceras[0].IsMarked).ToArray());
            vm.MarkPosts(SelectivePostMarks.All);
            vm.BulkCabecera.SelectedValue = "calc";
            vm.ApplyToMarked();
            Assert.Equal(new[] { "calc", "calc", "calc" }, Uses(vm));
            Assert.False(vm.IsDirty);

            vm.MarkPosts(SelectivePostMarks.None);
            vm.ApplyToMarked();
            Assert.True(vm.MessageIsError);
        }

        [Fact]
        public void TheEndsAreTheOnesOfEachFondo()
        {
            var vm = Editor(TwoFondos());

            vm.MarkPosts(SelectivePostMarks.Ends);

            // Fondo 1 has 3 posts and fondo 2 has 4: P3 is an end only in fondo 1.
            Assert.Equal(new[] { true, true }, vm.PostRows[0].Cabeceras.Select(c => c.IsMarked).ToArray());
            Assert.Equal(new[] { true, false }, vm.PostRows[2].Cabeceras.Select(c => c.IsMarked).ToArray());
            Assert.Equal(new[] { true }, vm.PostRows[3].Cabeceras.Select(c => c.IsMarked).ToArray());
        }

        // ------------------------------------------------------------------ «Hacer plantilla…» and «Ver plantilla»

        [Fact]
        public void ACabeceraBecomesATemplateWithANameThatNoOtherHas()
        {
            var vm = Editor();
            vm.PostRows[0].Cabeceras[0].Use.SelectedValue = "own";

            vm.AskMakeTemplate(0, 0);
            Assert.True(vm.IsMakingTemplate);
            Assert.Contains("P1", vm.MakeTemplateTitle);
            vm.ConfirmMakeTemplate();
            Assert.NotEqual(string.Empty, vm.NewTemplateError);
            vm.NewTemplateName = "cabecera REFORZADA";
            Assert.Equal(string.Empty, vm.NewTemplateError);
            vm.ConfirmMakeTemplate();
            Assert.Contains("Ya hay", vm.NewTemplateError);
            Assert.True(vm.IsMakingTemplate);

            vm.NewTemplateName = "Cabecera de la puerta";
            vm.ConfirmMakeTemplate();

            Assert.False(vm.IsMakingTemplate);
            Assert.Contains("con «Actualizar»", vm.Message);
            var made = Assert.Single(vm.Draft.CabeceraTemplates);
            Assert.Equal("Cabecera de la puerta", made.Name);
            Assert.True(vm.PostRows[0].Cabeceras[0].UsesTemplate);
            Assert.Contains(vm.PostRows[1].Cabeceras[0].Use.Options, o => o.Label == "Cabecera de la puerta"); // the other posts can take it now

            // It reaches «Plantillas» with «Actualizar» of this rack; until then there is nothing to show there.
            var asked = new List<string>();
            vm.TemplateRequested += asked.Add;
            vm.SeeTemplate(0, 0);
            Assert.Empty(asked);
            Assert.Contains("todavía no está en el dibujo", vm.Message);
        }

        [Fact]
        public void SeeingATemplateOfTheDrawingAsksTheWindowForIt()
        {
            var vm = Editor();
            var asked = new List<string>();
            vm.TemplateRequested += asked.Add;
            vm.SeeTemplate(0, 0);
            Assert.Empty(asked); // it uses none

            vm.PostRows[0].Cabeceras[0].Use.SelectedValue = ReinforcedKey;
            vm.SeeTemplate(0, 0);
            Assert.Equal(new[] { ReinforcedId }, asked);
        }

        // ------------------------------------------------------------------ the screen

        private static void Pump()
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

        private static ComboBox ListOf(DependencyObject view, string name) => Descendants<ComboBox>(view).Single(c => AutomationProperties.GetName(c) == name);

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

        // The choice recomposes the rack inside the mouse-up of the list: the same list has to survive it (the crash of I-73).
        [Fact]
        public void ChoosingWithTheMouseKeepsTheListAndTheButtonsFollow()
        {
            StaTestRunner.Run(() =>
            {
                var vm = Editor();
                var view = new SelectiveEditorView(vm);
                var window = new Window { Content = view, Width = 1500, Height = 900, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
                window.Show();
                try
                {
                    vm.SelectedTab = 3;
                    Pump();
                    const string Name = "Cabecera de P2";
                    var list = ListOf(view, Name);
                    foreach (var key in new[] { ReinforcedKey, "own", "calc", ReinforcedKey })
                    {
                        ChooseWithTheMouse(list, key);
                        Assert.Same(list, ListOf(view, Name));
                        Assert.Equal(key, list.SelectedValue);
                        Assert.Equal(key, vm.PostRows[1].Cabeceras[0].Use.SelectedValue);
                        Assert.Equal(key == ReinforcedKey, vm.Draft.CabeceraTemplateAt(0, 1) != null);
                        Assert.Equal(key == "own", vm.Draft.HasCustomCabecera(0, 1));
                    }

                    var shown = Descendants<Button>(view).Where(b => b.IsVisible && AutomationProperties.GetName(b).EndsWith("P2", StringComparison.Ordinal))
                        .Select(b => (string)b.Content).ToArray();
                    Assert.Equal(new[] { "Ver plantilla" }, shown);

                    // The row over the table.
                    view.MarkAllPostsButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                    ChooseWithTheMouse(ListOf(view, "Qué poner en los postes marcados"), ReinforcedKey);
                    Assert.Equal("Aplicar a 3", view.ApplyMarkedButton.Content);
                    view.ApplyMarkedButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                    Pump();
                    Assert.Equal(new[] { ReinforcedKey, ReinforcedKey, ReinforcedKey }, Uses(vm));
                }
                finally
                {
                    window.Close();
                }
            });
        }
    }
}
