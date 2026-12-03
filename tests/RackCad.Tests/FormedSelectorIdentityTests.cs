using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Catalogs;
using RackCad.Application.VentanaRackCad;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 INV-03 — the selectors of post, celosía and base plate of Selectivo, Dinámico, Push Back and the formed
    /// cabecera offer exactly the pieces of main. Three things hold it together:
    /// <list type="bullet">
    ///   <item>the three lists those selectors read hold exactly the ids of main (INV-02, StructuralCatalogTests);</item>
    ///   <item>each selector reads one of those three lists, unfiltered — checked here on the text of each selector;</item>
    ///   <item>no system and no classic editor reads a structural list — checked here on every file of theirs.</item>
    /// </list>
    /// The selectors that live in Application are also exercised directly. The classic configurator, which the three
    /// systems open, is exercised in the UI suite (FormedSelectorIdentityUiTests).
    /// </summary>
    public class FormedSelectorIdentityTests
    {
        private static readonly string[] StructuralLists =
        {
            "StructuralPostProfiles", "StructuralTrussProfiles", "StructuralBasePlates", "LatticePlates"
        };

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static DirectoryInfo RepoRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "RackCad.sln")))
            {
                directory = directory.Parent;
            }

            Assert.True(directory != null, "No se encontro la raiz del repositorio (RackCad.sln).");
            return directory;
        }

        private static string Read(string relative)
        {
            var path = Path.Combine(RepoRoot().FullName, relative.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(path), "No existe el archivo: " + relative);
            return File.ReadAllText(path);
        }

        // ---- The selectors that live in Application ------------------------------------------------------------

        [Fact]
        public void TheSelectiveEditorOffersExactlyThePostsOfMain()
        {
            var editor = new SelectiveDraftEditor(Catalog);

            Assert.Equal(new[] { TestCatalogIds.Profiles.Posts.Standard }, editor.PostChoices.Select(post => post.Id));
        }

        [Fact]
        public void TheDynamicEditorDoesNotKnowAStructuralPost()
        {
            var catalog = Catalog;
            Assert.NotEmpty(catalog.StructuralPostProfiles);

            // The editor accepts only posts in PostProfiles.
            Assert.All(catalog.StructuralPostProfiles, structural =>
                Assert.DoesNotContain(catalog.PostProfiles, post => string.Equals(post.Id, structural.Id, StringComparison.OrdinalIgnoreCase)));
            Assert.Equal(TestCatalogIds.Profiles.Posts.Standard, new DynamicDraftEditor(catalog).PostCatalogId);
        }

        // ---- Each selector reads one of the three legacy lists, unfiltered -------------------------------------

        public static IEnumerable<object[]> Selectors()
        {
            yield return new object[] { "src/RackCad.UI/Systems/Selective/RackSelectiveWindow.xaml.cs", "PostBox.ItemsSource = UiSupport.ToOptions(catalog?.PostProfiles);" };
            yield return new object[] { "src/RackCad.UI/Systems/Dynamic/RackDynamicSystemWindow.xaml.cs", "BuildPostOptions() => UiSupport.ToOptions(catalog?.PostProfiles);" };
            yield return new object[] { "src/RackCad.UI/Systems/PushBack/RackPushBackSystemWindow.xaml.cs", "PostBox.SetCatalogEntries(catalog?.PostProfiles, catalog?.Defaults?.Post);" };
            yield return new object[] { "src/RackCad.UI/VentanaRackCad/PushBackEditorViewModel.cs", "var posts = (_draft.Catalog.PostProfiles ??" };
            yield return new object[] { "src/RackCad.Application/VentanaRackCad/SelectiveDraftEditor.cs", "PostChoices => Choices(Catalog.PostProfiles);" };
            yield return new object[] { "src/RackCad.UI/RackFrames/RackFrameConfiguratorViewModel.cs", "PostProfileOptions = ToCatalogOptions(this.catalog.PostProfiles);" };
            yield return new object[] { "src/RackCad.UI/RackFrames/RackFrameConfiguratorViewModel.cs", "HorizontalProfileOptions = ToCatalogOptions(this.catalog.TrussProfiles);" };
            yield return new object[] { "src/RackCad.UI/RackFrames/RackFrameConfiguratorViewModel.cs", "DiagonalProfileOptions = ToCatalogOptions(this.catalog.TrussProfiles);" };
            yield return new object[] { "src/RackCad.UI/RackFrames/RackFrameConfiguratorViewModel.cs", "ReinforcementProfileOptions = ToCatalogOptions(this.catalog.PostProfiles);" };
            yield return new object[] { "src/RackCad.UI/RackFrames/RackFrameConfiguratorViewModel.cs", "BasePlateOptions = ToCatalogOptions(this.catalog.BasePlates);" };
        }

        [Theory]
        [MemberData(nameof(Selectors))]
        public void EachSelectorReadsOneOfTheThreeLegacyListsUnfiltered(string file, string selector)
        {
            Assert.Contains(selector, Read(file));
        }

        // ---- No system and no classic editor reads a structural list -------------------------------------------

        private static IEnumerable<string> FilesThatMustNotKnowTheStructuralLists()
        {
            var root = RepoRoot().FullName;

            IEnumerable<string> Under(string relative, Func<string, bool> filter = null)
                => Directory.EnumerateFiles(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)), "*.cs", SearchOption.AllDirectories)
                    .Where(path => filter == null || filter(Path.GetFileName(path)));

            // A-6 gives the system separator resolver an explicitly structural entry. The formed selectors remain closed.
            foreach (var path in Under("src/RackCad.Application/Systems", name => name != "StructuralSeparator.cs")) yield return path;
            foreach (var path in Under("src/RackCad.UI/Systems")) yield return path;
            foreach (var path in Under("src/RackCad.UI/RackFrames")) yield return path;

            // The RackCad window: everything that is not the cabecera editor — the editors of the systems, the
            // library, the shell. Only the cabecera editor may ever offer a structural piece.
            foreach (var path in Under("src/RackCad.Application/VentanaRackCad", name => !name.StartsWith("Cabecera", StringComparison.Ordinal))) yield return path;
            foreach (var path in Under("src/RackCad.UI/VentanaRackCad", name => !name.StartsWith("Cabecera", StringComparison.Ordinal))) yield return path;
        }

        [Fact]
        public void FormedSelectorsDoNotReadStructuralLists()
        {
            var files = FilesThatMustNotKnowTheStructuralLists().ToList();
            var pattern = new Regex(@"\b(" + string.Join("|", StructuralLists) + @")\b");

            // The census is not empty and does include the files of the selectors above.
            Assert.True(files.Count > 100, "El censo de archivos quedo vacio o corto: " + files.Count);
            Assert.Contains(files, path => path.EndsWith("RackSelectiveWindow.xaml.cs", StringComparison.Ordinal));
            Assert.Contains(files, path => path.EndsWith("RackFrameConfiguratorViewModel.cs", StringComparison.Ordinal));
            Assert.Contains(files, path => path.EndsWith("PushBackEditorViewModel.cs", StringComparison.Ordinal));
            Assert.Contains(files, path => path.EndsWith("SelectiveDraftEditor.cs", StringComparison.Ordinal));

            var offenders = files
                .Where(path => pattern.IsMatch(File.ReadAllText(path)))
                .Select(path => Path.GetRelativePath(RepoRoot().FullName, path))
                .ToList();

            Assert.True(offenders.Count == 0, "Leen una lista estructural: " + string.Join(", ", offenders));
        }

        [Fact]
        public void TheGuardDoesRecognizeAFileThatReadsAStructuralList()
        {
            // The positive control: the product does have readers of those lists, and the same pattern finds them.
            var pattern = new Regex(@"\b(" + string.Join("|", StructuralLists) + @")\b");

            Assert.Matches(pattern, Read("src/RackCad.Application/RackFrames/StructuralCabeceraResolver.cs"));
            Assert.Matches(pattern, Read("src/RackCad.Application/Catalogs/JsonRackCatalogProvider.cs"));
        }
    }
}
