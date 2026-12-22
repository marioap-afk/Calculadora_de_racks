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
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-90: the panel «Insertar vista…» made the same for every system (audit of parity A): the cancellation that no longer promises what
    /// the batch does not do (A-1, V12), «Todas» and «Ninguna» of the panel and of a group (V03), «Solo las que faltan» only when the window
    /// knows the views of the drawing by address (V10), the summary before «Insertar» (V02), and the panel narrow (U10).
    /// </summary>
    public class I90InsertPanelTests
    {
        private static readonly RackViewAddress Planta = RackViewAddress.Whole(DimensionViewKind.Planta);

        private static RackViewInsertOption O(string label, RackViewAddress address) => new(label, address);

        private static readonly RackViewInsertOption[] SelectiveViews =
        {
            O("Frontal · fondo 1 · lado izquierdo", RackViewAddress.Fondo(0)),
            O("Frontal · fondo 1 · lado derecho", RackViewAddress.Fondo(0, RackFondoSide.Right)),
            O("Lateral · poste 1", RackViewAddress.Post(0)),
            O("Lateral · poste 2", RackViewAddress.Post(1)),
            O("Planta", Planta),
        };

        private static RackViewInsertPanelContext Context(bool newRack = false, IReadOnlyList<RackViewAddress>? existing = null) => new(
            "Selectivo A", newRack, "Selectivo", false, string.Empty, newRack ? null : new[] { "frontal", "planta" },
            new RackViewInsertGroupTexts("Dos por fondo.", "Un corte por poste.", "Todo el rack."), existing);

        private static RackViewInsertPanelViewModel Panel(bool newRack = false, IReadOnlyList<RackViewAddress>? existing = null,
            List<IReadOnlyList<RackViewAddress>>? inserted = null)
            => new(RackSystemKind.SelectiveRack, SelectiveViews, Context(newRack, existing), views => inserted?.Add(views), () => { });

        // ------------------------------------------------------------------ A-1 (V12)

        [Fact]
        public void TheCancelNoteOfARackOfTheDrawingSaysTheViewsAlreadyPlacedStayWhenTwoOrMoreAreInserted()
        {
            var panel = Panel();
            panel.Toggle(Planta);
            // One view: an Esc at its point places nothing new; the text of before is still true.
            Assert.Equal("Si cancelas la colocación en AutoCAD, las vistas que ya existían quedan escritas y no se coloca ninguna nueva.", panel.CancelNote);

            // A-1: with two views an Esc at the second point keeps the first (PLACEMENT_CANCELLED_PARTIAL_BATCH).
            panel.Toggle(RackViewAddress.Post(0));
            Assert.Equal("Si cancelas la colocación en AutoCAD, las vistas que ya existían quedan escritas; las nuevas que ya colocaste se quedan en el "
                         + "dibujo, enlazadas al rack, y las demás no se insertan.", panel.CancelNote);
            Assert.DoesNotContain("ninguna nueva", panel.CancelNote, StringComparison.Ordinal);
            Assert.DoesNotContain("deshac", panel.CancelNote, StringComparison.OrdinalIgnoreCase); // no rollback promised

            var changed = new List<string?>();
            panel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
            panel.Toggle(RackViewAddress.Post(0));
            Assert.Contains(nameof(RackViewInsertPanelViewModel.CancelNote), changed);
            Assert.EndsWith("no se coloca ninguna nueva.", panel.CancelNote, StringComparison.Ordinal);
        }

        [Fact]
        public void TheCancelNoteOfANewRackSaysTheRackStaysWithTheViewsPlacedWhenTheEscIsAfterTheFirstPoint()
        {
            var panel = Panel(newRack: true); // the seed: the first of each group, three views
            Assert.Equal(3, panel.InsertCount);
            Assert.Equal("Si cancelas la colocación en AutoCAD en la primera vista, el rack nuevo no se inserta y sigue aquí; si cancelas después, el rack "
                         + "nuevo queda en el dibujo con las vistas que ya colocaste y las demás no se insertan.", panel.CancelNote);
            panel.Mark(Planta);
            Assert.Equal("Si cancelas la colocación en AutoCAD, el rack nuevo no se inserta y sigue aquí.", panel.CancelNote);
        }

        // ------------------------------------------------------------------ V03 and V02

        [Fact]
        public void AllAndNoneOfThePanelAndOfAGroupAndTheSummaryBeforeInserting()
        {
            var inserted = new List<IReadOnlyList<RackViewAddress>>();
            var panel = Panel(inserted: inserted);
            Assert.Equal(string.Empty, panel.Summary);
            Assert.False(panel.HasSummary);
            Assert.True(panel.CanMarkAllViews);
            Assert.False(panel.CanUnmarkAllViews);

            // The frontal group has two views and no cuts: «Todas» / «Ninguna»; the laterals keep «Todos los postes»; the planta has one view.
            Assert.Equal(new[] { true, false, false }, panel.Groups.Select(g => g.HasGroupButtons).ToArray());
            Assert.Equal(new[] { false, true, false }, panel.Groups.Select(g => g.HasCuts).ToArray());
            Assert.Equal("Marcar todas las vistas frontales", panel.Groups[0].MarkGroupName);
            Assert.Equal("Quitar del orden las vistas frontales", panel.Groups[0].UnmarkGroupName);

            Assert.True(panel.MarkGroup(RackViewInsertGroup.Frontal));
            Assert.False(panel.Groups[0].CanMarkGroup);
            Assert.True(panel.Groups[0].CanUnmarkGroup);
            Assert.Equal("Se insertarán 2 vistas: 2 frontales, una por punto, en el orden de colocación.", panel.Summary);

            Assert.True(panel.MarkAllViews());
            Assert.Equal(5, panel.InsertCount);
            Assert.False(panel.CanMarkAllViews);
            Assert.Equal("Se insertarán 5 vistas: 2 frontales, 2 laterales y 1 planta, una por punto, en el orden de colocación.", panel.Summary);
            Assert.Equal("Insertar 5 vistas", panel.InsertLabel);

            Assert.True(panel.UnmarkGroup(RackViewInsertGroup.Lateral));
            Assert.Equal(new[] { "Frontal · fondo 1 · lado izquierdo", "Frontal · fondo 1 · lado derecho", "Planta" }, panel.Order.Select(o => o.Label).ToArray());
            Assert.True(panel.UnmarkAllViews());
            Assert.True(panel.IsOrderEmpty);
            Assert.False(panel.CanInsert); // V08: an empty insertion is not possible
            Assert.Equal("Elige al menos una vista", panel.InsertLabel);
            Assert.False(panel.Insert());
            Assert.Empty(inserted);

            var fresh = Panel(newRack: true);
            Assert.Equal("Se insertará el rack nuevo con 3 vistas: 1 frontal, 1 lateral y 1 planta, una por punto, en el orden de colocación.", fresh.Summary);
        }

        // ------------------------------------------------------------------ V10

        [Fact]
        public void OnlyTheMissingOnesIsOffWhileTheWindowDoesNotKnowWhichViewIsWhichAndTheBehaviourOfBeforeIsKept()
        {
            // Today the list gives kinds of view, not addresses: the panel says so and keeps the behaviour of before.
            var panel = Panel();
            Assert.False(panel.CanOnlyMissing);
            Assert.True(panel.ShowsOnlyMissing); // shown, off, with its reason
            Assert.False(panel.OnlyMissing);
            panel.OnlyMissing = true;
            Assert.False(panel.OnlyMissing);
            Assert.Equal("No disponible: la ventana no sabe con certeza qué vistas de este rack hay en el dibujo.", panel.OnlyMissingHelp);
            Assert.StartsWith("En el dibujo ya hay: frontal y planta", panel.ExistingText, StringComparison.Ordinal);
            Assert.All(panel.Groups.SelectMany(g => g.Options), o => Assert.False(o.IsInDrawing));

            // A new rack has nothing in the drawing.
            var fresh = Panel(newRack: true, existing: new[] { Planta });
            Assert.False(fresh.CanOnlyMissing);
            Assert.False(fresh.ShowsOnlyMissing); // review: not shown in a new rack
            Assert.Equal(string.Empty, fresh.OnlyMissingHelp);
            Assert.False(fresh.Choice.KnowsDrawing);
        }

        [Fact]
        public void WithTheViewsOfTheDrawingKnownByAddressTheyAreTaggedAndOnlyTheMissingOnesLeavesThemOut()
        {
            var inserted = new List<IReadOnlyList<RackViewAddress>>();
            var panel = Panel(existing: new[] { Planta, RackViewAddress.Fondo(0) }, inserted: inserted);
            Assert.True(panel.CanOnlyMissing);
            Assert.False(panel.OnlyMissing); // off by default: no decision of the Owner changes the behaviour of before
            Assert.Equal("En el dibujo ya hay 2 vistas de este rack: Frontal · fondo 1 · lado izquierdo y Planta. Llevan «ya en el dibujo»; si marcas "
                         + "una, se coloca otra vez, enlazada al mismo rack, salvo con «Solo las que faltan».", panel.ExistingText);
            var plantaBox = panel.Groups[2].Options[0];
            Assert.True(plantaBox.IsInDrawing);
            Assert.Equal("ya en el dibujo", plantaBox.NumberText);
            Assert.True(plantaBox.CanMark);

            // Marked anyway, the summary says it is placed again.
            panel.Toggle(Planta);
            panel.Toggle(RackViewAddress.Post(1));
            Assert.Equal("puesto 1 del orden; ya en el dibujo", plantaBox.NumberText);
            Assert.Equal("Se insertarán 2 vistas: 1 lateral y 1 planta, una por punto, en el orden de colocación. Ya está en el dibujo y se colocará "
                         + "otra vez: Planta.", panel.Summary);

            // «Solo las que faltan»: the planta leaves the order and cannot be marked; «Todas» marks only the missing ones.
            panel.OnlyMissing = true;
            Assert.True(panel.OnlyMissing);
            Assert.False(plantaBox.CanMark);
            Assert.False(plantaBox.IsChecked);
            Assert.Equal(new[] { "Lateral · poste 2" }, panel.Order.Select(o => o.Label).ToArray());
            panel.MarkAllViews();
            Assert.Equal(new[] { "Lateral · poste 2", "Frontal · fondo 1 · lado derecho", "Lateral · poste 1" }, panel.Order.Select(o => o.Label).ToArray());
            Assert.False(panel.CanMarkAllViews);
            plantaBox.IsChecked = true; // a click on a box that is off does nothing
            Assert.False(plantaBox.IsChecked);
            Assert.True(panel.Insert());
            Assert.DoesNotContain(Planta, Assert.Single(inserted));

            // Everything the draft can draw is in the drawing: nothing is missing, and it says so.
            var full = Panel(existing: SelectiveViews.Select(v => v.Address).ToList());
            full.OnlyMissing = true;
            Assert.False(full.MarkAllViews());
            Assert.Equal("Todas las vistas que puede dibujar el borrador ya están en el dibujo: no falta ninguna.", full.Summary);
            Assert.False(full.CanInsert);

            // The drawing stops being known (another read): «Solo las que faltan» turns off.
            panel.Update(Context(existing: null));
            Assert.False(panel.OnlyMissing);
            Assert.False(panel.CanOnlyMissing);
        }

        // ------------------------------------------------------------------ the view, with real WPF, narrow (U10)

        [Fact]
        public void ThePanelNarrowShowsTheNewControlsWithUniqueNamesAndTheirHelp()
        {
            StaTestRunner.Run(() =>
            {
                var panel = Panel(existing: new[] { Planta });
                var view = new RackViewInsertPanelView { DataContext = panel };
                Lay(view, 340);
                Assert.True(view.OrderBelow);

                Assert.False(view.InsertPanelOnlyMissingBox.IsChecked);
                Assert.True(view.InsertPanelOnlyMissingBox.IsEnabled);
                Assert.Equal("Solo las que faltan en el dibujo", Name(view.InsertPanelOnlyMissingBox));
                Assert.Equal("Las vistas que ya están en el dibujo salen del orden y no se pueden marcar.",
                    AutomationProperties.GetHelpText(view.InsertPanelOnlyMissingBox));
                Assert.Equal(Visibility.Collapsed, view.InsertPanelSummaryText.Visibility); // nothing marked yet

                Click(view.InsertPanelMarkAllButton);
                Lay(view, 340);
                Assert.Equal(5, panel.InsertCount);
                Assert.Equal(Visibility.Visible, view.InsertPanelSummaryText.Visibility);
                Assert.StartsWith("Se insertarán 5 vistas", view.InsertPanelSummaryText.Text, StringComparison.Ordinal);
                Assert.False(view.InsertPanelMarkAllButton.IsEnabled);

                // Every button keeps its own name; the group buttons exist only for the frontal group.
                var names = Descendants<Button>(view).Select(Name).ToList();
                Assert.Equal(names.Count, names.Distinct().Count());
                Assert.Single(names, n => n == "Marcar todas las vistas frontales");
                Assert.Single(names, n => n == "Marcar todos los postes");
                Assert.DoesNotContain(names, n => n.EndsWith("de planta", StringComparison.Ordinal));

                // The box of the planta says it is in the drawing; with «Solo las que faltan» it is off.
                var plantaBox = Descendants<CheckBox>(view).Single(b => Name(b) == "Planta");
                Assert.Equal("puesto 5 del orden; ya en el dibujo", AutomationProperties.GetItemStatus(plantaBox));
                view.InsertPanelOnlyMissingBox.IsChecked = true;
                Lay(view, 340);
                Assert.False(plantaBox.IsEnabled);
                Assert.Equal(4, panel.InsertCount);

                Click(view.InsertPanelUnmarkAllButton);
                Lay(view, 340);
                Assert.True(panel.IsOrderEmpty);
                Assert.False(view.InsertPanelGoButton.IsEnabled);
            });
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
