#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// T4 seg (I-64, cuarta tanda; the prototype «seguridad», SG-01 to SG-08, with the note of the Owner on SG-02): the safety of a Selectivo and
    /// of a Dinámico is edited in «Extremos y seguridad» of the RackCad window, without the classic dialog. «Seguridad por poste» is editable
    /// (the bota and the protector lateral of each post, the levels of the desviador, the defenses of a Dinámico), the inspector «Variante y
    /// medidas» carries the variant and the measures of the six grids of the classic dialog, and each system keeps its own words for the sides.
    /// Generic sample racks, no data of a client.
    /// </summary>
    public sealed class RackCadSafetyPanelTests
    {
        private static RackCatalog Catalog => UiSupport.LoadCatalogSafe();

        private static string Id(string type) => SelectiveSafetyFamilies.VariantsOfType(Catalog.SafetyElements, type).First().Id;

        private static string Bota => SelectiveSafetyDefaults.BotaType;
        private static string Lateral => SelectiveSafetyDefaults.LateralType;
        private static string Desviador => SelectiveSafetyDefaults.DesviadorType;
        private static string Tope => SelectiveSafetyDefaults.TopeType;
        private static string Parrilla => SelectiveSafetyDefaults.ParrillaType;
        private static string Defensa => SelectiveSafetyDefaults.DefensaType;
        private static string Guia => SelectiveSafetyDefaults.GuiaType;

        private static SelectiveSafetySelection Variant(string type) => new SelectiveSafetySelection { ElementId = Id(type), Quantity = 1 };

        private static SelectivePalletDesign With(SelectivePalletDesign design, params string[] types)
        {
            foreach (var type in types) design.SafetySelections.Add(Variant(type));
            return design;
        }

        // A protector lateral as the classic dialog writes it: no general side, the two posts of the ends (Side defaults to «Ambas»).
        private static SelectiveSafetySelection EndsLateral(int posts)
        {
            var lateral = Variant(Lateral);
            lateral.Side = SafetySide.None;
            lateral.PostSides.Add(new SafetyPostSide { PostIndex = 0, Side = SafetySide.Left });
            lateral.PostSides.Add(new SafetyPostSide { PostIndex = posts - 1, Side = SafetySide.Right });
            return lateral;
        }

        private static SelectivePalletDesign With(SelectivePalletDesign design, SelectiveSafetySelection selection)
        {
            design.SafetySelections.Add(selection);
            return design;
        }

        // The safety tab of a Selectivo is shown: what it reads from the BOM is counted (P1-04), and the panel follows the draft.
        private static RackCadSafetyPanelViewModel Shown(SelectiveEditorViewModel vm)
        {
            vm.SelectedTab = SelectiveEditorViewModel.SafetyTabIndex;
            return vm.SafetyPanel;
        }

        private static RackCadSafetyRowItem Row(RackCadSafetyPanelViewModel panel, string post) => panel.Table.Single(r => r.Post == post);

        private static RackCadSafetyInspector Inspect(RackCadSafetyPanelViewModel panel, string type)
        {
            panel.Pick(type);
            return panel.Inspector;
        }

        private static DynamicFieldItem Number(RackCadSafetyInspector inspector, string key) => inspector.Fields.OfType<DynamicFieldItem>().Single(f => f.Key == key);

        private static SelectiveChoiceItem List(RackCadSafetyInspector inspector, string key) => inspector.Fields.OfType<SelectiveChoiceItem>().Single(f => f.Key == key);

        private static RackCadSafetyCheckField Box(RackCadSafetyInspector inspector, string key) => inspector.Fields.OfType<RackCadSafetyCheckField>().Single(f => f.Key == key);

        private static RackCadSafetyAction Action(RackCadSafetyInspector inspector, string key) => inspector.Actions.Single(a => a.Key == key);

        private static SelectiveSafetySelection? Selected(SelectiveEditorViewModel vm, string type) => SelectiveSafetyView.Selected(vm.Draft, type);

        // What the BOM of the last valid design of a Selectivo counts of a family, on a system of its own.
        private static int Bom(SelectiveEditorViewModel vm, string type)
            => SelectiveBomBuilder.Build(vm.Draft.ResolveCopy()!, vm.Draft.Catalog).Components
                .Where(c => c.Category == SelectiveBomBuilder.Safety)
                .Where(c => vm.Draft.Catalog.SafetyElements.Any(e => string.Equals(e.Id, c.ProfileId, StringComparison.OrdinalIgnoreCase) && SelectiveSafetyDefaults.IsType(e.Type, type)))
                .Sum(c => c.Quantity);

        // ================================================================== Selectivo

        [Fact]
        public void Selectivo_choosing_a_variant_brings_the_defaults_of_the_classic_dialog_and_the_table_adds_up_to_the_BOM()
        {
            var vm = SelectiveEditor(Structure());
            var panel = Shown(vm);
            Assert.Equal(new[] { "P1", "P2", "P3", "Total" }, panel.Table.Select(r => r.Post));
            Assert.All(panel.Table, r => Assert.Equal("—", r.Boots.Text));
            Assert.False(Inspect(panel, Bota).HasVariant);
            Assert.Equal("Sin variante elegida: no se dibuja ni entra en el BOM. Elige una para ponerla con sus valores por defecto.", panel.Inspector.NoVariantText);

            // The bota: both sides of every post (in the classic it started in «Ninguno», and without changing it nothing was kept).
            Inspect(panel, Bota).Variant.SelectedValue = Id(Bota);
            Assert.True(vm.IsDirty);
            Assert.StartsWith("Botas: «", vm.Message);
            Assert.EndsWith("», con sus valores por defecto. Revísalos aquí y en la tabla.", vm.Message);
            var bota = Selected(vm, Bota)!;
            Assert.Equal(SafetySide.Both, bota.Side);
            Assert.Equal(BootPlacement.Both, bota.Bota.Placement);
            Assert.True(Bom(vm, Bota) > 0);
            Assert.Equal(Bom(vm, Bota).ToString(), panel.Table.Last().Boots.Text);
            Assert.All(panel.Table.Take(3), r => Assert.Equal("g", r.Boots.Choice!.SelectedValue));
            Assert.Equal("General (Izquierda y Derecha)", Row(panel, "P1").Boots.Choice!.Options[0].Label);

            // The protector lateral of a Selectivo: the two posts of the ends, P1 «Izquierda» and P3 «Derecha»; it replaces their botas.
            Inspect(panel, Lateral).Variant.SelectedValue = Id(Lateral);
            Assert.Equal(new[] { (0, SafetySide.Left), (2, SafetySide.Right) }, Selected(vm, Lateral)!.PostSides.Select(p => (p.PostIndex, p.Side)));
            Assert.Equal("La reemplaza el protector lateral", Row(panel, "P1").Boots.Text);
            Assert.True(Row(panel, "P2").Boots.HasChoice);
            Assert.Equal(new[] { "L", "N", "R" }, new[] { "P1", "P2", "P3" }.Select(p => Row(panel, p).SideGuard.Choice!.SelectedValue));
            Assert.Equal(Bom(vm, Lateral).ToString(), panel.Table.Last().SideGuard.Text);
            Assert.Equal(Bom(vm, Bota).ToString(), panel.Table.Last().Boots.Text);
            Assert.Equal("En el dibujo: 2 protectores, en P1, P3.", Inspect(panel, Lateral).Pieces);

            // The desviador: both faces, 18 in, the first level 18 in above the first troquel, in every level.
            Inspect(panel, Desviador).Variant.SelectedValue = Id(Desviador);
            var desviador = Selected(vm, Desviador)!;
            Assert.Equal((SafetySide.Both, 18.0, 18.0), (desviador.Side, desviador.DesviadorLongitud, desviador.DesviadorPrimerNivelAltura));
            Assert.Empty(desviador.DesviadorOffCells);
            Assert.All(panel.Table.Take(3), r => Assert.All(r.Deflectors.Levels, l => Assert.True(l.IsOn)));
            Assert.Equal(Bom(vm, Desviador).ToString(), panel.Table.Last().Deflectors.Text);
            Assert.Equal("18", Number(Inspect(panel, Desviador), "length").Text);

            // The tope and the parrilla, with the configuration of the classic grids accepted unchanged.
            Inspect(panel, Tope).Variant.SelectedValue = Id(Tope);
            var tope = Selected(vm, Tope)!;
            Assert.Equal((SafetySide.Both, true, 3.0, false, -1), (tope.Side, tope.TopeShared, tope.TopeSaque, tope.TopeFrontal, tope.TopeFondo));
            Inspect(panel, Parrilla).Variant.SelectedValue = Id(Parrilla);
            var parrilla = Selected(vm, Parrilla)!;
            Assert.Equal((SafetySide.Both, true, true, 0.0, 0), (parrilla.Side, parrilla.ParrillaFrontal, parrilla.ParrillaLateral, parrilla.ParrillaFrente, parrilla.ParrillaCantidad));
            var decks = SelectiveBomBuilder.Build(vm.Draft.ResolveCopy()!, vm.Draft.Catalog).Components.Where(c => c.Category == SelectiveBomBuilder.Parrilla).Sum(c => c.Quantity);
            Assert.True(decks > 0);
            Assert.Equal("En el dibujo: " + decks + " parrillas, en 4 de 4 celdas con larguero.", Inspect(panel, Parrilla).Pieces);

            // «Descartar» goes back to the drawing, which had no safety.
            vm.Discard();
            Assert.False(vm.IsDirty);
            Assert.All(panel.Table, r => Assert.Equal("—", r.Boots.Text));
            Assert.False(Inspect(panel, Bota).HasVariant);
        }

        [Fact]
        public void Selectivo_what_the_window_writes_is_what_the_classic_dialog_accepts_unchanged()
        {
            StaTestRunner.Run(() =>
            {
                var vm = SelectiveEditor(TwoFondos());
                var panel = Shown(vm);

                // Every family in the order of the catalog (the order the classic «Aceptar» writes them), then edits of each.
                var order = Catalog.SafetyElements.Select(e => e.Type).Distinct(StringComparer.OrdinalIgnoreCase)
                    .Where(t => new[] { Bota, Lateral, Tope, Parrilla, Desviador }.Contains(t, StringComparer.OrdinalIgnoreCase)).ToList();
                Assert.Equal(5, order.Count);
                foreach (var type in order) Inspect(panel, type).Variant.SelectedValue = Id(type);

                Row(panel, "P2").Boots.Choice!.SelectedValue = "L";
                List(Inspect(panel, Bota), "side").SelectedValue = "R";
                Row(panel, "P3").SideGuard.Choice!.SelectedValue = "B";
                Row(panel, "P1").Deflectors.Levels[1].Toggle();
                Write(Number(Inspect(panel, Desviador), "length"), "24");
                List(panel.Inspector, "side").SelectedValue = "L";
                Write(Number(Inspect(panel, Tope), "saque"), "4");
                // I-73: a gap with «Los dos», what «Uno por fondo» wrote before (a tope without a face, INV-11).
                Assert.Equal(SelectiveTopePosition.Gap(1), List(panel.Inspector, "donde").SelectedValue);
                List(panel.Inspector, "contra").SelectedValue = SelectiveTopePosition.AgainstBoth;
                Assert.Equal((SelectiveTopeFace.None, false, -1, SafetySide.Both),
                    (Selected(vm, Tope)!.Tope.Face, Selected(vm, Tope)!.TopeShared, Selected(vm, Tope)!.TopeFondo, Selected(vm, Tope)!.Side));
                Box(panel.Inspector, "frontal").IsChecked = true;
                Box(Inspect(panel, Parrilla), "lateral").IsChecked = false;
                Assert.False(vm.MessageIsError, vm.Message);

                var bota = Selected(vm, Bota)!;
                Assert.Equal((SafetySide.Right, BootPlacement.Rear), (bota.Side, bota.Bota.Placement!.Value));
                Assert.Equal(new[] { (1, SafetySide.Left) }, bota.PostSides.Select(p => (p.PostIndex, p.Side)));
                Assert.Equal(new[] { (1, BootPlacement.EntryExit) }, bota.Bota.Posts.Select(p => (p.PostIndex, p.Placement)));

                // The dialog of the classic editor over the safety of the draft, accepted unchanged, gives the same design.
                var dialog = RackCadSelectiveSafetyDialog.Build(vm.Draft);
                try
                {
                    dialog.BuildResultForTest();
                    var copy = Store.Deserialize(Json(vm.Draft.Design))!.ToDomain();
                    copy.SafetySelections.Clear();
                    foreach (var selection in dialog.Result) copy.SafetySelections.Add(selection.DeepCopy());
                    Assert.Equal(Json(copy), Json(vm.Draft.Design));
                }
                finally
                {
                    dialog.Close();
                }
            });
        }

        // P1-04: what reads the BOM is counted only while the tab is shown; a change made in another tab reaches the table when it is shown.
        [Fact]
        public void Selectivo_the_table_follows_a_change_made_in_another_tab_when_the_tab_is_shown()
        {
            var vm = SelectiveEditor(With(Structure(), Bota));
            var panel = vm.SafetyPanel; // built while «Matriz» is shown
            Assert.Equal(new[] { "P1", "P2", "P3", "Total" }, panel.Table.Select(r => r.Post));

            Write(Field(vm.Essentials, "fronts"), "3");
            Assert.Equal(new[] { "P1", "P2", "P3", "Total" }, panel.Table.Select(r => r.Post)); // not counted while hidden

            Shown(vm);
            Assert.Equal(new[] { "P1", "P2", "P3", "P4", "Total" }, panel.Table.Select(r => r.Post));
            Assert.Equal(Bom(vm, Bota).ToString(), panel.Table.Last().Boots.Text);
        }

        [Fact]
        public void Selectivo_a_post_takes_a_bota_of_its_own_and_the_general_one_again()
        {
            var vm = SelectiveEditor(With(Structure(), Bota));
            var panel = Shown(vm);
            var before = Bom(vm, Bota);
            Assert.Equal("2 piezas", Row(panel, "P2").Boots.Sub);

            Row(panel, "P2").Boots.Choice!.SelectedValue = "L";
            Assert.True(vm.IsDirty);
            Assert.Equal("Propia · 1 pieza", Row(panel, "P2").Boots.Sub);
            Assert.True(Row(panel, "P2").Boots.IsOwn);
            Assert.Equal(before - 1, Bom(vm, Bota));
            Assert.Equal((before - 1).ToString(), panel.Table.Last().Boots.Text);
            Assert.True(Action(Inspect(panel, Bota), "general").IsEnabled);
            Assert.Contains("1 poste con la suya", panel.Inspector.AskLoss);

            // The general side does not move a post with its own.
            List(panel.Inspector, "side").SelectedValue = "R";
            Assert.Equal("L", Row(panel, "P2").Boots.Choice!.SelectedValue);
            Assert.Equal("General (Derecha)", Row(panel, "P1").Boots.Choice!.Options[0].Label);

            // «General» again, and the general side back: the drawing again.
            Row(panel, "P2").Boots.Choice!.SelectedValue = "g";
            List(Inspect(panel, Bota), "side").SelectedValue = "B";
            Assert.False(vm.IsDirty);
            Assert.False(Action(panel.Inspector, "general").IsEnabled);
        }

        // I-72, decisions §35: the intermediate posts of one line (one per fondo) that do not hold the same decision are not shown as the
        // first of them. The row says that it varies, and a choice made there goes to every post of the line.
        [Fact]
        public void Selectivo_an_intermediate_line_whose_posts_do_not_hold_the_same_bota_says_that_it_varies()
        {
            var design = With(TwoFondos(), Bota);
            foreach (var bays in new IList<SelectiveBayDesign>[] { design.Bays, design.ExtraFondoBays[0] })
            {
                bays[0].Segments.Add(new SelectiveSegment { Length = 30.0, Loaded = true });
                bays[0].Segments.Add(new SelectiveSegment { Length = 0.0, Loaded = true });
            }

            // Only the post of fondo 1 has a decision of its own: without a bota. The one of fondo 2 takes the general rule.
            design.SafetySelections.Single().Bota.IntermediatePosts.Add(new BootIntermediatePlacement { Fondo = 0, Front = 0, Boundary = 1, Placement = BootPlacement.None });
            var vm = SelectiveEditor(design);
            var panel = Shown(vm);
            const string post = "F1 · intermedio 1";

            var inner = Row(panel, post);
            Assert.True(inner.Boots.HasChoice);
            Assert.Null(inner.Boots.Choice!.SelectedValue); // no option says what the two posts have
            Assert.Equal("Varía · 1 pieza", inner.Boots.Sub);
            Assert.True(inner.Boots.IsOwn);

            // A choice made there is of the line: the two posts take the general rule again.
            inner.Boots.Choice!.SelectedValue = "g";
            Assert.Empty(Selected(vm, Bota)!.Bota.IntermediatePosts);
            Assert.Equal("g", Row(panel, post).Boots.Choice!.SelectedValue);
            Assert.Equal("2 piezas", Row(panel, post).Boots.Sub);
            Assert.False(Row(panel, post).Boots.IsOwn);
        }

        // I-72 A-12 (the Owner, decisions §27: «no se le coloca bota a ese poste intermedio y no estoy seguro si hay forma de elegirlo»;
        // «Regla general y elegible»): the intermediate post of a medio frente carries the bota of the general rule, and its row of
        // the table changes it or takes it off, as the one of any other post.
        [Fact]
        public void Selectivo_the_intermediate_post_of_a_medio_frente_carries_its_bota_and_its_row_changes_it_or_takes_it_off()
        {
            var design = With(Structure(), Bota);
            design.Bays[0].Segments.Add(new SelectiveSegment { Length = 30.0, Loaded = true });
            design.Bays[0].Segments.Add(new SelectiveSegment { Length = 0.0, Loaded = true });
            var vm = SelectiveEditor(design);
            var panel = Shown(vm);
            const string post = "F1 · intermedio 1";

            // The general rule: its two faces give to an aisle (one fondo), so two botas, as a frame post.
            Assert.Equal(new[] { "P1", post, "P2", "P3", "Total" }, panel.Table.Select(r => r.Post));
            var inner = Row(panel, post);
            Assert.True(inner.Boots.HasChoice);
            Assert.Equal("Botas en " + post, inner.Boots.Choice!.Label);
            Assert.Equal("g", inner.Boots.Choice!.SelectedValue);
            Assert.Equal(Row(panel, "P2").Boots.Choice!.Options.Select(o => o.Label), inner.Boots.Choice!.Options.Select(o => o.Label));
            Assert.Equal("2 piezas", inner.Boots.Sub);
            Assert.False(inner.Boots.IsOwn);
            var before = Bom(vm, Bota);
            Assert.Equal(8, before);
            Assert.Equal("8", panel.Table.Last().Boots.Text);
            Assert.Equal("En el dibujo: 8 botas, en 4 de 4 postes.", Inspect(panel, Bota).Pieces);
            Assert.False(Action(panel.Inspector, "general").IsEnabled);
            Assert.False(vm.IsDirty);

            // Taken off: the decision is of that post, and the draft is no longer the drawing.
            Row(panel, post).Boots.Choice!.SelectedValue = "N";
            Assert.True(vm.IsDirty);
            Assert.Equal("Propia · 0 piezas", Row(panel, post).Boots.Sub);
            Assert.True(Row(panel, post).Boots.IsOwn);
            Assert.Equal("2 piezas", Row(panel, "P2").Boots.Sub);
            Assert.Equal(before - 2, Bom(vm, Bota));
            Assert.Equal("6", panel.Table.Last().Boots.Text);
            Assert.Equal(new[] { (0, 0, 1, BootPlacement.None) }, Selected(vm, Bota)!.Bota.IntermediatePosts.Select(p => (p.Fondo, p.Front, p.Boundary, p.Placement)));
            Assert.Equal("En el dibujo: 6 botas, en 3 de 4 postes.", Inspect(panel, Bota).Pieces);
            Assert.True(Action(panel.Inspector, "general").IsEnabled);
            Assert.Contains("1 poste con la suya", panel.Inspector.AskLoss);

            // One face only; the general side does not move a post with its own.
            Row(panel, post).Boots.Choice!.SelectedValue = "L";
            Assert.Equal("Propia · 1 pieza", Row(panel, post).Boots.Sub);
            Assert.Equal(before - 1, Bom(vm, Bota));
            List(Inspect(panel, Bota), "side").SelectedValue = "R";
            Assert.Equal("L", Row(panel, post).Boots.Choice!.SelectedValue);
            Assert.Equal("General (Derecha)", Row(panel, post).Boots.Choice!.Options[0].Label);
            List(Inspect(panel, Bota), "side").SelectedValue = "B";

            // «Todos los postes al general» takes it back too: the drawing again.
            Action(Inspect(panel, Bota), "general").Run();
            Assert.Empty(Selected(vm, Bota)!.Bota.IntermediatePosts);
            Assert.Equal("g", Row(panel, post).Boots.Choice!.SelectedValue);
            Assert.Equal("2 piezas", Row(panel, post).Boots.Sub);
            Assert.Equal(before, Bom(vm, Bota));
            Assert.False(vm.IsDirty);
        }

        [Fact]
        public void Selectivo_a_protector_lateral_in_no_post_keeps_its_variant_and_Solo_en_los_extremos_brings_the_ends_back()
        {
            var vm = SelectiveEditor(Structure());
            var panel = Shown(vm);
            Inspect(panel, Lateral).Variant.SelectedValue = Id(Lateral);
            Assert.False(Action(panel.Inspector, "ends").IsEnabled);

            foreach (var post in new[] { "P1", "P3" }) Row(panel, post).SideGuard.Choice!.SelectedValue = "N";
            Assert.NotNull(Selected(vm, Lateral));
            Assert.Equal(0, Bom(vm, Lateral));
            Assert.Equal("Elegido, en ningún poste: no se dibuja.", Inspect(panel, Lateral).Pieces);
            Assert.True(Action(panel.Inspector, "ends").IsEnabled);

            // «Ambos» on an inner post: a bridge, guide on both sides.
            Row(panel, "P2").SideGuard.Choice!.SelectedValue = "B";
            Assert.Equal("Ambos (frente-puente)", Row(panel, "P2").SideGuard.Choice!.Options.Single(o => o.Value == "B").Label);
            Assert.Equal(2, Bom(vm, Lateral)); // a bridge: the guide on both sides

            Action(Inspect(panel, Lateral), "ends").Run();
            Assert.Equal(new[] { (0, SafetySide.Left), (2, SafetySide.Right) }, Selected(vm, Lateral)!.PostSides.Select(p => (p.PostIndex, p.Side)));
            Assert.Equal(2, Bom(vm, Lateral));
        }

        [Fact]
        public void Selectivo_the_levels_of_the_desviador_are_buttons_and_an_intermediate_post_keeps_its_row_with_every_level_off()
        {
            var design = Structure();
            design.Bays[0].Segments.Add(new SelectiveSegment { Length = 30.0, Loaded = true });
            design.Bays[0].Segments.Add(new SelectiveSegment { Length = 0.0, Loaded = true });
            var desviador = Variant(Desviador);
            desviador.Side = SafetySide.Left;
            design.SafetySelections.Add(desviador);
            var vm = SelectiveEditor(design);
            var panel = Shown(vm);

            // SG-08: the intermediate post of the medio frente has its own row, with its levels and no bota nor protector.
            Assert.Equal(new[] { "P1", "F1 · intermedio 1", "P2", "P3", "Total" }, panel.Table.Select(r => r.Post));
            var inner = Row(panel, "F1 · intermedio 1");
            Assert.Equal("de medio frente", inner.Kind);
            Assert.Equal(new[] { "N1", "N2", "N3" }, inner.Deflectors.Levels.Select(l => l.Text));
            Assert.Equal("—", inner.Boots.Text);
            Assert.Equal("F1 · intermedio 1 · N2: con desviador. Pulsa para quitarlo.", inner.Deflectors.Levels[1].Name);

            var total = Bom(vm, Desviador);
            foreach (var level in inner.Deflectors.Levels.ToList()) level.Toggle();
            Assert.Equal(total - 3, Bom(vm, Desviador));
            inner = Row(panel, "F1 · intermedio 1"); // the summary of the BOM no longer lists it; the table does
            Assert.All(inner.Deflectors.Levels, l => Assert.False(l.IsOn));
            Assert.Equal("0 piezas", inner.Deflectors.Sub);
            Assert.Equal("En el dibujo: " + (total - 3) + " desviadores; 3 niveles apagados.", Inspect(panel, Desviador).Pieces);

            inner.Deflectors.Levels[0].Toggle();
            Assert.Equal(total - 2, Bom(vm, Desviador));
            Assert.Equal(panel.Table.Last().Deflectors.Text, (total - 2).ToString());

            // «En ninguno» keeps the variant (as C2-07), «En todos los niveles» brings every level back.
            Action(Inspect(panel, Desviador), "none").Run();
            Assert.Equal(0, Bom(vm, Desviador));
            Assert.NotNull(Selected(vm, Desviador));
            Action(panel.Inspector, "all").Run();
            Assert.Equal(total, Bom(vm, Desviador));
            Assert.False(vm.IsDirty);
        }

        [Fact]
        public void Selectivo_a_measure_that_is_not_valid_is_refused_in_its_field_and_writes_nothing()
        {
            var vm = SelectiveEditor(With(Structure(), Desviador, Tope, Parrilla));
            var panel = Shown(vm);
            var json = Json(vm.Draft.Design);

            var length = Number(Inspect(panel, Desviador), "length");
            Write(length, "17");
            Assert.Equal("La longitud debe ser un entero par mayor de 8.", length.Error);
            Assert.Equal("17", length.Text);
            var first = Number(panel.Inspector, "first");
            Write(first, "8");
            Assert.Equal("El primer nivel debe ser un entero par mayor de 8.", first.Error);

            var saque = Number(Inspect(panel, Tope), "saque");
            Write(saque, "0");
            Assert.Equal("El saque debe ser un número mayor que cero.", saque.Error);

            var count = Number(Inspect(panel, Parrilla), "count");
            Write(count, "9");
            Assert.StartsWith("No caben 9 por nivel en F1 · larguero 1 (caben ", count.Error);
            Assert.EndsWith(". Baja la cantidad o el ancho, o quita esas celdas.", count.Error);
            var width = Number(panel.Inspector, "width");
            Write(width, "500");
            Assert.Equal("No cabe ninguna parrilla de 500 in en las celdas con parrilla. Bájalo o déjalo vacío.", width.Error);
            Write(width, "abc");
            Assert.Equal("Vacío (el ancho de la tarima) o un número mayor que cero.", width.Error);

            Assert.Equal(json, Json(vm.Draft.Design));
            Assert.False(vm.IsDirty);

            // A valid one goes to the draft.
            Write(Number(Inspect(panel, Desviador), "length"), "24");
            Assert.Equal(24.0, Selected(vm, Desviador)!.DesviadorLongitud);
            Assert.Equal(string.Empty, Number(panel.Inspector, "length").Error);
            Assert.True(vm.IsDirty);
        }

        // I-74 Lote 03 (P-L03-15): the two notes of the inspector, whole, as they were before their words passed to the owner of each rule in
        // Application. Each row writes two measures, one after the other. The desviador: first an even length fits in what is left, then none
        // does; P1 is off, so the post is the intermediate one, with the name of its row. The parrilla: four cells at most, then the count.
        [Theory]
        [InlineData("DESVIADOR",
            "length", "60", "Nota: el claro mínimo entre niveles con desviador es de 50 in en F1 · intermedio 1, menor que la longitud de 60 in. Prueba 50 in o menos, o quita ese nivel en la tabla.",
            "first", "60", "Nota: el claro mínimo entre niveles con desviador es de 8 in en F1 · intermedio 1, menor que la longitud de 60 in. Quita ese nivel en la tabla.")]
        [InlineData("PARRILLA",
            "width", "94", "No cabe ninguna parrilla en F1 · larguero 1, F1 · larguero 2, F1 · larguero 3: ahí no se dibuja ninguna.",
            "width", "98", "No cabe ninguna parrilla en F1 · larguero 1, F1 · larguero 2, F1 · larguero 3, F2 · larguero 1 y 1 más: ahí no se dibuja ninguna.")]
        public void TheNotesOfTheClearanceAndOfTheEmptyParrillasKeepTheirText(string type, string field, string value, string text,
            string secondField, string secondValue, string secondText)
        {
            var design = Structure();
            design.Bays.Clear();
            design.Bays.Add(Bay(3, floor: true, frente: 40.0));
            design.Bays.Add(Bay(2, floor: true, frente: 42.0));
            design.Bays.Add(Bay(3, floor: true, frente: 48.0));
            design.Bays[0].Segments.Add(new SelectiveSegment { Length = 30.0, Loaded = true });
            design.Bays[0].Segments.Add(new SelectiveSegment { Length = 0.0, Loaded = true });
            With(design, type);
            for (var level = 0; level < 3; level++) design.SafetySelections[0].DesviadorOffCells.Add(new SelectiveGridCell { Frente = 0, Level = level });
            var vm = SelectiveEditor(design);
            var panel = Shown(vm);
            Assert.Equal(string.Empty, Inspect(panel, type).Warning);

            Write(Number(panel.Inspector, field), value);
            Assert.Equal(text, panel.Inspector.Warning);
            Write(Number(panel.Inspector, secondField), secondValue);
            Assert.Equal(secondText, panel.Inspector.Warning);
            Assert.False(vm.MessageIsError, vm.Message);
        }

        [Fact]
        public void Selectivo_without_a_variant_asks_first_what_is_lost_and_Descartar_brings_it_back()
        {
            var vm = SelectiveEditor(With(Structure(), Bota));
            var panel = Shown(vm);
            Row(panel, "P2").Boots.Choice!.SelectedValue = "L";
            var inspector = Inspect(panel, Bota);
            var id = Id(Bota);

            inspector.Variant.SelectedValue = RackCadSafetyPanelViewModel.NoVariant;
            Assert.True(inspector.IsAsking);
            Assert.Equal("¿Quitar botas?", inspector.AskTitle);
            Assert.Equal("Quitar botas", inspector.AskYesLabel);
            Assert.Equal("Variante «" + Catalog.SafetyElements.First(e => e.Id == id).Label + "»", inspector.AskLoss[0]);
            Assert.Contains("Lado general «Izquierda y Derecha»", inspector.AskLoss);
            Assert.Contains("1 poste con la suya", inspector.AskLoss);
            Assert.Equal(id, inspector.Variant.SelectedValue); // the list shows the variant while it asks
            Assert.NotNull(Selected(vm, Bota));

            inspector.CancelRemove();
            Assert.False(inspector.IsAsking);
            Assert.NotNull(Selected(vm, Bota));

            inspector.Variant.SelectedValue = RackCadSafetyPanelViewModel.NoVariant;
            inspector.ConfirmRemove();
            Assert.False(inspector.IsAsking);
            Assert.Null(Selected(vm, Bota));
            Assert.Equal("Se quitó «Botas» del borrador, con sus medidas. «Descartar» lo recupera.", vm.Message);
            Assert.All(panel.Table, r => Assert.Equal("—", r.Boots.Text));

            vm.Discard();
            Assert.NotNull(Selected(vm, Bota));
            Assert.False(vm.IsDirty);
        }

        // I-73 (INV-12): a rack of n fondos, each as fondo 1 of Structure (posts P1..P3).
        private static SelectivePalletDesign Fondos(int n)
        {
            var design = Structure();
            design.DepthCount = n;
            for (var fondo = 1; fondo < n; fondo++)
            {
                design.SeparatorLengths.Add(10.0);
                design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { Bay(3, floor: true, frente: 40.0), Bay(2, frente: 44.0, alto: 55.0) });
                design.ExtraFondoDepths.Add(48.0);
                design.CabeceraFondoOverrides.Add(0.0);
            }

            return design;
        }

        private static string Key(object field) => field switch
        {
            DynamicFieldItem number => number.Key,
            SelectiveChoiceItem list => list.Key,
            RackCadSafetyCheckField box => box.Key,
            _ => "?"
        };

        private static (string, string)[] Options(SelectiveChoiceItem list) => list.Options.Select(o => (o.Value, o.Label)).ToArray();

        private const string PerCellTail = " por celda con larguero; en un medio frente, por tramo cargado.";

        // I-73 (INV-12): «Dónde va el tope», left to right, with 1 to 4 fondos, the central gap by default; «Contra qué fondo» only between two
        // fondos; the note only on a face; the line per cell with its caveat; nothing editable while AutoCAD writes. «Cuántos», «Fondo» and
        // «Lado» are gone.
        [Theory]
        [InlineData(1, "LR")]
        [InlineData(2, "g1")]
        [InlineData(3, "g2")]
        [InlineData(4, "g2")]
        public void Selectivo_the_tope_says_where_it_goes_left_to_right_and_against_which_fondo_only_between_two(int n, string central)
        {
            var vm = SelectiveEditor(With(Fondos(n), Tope));
            var panel = Shown(vm);
            Assert.Equal(n, vm.Draft.FondoCount);
            var inspector = Inspect(panel, Tope);
            Assert.Equal(n == 1 ? new[] { "saque", "donde", "frontal" } : new[] { "saque", "donde", "contra", "frontal" }, inspector.Fields.Select(Key));

            var where = List(inspector, "donde");
            Assert.Equal("Dónde va el tope", where.Label);
            var expected = new List<(string, string)> { ("L", "Cara izquierda") };
            for (var k = 1; k < n; k++) expected.Add(("g" + k, "Entre fondo " + k + " y fondo " + (k + 1)));
            expected.Add(("R", "Cara derecha"));
            if (n == 1) expected.Add(("LR", "Las dos caras"));
            Assert.Equal(expected.ToArray(), Options(where));
            Assert.Equal(central, where.SelectedValue);
            var gap = n == 1 ? 0 : int.Parse(central.Substring(1));
            Assert.Equal("De izquierda a derecha, como en la lateral y la planta."
                         + (n == 1 ? " Con 1 fondo solo hay las dos caras." : " Por omisión, el hueco del centro: entre fondo " + gap + " y fondo " + (gap + 1) + "."), where.Hint);
            Assert.True(where.IsEnabled);

            if (n == 1)
            {
                // One fondo: the two faces by default — a face, so the note and two topes per cell.
                Assert.Contains(SelectiveTopePosition.FaceNote, inspector.Notes);
                Assert.EndsWith(". 2 topes" + PerCellTail, inspector.Pieces);
                where.SelectedValue = "L";
                Assert.Equal((SelectiveTopeFace.Left, SafetySide.Left, 0, false),
                    (Selected(vm, Tope)!.Tope.Face, Selected(vm, Tope)!.Side, Selected(vm, Tope)!.TopeFondo, Selected(vm, Tope)!.TopeShared));
                Assert.EndsWith(". 1 tope" + PerCellTail, panel.Inspector.Pieces);
                List(panel.Inspector, "donde").SelectedValue = "LR";
                Assert.Equal((SelectiveTopeFace.Both, SafetySide.Both, -1), (Selected(vm, Tope)!.Tope.Face, Selected(vm, Tope)!.Side, Selected(vm, Tope)!.TopeFondo));
            }
            else
            {
                // Between two fondos: «Contra qué fondo» with three options (A-2, INV-17: no «Uno compartido»); the default tope, stored
                // shared, reads «Fondo k (el de la izquierda)» (one tope per cell) and stays shared; no note.
                var against = List(inspector, "contra");
                Assert.Equal("Contra qué fondo", against.Label);
                Assert.Equal(new[] { ("left", "Fondo " + gap + " (el de la izquierda)"), ("right", "Fondo " + (gap + 1) + " (el de la derecha)"), ("both", "Los dos") },
                    Options(against));
                Assert.Equal("left", against.SelectedValue);
                Assert.True(Selected(vm, Tope)!.TopeShared);
                Assert.Equal("Entre dos fondos hay dos postes: elige a cuál se pega el tope.", against.Hint);
                Assert.DoesNotContain(SelectiveTopePosition.FaceNote, inspector.Notes);
                Assert.EndsWith(". 1 tope" + PerCellTail, inspector.Pieces);

                against.SelectedValue = "both";
                Assert.Equal("both", List(panel.Inspector, "contra").SelectedValue);
                Assert.Equal("Entre dos fondos hay dos postes: elige a cuál se pega el tope.", List(panel.Inspector, "contra").Hint);
                Assert.Equal((SelectiveTopeFace.None, false, SafetySide.Both), (Selected(vm, Tope)!.Tope.Face, Selected(vm, Tope)!.TopeShared, Selected(vm, Tope)!.Side));
                Assert.EndsWith(". 2 topes" + PerCellTail, panel.Inspector.Pieces);

                // A face: «Contra qué fondo» goes and the note says why; one tope per cell.
                List(panel.Inspector, "donde").SelectedValue = "R";
                Assert.Equal(new[] { "saque", "donde", "frontal" }, panel.Inspector.Fields.Select(Key));
                Assert.Contains(SelectiveTopePosition.FaceNote, panel.Inspector.Notes);
                Assert.Equal((SelectiveTopeFace.Right, SafetySide.Right, n - 1, false),
                    (Selected(vm, Tope)!.Tope.Face, Selected(vm, Tope)!.Side, Selected(vm, Tope)!.TopeFondo, Selected(vm, Tope)!.TopeShared));
                Assert.EndsWith(". 1 tope" + PerCellTail, panel.Inspector.Pieces);
                Assert.DoesNotContain(Options(List(panel.Inspector, "donde")), o => o.Item1 == "LR"); // «Las dos caras» only with one fondo

                // Back to a gap: «Contra qué fondo» comes back with what the face kept beside it (its side).
                List(panel.Inspector, "donde").SelectedValue = "g1";
                Assert.Equal(("g1", "right"), (List(panel.Inspector, "donde").SelectedValue, List(panel.Inspector, "contra").SelectedValue));
            }

            // While AutoCAD writes, nothing of it can be edited.
            vm.BeginWriting();
            Inspect(panel, Tope);
            Assert.All(panel.Inspector.Fields.OfType<SelectiveChoiceItem>(), f => Assert.False(f.IsEnabled));
        }

        // I-73 (INV-12, SG-07): «Ninguno (no se dibuja)» and the combination of before are offered only when the rack read has them, without
        // «Contra qué fondo» and without the note; choosing another option takes them out of the list.
        [Fact]
        public void Selectivo_Ninguno_and_the_combination_of_before_are_only_offered_when_read()
        {
            var none = Variant(Tope);
            none.Side = SafetySide.None;
            foreach (var design in new[] { With(Structure(), none), With(TwoFondos(), none.DeepCopy()) })
            {
                var inspector = Inspect(Shown(SelectiveEditor(design)), Tope);
                var where = List(inspector, "donde");
                Assert.Equal(("N", "Ninguno (no se dibuja)"), Options(where).Last());
                Assert.Equal("N", where.SelectedValue);
                Assert.Equal(new[] { "saque", "donde", "frontal" }, inspector.Fields.Select(Key));
                Assert.DoesNotContain(SelectiveTopePosition.FaceNote, inspector.Notes);
                Assert.DoesNotContain("por celda", inspector.Pieces);
            }

            Assert.DoesNotContain(Options(List(Inspect(Shown(SelectiveEditor(With(TwoFondos(), Tope))), Tope), "donde")), o => o.Item1 == "N" || o.Item1 == "gR");

            // «Fondo 2» + «Ambos», one per fondo, as it was stored before I-73.
            var legacy = Variant(Tope);
            legacy.TopeShared = false;
            legacy.TopeFondo = 1;
            legacy.Side = SafetySide.Both;
            var vm = SelectiveEditor(With(TwoFondos(), legacy));
            var panel = Shown(vm);
            var read = List(Inspect(panel, Tope), "donde");
            Assert.Equal("gR", read.SelectedValue);
            Assert.Equal(new[] { ("L", "Cara izquierda"), ("g1", "Entre fondo 1 y fondo 2"), ("R", "Cara derecha"), ("gR", "Entre fondo 1 y fondo 2 y cara derecha") }, Options(read));
            Assert.Equal(new[] { "saque", "donde", "frontal" }, panel.Inspector.Fields.Select(Key));
            Assert.DoesNotContain(SelectiveTopePosition.FaceNote, panel.Inspector.Notes);
            Assert.EndsWith(". 2 topes" + PerCellTail, panel.Inspector.Pieces);

            read.SelectedValue = "g1";
            Assert.DoesNotContain(Options(List(panel.Inspector, "donde")), o => o.Item1 == "gR");
            Assert.Equal((SelectiveTopeFace.None, -1), (Selected(vm, Tope)!.Tope.Face, Selected(vm, Tope)!.TopeFondo));
        }

        [Fact]
        public void Selectivo_while_AutoCAD_writes_nothing_of_the_safety_can_be_edited()
        {
            var vm = SelectiveEditor(With(Structure(), Bota, Desviador));
            var panel = Shown(vm);
            Inspect(panel, Desviador);
            vm.BeginWriting();
            Assert.False(Row(panel, "P1").Boots.Choice!.IsEnabled);
            Assert.All(Row(panel, "P1").Deflectors.Levels, l => Assert.False(l.IsEnabled));
            Assert.False(panel.Inspector.Variant.IsEnabled);
            Assert.True(Number(panel.Inspector, "length").IsReadOnly);
            Assert.All(panel.Inspector.Actions, a => Assert.False(a.IsEnabled));

            vm.EndWriting();
            Assert.True(Row(panel, "P1").Boots.Choice!.IsEnabled);
            Assert.All(Row(panel, "P1").Deflectors.Levels, l => Assert.True(l.IsEnabled));
            Assert.True(panel.Inspector.Variant.IsEnabled);
        }

        [Fact]
        public void Selectivo_keeps_its_words_for_the_sides()
        {
            // SG-02, the note of the Owner: «Izquierda / Derecha» in Selectivo.
            var vm = SelectiveEditor(With(With(TwoFondos(), Bota, Desviador), EndsLateral(4)));
            var panel = Shown(vm);
            Assert.Equal(new[] { "General (Izquierda y Derecha)", "Ninguna", "Izquierda", "Derecha", "Izquierda y Derecha" },
                Row(panel, "P2").Boots.Choice!.Options.Select(o => o.Label));
            Assert.Equal(new[] { "No lleva", "Izquierda", "Derecha", "Ambos (frente-puente)" }, Row(panel, "P2").SideGuard.Choice!.Options.Select(o => o.Label));
            Assert.Equal(new[] { "Izquierda y Derecha", "Izquierda (cara del fondo 1)", "Derecha (cara del fondo 2)" },
                List(Inspect(panel, Desviador), "side").Options.Select(o => o.Label));
            Assert.Contains("con «Izquierda y Derecha», un desviador cuenta dos piezas", panel.PostFoot);
            Assert.DoesNotContain(panel.Inspector.Notes, n => n.Contains("Salida"));
        }

        // ================================================================== Dinámico

        // Two fronts (3 and 2 levels) with the default safety of a new rack: botas, protector lateral by the rule of the ends, desviadores,
        // defenses and the guide (as DynamicSafetyTabTests).
        private static DynamicRackDesign DynamicStructure()
        {
            var design = new DynamicRackDesign
            {
                Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg"),
                PalletsDeep = 6,
                LoadLevels = 3,
                FirstLevelHeight = 6.0,
                BeamDepth = 4.0,
            };
            design.Fronts.Add(new DynamicRackFrontDesign { PalletCount = 2, LoadLevels = 3, PalletsDeep = 6, DepthStartPosition = 1 });
            design.Fronts.Add(new DynamicRackFrontDesign { PalletCount = 1, LoadLevels = 2, PalletsDeep = 4, DepthStartPosition = 3 });
            foreach (var selection in DynamicSafetyDefaults.Build(UiSupport.LoadCatalogSafe())) design.SafetySelections.Add(selection.DeepCopy());
            return design;
        }

        private static DynamicEditorViewModel DynamicEditor()
        {
            var store = new RackProjectStore();
            var draft = new DynamicDraftEditor(UiSupport.LoadCatalogSafe());
            draft.LoadFrom(DynamicStructure(), "DIN 1");
            Assert.True(draft.Recompose(), draft.LastError);
            var json = store.Serialize(RackProject.ForDynamic(draft.Design));
            var opened = new DynamicDraftEditor(UiSupport.LoadCatalogSafe());
            opened.LoadFrom(store.Deserialize(json)!.DynamicDesign, "DIN 1");
            return new DynamicEditorViewModel(opened, "DIN-1", _ => { });
        }

        private static SelectiveSafetySelection? Selected(DynamicEditorViewModel vm, string type)
            => SelectiveSafetyFamilies.SelectedOfType(vm.Draft.SafetySelections, vm.Draft.Catalog.SafetyElements, type);

        private static int Bom(DynamicEditorViewModel vm, string type)
            => SystemBomBuilder.Build(vm.Draft.System, vm.Draft.Catalog).Components
                .Where(c => c.Category == SelectiveBomBuilder.Safety)
                .Where(c => vm.Draft.Catalog.SafetyElements.Any(e => string.Equals(e.Id, c.ProfileId, StringComparison.OrdinalIgnoreCase) && SelectiveSafetyDefaults.IsType(e.Type, type)))
                .Sum(c => c.Quantity);

        [Fact]
        public void Dinamico_keeps_its_words_for_the_sides_and_the_table_adds_up_to_the_BOM()
        {
            // SG-02, the note of the Owner: «salida / entrada» in Dinámico (its classic: «Izquierda es la salida y derecha la entrada»).
            var vm = DynamicEditor();
            var panel = vm.SafetyPanel;
            Assert.True(panel.IsDynamic);
            Assert.Equal(new[] { "P1", "P2", "P3", "Total" }, panel.Table.Select(r => r.Post));
            Assert.Equal(new[] { "General (Salida y entrada)", "Ninguna", "Salida", "Entrada", "Salida y entrada" }, Row(panel, "P2").Boots.Choice!.Options.Select(o => o.Label));
            Assert.Equal(new[] { "No lleva", "Salida", "Entrada", "Salida y entrada" }, Row(panel, "P1").SideGuard.Choice!.Options.Select(o => o.Label));
            Assert.Equal(new[] { "Salida y entrada", "Salida", "Entrada" }, List(Inspect(panel, Desviador), "side").Options.Select(o => o.Label));
            Assert.Contains("Salida = extremo bajo; entrada = extremo alto.", Inspect(panel, Bota).Notes);
            Assert.DoesNotContain(panel.Table.SelectMany(r => r.Boots.Choice?.Options ?? Array.Empty<SelectiveChoiceOption>()), o => o.Label.Contains("Izquierda"));

            var total = panel.Table.Last();
            Assert.Equal(Bom(vm, Bota).ToString(), total.Boots.Text);
            Assert.Equal(Bom(vm, Lateral).ToString(), total.SideGuard.Text);
            Assert.Equal(Bom(vm, Desviador).ToString(), total.Deflectors.Text);
            Assert.Equal(Bom(vm, Defensa), int.Parse(total.DefenseExit.Text) + int.Parse(total.DefenseEntrance.Text));
            Assert.Equal(Bom(vm, Guia).ToString(), total.Guides);
        }

        [Fact]
        public void Dinamico_the_protector_lateral_leaves_the_rule_of_the_ends_with_the_ends_written_and_comes_back_to_it()
        {
            var vm = DynamicEditor();
            var panel = vm.SafetyPanel;
            Assert.Equal("Regla de los extremos", Row(panel, "P1").SideGuard.Sub);
            Assert.Equal(new[] { "L", "N", "R" }, new[] { "P1", "P2", "P3" }.Select(p => Row(panel, p).SideGuard.Choice!.SelectedValue));
            var how = Inspect(panel, Lateral).Fields.OfType<RackCadSafetyTextField>().Single();
            Assert.StartsWith("Regla de los extremos: en P1 (salida) y en P3 (entrada).", how.Text);
            Assert.False(Action(panel.Inspector, "rule").IsEnabled);

            // SG-04: a post changed → «Elegido por poste», with the two ends written, and it says so.
            Row(panel, "P2").SideGuard.Choice!.SelectedValue = "L";
            var lateral = Selected(vm, Lateral)!;
            Assert.Equal(new[] { (0, SafetySide.Left), (1, SafetySide.Left), (2, SafetySide.Right) }, lateral.PostSides.OrderBy(p => p.PostIndex).Select(p => (p.PostIndex, p.Side)));
            Assert.StartsWith("El protector lateral va ahora por poste: ya no se recalcula al añadir o quitar frentes.", vm.Message);
            Assert.Equal(3, Bom(vm, Lateral));
            Assert.Equal("Elegido por poste en la tabla. Ya no se recalcula al añadir o quitar frentes.", Inspect(panel, Lateral).Fields.OfType<RackCadSafetyTextField>().Single().Text);

            // Every post emptied stays «chosen by post» (the rule does not come back by itself).
            foreach (var post in new[] { "P1", "P2", "P3" }) Row(panel, post).SideGuard.Choice!.SelectedValue = "N";
            Assert.Equal(0, Bom(vm, Lateral));
            Assert.False(RackCadSafetyEdit.LateralFollowsRule(Selected(vm, Lateral), RackCadSafetySystem.Dynamic));

            Action(Inspect(panel, Lateral), "rule").Run();
            Assert.True(RackCadSafetyEdit.LateralFollowsRule(Selected(vm, Lateral), RackCadSafetySystem.Dynamic));
            Assert.False(vm.IsDirty);
        }

        [Fact]
        public void Dinamico_an_empty_defense_is_the_automatic_one_and_a_written_one_is_kept_even_when_it_equals_the_automatic()
        {
            var vm = DynamicEditor();
            var panel = vm.SafetyPanel;
            var exit = Row(panel, "P1").DefenseExit;
            Assert.True(exit.HasDefense && exit.IsOn);
            Assert.Equal(string.Empty, exit.Length.Text);
            Assert.Equal("Automática · 12 in", exit.Sub);
            Assert.Equal("Automática · 36 in", Row(panel, "P2").DefenseExit.Sub);
            Assert.Equal("Longitud de la defensa en salida en P1, en pulgadas; vacía = automática, 12 in", exit.Length.Label);

            // SG-03: 12 in written on the edge post P3 at the exit is its own, although it equals the automatic one.
            Write(Row(panel, "P3").DefenseExit.Length, "12");
            var record = Selected(vm, Defensa)!.DefensaPosts.Single(p => p.PostIndex == 2);
            Assert.Equal((false, 12.0, true), (record.ExitAuto, record.ExitLength, record.EntranceAuto));
            Assert.Equal("Propia", Row(panel, "P3").DefenseExit.Sub);
            Assert.True(Row(panel, "P3").DefenseExit.IsOwn);

            // A third front: P3 becomes an intermediate post; its own 12 in stays, its automatic entrance becomes 36 in.
            Write(vm.Essentials.Single(f => f.Key == "fronts"), "3");
            Assert.Equal(new[] { "P1", "P2", "P3", "P4", "Total" }, panel.Table.Select(r => r.Post));
            var setting = DynamicForkliftDefensePlan.ForSelection(Selected(vm, Defensa), 2, 4);
            Assert.Equal((12.0, 36.0), (setting.ExitLength, setting.EntranceLength));
            Assert.Equal("Automática · 36 in", Row(panel, "P3").DefenseEntrance.Sub);
            Assert.Equal("12", Row(panel, "P3").DefenseExit.Length.Text);

            // The box: off is no defense at that end; on again is the automatic one; emptied, the length is automatic again.
            Row(panel, "P1").DefenseEntrance.IsOn = false;
            Assert.Equal("Sin defensa", Row(panel, "P1").DefenseEntrance.Sub);
            Assert.True(Row(panel, "P1").DefenseEntrance.Length.IsReadOnly);
            Assert.False(DynamicForkliftDefensePlan.ForSelection(Selected(vm, Defensa), 0, 4).DrawsEntrance);
            Row(panel, "P1").DefenseEntrance.IsOn = true;
            Assert.Equal("Automática · 12 in", Row(panel, "P1").DefenseEntrance.Sub);
            Write(Row(panel, "P3").DefenseExit.Length, "");
            Assert.Empty(Selected(vm, Defensa)!.DefensaPosts);

            var refused = Row(panel, "P2").DefenseExit.Length;
            Write(refused, "-3");
            Assert.Equal("Debe ser un número mayor que cero, o vacía (automática).", refused.Error);

            // «Todas automáticas».
            Write(Row(panel, "P2").DefenseExit.Length, "20");
            var inspector = Inspect(panel, Defensa);
            Assert.EndsWith("; 1 extremo con medida propia o sin defensa.", inspector.Pieces);
            Action(inspector, "auto").Run();
            Assert.Empty(Selected(vm, Defensa)!.DefensaPosts);
            Assert.Equal(Bom(vm, Defensa), int.Parse(panel.Table.Last().DefenseExit.Text) + int.Parse(panel.Table.Last().DefenseEntrance.Text));
        }

        // ------------------------------------------------------------------ the desviador of a Dinámico by post (decision of the Owner, 2026-11-26)

        // The desviador pieces of each post, as the BOM counts them (the two frontal cuts).
        private static int[] DeflectorsByPost(DynamicDraftEditor draft)
            => DynamicPostSafetySummary.Build(draft.System, draft.Catalog).Select(r => r.DeflectorsAtExit + r.DeflectorsAtEntrance).ToArray();

        private static DynamicDraftEditor Draft(DynamicRackDesign design)
        {
            var draft = new DynamicDraftEditor(UiSupport.LoadCatalogSafe());
            draft.LoadFrom(design, "DIN 1");
            Assert.True(draft.Recompose(), draft.LastError);
            return draft;
        }

        // The draft with its desviador changed as the classic dialog would leave it (the cells by post index of its grid).
        private static DynamicDraftEditor WithDesviador(DynamicDraftEditor draft, Action<SelectiveSafetySelection> change)
        {
            var copy = draft.CopySafety().ToList();
            change(SelectiveSafetyFamilies.SelectedOfType(copy, draft.Catalog.SafetyElements, Desviador)!);
            draft.ReplaceSafety(copy);
            Assert.True(draft.Recompose(), draft.LastError);
            return draft;
        }

        [Fact]
        public void Dinamico_a_new_rack_reads_its_desviador_by_post_and_its_last_post_governs_its_own()
        {
            // Two fronts: posts P1..P3. A new Dinámico (the window and the classic RACKNUEVO) carries the marker.
            var draft = DynamicDraftEditor.CreateNew(UiSupport.LoadCatalogSafe());
            Assert.True(SelectiveSafetyFamilies.SelectedOfType(draft.SafetySelections, draft.Catalog.SafetyElements, Desviador)!.Desviador.CellsByPost);
            draft.Matrix.SetFrontCount(2); // a new rack has one front
            Assert.True(draft.Recompose(), draft.LastError);
            var before = DeflectorsByPost(draft);
            Assert.Equal(3, before.Length);
            Assert.True(before[2] > 0 && before[1] > 0);

            // The last post off at N1: only the last post loses its desviador there.
            WithDesviador(draft, d => d.DesviadorOffCells.Add(new SelectiveGridCell { Frente = 2, Level = 0 }));
            var after = DeflectorsByPost(draft);
            Assert.True(after[2] < before[2]);
            Assert.Equal(before[1], after[1]);
            Assert.Equal(before[0], after[0]);
        }

        [Fact]
        public void Dinamico_an_existing_rack_without_the_marker_is_read_as_before()
        {
            // The rack of the drawing, as every document before this tanda: no marker.
            var json = DynamicJson();
            Assert.DoesNotContain("DesviadorCellsByPost", json);
            var draft = Draft(new RackProjectStore().Deserialize(json)!.DynamicDesign);
            Assert.False(SelectiveSafetyFamilies.SelectedOfType(draft.SafetySelections, draft.Catalog.SafetyElements, Desviador)!.Desviador.CellsByPost);
            var before = DeflectorsByPost(draft);

            // The column of the last post is read by nobody (the historic reading)...
            WithDesviador(draft, d => d.DesviadorOffCells.Add(new SelectiveGridCell { Frente = 2, Level = 0 }));
            Assert.Equal(before, DeflectorsByPost(draft));

            // ...and the column of the post before it governs both.
            WithDesviador(draft, d => d.DesviadorOffCells.Add(new SelectiveGridCell { Frente = 1, Level = 0 }));
            var after = DeflectorsByPost(draft);
            Assert.True(after[1] < before[1] && after[2] < before[2]);
            Assert.Equal(before[0], after[0]);
        }

        [Fact]
        public void Dinamico_passing_an_existing_desviador_to_the_reading_by_post_keeps_what_it_draws_and_the_marker_is_persisted()
        {
            // A rack of the drawing with N1 off in the column of P2 (P2 and P3 off) and a cell of its own on P3 that nobody read.
            var draft = Draft(new RackProjectStore().Deserialize(DynamicJson())!.DynamicDesign);
            WithDesviador(draft, d =>
            {
                d.DesviadorOffCells.Add(new SelectiveGridCell { Frente = 1, Level = 0 });
                d.DesviadorOffCells.Add(new SelectiveGridCell { Frente = 2, Level = 1 });
            });
            var drawn = DeflectorsByPost(draft);

            WithDesviador(draft, d => Assert.True(RackCadSafetyEdit.DesviadorToPosts(d, 3)));
            var desviador = SelectiveSafetyFamilies.SelectedOfType(draft.SafetySelections, draft.Catalog.SafetyElements, Desviador)!;
            Assert.True(desviador.Desviador.CellsByPost);
            Assert.Equal(new[] { (1, 0), (2, 0) }, desviador.DesviadorOffCells.Select(c => (c.Frente, c.Level)).OrderBy(c => c));
            Assert.Equal(drawn, DeflectorsByPost(draft)); // the same drawing
            Assert.False(RackCadSafetyEdit.DesviadorToPosts(desviador, 3)); // once

            // The marker goes to the document and comes back; a document without it reads false.
            var json = new RackProjectStore().Serialize(RackProject.ForDynamic(draft.Design));
            Assert.Contains("DesviadorCellsByPost", json);
            var read = new RackProjectStore().Deserialize(json)!.DynamicDesign;
            Assert.True(SelectiveSafetyFamilies.SelectedOfType(read.SafetySelections, draft.Catalog.SafetyElements, Desviador)!.Desviador.CellsByPost);
        }

        [Fact]
        public void Dinamico_the_table_no_longer_ties_the_last_post_to_the_one_before_it()
        {
            // An existing rack (no marker): the table shows what the drawing reads at each post, with no note.
            var vm = DynamicEditor();
            var panel = vm.SafetyPanel;
            Assert.DoesNotContain(panel.Table, r => r.Deflectors.Sub.Contains("niveles de"));
            Assert.DoesNotContain(Inspect(panel, Desviador).Notes, n => n.Contains("penúltimo"));
            var p2 = Row(panel, "P2").Deflectors.Levels.Select(l => l.IsOn).ToList();
            var before = Bom(vm, Desviador);

            // A click on P3 N1 changes P3 only: the edit passes the desviador to the reading by post, keeping the rest of the drawing.
            Row(panel, "P3").Deflectors.Levels[0].Toggle();
            Assert.False(Row(panel, "P3").Deflectors.Levels[0].IsOn);
            Assert.Equal(p2, Row(panel, "P2").Deflectors.Levels.Select(l => l.IsOn));
            Assert.True(Selected(vm, Desviador)!.Desviador.CellsByPost);
            Assert.True(Bom(vm, Desviador) < before);
            Assert.Equal(Bom(vm, Desviador).ToString(), panel.Table.Last().Deflectors.Text);

            // And P2 N1, then, changes P2 only.
            Row(panel, "P2").Deflectors.Levels[0].Toggle();
            Assert.False(Row(panel, "P2").Deflectors.Levels[0].IsOn);
            Row(panel, "P3").Deflectors.Levels[0].Toggle();
            Assert.True(Row(panel, "P3").Deflectors.Levels[0].IsOn);
            Assert.False(Row(panel, "P2").Deflectors.Levels[0].IsOn);
        }

        [Fact]
        public void Dinamico_the_classic_dialog_keeps_the_marker_and_marks_a_desviador_chosen_for_the_first_time()
        {
            StaTestRunner.Run(() =>
            {
                // Over a desviador by post, accepted unchanged: it stays by post (without it RACKEDITAR would undo the correction).
                var draft = DynamicDraftEditor.CreateNew(UiSupport.LoadCatalogSafe());
                var dialog = RackCadModalDialogs.BuildDynamicSafetyDialog(draft);
                try
                {
                    dialog.BuildResultForTest();
                    Assert.True(SelectiveSafetyFamilies.SelectedOfType(dialog.Result, draft.Catalog.SafetyElements, Desviador)!.Desviador.CellsByPost);
                }
                finally
                {
                    dialog.Close();
                }

                // An existing rack keeps the historic reading through the classic dialog.
                var old = Draft(new RackProjectStore().Deserialize(DynamicJson())!.DynamicDesign);
                var classic = RackCadModalDialogs.BuildDynamicSafetyDialog(old);
                try
                {
                    classic.BuildResultForTest();
                    Assert.False(SelectiveSafetyFamilies.SelectedOfType(classic.Result, old.Catalog.SafetyElements, Desviador)!.Desviador.CellsByPost);
                }
                finally
                {
                    classic.Close();
                }
            });
        }

        // Review of «seg» (2026-11-26), M-2: the classic dialog of a Dinámico opened its defense grid without the «Auto» column (it was the
        // flag of Push Back), so «Aceptar» without touching anything stored both ends as overrides and dropped the row equal to its
        // automatic: the own 12 in of P3 written in the window became automatic and, with one more front, 36 in (PB-010). The grid now
        // keeps the provenance of each end, and a row the user did not touch comes back as it went in.
        [Fact]
        public void Dinamico_the_classic_defense_grid_accepted_unchanged_keeps_the_own_length_written_in_the_window_and_every_other_row()
        {
            StaTestRunner.Run(() =>
            {
                var vm = DynamicEditor();
                Write(Row(vm.SafetyPanel, "P3").DefenseExit.Length, "12");
                // A row of the historic classic dialog (no provenance): its own lengths, the entrance off.
                var copy = vm.Draft.CopySafety().ToList();
                SelectiveSafetyFamilies.SelectedOfType(copy, vm.Draft.Catalog.SafetyElements, Defensa)!.DefensaPosts.Add(
                    new SafetyPostDefense { PostIndex = 1, ExitLength = 20.0, EntranceLength = 0.0 });
                vm.Draft.ReplaceSafety(copy);

                var dialog = RackCadModalDialogs.BuildDynamicSafetyDialog(vm.Draft);
                SafetyDefensaGridWindow? grid = null;
                dialog.DefensaDialog = window =>
                {
                    grid = window;
                    window.BuildResultForTest();
                    return window.Accepted;
                };
                try
                {
                    // The grid takes the dialog as its owner, which WPF only allows once the dialog has been shown.
                    dialog.WindowStartupLocation = WindowStartupLocation.Manual;
                    dialog.Left = -10000; dialog.Top = -10000; dialog.ShowInTaskbar = false; dialog.ShowActivated = false;
                    dialog.Show();
                    Click(dialog.DefensaButtonForTest!);
                    Assert.NotNull(grid);
                    Assert.Equal((true, true), (grid!.ExitAutoForTest(0)!.IsChecked == true, grid.EntranceAutoForTest(0)!.IsChecked == true));
                    Assert.Equal((false, true), (grid.ExitAutoForTest(2)!.IsChecked == true, grid.EntranceAutoForTest(2)!.IsChecked == true));
                    Assert.Equal((false, false), (grid.ExitAutoForTest(1)!.IsChecked == true, grid.EntranceAutoForTest(1)!.IsChecked == true));
                    dialog.BuildResultForTest();
                }
                finally
                {
                    grid?.Close();
                    dialog.Close();
                }

                var defensa = SelectiveSafetyFamilies.SelectedOfType(dialog.Result, vm.Draft.Catalog.SafetyElements, Defensa)!;
                Assert.Equal(
                    new[] { "1: 20/0 auto False/False", "2: 12/0 auto False/True" },
                    defensa.DefensaPosts.OrderBy(p => p.PostIndex)
                        .Select(p => p.PostIndex + ": " + p.ExitLength + "/" + p.EntranceLength + " auto " + p.ExitAuto + "/" + p.EntranceAuto));

                // A third front: P3 becomes an intermediate post and keeps its own 12 in at the exit; its automatic entrance is 36 in.
                var setting = DynamicForkliftDefensePlan.ForSelection(defensa, 2, 4);
                Assert.Equal((12.0, 36.0), (setting.ExitLength, setting.EntranceLength));
            });
        }

        [Fact]
        public void Dinamico_a_desviador_chosen_in_the_window_is_read_by_post()
        {
            var vm = DynamicEditor();
            var panel = vm.SafetyPanel;
            var inspector = Inspect(panel, Desviador);
            inspector.Variant.SelectedValue = RackCadSafetyPanelViewModel.NoVariant;
            inspector.ConfirmRemove();
            Assert.Null(Selected(vm, Desviador));
            Inspect(panel, Desviador).Variant.SelectedValue = Id(Desviador);
            Assert.True(Selected(vm, Desviador)!.Desviador.CellsByPost);
        }

        [Fact]
        public void Dinamico_the_guide_is_a_family_of_the_inspector_with_its_cells()
        {
            var vm = DynamicEditor();
            var panel = vm.SafetyPanel;
            vm.PickSafetyFamily(Guia);
            var inspector = panel.Inspector;
            Assert.Equal(("Guía de entrada", "G"), (inspector.Title, inspector.Letter));
            Assert.StartsWith("En el dibujo: " + Bom(vm, Guia) + " guías, una pareja en cada una de 5 celdas.", inspector.Pieces);
            Assert.False(Action(inspector, "all").IsEnabled);

            Action(inspector, "none").Run();
            Assert.Equal("Guía de entrada: en ninguna celda.", vm.GuideSummary);
            Assert.Equal("Guía de entrada: en ninguna celda. La variante y sus medidas se quedan; no se dibuja ni se cuenta nada.", vm.Message);
            Assert.NotNull(Selected(vm, Guia));
            Action(panel.Inspector, "matrix").Run();
            Assert.Equal(1, vm.SelectedTab);
        }

        // ================================================================== through the door (a double), as «Actualizar» writes it

        /// <summary>A door that reads and writes Dinámico and Selectivo, as the door of the Plugin; it records what goes to AutoCAD.</summary>
        private sealed class DoorDouble : IRackCadSelectiveDoorPort
        {
            public List<RackDoorRequest> Reads { get; } = new();

            public List<RackDoorRequest> SelectiveReads { get; } = new();

            public List<RackDoorWrite> Writes { get; } = new();

            public List<SelectiveDoorWrite> SelectiveWrites { get; } = new();

            public event Action<RackDesignRead>? DesignRead;

            public event Action<RackDesignWritten>? DesignWritten;

            public event Action<long>? RequestStarted { add { } remove { } }

            public event Action<SelectiveDesignRead>? SelectiveRead;

            public RackCadClassicResult RequestDesign(RackDoorRequest request)
            {
                Reads.Add(request);
                return RackCadClassicResult.Started();
            }

            public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write)
            {
                Writes.Add(write);
                return RackCadClassicResult.Started();
            }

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

            public void Abandon(long requestId)
            {
            }

            public void AnswerSelective(SelectivePalletDesign design)
            {
                var request = SelectiveReads.Last();
                SelectiveRead?.Invoke(Read(request.RequestId, request.RackId, design));
            }

            public void AnswerDynamic(string json)
            {
                var request = Reads.Last();
                DesignRead?.Invoke(new RackDesignRead(request.RequestId, request.RackId, true, "dynamic", "DIN 1", json, null));
            }

            public void WrittenSelective() => DesignWritten?.Invoke(new RackDesignWritten(SelectiveWrites.Last().RequestId, SelectiveWrites.Last().RackId, true, "Escrito.",
                Confirmed: Confirmed(SelectiveWrites.Last()))); // I-74 (Proposal V5 §6.3): with its confirmed read

            public void WrittenDynamic() => DesignWritten?.Invoke(new RackDesignWritten(Writes.Last().RequestId, Writes.Last().RackId, true, "Escrito."));
        }

        private static RackCadWindowViewModel Window(DoorDouble door)
        {
            var host = new WorkspacePortDouble { Snapshot = WorkspacePanelFixtures.Ready(session: 7) };
            var summary = new WorkspaceBrowserSummaryPortDouble
            {
                ListResponder = (_, _) => BrowserRackList.Ready(new[]
                {
                    new BrowserRackListEntry(RackId, "Selectivo A", "selective", new[] { "frontal" }),
                    new BrowserRackListEntry("DIN-1", "DIN 1", "dynamic", new[] { "lateral" }),
                }),
            };
            var panel = new WorkspacePanelViewModel(host, _ => { }, new WorkspaceNavigationPortDouble(), summary, new WorkspacePilotEditPortDouble());
            var window = new RackCadWindowViewModel(panel, null, null, door, UiSupport.LoadCatalogSafe);
            window.Refresh();
            return window;
        }

        private static string DynamicJson()
        {
            var draft = new DynamicDraftEditor(UiSupport.LoadCatalogSafe());
            draft.LoadFrom(DynamicStructure(), "DIN 1");
            Assert.True(draft.Recompose(), draft.LastError);
            return new RackProjectStore().Serialize(RackProject.ForDynamic(draft.Design));
        }

        [Fact]
        public void Actualizar_hands_the_safety_edited_in_the_window_to_the_door_as_a_copy_and_the_table_waits_while_AutoCAD_writes()
        {
            var door = new DoorDouble();
            var window = Window(door);

            // Selectivo: a bota chosen in the window and one of its own on P2 go to RACKSELECTIVOAPLICAR in the copy of the draft.
            window.OpenRack(RackId);
            window.EditSelectiveHere();
            door.AnswerSelective(Structure());
            var selective = window.ActiveSelectiveEditor!;
            var panel = Shown(selective);
            Inspect(panel, Bota).Variant.SelectedValue = Id(Bota);
            Row(panel, "P2").Boots.Choice!.SelectedValue = "L";
            selective.RequestWrite();
            var write = Assert.Single(door.SelectiveWrites);
            var sent = SelectiveSafetyFamilies.SelectedOfType(write.Design.SafetySelections, Catalog.SafetyElements, Bota)!;
            Assert.Equal(new[] { (1, SafetySide.Left) }, sent.PostSides.Select(p => (p.PostIndex, p.Side)));
            Assert.True(selective.IsWriting);
            Assert.False(Row(panel, "P1").Boots.Choice!.IsEnabled);
            Assert.False(panel.Inspector.Variant.IsEnabled);
            Row(panel, "P1").Boots.Choice!.SelectedValue = "R"; // nothing is written while AutoCAD writes
            Assert.Null(RackCadSafetyEdit.BootOwn(Selected(selective, Bota), 0));
            Assert.Equal(new[] { (1, SafetySide.Left) }, sent.PostSides.Select(p => (p.PostIndex, p.Side)));
            door.WrittenSelective();
            Assert.False(selective.IsWriting);
            Assert.False(selective.IsDirty);
            Assert.True(Row(panel, "P1").Boots.Choice!.IsEnabled);

            // Dinámico: an own defense goes to RACKDINAMICOAPLICAR with its flag (SG-03).
            window.OpenRack("DIN-1");
            window.EditDynamicHere();
            door.AnswerDynamic(DynamicJson());
            var dynamic = window.ActiveDynamicEditor!;
            Write(Row(dynamic.SafetyPanel, "P3").DefenseExit.Length, "12");
            dynamic.RequestWrite();
            var dynamicWrite = Assert.Single(door.Writes);
            var defensa = SelectiveSafetyFamilies.SelectedOfType(dynamicWrite.Design.SafetySelections, Catalog.SafetyElements, Defensa)!;
            var record = defensa.DefensaPosts.Single(p => p.PostIndex == 2);
            Assert.Equal((false, 12.0, true), (record.ExitAuto, record.ExitLength, record.EntranceAuto));
            Assert.True(dynamic.IsWriting);
            Assert.False(Row(dynamic.SafetyPanel, "P1").DefenseExit.IsEnabled);
            door.WrittenDynamic();
            Assert.False(dynamic.IsDirty);
        }

        // ================================================================== the views (WPF, STA)

        private static void Lay(FrameworkElement view, double width, double height = 900)
        {
            view.Measure(new Size(width, height));
            view.Arrange(new Rect(0, 0, width, height));
            view.UpdateLayout();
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

        private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

        private sealed class BindingErrors : TraceListener
        {
            public List<string> Messages { get; } = new();

            public override void Write(string? message)
            {
            }

            public override void WriteLine(string? message)
            {
                if (message != null) Messages.Add(message);
            }
        }

        private static List<string> WithBindingErrors(Action body)
        {
            // What other tests left to lay out on the shared STA thread (a window shown by a test that runs this one inside its modal
            // loop, for example) is laid out first, so its binding errors are not counted here.
            new Border().UpdateLayout();
            var errors = new BindingErrors();
            PresentationTraceSources.Refresh();
            var source = PresentationTraceSources.DataBindingSource;
            var level = source.Switch.Level;
            source.Listeners.Add(errors);
            source.Switch.Level = SourceLevels.Error;
            try
            {
                body();
            }
            finally
            {
                source.Listeners.Remove(errors);
                source.Switch.Level = level;
            }

            return errors.Messages;
        }

        // Every control of the table and the inspector that a reader of the screen reaches has a name, and no two the same.
        private static void AssertUniqueNames(DependencyObject root)
        {
            var named = Descendants<Control>(root).Where(c => c is Button || c is ComboBox || c is CheckBox || c is TextBox)
                .Where(IsShown).Select(System.Windows.Automation.AutomationProperties.GetName).ToList();
            Assert.NotEmpty(named);
            Assert.DoesNotContain(named, string.IsNullOrWhiteSpace);
            Assert.Equal(named.Count, named.Distinct().Count());
        }

        // Shown on screen: the element and every element above it are visible (no window here, so not IsVisible).
        private static bool IsShown(DependencyObject element)
        {
            for (var at = element; at != null; at = System.Windows.Media.VisualTreeHelper.GetParent(at))
            {
                if (at is UIElement ui && ui.Visibility != Visibility.Visible) return false;
            }

            return true;
        }

        [Fact]
        public void Selectivo_the_tab_is_built_with_no_binding_error_its_controls_write_and_the_inspector_goes_below_when_narrow()
        {
            StaTestRunner.Run(() =>
            {
                SelectiveEditorViewModel? vm = null;
                SelectiveEditorView? view = null;
                var errors = WithBindingErrors(() =>
                {
                    vm = SelectiveEditor(With(With(TwoFondos(), Bota, Desviador, Tope, Parrilla), EndsLateral(4)));
                    view = new SelectiveEditorView(vm);
                    Lay(view, 1500);
                    view.Tabs.SelectedItem = view.SafetyTab;
                    Lay(view, 1500);
                    foreach (var type in vm.SafetyPanel.Families)
                    {
                        vm.PickSafetyFamily(type);
                        Lay(view, 1500);
                    }
                });
                Assert.Empty(errors);

                Assert.False(view!.SafetyInspector.IsBelow);
                Assert.Equal(RackCadSafetyInspectorView.InspectorWidth, view.SafetyInspector.Width);
                var heads = new[] { view.SafetyTable.BootsHead, view.SafetyTable.SideGuardHead, view.SafetyTable.DeflectorsHead };
                Assert.All(heads, h => Assert.True(IsShown(h)));
                Assert.False(IsShown(view.SafetyTable.DefenseHeads)); // Dinámico only
                AssertUniqueNames(view.SafetyTable);
                AssertUniqueNames(view.SafetyInspector);

                // A title of a column shows its family; a level button writes its level; a list writes the bota of its post.
                Click(view.SafetyTable.DeflectorsHead);
                Assert.Equal("Desviadores", view.SafetyInspector.FamilyTitle.Text);
                var level = Descendants<Button>(view.SafetyTable.RowList).First(b => System.Windows.Automation.AutomationProperties.GetName(b) == "P1 · N1: con desviador. Pulsa para quitarlo.");
                Click(level);
                Lay(view, 1500);
                Assert.False(vm!.SafetyPanel.Table[0].Deflectors.Levels[0].IsOn);
                Assert.True(vm.IsDirty);
                var combo = Descendants<ComboBox>(view.SafetyTable.RowList).First(c => System.Windows.Automation.AutomationProperties.GetName(c) == "Botas en P2");
                combo.SelectedValue = "R";
                Lay(view, 1500);
                Assert.Equal(SafetySide.Right, RackCadSafetyEdit.BootOwn(Selected(vm, Bota), 1));

                // The head of a card shows its family.
                Click(Descendants<Button>(view.FamilyCardList).First(b => System.Windows.Automation.AutomationProperties.GetName(b) == "Parrillas: ver su variante y sus medidas"));
                Assert.Equal("Parrillas", view.SafetyInspector.FamilyTitle.Text);

                // Narrow (the palette starts at 600): below the tab, as the inspector of «Matriz».
                Lay(view, 600);
                Assert.True(view.SafetyInspector.IsBelow);
                Assert.Equal(1, Grid.GetRow(view.SafetyInspector));
                Lay(view, 1500);
                Assert.False(view.SafetyInspector.IsBelow);
            });
        }

        [Fact]
        public void Dinamico_the_tab_is_built_with_no_binding_error_and_the_box_of_a_defense_writes()
        {
            StaTestRunner.Run(() =>
            {
                DynamicEditorViewModel? vm = null;
                DynamicEditorView? view = null;
                var errors = WithBindingErrors(() =>
                {
                    vm = DynamicEditor();
                    view = new DynamicEditorView(vm);
                    Lay(view, 1500);
                    view.Tabs.SelectedItem = view.SafetyTab;
                    Lay(view, 1500);
                    foreach (var type in vm.SafetyPanel.Families)
                    {
                        vm.PickSafetyFamily(type);
                        Lay(view, 1500);
                    }
                });
                Assert.Empty(errors);

                Assert.True(IsShown(view!.SafetyTable.DefenseHeads));
                Assert.False(IsShown(view.SafetyTable.SeparatorsHead));
                AssertUniqueNames(view.SafetyTable);
                AssertUniqueNames(view.SafetyInspector);

                var box = Descendants<CheckBox>(view.SafetyTable.RowList).First(c => System.Windows.Automation.AutomationProperties.GetName(c) == "Defensa en entrada en P1");
                Assert.True(box.IsChecked);
                var toggle = (System.Windows.Automation.Provider.IToggleProvider)new System.Windows.Automation.Peers.CheckBoxAutomationPeer(box)
                    .GetPattern(System.Windows.Automation.Peers.PatternInterface.Toggle);
                toggle.Toggle();
                Lay(view, 1500);
                Assert.False(DynamicForkliftDefensePlan.ForSelection(Selected(vm!, Defensa), 0, 3).DrawsEntrance);
                Assert.Equal("Sin defensa", vm!.SafetyPanel.Table[0].DefenseEntrance.Sub);

                Click(view.GuidePickButton);
                Assert.Equal("Guía de entrada", view.SafetyInspector.FamilyTitle.Text);
                Assert.DoesNotContain(Descendants<Button>(view.SafetyTab.Content as DependencyObject ?? view), b => b.Content as string == "Editar seguridad…");
            });
        }

        // I-72 (R-1, decisions §32): the box of the length and the list of a cell take their context from an element of their own. What
        // they did through the view is kept: the box is the field of the draft, and the list is the choice of its post.
        [Fact]
        public void Dinamico_the_length_of_a_defense_is_written_from_its_box_of_the_table_and_a_refused_one_says_why_under_it()
        {
            StaTestRunner.Run(() =>
            {
                var vm = DynamicEditor();
                var view = new DynamicEditorView(vm);
                Lay(view, 1500);
                view.Tabs.SelectedItem = view.SafetyTab;
                Lay(view, 1500);

                TextBox Box() => Descendants<TextBox>(view.SafetyTable.RowList).Single(b =>
                    System.Windows.Automation.AutomationProperties.GetName(b).StartsWith("Longitud de la defensa en salida en P3,", StringComparison.Ordinal));

                // What is typed goes to the draft when the box is left.
                var box = Box();
                Assert.IsType<DynamicFieldItem>(box.DataContext);
                Assert.False(box.IsReadOnly);
                box.Text = "12";
                box.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent, box));
                Lay(view, 1500);
                var record = Selected(vm, Defensa)!.DefensaPosts.Single(p => p.PostIndex == 2);
                Assert.Equal((false, 12.0), (record.ExitAuto, record.ExitLength));
                Assert.Equal("12", Box().Text);

                // A length that is refused stays in its box and its reason is said under it, in the cell.
                const string reason = "Debe ser un número mayor que cero, o vacía (automática).";
                Assert.DoesNotContain(Descendants<TextBlock>(view.SafetyTable.RowList), t => t.Text == reason);
                box = Box();
                box.Text = "-3";
                box.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent, box));
                Lay(view, 1500);
                Assert.Equal("-3", Box().Text);
                Assert.Single(Descendants<TextBlock>(view.SafetyTable.RowList), t => t.Text == reason && IsShown(t));

                // The box of an end without a defense cannot be written.
                var entrance = Descendants<CheckBox>(view.SafetyTable.RowList).First(c => System.Windows.Automation.AutomationProperties.GetName(c) == "Defensa en entrada en P1");
                entrance.IsChecked = false;
                Lay(view, 1500);
                Assert.True(Descendants<TextBox>(view.SafetyTable.RowList).Single(b =>
                    System.Windows.Automation.AutomationProperties.GetName(b).StartsWith("Longitud de la defensa en entrada en P1,", StringComparison.Ordinal)).IsReadOnly);
            });
        }

        [Fact]
        public void Selectivo_the_list_of_a_post_is_the_choice_of_its_cell_and_a_cell_without_a_list_shows_none()
        {
            StaTestRunner.Run(() =>
            {
                var vm = SelectiveEditor(With(With(TwoFondos(), Bota, Desviador, Tope, Parrilla), EndsLateral(4)));
                var view = new SelectiveEditorView(vm);
                Lay(view, 1500);
                view.Tabs.SelectedItem = view.SafetyTab;
                Lay(view, 1500);

                // The list of the botas of P2 is the choice of that cell: its options, its value and its name are the ones of the choice.
                var cell = vm.SafetyPanel.Table.First(r => r.Post == "P2").Boots;
                Assert.True(cell.HasChoice);
                var combo = Descendants<ComboBox>(view.SafetyTable.RowList).First(c => System.Windows.Automation.AutomationProperties.GetName(c) == "Botas en P2");
                Assert.Same(cell.Choice, combo.DataContext);
                Assert.Same(cell.Choice.Options, combo.ItemsSource);
                Assert.Equal(cell.Choice.SelectedValue, combo.SelectedValue);
                Assert.True(IsShown(combo));

                // A cell that has no list (a protector lateral replaces the botas of an end post) shows its text, and its list is hidden.
                var replaced = vm.SafetyPanel.Table.First(r => !r.IsTotal && !r.Boots.HasChoice);
                Assert.NotEqual(string.Empty, replaced.Boots.Text);
                Assert.DoesNotContain(Descendants<ComboBox>(view.SafetyTable.RowList),
                    c => IsShown(c) && System.Windows.Automation.AutomationProperties.GetName(c) == "Botas en " + replaced.Post);
            });
        }
    }
}
