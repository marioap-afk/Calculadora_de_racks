#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-92 (V06): the panel «Insertar vista…» says which lateral cuts draw the same, by a letter on each cut and a line under the group,
    /// and offers «Solo los distintos» next to «Todos los postes». The editors give each cut the fingerprint of the plan AutoCAD draws.
    /// </summary>
    public class I92InsertPanelTests
    {
        private static readonly RackViewAddress Planta = RackViewAddress.Whole(DimensionViewKind.Planta);
        private static RackViewAddress P(int number) => RackViewAddress.Post(number - 1);

        // Posts 1, 3 and 4 draw the same (A); post 2 is different.
        private static RackViewInsertOption[] Views(bool withSignatures) => new[]
        {
            new RackViewInsertOption("Frontal · fondo 1 · lado izquierdo", RackViewAddress.Fondo(0)),
            new RackViewInsertOption("Lateral · poste 1", P(1), withSignatures ? "a" : null),
            new RackViewInsertOption("Lateral · poste 2", P(2), withSignatures ? "b" : null),
            new RackViewInsertOption("Lateral · poste 3", P(3), withSignatures ? "a" : null),
            new RackViewInsertOption("Lateral · poste 4", P(4), withSignatures ? "a" : null),
            new RackViewInsertOption("Planta", Planta),
        };

        private static RackViewInsertPanelContext Context(IReadOnlyList<RackViewAddress>? existing = null) => new(
            "Selectivo A", false, "Selectivo", false, string.Empty, new[] { "frontal" },
            new RackViewInsertGroupTexts("Dos por fondo.", "Un corte por poste.", "Todo el rack."), existing);

        private static RackViewInsertPanelViewModel Panel(bool withSignatures = true, List<IReadOnlyList<RackViewAddress>>? inserted = null,
            IReadOnlyList<RackViewAddress>? existing = null)
            => new(RackSystemKind.SelectiveRack, Views(withSignatures), Context(existing), order => inserted?.Add(order), () => { });

        private static RackViewInsertGroupItem Lateral(RackViewInsertPanelViewModel panel) => panel.Groups.Single(g => g.Group == RackViewInsertGroup.Lateral);

        private static RackViewInsertOptionItem Cut(RackViewInsertPanelViewModel panel, int number) => Lateral(panel).Options.Single(o => o.Address.Equals(P(number)));

        [Fact]
        public void TheEqualCutsShowTheirLetterAndTheGroupSaysWhichOnesAndSoloLosDistintosIsOffered()
        {
            var panel = Panel();
            var lateral = Lateral(panel);
            Assert.True(lateral.HasCuts); // «Todos los postes» and «Ninguno» stay
            Assert.True(lateral.HasDistinctCuts);
            Assert.True(lateral.CanMarkDistinct);
            Assert.Equal("Se dibujan iguales: A, postes 1, 3 y 4. El otro corte es distinto.", lateral.EquivalenceText);

            Assert.Equal("A", Cut(panel, 1).EquivalenceTag);
            Assert.Equal("igual que los postes 3 y 4", Cut(panel, 1).SameAsText);
            Assert.Equal("corte A, igual que los postes 3 y 4", Cut(panel, 1).NumberText);
            Assert.False(Cut(panel, 2).HasEquivalence);
            Assert.Equal(string.Empty, Cut(panel, 2).NumberText);

            panel.Toggle(P(4));
            Assert.Equal("puesto 1 del orden; corte A, igual que los postes 1 y 3", Cut(panel, 4).NumberText);
        }

        [Fact]
        public void SoloLosDistintosLeavesOneCutOfEachGroupInTheOrderAndInsertsThoseViews()
        {
            var inserted = new List<IReadOnlyList<RackViewAddress>>();
            var panel = Panel(inserted: inserted);
            panel.Toggle(Planta);
            panel.Toggle(P(3));
            panel.Toggle(P(1));
            Assert.True(panel.MarkDistinctCuts());
            Assert.Equal(new[] { Planta, P(3), P(2) }, panel.Order.Select(o => o.Address));
            Assert.False(Lateral(panel).CanMarkDistinct);
            Assert.True(Cut(panel, 3).IsChecked);
            Assert.False(Cut(panel, 1).IsChecked);
            Assert.True(panel.Insert());
            Assert.Equal(new[] { Planta, P(3), P(2) }, Assert.Single(inserted));

            // «Todos los postes» still marks them all.
            Assert.True(panel.MarkAllCuts());
            Assert.Equal(5, panel.InsertCount);
        }

        [Fact]
        public void WithoutFingerprintsThePanelIsAsBefore()
        {
            var panel = Panel(withSignatures: false);
            var lateral = Lateral(panel);
            Assert.False(lateral.HasDistinctCuts);
            Assert.Equal("No se pudo comprobar si los cortes se dibujan iguales: elígelos uno a uno.", lateral.EquivalenceText);
            Assert.All(lateral.Options, o => Assert.False(o.HasEquivalence));
            panel.Toggle(P(1));
            Assert.Equal("puesto 1 del orden", Cut(panel, 1).NumberText);
            Assert.Equal(string.Empty, panel.Groups.Single(g => g.Group == RackViewInsertGroup.Frontal).EquivalenceText);
        }

        [Fact]
        public void TheDraftChangesAndTheLettersFollow()
        {
            var panel = Panel();
            panel.Follow(new[]
            {
                new RackViewInsertOption("Lateral · poste 1", P(1), "a"), new RackViewInsertOption("Lateral · poste 2", P(2), "b"),
                new RackViewInsertOption("Lateral · poste 3", P(3), "b"),
            }, Context());
            Assert.False(Cut(panel, 1).HasEquivalence);
            Assert.Equal("A", Cut(panel, 2).EquivalenceTag);
            Assert.Equal("Se dibujan iguales: A, postes 2 y 3. El otro corte es distinto.", Lateral(panel).EquivalenceText);
        }

        // ------------------------------------------------------------------ the view, with real WPF, narrow

        [Fact]
        public void TheViewShowsTheButtonTheLineAndTheLettersAndTheButtonActs()
        {
            StaTestRunner.Run(() =>
            {
                var panel = Panel();
                var view = new RackViewInsertPanelView { DataContext = panel };
                Lay(view, 340);

                var distinct = Descendants<Button>(view).Single(b => Name(b) == "Marcar solo los cortes distintos");
                Assert.Equal(Visibility.Visible, distinct.Visibility);
                Assert.True(distinct.IsEnabled);
                Assert.Equal("Solo los distintos", distinct.Content);
                Assert.Contains(Descendants<TextBlock>(view), t => t.Text == "Se dibujan iguales: A, postes 1, 3 y 4. El otro corte es distinto." && t.Visibility == Visibility.Visible);
                Assert.Equal(3, Descendants<TextBlock>(view).Count(t => t.Text == "A" && t.Visibility == Visibility.Visible));
                var names = Descendants<Button>(view).Select(Name).ToList();
                Assert.Equal(names.Count, names.Distinct().Count());
                Assert.Equal("corte A, igual que los postes 3 y 4",
                    AutomationProperties.GetItemStatus(Descendants<CheckBox>(view).Single(b => Name(b) == "Lateral · poste 1")));

                Click(distinct);
                Lay(view, 340);
                Assert.Equal(new[] { P(1), P(2) }, panel.Order.Select(o => o.Address));
                Assert.False(distinct.IsEnabled);
            });
        }

        [Fact]
        public void WithoutEqualCutsTheButtonIsNotShown()
        {
            StaTestRunner.Run(() =>
            {
                var view = new RackViewInsertPanelView { DataContext = Panel(withSignatures: false) };
                Lay(view, 340);
                Assert.Equal(Visibility.Collapsed, Descendants<Button>(view).Single(b => Name(b) == "Marcar solo los cortes distintos").Visibility);
                Assert.DoesNotContain(Descendants<TextBlock>(view), t => t.Text == "A" && t.IsVisible);
            });
        }

        // ------------------------------------------------------------------ the editors give the fingerprints of what AutoCAD draws

        [Fact]
        public void TheSelectivoGivesEachCutTheFingerprintOfItsDrawnPlanAndNoneToTheOtherViews()
        {
            var catalog = UiSupport.LoadCatalogSafe();
            var design = SelectiveWindowFixtures.Structure();
            design.NumberFronts = false;
            design.Bays.Clear();
            for (var i = 0; i < 3; i++) design.Bays.Add(SelectiveWindowFixtures.Bay(3));
            var system = new RackCad.Application.Systems.Selective.SelectiveGeometryResolver().Resolve(design, catalog);
            var options = SelectiveViewChoice.Options(system, catalog);
            Assert.All(options.Where(o => !RackViewInsertChoice.IsIndexedCut(o.Address)), o => Assert.Null(o.DrawnSignature));
            var cuts = new RackCad.Application.Systems.Selective.SelectiveLateralBuilder().Cortes(system, catalog);
            foreach (var cut in cuts)
                Assert.Equal(RackCutSignature.Of(RackCad.Application.Systems.Selective.SelectiveLateralBuilder.CortePlan(cut, catalog, null)),
                    options.Single(o => o.Address.Equals(RackViewAddress.Post(cut.PostIndex))).DrawnSignature);
            Assert.True(new RackViewInsertChoice(RackSystemKind.SelectiveRack, options).HasEquivalentCuts);

            // I-92 D-1: each corte draws its own number, and that number does not tell the cortes apart: the same groups as without.
            var plainGroups = new RackViewInsertChoice(RackSystemKind.SelectiveRack, options).CutGroups.Select(g => g.Members).ToList();
            design.NumberFronts = true;
            var numbered = new RackCad.Application.Systems.Selective.SelectiveGeometryResolver().Resolve(design, catalog);
            var numberedChoice = new RackViewInsertChoice(RackSystemKind.SelectiveRack, SelectiveViewChoice.Options(numbered, catalog));
            Assert.True(numberedChoice.HasEquivalentCuts);
            Assert.Equal(plainGroups, numberedChoice.CutGroups.Select(g => g.Members).ToList());
            Assert.All(new RackCad.Application.Systems.Selective.SelectiveLateralBuilder().Cortes(numbered, catalog),
                cut => Assert.Equal((cut.PostIndex + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), cut.FrontNumber!.Text));
        }

        [Fact]
        public void TheDinamicoEditorOpensThePanelWithItsEqualCutsGrouped()
        {
            var design = new DynamicRackDesign
            {
                Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg"), PalletsDeep = 6, LoadLevels = 3, FirstLevelHeight = 6.0, BeamDepth = 4.0,
            };
            for (var i = 0; i < 4; i++) design.Fronts.Add(new DynamicRackFrontDesign { PalletCount = 1, LoadLevels = 3, PalletsDeep = 6, DepthStartPosition = 1 });
            var draft = new DynamicDraftEditor(UiSupport.LoadCatalogSafe());
            draft.LoadFrom(design, "DIN 1");
            Assert.True(draft.Recompose(), draft.LastError);
            var editor = new DynamicEditorViewModel(draft, "DIN-1", _ => { }) { InsertViewsAction = (_, _) => { } };

            var options = editor.InsertOptions();
            var cuts = new RackCad.Application.Systems.Dynamic.DynamicSystemLateralBuilder().Cortes(draft.System, draft.Catalog);
            foreach (var cut in cuts)
                Assert.Equal(RackCutSignature.Of(cut.Plan), options.Single(o => o.Address.Equals(RackViewAddress.Post(cut.PostIndex))).DrawnSignature);
            editor.InsertView();
            Assert.True(editor.InsertPanel!.Choice.HasEquivalentCuts);
        }

        private static void Lay(FrameworkElement view, double width)
        {
            view.Measure(new Size(width, 1400));
            view.Arrange(new Rect(0, 0, width, 1400));
            view.UpdateLayout();
        }

        private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

        private static string Name(UIElement element) => UIElementAutomationPeer.CreatePeerForElement(element).GetName();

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
