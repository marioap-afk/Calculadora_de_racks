using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Bom;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 INV-15 — every entry by which a SYSTEM (Selectivo, Dinámico, Push Back, or the classic editors) can receive
    /// a cabecera refuses a structural bolted one. One case per row of the table of the frozen Proposal (§6); each one
    /// EXECUTES the entry with a structural cabecera and observes the refusal. The Plugin entry (RACKEDITAR) reads with
    /// the default read exercised here; its notice is G2.
    /// </summary>
    public class StructuralSystemEntriesTests
    {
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
                if (obj.ContainsKey("StandardBaselineId") && obj.ContainsKey("Horizontals"))
                {
                    return obj;
                }

                return obj.Select(pair => FirstNestedHeader(pair.Value)).FirstOrDefault(found => found != null);
            }

            return node is JsonArray array ? array.Select(FirstNestedHeader).FirstOrDefault(found => found != null) : null;
        }

        private static void MarkStructural(JsonObject header)
        {
            Assert.NotNull(header);
            header["Construction"] = "StructuralBolted";
            header["CelosiaStartElevation"] = 8.0;
        }

        private static RackFrameConfiguration Formed()
            => new RackFrameConfigurationFactory(StructuralHeaderFixtures.Catalog)
                .Build(RackFrameTemplateCatalog.Default, TestCatalogIds.Profiles.Posts.Standard, 132.0, 42.0);

        private static string StructuralWrapper()
            => new RackProjectStore().Serialize(RackProject.ForSelective(StructuralHeaderFixtures.Reference()));

        private static string SelectiveJson()
        {
            var state = SelectiveHeaderBatchFixtures.State(SelectiveHeaderBatchFixtures.Fondo(2), SelectiveHeaderBatchFixtures.Fondo(2));
            SelectiveHeaderBatchFixtures.StoreCustom(state, 0, 1, SelectiveHeaderBatchFixtures.Custom(132.0));
            SelectiveHeaderBatchFixtures.StoreCustom(state, 1, 0, SelectiveHeaderBatchFixtures.Custom(180.0));
            var design = state.BuildDesign(SelectiveHeaderBatchFixtures.Inputs(state));
            return new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(design, "I72-SELECTIVO", "Selectivo 1"));
        }

        private static string PushBackWithItsOwnCabecera()
        {
            var formedHeader = JsonNode.Parse(new RackProjectStore().Serialize(RackProject.ForSelective(Formed())))["Header"];
            return Edit(I58F1Fixtures.Rich(RackEmbedDocument.KindPushBack), root =>
            {
                var modules = root["PushBack"]["Structure"]["Modules"].AsArray();
                Assert.NotEmpty(modules);
                modules[0]["Header"] = formedHeader.DeepClone();
                modules[0]["UseCalculatedHeaderConfiguration"] = false;
            });
        }

        private static void Refuses(Action entry)
        {
            var error = Assert.Throws<InvalidOperationException>(entry);
            Assert.Contains("estructural", error.Message);
        }

        // ---- Row 1: a system document with a nested structural cabecera ----------------------------------------

        [Theory]
        [InlineData("PostCabeceras")]
        [InlineData("ExtraFondoPostCabeceras")]
        public void ASelectiveDocumentWithANestedStructuralCabeceraIsRefusedWhenItBecomesAModel(string list)
        {
            // The store refuses it (StructuralHeaderPersistenceTests); here the document is turned into a model
            // WITHOUT the store, which is the default-deny of ToConfiguration that the Proposal names.
            var json = Edit(SelectiveJson(), root => MarkStructural(FirstNestedHeader(root[list])));
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
            var document = JsonSerializer.Deserialize<SelectivePalletDesignDocument>(json, options);

            Refuses(() => document.ToDomain());
        }

        [Fact]
        public void ADynamicDocumentWithANestedStructuralCabeceraIsRefused()
        {
            var json = DynamicHeaderBatchFixtures.Serialized(new DynamicHeaderBatchFixtures.Editor(DynamicHeaderBatchFixtures.Design(palletsDeep: 5)));

            Refuses(() => new RackProjectStore().Deserialize(Edit(json, root => MarkStructural(FirstNestedHeader(root["DynamicSystem"])))));
        }

        [Fact]
        public void APushBackDocumentWithANestedStructuralCabeceraIsRefused()
        {
            var json = PushBackWithItsOwnCabecera();

            Assert.NotNull(new RackProjectStore().Deserialize(json).PushBackDesign);
            Refuses(() => new RackProjectStore().Deserialize(Edit(json, root => MarkStructural(FirstNestedHeader(root["PushBack"])))));
        }

        // ---- Rows 2 and 3: a bare cabecera, a wrapper, a library file ------------------------------------------

        [Fact]
        public void ABareCabeceraAndAWrapperWithAStructuralHeaderAreRefusedByTheStores()
        {
            var bare = new RackFrameProjectStore().Serialize(StructuralHeaderFixtures.Reference());
            var headerSlot = Edit(new RackProjectStore().Serialize(RackProject.ForSelective(Formed())), root => MarkStructural(root["Header"].AsObject()));

            Refuses(() => new RackFrameProjectStore().Deserialize(bare));
            Refuses(() => new RackProjectStore().Deserialize(bare));
            Refuses(() => new RackProjectStore().Deserialize(headerSlot));
            Refuses(() => new RackProjectStore().Deserialize(StructuralWrapper()));
        }

        [Fact]
        public void ALibraryFileWithAStructuralCabeceraIsRefusedWhenItIsOpened()
        {
            // The classic configurator and «Personalizar» open a library design with RackProjectStore.Load.
            var path = Path.Combine(Path.GetTempPath(), "RackCadI72_" + Guid.NewGuid().ToString("N") + RackProjectStore.FileExtension);
            try
            {
                File.WriteAllText(path, StructuralWrapper());
                Refuses(() => new RackProjectStore().Load(path));

                // The cabecera store reads bare headers: a bare structural one is refused there too.
                File.WriteAllText(path, new RackFrameProjectStore().Serialize(StructuralHeaderFixtures.Reference()));
                Refuses(() => new RackFrameProjectStore().Load(path));
            }
            finally
            {
                File.Delete(path);
            }
        }

        // ---- Row 5: the templates of the classic and of the embedded context -----------------------------------

        [Fact]
        public void TheTemplatesOfTheClassicEditorCannotBuildAStructuralCabecera()
        {
            var catalog = StructuralHeaderFixtures.Catalog;

            foreach (var template in RackFrameTemplateProvider.FromBaseDirectory().Load().Concat(RackFrameTemplateCatalog.All))
            {
                var frame = new RackFrameConfigurationFactory(catalog).Build(template, null, 132.0, 42.0);

                Assert.Equal(FrameConstruction.Formed, frame.Construction);
                Assert.Null(frame.CelosiaStartElevation);
                Assert.Null(frame.LeftPost.LatticePlateCatalogId);
                Assert.DoesNotContain(catalog.StructuralPostProfiles, post => post.Id == frame.LeftPost.PostCatalogId);
            }
        }

        // ---- Row 6: the capture for the batch copy; rows 7 and 8: whatever arrives in memory -------------------

        [Fact]
        public void ACapturedStructuralCabeceraIsStillRefusedByEveryBuilderOfTheFormed()
        {
            // The capture copies what it is given: it has no say on the construction, and its sources are cabeceras
            // of a system. The backstop is the builders the systems draw and count with — they refuse it.
            var capture = HeaderConfigurationSnapshot.TryCapture(StructuralHeaderFixtures.Reference());
            var captured = Assert.IsType<HeaderConfigurationCapture.Captured>(capture);
            var copy = captured.Snapshot.Materialize();
            var catalog = StructuralHeaderFixtures.Catalog;

            Assert.Equal(FrameConstruction.StructuralBolted, copy.Construction);
            Refuses(() => new LateralHeaderLayoutBuilder().Build(copy, LateralHeaderParametersFactory.FromConfiguration(copy), catalog));
            Refuses(() => new PlantaHeaderLayoutBuilder().Build(copy, catalog));
            Refuses(() => BomBuilder.Build(copy, catalog));
            Refuses(() => BomBuilder.Components(new[] { Formed(), copy }, catalog));
        }

        [Fact]
        public void TheFormedBuildersStillServeAFormedCabeceraNextToTheRefusal()
        {
            // The control of the row above: the same builders, the same catalog, a formed cabecera.
            var catalog = StructuralHeaderFixtures.Catalog;
            var formed = Formed();
            new BracingPanelMemberBuilder().RefreshPhysicalModel(formed);

            Assert.NotEmpty(new LateralHeaderLayoutBuilder().Build(formed, LateralHeaderParametersFactory.FromConfiguration(formed), catalog).Instances);
            Assert.NotEmpty(new PlantaHeaderLayoutBuilder().Build(formed, catalog));
            Assert.NotEmpty(BomBuilder.Build(formed, catalog).Lines);
        }
    }
}
