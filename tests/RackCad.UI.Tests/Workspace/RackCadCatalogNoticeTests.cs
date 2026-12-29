#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Windows;
using RackCad.Application.Catalogs;
using RackCad.Application.Diagnostics;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// H04 (partial): with a catalog that fails, the editors of the RackCad window open with empty lists. «Nuevo» says it, with one text for a
    /// failure and another for an empty catalog. The views are laid out without a window, so nothing takes the focus.
    /// </summary>
    [Collection(UiCatalogLoadCollection.Name)]
    public sealed class RackCadCatalogNoticeTests : IDisposable
    {
        private const string PrivatePath = @"C:\Users\alguien\catalogs\secciones.csv";

        private readonly string directory = Path.Combine(Path.GetTempPath(), "rackcad-catalog-notice-" + Guid.NewGuid().ToString("N"));
        private readonly IDisposable redirect;

        public RackCadCatalogNoticeTests() => redirect = RackLog.RedirectForTests(directory);

        public void Dispose()
        {
            UiSupport.LoadCatalogSafe(); // forgets the problems of these tests
            redirect.Dispose();
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }

        private static RackCatalog Unreadable() => throw new IOException("No se puede abrir " + PrivatePath);

        private static RackCatalog Empty() => new RackCatalog();

        private static DraftRig Rig(Func<RackCatalog> load)
        {
            var rig = new DraftRig(() => UiSupport.LoadCatalogSafe(load));
            rig.Window.CatalogNoticeLoader = load;
            return rig;
        }

        private static RackCadWindowViewModel Open(Func<RackCatalog> load) => Rig(load).Window;

        /// <summary>The posts that a new Dinámico of «Nuevo» lets choose; «Variable…», which the list always adds, is not one.</summary>
        private static int PostsOffered(DraftRig rig)
        {
            rig.Window.StartNewDynamic();
            if (rig.Window.NewDynamicEditor == null) rig.Door.AnswerTheRead(Holguras()); // it waits for the variables of the drawing
            Assert.True(rig.Window.NewDynamicEditor != null, "«Nuevo» no muestra un Dinámico. " + rig.Window.ActionMessage);
            return rig.Window.NewDynamicEditor!.HeaderChoices.Single(choice => choice.Key == "post").Options.Count(option => option.Value != ListVariable.Value);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void AnEditorWithEmptyListsIsPrecededByTheNoticeOfItsCause(bool fails)
        {
            var rig = Rig(fails ? Unreadable : Empty);
            var window = rig.Window;

            window.ShowPage(RackCadWindowPage.Nuevo);

            Assert.Equal(fails ? RackCadWindowViewModel.CatalogUnreadableText : RackCadWindowViewModel.CatalogEmptyText, window.CatalogNotice);
            Assert.True(window.HasCatalogNotice);
            Assert.Equal(string.Empty, window.ActionMessage);
            Assert.Equal(0, PostsOffered(rig)); // the situation: the editor opens, with nothing to choose
        }

        [Fact]
        public void TheNoticeNeverShowsAPathAndTheTwoCausesAreTold()
        {
            var window = Open(Unreadable);
            window.ShowPage(RackCadWindowPage.Nuevo);

            Assert.StartsWith("El catálogo de RackCad no se pudo leer", window.CatalogNotice, StringComparison.Ordinal);
            Assert.DoesNotContain("Users", window.CatalogNotice, StringComparison.Ordinal);
            Assert.DoesNotContain("secciones.csv", window.CatalogNotice, StringComparison.Ordinal);
            Assert.NotEqual(RackCadWindowViewModel.CatalogUnreadableText, RackCadWindowViewModel.CatalogEmptyText);
        }

        [Fact]
        public void AskingForNuevoAgainFollowsTheCatalog()
        {
            var window = Open(Unreadable);
            window.ShowPage(RackCadWindowPage.Nuevo);
            Assert.True(window.HasCatalogNotice);

            window.CatalogNoticeLoader = () => JsonRackCatalogProvider.FromBaseDirectory().Load(); // the file was closed in Excel
            window.ShowPage(RackCadWindowPage.Nuevo);
            Assert.False(window.HasCatalogNotice);

            window.CatalogNoticeLoader = Empty;
            window.ShowPage(RackCadWindowPage.Nuevo);
            Assert.Equal(RackCadWindowViewModel.CatalogEmptyText, window.CatalogNotice);
        }

        [Fact]
        public void TheShippedCatalogHasNoNoticeAndOffersPosts()
        {
            var rig = new DraftRig();
            var window = rig.Window;
            window.ShowPage(RackCadWindowPage.Nuevo);

            Assert.False(window.HasCatalogNotice);
            Assert.True(PostsOffered(rig) > 0);
        }

        [Fact]
        public void NuevoShowsTheNoticeOnlyWhenThereIsOne()
        {
            StaTestRunner.Run(() =>
            {
                var window = Open(Unreadable);
                var view = new RackCadWindowView(window);
                window.ShowPage(RackCadWindowPage.Nuevo);
                Lay(view);

                var block = view.NewCamaHereBlock;
                Assert.Equal(Visibility.Visible, block.NuevoCatalogNoticePanel.Visibility);
                Assert.Equal(RackCadWindowViewModel.CatalogUnreadableText, block.NuevoCatalogNoticeText.Text);
                Assert.True(block.NuevoCatalogNoticeText.ActualHeight > 0);
                Assert.True(block.NuevoCatalogNoticePanel.TranslatePoint(new Point(0, 0), view).Y < 600, "el aviso queda fuera de la primera vista de «Nuevo»");

                window.CatalogNoticeLoader = () => JsonRackCatalogProvider.FromBaseDirectory().Load();
                window.ShowPage(RackCadWindowPage.Nuevo);
                Lay(view);
                Assert.Equal(Visibility.Collapsed, block.NuevoCatalogNoticePanel.Visibility);
                Assert.Equal(Visibility.Visible, block.NewCamaHereButton.Visibility);
            });
        }

        private static void Lay(FrameworkElement view)
        {
            view.Measure(new Size(1000, 900));
            view.Arrange(new Rect(0, 0, 1000, 900));
            view.UpdateLayout();
        }
    }
}
