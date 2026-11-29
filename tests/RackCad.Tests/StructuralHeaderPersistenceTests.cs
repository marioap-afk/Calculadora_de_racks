using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using RackCad.Application.Bom;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 (ADR-0053, decision 4) — the persistence frontier of the structural bolted cabecera: it travels in its own
    /// wrapper slot, every existing read refuses it, and only the loose-cabecera entry accepts it (INV-11, INV-12,
    /// INV-16a, INV-28 and the in-memory rows of INV-15). Each rejection is EXECUTED, never read off a stamp.
    /// </summary>
    public class StructuralHeaderPersistenceTests
    {
        private static RackFrameConfiguration Structural() => StructuralHeaderFixtures.Reference();

        private static RackFrameConfiguration Formed()
        {
            var configuration = new RackFrameConfigurationFactory(StructuralHeaderFixtures.Catalog)
                .Build(RackFrameTemplateCatalog.Default, TestCatalogIds.Profiles.Posts.Standard, 132.0, 42.0);
            configuration.Name = "Cabecera 2";
            return configuration;
        }

        private static string StructuralJson() => new RackProjectStore().Serialize(RackProject.ForSelective(Structural()));

        private static string Edit(string json, Action<JsonObject> change)
        {
            var root = JsonNode.Parse(json).AsObject();
            change(root);
            return root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        }

        private static JsonObject FirstNestedHeader(JsonNode node)
        {
            if (node is JsonObject obj)
            {
                // A cabecera DTO is the only object that carries both of these members.
                if (obj.ContainsKey("StandardBaselineId") && obj.ContainsKey("Horizontals"))
                {
                    return obj;
                }

                foreach (var child in obj.Select(pair => pair.Value))
                {
                    var found = FirstNestedHeader(child);
                    if (found != null)
                    {
                        return found;
                    }
                }
            }
            else if (node is JsonArray array)
            {
                foreach (var child in array)
                {
                    var found = FirstNestedHeader(child);
                    if (found != null)
                    {
                        return found;
                    }
                }
            }

            return null;
        }

        private static void MarkStructural(JsonObject header)
        {
            header["Construction"] = "StructuralBolted";
            header["CelosiaStartElevation"] = 8.0;
        }

        // ---- INV-11: round trip through the loose entry ------------------------------------------------------

        [Fact]
        public void AStructuralCabeceraRoundTripsThroughTheLooseEntry()
        {
            var store = new RackProjectStore();
            var json = StructuralJson();

            var project = store.DeserializeLooseCabecera(json);
            var header = project.Header;

            Assert.Equal(RackSystemKind.Selective, project.Kind);
            Assert.Equal(FrameConstruction.StructuralBolted, header.Construction);
            Assert.Equal(8.0, header.CelosiaStartElevation);
            Assert.Equal(132.0, header.Height);
            Assert.Equal(42.0, header.Depth);
            Assert.Equal(StructuralHeaderFixtures.PlateM, header.LeftPost.LatticePlateCatalogId);
            Assert.Equal(StructuralHeaderFixtures.PlateM, header.RightPost.LatticePlateCatalogId);
            Assert.Equal(StructuralHeaderFixtures.ReferenceElevations, header.Horizontals.Select(h => h.Elevation));
            Assert.All(header.Horizontals, h => Assert.Equal(FrameSide.Front, h.MountingFace));
            Assert.All(header.BracingPanels, p => Assert.Equal(FrameSide.Back, p.MountingFace));
            Assert.Equal(
                new[] { BracingPattern.SingleDiagonal, BracingPattern.SingleDiagonal, BracingPattern.NoBracing, BracingPattern.NoBracing },
                header.BracingPanels.Select(p => p.Arrangement));
            Assert.All(header.BracingPanels, p => Assert.Equal(StructuralHeaderFixtures.DiagonalStartPoint, p.StartConnectionPointId));
            Assert.All(header.BracingPanels, p => Assert.Equal(StructuralHeaderFixtures.DiagonalEndPoint, p.EndConnectionPointId));

            Assert.Equal(json, store.Serialize(project));
        }

        [Fact]
        public void ABareStructuralHeaderRoundTripsThroughItsLooseRead()
        {
            var store = new RackFrameProjectStore();
            var json = store.Serialize(Structural());

            var header = store.DeserializeLoose(json);

            Assert.Equal(FrameConstruction.StructuralBolted, header.Construction);
            Assert.Equal(8.0, header.CelosiaStartElevation);
            Assert.Equal(StructuralHeaderFixtures.PlateM, header.LeftPost.LatticePlateCatalogId);
            Assert.Equal(json, store.Serialize(header));
        }

        [Fact]
        public void TheLooseEntryReadsAFormedCabeceraExactlyLikeTheDefaultRead()
        {
            var store = new RackProjectStore();
            var json = store.Serialize(RackProject.ForSelective(Formed()));

            var loose = store.DeserializeLooseCabecera(json);

            Assert.Equal(FrameConstruction.Formed, loose.Header.Construction);
            Assert.Null(loose.Header.CelosiaStartElevation);
            Assert.Null(loose.Header.LeftPost.LatticePlateCatalogId);
            Assert.Equal(store.Serialize(store.Deserialize(json)), store.Serialize(loose));
        }

        [Fact]
        public void DeepCopyKeepsTheConstruction()
        {
            var original = Structural();

            var copy = new RackFrameProjectStore().DeepCopy(original);

            Assert.NotSame(original, copy);
            Assert.Equal(FrameConstruction.StructuralBolted, copy.Construction);
            Assert.Equal(8.0, copy.CelosiaStartElevation);
            Assert.Equal(StructuralHeaderFixtures.PlateM, copy.RightPost.LatticePlateCatalogId);
            Assert.Equal(original.Horizontals.Select(h => h.Elevation), copy.Horizontals.Select(h => h.Elevation));
            Assert.Empty(copy.Members);
        }

        // ---- INV-12 (a): an older build fails closed ---------------------------------------------------------

        // The vocabulary of main, frozen here on purpose: this is what a build without I-72 knows of the wrapper.
        private sealed class MainWrapper
        {
            public string SchemaVersion { get; set; }
            public RackSystemKind Kind { get; set; }
            public MainHeader Header { get; set; }

            [JsonExtensionData]
            public Dictionary<string, JsonElement> ExtensionData { get; set; }
        }

        private sealed class MainHeader
        {
            public double Height { get; set; }
            public double Depth { get; set; }
            public JsonElement LeftPost { get; set; }
            public JsonElement RightPost { get; set; }
        }

        private static bool MainIsUsableHeader(MainHeader header)
            => header != null && header.Height > 0.0 && header.Depth > 0.0
               && header.LeftPost.ValueKind == JsonValueKind.Object && header.RightPost.ValueKind == JsonValueKind.Object;

        private static MainWrapper ReadLikeMain(string json)
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            options.Converters.Add(new JsonStringEnumConverter());
            return JsonSerializer.Deserialize<MainWrapper>(json, options);
        }

        [Fact]
        public void TheJsonOfAStructuralCabeceraHasNoHeaderAndABuildOfMainCannotUseIt()
        {
            var json = StructuralJson();
            var root = JsonNode.Parse(json).AsObject();

            Assert.DoesNotContain(root, pair => string.Equals(pair.Key, "Header", StringComparison.OrdinalIgnoreCase));
            Assert.True(root["StructuralHeader"] is JsonObject);
            Assert.Equal("2.0", (string)root["SchemaVersion"]);
            Assert.Equal("1.0", (string)root["StructuralHeader"]["SchemaVersion"]);

            var main = ReadLikeMain(json);

            Assert.Equal(RackSystemKind.Selective, main.Kind);
            Assert.Null(main.Header);
            Assert.False(MainIsUsableHeader(main.Header));
            Assert.True(main.ExtensionData.ContainsKey("StructuralHeader"));

            // The control: the same frozen reader does use a formed cabecera.
            var formed = ReadLikeMain(new RackProjectStore().Serialize(RackProject.ForSelective(Formed())));
            Assert.True(MainIsUsableHeader(formed.Header));
        }

        // ---- INV-12 (b) and INV-16a: every existing read refuses it, with its reason -------------------------

        public static IEnumerable<object[]> DefaultReads()
        {
            yield return new object[] { "envoltorio con la ranura" };
            yield return new object[] { "envoltorio con el campo en Header" };
            yield return new object[] { "cabecera desnuda por el almacen de proyectos" };
            yield return new object[] { "cabecera desnuda por el almacen de cabeceras" };
            yield return new object[] { "archivo" };
        }

        private static string HeaderSlotWithTheField()
            => Edit(new RackProjectStore().Serialize(RackProject.ForSelective(Formed())), root => MarkStructural(root["Header"].AsObject()));

        private static string BareStructural() => new RackFrameProjectStore().Serialize(Structural());

        [Theory]
        [MemberData(nameof(DefaultReads))]
        public void EveryExistingReadRefusesAStructuralCabeceraAndSaysWhy(string read)
        {
            Action act;
            switch (read)
            {
                case "envoltorio con la ranura":
                    act = () => new RackProjectStore().Deserialize(StructuralJson());
                    break;
                case "envoltorio con el campo en Header":
                    act = () => new RackProjectStore().Deserialize(HeaderSlotWithTheField());
                    break;
                case "cabecera desnuda por el almacen de proyectos":
                    act = () => new RackProjectStore().Deserialize(BareStructural());
                    break;
                case "cabecera desnuda por el almacen de cabeceras":
                    act = () => new RackFrameProjectStore().Deserialize(BareStructural());
                    break;
                default:
                    act = () =>
                    {
                        var path = Path.Combine(Path.GetTempPath(), "RackCadI72_" + Guid.NewGuid().ToString("N") + ".rackcad.json");
                        File.WriteAllText(path, StructuralJson());
                        try
                        {
                            new RackProjectStore().Load(path);
                        }
                        finally
                        {
                            File.Delete(path);
                        }
                    };
                    break;
            }

            var error = Assert.Throws<InvalidOperationException>(act);

            Assert.Equal(RackFrameProjectDocument.StructuralRejection, error.Message);
            Assert.Contains("estructural", error.Message);
        }

        [Fact]
        public void TheTolerantReadReportsAStructuralCabeceraAsUnreadableButNotAsANewerSchema()
        {
            var read = new RackProjectStore().TryDeserialize(StructuralJson(), out var project, out var incompatibleMajor);

            Assert.False(read);
            Assert.Null(project);
            Assert.False(incompatibleMajor);
        }

        [Fact]
        public void ANestedStructuralHeaderIsRefusedWhereASystemTurnsItIntoAModel()
        {
            var document = RackFrameProjectDocument.FromConfiguration(Structural());

            var error = Assert.Throws<InvalidOperationException>(() => document.ToConfiguration());

            Assert.Equal(RackFrameProjectDocument.StructuralRejection, error.Message);
        }

        [Fact]
        public void ADynamicDocumentWithANestedStructuralHeaderIsRefused()
        {
            var editor = new DynamicHeaderBatchFixtures.Editor(DynamicHeaderBatchFixtures.Design(palletsDeep: 5));
            var json = DynamicHeaderBatchFixtures.Serialized(editor);
            var tampered = Edit(json, root => MarkStructural(FirstNestedHeader(root["DynamicSystem"])));

            Assert.NotNull(new RackProjectStore().Deserialize(json).DynamicDesign);
            var error = Assert.Throws<InvalidOperationException>(() => new RackProjectStore().Deserialize(tampered));

            Assert.Equal(RackFrameProjectDocument.StructuralRejection, error.Message);
        }

        private static string SelectiveJson()
        {
            var state = SelectiveHeaderBatchFixtures.State(SelectiveHeaderBatchFixtures.Fondo(2), SelectiveHeaderBatchFixtures.Fondo(2));
            SelectiveHeaderBatchFixtures.StoreCustom(state, 0, 1, SelectiveHeaderBatchFixtures.Custom(132.0));
            SelectiveHeaderBatchFixtures.StoreCustom(state, 1, 0, SelectiveHeaderBatchFixtures.Custom(180.0));
            var design = state.BuildDesign(SelectiveHeaderBatchFixtures.Inputs(state));
            return new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(design, "I72-SELECTIVO", "Selectivo 1"));
        }

        [Theory]
        [InlineData("PostCabeceras")]
        [InlineData("ExtraFondoPostCabeceras")]
        public void ASelectiveDesignWithANestedStructuralCabeceraIsRefusedByItsStore(string list)
        {
            var json = SelectiveJson();
            var tampered = Edit(json, root => MarkStructural(FirstNestedHeader(root[list])));

            Assert.NotNull(new SelectivePalletDesignStore().Deserialize(json));
            var error = Assert.Throws<InvalidOperationException>(() => new SelectivePalletDesignStore().Deserialize(tampered));

            Assert.Equal(RackFrameProjectDocument.StructuralRejection, error.Message);
        }

        // ---- INV-12 (c): the loose entry demands that slot and field agree -----------------------------------

        public static IEnumerable<object[]> Mismatches()
        {
            yield return new object[] { "la ranura sin el campo" };
            yield return new object[] { "la ranura con el campo en Formed" };
            yield return new object[] { "el campo en Header" };
            yield return new object[] { "Header y la ranura a la vez" };
        }

        [Theory]
        [MemberData(nameof(Mismatches))]
        public void TheLooseEntryRefusesAWrapperWhoseSlotAndFieldDisagree(string mismatch)
        {
            string json;
            switch (mismatch)
            {
                case "la ranura sin el campo":
                    json = Edit(StructuralJson(), root => root["StructuralHeader"].AsObject().Remove("Construction"));
                    break;
                case "la ranura con el campo en Formed":
                    json = Edit(StructuralJson(), root => root["StructuralHeader"]["Construction"] = "Formed");
                    break;
                case "el campo en Header":
                    json = HeaderSlotWithTheField();
                    break;
                default:
                    var formed = JsonNode.Parse(new RackProjectStore().Serialize(RackProject.ForSelective(Formed())))["Header"].DeepClone();
                    json = Edit(StructuralJson(), root => root["Header"] = formed);
                    break;
            }

            Assert.Throws<InvalidOperationException>(() => new RackProjectStore().DeserializeLooseCabecera(json));
        }

        [Fact]
        public void AStructuralCabeceraThatDoesNotSayWhereItsCelosiaStartsIsInvalid()
        {
            var json = Edit(StructuralJson(), root => root["StructuralHeader"].AsObject().Remove("CelosiaStartElevation"));

            Assert.Throws<InvalidOperationException>(() => new RackProjectStore().DeserializeLooseCabecera(json));
        }

        // ---- INV-12 (d): nobody else writes the new vocabulary -----------------------------------------------

        [Fact]
        public void ADocumentWithoutAStructuralCabeceraNeverCarriesTheNewVocabulary()
        {
            var formed = new RackProjectStore().Serialize(RackProject.ForSelective(Formed()));
            var bare = new RackFrameProjectStore().Serialize(Formed());
            var dynamic = DynamicHeaderBatchFixtures.Serialized(new DynamicHeaderBatchFixtures.Editor(DynamicHeaderBatchFixtures.Design(palletsDeep: 5)));

            foreach (var json in new[] { formed, bare, dynamic, SelectiveJson() })
            {
                Assert.DoesNotContain("StructuralHeader", json);
                Assert.DoesNotContain("Construction", json);
                Assert.DoesNotContain("CelosiaStartElevation", json);
                Assert.DoesNotContain("LatticePlateCatalogId", json);
            }
        }

        // ---- INV-15, in-memory arrival: the formed builders refuse it ----------------------------------------

        [Fact]
        public void TheFormedBuildersRefuseAStructuralCabecera()
        {
            var catalog = StructuralHeaderFixtures.Catalog;
            var configuration = Structural();
            var parameters = LateralHeaderParametersFactory.FromConfiguration(configuration);

            var lateral = Assert.Throws<InvalidOperationException>(() => new LateralHeaderLayoutBuilder().Build(configuration, parameters, catalog));
            var planta = Assert.Throws<InvalidOperationException>(() => new PlantaHeaderLayoutBuilder().Build(configuration, catalog));
            var bom = Assert.Throws<InvalidOperationException>(() => BomBuilder.Build(configuration, catalog));
            var components = Assert.Throws<InvalidOperationException>(() => BomBuilder.Components(new[] { configuration }, catalog));

            foreach (var error in new[] { lateral, planta, bom, components })
            {
                Assert.Contains("estructural", error.Message);
            }
        }

        [Fact]
        public void RefreshingAStructuralCabeceraEmptiesItsMembersAndDoesNotFail()
        {
            var configuration = Structural();
            configuration.Members.Add(new FrameMember { MemberType = FrameMemberType.DiagonalBrace, Length = 60.0 });
            configuration.BracingPanels[0].Members.Add(new FrameMember());

            new BracingPanelMemberBuilder().RefreshPhysicalModel(configuration);

            Assert.Empty(configuration.Members);
            Assert.All(configuration.BracingPanels, panel => Assert.Empty(panel.Members));
        }

        // ---- INV-28: the preflight of inner sources ----------------------------------------------------------

        [Fact]
        public void InThePreflightOfAnotherKindAStructuralCabeceraBlocksAsWrongKind()
        {
            var store = new RackProjectStore();
            var initiating = RackProject.ForSelective(Formed());

            foreach (var kind in new[] { RackSystemKind.PalletFlow, RackSystemKind.SelectiveRack, RackSystemKind.PushBack, RackSystemKind.Cama })
            {
                var resolution = store.ResolveInnerSource(StructuralJson(), kind, initiating);

                Assert.Equal(InnerSourceOutcome.WrongKind, resolution.Outcome);
                Assert.True(resolution.IsBlocking);
            }

            Assert.True(store.PreflightInnerSources(new[] { StructuralJson() }, RackSystemKind.PalletFlow, initiating).Aborted);
        }

        [Fact]
        public void InThePreflightOfACabeceraAStructuralInnerDesignIsItsOwnSource()
        {
            var store = new RackProjectStore();

            var resolution = store.ResolveInnerSource(StructuralJson(), RackSystemKind.Selective, RackProject.ForSelective(Formed()));

            Assert.Equal(InnerSourceOutcome.Success, resolution.Outcome);
            Assert.Equal(FrameConstruction.StructuralBolted, resolution.Project.Header.Construction);
        }
    }
}
