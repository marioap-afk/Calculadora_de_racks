#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 17 (ADR-0064): the fields of a Push Back in the editor of the window, governed by a variable. Each side has its own link (Q-2):
    /// what the selector of «Matriz» writes is what is linked. With the variables or without them, a number typed by hand does what it always did.
    /// </summary>
    public sealed class PushBackLinkFieldsTests
    {
        private static string Id(int n) => "7b2e1d4f-3c5a-4f9b-8d2e-1a4c6e8b2e0" + n;

        private static ProjectVariableDocument Variable(int n, string name, VariableType type, double? value, string? text = null) => new ProjectVariableDocument
        {
            VariableId = Id(n), Name = name, Type = type.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = text == null ? "literal" : "choice", Value = value, Text = text },
        };

        /// <summary>X (50 in), N (3), PESO (1500), SI, and the lists of the post, the dimensions, the beds and the tope.</summary>
        internal static ProjectVariablesReadResult Register(double x = 50.0, double n = 3.0, double weight = 1500.0, bool yes = true, string beds = nameof(PushBackCellBeds.SoloA),
            string type = "StructuralBolted")
        {
            var catalog = UiSupport.LoadCatalogSafe();
            return Variables(Variable(1, "X", VariableType.Length, x), Variable(2, "N", VariableType.Number, n), Variable(3, "PESO", VariableType.Number, weight),
                Variable(4, "SI", VariableType.Boolean, SelectiveYesNoProperties.Of(yes)), Variable(5, "COTAS", VariableType.ChoiceDimensions, null, "Detailed"),
                Variable(6, "POSTE", VariableType.ChoicePost, null, catalog.PostProfiles[0].Id.Trim()), Variable(7, "CAMAS", VariableType.ChoiceBeds, null, beds),
                Variable(8, "TOPE", VariableType.ChoiceTopeVariant, null, SelectiveChoiceOffers.Options(VariableType.ChoiceTopeVariant, catalog)[0].Text),
                Variable(9, "TIPO", VariableType.ChoiceHeaderType, null, type)); // I-74 Lote 18
        }

        /// <summary>Two fronts of 3 levels; with side B, the two sides the same.</summary>
        internal static PushBackDraftEditor Draft(bool twoWay = false, int fronts = 2, int levels = 3)
        {
            var draft = PushBackDraftEditor.CreateNew(UiSupport.LoadCatalogSafe());
            draft.SetSlotCount(fronts);
            draft.SetLevels(Enumerable.Range(0, fronts), levels);
            if (twoWay) draft.PutTwoWay(true);
            Assert.True(draft.Recompose(), draft.LastError);
            draft.LoadFrom(new RackProjectStore().Deserialize(Json(draft))!.PushBackDesign, "PB 1");
            return draft;
        }

        internal static string Json(PushBackDraftEditor draft) => new RackProjectStore().Serialize(RackProject.ForPushBack(draft.Design));

        internal static PushBackEditorViewModel Editor(bool twoWay = false, bool linkable = true)
            => new PushBackEditorViewModel(Draft(twoWay), "PB-1", _ => { }, linked: linkable ? LinkedPropertyOptions.ForPushBack(Register(), out _) : null);

        private static IEnumerable<DynamicFieldItem> All(PushBackEditorViewModel vm) => vm.Essentials.Concat(vm.TwoWayFields).Concat(vm.CellFields).Concat(vm.DepthFields)
            .Concat(vm.BeamFields).Concat(vm.FrontFields).Concat(vm.PostFields).Concat(vm.AdvancedFields).Concat(vm.TopeFields).Concat(vm.StructureRows.Select(row => row.Override))
            .Concat(new[] { vm.BlankLink, vm.DrawPalletLink, vm.TopeLink, vm.TwoWayLink, vm.CentralSeparatorLink,
                vm.NumberFrontsLink, vm.NumberLevelsLink, vm.DrawRackNameLink, vm.DimensionsFrontalLink, vm.DimensionsLateralLink, vm.DimensionsPlantaLink,
                vm.DerivedPostReinforcedLink }.Where(field => field != null));

        internal static DynamicFieldItem Plain(PushBackEditorViewModel vm, string key) => Assert.Single(All(vm), field => field.Key == key);

        // I-74 Lote 23: the lists have the field of their variable under them.
        internal static IEnumerable<object> Lists(PushBackEditorViewModel vm)
            => vm.BeamChoices.Concat(vm.BedsChoices).Concat(vm.TopeChoices).Concat(vm.PostChoices).Concat(vm.HeaderChoices);

        internal static SelectiveLinkedFieldItem Element(PushBackEditorViewModel vm, string key)
            => ListVariables.Find(Lists(vm), key) ?? Assert.IsType<SelectiveElementFieldItem>(Plain(vm, key)).Linked;

        internal static string[] Linked(PushBackEditorViewModel vm) => vm.Draft.Design.ValueLinks.Keys.OrderBy(token => token, StringComparer.Ordinal).ToArray();

        private static string Refused(SelectiveLinkedFieldItem item, string text)
        {
            item.Type(text);
            Assert.False(item.CommitByEnter());
            var error = item.Error;
            Assert.False(string.IsNullOrWhiteSpace(error));
            item.Cancel();
            return error;
        }

        private static void Choose(PushBackEditorViewModel vm, string key, string value)
            => vm.BeamChoices.Concat(vm.BedsChoices).Concat(vm.TopeChoices).Concat(vm.PostChoices).Concat(vm.HeaderChoices).Single(choice => choice.Key == key).SelectedValue = value;

        private static SelectiveChoiceItem List(PushBackEditorViewModel vm, string key)
            => vm.BeamChoices.Concat(vm.BedsChoices).Concat(vm.TopeChoices).Concat(vm.PostChoices).Concat(vm.HeaderChoices).Single(choice => choice.Key == key);

        // ------------------------------------------------------------------ which fields

        [Fact]
        public void WithTheVariablesEveryFieldIsLinkable()
        {
            var plain = Editor(twoWay: true, linkable: false);
            Assert.DoesNotContain(All(plain), field => field is SelectiveElementFieldItem);
            Assert.Null(plain.BlankLink);

            var one = Editor();
            Assert.All(All(one), field => Assert.IsType<SelectiveElementFieldItem>(field));
            Assert.Equal((null, null), (ListVariables.Find(Lists(one), "cBedsLink"), one.CentralSeparatorLink)); // they are of a rack of two ways
            Assert.Equal(All(one).Count(), All(one).Select(field => field.Key).Distinct().Count());

            var two = Editor(twoWay: true);
            Assert.All(All(two), field => Assert.IsType<SelectiveElementFieldItem>(field));
            foreach (var key in new[] { "gap", "strA", "strB", "cBedsLink", "kCentralSeparator", "topeTypeLinkA", "topeTypeLinkB", "topeSaqueA", "topeSaqueB" }) Element(two, key);
            foreach (var vm in new[] { one, two })
            {
                Assert.Equal("Limpio", vm.StatusText);
                Assert.All(All(vm).OfType<SelectiveElementFieldItem>(), field => Assert.False(field.Linked.ShowsSource));
            }
        }

        /// <summary>What a field shows, and a number typed in it, are the ones of always, in one way and in two.</summary>
        [Theory]
        [InlineData("depth", "50")]
        [InlineData("depth", "50,5")] // decimal comma, as the other fields of the editor
        [InlineData("front", "44")]
        [InlineData("height", "66")]
        [InlineData("weight", "1200")]
        [InlineData("fronts", "4")]
        [InlineData("fronts", "1")]
        [InlineData("positions", "2")]
        [InlineData("levels", "4")]
        [InlineData("levels", "1")]
        [InlineData("deep", "4")]
        [InlineData("first", "9")]
        [InlineData("clear", "7")]
        [InlineData("clear", "0")]
        [InlineData("tolerance", "3")]
        [InlineData("peralte", "3")]
        [InlineData("peralte", "0")]
        [InlineData("scale", "1,5")]
        [InlineData("manual", "300")]
        [InlineData("derived", "200")]
        [InlineData("reinforcement", "60")]
        [InlineData("sepCount", "3")]
        [InlineData("sepSpacing", "40")]
        [InlineData("cFront", "44")]
        [InlineData("cHeight", "62")]
        [InlineData("cWeight", "900")]
        [InlineData("cClear", "7")]
        [InlineData("cFondo", "4")]
        [InlineData("cLength", "120")]
        [InlineData("fPositions", "2")]
        [InlineData("fLevels", "1")]
        [InlineData("fDeep", "4")]
        [InlineData("fFirst", "9")]
        [InlineData("topeSaqueA", "5")]
        public void ANumberByHandDoesWhatItAlwaysDid(string key, string text)
        {
            foreach (var twoWay in new[] { false, true })
            {
                var always = Editor(twoWay, linkable: false);
                var now = Editor(twoWay);
                foreach (var vm in new[] { always, now }) vm.ClickCell(0, 2, control: false, shift: false);
                Assert.Equal((Plain(always, key).Text, Plain(always, key).Hint), (Plain(now, key).Text, Plain(now, key).Hint));

                Write(Plain(always, key), text);
                Write(Plain(now, key), text);

                Assert.Equal(always.IsDirty, now.IsDirty);
                Assert.Equal(Json(always.Draft), Json(now.Draft));
                Assert.Equal((always.Message, Plain(always, key).Error), (now.Message, Plain(now, key).Error));
                Assert.Empty(Linked(now));
            }
        }

        /// <summary>An optional field: emptied by hand or unlinked, it is computed again, as before it had a number (ADR-0064, Q-3).</summary>
        [Theory]
        [InlineData("manual", "300", "=X*6", "pushback.manualHeight")]
        [InlineData("derived", "200", "=X*4", "pushback.derivedHeight")]
        [InlineData("reinforcement", "60", "=X", "pushback.reinforcement")]
        [InlineData("sepCount", "3", "=N", "pushback.separatorCount")]
        [InlineData("sepSpacing", "40", "=X", "pushback.separatorSpacing")]
        [InlineData("cLength", "120", "=X*2", "pushback.cell.beamLength@1.1.3")]
        [InlineData("cFondo", "4", "=N+1", "pushback.cell.fondo@1.1.3")]
        public void AnOptionalFieldGoesBackToAutomatic(string key, string number, string formula, string token)
        {
            var vm = Editor();
            vm.ClickCell(0, 2, control: false, shift: false);
            var before = Json(vm.Draft);
            Assert.Equal(string.Empty, Plain(vm, key).Text);

            Write(Plain(vm, key), number);
            Assert.NotEqual(before, Json(vm.Draft));
            Write(Plain(vm, key), string.Empty);
            Assert.Equal(before, Json(vm.Draft));

            Enter(Element(vm, key), formula);
            Assert.Equal(new[] { token }, Linked(vm));
            Assert.True(Element(vm, key).Unlink(), Element(vm, key).Error);
            Assert.Equal(before, Json(vm.Draft));
            Assert.Equal(string.Empty, Plain(vm, key).Text);
        }

        /// <summary>«Ajuste manual» of the structure of a side: its variable writes what a number by hand writes, and unlinked it is the proposal again.</summary>
        [Fact]
        public void TheStructureOfASideIsGovernedInItsRow()
        {
            PushBackEditorViewModel After(bool linkable, params string[] texts)
            {
                var vm = Editor(twoWay: true, linkable);
                foreach (var text in texts) Write(Plain(vm, "strB"), text);
                Assert.Equal(string.Empty, Plain(vm, "strB").Error ?? string.Empty);
                return vm;
            }

            Assert.Equal(Json(After(false, "9").Draft), Json(After(true, "9").Draft));
            Assert.Equal(Json(After(false, "9", "").Draft), Json(After(true, "9", "").Draft));

            var linked = After(true, "=N*3");
            Assert.Equal(new[] { "pushback.side.structure@2" }, Linked(linked));
            Assert.Equal((null, 9), (linked.Draft.Composite.StructureOverride(PushBackSide.A), linked.Draft.Composite.StructureOverride(PushBackSide.B)));
            Assert.Equal("9 posiciones", linked.StructureRows[1].Effective);
            var row = linked.StructureRows[1];
            Assert.True(Element(linked, "strB").Unlink());
            Assert.Null(linked.Draft.Composite.StructureOverride(PushBackSide.B));
            Assert.Same(row, linked.StructureRows[1]); // the row of the table is the same one: what is being typed in it is not lost
        }

        /// <summary>A number the field never took is still refused, by hand, whether a variable governed the field or not; and its link stays.</summary>
        [Theory]
        [InlineData("fronts", "=N", "2,5", "0", "-1")]
        [InlineData("levels", "=N", "2.5", "0", "-1")]
        [InlineData("fLevels", "=N", "2.5", "0")]
        [InlineData("deep", "=N", "2.5", "1", "0")]
        [InlineData("depth", "=X", "0", "-1")]
        [InlineData("weight", "=PESO", "-1")]
        [InlineData("clear", "=X/10", "-1")]
        [InlineData("tolerance", "=X/10", "0", "-1")]
        [InlineData("scale", "=N", "0", "-1")]
        public void ANumberTheFieldNeverTookIsStillRefusedAndTheLinkStays(string key, string link, params string[] texts)
        {
            foreach (var linked in new[] { false, true })
            {
                var vm = Editor();
                vm.ClickCell(0, 0, control: false, shift: false);
                if (linked) Write(Plain(vm, key), link);
                var before = (Json(vm.Draft), string.Join(",", Linked(vm)), vm.Draft.SlotCount);
                Assert.Equal(linked, Linked(vm).Length > 0);
                foreach (var text in texts) Refused(Element(vm, key), text);
                Assert.Equal(before, (Json(vm.Draft), string.Join(",", Linked(vm)), vm.Draft.SlotCount));
            }
        }

        // ------------------------------------------------------------------ a variable, and the sides

        [Theory]
        [InlineData("depth", "=X", 50.0, "pushback.palletDepth")]
        [InlineData("fronts", "=N", 3.0, "pushback.fronts")]
        [InlineData("tolerance", "=X/10", 5.0, "pushback.tolerance")]
        [InlineData("gap", "=X/5", 10.0, "pushback.gap")]
        [InlineData("peralte", "=X/10", 5.0, "pushback.postPeralte")]
        [InlineData("scale", "=N", 3.0, "pushback.textScale")]
        [InlineData("levels", "=N+1", 4.0, "pushback.front.levels@1.1,pushback.front.levels@1.2,pushback.front.levels@2.1,pushback.front.levels@2.2")]
        [InlineData("positions", "=N", 3.0, "pushback.front.lanes@1.1,pushback.front.lanes@1.2,pushback.front.lanes@2.1,pushback.front.lanes@2.2")]
        [InlineData("deep", "=N+1", 4.0, "pushback.front.palletsDeep@1.1,pushback.front.palletsDeep@1.2,pushback.front.palletsDeep@2.1,pushback.front.palletsDeep@2.2")]
        [InlineData("first", "=X/5", 10.0, "pushback.front.firstLevel@1.1,pushback.front.firstLevel@1.2,pushback.front.firstLevel@2.1,pushback.front.firstLevel@2.2")]
        [InlineData("topeSaqueB", "=X/10", 5.0, "pushback.side.topeSaque@2")]
        public void EachFieldOfTheRackTakesItsVariableInItsSides(string key, string text, double value, string tokens)
        {
            var vm = Editor(twoWay: true);

            Enter(Element(vm, key), text);

            Assert.Equal(tokens.Split(','), Linked(vm));
            Assert.All(tokens.Split(','), token => Assert.Equal(value, vm.Draft.ValueOf(PropertyId.Parse(token))));
            Assert.True(vm.CanUpdate, vm.UpdateBlockedText);
            Assert.True(Element(vm, key).ShowsSource);

            // «Desvincular» leaves the number it has.
            Assert.True(Element(vm, key).Unlink(), Element(vm, key).Error);
            Assert.Empty(Linked(vm));
            Assert.All(tokens.Split(','), token => Assert.Equal(value, vm.Draft.ValueOf(PropertyId.Parse(token))));
        }

        [Fact]
        public void TheWeightOfEveryCellOfTheTwoSidesTakesItsVariable()
        {
            var vm = Editor(twoWay: true);
            Enter(Element(vm, "weight"), "=PESO");
            Assert.Equal(12, Linked(vm).Length);
            Assert.All(new[] { PushBackSide.A, PushBackSide.B }.SelectMany(side => vm.Draft.Side(side).Structure.Fronts).SelectMany(front => front.Cells.Take(front.LoadLevels)),
                cell => Assert.Equal(1500.0, cell.PalletWeight));
        }

        /// <summary>The selector of «Matriz» says which side a field of the selection links: A, B, or the two.</summary>
        [Fact]
        public void ACellIsLinkedInTheSideThatIsWritten()
        {
            var vm = Editor(twoWay: true);
            vm.ClickCell(1, 0, control: false, shift: false);
            vm.IsSideB = true;
            Enter(Element(vm, "cClear"), "=X/10");
            Assert.Equal(new[] { "pushback.cell.clear@2.2.1" }, Linked(vm));
            Assert.Equal((6.0, 5.0), (vm.Draft.Side(PushBackSide.A).Structure.Fronts[1].Cells[0].ClearHeight, vm.Draft.Side(PushBackSide.B).Structure.Fronts[1].Cells[0].ClearHeight));

            vm.IsSideA = true;
            Assert.False(Element(vm, "cClear").IsLinked);
            vm.IsBothSides = true;
            Assert.Equal("Varía: hay valores con una variable o una fórmula", Element(vm, "cClear").SourceText);
            Enter(Element(vm, "fFirst"), "=X/5");
            Assert.Equal(new[] { "pushback.cell.clear@2.2.1", "pushback.front.firstLevel@1.2", "pushback.front.firstLevel@2.2" }, Linked(vm));

            // A number by hand takes away only the links of the side it is written in.
            vm.IsSideA = true;
            Write(Plain(vm, "fFirst"), "8");
            Assert.Equal(new[] { "pushback.cell.clear@2.2.1", "pushback.front.firstLevel@2.2" }, Linked(vm));
        }

        // ------------------------------------------------------------------ the boxes

        [Theory]
        [InlineData("kNumberFronts", "pushback.numberFronts", nameof(PushBackEditorViewModel.NumberFronts))]
        [InlineData("kNumberLevels", "pushback.numberLevels", nameof(PushBackEditorViewModel.NumberLevels))]
        [InlineData("kDrawRackName", "pushback.drawRackName", nameof(PushBackEditorViewModel.DrawRackName))]
        [InlineData("kDimensionsFrontal", "pushback.dimensionsFrontal", nameof(PushBackEditorViewModel.DimensionsFrontal))]
        [InlineData("kDimensionsLateral", "pushback.dimensionsLateral", nameof(PushBackEditorViewModel.DimensionsLateral))]
        [InlineData("kDimensionsPlanta", "pushback.dimensionsPlanta", nameof(PushBackEditorViewModel.DimensionsPlanta))]
        [InlineData("kDerivedPostReinforced", "pushback.reinforced", nameof(PushBackEditorViewModel.DerivedPostReinforced))]
        [InlineData("kCentralSeparator", "pushback.centralSeparator", nameof(PushBackEditorViewModel.CentralSeparator))]
        public void ABoxIsGovernedByItsVariableAndIsNotChangedByHandMeanwhile(string key, string token, string box)
        {
            var vm = Editor(twoWay: true);
            Write(Plain(vm, "gap"), "12"); // where the central separator goes
            bool Value() => (bool)typeof(PushBackEditorViewModel).GetProperty(box)!.GetValue(vm)!;
            bool Editable() => (bool)typeof(PushBackEditorViewModel).GetProperty(box + "Editable")!.GetValue(vm)!;
            Assert.True(Editable());
            foreach (var yes in new[] { false, true })
            {
                vm.TakeVariables(Register(yes: yes));
                if (!Element(vm, key).IsLinked) Enter(Element(vm, key), "=SI");
                Assert.Equal((yes, false), (Value(), Editable()));
                Assert.Equal(new[] { token }, Linked(vm));
            }

            typeof(PushBackEditorViewModel).GetProperty(box)!.SetValue(vm, false); // round the box: said, and nothing changes
            Assert.True(Value());
            Assert.Contains("cambia la variable o desvincúlalo", vm.Message);

            Assert.True(Element(vm, key).Unlink(), Element(vm, key).Error);
            Assert.Equal((true, true, 0), (Value(), Editable(), Linked(vm).Length)); // it stays as it was
        }

        [Fact]
        public void TheTwoWaysAreAVariableAndWithNoTheLinksOfSideBLeaveWithIt()
        {
            var vm = Editor();
            Enter(Element(vm, "kTwoWay"), "=SI");
            Assert.Equal((true, false, 2), (vm.IsTwoSided, vm.TwoWayEditable, vm.Draft.Side(PushBackSide.B).Structure.Count));
            Assert.All(Enumerable.Range(0, 2), front => Assert.True(vm.Draft.IsPresent(PushBackSide.B, front)));
            vm.IsSideB = true;
            vm.ClickCell(0, 0, control: false, shift: false);
            Enter(Element(vm, "cClear"), "=X/10");
            vm.IsSideA = true;
            Enter(Element(vm, "cClear"), "=X/5");

            vm.TakeVariables(Register(yes: false));
            Assert.False(vm.IsTwoSided);
            Assert.Equal(new[] { "pushback.cell.clear@1.1.1", "pushback.twoWay" }, Linked(vm));
            Assert.False(vm.MessageIsError, vm.Message);

            vm.TwoWay = true; // its box, round the variable
            Assert.False(vm.IsTwoSided);
            Assert.Contains("cambia la variable o desvincúlalo", vm.Message);
        }

        [Fact]
        public void TheBoxesOfTheCellsAreGovernedInTheirSides()
        {
            var vm = Editor(twoWay: true);
            vm.ClickCell(0, 0, control: false, shift: false);
            vm.IsSideA = true;
            vm.TakeVariables(Register(yes: false));
            Enter(Element(vm, "cTope"), "=SI");
            Enter(Element(vm, "cDrawPallet"), "=SI");
            Assert.Equal(new[] { "pushback.cell.drawPallet@1.1.1", "pushback.cell.tope@1.1.1" }, Linked(vm));
            Assert.Equal((false, false), (vm.SelectionTope, vm.SelectionDrawPallet));
            Assert.Equal((false, false), (vm.SelectionTopeEditable, vm.SelectionDrawPalletEditable));
            vm.IsSideB = true;
            Assert.Equal((true, true, true), (vm.SelectionTope, vm.SelectionTopeEditable, vm.SelectionDrawPalletEditable));

            // «En todas» writes the ones by hand, and the one of the variable is not put.
            vm.TopeEverywhere();
            Assert.False(vm.Draft.TopeIntentAt(PushBackSide.A, 0, 0));
            Assert.Contains("SI", vm.Message);
        }

        // ------------------------------------------------------------------ the lists

        [Fact]
        public void TheListsAreGovernedByAVariableOfTheirList()
        {
            var vm = Editor(twoWay: true);
            vm.ClickCell(0, 0, control: false, shift: false);
            Enter(Element(vm, "kDimensions"), "=COTAS");
            // I-74 Lote 23 (ADR-0068): the list says «Variable…», and is not locked: another option takes the variable away.
            Assert.Equal((DimensionDetail.Detailed, ListVariable.Value, "3", false),
                (vm.Draft.State.Dimensions, List(vm, "dims").SelectedValue, List(vm, "dims").ValueInForce, List(vm, "dims").IsReadOnly));
            Enter(Element(vm, "kPost"), "=POSTE");
            Assert.Equal(ListVariable.Value, List(vm, "post").SelectedValue);
            Enter(Element(vm, "topeTypeLinkB"), "=TOPE");
            Assert.NotEqual(ListVariable.Value, List(vm, "topeTypeA").SelectedValue);
            Assert.Equal(ListVariable.Value, List(vm, "topeTypeB").SelectedValue);
            // A variable gives a tope: «Ninguno» is not chosen by hand until «Desvincular», as «Sin variante» (the review of the Lote 23).
            List(vm, "topeTypeB").SelectedValue = PushBackRearTopeConfig.NonePieceId;
            Assert.Equal(ListVariable.NoneWhileLinkedText, List(vm, "topeTypeB").Error);
            Assert.True(Element(vm, "topeTypeLinkB").IsLinked);
            Enter(Element(vm, "cBedsLink"), "=CAMAS");
            Assert.Equal((PushBackCellBeds.SoloA, ListVariable.Value), (vm.Draft.BedsAt(0, 0), List(vm, "cBeds").SelectedValue));
            Assert.Equal(new[] { "pushback.dimensions", "pushback.post", "pushback.rackCell.beds@1.1", "pushback.side.topeVariante@2" }, Linked(vm));
            Assert.StartsWith("Ese nombre no es de una variable de la lista", Refused(Element(vm, "kPost"), "=COTAS"));

            // Another cell has its beds by hand.
            vm.ClickCell(1, 1, control: false, shift: false);
            Assert.False(List(vm, "cBeds").IsReadOnly);
            Assert.NotEqual(ListVariable.Value, List(vm, "cBeds").SelectedValue);
            Assert.False(Element(vm, "cBedsLink").IsLinked);

            // Both cells: some follow a variable, and the list is not changed by hand until «Desvincular».
            vm.ClickCell(0, 0, control: true, shift: false);
            Assert.Equal((true, ListVariable.VariesText), (List(vm, "cBeds").IsReadOnly, List(vm, "cBeds").Hint));
            Assert.True(Element(vm, "cBedsLink").ShowsUnlink);

            // The cotas by hand: the variable goes.
            Choose(vm, "dims", "1");
            Assert.Equal(DimensionDetail.Minimal, vm.Draft.State.Dimensions);
            Assert.DoesNotContain("pushback.dimensions", Linked(vm));
        }

        /// <summary>«Saque del tope» is «· lado A» from when the rack has a side B, and stops being it when the side leaves (revisión independiente, menor 2).</summary>
        [Fact]
        public void AFieldSaysItsSideFromWhenTheRackHasTwo()
        {
            var vm = Editor();
            var tope = vm.TopeFields.First().Key;
            var item = Element(vm, tope);
            var alone = item.Label;
            Assert.DoesNotContain("lado", alone);
            var renamed = new List<string?>();
            item.PropertyChanged += (_, args) => renamed.Add(args.PropertyName);

            vm.TwoWay = true;
            Assert.Contains(" · lado A", Element(vm, tope).Label);
            Assert.Equal(alone, Element(vm, tope).Label.Replace(" · lado A", string.Empty));
            Assert.Equal(Element(vm, tope).Label, Plain(vm, tope).Label);
            Assert.Contains(nameof(item.Label), renamed);
            vm.TwoWay = false;
            Assert.Equal(alone, Element(vm, tope).Label);
        }

        /// <summary>A number by hand is tried once, when it is written: one the rack refuses stays in its field with the reason, and nothing changed.</summary>
        [Fact]
        public void ANumberTheRackRefusesStaysWrittenWithItsReason()
        {
            var vm = Editor();
            var before = vm.Draft.DesignJson();
            var item = Element(vm, "fStart");
            item.Type("40"); // beyond the depth of the rack
            Assert.False(item.CommitByEnter());
            Assert.False(string.IsNullOrWhiteSpace(item.Error));
            Assert.Equal("40", item.Text);
            Assert.True(item.IsPending);
            Assert.Equal(before, vm.Draft.DesignJson());
            item.Cancel();
            Assert.Equal(string.Empty, item.Error);
            Assert.False(item.IsPending);
        }

        /// <summary>I-74 Lote 18: the type of cabecera by a variable, with the post of that type; its list is governed, and the one of the post is not.</summary>
        [Fact]
        public void TheTypeOfCabeceraIsGovernedByItsVariable()
        {
            var vm = Editor();
            Assert.StartsWith("Ese nombre no es de una variable de la lista", Refused(Element(vm, "kHeaderType"), "=COTAS"));
            Enter(Element(vm, "kHeaderType"), "=TIPO");
            Assert.Equal((ListVariable.Value, "StructuralBolted", "Estructural atornillada"),
                (List(vm, "headerConstruction").SelectedValue, List(vm, "headerConstruction").ValueInForce, Element(vm, "kHeaderType").EffectiveText));
            Assert.Equal(new[] { "pushback.headerType" }, Linked(vm));
            Assert.False(List(vm, "post").IsReadOnly);
            Assert.True(Element(vm, "kPost").IsReadOnly);

            vm.TakeVariables(Register(type: "Formed"));
            Assert.Equal(("Formed", false), (List(vm, "headerConstruction").ValueInForce, Element(vm, "kPost").IsReadOnly));
            Enter(Element(vm, "kPost"), "=POSTE");
            vm.TakeVariables(Register());
            Assert.Contains("El poste está vinculado y el rack es estructural", vm.Message);
            Assert.Equal("Formed", List(vm, "headerConstruction").ValueInForce);

            Assert.True(Element(vm, "kPost").Unlink());
            Assert.True(Element(vm, "kHeaderType").Unlink());
            Assert.NotEqual(ListVariable.Value, List(vm, "headerConstruction").SelectedValue); // unlinked, it keeps what it has
        }

        /// <summary>«Desvincular» that the rack refuses leaves the field as it was: with its formula, and nothing to confirm.</summary>
        [Fact]
        public void AnUnlinkTheRackRefusesLeavesTheFieldWithItsFormula()
        {
            var vm = Editor();
            var height = Element(vm, "manual");
            Enter(height, "=X*12"); // 600 in, taller than the automatic one
            Write(Plain(vm, "reinforcement"), "550");
            var before = Json(vm.Draft);
            var text = height.Text;
            Assert.False(height.Unlink());
            Assert.Contains("refuerzo", height.Error);
            Assert.Equal((text, false), (height.Text, height.IsPending));
            Assert.True(height.Session.Committed.IsExpression);
            Assert.Equal(before, Json(vm.Draft));
        }

        [Fact]
        public void AStructuralRackDoesNotLinkItsPostNorItsPeralte()
        {
            var vm = Editor();
            Enter(Element(vm, "kPost"), "=POSTE");
            var structural = List(vm, "headerConstruction").Options.Single(option => option.Value.Contains("Structural", StringComparison.OrdinalIgnoreCase)).Value;
            Choose(vm, "headerConstruction", structural);
            Assert.Equal(SelectiveFormedOnlyBinding.PostRefusalText, vm.Message);
            Assert.Equal(FrameConstruction.Formed, vm.Draft.State.HeaderConstruction);

            Assert.True(Element(vm, "kPost").Unlink());
            Enter(Element(vm, "peralte"), "=X/10");
            Choose(vm, "headerConstruction", structural);
            Assert.Equal(SelectiveFormedOnlyBinding.RefusalText, vm.Message);
            Assert.True(Element(vm, "peralte").Unlink());

            // A text that was not confirmed would be lost: it stops the change too.
            Element(vm, "weight").Type("1200");
            Choose(vm, "headerConstruction", structural);
            Assert.Equal(FrameConstruction.Formed, vm.Draft.State.HeaderConstruction);
            Assert.StartsWith("Peso de tarima: ", List(vm, "headerConstruction").Error);
            Element(vm, "weight").Cancel();

            Choose(vm, "headerConstruction", structural);
            Assert.Equal(FrameConstruction.StructuralBolted, vm.Draft.State.HeaderConstruction);
            Assert.Equal((true, SelectiveEditorViewModel.StructuralPostText), (Element(vm, "kPost").IsReadOnly, Element(vm, "kPost").Hint));
            Assert.True(Plain(vm, "peralte").IsReadOnly);
        }

        [Fact]
        public void ThePeraltesAreCheckedAgainstTheCatalogAndThePieceGovernsTheirList()
        {
            var vm = Editor();
            vm.ClickCell(0, 0, control: false, shift: false);
            foreach (var key in new[] { "lInOutPeralte", "lInterPeralte", "lRearPeralte" }) Assert.Contains("catálogo", Refused(Element(vm, key), "=X"));
            Assert.Empty(Linked(vm));

            var offered = vm.BeamChoices.Single(choice => choice.Key == "cRearPeralte").Options.Select(option => option.Value).Where(value => value != ListVariable.Value).ToList();
            vm.TakeVariables(Register(x: double.Parse(offered[^1], System.Globalization.CultureInfo.InvariantCulture)));
            Enter(Element(vm, "lRearPeralte"), "=X");
            Assert.Equal(new[] { "pushback.cell.rearPeralte@1.1.1" }, Linked(vm));
            Assert.Equal((ListVariable.Value, offered[^1]), (List(vm, "cRearPeralte").SelectedValue, List(vm, "cRearPeralte").ValueInForce));
            vm.SelectAll();
            Assert.Equal((true, ListVariable.VariesText), (List(vm, "cRearPeralte").IsReadOnly, List(vm, "cRearPeralte").Hint)); // the other cells have theirs by hand
        }

        // ------------------------------------------------------------------ fronts in blank, runs and side B

        [Fact]
        public void AFrontIsLeftInBlankByItsVariableInItsSideAndTheLastActiveOneIsNot()
        {
            var vm = Editor();
            vm.ClickCell(0, 0, control: false, shift: false);
            Enter(Element(vm, "fBlank"), "=SI");
            Assert.Equal((false, true), (vm.Draft.IsPresent(PushBackSide.A, 0), vm.Draft.IsPresent(PushBackSide.A, 1)));
            Assert.Equal(new[] { "pushback.front.blank@1.1" }, Linked(vm));

            vm.SetFrontBlank(false); // its button, round the variable
            Assert.False(vm.Draft.IsPresent(PushBackSide.A, 0));
            Assert.Contains("SI", vm.Message);

            vm.ClickCell(1, 0, control: false, shift: false);
            Assert.Equal("Al menos un frente del rack debe permanecer activo.", Refused(Element(vm, "fBlank"), "=SI"));
            Assert.True(vm.Draft.IsPresent(PushBackSide.A, 1));
        }

        /// <summary>A side B born in blank by its box is not in the design yet: it has no links until it has a front.</summary>
        [Fact]
        public void ASideBWithNoFrontsHasNoFieldsOfItsVariables()
        {
            var vm = Editor();
            vm.TwoWay = true;
            if (vm.Draft.HasSideB)
            {
                vm.IsSideB = true;
                foreach (var front in new[] { 0, 1 })
                {
                    vm.ClickCell(front, 0, control: false, shift: false);
                    vm.SetFrontBlank(true);
                }
            }

            Assert.True(vm.IsTwoSided);
            Assert.False(vm.Draft.HasSideB);
            Assert.IsNotType<SelectiveElementFieldItem>(Plain(vm, "gap"));
            Assert.Null(ListVariables.Find(Lists(vm), "cBedsLink"));
            Assert.Null(ListVariables.Find(Lists(vm), "topeTypeLinkB"));
            Enter(Element(vm, "deep"), "=N");
            Assert.Equal(new[] { "pushback.front.palletsDeep@1.1", "pushback.front.palletsDeep@1.2" }, Linked(vm));
        }

        [Fact]
        public void TheFondoOfARunIsOneForTheRackAndAMixedSelectionHasNone()
        {
            var vm = Editor(twoWay: true);
            vm.ClickCell(0, 0, control: false, shift: false);
            Choose(vm, "cBeds", nameof(PushBackCellBeds.CorridaAToB));
            Assert.Equal(PushBackCellBeds.CorridaAToB, vm.Draft.BedsAt(0, 0));
            Enter(Element(vm, "cFondoRun"), "=N+2");
            Assert.Equal(new[] { "pushback.rackCell.runFondo@1.1" }, Linked(vm));

            vm.ClickCell(1, 0, control: true, shift: false);
            Assert.IsNotType<SelectiveElementFieldItem>(Plain(vm, "cFondo"));
            vm.ClickCell(1, 0, control: false, shift: false);
            vm.IsSideB = true;
            Enter(Element(vm, "cFondo"), "=N+1");
            Assert.Equal(new[] { "pushback.cell.fondo@2.2.1", "pushback.rackCell.runFondo@1.1" }, Linked(vm));

            // Two beds that meet: the fondo of the run sleeps with its variable, as its number by hand, and is there when the run comes back.
            vm.ClickCell(0, 0, control: false, shift: false);
            Choose(vm, "cBeds", nameof(PushBackCellBeds.Encontradas));
            vm.IsSideA = true;
            Assert.Equal((false, 2), (Element(vm, "cFondo").IsLinked, Linked(vm).Length));
            Choose(vm, "cBeds", nameof(PushBackCellBeds.CorridaAToB));
            Assert.Equal("=N + 2", Element(vm, "cFondoRun").Text);
        }

        // ------------------------------------------------------------------ the boundaries

        [Fact]
        public void AFrontThatLeavesTakesItsLinks()
        {
            var vm = Editor(twoWay: true);
            Enter(Element(vm, "positions"), "=N");
            Write(Plain(vm, "fronts"), "1");
            Assert.Equal(new[] { "pushback.front.lanes@1.1", "pushback.front.lanes@2.1" }, Linked(vm));
            Write(Plain(vm, "fronts"), "2");
            Assert.Equal(new[] { "pushback.front.lanes@1.1", "pushback.front.lanes@2.1" }, Linked(vm));
        }

        [Fact]
        public void ATextThatIsNotConfirmedStopsEveryWriteAndOtherCellsDropIt()
        {
            var vm = Editor();
            Write(Plain(vm, "weight"), "1200");
            Assert.True(vm.CanUpdate);
            Element(vm, "clear").Type("=X/10");
            Assert.False(vm.CanUpdate);
            Assert.StartsWith("Claro sobre la tarima: ", vm.UpdateBlockedText);
            Element(vm, "clear").Cancel();
            Assert.True(vm.CanUpdate, vm.UpdateBlockedText);

            vm.ClickCell(0, 0, control: false, shift: false);
            Element(vm, "cClear").Type("=X/10");
            vm.ClickCell(1, 0, control: false, shift: false);
            Assert.StartsWith("Se descartó lo escrito sin confirmar en «Claro sobre la tarima»", vm.Message);
            Assert.Empty(Linked(vm));
        }

        [Fact]
        public void DiscardGoesBackToTheNumbersAndTheSources()
        {
            var vm = Editor(twoWay: true);
            var before = Json(vm.Draft);
            Enter(Element(vm, "levels"), "=N+1");
            Enter(Element(vm, "depth"), "=X");
            Element(vm, "weight").Type("=PESO");

            vm.Discard();
            if (vm.IsDirty) vm.Discard();

            Assert.Equal(before, Json(vm.Draft));
            Assert.Equal("Limpio", vm.StatusText);
            Assert.False(Element(vm, "depth").IsLinked);
            Assert.False(Element(vm, "weight").IsPending);
        }

        [Fact]
        public void AVariableOfAnotherKindOrAValueTheFieldDoesNotTakeIsRefusedInItsField()
        {
            var vm = Editor();
            // Since the Lote 26 (ADR-0080) a number and a length are one kind: the variable of another kind is the Sí/No.
            Assert.StartsWith("«SI» da Sí o No", Refused(Element(vm, "fronts"), "=SI"));
            Assert.StartsWith("«SI» da Sí o No", Refused(Element(vm, "depth"), "=SI"));
            Assert.Equal(LinkedPropertyEditSession.NoUnitMessage, Refused(Element(vm, "fronts"), "2[m]"));
            Refused(Element(vm, "deep"), "=N-2");
            Refused(Element(vm, "clear"), "=X*-1");
            Refused(Element(vm, "tolerance"), "=X*0");
            Assert.Equal((false, 0), (vm.IsDirty, Linked(vm).Length));
        }

        /// <summary>I-76 with variables: a template of the drawing stays when a variable changes the rack, and the links stay when a template is chosen.</summary>
        [Fact]
        public void ATemplateOfTheDrawingAndTheVariablesOfTheRackLiveTogether()
        {
            var vm = Editor(twoWay: true);
            Enter(Element(vm, "levels"), "=N");
            Enter(Element(vm, "peralte"), "=X/10");
            var catalog = UiSupport.LoadCatalogSafe();
            vm.SetDrawingTemplates(new[]
            {
                new DrawingCabeceraTemplate
                {
                    Id = "t1", Name = "Reforzada",
                    Cabecera = new RackCad.Application.RackFrames.RackFrameConfigurationFactory(catalog).Build(
                        RackCad.Application.RackFrames.RackFrameTemplateCatalog.FindStandardOrDefault(), catalog.PostProfiles[0].Id, 480.0, 36.0),
                },
            });
            var choice = List(vm, "cabeceraTemplate");
            choice.SelectedValue = choice.Options.Single(option => option.Label == "Reforzada").Value;

            Assert.Equal("t1", vm.Draft.State.CabeceraTemplate?.Id);
            Assert.Equal(5, Linked(vm).Length);
            vm.TakeVariables(Register(x: 40.0, n: 4.0));
            Assert.Equal((4, 4.0, "t1"), (vm.Draft.Side(PushBackSide.B).Structure.Fronts[1].LoadLevels, vm.Draft.State.PostPeralte, vm.Draft.State.CabeceraTemplate?.Id));
            Assert.Equal(5, Linked(vm).Length);
            Assert.False(vm.MessageIsError, vm.Message);
        }

        /// <summary>The variables read again with the selector in B: it stays there, and a text that was not confirmed stays too.</summary>
        [Fact]
        public void TheListOfTheFieldsIsTheOneOfTheLastReadAndTheSideStays()
        {
            var vm = Editor(twoWay: true);
            vm.IsSideB = true;
            Enter(Element(vm, "gap"), "=X/5");
            Element(vm, "depth").Type("=NUEVA");
            Assert.False(Element(vm, "depth").CommitByEnter());

            vm.TakeVariables(Variables(Variable(1, "X", VariableType.Length, 60.0), Variable(9, "NUEVA", VariableType.Length, 46.0)));
            Assert.Equal((true, 12.0, "=NUEVA"), (vm.IsSideB, vm.Draft.Composite.Gap, Element(vm, "depth").Text));
            Assert.True(Element(vm, "depth").CommitByEnter(), Element(vm, "depth").Error);
            Assert.Equal(46.0, vm.Draft.State.Pallet.Depth);
        }
    }
}
