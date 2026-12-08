using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Catalogs.Validation;
using RackCad.Application.RackFrames;
using RackCad.Domain.RackFrames;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 (ADR-0053) — the catalog of the structural bolted cabecera: the "construccion" column and its routing
    /// (INV-02), the lattice plates, the validator rules (INV-23) and the structural templates. The identity
    /// assertions compare ids, not the classifier: a list is right when it holds exactly the pieces it must.
    /// </summary>
    public class StructuralCatalogTests
    {
        private const string Post = "POSTE_CPS_3_X_5.21_TROQUEL_REDONDO";
        private const string Angle = "CELOSIA_ANGULO_1.5_X_1.5_3_16";
        private const string PlateM = "PLACA_CELOSIA_M";
        private const string WeldedBasePlate = "PLACA_BASE_DE_CABECERA_SOLDADA_DE_PLACA_CALIBRE_3_8";

        private static RackCatalog Shipped => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static IEnumerable<string> Ids<T>(IEnumerable<T> entries) where T : CatalogEntryBase
            => entries.Select(entry => entry.Id);

        // ---- INV-02: the shipped catalog ---------------------------------------------------------------------

        [Fact]
        public void TheLegacyListsHoldExactlyThePiecesOfMain()
        {
            var catalog = Shipped;

            Assert.Equal(new[] { TestCatalogIds.Profiles.Posts.Standard }, Ids(catalog.PostProfiles));
            Assert.Equal(new[] { TestCatalogIds.Profiles.Truss.Standard }, Ids(catalog.TrussProfiles));
            Assert.Equal(new[] { TestCatalogIds.BasePlates.Standard }, Ids(catalog.BasePlates));
            Assert.Equal(new[] { TestCatalogIds.Profiles.Spacers.Header }, Ids(catalog.SpacerProfiles));
        }

        [Fact]
        public void TheStructuralListsHoldExactlyTheAuthorizedPieces()
        {
            var catalog = Shipped;

            Assert.Equal(new[] { Post, "POSTE_CPS_4_X_6.7_TROQUEL_REDONDO" }, Ids(catalog.StructuralPostProfiles));
            Assert.Equal(new[] { Angle, "CELOSIA_ANGULO_2_X_2_1_8" }, Ids(catalog.StructuralTrussProfiles));
            Assert.Equal(new[] { WeldedBasePlate }, Ids(catalog.StructuralBasePlates));
            Assert.Equal(new[] { PlateM }, Ids(catalog.LatticePlates));
        }

        [Fact]
        public void TheInitialCaseCarriesTheDataTheOwnerDictated()
        {
            var catalog = Shipped;

            var plate = Assert.Single(catalog.LatticePlates);
            Assert.Equal(5.0, plate.Width);
            Assert.Equal(5.0, plate.Height);
            Assert.Equal(0.1875, plate.Thickness);

            var angle = catalog.StructuralTrussProfiles.Single(entry => entry.Id == Angle);
            Assert.Equal(0.75, angle.SobranteExtremo);

            var post = catalog.StructuralPostProfiles.Single(entry => entry.Id == Post);
            Assert.Equal(3.0, post.Width);
            Assert.Null(post.SobranteExtremo);

            // The formed celosía has no end allowance datum: absent stays null, it is never read as zero.
            Assert.Null(Assert.Single(catalog.TrussProfiles).SobranteExtremo);
        }

        [Fact]
        public void NoShippedRowIsRejectedByItsConstruccion()
        {
            Assert.Empty(JsonRackCatalogProvider.FromBaseDirectory().LoadRejectedRows());
        }

        [Fact]
        public void AStructuralPieceHasADescriptionLikeAnyOtherPiece()
        {
            var catalog = Shipped;

            Assert.NotEqual(Post, catalog.DescribeId(Post));
            Assert.NotEqual(Angle, catalog.DescribeId(Angle));
            Assert.NotEqual(WeldedBasePlate, catalog.DescribeId(WeldedBasePlate));
            Assert.NotEqual(PlateM, catalog.DescribeId(PlateM));
        }

        [Fact]
        public void TheShippedStructuralSeparatorIsSeparateAndDeclaresItsMeasuredPlantaGrip()
        {
            const string id = "SEPARADOR_DE_CABECERA_ESTRUCTURAL_DE_CINTA_CALIBRE_14";
            var catalog = Shipped;
            Assert.DoesNotContain(catalog.SpacerProfiles, item => item.Id == id);
            Assert.Equal(id, Assert.Single(catalog.StructuralSpacerProfiles).Id);
            Assert.Equal(new[] { "Distance1", "LONGITUD" },
                CatalogBlockParameters.ExpectedParameters(catalog, id, "PLANTA").OrderBy(name => name));
        }
        // ---- Routing on a synthetic folder --------------------------------------------------------------------

        private const string RoutedSecciones =
            "rol,id,displayName,construccion,sobranteExtremo\n"
            + "POSTE,P_VACIA,Poste formado,,\n"
            + "POSTE,P_FORMADA,Poste formado explicito,FORMADA,\n"
            + "POSTE,P_ESTRUCTURAL,Poste estructural, estructural ,\n"
            + "CELOSIA,T_FORMADA,Celosia formada,,\n"
            + "CELOSÍA,T_ESTRUCTURAL,Celosia estructural,ESTRUCTURAL,0.75\n"
            + "LARGUERO,B_FORMADO,Larguero,,\n"
            + "SEPARADOR,S_FORMADO,Separador,,\n"
            + "LARGUERO,B_ESTRUCTURAL,Larguero mal marcado,ESTRUCTURAL,\n"
            + "SEPARADOR,S_ESTRUCTURAL,Separador estructural,ESTRUCTURAL,\n"
            + "POSTE,P_RARA,Poste con construccion rara,SOLDADA,\n";

        private const string RoutedBasePlates =
            "id,displayName,construccion\n"
            + "BP_FORMADA,Placa formada,\n"
            + "BP_ESTRUCTURAL,Placa estructural,ESTRUCTURAL\n"
            + "BP_RARA,Placa rara,OTRA\n";

        private static void WithFolder(IDictionary<string, string> files, Action<string> body)
        {
            var directory = Path.Combine(Path.GetTempPath(), "RackCadI72_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                foreach (var file in files)
                {
                    File.WriteAllText(Path.Combine(directory, file.Key), file.Value);
                }

                body(directory);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        private static IDictionary<string, string> RoutedFolder() => new Dictionary<string, string>
        {
            ["secciones.csv"] = RoutedSecciones,
            ["base-plates.csv"] = RoutedBasePlates
        };

        [Fact]
        public void EachRowGoesToTheListOfItsRolAndItsConstruccion()
        {
            WithFolder(RoutedFolder(), directory =>
            {
                var catalog = new JsonRackCatalogProvider(directory).Load();

                Assert.Equal(new[] { "P_VACIA", "P_FORMADA" }, Ids(catalog.PostProfiles));
                Assert.Equal(new[] { "T_FORMADA" }, Ids(catalog.TrussProfiles));
                Assert.Equal(new[] { "B_FORMADO" }, Ids(catalog.BeamProfiles));
                Assert.Equal(new[] { "S_FORMADO" }, Ids(catalog.SpacerProfiles));
                Assert.Equal(new[] { "BP_FORMADA" }, Ids(catalog.BasePlates));

                Assert.Equal(new[] { "P_ESTRUCTURAL" }, Ids(catalog.StructuralPostProfiles));
                Assert.Equal(new[] { "T_ESTRUCTURAL" }, Ids(catalog.StructuralTrussProfiles));
                Assert.Equal(new[] { "S_ESTRUCTURAL" }, Ids(catalog.StructuralSpacerProfiles));
                Assert.Equal(new[] { "BP_ESTRUCTURAL" }, Ids(catalog.StructuralBasePlates));

                Assert.Equal(0.75, Assert.Single(catalog.StructuralTrussProfiles).SobranteExtremo);
            });
        }

        [Fact]
        public void TheProviderHandsOverTheRowsItDidNotLoadWithTheirFileIdAndReason()
        {
            WithFolder(RoutedFolder(), directory =>
            {
                var rejected = new JsonRackCatalogProvider(directory).LoadRejectedRows();

                Assert.Equal(
                    new[]
                    {
                        "secciones.csv|B_ESTRUCTURAL|" + CatalogConstructions.ConstruccionNotAllowedCode,
                        "secciones.csv|P_RARA|" + CatalogConstructions.UnknownConstruccionCode,
                        "base-plates.csv|BP_RARA|" + CatalogConstructions.UnknownConstruccionCode
                    },
                    rejected.Select(row => row.File + "|" + row.Id + "|" + row.Code));
                Assert.All(rejected, row => Assert.False(string.IsNullOrWhiteSpace(row.Message)));
            });
        }

        [Fact]
        public void AFolderWithoutTheColumnLoadsEverythingAsFormed()
        {
            var files = new Dictionary<string, string>
            {
                ["secciones.csv"] = "rol,id,displayName\nPOSTE,P1,Poste\nCELOSIA,T1,Celosia\n",
                ["base-plates.csv"] = "id,displayName\nBP1,Placa\n"
            };

            WithFolder(files, directory =>
            {
                var provider = new JsonRackCatalogProvider(directory);
                var catalog = provider.Load();

                Assert.Equal(new[] { "P1" }, Ids(catalog.PostProfiles));
                Assert.Equal(new[] { "T1" }, Ids(catalog.TrussProfiles));
                Assert.Equal(new[] { "BP1" }, Ids(catalog.BasePlates));
                Assert.Empty(catalog.StructuralPostProfiles);
                Assert.Empty(catalog.StructuralTrussProfiles);
                Assert.Empty(catalog.StructuralBasePlates);
                Assert.Empty(catalog.LatticePlates);
                Assert.Empty(provider.LoadRejectedRows());
            });
        }

        [Theory]
        [InlineData(null, true, FrameConstruction.Formed)]
        [InlineData("", true, FrameConstruction.Formed)]
        [InlineData("   ", true, FrameConstruction.Formed)]
        [InlineData("FORMADA", true, FrameConstruction.Formed)]
        [InlineData(" formada ", true, FrameConstruction.Formed)]
        [InlineData("ESTRUCTURAL", true, FrameConstruction.StructuralBolted)]
        [InlineData("estructural", true, FrameConstruction.StructuralBolted)]
        [InlineData("ESTRUCTURAL ATORNILLADA", false, FrameConstruction.Formed)]
        [InlineData("SOLDADA", false, FrameConstruction.Formed)]
        public void TheConstruccionColumnHasOneClassifier(string value, bool recognized, FrameConstruction expected)
        {
            Assert.Equal(recognized, CatalogConstructions.TryClassify(value, out var construction));
            Assert.Equal(expected, construction);
        }

        // ---- INV-23: the validator -----------------------------------------------------------------------------

        [Fact]
        public void TheValidatorReportsEveryRowRejectedByItsConstruccionAsAnError()
        {
            WithFolder(RoutedFolder(), directory =>
            {
                var report = CatalogValidator.ValidateDirectory(directory);

                Assert.Equal(
                    new[] { "base-plates.csv: BP_RARA", "secciones.csv: P_RARA" },
                    report.WithCode(CatalogConstructions.UnknownConstruccionCode).Select(issue => issue.Location).OrderBy(l => l, StringComparer.Ordinal));
                Assert.Equal(
                    new[] { "secciones.csv: B_ESTRUCTURAL" },
                    report.WithCode(CatalogConstructions.ConstruccionNotAllowedCode).Select(issue => issue.Location).OrderBy(l => l, StringComparer.Ordinal));
                Assert.All(
                    report.WithCode(CatalogConstructions.UnknownConstruccionCode).Concat(report.WithCode(CatalogConstructions.ConstruccionNotAllowedCode)),
                    issue => Assert.Equal(CatalogValidationSeverity.Error, issue.Severity));
            });
        }

        private static RackCatalog CatalogWithBothConstructions() => new RackCatalog
        {
            Views = new List<ViewCatalogEntry> { new ViewCatalogEntry { Id = "LATERAL" } },
            PostProfiles = new List<ProfileCatalogEntry> { new ProfileCatalogEntry { Id = "PF" } },
            TrussProfiles = new List<ProfileCatalogEntry> { new ProfileCatalogEntry { Id = "TF" } },
            BasePlates = new List<BasePlateCatalogEntry> { new BasePlateCatalogEntry { Id = "BF" } },
            StructuralPostProfiles = new List<ProfileCatalogEntry> { new ProfileCatalogEntry { Id = "PS" } },
            StructuralTrussProfiles = new List<ProfileCatalogEntry> { new ProfileCatalogEntry { Id = "TS" } },
            StructuralBasePlates = new List<BasePlateCatalogEntry> { new BasePlateCatalogEntry { Id = "BS" } },
            LatticePlates = new List<LatticePlateCatalogEntry> { new LatticePlateCatalogEntry { Id = "LP" } },
            ConnectionPoints = new List<ConnectionPointCatalogEntry> { new ConnectionPointCatalogEntry { Id = "CP" } }
        };

        [Fact]
        public void AStructuralPieceIsAKnownPieceForTheLayoutAndTheBlocks()
        {
            var catalog = CatalogWithBothConstructions();
            var pieces = new[] { "PS", "TS", "BS", "LP" };
            catalog.ConnectionLayout = pieces
                .Select(piece => new ConnectionLayoutEntry { PieceId = piece, ConnectionPointId = "CP", View = "LATERAL" }).ToList();
            catalog.Blocks = pieces
                .Select(piece => new BlockCatalogEntry { PieceId = piece, View = "LATERAL", BlockName = piece + "_LATERAL" }).ToList();

            var report = CatalogValidator.Validate(catalog);

            Assert.True(report.IsValid(), report.Format());
            Assert.Empty(report.WithCode("INVALID_LAYOUT_PIECE_REF"));
            Assert.Empty(report.WithCode("UNRESOLVED_BLOCK_PIECE"));
        }

        [Fact]
        public void ADuplicatedLatticePlateIdIsAnError()
        {
            var catalog = CatalogWithBothConstructions();
            catalog.LatticePlates = new List<LatticePlateCatalogEntry>
            {
                new LatticePlateCatalogEntry { Id = "LP" },
                new LatticePlateCatalogEntry { Id = "lp" }
            };

            var issue = Assert.Single(CatalogValidator.Validate(catalog).WithCode("DUPLICATE_ID"));

            Assert.Equal(CatalogValidationSeverity.Error, issue.Severity);
            Assert.Equal("LP", issue.Location, ignoreCase: true);
        }

        private static StructuralHeaderTemplate GoodStructuralTemplate() => new StructuralHeaderTemplate
        {
            Id = "EST",
            Name = "Estructural",
            BasePlate = "BS",
            LatticePlate = "LP",
            HorizontalProfile = "TS",
            DiagonalProfile = "TS",
            CelosiaStartElevation = 8.0
        };

        private static CatalogValidationReport ValidateTemplates(
            IReadOnlyList<RackFrameTemplate> formed, IReadOnlyList<StructuralHeaderTemplate> structural)
            => CatalogValidator.Validate(CatalogWithBothConstructions(), formedTemplates: formed, structuralTemplates: structural);

        [Fact]
        public void AStructuralTemplateWithItsFourLayoutPiecesIsClean()
        {
            var report = ValidateTemplates(null, new[] { GoodStructuralTemplate() });

            Assert.True(report.IsValid(), report.Format());
        }

        public static IEnumerable<object[]> BrokenStructuralTemplatePieces()
        {
            // field, value, formed id of the same kind, expected code
            foreach (var field in new[] { "BasePlate", "LatticePlate", "HorizontalProfile", "DiagonalProfile" })
            {
                yield return new object[] { field, "", "STRUCTURAL_TEMPLATE_EMPTY_PIECE" };
                yield return new object[] { field, "   ", "STRUCTURAL_TEMPLATE_EMPTY_PIECE" };
                yield return new object[] { field, "NO_EXISTE", "STRUCTURAL_TEMPLATE_UNKNOWN_PIECE" };
            }

            yield return new object[] { "BasePlate", "BF", "STRUCTURAL_TEMPLATE_FORMED_PIECE" };
            yield return new object[] { "HorizontalProfile", "TF", "STRUCTURAL_TEMPLATE_FORMED_PIECE" };
            yield return new object[] { "DiagonalProfile", "TF", "STRUCTURAL_TEMPLATE_FORMED_PIECE" };
            // A piece of the structural catalog in the wrong slot is not the piece the slot asks for either.
            yield return new object[] { "LatticePlate", "BS", "STRUCTURAL_TEMPLATE_UNKNOWN_PIECE" };
        }

        [Theory]
        [MemberData(nameof(BrokenStructuralTemplatePieces))]
        public void AStructuralTemplateWithAnEmptyUnknownOrFormedPieceIsAnError(string field, string value, string expectedCode)
        {
            var template = GoodStructuralTemplate();
            typeof(StructuralHeaderTemplate).GetProperty(field).SetValue(template, value);

            var report = ValidateTemplates(null, new[] { template });

            var issue = Assert.Single(report.Errors);
            Assert.Equal(expectedCode, issue.Code);
            Assert.Contains("EST", issue.Location);
            Assert.Contains(field, issue.Location);
        }

        private static RackFrameTemplate GoodFormedTemplate() => new RackFrameTemplate
        {
            Id = "FOR",
            Name = "Formada",
            Post = "PF",
            BasePlate = "BF",
            DiagonalProfile = "TF",
            Horizontals = new List<TemplateHorizontal> { new TemplateHorizontal { Profile = "TF" }, new TemplateHorizontal { Profile = "TF" } }
        };

        [Fact]
        public void AFormedTemplateIsCleanEvenWhenItNamesAPieceTheCatalogDoesNotHave()
        {
            // Unchanged behavior: an empty or unknown id in a formed template falls back to defaults.json.
            var template = GoodFormedTemplate();
            template.Post = string.Empty;
            template.DiagonalProfile = "NO_EXISTE";

            Assert.True(ValidateTemplates(new[] { template }, null).IsValid());
        }

        public static IEnumerable<object[]> StructuralPiecesInAFormedTemplate()
        {
            yield return new object[] { "Post", "PS" };
            yield return new object[] { "BasePlate", "BS" };
            yield return new object[] { "DiagonalProfile", "TS" };
            yield return new object[] { "Horizontals", "TS" };
            yield return new object[] { "Post", "LP" };
        }

        [Theory]
        [MemberData(nameof(StructuralPiecesInAFormedTemplate))]
        public void AFormedTemplateWithAStructuralPieceIsAnError(string field, string structuralId)
        {
            var template = GoodFormedTemplate();
            if (field == "Horizontals")
            {
                template.Horizontals = new List<TemplateHorizontal> { new TemplateHorizontal { Profile = "TF" }, new TemplateHorizontal { Profile = structuralId } };
            }
            else
            {
                typeof(RackFrameTemplate).GetProperty(field).SetValue(template, structuralId);
            }

            var issue = Assert.Single(ValidateTemplates(new[] { template }, null).Errors);

            Assert.Equal("FORMED_TEMPLATE_STRUCTURAL_PIECE", issue.Code);
            Assert.Contains("FOR", issue.Location);
        }

        [Fact]
        public void TheValidatorReadsTheTemplatesOfTheFolderItValidates()
        {
            var files = new Dictionary<string, string>
            {
                ["secciones.csv"] = "rol,id,displayName,construccion\nPOSTE,PF,Poste formado,\nPOSTE,PS,Poste estructural,ESTRUCTURAL\n",
                ["header-templates.json"] = "[{\"id\":\"FOR\",\"name\":\"Formada\",\"post\":\"PS\",\"horizontals\":[{\"elevation\":0,\"profile\":\"X\"}]}]",
                ["structural-header-templates.json"] = "[{\"id\":\"EST\",\"name\":\"Estructural\",\"post\":\"PF\"}]"
            };

            WithFolder(files, directory =>
            {
                var report = CatalogValidator.ValidateDirectory(directory);

                Assert.Single(report.WithCode("FORMED_TEMPLATE_STRUCTURAL_PIECE"));
                Assert.Empty(report.WithCode("STRUCTURAL_TEMPLATE_FORMED_PIECE"));
                // basePlate, latticePlate, horizontalProfile and diagonalProfile are missing in the structural one.
                Assert.Equal(4, report.WithCode("STRUCTURAL_TEMPLATE_EMPTY_PIECE").Count());
            });
        }

        // ---- The templates (A-6) -------------------------------------------------------------------------------

        [Fact]
        public void TheShippedStructuralTemplateIsTheOneTheOwnerDictated()
        {
            var template = Assert.Single(StructuralHeaderTemplateProvider.FromBaseDirectory().Load());

            Assert.Equal("EST-CPS3", template.Id);
            Assert.Equal("Estructural estándar", template.Name);
            Assert.Equal(240.0, template.DefaultHeight);
            Assert.Equal(42.0, template.DefaultDepth);
            Assert.Equal(Post, Shipped.Defaults.StructuralPost);
            Assert.Equal(WeldedBasePlate, template.BasePlate);
            Assert.Equal(PlateM, template.LatticePlate);
            Assert.Equal(Angle, template.HorizontalProfile);
            Assert.Equal(Angle, template.DiagonalProfile);
            Assert.Equal(8.0, template.CelosiaStartElevation);
            Assert.Equal(BracingPattern.SingleDiagonal, template.DefaultArrangement);
        }

        [Fact]
        public void TheFormedTemplateListIsExactlyTheOneOfMain()
        {
            var expected = new[] { "STD-3P", "COMPACT-2P", "TALL-4P" };

            Assert.Equal(expected, RackFrameTemplateProvider.FromBaseDirectory().Load().Select(template => template.Id));
            Assert.Equal(expected, RackFrameTemplateCatalog.All.Select(template => template.Id));
        }

        [Fact]
        public void AFolderWithoutTheStructuralTemplateFileHasNoStructuralTemplates()
        {
            WithFolder(new Dictionary<string, string>(), directory =>
                Assert.Empty(new StructuralHeaderTemplateProvider(directory).Load()));
        }
    }
}
