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
using RackCad.Application.Views.Placement;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-90 (V11 of the audit of parity A): «Colocación» of the panel «Insertar vista…», manual (the behaviour of before and the default) or
    /// automatic (the first point with the jig, the rest in a row to its right), chosen in the window before «Insertar N vistas», and the
    /// choice carried by the window, explicitly, in the request of the door of each system: Selectivo, Dinámico, Push Back, Cantilever and
    /// Cabecera. The rule of the row is tested in RackCad.Tests (I90PlacementTests).
    /// </summary>
    public class I90PlacementPanelTests
    {
        private static readonly RackViewAddress Planta = RackViewAddress.Whole(DimensionViewKind.Planta);

        private static RackViewInsertOption O(string label, RackViewAddress address) => new(label, address);

        private static readonly RackViewInsertOption[] SelectiveViews =
        {
            O("Frontal · fondo 1 · lado izquierdo", RackViewAddress.Fondo(0)),
            O("Lateral · poste 1", RackViewAddress.Post(0)),
            O("Planta", Planta),
        };

        private static RackViewInsertPanelContext Context(bool newRack = false) => new(
            "Selectivo A", newRack, "Selectivo", false, string.Empty, newRack ? null : new[] { "frontal" },
            new RackViewInsertGroupTexts("Dos por fondo.", "Un corte por poste.", "Todo el rack."));

        private static RackViewInsertPanelViewModel Panel(List<IReadOnlyList<RackViewAddress>> inserted, bool newRack = false)
            => new(RackSystemKind.SelectiveRack, SelectiveViews, Context(newRack), inserted.Add, () => { });

        // ------------------------------------------------------------------ the panel

        [Fact]
        public void ThePanelOpensManualAsBeforeAndHandsAManualOrder()
        {
            var inserted = new List<IReadOnlyList<RackViewAddress>>();
            var panel = Panel(inserted);
            Assert.True(panel.IsManualPlacement);
            Assert.False(panel.IsAutomaticPlacement);
            Assert.Equal(RackViewPlacementMode.Manual, panel.EffectivePlacement);

            panel.Mark(RackViewAddress.Fondo(0), Planta);
            Assert.True(panel.CanChoosePlacement);
            Assert.EndsWith(", una por punto, en el orden de colocación.", panel.Summary, StringComparison.Ordinal);
            Assert.Contains("AutoCAD pide el punto de cada una en ese orden.", panel.Lead, StringComparison.Ordinal);
            Assert.True(panel.Insert());

            var order = Assert.IsType<RackViewInsertOrder>(Assert.Single(inserted));
            Assert.Equal(new[] { RackViewAddress.Fondo(0), Planta }, order.ToArray());
            Assert.Equal(RackViewPlacementMode.Manual, order.Placement);
            Assert.Equal(RackViewPlacementMode.Manual, RackViewInsertOrder.PlacementOf(order));
        }

        [Fact]
        public void AutomaticIsChosenBeforeInsertingAndTheOrderCarriesItWithTheTextsThatSayWhatItDoes()
        {
            var inserted = new List<IReadOnlyList<RackViewAddress>>();
            var panel = Panel(inserted);
            panel.Mark(RackViewAddress.Fondo(0), RackViewAddress.Post(0), Planta);
            var changed = new List<string?>();
            panel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

            panel.IsAutomaticPlacement = true;
            Assert.False(panel.IsManualPlacement);
            Assert.Equal(RackViewPlacementMode.Automatic, panel.EffectivePlacement);
            foreach (var name in new[] { nameof(panel.CancelNote), nameof(panel.Summary), nameof(panel.Lead), nameof(panel.PlacementHelp), nameof(panel.IsManualPlacement) })
                Assert.Contains(name, changed);

            Assert.Equal("Se insertarán 3 vistas: 1 frontal, 1 lateral y 1 planta, la primera en el punto que indiques y las demás en fila a su derecha, "
                         + "en el orden de colocación.", panel.Summary);
            Assert.Contains("AutoCAD pide el punto de la primera y pone las demás a su derecha en ese orden.", panel.Lead, StringComparison.Ordinal);
            Assert.Contains("a 120 in (10 ft) del borde de la anterior", panel.PlacementHelp, StringComparison.Ordinal);
            Assert.Contains("si no puede medir una, te pide su punto", panel.PlacementHelp, StringComparison.Ordinal);
            Assert.Equal("Colocación automática: si cancelas el primer punto en AutoCAD, las vistas que ya existían quedan escritas y no se coloca ninguna nueva. "
                         + "Las demás vistas no piden punto; solo si AutoCAD no puede medir una te pide su punto, y si cancelas ahí las ya colocadas se quedan "
                         + "en el dibujo, enlazadas al rack.", panel.CancelNote);
            Assert.DoesNotContain("deshac", panel.CancelNote, StringComparison.OrdinalIgnoreCase); // no rollback promised

            Assert.True(panel.Insert());
            var order = Assert.IsType<RackViewInsertOrder>(Assert.Single(inserted));
            Assert.Equal(RackViewPlacementMode.Automatic, order.Placement);
            Assert.Equal(new[] { RackViewAddress.Fondo(0), RackViewAddress.Post(0), Planta }, order.ToArray()); // the order of placement

            // Back to manual: the texts of before.
            panel.IsManualPlacement = true;
            Assert.False(panel.IsAutomaticPlacement);
            Assert.StartsWith("Si cancelas la colocación en AutoCAD, las vistas que ya existían quedan escritas; las nuevas", panel.CancelNote, StringComparison.Ordinal);
        }

        [Fact]
        public void TheCancelNoteOfANewRackPlacedAutomaticallySaysOnlyTheFirstPointCanBeCancelled()
        {
            var panel = Panel(new List<IReadOnlyList<RackViewAddress>>(), newRack: true); // the seed: three views
            panel.IsAutomaticPlacement = true;
            Assert.Equal("Colocación automática: si cancelas el primer punto en AutoCAD, el rack nuevo no se inserta y sigue aquí. Las demás vistas no "
                         + "piden punto; solo si AutoCAD no puede medir una te pide su punto, y si cancelas ahí el rack nuevo queda en el dibujo con las "
                         + "vistas ya colocadas.", panel.CancelNote);
            Assert.StartsWith("Se insertará el rack nuevo con 3 vistas", panel.Summary, StringComparison.Ordinal);
        }

        [Fact]
        public void WithOneViewThereIsOnePointTheChoiceIsOffAndTheViewGoesByHand()
        {
            var inserted = new List<IReadOnlyList<RackViewAddress>>();
            var panel = Panel(inserted);
            Assert.False(panel.CanChoosePlacement); // nothing marked
            panel.Mark(RackViewAddress.Fondo(0), Planta);
            panel.IsAutomaticPlacement = true;

            panel.Toggle(Planta); // one view left
            Assert.False(panel.CanChoosePlacement);
            Assert.True(panel.IsAutomaticPlacement); // the choice is kept for when there are two again
            Assert.Equal(RackViewPlacementMode.Manual, panel.EffectivePlacement);
            Assert.Equal("Con una sola vista AutoCAD pide un solo punto: se coloca a mano.", panel.PlacementHelp);
            Assert.Equal("Si cancelas la colocación en AutoCAD, las vistas que ya existían quedan escritas y no se coloca ninguna nueva.", panel.CancelNote);
            Assert.True(panel.Insert());
            Assert.Equal(RackViewPlacementMode.Manual, RackViewInsertOrder.PlacementOf(Assert.Single(inserted)));

            panel.Toggle(Planta);
            Assert.Equal(RackViewPlacementMode.Automatic, panel.EffectivePlacement);
        }

        [Fact]
        public void ThePanelThatFollowsTheDraftKeepsTheChoice()
        {
            var panel = Panel(new List<IReadOnlyList<RackViewAddress>>());
            panel.Mark(RackViewAddress.Fondo(0), Planta);
            panel.IsAutomaticPlacement = true;
            panel.Follow(SelectiveViews, Context());
            panel.Update(Context() with { HasChanges = true });
            Assert.Equal(RackViewPlacementMode.Automatic, panel.EffectivePlacement);
        }

        // ------------------------------------------------------------------ the view, with real WPF

        [Fact]
        public void TheTwoRadioButtonsChooseThePlacementHaveTheirNamesAndAreOffWithOneView()
        {
            StaTestRunner.Run(() =>
            {
                var panel = Panel(new List<IReadOnlyList<RackViewAddress>>());
                var view = new RackViewInsertPanelView { DataContext = panel };
                Lay(view);
                Assert.True(view.InsertPanelManualPlacement.IsChecked);
                Assert.False(view.InsertPanelAutomaticPlacement.IsChecked);
                Assert.False(view.InsertPanelAutomaticPlacement.IsEnabled); // nothing marked
                Assert.Equal("Manual: AutoCAD pide el punto de cada vista", Name(view.InsertPanelManualPlacement));
                Assert.Equal("Automática: solo el primer punto; las demás en fila a su derecha", Name(view.InsertPanelAutomaticPlacement));
                Assert.Equal(string.Empty, AccessKeyOf(view.InsertPanelManualPlacement) + AccessKeyOf(view.InsertPanelAutomaticPlacement)); // the shortcuts do not change

                panel.Mark(RackViewAddress.Fondo(0), Planta);
                Lay(view);
                Assert.True(view.InsertPanelAutomaticPlacement.IsEnabled);
                view.InsertPanelAutomaticPlacement.IsChecked = true;
                Lay(view);
                Assert.True(panel.IsAutomaticPlacement);
                Assert.False(view.InsertPanelManualPlacement.IsChecked);
                Assert.Equal(panel.PlacementHelp, view.InsertPanelPlacementHelp.Text);

                view.InsertPanelManualPlacement.IsChecked = true;
                Lay(view);
                Assert.False(panel.IsAutomaticPlacement);
                Assert.False(view.InsertPanelAutomaticPlacement.IsChecked);
            });
        }

        // ------------------------------------------------------------------ the window: the choice in the request of each door

        public static IEnumerable<object[]> Systems() => new[]
        {
            new object[] { RackSystemKind.SelectiveRack },
            new object[] { RackSystemKind.PalletFlow },
            new object[] { RackSystemKind.PushBack },
            // Cantilever: RackCadCantileverWindowTests.I90.cs (a new line needs its essentials first, CT-05)
            new object[] { RackSystemKind.Selective }, // a cabecera of its own
        };

        [Theory]
        [MemberData(nameof(Systems))]
        public void TheWindowWritesThePlacementOfThePanelInTheRequestOfTheDoorOfEverySystem(RackSystemKind kind)
        {
            foreach (var automatic in new[] { false, true })
            {
                var rig = new DraftRig();
                var asked = rig.Window.OpenAsNewDraft(RackCadDraftSeed.Defaults(kind));
                Assert.True(asked.IsWaiting, asked.Reason);
                rig.Door.AnswerTheRead(SelectiveWindowFixtures.Holguras());

                var panel = OpenPanel(rig, kind);
                Assert.True(panel.MarkAllViews() || panel.InsertCount >= 2);
                Assert.True(panel.InsertCount >= 2, kind + ": el panel no ofrece dos vistas.");
                panel.IsAutomaticPlacement = automatic;
                Assert.True(panel.Insert(), kind + ": " + panel.Reason);

                var (placement, views) = LastWrite(rig.Door, kind);
                Assert.Equal(automatic ? RackViewPlacementMode.Automatic : RackViewPlacementMode.Manual, placement);
                Assert.Equal(panel.Choice.ToInsert, views); // the same views, in the same order
            }
        }

        private static RackViewInsertPanelViewModel OpenPanel(DraftRig rig, RackSystemKind kind)
        {
            var w = rig.Window;
            RackViewInsertPanelViewModel? panel;
            switch (kind)
            {
                case RackSystemKind.SelectiveRack: w.NewSelectiveEditor!.InsertView(); panel = w.NewSelectiveEditor.InsertPanel; break;
                case RackSystemKind.PalletFlow: w.NewDynamicEditor!.InsertView(); panel = w.NewDynamicEditor.InsertPanel; break;
                case RackSystemKind.PushBack: w.NewPushBackEditor!.InsertView(); panel = w.NewPushBackEditor.InsertPanel; break;
                case RackSystemKind.Cantilever: w.NewCantileverEditor!.InsertView(); panel = w.NewCantileverEditor.InsertPanel; break;
                default: w.NewCabeceraEditor!.InsertView(); panel = w.NewCabeceraEditor.InsertPanel; break;
            }

            Assert.True(panel != null, kind + ": «Insertar en el dibujo…» no abrió el panel. " + w.ActionMessage);
            return panel!;
        }

        private static (RackViewPlacementMode, IReadOnlyList<RackViewAddress>) LastWrite(DraftDoor door, RackSystemKind kind)
        {
            switch (kind)
            {
                case RackSystemKind.SelectiveRack: { var w = Assert.Single(door.Writes); Assert.True(w.NewRack); return (w.Placement, w.InsertViews); }
                case RackSystemKind.PalletFlow: { var w = Assert.Single(door.DynamicWrites); Assert.True(w.NewRack); return (w.Placement, w.InsertViews); }
                case RackSystemKind.PushBack: { var w = Assert.Single(door.PushBackWrites); Assert.True(w.NewRack); return (w.Placement, w.InsertViews); }
                case RackSystemKind.Cantilever: { var w = Assert.Single(door.CantileverWrites); Assert.True(w.NewRack); return (w.Placement, w.InsertViews); }
                default: { var w = Assert.Single(door.CabeceraWrites); Assert.True(w.NewRack); return (w.Placement, w.InsertViews); }
            }
        }

        private static void Lay(FrameworkElement view)
        {
            view.Measure(new Size(700, 1600));
            view.Arrange(new Rect(0, 0, 700, 1600));
            view.UpdateLayout();
        }

        private static string Name(UIElement element) => UIElementAutomationPeer.CreatePeerForElement(element).GetName();

        private static string AccessKeyOf(UIElement element) => UIElementAutomationPeer.CreatePeerForElement(element).GetAccessKey() ?? string.Empty;
    }
}
