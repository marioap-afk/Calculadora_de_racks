#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.Cantilever;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Cantilever;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 20 (ADR-0064): the fields of a Cantilever in the editor of the window, governed by a variable: the ones of the line, the default
    /// arm, and the arms of the cells of the selection. With the variables or without them, what is done by hand does what it always did.
    /// </summary>
    public sealed class CantileverLinkFieldsTests
    {
        internal const string ColumnW = "AISC-W-W10X33";
        internal const string OtherW = "AISC-W-W12X26";
        internal const string ArmHss = "AISC-HSS-RECT-HSS4X4X_250";
        internal const string OtherHss = "AISC-HSS-RECT-HSS6X4X_250";

        internal static readonly StructuralSectionCatalog Catalog = new CsvStructuralSectionCatalogProvider(CatalogDirectory.Resolve()).Load();

        private static ProjectVariableDocument Variable(int n, string name, VariableType type, double? value, string? text = null) => new ProjectVariableDocument
        {
            VariableId = "5d1f2a3b-4c6e-4a7d-9b8f-0e2c4a6b8d" + n.ToString("00"), Name = name, Type = type.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = text == null ? "literal" : "choice", Value = value, Text = text },
        };

        /// <summary>X (100 in), N (4), SI, and the lists of the profiles, the side, the body and the end of an arm, and the brace.</summary>
        internal static ProjectVariablesReadResult Register(double x = 100.0, double n = 4.0, bool yes = true, string arm = OtherHss, string column = OtherW)
            => Variables(Variable(1, "X", VariableType.Length, x), Variable(2, "N", VariableType.Number, n), Variable(3, "SI", VariableType.Boolean, yes ? 1.0 : 0.0),
                Variable(4, "COLUMNA", VariableType.ChoiceProfile, null, column), Variable(5, "BRAZO", VariableType.ChoiceProfile, null, arm),
                Variable(6, "LADO", VariableType.ChoiceArmSide, null, "NegativeY"), Variable(7, "EXTREMO", VariableType.ChoiceArmEnd, null, "Cap"),
                Variable(8, "TENSOR", VariableType.ChoiceBraceKind, null, "StructuralSection"), Variable(9, "ANGULO", VariableType.ChoiceProfile, null, Brace));

        /// <summary>An angle or a channel of the catalogue, for the structural brace.</summary>
        private static string Brace => StructuralSectionSearch.Choices(Catalog).First(section => CantileverDraftEditor.BraceFamilies.Contains(section.Family)).Id.Value;

        /// <summary>3 stations at 96 in, 3 levels with a clear of 24, W10X33 with a base of 48 in and an arm HSS4X4X1/4 of 36 in.</summary>
        internal static CantileverDraftEditor Draft(bool doubleFace = false)
        {
            var draft = CantileverDraftEditor.CreateNew(Catalog);
            void Put(CantileverLineField field, string text) => Assert.Null(draft.Write(field, text));
            Put(CantileverLineField.StationCount, "3");
            Put(CantileverLineField.Spacing, "96");
            Put(CantileverLineField.LevelCount, "3");
            Put(CantileverLineField.ClearHeight, "24");
            if (doubleFace) Put(CantileverLineField.FaceMode, "Double");
            Put(CantileverLineField.ColumnSection, ColumnW);
            Put(CantileverLineField.BaseLength, "48");
            Assert.Null(draft.WriteArm(null, CantileverArmField.Section, ArmHss));
            Assert.Null(draft.WriteArm(null, CantileverArmField.CutLength, "36"));
            Assert.True(draft.IsResolved);
            var design = draft.Design;
            design.Id = new Guid("5d1f2a3b-4c6e-4a7d-9b8f-0e2c4a6b8dff"); // the same one in every draft, to compare them
            draft.Load(design, "CAN 1");
            return draft;
        }

        internal static string Json(CantileverDraftEditor draft) => new RackProjectStore().Serialize(RackProject.ForCantilever(draft.Design));

        internal static CantileverEditorViewModel Editor(bool doubleFace = false, bool linkable = true)
            => new CantileverEditorViewModel(Draft(doubleFace), "CAN-1", _ => { }, linked: linkable ? LinkedPropertyOptions.ForCantilever(Register(), out _) : null);

        private static IEnumerable<IEnumerable<object>> Lists(CantileverEditorViewModel vm) => new IEnumerable<object>[]
        {
            vm.StructureItems, vm.FaceItems, vm.PieceItems, vm.LevelItems, vm.DrawingItems, vm.ColumnItems, vm.BaseItems, vm.BaseThicknessItems, vm.PunchItems,
            vm.DefaultArmBodyItems, vm.DefaultArmPlateItems, vm.DefaultArmEndItems, vm.SeparatorItems, vm.BraceItems, vm.BracingItems, vm.InspectorItems,
            vm.InspectorPlateItems, vm.InspectorEndItems,
        };

        internal static IEnumerable<object> All(CantileverEditorViewModel vm) => Lists(vm).SelectMany(list => list);

        internal static DynamicFieldItem Plain(CantileverEditorViewModel vm, string key) => Assert.Single(All(vm).OfType<DynamicFieldItem>(), field => field.Key == key);

        // I-74 Lote 23: the field of the variable of a choice, a box or a profile is under it.
        internal static SelectiveLinkedFieldItem Element(CantileverEditorViewModel vm, string key)
            => ListVariables.Find(All(vm), key) ?? Assert.IsType<SelectiveElementFieldItem>(Plain(vm, key)).Linked;

        private static CantileverChoiceItem Choice(CantileverEditorViewModel vm, string key) => Assert.Single(All(vm).OfType<CantileverChoiceItem>(), item => item.Key == key);

        private static CabeceraCheckItem Check(CantileverEditorViewModel vm, string key) => Assert.Single(All(vm).OfType<CabeceraCheckItem>(), item => item.Key == key);

        private static CantileverSectionPickerItem Picker(CantileverEditorViewModel vm, string key)
            => Assert.Single(All(vm).OfType<CantileverSectionPickerItem>(), item => item.Key == key);

        internal static string[] Linked(CantileverEditorViewModel vm) => vm.Draft.Design.ValueLinks.Keys.OrderBy(token => token, StringComparer.Ordinal).ToArray();

        private static string KeyOf(object item) => item switch
        {
            DynamicFieldItem field => field.Key,
            CantileverChoiceItem choice => choice.Key,
            CabeceraCheckItem check => check.Key,
            CantileverSectionPickerItem picker => picker.Key,
            _ => throw new InvalidOperationException(item.GetType().Name),
        };

        // ------------------------------------------------------------------ which fields

        [Fact]
        public void WithTheVariablesEveryFieldIsLinkableAndEachControlHasItsOwnUnderIt()
        {
            var plain = Editor(linkable: false);
            Assert.DoesNotContain(All(plain), item => item is SelectiveElementFieldItem);

            foreach (var doubleFace in new[] { false, true })
            {
                var vm = Editor(doubleFace);
                var fields = All(vm).OfType<DynamicFieldItem>().Where(field => !(field is SelectiveElementFieldItem)).Select(field => field.Key).ToArray();
                Assert.Equal(new[] { "def.stop", "insp.stop" }, fields.OrderBy(key => key, StringComparer.Ordinal)); // they exist only with «Placa con tope»

                // Each choice, box or profile keeps its control, with the field of its variable under it (I-74 Lote 23).
                foreach (var item in All(vm).Where(item => item is not DynamicFieldItem))
                {
                    if (KeyOf(item) is "HeightMode" or "PanelCountMode") Assert.Null(ListVariables.Of(item)); // theirs is the one of their number
                    else Assert.Equal(KeyOf(item) + ".link", ListVariables.Of(item)?.Key);
                }

                Assert.Empty(ListVariables.Under(All(plain)));

                Assert.Equal("Limpio", vm.StatusText);
                Assert.All(All(vm).OfType<SelectiveElementFieldItem>(), field => Assert.False(field.Linked.ShowsSource));
                foreach (var list in Lists(vm)) Assert.Equal(list.Count(), list.Select(KeyOf).Distinct().Count());
            }
        }

        /// <summary>With the end plate of a variable, the thickness and the height of the stop are written before the variable puts them.</summary>
        [Theory]
        [InlineData("def")]
        [InlineData("insp")]
        public void TheHeightOfAStopIsWrittenBeforeItsVariablePutsIt(string arm)
        {
            var none = Variables(Variable(1, "X", VariableType.Length, 3.0), Variable(7, "EXTREMO", VariableType.ChoiceArmEnd, null, "None"));
            var vm = new CantileverEditorViewModel(Draft(), "CAN-1", _ => { }, linked: LinkedPropertyOptions.ForCantilever(none, out _));
            if (arm == "insp") vm.ClickCell(new CantileverLineCell(0, 0, CantileverArmSide.PositiveY), control: false, shift: false);
            Assert.IsNotType<SelectiveElementFieldItem>(Plain(vm, arm + ".stop"));
            Assert.True(Plain(vm, arm + ".endT").IsReadOnly);

            Enter(Element(vm, arm + ".end.link"), "=EXTREMO");
            Assert.Equal("Se usa cuando su variable ponga «Placa con tope».", Plain(vm, arm + ".stop").Hint);
            Enter(Element(vm, arm + ".stop"), "=X");
            Enter(Element(vm, arm + ".endT"), "0.25");
            Assert.Equal((2, true), (Linked(vm).Length, vm.CanUpdate)); // the thickness is a number

            vm.TakeVariables(Variables(Variable(1, "X", VariableType.Length, 3.0), Variable(7, "EXTREMO", VariableType.ChoiceArmEnd, null, "Stop")));
            var end = (arm == "def" ? vm.Draft.Design.DefaultArmTemplate : vm.Draft.Matrix.Effective(new CantileverLineCell(0, 0, CantileverArmSide.PositiveY))).EndPlate;
            Assert.Equal((CantileverArmEndPlateMode.Stop, 3.0, 0.25), (end.Mode, end.ExtraStopHeight, end.Thickness));
            Assert.Equal((string.Empty, true), (Plain(vm, arm + ".stop").Hint ?? string.Empty, vm.Draft.IsResolved));
        }

        /// <summary>A new line has no section and no cut, and they can be given to a variable before they have a value.</summary>
        [Fact]
        public void ANewLineIsMadeWithVariablesFromItsFirstField()
        {
            var vm = new CantileverEditorViewModel(CantileverDraftEditor.CreateNew(Catalog), "CAN-N", _ => { }, isNewRack: true,
                linked: LinkedPropertyOptions.ForCantilever(Register(), out _));
            Enter(Element(vm, "StationCount"), "=N");
            Enter(Element(vm, "Spacing"), "=X");
            Enter(Element(vm, "LevelCount"), "3");
            Enter(Element(vm, "ess.col.link"), "=COLUMNA");
            Enter(Element(vm, "ess.baseLen"), "=X/2");
            Enter(Element(vm, "ess.arm.link"), "=BRAZO");
            Enter(Element(vm, "ess.cut"), "=X/2.5");
            Assert.True(vm.HasMissing);
            Enter(Element(vm, "ClearHeight"), "=X/4");

            Assert.False(vm.HasMissing, string.Join(" | ", vm.MissingItems.Select(item => item.Message)));
            Assert.True(vm.Draft.IsResolved);
            var design = vm.Draft.Design;
            var template = design.StationTopology.ColumnBaseTemplate;
            Assert.Equal((4, 100.0, OtherW, 50.0), (design.StationCount, design.ColumnCentreSpacing, template.ColumnSectionId, template.Base.Length));
            Assert.Equal((OtherHss, "40"), (vm.Draft.ArmText(null, CantileverArmField.Section).Text, vm.Draft.ArmText(null, CantileverArmField.CutLength).Text));
            Assert.Equal(7, Linked(vm).Length);
        }

        // ------------------------------------------------------------------ by hand, as always

        [Theory]
        [InlineData("StationCount", "4")]
        [InlineData("Spacing", "100")]
        [InlineData("Spacing", "100,5")] // decimal comma, as the other fields of the editor
        [InlineData("LevelCount", "4")]
        [InlineData("FirstLevelPunch", "6")]
        [InlineData("ClearHeight", "30")]
        [InlineData("TopClearFactor", "0.5")]
        [InlineData("ess.baseLen", "50")]
        [InlineData("ess.cut", "40")]
        [InlineData("ColumnBottomPlate", "0.75")]
        [InlineData("BaseFrontPlate", "0.5")]
        [InlineData("BaseGusset", "0.5")]
        [InlineData("PunchDiameter", "0.5")]
        [InlineData("ConnectionPitch", "5")]
        [InlineData("ConnectionPunchesAboveBase", "4")]
        [InlineData("def.slope", "0.5")]
        [InlineData("def.punches", "3")]
        [InlineData("def.margin", "3")]
        [InlineData("BraceDiameter", "0.875")]
        [InlineData("PanelHeight", "50")]
        [InlineData("CentralGapHeight", "20")]
        [InlineData("insp.cut", "30")]
        [InlineData("insp.slope", "0.5")]
        [InlineData("insp.plate", "0.5")]
        public void ANumberByHandDoesWhatItAlwaysDid(string key, string text)
        {
            var (always, now) = (Editor(linkable: false), Editor());
            foreach (var vm in new[] { always, now }) vm.ClickCell(new CantileverLineCell(1, 1, CantileverArmSide.PositiveY), control: false, shift: false);
            Assert.Equal((Plain(always, key).Text, Plain(always, key).Hint), (Plain(now, key).Text, Plain(now, key).Hint));

            Write(Plain(always, key), text);
            Write(Plain(now, key), text);

            Assert.Equal(Json(always.Draft), Json(now.Draft));
            Assert.Equal((true, always.Message, string.Empty), (now.IsDirty, now.Message, Plain(now, key).Error));
            Assert.Empty(Linked(now));
        }

        /// <summary>A number that the line does not take changes nothing. With the variables it stays written, to correct it, as in the other systems.</summary>
        [Theory]
        [InlineData("StationCount", "1")]
        [InlineData("LevelCount", "0")]
        [InlineData("ClearHeight", "-1")]
        [InlineData("ess.cut", "")]
        [InlineData("def.punches", "1")]
        [InlineData("insp.cut", "0")]
        [InlineData("ManualHeight", "-5")]
        public void ANumberThatTheLineDoesNotTakeChangesNothing(string key, string text)
        {
            var (always, now) = (Editor(linkable: false), Editor());
            var before = Json(now.Draft);
            foreach (var vm in new[] { always, now }) Write(Plain(vm, key), text);
            Assert.Equal((before, before), (Json(always.Draft), Json(now.Draft)));
            Assert.NotEqual(string.Empty, Plain(now, key).Error);
            Assert.Equal((text, true, false), (Plain(now, key).Text, now.IsDirty, now.CanUpdate));
            Element(now, key).Cancel();
            Assert.Equal("Limpio", now.StatusText);
        }

        [Fact]
        public void TheControlsDoWhatTheyAlwaysDid()
        {
            var (always, now) = (Editor(linkable: false), Editor());
            foreach (var vm in new[] { always, now })
            {
                Assert.Null(Choose(vm, "FaceMode", "Double"));
                Assert.Null(Choose(vm, "HeightMode", "Manual"));
                Check(vm, "PlantaArms").IsChecked = !Check(vm, "PlantaArms").IsChecked;
                Check(vm, "BaseFollowsColumn").IsChecked = false;
                Pick(vm, "col.base", OtherW);
                Pick(vm, "insp.section", OtherHss);
                Assert.Null(Choose(vm, "def.end", "Cap"));
                Assert.Null(Choose(vm, "BraceKind", "StructuralSection"));
            }

            Assert.Equal(Json(always.Draft), Json(now.Draft));
            Assert.Empty(Linked(now));
        }

        private static string? Choose(CantileverEditorViewModel vm, string key, string value)
        {
            Choice(vm, key).Choose(value);
            var error = Choice(vm, key).Error;
            return error.Length == 0 ? null : error;
        }

        internal static void Pick(CantileverEditorViewModel vm, string key, string id)
        {
            var picker = Picker(vm, key);
            if (!picker.IsOpen) picker.Toggle();
            picker.SearchText = id.Split('-').Last();
            picker.Choose(picker.Choices.First(choice => choice.Id == id));
            Assert.Equal(string.Empty, picker.Error);
        }

        // ------------------------------------------------------------------ with a variable

        [Theory]
        [InlineData("Spacing", "=X", "cantilever.spacing", 100.0)]
        [InlineData("StationCount", "=N", "cantilever.stations", 4.0)]
        [InlineData("ess.cut", "=X * 0.4", "cantilever.defaultArm.cutLength", 40.0)]
        [InlineData("def.cut", "=X * 0.4", "cantilever.defaultArm.cutLength", 40.0)]
        public void AFieldShowsItsFormulaAndTheLineHasWhatItGives(string key, string formula, string property, double value)
        {
            var vm = Editor();
            Enter(Element(vm, key), formula);
            Assert.Equal(new[] { property }, Linked(vm));
            Assert.Equal((formula, true), (Element(vm, key).Text, Element(vm, key).ShowsSource));
            Assert.Equal(value, vm.Draft.ValueOf(PropertyId.Parse(property)));
            foreach (var same in new[] { "ess.cut", "def.cut" }.Where(_ => key.EndsWith(".cut"))) Assert.Equal(formula, Element(vm, same).Text); // the two places of the default arm
            Assert.Equal("Modificado", vm.StatusText);

            vm.Discard();
            if (vm.IsDirty) vm.Discard();
            Assert.Empty(Linked(vm));
            Assert.False(Element(vm, key).ShowsSource);
            Assert.Equal("Limpio", vm.StatusText);
        }

        /// <summary>
        /// A choice or a profile that a variable gives says «Variable…», and another value chosen in it takes the variable away (I-74 Lote 23,
        /// ADR-0068); a box that a variable gives is read only, until it is unlinked.
        /// </summary>
        [Fact]
        public void AControlWithAVariableSaysSoAndAnotherValueByHandTakesItAway()
        {
            var vm = Editor();
            Enter(Element(vm, "SingleSide.link"), "=LADO");
            Enter(Element(vm, "PlantaArms.link"), "=SI");
            Enter(Element(vm, "col.section.link"), "=COLUMNA");
            Enter(Element(vm, "def.end.link"), "=EXTREMO");
            Enter(Element(vm, "BraceKind.link"), "=TENSOR");

            var (side, arms, column, end, brace) = (Choice(vm, "SingleSide"), Check(vm, "PlantaArms"), Picker(vm, "col.section"), Choice(vm, "def.end"), Choice(vm, "BraceKind"));
            Assert.Equal((true, false, true, true, true), (side.IsEnabled, arms.IsEnabled, column.IsEnabled, end.IsEnabled, brace.IsEnabled));
            Assert.All(new[] { side, end, brace }, choice => Assert.Equal(ListVariable.Value, Assert.Single(choice.Options, option => option.IsSelected).Value));
            Assert.True(column.Variable!.IsOpen);
            Assert.True(Picker(vm, "ess.col").Variable!.IsLinked); // the same profile, in «Lo esencial», says so too
            Assert.Equal((CantileverArmSide.NegativeY, OtherW), (vm.Draft.Design.StationTopology.SingleSide, vm.Draft.Design.StationTopology.ColumnBaseTemplate.ColumnSectionId));
            Assert.Contains("W12X26", column.ShownText);

            // The plate of the end exists now, and the brace of a rod left its place to the one of a profile.
            Element(vm, "def.endT");
            Assert.DoesNotContain(All(vm).OfType<DynamicFieldItem>(), field => field.Key == "BraceDiameter");
            Enter(Element(vm, "tens.section.link"), "=ANGULO");
            Assert.Equal(6, Linked(vm).Length);

            Element(vm, "SingleSide.link").Unlink();
            Assert.True(Choice(vm, "SingleSide").IsEnabled);
            Assert.Equal(CantileverArmSide.NegativeY, vm.Draft.Design.StationTopology.SingleSide); // unlinked, it keeps what it had
            Assert.NotEqual(ListVariable.Value, Assert.Single(Choice(vm, "SingleSide").Options, option => option.IsSelected).Value);

            // Another end chosen by hand: its variable goes.
            var other = Choice(vm, "def.end").Options.First(option => option.Value != ListVariable.Value && !option.IsSelected).Value;
            Assert.Null(Choose(vm, "def.end", other));
            Assert.DoesNotContain(Linked(vm), token => token.Contains("defaultArm.end", StringComparison.Ordinal));
            Assert.Equal(other, Assert.Single(Choice(vm, "def.end").Options, option => option.IsSelected).Value);
        }

        [Fact]
        public void ADoubleFaceLocksItsSide()
        {
            var vm = Editor();
            Enter(Element(vm, "FaceMode.link"), "=SI");
            Assert.Equal(CantileverStationFaceMode.Double, vm.Draft.Design.StationTopology.FaceMode);
            Assert.True(vm.ShowLadoScope);
            Assert.False(Choice(vm, "SingleSide").IsEnabled);
            var side = Element(vm, "SingleSide.link");
            Assert.Equal((true, "Con doble cara se usan los dos lados."), (side.IsReadOnly, side.Hint));
            Assert.False(side.OffersOpen);
        }

        /// <summary>The height and the count of panels: empty is «Automática», and a number or a variable makes it manual.</summary>
        [Theory]
        [InlineData("ManualHeight", "HeightMode", "=X * 2", "cantilever.manualHeight")]
        [InlineData("ManualPanelCount", "PanelCountMode", "=N - 2", "cantilever.panelCount")]
        public void AnEmptyNumberIsAutomatic(string key, string mode, string formula, string property)
        {
            var vm = Editor();
            Assert.False(Plain(vm, key).IsReadOnly);
            Assert.StartsWith("Vacía: ", Plain(vm, key).Hint);
            Enter(Element(vm, key), formula);
            Assert.Equal(new[] { property }, Linked(vm));
            Assert.Equal(("Manual", false), (Assert.Single(Choice(vm, mode).Options, option => option.IsSelected).Value, Choice(vm, mode).IsEnabled));

            Element(vm, key).Unlink();
            Assert.Empty(Linked(vm));
            Assert.Equal("Automatic", Assert.Single(Choice(vm, mode).Options, option => option.IsSelected).Value);
            Assert.True(Choice(vm, mode).IsEnabled);
        }

        // ------------------------------------------------------------------ the arms of the matrix

        [Fact]
        public void TheInspectorLinksTheArmsOfTheSelection()
        {
            var vm = Editor();
            vm.ClickCell(new CantileverLineCell(0, 0, CantileverArmSide.PositiveY), control: false, shift: false);
            vm.ClickCell(new CantileverLineCell(1, 2, CantileverArmSide.PositiveY), control: true, shift: false);
            Enter(Element(vm, "insp.cut"), "=X * 0.4");
            Enter(Element(vm, "insp.section.link"), "=BRAZO");
            Assert.Equal(new[] { "cantilever.arm.cutLength@1.1.1", "cantilever.arm.cutLength@2.3.1", "cantilever.arm.section@1.1.1", "cantilever.arm.section@2.3.1" }, Linked(vm));
            Assert.True(Picker(vm, "insp.section").Variable!.IsOpen);

            // One of them and another one that has it by hand: some follow a variable, and the profile is not chosen here until «Desvincular»
            // (I-74 Lote 23): a profile chosen here would take the variable away unseen.
            vm.ClickCell(new CantileverLineCell(2, 0, CantileverArmSide.PositiveY), control: true, shift: false);
            Assert.False(Picker(vm, "insp.section").IsEnabled);
            Assert.True(Element(vm, "insp.section.link").ShowsUnlink);

            // Another cell: the field is of that one, and a text that was not confirmed is dropped and said.
            Element(vm, "insp.cut").Type("33");
            Assert.True(vm.IsDirty);
            vm.ClickCell(new CantileverLineCell(2, 2, CantileverArmSide.PositiveY), control: false, shift: false);
            Assert.Equal("36", Element(vm, "insp.cut").Text);
            Assert.StartsWith("Se descartó lo escrito sin confirmar en «", vm.Message);
        }

        // ------------------------------------------------------------------ what was written and is not confirmed, and the list that is being edited

        [Fact]
        public void ATextThatIsNotConfirmedStopsTheWrites()
        {
            var vm = Editor();
            vm.SaveToLibraryAction = _ => { };
            Element(vm, "Spacing").Type("=X");
            Assert.Equal((true, false), (vm.IsDirty, vm.CanUpdate));
            Assert.Contains("Separación entre centros", vm.UpdateBlockedText);
            Assert.Equal(vm.UpdateBlockedText, vm.SaveToLibraryBlockedText);
            Assert.True(vm.CanDiscard);

            Assert.True(Element(vm, "Spacing").CommitByEnter());
            Assert.True(vm.CanUpdate, vm.UpdateBlockedText);
        }

        /// <summary>A commit never takes out of the window the control that wrote it: the list keeps its items, also when others come or go.</summary>
        [Fact]
        public void TheControlThatWritesStaysInItsList()
        {
            var vm = Editor();
            var kept = new List<object> { Choice(vm, "BraceKind"), Choice(vm, "def.end"), Plain(vm, "Spacing"), Plain(vm, "insp.cut") };
            var removed = new List<object>();
            foreach (var list in new[] { vm.BraceItems, vm.DefaultArmEndItems, vm.StructureItems, vm.InspectorItems })
                list.CollectionChanged += (_, args) => removed.AddRange((args.OldItems ?? Array.Empty<object>()).Cast<object>());

            Enter(Element(vm, "BraceKind.link"), "=TENSOR"); // the diameter goes, a profile and its variable come
            Enter(Element(vm, "def.end.link"), "=EXTREMO");
            Enter(Element(vm, "Spacing"), "=X");
            Enter(Element(vm, "insp.cut"), "=X * 0.4");
            foreach (var item in kept) Assert.DoesNotContain(item, removed);
            Assert.Equal("BraceDiameter", Assert.IsType<SelectiveElementFieldItem>(Assert.Single(removed.Where(item => item is SelectiveElementFieldItem))).Key);
            foreach (var item in kept) Assert.Contains(item, All(vm));
        }
    }
}
