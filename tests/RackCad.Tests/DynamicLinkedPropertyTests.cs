using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 15 (ADR-0064): «Lo esencial» de un Dinámico gobernado por variables. El catálogo, el documento que guarda los vínculos, el
    /// resolvedor y el borrador de la ventana. «Peralte» (X) es una longitud y «N» (Y) un número, como en los lotes del Selectivo.
    /// </summary>
    public class DynamicLinkedPropertyTests
    {
        private const string N = Y;

        internal static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        internal static ProjectVariablesDocument Register(double n = 3.0, double x = 5.0)
            => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", x), LinkedNumberTests.NumberJson(N, "N", n));

        /// <summary>Un rack nuevo con los frentes y los niveles que se pidan.</summary>
        internal static DynamicDraftEditor Draft(int fronts = 2, int levels = 3, RackCatalog catalog = null)
        {
            var draft = DynamicDraftEditor.CreateNew(catalog ?? Catalog);
            draft.Matrix.SetFrontCount(fronts);
            foreach (var front in draft.Matrix.Fronts)
            {
                front.LoadLevels = levels;
                front.EnsureCellCount(levels);
            }

            Assert.True(draft.Recompose(), draft.LastError);
            return draft;
        }

        private static LinkedPropertyEditState To(string variable, double number = 1.0)
        {
            Assert.True(VariableId.TryParse(variable, out var id));
            return LinkedPropertyEditState.Reference(number, id);
        }

        /// <summary>Vincula esas propiedades en el borrador y recompone.</summary>
        internal static void Link(DynamicDraftEditor draft, string variable, double value, params string[] tokens)
        {
            draft.SetSource(tokens.Select(PropertyId.Parse).ToList(), To(variable), value, "V");
            Assert.True(draft.Recompose(), draft.LastError);
        }

        private static EffectiveDesignResult<DynamicRackDesign> Resolve(DynamicRackDesign design, ProjectVariablesDocument register, RackCatalog catalog = null)
            => DynamicEffectiveDesign.Resolve(design, ProjectVariablesReadResult.Readable(register), catalog ?? Catalog);

        /// <summary>El catálogo del producto con un poste formado más y con dos peraltes en el larguero IN/OUT: con los del producto esas dos listas tienen una sola opción.</summary>
        internal static RackCatalog WiderCatalog { get; } = Wider();

        private static RackCatalog Wider()
        {
            var catalog = LinkedChoiceTests.WithSecondOptions(PostPeralteCommitFixture.Catalog()); // a copy: the one of the product is shared by the tests
            catalog.BeamProfiles = catalog.BeamProfiles.Select(beam =>
            {
                if (beam.Id != DynamicRackDefaults.InOutBeamCatalogId) return beam;
                var copy = JsonSerializer.Deserialize<BeamProfileCatalogEntry>(JsonSerializer.Serialize(beam));
                copy.Peraltes = "6;8";
                return copy;
            }).ToList();
            return catalog;
        }

        private static RackProject RoundTrip(DynamicRackDesign design, RackProject source = null)
        {
            var store = new RackProjectStore();
            var project = RackProject.ForDynamic(design);
            project.SourceDocument = source?.SourceDocument;
            return store.Deserialize(store.Serialize(project));
        }

        // ------------------------------------------------------------------ el catálogo

        [Fact]
        public void TheCatalogueHasEveryFieldOfTheWindow()
        {
            var types = DynamicLinkedProperties.Catalogue.ToDictionary(row => row.PropertyId.Value, row => (row.VariableType, row.Domain, row.ElementKind));
            Assert.Equal(new Dictionary<string, (VariableType, LinkedPropertyDomain, SelectivePlaceKind?)>
            {
                ["dynamic.fronts"] = (VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, null),
                ["dynamic.front.lanes"] = (VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, SelectivePlaceKind.DynamicFront),
                ["dynamic.front.levels"] = (VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, SelectivePlaceKind.DynamicFront),
                ["dynamic.front.palletsDeep"] = (VariableType.Number, LinkedPropertyDomain.WholeAtLeast2, SelectivePlaceKind.DynamicFront),
                ["dynamic.palletDepth"] = (VariableType.Length, LinkedPropertyDomain.Positive, null),
                ["dynamic.cell.palletFront"] = (VariableType.Length, LinkedPropertyDomain.Positive, SelectivePlaceKind.DynamicCell),
                ["dynamic.cell.palletHeight"] = (VariableType.Length, LinkedPropertyDomain.Positive, SelectivePlaceKind.DynamicCell),
                ["dynamic.cell.palletWeight"] = (VariableType.Number, LinkedPropertyDomain.Weight, SelectivePlaceKind.DynamicCell),
                ["dynamic.cell.clear"] = (VariableType.Length, LinkedPropertyDomain.NonNegative, SelectivePlaceKind.DynamicCell),
                ["dynamic.front.firstLevel"] = (VariableType.Length, LinkedPropertyDomain.NonNegative, SelectivePlaceKind.DynamicFront),
                ["dynamic.postPeralte"] = (VariableType.Length, LinkedPropertyDomain.Positive, null),

                // I-74 Lote 16.
                ["dynamic.headerType"] = (VariableType.ChoiceHeaderType, LinkedPropertyDomain.Choice, null), // I-74 Lote 18
                ["dynamic.post"] = (VariableType.ChoicePost, LinkedPropertyDomain.Choice, null),
                ["dynamic.manualHeight"] = (VariableType.Length, LinkedPropertyDomain.Positive, null),
                ["dynamic.separatorCount"] = (VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, null),
                ["dynamic.separatorSpacing"] = (VariableType.Length, LinkedPropertyDomain.Positive, null),
                ["dynamic.reinforced"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, null),
                ["dynamic.reinforcement"] = (VariableType.Length, LinkedPropertyDomain.Positive, null),
                ["dynamic.textScale"] = (VariableType.Number, LinkedPropertyDomain.PositiveNumber, null),
                ["dynamic.numberFronts"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, null),
                ["dynamic.numberLevels"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, null),
                ["dynamic.drawRackName"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, null),
                ["dynamic.dimensions"] = (VariableType.ChoiceDimensions, LinkedPropertyDomain.Choice, null),
                ["dynamic.dimensionsFrontal"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, null),
                ["dynamic.dimensionsLateral"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, null),
                ["dynamic.dimensionsPlanta"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, null),
                ["dynamic.front.depthStart"] = (VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, SelectivePlaceKind.DynamicFront),
                ["dynamic.front.beamLength"] = (VariableType.Length, LinkedPropertyDomain.Positive, SelectivePlaceKind.DynamicFront),
                ["dynamic.front.blank"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, SelectivePlaceKind.DynamicFront),
                ["dynamic.front.roller"] = (VariableType.ChoiceRoller, LinkedPropertyDomain.Choice, SelectivePlaceKind.DynamicFront),
                ["dynamic.front.rollerPitch"] = (VariableType.Length, LinkedPropertyDomain.WholeInches, SelectivePlaceKind.DynamicFront),
                ["dynamic.front.brakes"] = (VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, SelectivePlaceKind.DynamicFront),
                ["dynamic.front.slope"] = (VariableType.Number, LinkedPropertyDomain.NonNegativeNumber, SelectivePlaceKind.DynamicFront),
                ["dynamic.cell.inOutPeralte"] = (VariableType.Length, LinkedPropertyDomain.Positive, SelectivePlaceKind.DynamicCell),
                ["dynamic.cell.intermediatePeralte"] = (VariableType.Length, LinkedPropertyDomain.Positive, SelectivePlaceKind.DynamicCell),
                ["dynamic.safety.botaVariante"] = (VariableType.ChoiceBotaVariant, LinkedPropertyDomain.Choice, null),
                ["dynamic.safety.botaLado"] = (VariableType.ChoiceSide, LinkedPropertyDomain.Choice, null),
                ["dynamic.safetyPost.botaLado"] = (VariableType.ChoiceSide, LinkedPropertyDomain.Choice, SelectivePlaceKind.Post),
                ["dynamic.safety.lateralVariante"] = (VariableType.ChoiceLateralVariant, LinkedPropertyDomain.Choice, null),
                ["dynamic.safetyPost.lateralLado"] = (VariableType.ChoiceSide, LinkedPropertyDomain.Choice, SelectivePlaceKind.Post),
                ["dynamic.safety.desviadorVariante"] = (VariableType.ChoiceDesviadorVariant, LinkedPropertyDomain.Choice, null),
                ["dynamic.safety.desviadorLado"] = (VariableType.ChoiceSide, LinkedPropertyDomain.Choice, null),
                ["dynamic.safety.desviadorLongitud"] = (VariableType.Length, LinkedPropertyDomain.EvenIntegerAbove8, null),
                ["dynamic.safety.desviadorPrimerNivel"] = (VariableType.Length, LinkedPropertyDomain.EvenIntegerAbove8, null),
                ["dynamic.safetyPostLevel.desviador"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, SelectivePlaceKind.PostLevel),
                ["dynamic.safetyPost.defensaSalida"] = (VariableType.Length, LinkedPropertyDomain.NonNegative, SelectivePlaceKind.Post),
                ["dynamic.safetyPost.defensaEntrada"] = (VariableType.Length, LinkedPropertyDomain.NonNegative, SelectivePlaceKind.Post),
                ["dynamic.cell.guia"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, SelectivePlaceKind.DynamicCell),
            }, types);
        }

        [Theory]
        [InlineData("dynamic.palletDepth", true)]
        [InlineData("dynamic.front.levels@2", true)]
        [InlineData("dynamic.cell.clear@1.3", true)]
        [InlineData("dynamic.palletDepth@1", false)] // el rack no tiene lugar
        [InlineData("dynamic.front.levels", false)] // un frente necesita el suyo
        [InlineData("dynamic.front.levels@1.2", false)]
        [InlineData("dynamic.cell.clear@1", false)]
        [InlineData("dynamic.cell.clear@01.3", false)] // solo la forma canónica
        [InlineData("dynamic.cell.clear@0.3", false)]
        [InlineData("dynamic.otra", false)]
        [InlineData("selective.holguraVertical", false)]
        public void AnIdentityIsKnownOnlyInItsCanonicalPlace(string token, bool known)
            => Assert.Equal(known, DynamicLinkedProperties.TryGet(PropertyId.Parse(token), out _));

        [Fact]
        public void TheNamesOfEverySystemAreAskedInTheSamePlace()
        {
            Assert.Equal("Ancho de tarima de F2 · N3", SelectiveLinkedPropertyLabels.Title(PropertyId.Parse("dynamic.cell.palletFront@2.3")));
            Assert.Equal("Niveles de F1", SelectiveLinkedPropertyLabels.Title(PropertyId.Parse("dynamic.front.levels@1")));
            Assert.Equal("Profundidad de tarima", SelectiveLinkedPropertyLabels.Title(DynamicLinkedProperties.PalletDepth));
            Assert.Equal("1200 kg", SelectiveLinkedPropertyLabels.ValueText(PropertyId.Parse("dynamic.cell.palletWeight@1.1"), 1200.0));
            Assert.Equal("48 in", SelectiveLinkedPropertyLabels.ValueText(DynamicLinkedProperties.PalletDepth, 48.0));
            Assert.Equal(LinkedPropertyDomain.Weight, LinkedPropertyDomains.Of(DynamicLinkedProperties.PalletWeight));

            var cells = Enumerable.Range(0, 6).Select(level => SelectivePlace.DynamicCell(0, level).Of(DynamicLinkedProperties.Clear));
            Assert.Equal(new[] { "Claro libre (6 celdas)" }, SelectiveLinkedPropertyLabels.Grouped(cells, SelectiveLinkedPropertyLabels.Title));
        }

        [Theory]
        [InlineData(1.0, false)]
        [InlineData(2.0, true)]
        [InlineData(2.5, false)]
        [InlineData(6.0, true)]
        public void ThePositionsOfFondoAreAWholeNumberFromTwo(double value, bool accepted)
            => Assert.Equal(accepted, LinkedPropertyDomains.Accepts(LinkedPropertyDomain.WholeAtLeast2, value));

        // ------------------------------------------------------------------ el documento

        [Fact]
        public void ARackWithNoVariablesIsWrittenAsBeforeAndKeepsItsLine()
        {
            var json = new RackProjectStore().Serialize(RackProject.ForDynamic(Draft().Design));
            Assert.DoesNotContain("PropertyValues", json);
            Assert.Contains("\"SchemaVersion\": \"2.0\"", json);
        }

        [Fact]
        public void TheLinksTravelInTheDesignAndMoveTheWrapperToTheirLine()
        {
            var draft = Draft();
            Link(draft, X, 50.0, "dynamic.palletDepth", "dynamic.cell.clear@1.2");
            var back = RoundTrip(draft.Design);

            Assert.Equal("4.0", back.SourceDocument.SchemaVersion);
            Assert.Equal(new[] { "dynamic.cell.clear@1.2", "dynamic.palletDepth" }, back.DynamicDesign.ValueLinks.Keys.OrderBy(key => key, StringComparer.Ordinal));
            Assert.Equal(draft.Design.ValueLinks["dynamic.palletDepth"], back.DynamicDesign.ValueLinks["dynamic.palletDepth"]);
            Assert.Equal(50.0, back.DynamicDesign.Pallet.Depth);

            // The line is never left, also without links (ADR-0064 §3).
            back.DynamicDesign.ValueLinks.Clear();
            var without = RoundTrip(back.DynamicDesign, back);
            Assert.Equal("4.0", without.SourceDocument.SchemaVersion);
            Assert.Empty(without.DynamicDesign.ValueLinks);
        }

        [Fact]
        public void AStructuralRackWithLinksIsReadWholeOnTheirLine()
        {
            var draft = Draft();
            draft.HeaderConstruction = FrameConstruction.StructuralBolted;
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal("3.0", RoundTrip(draft.Design).SourceDocument.SchemaVersion);

            Link(draft, X, 50.0, "dynamic.palletDepth");
            var back = RoundTrip(draft.Design);
            Assert.Equal("4.0", back.SourceDocument.SchemaVersion);
            Assert.Equal(FrameConstruction.StructuralBolted, back.DynamicDesign.HeaderConstruction);
        }

        [Fact]
        public void ALaterLineIsRefusedAndWhatIsNotKnownIsKept()
        {
            var store = new RackProjectStore();
            var json = store.Serialize(RackProject.ForDynamic(Draft().Design));
            Assert.False(store.IsReadable(json.Replace("\"SchemaVersion\": \"2.0\"", "\"SchemaVersion\": \"5.0\"")));
            Assert.Throws<InvalidOperationException>(() => store.Deserialize(json.Replace("\"SchemaVersion\": \"2.0\"", "\"SchemaVersion\": \"5.0\"")));

            // A field a later version added to the Dinámico survives a save of this one.
            var read = store.Deserialize(json.Replace("\"DynamicSystem\": {", "\"DynamicSystem\": { \"DeOtraVersion\": { \"A\": 1 },"));
            var again = RackProject.ForDynamic(read.DynamicDesign);
            again.SourceDocument = read.SourceDocument;
            using var written = JsonDocument.Parse(store.Serialize(again));
            Assert.Equal(1, written.RootElement.GetProperty("DynamicSystem").GetProperty("DeOtraVersion").GetProperty("A").GetInt32());
        }

        [Fact]
        public void APushBackWithLinksIsNotReadByThisVersion()
        {
            var document = new PushBackDesignDocument { Structure = DynamicRackSystemDocument.From(Draft().Design) };
            document.Structure.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
            {
                ["pushback.palletDepth"] = SelectivePropertyValueDocument.ToProjectVariable(X),
            };
            Assert.Contains("variables", Assert.Throws<InvalidOperationException>(() => document.ToDomain()).Message);
        }

        // ------------------------------------------------------------------ el resolvedor

        [Fact]
        public void ARackWithNoLinksIsItselfWhateverTheVariablesAre()
        {
            var design = Draft().Design;
            var resolution = DynamicEffectiveDesign.Resolve(design, null, Catalog);
            Assert.Same(design, resolution.Design);
            Assert.False(resolution.Changed);
        }

        [Fact]
        public void AValueThatIsTheOneOfTheRackLeavesItAsItWasRead()
        {
            var draft = Draft();
            Link(draft, X, 50.0, "dynamic.palletDepth");
            var resolution = Resolve(draft.Design, Register(x: 50.0));
            Assert.Same(draft.Design, resolution.Design);
            Assert.False(resolution.Changed);
            Assert.Equal("Peralte", resolution.Variables[DynamicLinkedProperties.PalletDepth]);
        }

        /// <summary>Un registro con una sola variable del tipo de esa fila, que vale algo que su campo admite y que el rack nuevo no tiene.</summary>
        private static (ProjectVariablesDocument Register, double Value) Giving(DynamicLinkedProperty row, double now)
        {
            if (VariableTypes.IsChoice(row.VariableType))
            {
                var text = SelectiveChoiceOffers.Options(row.VariableType, WiderCatalog).Select(option => option.Text).First(option => !ChoiceCodes.Same(option, ChoiceCodes.TextOf(now)) && row.Refuses(ChoiceCodes.Of(option), WiderCatalog) == null);
                return (G9ContractTestSupport.Registry(LinkedChoiceTests.ChoiceJson(X, "V", row.VariableType, text)), ChoiceCodes.Of(text));
            }

            if (row.VariableType == VariableType.Boolean)
            {
                var yes = now == VariableTypes.No;
                return (G9ContractTestSupport.Registry(LinkedYesNoTests.YesNoJson(X, "V", yes)), SelectiveYesNoProperties.Of(yes));
            }

            var value = SelectivePlace.BaseOf(row.PropertyId).Value switch
            {
                "dynamic.cell.inOutPeralte" or "dynamic.cell.intermediatePeralte" =>
                    DynamicRackLevelGeometry.AllowedPeraltes(WiderCatalog, row.PropertyId.Value.Contains("inOut") ? DynamicRackDefaults.InOutBeamCatalogId : DynamicRackDefaults.IntermediateBeamCatalogId)
                        .First(peralte => Math.Abs(peralte - now) > 1e-6),
                "dynamic.front.depthStart" => 2.0,
                "dynamic.front.slope" => 0.0, // a bed with no slope is a value of its own
                "dynamic.safetyPost.defensaEntrada" => 0.0, // no defense
                _ when row.Domain == LinkedPropertyDomain.EvenIntegerAbove8 => 24.0,
                _ => row.VariableType == VariableType.Number ? 4.0 : 61.0,
            };
            return (G9ContractTestSupport.Registry(row.VariableType == VariableType.Number ? LinkedNumberTests.NumberJson(X, "V", value) : G9ContractTestSupport.Literal(X, "V", value)), value);
        }

        [Fact]
        public void EveryFieldOfTheCatalogueTakesWhatItsVariableGives()
        {
            foreach (var row in DynamicLinkedProperties.Catalogue)
            {
                var draft = Draft(catalog: WiderCatalog);
                if (row.PropertyId == DynamicLinkedProperties.DepthStart) // a front may start later only when it is the shallow one
                {
                    draft.Matrix.Fronts[1].PalletsDeep = 4;
                    Assert.True(draft.Recompose(), draft.LastError);
                }

                var at = row.ElementKind switch
                {
                    SelectivePlaceKind.DynamicCell => SelectivePlace.DynamicCell(1, 2),
                    SelectivePlaceKind.Post => SelectivePlace.Post(1),
                    SelectivePlaceKind.PostLevel => SelectivePlace.PostLevel(2, 1), // the last post: its desviador is its own
                    _ => SelectivePlace.DynamicFront(1),
                };
                var element = row.ElementKind.HasValue ? at.Of(row.PropertyId) : row.PropertyId;
                Assert.True(DynamicLinkedProperties.TryGet(element, out var there));
                var now = draft.ValueOf(element).Value;
                Link(draft, X, now, element.Value);
                Assert.Equal(now, there.Read(draft.Design, WiderCatalog)); // the document says what the draft says

                var (register, given) = Giving(there, now);
                var resolution = Resolve(RoundTrip(draft.Design).DynamicDesign, register, WiderCatalog);
                Assert.True(resolution.IsSuccess, element + ": " + resolution.Error);
                Assert.True(resolution.Changed, element.Value);
                Assert.Equal(given, there.Read(resolution.Design, WiderCatalog));
                Assert.True(resolution.Design.ValueLinks.ContainsKey(element.Value), element.Value);
                // The stored design is not touched: the drawing takes the new one only when everything is redrawn.
                Assert.NotEqual(there.Read(draft.Design, WiderCatalog), there.Read(resolution.Design, WiderCatalog));

                // Written and read again, the same value is no change.
                var again = Resolve(RoundTrip(resolution.Design).DynamicDesign, register, WiderCatalog);
                Assert.True(again.IsSuccess && !again.Changed, element.Value);

                // Opened again, any other field is still edited: the link has the number of the rack, and the change does not go round it.
                var opened = new DynamicDraftEditor(WiderCatalog);
                opened.LoadFrom(again.Design, "D", again.Variables);
                if (row.PropertyId == DynamicLinkedProperties.TextScale) opened.PalletDepth += 1.0;
                else opened.Annotations.AnnotationScale += 1.0;
                Assert.True(opened.Recompose(), element + ": " + opened.LastError);
                Assert.Equal(given, opened.ValueOf(element));
            }
        }

        [Fact]
        public void TheCountsCopyTheLastElementAndWhatLeavesGoesWithItsLinks()
        {
            var draft = Draft(fronts: 2, levels: 3);
            draft.Matrix.Fronts[1].Cells[2].PalletFront = 60.0;
            Assert.True(draft.Recompose(), draft.LastError);
            Link(draft, N, 2.0, "dynamic.fronts");
            Link(draft, N, 3.0, "dynamic.front.levels@2");
            Link(draft, X, 5.0, "dynamic.cell.clear@2.3", "dynamic.cell.clear@1.1");

            var more = Resolve(draft.Design, Register(n: 4.0)).Design;
            Assert.Equal(4, more.Fronts.Count);
            Assert.Equal(4, more.Fronts[1].LoadLevels);
            Assert.Equal(60.0, more.Fronts[1].Levels[3].PalletFront); // copy of the last level of its front
            Assert.Equal(3, more.Fronts[3].LoadLevels); // a new front copies the last one, as it was
            Assert.DoesNotContain(more.ValueLinks.Keys, key => key.Contains("@3") || key.Contains("@4") || key.EndsWith("@2.4", StringComparison.Ordinal));

            var fewer = Resolve(draft.Design, Register(n: 1.0)).Design;
            Assert.Single(fewer.Fronts);
            Assert.Equal(new[] { "dynamic.cell.clear@1.1", "dynamic.fronts" }, fewer.ValueLinks.Keys.OrderBy(key => key, StringComparer.Ordinal));
        }

        [Fact]
        public void ALinkThatGivesNothingRefusesTheRackAndNeverKeepsTheOldNumber()
        {
            var draft = Draft();
            Link(draft, X, 50.0, "dynamic.palletDepth");
            var design = draft.Design;

            var missing = Resolve(design, G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(N, "N", 3.0)));
            Assert.False(missing.IsSuccess);
            Assert.Contains("no existe en este dibujo", missing.Error);
            Assert.Null(missing.Design);

            Assert.False(DynamicEffectiveDesign.Resolve(design, null, Catalog).IsSuccess);
            Assert.False(DynamicEffectiveDesign.Resolve(design, ProjectVariablesReadResult.Absent(), Catalog).IsSuccess);

            // Of another type, out of its domain, on an element the rack does not have, and of a kind or a field of another version. The other
            // type is a Sí/No: a count takes a length since the Lote 26 (ADR-0080).
            design.ValueLinks["dynamic.front.levels@1"] = design.ValueLinks["dynamic.palletDepth"].Replace(X, H);
            Assert.Contains("exige una variable", Resolve(design, G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", 50.0),
                LinkedYesNoTests.YesNoJson(H, "SI", true))).Error);
            design.ValueLinks.Remove("dynamic.front.levels@1");
            design.ValueLinks["dynamic.cell.clear@9.1"] = design.ValueLinks["dynamic.palletDepth"];
            Assert.Contains("el rack no tiene F9 · N1", Resolve(design, Register(x: 50.0)).Error);
            design.ValueLinks.Remove("dynamic.cell.clear@9.1");
            design.ValueLinks["dynamic.deOtraVersion"] = design.ValueLinks["dynamic.palletDepth"];
            Assert.Contains("esta version no conoce", Resolve(design, Register(x: 50.0)).Error);
            design.ValueLinks.Remove("dynamic.deOtraVersion");
            design.ValueLinks["dynamic.palletDepth"] = "{\"Kind\":\"deOtraVersion\"}";
            Assert.Contains("esta version no conoce", Resolve(design, Register(x: 50.0)).Error);
        }

        [Fact]
        public void AValueOutOfTheDomainOfItsFieldRefusesTheRack()
        {
            var draft = Draft();
            Link(draft, N, 3.0, "dynamic.front.palletsDeep@1", "dynamic.front.palletsDeep@2");
            Assert.True(Resolve(draft.Design, Register(n: 4.0)).IsSuccess);
            Assert.Contains("entero mayor o igual que 2", Resolve(draft.Design, Register(n: 1.0)).Error);
            Assert.Contains("entero mayor o igual que 2", Resolve(draft.Design, Register(n: 2.5)).Error);
        }

        [Fact]
        public void ThePeralteOfAStructuralRackIsNotGoverned()
        {
            var draft = Draft();
            Link(draft, X, 4.0, "dynamic.postPeralte");
            draft.HeaderConstruction = FrameConstruction.StructuralBolted;
            Assert.False(draft.Recompose());
            Assert.Equal(SelectiveFormedOnlyBinding.RefusalText, draft.LastError);

            var design = Draft().Design;
            design.HeaderConstruction = FrameConstruction.StructuralBolted;
            design.ValueLinks["dynamic.postPeralte"] = draft.Design.ValueLinks["dynamic.postPeralte"];
            Assert.Equal(SelectiveFormedOnlyBinding.RefusalText, Resolve(design, Register(x: 4.0)).Error);
        }

        // ------------------------------------------------------------------ el borrador

        [Fact]
        public void AChangeThatGoesRoundALinkIsNotComposedAndSaysTheTwoWaysOut()
        {
            var draft = Draft();
            Link(draft, X, 10.0, "dynamic.cell.clear@1.2");
            var design = draft.Design;
            draft.Matrix.Fronts[0].Cells[1].ClearHeight = 12.0;

            Assert.False(draft.Recompose());
            Assert.Equal("Claro libre de F1 · N2: lo gobierna la variable de proyecto «V». Para cambiarlo, escribe un número en su campo o desvincúlalo.", draft.LastError);
            Assert.Same(design, draft.Design);

            draft.Matrix.Fronts[0].Cells[1].ClearHeight = 10.0;
            draft.Matrix.Fronts[0].Cells[0].ClearHeight = 12.0; // the cell beside it has no link
            Assert.True(draft.Recompose(), draft.LastError);
        }

        [Fact]
        public void ANumberByHandTakesTheLinkAndUnlinkingKeepsTheNumber()
        {
            var draft = Draft();
            var depth = new[] { DynamicLinkedProperties.PalletDepth };
            Link(draft, X, 50.0, "dynamic.palletDepth");
            Assert.True(draft.StateOf(depth).IsReference);

            draft.SetSource(depth, LinkedPropertyEditState.Literal(44.0), 44.0);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(44.0, draft.Design.Pallet.Depth);
            Assert.Empty(draft.Design.ValueLinks);

            Link(draft, X, 50.0, "dynamic.palletDepth");
            draft.Unlink(depth);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(50.0, draft.Design.Pallet.Depth);
            Assert.Empty(draft.Design.ValueLinks);
        }

        [Fact]
        public void TheFieldOfSeveralElementsShowsWhatTheyShare()
        {
            var draft = Draft(fronts: 2, levels: 2);
            var all = draft.ElementsOf(DynamicLinkedProperties.Clear,
                Enumerable.Range(0, 2).SelectMany(front => Enumerable.Range(0, 4).Select(level => SelectivePlace.DynamicCell(front, level))));
            Assert.Equal(4, all.Count); // only the ones the rack has
            Assert.Equal(LinkedPropertySourceKind.Literal, draft.StateOf(all).Source.Kind);

            draft.SetSource(all, To(X), 9.0);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.True(draft.StateOf(all).IsReference);
            Assert.Equal(4, draft.Design.ValueLinks.Count);

            draft.Unlink(all.Take(1));
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.True(draft.StateOf(all).VariesLinked);
            Assert.True(draft.StateOf(Array.Empty<PropertyId>()).IsAbsent);
        }

        [Fact]
        public void TheLinksLeaveWithTheirElementAndDoNotComeBack()
        {
            var draft = Draft(fronts: 2, levels: 3);
            Link(draft, X, 10.0, "dynamic.cell.clear@2.3", "dynamic.front.firstLevel@2");
            draft.Matrix.Fronts[1].LoadLevels = 2;
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(new[] { "dynamic.front.firstLevel@2" }, draft.Design.ValueLinks.Keys);

            draft.Matrix.Fronts[1].LoadLevels = 3;
            draft.Matrix.Fronts[1].EnsureCellCount(3);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(new[] { "dynamic.front.firstLevel@2" }, draft.Design.ValueLinks.Keys);

            // A front in blank keeps its configuration, and so its links.
            Assert.True(draft.Matrix.SetActive(1, false));
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Single(draft.Design.ValueLinks);
        }

        [Fact]
        public void ATrialDoesNotTouchTheDraft()
        {
            var draft = Draft();
            var design = draft.Design;
            var json = new RackProjectStore().Serialize(RackProject.ForDynamic(design));
            var depth = new[] { DynamicLinkedProperties.PalletDepth };
            Assert.Null(draft.RefusalOf(depth, To(X), 50.0));
            Assert.NotNull(draft.RefusalOf(depth, To(X), -1.0));
            Assert.Same(design, draft.Design);
            Assert.Equal(json, new RackProjectStore().Serialize(RackProject.ForDynamic(draft.Design)));
            Assert.False(draft.IsLinked(DynamicLinkedProperties.PalletDepth));
        }

        [Fact]
        public void WhatUpdateWritesHasTheLinksAndTheSystemIsTheSame()
        {
            var draft = Draft();
            var plain = draft.SnapshotForWrite();
            Link(draft, X, draft.PalletDepth, "dynamic.palletDepth");
            var linked = draft.SnapshotForWrite();
            Assert.Contains("\"PropertyValues\"", linked.DesignJson);
            Assert.Single(linked.Design.ValueLinks);
            Assert.Equal(plain.System.TotalLength, linked.System.TotalLength);
        }

        // ------------------------------------------------------------------ con una plantilla de cabecera (I-76)

        [Fact]
        public void ATemplateOfTheRackAndItsVariablesLiveTogether()
        {
            var draft = Draft();
            Link(draft, X, 4.0, "dynamic.postPeralte");
            Link(draft, N, 3.0, "dynamic.front.levels@1", "dynamic.front.levels@2");
            var header = draft.System.Modules.First(module => module.IsHeader).AssociatedFrameConfiguration;
            draft.CabeceraTemplate = new DrawingCabeceraTemplate
            {
                Id = Guid.NewGuid().ToString(),
                Name = "T",
                EachPostHeight = true,
                Cabecera = new RackFrameProjectStore().DeepCopy(header),
            };
            Assert.True(draft.Recompose(), draft.LastError);

            var resolution = Resolve(RoundTrip(draft.Design).DynamicDesign, Register(n: 5.0, x: 6.0));
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Equal("T", resolution.Design.CabeceraTemplate.Name);
            Assert.Equal(6.0, resolution.Design.PostPeralte);
            Assert.Equal(5, resolution.Design.Fronts[0].LoadLevels);
            Assert.Equal(3, resolution.Design.ValueLinks.Count);

            // «Dejar como está» of the page «Plantillas» goes through a copy of the design: the links stay.
            var kept = new DynamicDraftEditor(Catalog);
            kept.LoadFrom(resolution.Design, "R");
            Assert.Null(kept.ReleaseCabeceraTemplate(draft.CabeceraTemplate.Id));
            Assert.True(kept.Recompose(), kept.LastError);
            Assert.Equal(3, kept.Design.ValueLinks.Count);
        }
    }
}
