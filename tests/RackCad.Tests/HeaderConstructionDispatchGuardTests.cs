using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Catalogs;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 A-7 — what a construction means to a system is answered in ONE place
    /// (<see cref="HeaderConstructionRules"/>), the structural templates travel with the catalog, and the branches on
    /// the construction that remain in the system files are counted so that they do not grow.
    /// </summary>
    public class HeaderConstructionDispatchGuardTests
    {
        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        // ---- the authority -----------------------------------------------------------------------------------------

        [Fact]
        public void TheRulesOfEachConstructionAreTheOnesTheSystemsUsed()
        {
            var formed = HeaderConstructionRules.For(FrameConstruction.Formed);
            var structural = HeaderConstructionRules.For(FrameConstruction.StructuralBolted);

            Assert.Same(HeaderConstructionRules.Formed, formed);
            Assert.Same(HeaderConstructionRules.StructuralBolted, structural);
            Assert.False(formed.IsStructural);
            Assert.True(structural.IsStructural);

            Assert.Equal("TROQUEL_LARGUERO", formed.PostBeamPoint);
            Assert.Equal(2.0, formed.PostPitch);
            Assert.Equal("TROQUEL", structural.PostBeamPoint);
            Assert.Equal(4.0, structural.PostPitch);

            // I-72 A-9 (Owner): the reinforcement of a structural post is a second channel on the plate of its post.
            Assert.True(formed.ReinforcementHasOwnBasePlate);
            Assert.False(structural.ReinforcementHasOwnBasePlate);
        }

        [Fact]
        public void EachConstructionOffersItsOwnPostsAndItsOwnBasePlate()
        {
            var catalog = Catalog;
            var formed = HeaderConstructionRules.Formed;
            var structural = HeaderConstructionRules.StructuralBolted;

            Assert.Same(catalog.PostProfiles, formed.Posts(catalog));
            Assert.Same(catalog.StructuralPostProfiles, structural.Posts(catalog));
            Assert.Equal(catalog.Defaults.BasePlate, formed.DefaultBasePlateId(catalog));
            Assert.Equal(StructuralHeaderFixtures.WeldedBasePlate, structural.DefaultBasePlateId(catalog));

            Assert.Empty(structural.Posts(null));
            Assert.Null(structural.DefaultBasePlateId(new RackCatalog()));
        }

        // ---- the templates travel with the catalog -----------------------------------------------------------------

        [Fact]
        public void TheCatalogCarriesTheStructuralTemplatesOfItsFolder()
        {
            var catalog = Catalog;

            var template = Assert.Single(catalog.StructuralHeaderTemplates);
            Assert.Equal("EST-CPS3", template.Id);
            Assert.Same(template, SystemCabecera.DefaultTemplate(catalog));

            // One load per change of the folder: the next load hands the same snapshot, templates included.
            Assert.Same(catalog.StructuralHeaderTemplates, Catalog.StructuralHeaderTemplates);
        }

        [Fact]
        public void ASystemBuildsItsStructuralCabeceraFromTheCatalogItWasGiven()
        {
            var catalog = Catalog;
            var built = SystemCabecera.BuildStructural(catalog, StructuralHeaderFixtures.Post, 132.0, 42.0);
            Assert.Equal(FrameConstruction.StructuralBolted, built.Construction);

            // A catalog with no template says so, whatever the folder next to the assembly holds.
            var without = new RackCatalog
            {
                StructuralPostProfiles = catalog.StructuralPostProfiles,
                StructuralTrussProfiles = catalog.StructuralTrussProfiles,
                StructuralBasePlates = catalog.StructuralBasePlates,
                LatticePlates = catalog.LatticePlates,
                ConnectionLayout = catalog.ConnectionLayout,
                Blocks = catalog.Blocks,
                Defaults = catalog.Defaults
            };
            Assert.Null(SystemCabecera.DefaultTemplate(without));
            var refused = Assert.Throws<RackOutputBlockedException>(
                () => SystemCabecera.BuildStructural(without, StructuralHeaderFixtures.Post, 132.0, 42.0));
            Assert.Contains("plantilla", refused.Message);
        }

        [Fact]
        public void ATemplatesFileThatIsNotJsonLeavesTheCatalogWithoutTemplatesAndTheRestLoaded()
        {
            var folder = Path.Combine(Path.GetTempPath(), "rackcad-i72-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                foreach (var file in Directory.EnumerateFiles(CatalogDirectory.Resolve()))
                {
                    File.Copy(file, Path.Combine(folder, Path.GetFileName(file)));
                }

                File.WriteAllText(Path.Combine(folder, StructuralHeaderTemplateProvider.TemplatesFile), "{ esto no es JSON");

                var catalog = new JsonRackCatalogProvider(folder).Load();

                Assert.Empty(catalog.StructuralHeaderTemplates);
                Assert.NotEmpty(catalog.PostProfiles);
                Assert.NotEmpty(catalog.StructuralPostProfiles);
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        // ---- the branches that remain ------------------------------------------------------------------------------

        // How many times each file of Systems/ names a construction (comments apart). The number is exact on purpose:
        // when it goes DOWN, lower it here; when a change makes it go UP, the value belongs in HeaderConstructionRules
        // (or the behaviour in SystemCabecera), not in one more branch of a resolver or a builder.
        private static readonly IReadOnlyDictionary<string, int> Branches = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["Dynamic/DynamicFrontGeometry.cs"] = 3,
            ["Dynamic/DynamicRackSystemBuilder.cs"] = 2,
            ["Dynamic/DynamicRackSystemResolver.cs"] = 2,
            ["Dynamic/DynamicSeparatorGeometry.cs"] = 2,
            ["Dynamic/DynamicSystemFrontalBuilder.cs"] = 1,
            ["Dynamic/DynamicSystemLateralBuilder.cs"] = 2,
            ["Dynamic/DynamicSystemPlantaBuilder.cs"] = 2,
            ["PickTower/PickTowerExample.cs"] = 1, // I-79 (Lote 7): the type of the example, a value and not a branch
            ["Mezzanine/MezzanineAssembly.cs"] = 1, // I-78 (Lote 5): the mezzanine is of formed posts only, a value and not a branch
            ["Mezzanine/MezzanineCatalog.cs"] = 1, // I-78 (Lote 5): the posts it offers are the formed ones
            ["PushBack/PushBackEditableState.cs"] = 2,
            ["PushBack/PushBackEditorDesignAssembler.cs"] = 1,
            ["PushBack/PushBackTroquelGrid.cs"] = 1,
            ["Selective/SelectiveBomBuilder.cs"] = 2,
            ["Selective/SelectiveCabeceraAuthority.cs"] = 4,
            ["Selective/SelectiveFrontalBuilder.cs"] = 1,
            ["Selective/SelectiveGeometryResolver.cs"] = 3,
            ["Selective/SelectivePostGeometry.cs"] = 1,
            ["Selective/SelectiveStructuralBeams.cs"] = 2,
            ["Shared/AuthoredCanonical.cs"] = 2,
            ["Shared/AuthoredRawReader.Shapes.cs"] = 1,
        };

        private static readonly Regex Construction = new Regex(@"FrameConstruction\.(StructuralBolted|Formed)\b", RegexOptions.Compiled);

        [Fact]
        public void TheBranchesOnTheConstructionInTheSystemFilesDoNotGrow()
        {
            var systems = Path.Combine(Application(), "Systems");
            var found = Directory.EnumerateFiles(systems, "*.cs", SearchOption.AllDirectories)
                .Select(file => (Name: Path.GetRelativePath(systems, file).Replace('\\', '/'), Count: Construction.Matches(Code(file)).Count))
                .Where(file => file.Count > 0)
                .ToDictionary(file => file.Name, file => file.Count, StringComparer.OrdinalIgnoreCase);

            var differences = found.Keys.Union(Branches.Keys, StringComparer.OrdinalIgnoreCase)
                .Select(name => (Name: name, Now: found.TryGetValue(name, out var now) ? now : 0, Pinned: Branches.TryGetValue(name, out var pinned) ? pinned : 0))
                .Where(file => file.Now != file.Pinned)
                .OrderBy(file => file.Name, StringComparer.Ordinal)
                .Select(file => file.Name + ": ahora " + file.Now + ", fijado " + file.Pinned)
                .ToList();

            Assert.True(differences.Count == 0,
                "Las ramas por tipo de cabecera en Systems/ cambiaron. Si bajaron, baja el número fijado; si subieron, el valor va a "
                + "HeaderConstructionRules (o el comportamiento a SystemCabecera), no a una rama más:\n" + string.Join("\n", differences));
        }

        [Fact]
        public void TheHookAndThePitchOfTheStructuralPostAreNamedOnlyByTheAuthority()
        {
            var application = Application();
            var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "RackFrames/HeaderConstructionRules.cs",
                "RackFrames/StructuralCabeceraIds.cs",
                "Systems/Shared/StructuralSeparator.cs", // structural only: it has no formed side to branch from
            };

            var others = Directory.EnumerateFiles(application, "*.cs", SearchOption.AllDirectories)
                .Where(file => !file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                               && !file.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
                .Where(file => Regex.IsMatch(Code(file), @"StructuralCabeceraIds\.(PostTroquel|PostPitch)\b"))
                .Select(file => Path.GetRelativePath(application, file).Replace('\\', '/'))
                .Where(name => !allowed.Contains(name))
                .ToList();

            Assert.Empty(others);
        }

        [Fact]
        public void NoSystemReadsTheTemplatesFileByItself()
        {
            var application = Application();
            var readers = Directory.EnumerateFiles(Path.Combine(application, "Systems"), "*.cs", SearchOption.AllDirectories)
                .Append(Path.Combine(application, "RackFrames", "SystemCabecera.cs"))
                .Where(file => Code(file).Contains("StructuralHeaderTemplateProvider", StringComparison.Ordinal))
                .Select(Path.GetFileName)
                .ToList();

            Assert.Empty(readers);
        }

        [Fact]
        public void NoEditorOfARackOffersACabeceraTypeForOneLine()
        {
            // I-72 A-8: a rack has ONE cabecera type. The doors A-6 opened to mix them are gone, and they do not come back.
            var source = Path.GetDirectoryName(Application());
            var doors = new Regex(@"HeaderLineChoices|SetLineHeaderConstruction|Tipo de cabecera por l[ií]nea");
            var offenders = new[] { Path.Combine(source, "RackCad.UI", "VentanaRackCad"), Path.Combine(source, "RackCad.Application", "VentanaRackCad") }
                .SelectMany(folder => Directory.EnumerateFiles(folder, "*.*", SearchOption.AllDirectories))
                .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
                .Where(file => doors.IsMatch(File.ReadAllText(file)))
                .Select(Path.GetFileName)
                .ToList();

            Assert.Empty(offenders);
        }

        [Fact]
        public void TheCountOfTheGuardSeesABranchAndIgnoresAComment()
        {
            const string sample = "// FrameConstruction.StructuralBolted en un comentario\n"
                + "/* FrameConstruction.Formed en otro */\n"
                + "if (x == FrameConstruction.StructuralBolted) { } else if (y != FrameConstruction.Formed) { }\n"
                + "var z = FrameConstruction.FormedButNotThis;";

            Assert.Equal(2, Construction.Matches(Strip(sample)).Count);
        }

        // ---- the source --------------------------------------------------------------------------------------------

        private static string Application()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "RackCad.sln")))
            {
                directory = directory.Parent;
            }

            Assert.NotNull(directory);
            return Path.Combine(directory.FullName, "src", "RackCad.Application");
        }

        private static string Code(string file) => Strip(File.ReadAllText(file));

        private static string Strip(string source)
            => Regex.Replace(Regex.Replace(source, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline), @"//[^\r\n]*", string.Empty);
    }
}
