using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using Xunit;
using Outcome = RackCad.Application.Systems.Shared.RackAuthoredComparisonOutcome;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 (ADR-0053) — the authored comparator (AUTH-13) and the project population reader facing a structural
    /// bolted cabecera (INV-13 and the reader half of INV-25). The cabecera port accepts it and tells two of them
    /// apart by the new fields; a structural cabecera NESTED in a system, or one whose slot and construction disagree,
    /// is answered as unreadable — never with an exception.
    /// </summary>
    public class StructuralHeaderAuthoredTests
    {
        private const string Cabecera = RackEmbedDocument.KindCabecera;

        private static string Json(RackFrameConfiguration configuration)
            => new RackProjectStore().Serialize(RackProject.ForSelective(configuration));

        private static string StructuralJson(Action<RackFrameConfiguration> change = null)
        {
            var configuration = StructuralHeaderFixtures.Reference();
            change?.Invoke(configuration);
            return Json(configuration);
        }

        private static string FormedJson()
        {
            var configuration = new RackFrameConfigurationFactory(StructuralHeaderFixtures.Catalog)
                .Build(RackFrameTemplateCatalog.Default, TestCatalogIds.Profiles.Posts.Standard, 132.0, 42.0);
            configuration.Name = "Cabecera 1";
            return Json(configuration);
        }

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

            return node is JsonArray array
                ? array.Select(FirstNestedHeader).FirstOrDefault(found => found != null)
                : null;
        }

        private static void MarkStructural(JsonObject header)
        {
            Assert.NotNull(header);
            header["Construction"] = "StructuralBolted";
            header["CelosiaStartElevation"] = 8.0;
        }

        private static RackAuthoredInput Input(string kind, params string[] designs)
        {
            var siblings = designs
                .Select((design, index) => I58F1Fixtures.Sibling(kind, design, "handle-" + (char)('A' + index)))
                .ToArray();
            return I58F1Oracles.ProductInput(I58F1Fixtures.Input(siblings), kind);
        }

        private static RackAuthoredComparisonResult<RackFrameConfiguration> CompareCabeceras(params string[] designs)
            => RackAuthoredComparatorPorts.Cabecera().Compare(Input(Cabecera, designs));

        // ---- INV-13 (a) ---------------------------------------------------------------------------------------

        [Fact]
        public void TwoEqualViewsOfAStructuralCabeceraGiveOneValueThatKeepsTheConstruction()
        {
            var result = CompareCabeceras(StructuralJson(), StructuralJson());

            Assert.Equal(Outcome.Single, result.Outcome);
            Assert.Equal(FrameConstruction.StructuralBolted, result.Authored.Construction);
            Assert.Equal(8.0, result.Authored.CelosiaStartElevation);
            Assert.Equal(StructuralHeaderFixtures.PlateM, result.Authored.LeftPost.LatticePlateCatalogId);
            Assert.Equal(StructuralHeaderFixtures.ReferenceElevations, result.Authored.Horizontals.Select(h => h.Elevation));
        }

        [Fact]
        public void AFormedCabeceraIsStillOneValueAndStaysFormed()
        {
            var result = CompareCabeceras(FormedJson(), FormedJson());

            Assert.Equal(Outcome.Single, result.Outcome);
            Assert.Equal(FrameConstruction.Formed, result.Authored.Construction);
            Assert.Null(result.Authored.CelosiaStartElevation);
        }

        [Fact]
        public void AnExplicitFormedConstructionIsTheSameAuthoredValueAsAnAbsentOne()
        {
            var explicitFormed = Edit(FormedJson(), root => root["Header"]["Construction"] = "Formed");

            Assert.Equal(Outcome.Single, CompareCabeceras(FormedJson(), explicitFormed).Outcome);
        }

        // ---- INV-13 (b) ---------------------------------------------------------------------------------------

        public static IEnumerable<object[]> NewFields()
        {
            yield return new object[] { "CelosiaStartElevation" };
            yield return new object[] { "LeftPost.LatticePlateCatalogId" };
            yield return new object[] { "RightPost.LatticePlateCatalogId" };
        }

        [Theory]
        [MemberData(nameof(NewFields))]
        public void TwoStructuralCabecerasThatDifferOnlyInANewFieldAreDivergent(string field)
        {
            var other = StructuralJson(configuration =>
            {
                switch (field)
                {
                    case "CelosiaStartElevation": configuration.CelosiaStartElevation = 10.0; break;
                    case "LeftPost.LatticePlateCatalogId": configuration.LeftPost.LatticePlateCatalogId = "OTRA_PLACA"; break;
                    default: configuration.RightPost.LatticePlateCatalogId = "OTRA_PLACA"; break;
                }
            });

            var result = CompareCabeceras(StructuralJson(), other);

            Assert.Equal(Outcome.Divergent, result.Outcome);
            Assert.Null(result.Authored);
        }

        // ---- INV-13 (c) ---------------------------------------------------------------------------------------

        /// <summary>
        /// The accredited I-58 fixture of a system, with a FORMED cabecera of its own on the first module. That is
        /// the control: the comparator reads it as one value before the cabecera is turned structural.
        /// </summary>
        private static string SystemWithItsOwnCabecera(string kind)
        {
            var formedHeader = JsonNode.Parse(FormedJson())["Header"];
            return Edit(I58F1Fixtures.Rich(kind), root =>
            {
                var structure = kind == RackEmbedDocument.KindDynamic ? root["DynamicSystem"] : root["PushBack"]["Structure"];
                var modules = structure["Modules"].AsArray();
                Assert.NotEmpty(modules);
                modules[0]["Header"] = formedHeader.DeepClone();
                modules[0]["UseCalculatedHeaderConfiguration"] = false;
            });
        }

        private static Outcome CompareSystem(string kind, string design)
            => kind == RackEmbedDocument.KindDynamic
                ? RackAuthoredComparatorPorts.Dynamic().Compare(Input(kind, design)).Outcome
                : RackAuthoredComparatorPorts.PushBack().Compare(Input(kind, design)).Outcome;

        [Theory]
        [InlineData(RackEmbedDocument.KindDynamic)]
        [InlineData(RackEmbedDocument.KindPushBack)]
        public void ASystemSiblingWithANestedStructuralCabeceraIsUnreadable(string kind)
        {
            var design = SystemWithItsOwnCabecera(kind);
            var tampered = Edit(design, root => MarkStructural(FirstNestedHeader(root)));

            Assert.Equal(Outcome.Single, CompareSystem(kind, design));
            Assert.Equal(Outcome.Unreadable, CompareSystem(kind, tampered));
        }

        [Fact]
        public void TheDiagnosticOfANestedStructuralCabeceraSaysSo()
        {
            var tampered = Edit(SystemWithItsOwnCabecera(RackEmbedDocument.KindDynamic), root => MarkStructural(FirstNestedHeader(root)));

            var result = RackAuthoredComparatorPorts.Dynamic().Compare(Input(RackEmbedDocument.KindDynamic, tampered));

            Assert.Null(result.Authored);
            Assert.Contains("structural", result.Diagnostic);
        }

        [Fact]
        public void ASelectiveSiblingWithANestedStructuralCabeceraIsUnreadable()
        {
            var state = SelectiveHeaderBatchFixtures.State(SelectiveHeaderBatchFixtures.Fondo(2), SelectiveHeaderBatchFixtures.Fondo(2));
            SelectiveHeaderBatchFixtures.StoreCustom(state, 0, 1, SelectiveHeaderBatchFixtures.Custom(132.0));
            var design = state.BuildDesign(SelectiveHeaderBatchFixtures.Inputs(state));
            var json = new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(design, I58F1Fixtures.Outer, "Selectivo 1"));
            var tampered = Edit(json, root => MarkStructural(FirstNestedHeader(root["PostCabeceras"])));

            ProjectVariableScanEntry Entry(string source, string designJson) => ProjectVariableScanProjection.Project(
                source,
                new RackEmbedDocument { Id = I58F1Fixtures.Outer, Kind = RackEmbedDocument.KindSelective, Name = "Selectivo 1", View = "frontal", Section = -1, Design = designJson },
                0);

            Assert.True(Entry("handle-A", json).AuthoredReadable);
            var entry = Entry("handle-A", tampered);
            Assert.False(entry.AuthoredReadable);

            var result = RackAuthoredComparatorPorts.Selective().Compare(new SelectiveAuthoredComparisonInput(I58F1Fixtures.Outer, new[] { entry }));

            Assert.Equal(Outcome.Unreadable, result.Outcome);
            Assert.Null(result.Authored);
        }

        // ---- INV-13 (d) ---------------------------------------------------------------------------------------

        public static IEnumerable<object[]> Mismatches()
        {
            yield return new object[] { "la ranura sin el campo" };
            yield return new object[] { "la ranura con el campo en Formed" };
            yield return new object[] { "el campo en Header" };
            yield return new object[] { "Header y la ranura a la vez" };
            yield return new object[] { "la ranura sin el inicio de la celosia" };
        }

        [Theory]
        [MemberData(nameof(Mismatches))]
        public void ACabeceraSiblingWhoseSlotAndConstructionDisagreeIsUnreadable(string mismatch)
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
                    json = Edit(FormedJson(), root => MarkStructural(root["Header"].AsObject()));
                    break;
                case "Header y la ranura a la vez":
                    var formed = JsonNode.Parse(FormedJson())["Header"].DeepClone();
                    json = Edit(StructuralJson(), root => root["Header"] = formed);
                    break;
                default:
                    json = Edit(StructuralJson(), root => root["StructuralHeader"].AsObject().Remove("CelosiaStartElevation"));
                    break;
            }

            var result = CompareCabeceras(json);

            Assert.Equal(Outcome.Unreadable, result.Outcome);
            Assert.Null(result.Authored);
        }

        [Fact]
        public void AStructuralAndAFormedViewOfTheSameRackAreDivergent()
        {
            Assert.Equal(Outcome.Divergent, CompareCabeceras(StructuralJson(), FormedJson()).Outcome);
        }

        [Theory]
        [InlineData(RackEmbedDocument.KindDynamic)]
        [InlineData(RackEmbedDocument.KindPushBack)]
        public void AnotherKindThatCarriesTheStructuralSlotIsUnreadable(string kind)
        {
            var design = I58F1Fixtures.Rich(kind);
            var slot = JsonNode.Parse(StructuralJson())["StructuralHeader"].DeepClone();
            var tampered = Edit(design, root => root["StructuralHeader"] = slot);

            Assert.Equal(Outcome.Single, CompareSystem(kind, design));
            Assert.Equal(Outcome.Unreadable, CompareSystem(kind, tampered));
        }

        // ---- INV-25, reader half: the project population ------------------------------------------------------

        [Fact]
        public void AStructuralCabeceraIsReadableForTheProjectPopulation()
        {
            var reader = new RackMetricDesignReader();

            Assert.True(reader.IsReadable(Cabecera, StructuralJson()));
            Assert.True(reader.IsReadable(Cabecera, FormedJson()));
            Assert.False(reader.IsReadable(Cabecera, Edit(StructuralJson(), root => root["StructuralHeader"].AsObject().Remove("Construction"))));
            Assert.False(reader.IsReadable(Cabecera, Edit(FormedJson(), root => MarkStructural(root["Header"].AsObject()))));
            // Any other kind keeps reading with the default read, which refuses the structural slot.
            Assert.False(reader.IsReadable(RackEmbedDocument.KindDynamic, StructuralJson()));
        }
    }
}
