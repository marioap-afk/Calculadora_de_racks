using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 A-7 / ADR-0054 — un Selectivo, un Dinamico o un Push Back que lleva cabeceras estructurales atornilladas
    /// sube de linea de esquema. La version que sube es la que una compilacion anterior YA valida (la del propio
    /// Selectivo y la del sobre de Dinamico y Push Back), asi que esa compilacion lo rechaza con su mensaje de
    /// «version mas nueva» en vez de leerlo como formado. Un rack formado no se mueve de su linea.
    /// <para>
    /// I-72 A-8 — un rack usa UN solo tipo de cabecera. Un diseno guardado que mezcla formadas y estructurales se
    /// escribe en la linea estructural (nunca pasa por formado) y la lectura lo rechaza con su motivo.
    /// </para>
    /// </summary>
    public class StructuralSystemSchemaTests
    {
        /// <summary>The line of a rack that carries structural cabeceras.</summary>
        private const string StructuralLine = "3.0";

        /// <summary>
        /// What the build of <c>main</c> (a0e12832) reads at most: <c>RackProjectDocument.CurrentSchemaVersion</c> for
        /// the wrapper and <c>SelectivePalletDesignDocument.PromotedSchemaVersion</c> for the Selectivo. They are
        /// literals on purpose: they describe a build that is not this one.
        /// </summary>
        private const string CeilingOfMain = "2.0";

        private const string PostId = TestCatalogIds.Profiles.Posts.Standard;
        private const string BeamId = TestCatalogIds.Profiles.Beams.SelectiveThreeRivet;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        public enum Rack
        {
            Selective,
            Dynamic,
            PushBack
        }

        public enum Structural
        {
            /// <summary>The whole rack is structural bolted.</summary>
            RackDefault,

            /// <summary>
            /// The rack is formed and ONE cabecera is structural: a design that MIXES the two types. A-6 and A-7 wrote
            /// it; since A-8 a rack has one cabecera type and the read refuses it.
            /// </summary>
            Mixed
        }

        public static IEnumerable<object[]> Racks()
            => Enum.GetValues(typeof(Rack)).Cast<Rack>().Select(rack => new object[] { rack });

        public static IEnumerable<object[]> StructuralRacks()
            => from rack in Enum.GetValues(typeof(Rack)).Cast<Rack>()
               from structural in Enum.GetValues(typeof(Structural)).Cast<Structural>()
               select new object[] { rack, structural };

        // A front with a structural end takes a larguero of troquel redondo (I-72 A-7): the fixture is a rack that can be produced.
        private const string RoundBeamId = "LARGUERO_ESCALON_TROQUEL_REDONDO";

        private static SelectiveBayDesign Bay(string beamId)
        {
            var bay = new SelectiveBayDesign { FloorBeam = true };
            for (var level = 0; level < 2; level++)
            {
                bay.Levels.Add(new SelectiveCell
                {
                    Pallet = new Tarima { Frente = 40.0, Alto = 45.0 },
                    PalletCount = 2,
                    BeamId = beamId,
                    BeamPeralte = 4.0
                });
            }

            return bay;
        }

        internal static SelectivePalletDesign Selective(Structural? structural)
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId,
                PostPeralte = 3.0,
                PalletTolerance = 4.0,
                VerticalClearance = 6.0,
                PalletDepth = 48.0,
                DepthCount = 1
            };
            design.Bays.Add(Bay(structural == null ? BeamId : RoundBeamId));

            if (structural == Structural.RackDefault)
            {
                design.HeaderConstruction = FrameConstruction.StructuralBolted;
            }
            else if (structural == Structural.Mixed)
            {
                design.PostCabeceras.Add(StructuralHeaderFixtures.Reference());
            }

            return design;
        }

        private static DynamicRackDesign Dynamic(Structural? structural)
        {
            var design = DynamicFrontGeometryTests.Design();
            design.PalletsDeep = 3;

            if (structural == Structural.RackDefault)
            {
                design.HeaderConstruction = FrameConstruction.StructuralBolted;
            }

            // The store only takes a design with its modules, so the fixture is the snapshot of a resolved rack.
            var catalog = Catalog;
            var resolver = new DynamicRackSystemResolver(catalog);
            var system = resolver.Resolve(design).System;
            design = resolver.Snapshot(system, design.LoadLevels, design.FirstLevelHeight, design.BeamDepth, catalog.Defaults.Post);

            if (structural == Structural.Mixed)
            {
                var module = system.Modules.First(item => item.IsHeader);
                var header = StructuralHeaderFixtures.Reference();
                header.Depth = module.Length;
                design.HeaderLineOverrides.Add(new DynamicHeaderLineOverride
                {
                    PostIndex = 0,
                    ModuleId = module.ModuleId,
                    Header = header
                });
            }

            return design;
        }

        private static PushBackDesign PushBack(Structural? structural)
        {
            var design = new PushBackDesign
            {
                Structure = new DynamicRackDesign
                {
                    Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg"),
                    PalletsDeep = 4,
                    LoadLevels = 3,
                    FirstLevelHeight = 6.0,
                    BeamDepth = 4.0
                }
            };

            if (structural == Structural.RackDefault)
            {
                design.Structure.HeaderConstruction = FrameConstruction.StructuralBolted;
            }
            else if (structural == Structural.Mixed)
            {
                var header = StructuralHeaderFixtures.Reference();
                design.Structure.HeaderLineOverrides.Add(new DynamicHeaderLineOverride
                {
                    PostIndex = 0,
                    ModuleId = "M1",
                    Header = header
                });
            }

            return design;
        }

        /// <summary>The design as it is embedded in the drawing: the bare document for Selectivo, the wrapper for the rest.</summary>
        internal static string Json(Rack rack, Structural? structural)
        {
            switch (rack)
            {
                case Rack.Selective:
                    return new SelectivePalletDesignStore().Serialize(
                        SelectivePalletDesignDocument.From(Selective(structural), "i72", "Prueba"));
                case Rack.Dynamic:
                    return structural == Structural.Mixed
                        ? MixedDynamicJson()
                        : new RackProjectStore().Serialize(RackProject.ForDynamic(Dynamic(structural)));
                default:
                    return new RackProjectStore().Serialize(RackProject.ForPushBack(PushBack(structural)));
            }
        }

        /// <summary>
        /// The stored design of a Dinámico that mixes the two types, as A-6 and A-7 wrote it. This build does not even
        /// wrap such a design in a project (<see cref="ADesignThatMixesTheTwoTypesIsNeverWrittenAsAFormedRack"/>), so
        /// the JSON is made by hand: a formed rack that takes the structural line of a structural one.
        /// </summary>
        private static string MixedDynamicJson()
        {
            var store = new RackProjectStore();
            var structural = Dynamic(Structural.RackDefault);
            var module = structural.Modules.First(item => item.IsHeader);
            var header = StructuralHeaderFixtures.Reference();
            header.Depth = module.Length;
            structural.HeaderLineOverrides.Add(new DynamicHeaderLineOverride { PostIndex = 0, ModuleId = module.ModuleId, Header = header });
            var line = JsonNode.Parse(store.Serialize(RackProject.ForDynamic(structural)))["DynamicSystem"]["HeaderLineOverrides"][0].DeepClone();

            var formed = Dynamic(null);
            line["ModuleId"] = formed.Modules.First(item => item.IsHeader).ModuleId;
            var mixed = JsonNode.Parse(store.Serialize(RackProject.ForDynamic(formed)));
            mixed["DynamicSystem"]["HeaderLineOverrides"] = new JsonArray(line);
            mixed["SchemaVersion"] = StructuralLine;
            return mixed.ToJsonString();
        }

        private static void Read(Rack rack, string json)
        {
            if (rack == Rack.Selective)
            {
                new SelectivePalletDesignStore().Deserialize(json).ToDomain();
                return;
            }

            new RackProjectStore().Deserialize(json);
        }

        private static string Version(string json)
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.GetProperty("SchemaVersion").GetString();
        }

        internal static string AtVersion(string json, string version)
        {
            var node = JsonNode.Parse(json);
            node["SchemaVersion"] = version;
            return node.ToJsonString();
        }

        [Theory]
        [MemberData(nameof(Racks))]
        public void AStructuralRackIsWrittenOnTheStructuralLine(Rack rack)
        {
            Assert.Equal(StructuralLine, Version(Json(rack, Structural.RackDefault)));
        }

        [Theory]
        [MemberData(nameof(Racks))]
        public void TheBuildOfMainRefusesAStructuralRack(Rack rack)
        {
            // The guard of main is SchemaGuard.CheckReadable(stored, ceiling): it throws exactly when this is false.
            Assert.False(SchemaVersionPolicy.IsReadable(Version(Json(rack, Structural.RackDefault)), CeilingOfMain));
        }

        [Theory]
        [InlineData(Rack.Selective, "1.0")]
        [InlineData(Rack.Dynamic, "2.0")]
        [InlineData(Rack.PushBack, "2.0")]
        public void AFormedRackStaysOnTheLineItHadBeforeI72(Rack rack, string line)
        {
            var json = Json(rack, null);

            Assert.Equal(line, Version(json));
            Assert.DoesNotContain("HeaderConstruction", json);
            Read(rack, json);
        }

        [Theory]
        [MemberData(nameof(Racks))]
        public void NoRackWritesAnOptionalCabeceraMarker(Rack rack)
        {
            Assert.DoesNotContain("CabeceraVersion", Json(rack, Structural.RackDefault));
        }

        [Theory]
        [MemberData(nameof(Racks))]
        public void AStructuralRackReadsBackOnItsLine(Rack rack)
        {
            Read(rack, Json(rack, Structural.RackDefault));
        }

        // ---- I-72 A-8: un rack, un tipo de cabecera ----------------------------------------------------------------

        [Theory]
        [MemberData(nameof(Racks))]
        public void AStoredDesignThatMixesTheTwoTypesIsRefusedWithItsReason(Rack rack)
        {
            var json = Json(rack, Structural.Mixed);
            Assert.Equal(StructuralLine, Version(json));

            var error = Assert.Throws<InvalidOperationException>(() => Read(rack, json));

            Assert.Equal(StructuralSystemSchema.MixedRejection, error.Message);
            Assert.Contains("un solo tipo de cabecera", error.Message);
        }

        [Fact]
        public void ADesignThatMixesTheTwoTypesIsNeverWrittenAsAFormedRack()
        {
            // The window cannot produce such a design: its resolvers refuse it. Whatever does, no writer puts it below the
            // structural line, where main would read it as a formed rack: the Selectivo and the Push Back write it on the
            // structural line, and the Dinámico is not even wrapped in a project.
            Assert.Equal(StructuralLine, Version(Json(Rack.Selective, Structural.Mixed)));
            Assert.Equal(StructuralLine, Version(Json(Rack.PushBack, Structural.Mixed)));

            var refused = Assert.Throws<InvalidOperationException>(() => RackProject.ForDynamic(Dynamic(Structural.Mixed)));
            Assert.Equal(StructuralSystemSchema.MixedRejection, refused.Message);
        }

        [Fact]
        public void AFormedCabeceraInAStructuralRackIsRefusedOnReadToo()
        {
            var design = Selective(Structural.RackDefault);
            design.PostCabeceras.Add(new RackFrameConfigurationFactory(Catalog).Build(
                RackFrameTemplateCatalog.FindStandardOrDefault(), PostId, 120.0, 42.0));
            var store = new SelectivePalletDesignStore();
            var json = store.Serialize(SelectivePalletDesignDocument.From(design, "i72", "Prueba"));

            var error = Assert.Throws<InvalidOperationException>(() => store.Deserialize(json).ToDomain());

            Assert.Equal(StructuralSystemSchema.MixedRejection, error.Message);
        }

        [Fact]
        public void TheStoredCabeceraOfACalculatedModuleDoesNotMakeADinamicoAMixedDesign()
        {
            // The stored cabecera of a CALCULATED module is not an authority: the resolver builds it again with the type
            // of the rack. Only the cabeceras the user owns (a custom module, a line) are asked for the type.
            var catalog = Catalog;
            var design = Dynamic(Structural.RackDefault);
            var calculated = design.Modules.First(module => module.IsHeader);
            Assert.True(calculated.UseCalculatedHeaderConfiguration);
            calculated.HeaderConfiguration = new RackFrameConfigurationFactory(catalog).Build(
                RackFrameTemplateCatalog.FindStandardOrDefault(), catalog.Defaults.Post, 120.0, calculated.Length);

            var store = new RackProjectStore();
            var read = store.Deserialize(store.Serialize(RackProject.ForDynamic(design))).DynamicDesign;
            var system = new DynamicRackSystemResolver(catalog).Resolve(read).System;

            Assert.All(system.Modules.Where(module => module.IsHeader),
                module => Assert.Equal(FrameConstruction.StructuralBolted, module.AssociatedFrameConfiguration.Construction));
        }

        [Fact]
        public void AStructuralRackMadeInTheWindowIsWrittenOnItsLineAndReadsBack()
        {
            // What the three drafts of the window write for a structural rack is a design this build reads.
            var catalog = Catalog;

            var selective = SelectiveDraftEditor.CreateNew(catalog);
            selective.HeaderConstruction = FrameConstruction.StructuralBolted;
            selective.PostId = StructuralHeaderFixtures.Post;
            Assert.True(selective.Recompose(), selective.LastError);
            var selectiveJson = selective.SnapshotForWrite().DesignJson;
            Assert.Equal(StructuralLine, Version(selectiveJson));
            Read(Rack.Selective, selectiveJson);

            var dynamic = DynamicDraftEditor.CreateNew(catalog);
            dynamic.HeaderConstruction = FrameConstruction.StructuralBolted;
            Assert.True(dynamic.Recompose(), dynamic.LastError);
            var dynamicJson = dynamic.SnapshotForWrite().DesignJson;
            Assert.Equal(StructuralLine, Version(dynamicJson));
            Assert.Equal(FrameConstruction.StructuralBolted, new RackProjectStore().Deserialize(dynamicJson).DynamicDesign.HeaderConstruction);

            var pushBack = PushBackDraftEditor.CreateNew(catalog);
            pushBack.State.HeaderConstruction = FrameConstruction.StructuralBolted;
            Assert.True(pushBack.Recompose(), pushBack.LastError);
            var pushBackJson = pushBack.SnapshotForWrite().DesignJson;
            Assert.Equal(StructuralLine, Version(pushBackJson));
            Assert.Equal(FrameConstruction.StructuralBolted,
                new RackProjectStore().Deserialize(pushBackJson).PushBackDesign.Structure.HeaderConstruction);
        }

        [Theory]
        [MemberData(nameof(StructuralRacks))]
        public void StructuralContentBelowItsLineIsRefusedInsteadOfReadAsFormed(Rack rack, Structural structural)
        {
            var json = Json(rack, structural);

            foreach (var line in rack == Rack.Selective ? new[] { "1.0", "2.0" } : new[] { "2.0" })
            {
                var below = AtVersion(json, line);
                Assert.Throws<InvalidOperationException>(() => Read(rack, below));
            }
        }

        [Theory]
        [MemberData(nameof(Racks))]
        public void AMajorAboveTheStructuralLineIsStillRefused(Rack rack)
        {
            var future = AtVersion(Json(rack, Structural.RackDefault), "4.0");

            var error = Assert.Throws<InvalidOperationException>(() => Read(rack, future));
            Assert.Contains("versión más nueva", error.Message);
        }

        [Fact]
        public void ASelectivoThatLeftTheStructuralLineBehindNeverGoesBackDown()
        {
            var store = new SelectivePalletDesignStore();
            var saved = store.Deserialize(Json(Rack.Selective, Structural.RackDefault));

            var formedAgain = saved.WithDesign(Selective(null));

            Assert.Equal(StructuralLine, Version(store.Serialize(formedAgain)));
        }

        [Theory]
        [InlineData(Rack.Dynamic)]
        [InlineData(Rack.PushBack)]
        public void AWrapperThatLeftTheStructuralLineBehindNeverGoesBackDown(Rack rack)
        {
            var store = new RackProjectStore();
            var saved = store.Deserialize(Json(rack, Structural.RackDefault));
            var formedAgain = rack == Rack.Dynamic
                ? RackProject.ForDynamic(Dynamic(null))
                : RackProject.ForPushBack(PushBack(null));

            Assert.Equal(StructuralLine, Version(store.Serialize(formedAgain.WithSourceMetadataFrom(saved))));
        }

        [Fact]
        public void ABoundSelectivoThatBecomesStructuralMovesUpAndKeepsItsBinding()
        {
            var store = new SelectivePalletDesignStore();
            var bound = SelectivePalletDesignDocument.From(Selective(null), "i72", "Prueba");
            bound.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
            {
                [RackCad.Application.ProjectVariables.ProjectPropertyIds.SelectiveVerticalClearanceToken] =
                    SelectivePropertyValueDocument.ToProjectVariable("8a1d4e77-2c93-4b60-8f15-6e0b93a7c221")
            };
            var saved = store.Deserialize(store.Serialize(bound));
            Assert.Equal("2.0", saved.SchemaVersion);

            var json = store.Serialize(saved.WithDesign(Selective(Structural.RackDefault)));

            Assert.Equal(StructuralLine, Version(json));
            Assert.True(store.Deserialize(json).HasPropertyValues);
        }

        [Theory]
        [MemberData(nameof(Racks))]
        public void TheDesignLibraryDoesNotTakeARackWithStructuralCabeceras(Rack rack)
        {
            var store = new RackProjectStore();
            var project = rack == Rack.Selective
                ? RackProject.ForSelectiveRack(
                    SelectivePalletDesignDocument.From(Selective(Structural.RackDefault), "i72", "Prueba"))
                : rack == Rack.Dynamic
                    ? RackProject.ForDynamic(Dynamic(Structural.RackDefault))
                    : RackProject.ForPushBack(PushBack(Structural.RackDefault));
            var folder = Path.Combine(Path.GetTempPath(), "i72-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);

            try
            {
                var path = Path.Combine(folder, "rack" + RackProjectStore.FileExtension);

                var save = Assert.Throws<InvalidOperationException>(() => store.Save(project, path));
                Assert.Contains("biblioteca", save.Message);
                Assert.False(File.Exists(path));

                // A file put there by hand is refused too: the classic editors open the library and know no structural.
                File.WriteAllText(path, store.Serialize(project));
                var load = Assert.Throws<InvalidOperationException>(() => store.Load(path));
                Assert.Contains("biblioteca", load.Message);
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }
}
