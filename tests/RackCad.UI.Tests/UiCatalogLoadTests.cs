using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Catalogs;
using RackCad.Application.Diagnostics;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>The log sink and the "already reported" memory are process-wide, so nothing may load a catalog beside these tests.</summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class UiCatalogLoadCollection
    {
        public const string Name = "UiCatalogLoad";
    }

    /// <summary>
    /// H04 (partial): the UI keeps working with an empty catalog when the load fails, but the cause must reach the
    /// diagnostics log. Nothing here is shown on screen.
    /// </summary>
    [Collection(UiCatalogLoadCollection.Name)]
    public sealed class UiCatalogLoadTests : IDisposable
    {
        private readonly string directory = Path.Combine(Path.GetTempPath(), "rackcad-ui-catalog-" + Guid.NewGuid().ToString("N"));
        private readonly IDisposable redirect;

        public UiCatalogLoadTests()
        {
            redirect = RackLog.RedirectForTests(directory);
            UiSupport.LoadCatalogSafe(Usable); // a correct load forgets what earlier tests reported
        }

        public void Dispose()
        {
            UiSupport.LoadCatalogSafe(Usable);
            redirect.Dispose();
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        private string Log => Directory.Exists(directory)
            ? string.Concat(Directory.EnumerateFiles(directory, "*.log").Select(File.ReadAllText))
            : string.Empty;

        private static RackCatalog Usable() => new RackCatalog { PostProfiles = new[] { new ProfileCatalogEntry { Id = "POSTE" } } };

        private static RackCatalog Fail(string message) => throw new InvalidOperationException(message);

        private static int Count(string text, string part) => Regex.Matches(text, Regex.Escape(part)).Count;

        [Fact]
        public void A_failed_load_is_logged_with_its_cause_and_gives_an_empty_catalog()
        {
            var catalog = UiSupport.LoadCatalogSafe(() => Fail("secciones ilegible"));

            Assert.NotNull(catalog);
            Assert.Empty(catalog.PostProfiles);
            Assert.Contains("ERROR", Log);
            Assert.Contains(nameof(InvalidOperationException), Log);
            Assert.Contains("secciones ilegible", Log);
            Assert.DoesNotContain("WARN", Log);
        }

        [Fact]
        public void An_empty_catalog_leaves_a_warning_that_is_not_a_failure()
        {
            var empty = new RackCatalog();

            Assert.Same(empty, UiSupport.LoadCatalogSafe(() => empty));
            Assert.Contains("WARN", Log);
            Assert.DoesNotContain("ERROR", Log);
        }

        [Fact]
        public void A_catalog_with_blocks_and_no_profiles_leaves_one_warning_of_its_own()
        {
            var blocks = new RackCatalog { Blocks = new[] { new BlockCatalogEntry() } };

            for (var opening = 0; opening < 3; opening++) Assert.Same(blocks, UiSupport.LoadCatalogSafe(() => blocks));

            Assert.Equal(1, Count(Log, "WARN"));
            Assert.Contains("sin perfiles", Log);
            Assert.DoesNotContain("se cargo vacio", Log);
            Assert.DoesNotContain("ERROR", Log);
        }

        [Fact]
        public void A_loader_without_a_catalog_gives_an_empty_one()
        {
            Assert.NotNull(UiSupport.LoadCatalogSafe(() => null));
            Assert.Contains("WARN", Log);
        }

        [Fact]
        public void A_correct_catalog_is_returned_as_is_and_writes_nothing()
        {
            var usable = Usable();

            Assert.Same(usable, UiSupport.LoadCatalogSafe(() => usable));
            Assert.Empty(Log);
        }

        [Fact]
        public void The_shipped_catalog_is_the_shared_instance_and_writes_nothing()
        {
            Assert.Same(JsonRackCatalogProvider.FromBaseDirectory().Load(), UiSupport.LoadCatalogSafe());
            Assert.Empty(Log);
        }

        [Fact]
        public void The_same_problem_is_logged_once_even_when_problems_alternate()
        {
            for (var opening = 0; opening < 3; opening++)
            {
                UiSupport.LoadCatalogSafe(() => Fail("causa uno"));
                UiSupport.LoadCatalogSafe(() => new RackCatalog());
                UiSupport.LoadCatalogSafe(() => Fail("causa dos"));
            }

            Assert.Equal(2, Count(Log, "ERROR"));
            Assert.Equal(1, Count(Log, "WARN"));
            Assert.Contains("causa uno", Log);
            Assert.Contains("causa dos", Log);
        }

        [Fact]
        public void A_problem_that_returns_after_a_correct_load_is_logged_again()
        {
            UiSupport.LoadCatalogSafe(() => Fail("vuelve"));
            var once = Count(Log, "ERROR");
            UiSupport.LoadCatalogSafe(Usable);
            UiSupport.LoadCatalogSafe(() => Fail("vuelve"));

            Assert.Equal(1, once);
            Assert.Equal(2, Count(Log, "ERROR"));
        }
    }
}
