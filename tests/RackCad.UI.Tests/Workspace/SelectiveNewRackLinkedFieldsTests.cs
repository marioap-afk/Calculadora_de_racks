#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 03, G2 (Proposal V3 §§4.1, 4.2, 8.3): the linkable fields in a rack that is not in the drawing yet (a new one, and a copy of
    /// «Duplicar»), the field of a row the window draws with no code of its own, when «Volver a abrir» is offered and why it waits, and the
    /// notice of the heights a change by hand moves, which the bar says and which never stops the change (CD-L03-O2, CD-L03-82).
    /// </summary>
    public class SelectiveNewRackLinkedFieldsTests
    {
        private const string LinkLater = " Se vincula una vez insertado el rack.";
        private const string VarHigh = "3f6c1a20-5b7e-4c1d-9a2e-0c4b8d7e1f0d";
        private const string DepthToken = "selective.palletDepth";
        private const string RiseToken = "selective.floorBeamRise";

        private static readonly string[] Keys = { ToleranceKey, ClearanceKey, PeralteKey };

        // A, B and «Holgura estándar», and «Alta», which lifts every level.
        private static ProjectVariablesReadResult Register() => Variables(Length(VarId, "Holgura estándar", 10.0), Length(VarA, "A", 3.0), Length(VarB, "B", 4.0), Length(VarHigh, "Alta", 30.0));

        // A new rack as the window makes it: its document travels with the draft, and the read of the door gives the options and the names.
        private static SelectiveEditorViewModel NewRack(SelectivePalletDesign? design = null, SelectiveLinkedContext? context = null, Func<SelectiveDesignRead, SelectiveDesignRead>? read = null)
        {
            context ??= SelectiveLinkedContext.Of(UiSupport.LoadCatalogSafe());
            var carrier = SelectivePalletDesignDocument.From(design ?? Structure(), RackId, null);
            var linked = RackDoorRules.AnswerForSelectiveOpen(1, RackId, RackEmbedDocument.KindSelective, Store.Serialize(carrier), Register(), context);
            Assert.True(linked.Opens, linked.Reason);
            if (read != null) linked = read(linked);
            var draft = new SelectiveDraftEditor(context);
            draft.SetCarrier(carrier);
            Assert.True(draft.LoadFrom(linked.EffectiveDesign()!, linked.LinkedPropertyStates, null, linked.LinkedVariableNames), draft.LastError);
            return SelectiveEditorViewModel.ForNewRack(draft, RackId, _ => { }, linked: linked);
        }

        private static SelectivePalletDesign WithCabecera(SelectivePalletDesign design)
        {
            // The custom cabecera of P2 ends at its top level: any change that lifts that level leaves it low.
            var system = SelectiveEditor(design).Draft.System!;
            foreach (var cabecera in new RackFrameConfiguration?[] { null, Custom(system.Bays.SelectMany(bay => bay.Levels).Max(level => level.Y)), null }) design.PostCabeceras.Add(cabecera!);
            return design;
        }

        // ------------------------------------------------------------------ the three fields of today

        [Fact]
        public void ANewRackWithAReadOffersItsLinkableFields()
        {
            var vm = NewRack();

            foreach (var key in Keys)
            {
                var item = LinkableItem(vm, key);
                Assert.Equal(new[] { "A", "Alta", "B", "Holgura estándar" }, item.Options.Select(option => option.Name).OrderBy(name => name, StringComparer.Ordinal));
                Assert.False(item.IsReadOnly);
                Enter(item, "=A");
                Assert.Equal(3.0, ValueOf(vm, key));
                Assert.Equal("Variable de proyecto «A»", item.SourceText);
                Assert.True(LinkedState(vm, key).IsReference);
            }

            // The read is no confirmation: «Descartar» goes back to the rack as it was born, literal.
            Assert.True(vm.IsDirty);
            vm.Discard();
            Assert.False(vm.IsDirty);
            Assert.All(Keys, key => Assert.False(LinkableItem(vm, key).IsLinked));
            Assert.Equal((4.0, 6.0, 3.0), (ValueOf(vm, ToleranceKey), ValueOf(vm, ClearanceKey), ValueOf(vm, PeralteKey)));
        }

        [Fact]
        public void WithoutAReadTheFieldsAreLiteralWithTheirHint()
        {
            var draft = new SelectiveDraftEditor(UiSupport.LoadCatalogSafe());
            Assert.True(draft.LoadFrom(Structure(), null, null), draft.LastError);
            var vm = SelectiveEditorViewModel.ForNewRack(draft, RackId);

            foreach (var field in new[] { LiteralHolgura(vm, ToleranceKey), LiteralHolgura(vm, ClearanceKey), LiteralPeralte(vm) })
            {
                Assert.EndsWith(LinkLater, field.Hint, StringComparison.Ordinal);
                Write(field, "3.5");
                Assert.Equal(string.Empty, field.Error);
                Assert.Equal(3.5, ValueOf(vm, field.Key));
                Write(field, "-1");
                Assert.Equal(field.Key == PeralteKey ? SelectiveDraftEditor.InvalidAllPostsPeralteText : TitleOf(field.Key) + ": debe ser un número mayor o igual que cero.", field.Error);
            }
        }

        // ------------------------------------------------------------------ the heights

        [Theory]
        [InlineData("nivel")]
        [InlineData("peralte")]
        [InlineData("vínculo")]
        [InlineData("restaurar")]
        public void AHandChangeThatMovesHeightsSaysItInTheBar(string change)
        {
            var design = Structure();
            if (change == "restaurar") design.Bays[0].Levels[0].ClearOverride = design.Bays[0].Levels[1].ClearOverride = 30.0;
            WithCabecera(design);

            // The link, in a rack of the drawing: the notice is of both (CD-L03-O2).
            var vm = change == "vínculo" ? Linkable(design, Register()) : NewRack(design);
            vm.DrawPallets = true;
            Assert.DoesNotContain("Cabeceras ", vm.Message); // a change that moves no height says nothing

            switch (change)
            {
                case "nivel":
                    Write(Field(vm.Essentials, "rLevels"), "5");
                    break;
                case "peralte":
                    var peralte = Choice(vm.Essentials, "rPeralte");
                    peralte.SelectedValue = peralte.Options.Last(option => option.Value != ListVariable.Value).Value; // not «Variable…» (I-74 Lote 23)
                    break;
                case "vínculo":
                    Enter(LinkableItem(vm, ClearanceKey), "=Alta");
                    break;
                default:
                    vm.OpenRestore();
                    vm.RestoreBoxes.Single(box => box.Box == SelectiveLayoutRestoreBox.CustomCabecera).IsChecked = false;
                    vm.ConfirmRestore();
                    break;
            }

            Assert.True(vm.IsDirty); // the notice stops nothing
            Assert.False(vm.MessageIsError);
            Assert.Contains("Cabeceras ", vm.Message);
            Assert.Contains("F1, Poste 2 (", vm.Message);
            if (change == "restaurar") Assert.StartsWith("Layout restaurado en el borrador: ", vm.Message, StringComparison.Ordinal);

            vm.DrawPallets = false;
            Assert.DoesNotContain("Cabeceras ", vm.Message); // said once, with the change that did it
        }

        [Fact]
        public void WritingACabeceraByHandKeepsItsOwnNoticeOnce()
        {
            var vm = SelectiveEditor(Structure());
            vm.EditCabecera(0, 0);
            var cabecera = vm.EmbeddedCabecera!;
            Write(Field(cabecera.Essentials, "alto"), "60");
            cabecera.Apply();
            cabecera.ConfirmHeight(true);

            Assert.True(vm.Draft.HasCustomCabecera(0, 0));
            Assert.Equal("Cabecera de P1 aplicada al borrador de Selectivo A, que queda «Modificado». El dibujo cambia con «Actualizar».", vm.Message);
        }

        // ------------------------------------------------------------------ the copy, and a draft that is clean again

        [Fact]
        public void ACopyTakesTheStatesOverALiteralBase()
        {
            var vm = NewRack();
            var copied = Structure();
            copied.VerticalClearance = 4.0;
            var states = new Dictionary<PropertyId, LinkedPropertyEditState> { [Clearance] = LinkedPropertyEditState.Reference(6.0, VariableId.Parse(VarB)) };
            var names = new Dictionary<PropertyId, string> { [Clearance] = "B" };

            Assert.True(vm.TakeDesignAsEdit(copied, states, "Copia", names));

            Assert.True(vm.Draft.IsLinked(Clearance), "La copia no toma el vínculo de su original.");
            Assert.Contains("«B»", vm.Draft.LinkedReadOnlyReason(Clearance));
            Assert.Equal("Copia", vm.Name);
            var item = LinkableItem(vm, ClearanceKey);
            Assert.Equal(("Variable de proyecto «B»", "4 in"), (item.SourceText, item.EffectiveText));
            Assert.Equal(states[Clearance], LinkedState(vm, ClearanceKey));
            Assert.True(vm.IsDirty); // born «Modificado»

            vm.Discard();
            Assert.False(vm.IsDirty);
            Assert.False(LinkableItem(vm, ClearanceKey).IsLinked);
            Assert.Equal(6.0, ValueOf(vm, ClearanceKey));
        }

        [Fact]
        public void LinkingAndUnlinkingLeavesTheDraftClean()
        {
            var vm = NewRack();
            foreach (var (key, variable) in new[] { (PeralteKey, "=A"), (ToleranceKey, "=B") }) // each one holds what the rack already has
            {
                var item = LinkableItem(vm, key);
                Enter(item, variable);
                Assert.True(vm.IsDirty);
                Assert.True(item.Unlink(), item.Error);
                Assert.False(vm.IsDirty, "«" + TitleOf(key) + "» vuelve a ser el número que era y el borrador sigue «Modificado».");
            }
        }

        // ------------------------------------------------------------------ «Volver a abrir»

        [Theory]
        [InlineData(true, "No está entre las variables que había al abrir este borrador. Si la acabas de crear, pulsa Esc y después «Volver a abrir». Si no, elige una de la lista.")]
        [InlineData(false, "La fórmula nombra una variable que no existe: elige una de la lista.")]
        public void AVariableJustCreatedIsExplained(bool isNew, string text)
        {
            var vm = isNew ? NewRack() : Linkable(register: Register());
            var item = LinkableItem(vm, ToleranceKey);
            Assert.False(vm.OffersReopen);

            item.Type("=Nueva");
            Assert.False(item.CommitByEnter());

            Assert.Equal(text, item.Error);
            Assert.Equal(isNew, vm.OffersReopen);
        }

        [Theory]
        [InlineData("texto")]
        [InlineData("tramos")]
        [InlineData("cabecera")]
        [InlineData("diseño")]
        public void ReopeningSaysWhyItCannot(string what)
        {
            var vm = NewRack();
            Assert.Null(vm.ReopenBlockedText());
            string expected;
            switch (what)
            {
                case "texto":
                    var item = LinkableItem(vm, ClearanceKey);
                    item.Type("=A");
                    expected = item.PendingText!;
                    break;
                case "tramos":
                    vm.SelectFront(1);
                    vm.StartSegments();
                    vm.SegmentRows[0].LengthText = "20";
                    Assert.True(vm.HasPendingSegments);
                    expected = "Aplica los tramos con «Aplicar tramos» o descártalos antes de escribir.";
                    break;
                case "cabecera":
                    vm.EditCabecera(0, 1);
                    Choice(vm.EmbeddedCabecera!.PanelFields, "pArr").SelectedValue = BracingPattern.XBracing.ToString();
                    expected = "Aplica al borrador los cambios de la cabecera que tienes abierta, o ciérrala sin ellos, antes de volver a abrir.";
                    break;
                default:
                    vm = SelectiveEditorViewModel.ForNewRack(new SelectiveDraftEditor(UiSupport.LoadCatalogSafe()), RackId);
                    Assert.Null(vm.Draft.Design);
                    expected = "No hay un borrador válido que escribir.";
                    break;
            }

            Assert.Equal(expected, vm.ReopenBlockedText() ?? "(nada)");
        }

        [Fact]
        public void TheOfferStaysAfterTheTextIsWithdrawn()
        {
            var vm = NewRack();
            var raised = 0;
            vm.PropertyChanged += (_, e) => raised += e.PropertyName == nameof(SelectiveEditorViewModel.OffersReopen) ? 1 : 0;
            var item = LinkableItem(vm, PeralteKey);
            item.Type("=Nueva");
            Assert.False(item.CommitByEnter());

            item.Cancel();

            Assert.Equal(string.Empty, item.Error);
            Assert.False(vm.IsDirty);
            Assert.True(vm.OffersReopen, "Al retirar el texto se retiró la oferta de «Volver a abrir».");
            Assert.True(raised > 0);

            // A refusal of the door offers it only when the draft is the older one.
            var other = NewRack();
            other.WriteRefused(new RackDesignWritten(1, RackId, false, "Otra razón.", null));
            Assert.Equal((false, "Otra razón.", true), (other.OffersReopen, other.Message, other.MessageIsError));
            other.WriteRefused(new RackDesignWritten(1, RackId, false, "Ahora vale 3.5 in.", null) { StaleDraft = true });
            Assert.Equal((true, "Ahora vale 3.5 in."), (other.OffersReopen, other.Message));
        }

        [Fact]
        public void ARackPlacedWithAnOlderValueIsNotClean()
        {
            const string Older = "AutoCAD colocó el rack con la holgura vertical de 3 in; la variable vale ahora 3.5 in.";
            var vm = NewRack();
            vm.OfferReopen();

            vm.MarkInserted(null, null, Older);

            Assert.Equal((Older, true), (vm.Message, vm.MessageIsError));
            Assert.False(vm.IsNewRack);
            Assert.True(vm.IsDirty);
            Assert.False(vm.OffersReopen); // it is in the drawing already (CD-L03-91)
            vm.OfferReopen();
            Assert.False(vm.OffersReopen);
        }

        // ------------------------------------------------------------------ a field of the catalogue that nobody wrote here

        [Fact]
        public void AFieldOfTheContextTakesItsPlaceOrTheDefaultGroup()
        {
            SelectiveLinkedPropertyDescriptor Row(string token, SelectiveLinkedField? field, SelectiveLinkedTarget target, LinkedPropertyDomain domain)
                => new SelectiveLinkedPropertyDescriptor(PropertyId.Parse(token), VariableType.Length, domain, target, field: field);
            var depth = Row(DepthToken, new SelectiveLinkedField(PropertyId.Parse(DepthToken), "depth", "Profundidad", "in", "De la tarima.", 1),
                new SelectiveLinkedTarget.Rack(a => a.PalletDepth, (a, v) => a.PalletDepth = v, d => d.PalletDepth, (d, v) => d.PalletDepth = v), LinkedPropertyDomain.Positive);
            var rise = Row(RiseToken, new SelectiveLinkedField(PropertyId.Parse(RiseToken), "floorRise", null!, "in", "Del larguero a piso.", 50),
                new SelectiveLinkedTarget.Rack(a => a.FloorBeamRise, (a, v) => a.FloorBeamRise = v, d => d.FloorBeamRise, (d, v) => d.FloorBeamRise = v), LinkedPropertyDomain.NonNegative);
            Assert.True(LinkedPropertyDescriptorSet.TryCreate(SelectiveLinkedProperties.All.Ordered().Append(depth).Append(rise), out var rows, out var error), error);
            var context = new SelectiveLinkedContext(rows, UiSupport.LoadCatalogSafe());
            var usable = UsableProjectVariablesRegistry.Accredit(Register()).Registry;
            SelectiveDesignRead WithOptions(SelectiveDesignRead read)
            {
                var options = new Dictionary<PropertyId, LinkedPropertyOptionsResult>(read.LinkedOptions!);
                foreach (var row in new[] { depth, rise })
                {
                    var authoring = LinkedPropertyAuthoringContext.For(row, usable);
                    options[row.PropertyId] = LinkedPropertyOptionsResult.Usable(authoring.DirectSelectionOptions(), authoring);
                }

                return read with { LinkedOptions = options };
            }

            var vm = NewRack(context: context, read: WithOptions);

            // In the place of the field it replaces, with its short label; the row with no place, in the default group, at the end, with its token.
            string[] KeysOf(SelectiveFieldGroup group) => group.Fields.Select(f => f is SelectiveLinkedFieldItem item ? item.Key + "*" : f is DynamicFieldItem field ? field.Key : "lista").ToArray();
            Assert.Equal(new[] { "rWidth", "rHeight", "depth*", "cabecera" }, KeysOf(vm.EssentialGroups.Single(group => group.Title == "Tarima")));
            Assert.Equal(new[] { "floorRise*" }, KeysOf(vm.EssentialGroups[vm.EssentialGroups.Count - 1]));
            var placed = vm.Essentials.OfType<SelectiveLinkedFieldItem>().ToDictionary(item => item.Key);
            Assert.Equal(("Profundidad", RiseToken), (placed["depth"].Label, placed["floorRise"].Label));

            // It edits its row, in its domain.
            Enter(placed["depth"], "42");
            Assert.Equal(42.0, vm.Draft.Design!.PalletDepth);
            placed["depth"].Type("0");
            Assert.False(placed["depth"].CommitByEnter());
            Assert.Contains("mayor que cero", placed["depth"].Error);
            placed["depth"].Cancel();
            Enter(placed["floorRise"], "=A");
            Assert.Equal(3.0, vm.Draft.Design!.FloorBeamRise);

            // With no options, the literal field of the same row, with the same domain.
            var literal = NewRack(context: context, read: read => read with { LinkedOptions = null });
            var field = Field(literal.Essentials, "depth");
            Assert.Equal(("Profundidad", "De la tarima." + LinkLater), (field.Label, field.Hint));
            Write(field, "0");
            Assert.Contains("mayor que cero", field.Error);
            Write(field, "42");
            Assert.Equal(42.0, literal.Draft.Design!.PalletDepth);
        }
    }
}
