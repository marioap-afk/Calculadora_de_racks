#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.LinkedSafetyFixture;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// Two rows of a family that only the tests know, in a context of their own (CD-L03-110): the width of the parrilla, in the place of its
    /// literal field, and the saque of the tope. The context has the rows of the rack and no real row of the safety, so no text here changes
    /// when the catalogue has them.
    /// </summary>
    internal static class LinkedSafetyFixture
    {
        internal const string WidthToken = "selective.safety.parrillaFrente";
        internal const string WidthLabel = "Ancho de cada parrilla";
        internal static readonly PropertyId Width = PropertyId.Parse(WidthToken);

        internal static string Parrilla => SelectiveSafetyDefaults.ParrillaType;

        internal static string Tope => SelectiveSafetyDefaults.TopeType;

        internal static SelectiveLinkedPropertyDescriptor WidthRow(string key = "width") => new SelectiveLinkedPropertyDescriptor(
            Width, VariableType.Length, LinkedPropertyDomain.Positive,
            new SelectiveLinkedTarget.Family(
                SelectiveSafetyDefaults.ParrillaType, "parrilla", "parrillas", true, 0.0,
                selection => selection.ParrillaFrente, (selection, value) => selection.ParrillaFrente = value,
                selection => selection.ParrillaFrente, (selection, value) => selection.ParrillaFrente = value),
            field: new SelectiveLinkedField(Width, key, WidthLabel, "in", "De la tarima, o el que le des.", 1));

        internal static SelectiveLinkedPropertyDescriptor SaqueRow()
        {
            var saque = PropertyId.Parse("selective.prueba.saque");
            return new SelectiveLinkedPropertyDescriptor(
                saque, VariableType.Length, LinkedPropertyDomain.Positive,
                new SelectiveLinkedTarget.Family(
                    SelectiveSafetyDefaults.TopeType, "tope", "topes", false, SelectiveSafetyDefaults.TopeSaque,
                    selection => selection.TopeSaque, (selection, value) => selection.TopeSaque = value,
                    selection => selection.TopeSaque, (selection, value) => selection.TopeSaque = value),
                field: new SelectiveLinkedField(saque, "saque", "Saque de prueba", "in", "Cuánto sobresale.", 2));
        }

        internal static SelectiveLinkedContext With(RackCatalog catalog, params SelectiveLinkedPropertyDescriptor[] rows)
        {
            var rack = SelectiveLinkedProperties.All.Ordered().Where(row => row.Target is SelectiveLinkedTarget.Rack);
            Assert.True(LinkedPropertyDescriptorSet.TryCreate(rack.Concat(rows), out var set, out var error), error);
            return new SelectiveLinkedContext(set, catalog);
        }

        /// <summary>A window whose drafts have those rows; the two of this fixture when none is given.</summary>
        internal static DraftRig Rig(params SelectiveLinkedPropertyDescriptor[] rows)
        {
            var rig = new DraftRig();
            rig.Window.LinkedContextOf = catalog => With(catalog, rows.Length > 0 ? rows : new[] { WidthRow(), SaqueRow() });
            return rig;
        }

        internal static SelectiveLinkedContext ContextOf(DraftRig rig) => rig.Window.LinkedContextOf(UiSupport.LoadCatalogSafe());

        internal static ProjectVariablesReadResult Widths(double b = 46.0) => Variables(Length(VarA, "A", 44.0), Length(VarB, "B", b));

        internal static string Piece(string type) => SelectiveSafetyFamilies.VariantsOfType(UiSupport.LoadCatalogSafe().SafetyElements, type).First().Id;

        /// <summary><paramref name="design"/> with one piece of that family, as the window puts it; a parrilla 40 in wide.</summary>
        internal static SelectivePalletDesign Carrying(string type, SelectivePalletDesign? design = null)
        {
            design ??= Structure();
            var piece = RackCadSafetyEdit.Fresh(type, Piece(type), RackCadSafetySystem.Selective, design.Bays.Count + 1);
            if (type == Parrilla) piece.ParrillaFrente = 40.0;
            design.SafetySelections.Add(piece);
            return design;
        }

        /// <summary>The document of a rack with its parrilla linked to that variable.</summary>
        internal static string LinkedInTheDrawing(string variableId)
        {
            var document = Store.Deserialize(Authored(Carrying(Parrilla), tolerance: LinkedTo(variableId)))!; // with any link the document has the version of one
            document.PropertyValues = new() { [WidthToken] = LinkedTo(variableId) };
            return Store.Serialize(document);
        }

        /// <summary>The inspector of that family, with «Extremos y seguridad» shown.</summary>
        internal static RackCadSafetyInspector Inspect(SelectiveEditorViewModel vm, string type)
        {
            vm.SelectedTab = SelectiveEditorViewModel.SafetyTabIndex;
            vm.SafetyPanel.Pick(type);
            return vm.SafetyPanel.Inspector;
        }

        /// <summary>The field of the panel with that key, linkable: its type is asserted, never cast.</summary>
        internal static SelectiveLinkedFieldItem Item(SelectiveEditorViewModel vm, string type, string key)
        {
            // I-74 Lote 23: the field of the variable of a list, or of a box, is under it.
            var inspector = Inspect(vm, type);
            if (ListVariables.Find(inspector.Fields.Cast<object?>().Append(inspector.Variant), key) is { } under) return under;
            return Assert.IsType<SelectiveLinkedFieldItem>(Assert.Single(inspector.Fields, field => KeyOf(field) == key));
        }

        internal static string KeyOf(object field) => field switch
        {
            SelectiveLinkedFieldItem linked => linked.Key,
            DynamicFieldItem number => number.Key,
            SelectiveChoiceItem list => list.Key,
            RackCadSafetyCheckField box => box.Key,
            RackCadSafetyTextField text => text.Key,
            _ => field.GetType().Name,
        };

        internal static SelectiveSafetySelection? Selected(SelectiveEditorViewModel vm, string type) => SelectiveSafetyView.Selected(vm.Draft, type);

        /// <summary>«Sin variante» and «Quitar …».</summary>
        internal static void Remove(SelectiveEditorViewModel vm, string type)
        {
            var inspector = Inspect(vm, type);
            inspector.Variant.SelectedValue = RackCadSafetyPanelViewModel.NoVariant;
            Assert.True(inspector.IsAsking);
            inspector.ConfirmRemove();
            Assert.Null(Selected(vm, type));
        }
    }

    /// <summary>
    /// I-74 Lote 03 (Proposal V3 §4.3; P-L03-01, 31, 32, 42): the linkable field of a row of a family in «Variante y medidas», with no window:
    /// its place, what it writes, what «Sin variante» takes with it, and «Editar seguridad…», the bridge the window keeps and does not offer.
    /// </summary>
    public sealed class SelectiveLinkedSafetyPanelTests
    {
        // ------------------------------------------------------------------ its place

        [Fact]
        public void TheFieldOfAFamilyRowTakesThePlaceOfTheLiteralOne()
        {
            var rig = Rig();
            var vm = rig.Edit(Authored(Carrying(Parrilla)), Widths(), ContextOf(rig));

            var item = Item(vm, Parrilla, "width");

            Assert.Equal(new[] { "frontal", "lateral", "width", "count" }, vm.SafetyPanel.Inspector.Fields.Select(KeyOf));
            Assert.Equal((WidthLabel, "in", "40", "40 in", "Literal"), (item.Label, item.Unit, item.Text, item.EffectiveText, item.SourceText));
            Assert.DoesNotContain(vm.Essentials, field => ReferenceEquals(field, item)); // «Lo esencial» keeps the fields of the rack

            // The same item after another field of the family writes, and after the inspector showed another family.
            Write(Field(vm.SafetyPanel.Inspector.Fields, "count"), "1");
            Assert.Same(item, Item(vm, Parrilla, "width"));
            Inspect(vm, Tope);
            Assert.Same(item, Item(vm, Parrilla, "width"));
        }

        [Fact]
        public void AFieldWithNoPlaceGoesAtTheEndOfItsFamily()
        {
            var rig = Rig(WidthRow("prueba"));
            var vm = rig.Edit(Authored(Carrying(Parrilla)), Widths(), ContextOf(rig));

            Assert.Equal(new[] { "frontal", "lateral", "width", "count", "prueba" }, Inspect(vm, Parrilla).Fields.Select(KeyOf));
        }

        /// <summary>(control) Without the row the same field takes only a number, and a rack that links it does not open.</summary>
        [Fact]
        public void WithoutTheRowTheFieldIsLiteralAndItsTokenIsRefused()
        {
            var rig = Rig(SaqueRow());
            var vm = rig.Edit(Authored(Carrying(Parrilla)), Widths(), ContextOf(rig));
            Inspect(vm, Parrilla);
            var field = Field(vm.SafetyPanel.Inspector.Fields, "width");
            Write(field, "=A");
            Assert.Equal("Vacío (el ancho de la tarima) o un número mayor que cero.", field.Error);
            Assert.Equal(40.0, Selected(vm, Parrilla)!.ParrillaFrente);

            var read = RackDoorRules.AnswerForSelectiveOpen(1, RackId, RackEmbedDocument.KindSelective, LinkedInTheDrawing(VarA), Widths(), ContextOf(rig));
            Assert.False(read.Opens);
            Assert.Contains(WidthToken, read.Reason);
        }

        /// <summary>
        /// CD-L03-124 (U-05): a rack where nothing says which piece a link would follow keeps the number of always, and it writes the first
        /// piece, as it did. Only a rack that can be linked has the linkable field.
        /// </summary>
        [Theory]
        [InlineData("one tope", true)]
        [InlineData("a piece the catalogue no longer has, and a tope", false)]
        [InlineData("two topes", false)]
        public void ARackThatCannotBeLinkedKeepsItsNumber(string carries, bool linkable)
        {
            var design = Carrying(Tope);
            if (carries.StartsWith("a piece", StringComparison.Ordinal)) design.SafetySelections.Insert(0, new SelectiveSafetySelection { ElementId = "RETIRADA" });
            if (carries == "two topes") Carrying(Tope, design);
            var rig = new DraftRig();
            var vm = rig.Edit(Authored(design), Widths(), ContextOf(rig));

            var field = Assert.Single(Inspect(vm, Tope).Fields, item => KeyOf(item) == "saque");
            Assert.Equal(linkable, field is SelectiveLinkedFieldItem);
            if (field is SelectiveLinkedFieldItem linked) Enter(linked, "5");
            else Write(Assert.IsType<DynamicFieldItem>(field), "5");

            var topes = vm.Draft.CopySafety().Where(piece => piece.ElementId == Piece(Tope)).Select(piece => piece.TopeSaque).ToList();
            Assert.Equal(carries == "two topes" ? new[] { 5.0, 3.0 } : new[] { 5.0 }, topes);
        }

        // ------------------------------------------------------------------ linking

        /// <summary>The parrilla of the drawing, and one added in this draft: it can be linked before anything is written.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void LinkingInThePanelGovernsTheDraftAndIsWritten(bool added)
        {
            var rig = Rig();
            var drawn = Authored(added ? Structure() : Carrying(Parrilla));
            var vm = rig.Edit(drawn, Widths(), ContextOf(rig));
            if (added) Inspect(vm, Parrilla).Variant.SelectedValue = Piece(Parrilla);

            var item = Item(vm, Parrilla, "width");
            Enter(item, "=A");

            Assert.Equal(("=A", "Variable de proyecto «A»", "44 in"), (item.Text, item.SourceText, item.EffectiveText));
            Assert.Equal((44.0, true), (Selected(vm, Parrilla)!.ParrillaFrente, vm.IsDirty));

            vm.RequestWrite();
            var document = Store.Deserialize(RackCadLinkedInsertionTests.Apply(rig, drawn, Widths(), ContextOf(rig)))!;
            Assert.Equal(VarA, document.PropertyValues[WidthToken].VariableId);
            Assert.Equal(("Limpio", "=A"), (vm.StatusText, Item(vm, Parrilla, "width").Text));
            Assert.Same(item, Item(vm, Parrilla, "width"));
        }

        // ------------------------------------------------------------------ «Sin variante»

        [Fact]
        public void TheQuestionOfRemovingNamesTheLink()
        {
            var rig = Rig();
            var vm = rig.Edit(Authored(Carrying(Parrilla)), Widths(), ContextOf(rig));
            var item = Item(vm, Parrilla, "width");

            IReadOnlyList<string> Asked()
            {
                var inspector = Inspect(vm, Parrilla);
                inspector.Variant.SelectedValue = RackCadSafetyPanelViewModel.NoVariant;
                Assert.True(inspector.IsAsking);
                var loss = inspector.AskLoss;
                inspector.CancelRemove();
                return loss;
            }

            Assert.DoesNotContain(Asked(), line => line.Contains("vínculo", StringComparison.Ordinal));

            Enter(item, "=A");
            Assert.Equal("el vínculo de «" + WidthLabel + "» a «A»", Asked().Last());
            Enter(item, "=A * 1");
            Assert.Equal("el vínculo de «" + WidthLabel + "» a «=A * 1»", Asked().Last());
            Assert.Equal(("=A * 1", 44.0), (item.Text, Selected(vm, Parrilla)!.ParrillaFrente)); // «Conservar» keeps it

            Assert.True(item.Unlink(), item.Error);
            Assert.DoesNotContain(Asked(), line => line.Contains("vínculo", StringComparison.Ordinal));
        }

        /// <summary>A text not confirmed in the field of an element that goes, over a number or over a link, stops no write after it.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void RemovingTheElementDropsItsLiveTextAndTheWriteIsFree(bool linked)
        {
            var rig = Rig();
            var vm = rig.Edit(linked ? LinkedInTheDrawing(VarA) : Authored(Carrying(Parrilla)), Widths(), ContextOf(rig));
            var item = Item(vm, Parrilla, "width");
            item.Type("=");
            Assert.False(vm.CanUpdate);
            var shown = vm.CanUpdate; // what the button «Actualizar» shows: what it was told last
            vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(vm.CanUpdate)) shown = vm.CanUpdate; };

            Remove(vm, Parrilla);

            Assert.False(item.IsPending);
            Assert.True(vm.CanUpdate, vm.UpdateBlockedText);
            Assert.True(shown);

            // Put back it has the defaults of always, with no link and no text of before.
            Inspect(vm, Parrilla).Variant.SelectedValue = Piece(Parrilla);
            Assert.Same(item, Item(vm, Parrilla, "width"));
            Assert.Equal((false, false, 0.0), (item.IsLinked, item.IsPending, Selected(vm, Parrilla)!.ParrillaFrente));
        }

        [Fact]
        public void ALiveTextOfAFamilyFieldStopsTheWriteAndNamesIt()
        {
            var rig = Rig();
            var vm = rig.Edit(Authored(Carrying(Parrilla)), Widths(), ContextOf(rig));

            Item(vm, Parrilla, "width").Type("45");

            var blocked = WidthLabel + ": Confirma el valor con Enter o cancélalo con Escape";
            Assert.Equal(("Modificado", false, blocked, blocked), (vm.StatusText, vm.CanUpdate, vm.UpdateBlockedText, vm.InsertViewBlockedText));
            vm.RequestWrite();
            Assert.Empty(rig.Door.Writes);
        }

        [Fact]
        public void DiscardBringsTheLinkAndTheFieldBack()
        {
            var rig = Rig();
            var vm = rig.Edit(LinkedInTheDrawing(VarA), Widths(), ContextOf(rig));
            var item = Item(vm, Parrilla, "width");
            Remove(vm, Parrilla);

            vm.Discard();

            Assert.Same(item, Item(vm, Parrilla, "width"));
            Assert.Equal(("=A", "44 in", true), (item.Text, item.EffectiveText, item.IsLinked));
            Assert.Equal((44.0, "Limpio"), (Selected(vm, Parrilla)!.ParrillaFrente, vm.StatusText));
        }

        // ------------------------------------------------------------------ «Editar seguridad…»

        // A control: another thing is changed and the link stays. The other two change or take out what the link governs.
        [Theory]
        [InlineData("otra cosa", true)]
        [InlineData("la medida", false)]
        [InlineData("quitar", false)]
        public void TheSafetyDialogAppliesNothingWhenItChangesALink(string change, bool applied)
        {
            var rig = Rig();
            var vm = rig.Edit(LinkedInTheDrawing(VarA), Widths(), ContextOf(rig));
            IReadOnlyList<SelectiveSafetySelection> result = Array.Empty<SelectiveSafetySelection>();
            vm.SafetyEditor = draft =>
            {
                var copy = draft.CopySafety().ToList();
                copy[0].ParrillaFrontal = false;
                if (change == "la medida") copy[0].ParrillaFrente = 50.0;
                if (change == "quitar") copy.Clear();
                return result = copy;
            };

            vm.EditSafety();

            var parrilla = Selected(vm, Parrilla);
            Assert.NotNull(parrilla);
            Assert.Equal((44.0, !applied), (parrilla!.ParrillaFrente, parrilla.ParrillaFrontal));
            Assert.True(vm.Draft.IsLinked(Width));
            Assert.Equal((applied, !applied), (vm.IsDirty, vm.MessageIsError));
            if (!applied) Assert.Equal(vm.Draft.SafetyEditRefusal(result), vm.Message);
        }

        /// <summary>A text not confirmed in «Lo esencial» (as today) and in the panel.</summary>
        [Theory]
        [InlineData("rack")]
        [InlineData("panel")]
        public void WithALiveTextTheSafetyDialogDoesNotOpen(string where)
        {
            var rig = Rig();
            var vm = rig.Edit(Authored(Carrying(Parrilla)), Widths(), ContextOf(rig));
            var opened = 0;
            vm.SafetyEditor = draft =>
            {
                opened++;
                return draft.CopySafety();
            };
            var item = where == "rack" ? LinkableItem(vm, ToleranceKey) : Item(vm, Parrilla, "width");
            item.Type("5.5");

            vm.EditSafety();

            Assert.Equal((0, true), (opened, vm.MessageIsError));
            Assert.Equal("No se puede abrir «Editar seguridad…»: «" + item.Label + "» tiene un valor sin confirmar: confírmalo con Enter o cancélalo con Escape.", vm.Message);
            Assert.Equal("5.5", item.Text);
        }

        // ------------------------------------------------------------------ the rows of the catalogue, in the three systems of the panel

        // Every field of every family, as the panel of those systems has it: its type, its key, its label, what it shows and its note.
        private static string[] Fields(RackCadSafetyPanelViewModel panel)
        {
            var lines = new List<string>();
            static string Linked(SelectiveLinkedFieldItem linked) => "vinculable " + linked.Key + " · " + linked.Label + " · " + linked.Text + " " + linked.Unit + " · " + linked.Hint;
            foreach (var type in panel.Families)
            {
                panel.Pick(type);
                // I-74 Lote 23: the field of the variable of a list, or of a box, is under it; the one of the variant, under its list, first.
                if (panel.Inspector.Variant?.Variable is { } variant) lines.Add(type + " " + Linked(variant));
                lines.AddRange(panel.Inspector.Fields.SelectMany(field => new[] { field, ListVariables.Of(field) }).Where(field => field != null).Select(field => type + " " + field switch
                {
                    DynamicFieldItem number => "número " + number.Key + " · " + number.Label + " · " + number.Text + " " + number.Unit + " · " + number.Hint,
                    SelectiveChoiceItem list => "lista " + list.Key + " · " + list.Label + " · " + list.SelectedValue + " · " + list.Hint,
                    SelectiveLinkedFieldItem linked => Linked(linked),
                    RackCadSafetyCheckField box => "casilla " + box.Key,
                    RackCadSafetyTextField text => "texto " + text.Key + " · " + text.Label + " · " + text.Text,
                    _ => field!.GetType().Name,
                }));
            }

            return lines.ToArray();
        }

        /// <summary>
        /// The rows the window has by itself (Proposal V3 §2.1): in the Selectivo the saque of the tope, the width of the parrilla and the two measures of the desviador
        /// are linkable, each once, in the place of its literal and with its label, number and note; every other field is as it was.
        /// </summary>
        [Fact]
        public void TheRowsOfTheCatalogueTakeThePlaceOfTheirLiteralsInTheSelective()
        {
            var rig = new DraftRig();
            var context = ContextOf(rig);
            var drawn = Authored(Carrying(SelectiveSafetyDefaults.DesviadorType, Carrying(Parrilla, Carrying(Tope))));
            var vm = rig.Edit(drawn, Variables(Length(VarA, "A", 10.0)), context);

            Assert.Equal(new[]
            {
                "TOPE vinculable topeVariante · Variable de lista ·   · ", // I-74 Lote 07: the variable of the variant first, under its list
                "TOPE vinculable saque · Saque · 3 in · Cuánto sobresale el bloque. Mayor que cero.",
                "TOPE lista donde",
                "TOPE vinculable tope:donde · Variable de lista ·   · ", // I-74 Lote 18: where the tope goes, and the side of the desviador
                "TOPE casilla frontal",
                "TOPE vinculable topeFrontal · Variable Sí/No · No  · ", // I-74 Lote 06: each box of a family with its variable after it (under it, Lote 23)
                "PARRILLA vinculable parrillaVariante · Variable de lista ·   · ",
                "PARRILLA casilla frontal",
                "PARRILLA vinculable parrillaFrontal · Variable Sí/No · Sí  · ",
                "PARRILLA casilla lateral",
                "PARRILLA vinculable parrillaLateral · Variable Sí/No · Sí  · ",
                "PARRILLA vinculable width · Ancho de cada parrilla · 40 in · Vacío = el ancho de la tarima.",
                "PARRILLA vinculable count · Cantidad por nivel ·   · Vacía = las que quepan.", // I-74 Lote 08 (ADR-0060)
                "DESVIADOR vinculable desviadorVariante · Variable de lista ·   · ",
                "DESVIADOR lista side",
                "DESVIADOR vinculable desviador:side · Variable de lista ·   · ",
                "DESVIADOR vinculable length · Longitud · 18 in · Entero par mayor de 8.",
                "DESVIADOR vinculable first · Primer nivel sobre el primer troquel · 18 in · Entero par mayor de 8. N1 existe aunque no haya larguero a piso.",
                "DESVIADOR lista linkPost", // I-74 Lote 18: the desviador of each level of the post picked
                "DESVIADOR vinculable s:desviador:P1 · N1 · Desviador en P1 · N1 · Sí  · ",
                "DESVIADOR vinculable s:desviador:P1 · N2 · Desviador en P1 · N2 · Sí  · ",
                "DESVIADOR vinculable s:desviador:P1 · N3 · Desviador en P1 · N3 · Sí  · ",
            }, Fields(vm.SafetyPanel).Select(line => line.Contains(" vinculable ", StringComparison.Ordinal) ? line : line.Split(" · ")[0]));

            // The same four with a variable: what the draft draws, and what is written.
            foreach (var (type, key) in new[] { (Tope, "saque"), (Parrilla, "width"), (SelectiveSafetyDefaults.DesviadorType, "length"), (SelectiveSafetyDefaults.DesviadorType, "first") })
            {
                Enter(Item(vm, type, key), "=A");
            }

            var desviador = Selected(vm, SelectiveSafetyDefaults.DesviadorType)!;
            Assert.Equal((10.0, 10.0, 10.0), (Selected(vm, Tope)!.TopeSaque, desviador.DesviadorLongitud, desviador.DesviadorPrimerNivelAltura));
            Assert.Equal(10.0, Selected(vm, Parrilla)!.ParrillaFrente);
            vm.RequestWrite();
            var document = Store.Deserialize(RackCadLinkedInsertionTests.Apply(rig, drawn, Variables(Length(VarA, "A", 10.0)), context))!;
            Assert.Equal(
                new[]
                {
                    "selective.safety.desviadorLongitud", "selective.safety.desviadorPrimerNivel", "selective.safety.parrillaAncho", "selective.safety.topeSaque",
                },
                document.PropertyValues.Where(entry => entry.Value.VariableId == VarA).Select(entry => entry.Key).OrderBy(token => token, StringComparer.Ordinal));
        }

        [Theory]
        [InlineData(false,
            "BOTA lista side · Lado general · B · Lo toma cada poste que no tenga la suya.",
            "LATERAL texto how · Cómo se reparte · Regla de los extremos: en P1 (salida) y en P2 (entrada). Se recalcula al añadir o quitar frentes.",
            "DESVIADOR lista side · Lado · B · En qué extremo va.",
            "DESVIADOR número length · Longitud · 18 in · Entero par mayor de 8.",
            "DESVIADOR número first · Primer nivel sobre el primer troquel · 18 in · Entero par mayor de 8. N1 existe aunque no haya larguero a piso.")]
        [InlineData(true,
            "BOTA lista generalA · Ubicación general · E · Automática: el pasillo de este lado. La toma cada poste que no tenga la suya.",
            "LATERAL texto how · Cómo se reparte · Regla de los extremos: en P1 y en P2, con la guía en lados opuestos. Se recalcula al añadir o quitar frentes.",
            "DESVIADOR número length · Longitud · 18 in · Entero par mayor de 8.",
            "DESVIADOR número first · Primer nivel sobre el primer troquel · 18 in · Entero par mayor de 8. N1 existe aunque no haya larguero a piso.")]
        public void DynamicAndPushBackKeepTheirLiteralFields(bool pushBack, params string[] fields)
        {
            var catalog = UiSupport.LoadCatalogSafe();
            var panel = pushBack
                ? new PushBackEditorViewModel(PushBackDraftEditor.CreateNew(catalog), "PB", isNewRack: true).SafetyPanel
                : new DynamicEditorViewModel(DynamicDraftEditor.CreateNew(catalog), "DIN", isNewRack: true).SafetyPanel;

            Assert.Equal(fields, Fields(panel));
        }
    }
}
