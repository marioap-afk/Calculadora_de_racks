#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 15 (ADR-0064): the fields of «Lo esencial» of a Dinámico in the editor of the window, governed by a variable. With the variables
    /// of the drawing the eleven are linkable, and so are the same measures of the inspector of «Matriz»; a number typed in them does what it
    /// always did. Generic sample racks, no data of a client.
    /// </summary>
    public sealed class DynamicLinkFieldsTests
    {
        internal const string VarX = "7b2e1d4f-3c5a-4f9b-8d2e-1a4c6e8b0e01";
        internal const string VarN = "7b2e1d4f-3c5a-4f9b-8d2e-1a4c6e8b0e02";
        internal const string VarW = "7b2e1d4f-3c5a-4f9b-8d2e-1a4c6e8b0e03";

        /// <summary>X, a length (50 in); N (3) and PESO (1500), numbers.</summary>
        internal static ProjectVariablesReadResult Register(double x = 50.0, double n = 3.0, double weight = 1500.0, bool yes = true, string roller = BigRoller, string type = "StructuralBolted")
            => Variables(Length(VarX, "X", x), Number(VarN, "N", n), Number(VarW, "PESO", weight), YesNo(VarB, "SI", yes),
                List(VarR, "RODILLO", VariableType.ChoiceRoller, roller), List(VarC, "COTAS", VariableType.ChoiceDimensions, "Detailed"),
                List(VarP, "POSTE", VariableType.ChoicePost, UiSupport.LoadCatalogSafe().PostProfiles[0].Id.Trim()),
                List(VarT, "TIPO", VariableType.ChoiceHeaderType, type));

        // I-74 Lote 16: a yes/no and three lists.
        private const string VarB = "7b2e1d4f-3c5a-4f9b-8d2e-1a4c6e8b0e04";
        private const string VarR = "7b2e1d4f-3c5a-4f9b-8d2e-1a4c6e8b0e05";
        private const string VarC = "7b2e1d4f-3c5a-4f9b-8d2e-1a4c6e8b0e06";
        private const string VarP = "7b2e1d4f-3c5a-4f9b-8d2e-1a4c6e8b0e07";
        private const string VarT = "7b2e1d4f-3c5a-4f9b-8d2e-1a4c6e8b0e08"; // I-74 Lote 18
        internal const string BigRoller = "RODILLO_DE_TUBO_DE_2.5_CALIBRE_14";

        private static ProjectVariableDocument YesNo(string id, string name, bool value) => new ProjectVariableDocument
        {
            VariableId = id,
            Name = name,
            Type = VariableType.Boolean.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = SelectiveYesNoProperties.Of(value) },
        };

        private static ProjectVariableDocument List(string id, string name, VariableType type, string text) => new ProjectVariableDocument
        {
            VariableId = id,
            Name = name,
            Type = type.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = "choice", Text = text },
        };

        private static ProjectVariableDocument Number(string id, string name, double value) => new ProjectVariableDocument
        {
            VariableId = id,
            Name = name,
            Type = VariableType.Number.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value },
        };

        /// <summary>Two fronts: F1 with 3 levels and 6 positions deep, F2 with 2 and 4, which starts where it is asked.</summary>
        internal static DynamicDraftEditor Draft(int start = 1)
        {
            var design = new DynamicRackDesign
            {
                Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg"), PalletsDeep = 6, LoadLevels = 3, FirstLevelHeight = 6.0, BeamDepth = 4.0,
            };
            design.Fronts.Add(new DynamicRackFrontDesign { PalletCount = 2, LoadLevels = 3, PalletsDeep = 6, DepthStartPosition = 1 });
            design.Fronts.Add(new DynamicRackFrontDesign { PalletCount = 1, LoadLevels = 2, PalletsDeep = 4, DepthStartPosition = start });
            var draft = new DynamicDraftEditor(UiSupport.LoadCatalogSafe());
            draft.LoadFrom(design, "DIN 1");
            Assert.True(draft.Recompose(), draft.LastError);
            draft.LoadFrom(new RackProjectStore().Deserialize(Json(draft))!.DynamicDesign, "DIN 1");
            return draft;
        }

        internal static string Json(DynamicDraftEditor draft) => new RackProjectStore().Serialize(RackProject.ForDynamic(draft.Design));

        private static DynamicEditorViewModel Editor(bool linkable = true, int start = 1)
            => new DynamicEditorViewModel(Draft(start), "DIN-1", _ => { }, linked: linkable ? LinkedPropertyOptions.ForDynamic(Register(), out _) : null);

        private static IEnumerable<DynamicFieldItem> All(DynamicEditorViewModel vm) => vm.Essentials.Concat(vm.CellFields).Concat(vm.FrontFields)
            .Concat(vm.PostFields).Concat(vm.AdvancedFields).Concat(vm.BedFields)
            .Concat(new[] { vm.BlankLink, vm.NumberFrontsLink, vm.NumberLevelsLink, vm.DrawRackNameLink, vm.DimensionsFrontalLink,
                vm.DimensionsLateralLink, vm.DimensionsPlantaLink, vm.DerivedPostReinforcedLink }.Where(field => field != null));

        private static DynamicFieldItem Plain(DynamicEditorViewModel vm, string key) => Assert.Single(All(vm), field => field.Key == key);

        // I-74 Lote 23: the lists have the field of their variable under them.
        private static IEnumerable<object> Lists(DynamicEditorViewModel vm) => vm.HeaderChoices.Cast<object>().Append(vm.DimensionsChoice);

        internal static SelectiveLinkedFieldItem Element(DynamicEditorViewModel vm, string key)
            => ListVariables.Find(Lists(vm), key) ?? Assert.IsType<SelectiveElementFieldItem>(Plain(vm, key)).Linked;

        internal static string[] Linked(DynamicEditorViewModel vm)
            => vm.Draft.Design.ValueLinks.Keys.OrderBy(token => token, StringComparer.Ordinal).ToArray();

        private static string Refused(SelectiveLinkedFieldItem item, string text)
        {
            item.Type(text);
            Assert.False(item.CommitByEnter());
            var error = item.Error;
            Assert.False(string.IsNullOrWhiteSpace(error));
            item.Cancel();
            return error;
        }

        private static readonly string[] EssentialKeys =
            { "depth", "front", "height", "weight", "fronts", "positions", "levels", "deep", "first", "clear", "peralte" };

        // ------------------------------------------------------------------ which fields

        [Fact]
        public void WithTheVariablesEveryFieldIsLinkable()
        {
            Assert.DoesNotContain(All(Editor(linkable: false)), field => field is SelectiveElementFieldItem);

            var vm = Editor();
            Assert.Equal(EssentialKeys, vm.Essentials.Select(field => field.Key).ToArray());
            Assert.All(vm.Essentials, field => Assert.IsType<SelectiveElementFieldItem>(field));
            // I-74 Lote 16: every field but the roller by hand, which has the field of its variable beside it; and the boxes and the lists.
            Assert.Equal(new[] { "bRoller" }, All(vm).Where(field => field is not SelectiveElementFieldItem).Select(field => field.Key).ToArray());
            Assert.Equal(new[] { "cFront", "cHeight", "cWeight", "cClear", "cInOut", "cInter", "fPositions", "fLevels", "fDeep", "fStart", "fFirst", "fLength", "scale",
                    "manual", "sepCount", "sepSpacing", "reinforcement", "bRoller", "bRollerLink", "bPitch", "bBrakes", "bSlope", "fBlank",
                    "kNumberFronts", "kNumberLevels", "kDrawRackName", "kDimensionsFrontal", "kDimensionsLateral", "kDimensionsPlanta", "kDerivedPostReinforced" },
                All(vm).Skip(EssentialKeys.Length).Select(field => field.Key).ToArray());
            Assert.Equal(new[] { "kHeaderType", "kPost", "kDimensions" }, ListVariables.Keys(Lists(vm)));
            Assert.Empty(ListVariables.Keys(Lists(Editor(linkable: false))));
            Assert.Null(Editor(linkable: false).BlankLink);
            Assert.Equal("Limpio", vm.StatusText);
            Assert.All(All(vm).OfType<SelectiveElementFieldItem>(), field => Assert.False(field.Linked.ShowsSource));
        }

        /// <summary>What a field shows, and a number typed in it, are the ones of always, with the variables of the drawing or without them.</summary>
        [Theory]
        [InlineData("depth", "50")]
        [InlineData("front", "44")]
        [InlineData("height", "66")]
        [InlineData("weight", "1200")]
        [InlineData("fronts", "4")]
        [InlineData("fronts", "1")]
        [InlineData("positions", "3")]
        [InlineData("levels", "4")]
        [InlineData("levels", "1")]
        [InlineData("deep", "5")]
        [InlineData("first", "9")]
        [InlineData("clear", "7")]
        [InlineData("peralte", "4")]
        [InlineData("cFront", "44")]
        [InlineData("cClear", "7")]
        [InlineData("fPositions", "3")]
        [InlineData("fLevels", "1")]
        [InlineData("fDeep", "5")]
        [InlineData("fFirst", "9")]
        [InlineData("depth", "50,5")] // decimal comma, as the other fields of the editor
        [InlineData("front", "44,5")]
        [InlineData("clear", "0")]
        [InlineData("scale", "2")] // I-74 Lote 16
        [InlineData("scale", "1,5")]
        [InlineData("manual", "300")]
        [InlineData("sepCount", "3")]
        [InlineData("sepSpacing", "40")]
        [InlineData("reinforcement", "60")]
        [InlineData("cInter", "4")]
        [InlineData("fLength", "120")]
        [InlineData("bPitch", "3")]
        [InlineData("bBrakes", "5")]
        [InlineData("bSlope", "0.5")]
        [InlineData("bSlope", "0")]
        public void ANumberByHandDoesWhatItAlwaysDid(string key, string text)
        {
            var always = Editor(linkable: false);
            var now = Editor();
            foreach (var vm in new[] { always, now }) vm.ClickCell(0, 2, control: false, shift: false);
            Assert.Equal((Plain(always, key).Text, Plain(always, key).Hint), (Plain(now, key).Text, Plain(now, key).Hint));

            Write(Plain(always, key), text);
            Write(Plain(now, key), text);

            Assert.True(now.IsDirty, now.Message);
            Assert.Equal(Json(always.Draft), Json(now.Draft));
            Assert.Equal(always.Message, now.Message);
            Assert.Empty(Linked(now));
        }

        /// <summary>An optional field: emptied by hand or unlinked, it is computed again, as before it had a number (ADR-0064, Q-3).</summary>
        [Theory]
        [InlineData("manual", "300", "=X*6", "dynamic.manualHeight")]
        [InlineData("sepCount", "3", "=N", "dynamic.separatorCount")]
        [InlineData("sepSpacing", "40", "=X", "dynamic.separatorSpacing")]
        [InlineData("reinforcement", "60", "=X", "dynamic.reinforcement")]
        [InlineData("fLength", "120", "=X*2", "dynamic.front.beamLength@1")]
        [InlineData("bPitch", "3", "=X/10", "dynamic.front.rollerPitch@1")]
        [InlineData("bBrakes", "5", "=N+1", "dynamic.front.brakes@1")]
        [InlineData("bSlope", "0", "=N/4", "dynamic.front.slope@1")]
        public void AnOptionalFieldGoesBackToAutomatic(string key, string number, string formula, string token)
        {
            var vm = Editor();
            vm.ClickCell(0, 2, control: false, shift: false);
            var before = Json(vm.Draft);
            Assert.Equal(string.Empty, Plain(vm, key).Text);

            Write(Plain(vm, key), number);
            Assert.NotEqual(before, Json(vm.Draft));
            Assert.Equal(number, Plain(vm, key).Text);
            Write(Plain(vm, key), string.Empty);
            Assert.Equal(before, Json(vm.Draft));

            Enter(Element(vm, key), formula);
            Assert.Equal(new[] { token }, Linked(vm));
            var refused = Refused(Element(vm, key), formula.Replace("=", "=(", StringComparison.Ordinal) + ")*0-1");
            Assert.False(string.IsNullOrWhiteSpace(refused));
            Assert.Equal(new[] { token }, Linked(vm));
            Assert.True(Element(vm, key).Unlink(), Element(vm, key).Error);
            Assert.Equal(before, Json(vm.Draft));
            Assert.Equal(string.Empty, Plain(vm, key).Text);
        }

        /// <summary>A number the field never took is still refused, by hand, whether a variable governed the field or not; and its link stays.</summary>
        [Theory]
        [InlineData("fronts", "=N", "Frentes: debe ser un entero mayor o igual que 1.", "3.5", "2,5", "0", "-1")]
        [InlineData("levels", "=N", "Niveles: debe ser un entero mayor o igual que 1.", "2.5", "3.5", "0", "-1")]
        [InlineData("fLevels", "=N", "Niveles de F1: debe ser un entero mayor o igual que 1.", "2.5", "0")]
        [InlineData("positions", "=N", "Carriles por frente: debe ser un entero mayor o igual que 1.", "1.5", "0")]
        [InlineData("deep", "=N", "Posiciones de fondo: debe ser un entero mayor o igual que 2.", "2.5", "1", "0", "-3")]
        [InlineData("depth", "=X", "Profundidad de tarima: debe ser un número mayor que cero.", "0", "-1")]
        [InlineData("front", "=X", "Ancho de tarima: debe ser un número mayor que cero.", "0", "-1")]
        [InlineData("height", "=X", "Alto de tarima: debe ser un número mayor que cero.", "0", "-1")]
        [InlineData("weight", "=PESO", "Peso de tarima: debe ser un número mayor o igual que cero.", "-1")]
        [InlineData("clear", "=X", "Claro libre: debe ser un número mayor o igual que cero.", "-1")]
        [InlineData("first", "=X", "Inicio del 1er larguero: debe ser un número mayor o igual que cero.", "-1")]
        [InlineData("peralte", "=X", "Peralte del poste: debe ser un número mayor que cero.", "0", "-1")]
        public void ANumberTheFieldNeverTookIsStillRefusedAndTheLinkStays(string key, string link, string reason, params string[] texts)
        {
            foreach (var linked in new[] { false, true })
            {
                var vm = Editor();
                vm.ClickCell(0, 0, control: false, shift: false);
                if (linked) Write(Plain(vm, key), link);
                var before = (Json(vm.Draft), string.Join(",", Linked(vm)), vm.Draft.Matrix.Count);
                Assert.Equal(linked, Linked(vm).Length > 0);
                foreach (var text in texts) Assert.Equal((text, reason), (text, Refused(Element(vm, key), text)));
                Assert.Equal(before, (Json(vm.Draft), string.Join(",", Linked(vm)), vm.Draft.Matrix.Count));
            }
        }

        [Fact]
        public void ANumberTheRackDoesNotTakeIsRefusedWithTheReasonOfAlways()
        {
            var always = Editor(linkable: false, start: 3);
            var now = Editor(start: 3);
            foreach (var vm in new[] { always, now }) Write(Plain(vm, "deep"), "5");
            Assert.Equal("Los frentes con el menor número de fondos deben compartir la misma posición inicial.", Plain(always, "deep").Error);
            Assert.Equal(Plain(always, "deep").Error, Plain(now, "deep").Error);
            Assert.Equal((false, true), (always.IsDirty, now.Draft.Matrix.Fronts[1].PalletsDeep == 4));
        }

        /// <summary>A front typed copies the selected one, as always; its variable copies the last one, because it has no selection.</summary>
        [Fact]
        public void TheFrontsTypedCopyTheSelectedFrontAndTheirVariableTheLastOne()
        {
            foreach (var (linkable, text, copied) in new[] { (false, "3", (2, 3)), (true, "3", (2, 3)), (true, "=N", (1, 2)) })
            {
                var vm = Editor(linkable);
                vm.ClickCell(0, 0, control: false, shift: false);
                Write(Plain(vm, "fronts"), text);
                Assert.Equal((3, copied), (vm.Draft.Matrix.Count, (vm.Draft.Matrix.Fronts[2].PalletCount, vm.Draft.Matrix.Fronts[2].LoadLevels)));
            }
        }

        // ------------------------------------------------------------------ a variable

        [Theory]
        [InlineData("depth", "=X", 50.0, "dynamic.palletDepth")]
        [InlineData("front", "=X", 50.0, "dynamic.cell.palletFront@1.1,dynamic.cell.palletFront@1.2,dynamic.cell.palletFront@1.3,dynamic.cell.palletFront@2.1,dynamic.cell.palletFront@2.2")]
        [InlineData("height", "=X+2", 52.0, "dynamic.cell.palletHeight@1.1,dynamic.cell.palletHeight@1.2,dynamic.cell.palletHeight@1.3,dynamic.cell.palletHeight@2.1,dynamic.cell.palletHeight@2.2")]
        [InlineData("weight", "=PESO", 1500.0, "dynamic.cell.palletWeight@1.1,dynamic.cell.palletWeight@1.2,dynamic.cell.palletWeight@1.3,dynamic.cell.palletWeight@2.1,dynamic.cell.palletWeight@2.2")]
        [InlineData("fronts", "=N", 3.0, "dynamic.fronts")]
        [InlineData("positions", "=N", 3.0, "dynamic.front.lanes@1,dynamic.front.lanes@2")]
        [InlineData("levels", "=N+1", 4.0, "dynamic.front.levels@1,dynamic.front.levels@2")]
        [InlineData("deep", "=N+2", 5.0, "dynamic.front.palletsDeep@1,dynamic.front.palletsDeep@2")]
        [InlineData("first", "=X/5", 10.0, "dynamic.front.firstLevel@1,dynamic.front.firstLevel@2")]
        [InlineData("clear", "=X/10", 5.0, "dynamic.cell.clear@1.1,dynamic.cell.clear@1.2,dynamic.cell.clear@1.3,dynamic.cell.clear@2.1,dynamic.cell.clear@2.2")]
        [InlineData("peralte", "=X/10", 5.0, "dynamic.postPeralte")]
        public void EachFieldOfTheEssentialPageTakesItsVariable(string key, string text, double value, string tokens)
        {
            var vm = Editor();

            Enter(Element(vm, key), text);

            Assert.Equal(tokens.Split(','), Linked(vm));
            Assert.All(tokens.Split(','), token => Assert.Equal(value, vm.Draft.ValueOf(PropertyId.Parse(token))));
            Assert.True(vm.CanUpdate, vm.UpdateBlockedText);
            Assert.True(Element(vm, key).ShowsSource);
            Assert.Equal(text.Contains('+') || text.Contains('/') ? "Fórmula" : "Variable de proyecto «" + text[1..] + "»", Element(vm, key).SourceText);

            // «Desvincular» leaves the number it has.
            Assert.True(Element(vm, key).Unlink(), Element(vm, key).Error);
            Assert.Empty(Linked(vm));
            Assert.All(tokens.Split(','), token => Assert.Equal(value, vm.Draft.ValueOf(PropertyId.Parse(token))));
        }

        // ------------------------------------------------------------------ I-74 Lote 16: the boxes, the lists, the bed and the peraltes

        [Theory]
        [InlineData("kNumberFronts", "dynamic.numberFronts", nameof(DynamicEditorViewModel.NumberFronts))]
        [InlineData("kNumberLevels", "dynamic.numberLevels", nameof(DynamicEditorViewModel.NumberLevels))]
        [InlineData("kDrawRackName", "dynamic.drawRackName", nameof(DynamicEditorViewModel.DrawRackName))]
        [InlineData("kDimensionsFrontal", "dynamic.dimensionsFrontal", nameof(DynamicEditorViewModel.DimensionsFrontal))]
        [InlineData("kDimensionsLateral", "dynamic.dimensionsLateral", nameof(DynamicEditorViewModel.DimensionsLateral))]
        [InlineData("kDimensionsPlanta", "dynamic.dimensionsPlanta", nameof(DynamicEditorViewModel.DimensionsPlanta))]
        [InlineData("kDerivedPostReinforced", "dynamic.reinforced", nameof(DynamicEditorViewModel.DerivedPostReinforced))]
        public void ABoxIsGovernedByItsVariableAndIsNotChangedByHandMeanwhile(string key, string token, string box)
        {
            var vm = Editor();
            bool Value() => (bool)typeof(DynamicEditorViewModel).GetProperty(box)!.GetValue(vm)!;
            bool Editable() => (bool)typeof(DynamicEditorViewModel).GetProperty(box + "Editable")!.GetValue(vm)!;
            Assert.True(Editable());
            foreach (var yes in new[] { false, true })
            {
                vm.TakeVariables(Register(yes: yes));
                if (!Element(vm, key).IsLinked) Enter(Element(vm, key), "=SI");
                Assert.Equal((yes, false), (Value(), Editable()));
                Assert.Equal(new[] { token }, Linked(vm));
            }

            typeof(DynamicEditorViewModel).GetProperty(box)!.SetValue(vm, false); // round the box: said, and nothing changes
            Assert.True(Value());
            Assert.Contains("cambia la variable o desvincúlalo", vm.Message);

            Assert.True(Element(vm, key).Unlink(), Element(vm, key).Error);
            Assert.Equal((true, true, 0), (Value(), Editable(), Linked(vm).Length)); // it stays as it was
        }

        [Fact]
        public void TheListsAreGovernedByAVariableOfTheirList()
        {
            var vm = Editor();
            vm.ClickCell(0, 0, control: false, shift: false);
            Enter(Element(vm, "kDimensions"), "=COTAS");
            // I-74 Lote 23 (ADR-0068): the list says «Variable…», and is not locked: another option takes the variable away.
            Assert.Equal((DimensionDetail.Detailed, ListVariable.Value, "Detailed", false),
                (vm.Draft.Annotations.Dimensions, vm.DimensionsChoice.SelectedValue, vm.DimensionsChoice.ValueInForce, vm.DimensionsChoice.IsReadOnly));

            Enter(Element(vm, "kPost"), "=POSTE");
            Assert.Equal(ListVariable.Value, vm.HeaderChoices.Single(choice => choice.Key == "post").SelectedValue);

            Enter(Element(vm, "bRollerLink"), "=RODILLO");
            Assert.Equal((BigRoller, null), (vm.Draft.Matrix.Fronts[0].RollerId, vm.Draft.Matrix.Fronts[1].RollerId));
            Assert.Equal(("2.5", true), (Plain(vm, "bRoller").Text, Plain(vm, "bRoller").IsReadOnly));
            Assert.Equal(new[] { "dynamic.dimensions", "dynamic.front.roller@1", "dynamic.post" }, Linked(vm));
            Assert.StartsWith("Ese nombre no es de una variable de la lista", Refused(Element(vm, "kPost"), "=COTAS"));

            Assert.True(Element(vm, "bRollerLink").Unlink());
            Assert.Equal((BigRoller, false), (vm.Draft.Matrix.Fronts[0].RollerId, Plain(vm, "bRoller").IsReadOnly));

            // The cotas by hand: the variable goes, and the option is written.
            vm.DimensionsChoice.SelectedValue = nameof(DimensionDetail.Minimal);
            Assert.Equal(DimensionDetail.Minimal, vm.Draft.Annotations.Dimensions);
            Assert.Equal(new[] { "dynamic.post" }, Linked(vm));
            Assert.Equal(nameof(DimensionDetail.Minimal), vm.DimensionsChoice.SelectedValue);
        }

        /// <summary>I-74 Lote 18: the type of cabecera by a variable, with the post of that type; its list is governed, and the one of the post is not.</summary>
        [Fact]
        public void TheTypeOfCabeceraIsGovernedByItsVariable()
        {
            var vm = Editor();
            SelectiveChoiceItem List(string key) => vm.HeaderChoices.Single(choice => choice.Key == key);
            Assert.StartsWith("Ese nombre no es de una variable de la lista", Refused(Element(vm, "kHeaderType"), "=COTAS"));
            Enter(Element(vm, "kHeaderType"), "=TIPO");
            Assert.Equal((ListVariable.Value, "StructuralBolted", "Estructural atornillada"),
                (List("headerConstruction").SelectedValue, List("headerConstruction").ValueInForce, Element(vm, "kHeaderType").EffectiveText));
            Assert.Equal(new[] { "dynamic.headerType" }, Linked(vm));
            Assert.False(List("post").IsReadOnly);
            Assert.True(Element(vm, "kPost").IsReadOnly);

            vm.TakeVariables(Register(type: "Formed"));
            Assert.Equal(("Formed", false), (List("headerConstruction").ValueInForce, Element(vm, "kPost").IsReadOnly));
            Enter(Element(vm, "kPost"), "=POSTE");
            vm.TakeVariables(Register());
            Assert.Contains("El poste está vinculado y el rack es estructural", vm.Message);
            Assert.Equal("Formed", List("headerConstruction").ValueInForce);

            Assert.True(Element(vm, "kPost").Unlink());
            Assert.True(Element(vm, "kHeaderType").Unlink());
            Assert.NotEqual(ListVariable.Value, List("headerConstruction").SelectedValue); // unlinked, it keeps what it has
        }

        [Fact]
        public void AStructuralRackOrATemplateThatGivesThePostDoesNotLinkIt()
        {
            var vm = Editor();
            Enter(Element(vm, "kPost"), "=POSTE");
            SelectiveChoiceItem Construction() => vm.HeaderChoices.Single(choice => choice.Key == "headerConstruction");
            var structural = Construction().Options.Single(option => option.Value.Contains("Structural", StringComparison.OrdinalIgnoreCase)).Value;
            Construction().SelectedValue = structural;
            Assert.Equal(RackCad.Application.Systems.Selective.SelectiveFormedOnlyBinding.PostRefusalText, vm.Message);
            Assert.Equal(RackCad.Domain.RackFrames.FrameConstruction.Formed, vm.Draft.HeaderConstruction);

            Assert.True(Element(vm, "kPost").Unlink());
            Construction().SelectedValue = structural;
            Assert.Equal((true, SelectiveEditorViewModel.StructuralPostText), (Element(vm, "kPost").IsReadOnly, Element(vm, "kPost").Hint));
        }

        [Fact]
        public void AFrontIsLeftInBlankByItsVariableAndTheLastActiveOneIsNot()
        {
            var vm = Editor();
            vm.ClickCell(0, 0, control: false, shift: false);
            Enter(Element(vm, "fBlank"), "=SI");
            Assert.Equal((false, true), (vm.Draft.Matrix.IsActive(0), vm.Draft.Matrix.IsActive(1)));
            Assert.Equal(new[] { "dynamic.front.blank@1" }, Linked(vm));

            vm.SetFrontBlank(0, false); // its button, round the variable
            Assert.False(vm.Draft.Matrix.IsActive(0));
            Assert.StartsWith("Frente en blanco de F1: lo gobierna la variable de proyecto «SI».", vm.Message);

            vm.ClickCell(1, 0, control: false, shift: false);
            Assert.Equal(DynamicFrontActivation.AllBlankMessage, Refused(Element(vm, "fBlank"), "=SI"));
            Assert.Equal(DynamicFrontActivation.AllBlankMessage, Refused(Element(vm, "fronts"), "1")); // and the count does not leave only the one in blank
            Assert.Equal(2, vm.Draft.Matrix.Count);
        }

        [Fact]
        public void ThePitchAndTheRollerAreCheckedTogetherAndThePeraltesAgainstTheCatalog()
        {
            var vm = Editor();
            vm.ClickCell(0, 0, control: false, shift: false);
            Assert.Contains("menor que su rodillo: mínimo 2 in", Refused(Element(vm, "bPitch"), "=X/50"));
            Assert.Contains("número entero de pulgadas", Refused(Element(vm, "bPitch"), "=X/20"));
            Enter(Element(vm, "bPitch"), "=X/25");
            Assert.Equal(2.0, vm.Draft.Matrix.Fronts[0].RollerPitch);
            Assert.Contains("cambia antes el paso", Refused(Element(vm, "bRollerLink"), "=RODILLO"));

            // By hand, the pitch of its roller is written as nothing, linked or not: the bed and its line of the BOM stay as before.
            Write(Plain(vm, "bPitch"), "2");
            Assert.Equal((null, 0), (vm.Draft.Matrix.Fronts[0].RollerPitch, Linked(vm).Length));
            Enter(Element(vm, "bPitch"), "=X/25");

            Assert.Contains("debe ser uno del catálogo", Refused(Element(vm, "cInter"), "=X"));
            Enter(Element(vm, "cInter"), "=X/10");
            Assert.Equal(5.0, vm.Draft.Matrix.Fronts[0].Cells[0].IntermediateBeamDepth);
            Assert.Equal(new[] { "dynamic.cell.intermediatePeralte@1.1", "dynamic.front.rollerPitch@1" }, Linked(vm));
        }

        [Fact]
        public void TheLengthOfAFrontWhoseLevelsDifferSaysItVaries()
        {
            var vm = Editor();
            vm.Draft.Matrix.Fronts[0].Cells[1].BeamLengthOverride = 130.0; // the classic editor writes it by level
            Assert.True(vm.Draft.Recompose(), vm.Draft.LastError);
            vm.ClickCell(0, 0, control: false, shift: false);
            Assert.Equal((string.Empty, "Varía"), (Plain(vm, "fLength").Text, Plain(vm, "fLength").Hint));
            Enter(Element(vm, "fLength"), "=X*3");
            Assert.All(vm.Draft.Matrix.Fronts[0].Cells.Take(3), cell => Assert.Equal(150.0, cell.BeamLengthOverride));
        }

        /// <summary>I-76 with variables: a template of fixed height gives the height; the variable of before stays, says so and can be unlinked.</summary>
        [Fact]
        public void ATemplateOfFixedHeightPutsTheVariableOfTheHeightToSleep()
        {
            var vm = Editor();
            Enter(Element(vm, "manual"), "=X*6");
            vm.Draft.CabeceraTemplate = new RackCad.Domain.RackFrames.DrawingCabeceraTemplate
            {
                Id = "t1", Name = "Reforzada",
                Cabecera = new RackCad.Application.RackFrames.RackFrameConfigurationFactory(UiSupport.LoadCatalogSafe()).Build(
                    RackCad.Application.RackFrames.RackFrameTemplateCatalog.FindStandardOrDefault(), vm.Draft.PostCatalogId, 480.0, 36.0),
            };
            Assert.True(vm.Draft.Recompose(), vm.Draft.LastError);
            vm.TakeVariables(Register());
            Assert.Equal((true, "La da la plantilla «Reforzada»."), (Element(vm, "manual").IsReadOnly, Element(vm, "manual").Hint));
            Assert.Equal(480.0, vm.Draft.HeaderHeight);

            Assert.True(Element(vm, "manual").Unlink());
            Assert.Empty(Linked(vm));
            Assert.Equal(("480", true), (Plain(vm, "manual").Text, Plain(vm, "manual").IsReadOnly));
            Assert.IsNotType<SelectiveElementFieldItem>(Plain(vm, "manual")); // nothing to link while the template gives it
        }

        /// <summary>I-74 Lote 25 (ADR-0078): a template with a peralte of its own gives it; the variable of before stays, says so and can be unlinked.</summary>
        [Fact]
        public void ATemplateWithItsOwnPeraltePutsTheVariableOfThePeralteToSleep()
        {
            var vm = Editor();
            Enter(Element(vm, "peralte"), "=X/10");
            Assert.Equal(5.0, vm.Draft.PostPeralte);
            var cabecera = new RackCad.Application.RackFrames.RackFrameConfigurationFactory(UiSupport.LoadCatalogSafe()).Build(
                RackCad.Application.RackFrames.RackFrameTemplateCatalog.FindStandardOrDefault(), vm.Draft.PostCatalogId, 480.0, 36.0);
            cabecera.PostPeralte = 4.0;
            vm.Draft.CabeceraTemplate = new RackCad.Domain.RackFrames.DrawingCabeceraTemplate { Id = "t1", Name = "Reforzada", OwnPostPeralte = true, Cabecera = cabecera };
            Assert.True(vm.Draft.Recompose(), vm.Draft.LastError);
            vm.TakeVariables(Register());

            Assert.Equal((true, "Lo da la plantilla «Reforzada»."), (Element(vm, "peralte").IsReadOnly, Element(vm, "peralte").Hint));
            Assert.Equal(4.0, vm.Draft.System.PostPeralte, 6);
            Assert.Equal(5.0, vm.Draft.PostPeralte); // the one of the rack stays, for when it leaves the template

            Assert.True(Element(vm, "peralte").Unlink());
            Assert.Equal(("4", true), (Plain(vm, "peralte").Text, Plain(vm, "peralte").IsReadOnly));
            Assert.IsNotType<SelectiveElementFieldItem>(Plain(vm, "peralte")); // nothing to link while the template gives it

            vm.Draft.CabeceraTemplate.OwnPostPeralte = false; // the one of each rack: the variable of the rack may give it again
            Assert.True(vm.Draft.Recompose(), vm.Draft.LastError);
            vm.TakeVariables(Register());
            Enter(Element(vm, "peralte"), "=X/10");
            Assert.Equal(5.0, vm.Draft.System.PostPeralte, 6);
        }

        [Fact]
        public void AVariableOfAnotherKindOrAValueTheFieldDoesNotTakeIsRefusedInItsField()
        {
            var vm = Editor();
            // Since the Lote 26 (ADR-0080) a number and a length are one kind: the variable of another kind is the Sí/No.
            Assert.StartsWith("«SI» da Sí o No", Refused(Element(vm, "fronts"), "=SI"));
            Assert.StartsWith("«SI» da Sí o No", Refused(Element(vm, "depth"), "=SI"));
            Assert.Equal(LinkedPropertyEditSession.NoUnitMessage, Refused(Element(vm, "fronts"), "2[m]"));
            Assert.Contains("número de posiciones de fondo", Refused(Element(vm, "deep"), "=N-2"));
            Refused(Element(vm, "clear"), "=X*-1");

            // One the rack cannot be made with: nothing changes, and the field says why.
            var shifted = Editor(start: 3);
            Assert.Equal("Los frentes con el menor número de fondos deben compartir la misma posición inicial.", Refused(Element(shifted, "deep"), "=N+2"));
            foreach (var editor in new[] { vm, shifted }) Assert.Equal((false, 0), (editor.IsDirty, Linked(editor).Length));
        }

        [Fact]
        public void OneCellTakesItsVariableAndTheFieldOfTheRackSaysItVaries()
        {
            var vm = Editor();
            vm.ClickCell(1, 0, control: false, shift: false);
            Enter(Element(vm, "cClear"), "=X/10");
            Assert.Equal(new[] { "dynamic.cell.clear@2.1" }, Linked(vm));

            var rack = Element(vm, "clear");
            Assert.Equal("Varía: hay valores con una variable o una fórmula", rack.SourceText);
            Assert.True(rack.CanUnlink);

            // Another cell shows its own number; a number in the linked one takes its link away, and only that one.
            vm.ClickCell(0, 0, control: false, shift: false);
            Assert.False(Element(vm, "cClear").IsLinked);
            vm.ClickCell(1, 0, control: false, shift: false);
            Assert.True(Element(vm, "cClear").IsLinked);
            Write(Plain(vm, "cClear"), "8");
            Assert.Empty(Linked(vm));
            Assert.Equal(8.0, vm.Draft.Matrix.Fronts[1].Cells[0].ClearHeight);
        }

        [Fact]
        public void UnlinkingSeveralKeepsTheNumberOfEachOne()
        {
            var vm = Editor();
            vm.ClickCell(0, 0, control: false, shift: false);
            Enter(Element(vm, "cClear"), "=X/10");
            vm.ClickCell(1, 0, control: false, shift: false);
            Enter(Element(vm, "cClear"), "=X/5");

            Assert.True(Element(vm, "clear").Unlink());
            Assert.Empty(Linked(vm));
            Assert.Equal((5.0, 10.0), (vm.Draft.Matrix.Fronts[0].Cells[0].ClearHeight, vm.Draft.Matrix.Fronts[1].Cells[0].ClearHeight));
        }

        /// <summary>The links leave with their element, and the fields of the structure do not bring them back.</summary>
        [Fact]
        public void AFrontThatLeavesTakesItsLinks()
        {
            var vm = Editor();
            Enter(Element(vm, "positions"), "=N");
            Write(Plain(vm, "fronts"), "1");
            Assert.Equal(new[] { "dynamic.front.lanes@1" }, Linked(vm));
            Write(Plain(vm, "fronts"), "2");
            Assert.Equal(new[] { "dynamic.front.lanes@1" }, Linked(vm));
        }

        // ------------------------------------------------------------------ the boundaries

        [Fact]
        public void ATextThatIsNotConfirmedStopsEveryWrite()
        {
            var vm = Editor();
            Write(Plain(vm, "weight"), "1200");
            Assert.True(vm.CanUpdate);

            Element(vm, "clear").Type("=X/10");
            Assert.True(vm.IsDirty);
            Assert.False(vm.CanUpdate);
            Assert.StartsWith("Claro libre: ", vm.UpdateBlockedText);

            Element(vm, "clear").Cancel();
            Assert.True(vm.CanUpdate, vm.UpdateBlockedText);
            Assert.Empty(Linked(vm));
        }

        [Fact]
        public void OtherCellsDropATextThatWasNotConfirmedAndItIsSaid()
        {
            var vm = Editor();
            vm.ClickCell(0, 0, control: false, shift: false);
            Element(vm, "cClear").Type("=X/10");

            vm.ClickCell(1, 0, control: false, shift: false);
            Assert.StartsWith("Se descartó lo escrito sin confirmar en «Claro libre»", vm.Message);
            Assert.False(vm.IsDirty);
            Assert.Equal("Sin cambios que escribir.", vm.UpdateBlockedText);
            Assert.Empty(Linked(vm));
        }

        [Fact]
        public void DiscardGoesBackToTheNumbersAndTheSources()
        {
            var vm = Editor();
            var before = Json(vm.Draft);
            Enter(Element(vm, "levels"), "=N+1");
            Enter(Element(vm, "depth"), "=X");
            Element(vm, "weight").Type("=PESO");

            vm.Discard();
            if (vm.IsDirty) vm.Discard();

            Assert.Equal(before, Json(vm.Draft));
            Assert.Equal("Limpio", vm.StatusText);
            Assert.False(Element(vm, "depth").IsLinked);
            Assert.Equal("48", Element(vm, "depth").Text);
            Assert.False(Element(vm, "weight").IsPending);
        }

        [Fact]
        public void AStructuralCabeceraDoesNotTakeALinkedPeralteAndSaysTheWayOut()
        {
            var vm = Editor();
            Enter(Element(vm, "peralte"), "=X/10");
            var construction = vm.HeaderChoices.Single(choice => choice.Key == "headerConstruction");
            var structural = construction.Options.Single(option => option.Value.Contains("Structural", StringComparison.OrdinalIgnoreCase));

            construction.SelectedValue = structural.Value;

            Assert.Equal(RackCad.Application.Systems.Selective.SelectiveFormedOnlyBinding.RefusalText, vm.Message);
            Assert.Equal(new[] { "dynamic.postPeralte" }, Linked(vm));
            Assert.True(Element(vm, "peralte").IsLinked);

            Assert.True(Element(vm, "peralte").Unlink());
            vm.HeaderChoices.Single(choice => choice.Key == "headerConstruction").SelectedValue = structural.Value;
            Assert.Equal(RackCad.Domain.RackFrames.FrameConstruction.StructuralBolted, vm.Draft.HeaderConstruction);
            Assert.True(Element(vm, "peralte").IsReadOnly);
        }

        /// <summary>I-76 with variables: a template of the drawing stays when a variable changes the rack, and the links stay when a template is chosen.</summary>
        [Fact]
        public void ATemplateOfTheDrawingAndTheVariablesOfTheRackLiveTogether()
        {
            var vm = Editor();
            Enter(Element(vm, "levels"), "=N");
            Enter(Element(vm, "peralte"), "=X/10");
            var catalog = UiSupport.LoadCatalogSafe();
            vm.SetDrawingTemplates(new[]
            {
                new RackCad.Domain.RackFrames.DrawingCabeceraTemplate
                {
                    Id = "t1", Name = "Reforzada",
                    Cabecera = new RackCad.Application.RackFrames.RackFrameConfigurationFactory(catalog).Build(
                        RackCad.Application.RackFrames.RackFrameTemplateCatalog.FindStandardOrDefault(), vm.Draft.PostCatalogId, 480.0, 36.0),
                },
            });
            var choice = vm.HeaderChoices.Single(item => item.Key == "cabeceraTemplate");
            choice.SelectedValue = choice.Options.Single(option => option.Label == "Reforzada").Value;

            Assert.Equal("t1", vm.Draft.Design.CabeceraTemplate?.Id);
            Assert.Equal(new[] { "dynamic.front.levels@1", "dynamic.front.levels@2", "dynamic.postPeralte" }, Linked(vm));
            Assert.Equal((3, 5.0), (vm.Draft.Matrix.Fronts[1].LoadLevels, vm.Draft.PostPeralte));

            vm.TakeVariables(Register(x: 40.0, n: 4.0));
            Assert.Equal((4, 4.0, "t1"), (vm.Draft.Matrix.Fronts[1].LoadLevels, vm.Draft.PostPeralte, vm.Draft.Design.CabeceraTemplate?.Id));
            Assert.Equal(3, Linked(vm).Length);
            Assert.False(vm.MessageIsError, vm.Message);
        }

        /// <summary>The variables read again: the list is the one of now, and a text that was not confirmed stays.</summary>
        [Fact]
        public void TheListOfTheFieldsIsTheOneOfTheLastRead()
        {
            var vm = Editor();
            Element(vm, "depth").Type("=NUEVA");
            Assert.False(Element(vm, "depth").CommitByEnter());

            vm.TakeVariables(Variables(Length(VarX, "X", 50.0), Length(VarW, "NUEVA", 46.0)));
            Assert.Equal("=NUEVA", Element(vm, "depth").Text);
            Assert.True(Element(vm, "depth").CommitByEnter(), Element(vm, "depth").Error);
            Assert.Equal(46.0, vm.Draft.PalletDepth);
            Assert.Equal(new[] { "dynamic.palletDepth" }, Linked(vm));
        }
    }
}
