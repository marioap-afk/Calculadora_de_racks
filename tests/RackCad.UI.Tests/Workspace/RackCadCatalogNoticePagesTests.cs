#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using RackCad.Application.Catalogs;
using RackCad.Application.Diagnostics;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// H04 (partial): the pages «Variables» and «Plantillas de dibujo» say that the catalog of RackCad cannot fill their lists, with the state that
    /// «Nuevo» uses. The catalogs with a problem are copies of the shipped one in a temporary folder, read by the real reader. The views are laid
    /// out without a window, so nothing takes the focus.
    /// </summary>
    [Collection(UiCatalogLoadCollection.Name)]
    public sealed class RackCadCatalogNoticePagesTests : IDisposable
    {
        private static readonly SessionId Session = new(7);

        private readonly string directory = Path.Combine(Path.GetTempPath(), "rackcad-catalog-pages-" + Guid.NewGuid().ToString("N"));
        private readonly IDisposable redirect;

        public RackCadCatalogNoticePagesTests()
        {
            redirect = RackLog.RedirectForTests(Path.Combine(directory, "log"));
            Directory.CreateDirectory(Catalogs);
            foreach (var file in Directory.EnumerateFiles(CatalogDirectory.Resolve())) File.Copy(file, Path.Combine(Catalogs, Path.GetFileName(file)));
        }

        public void Dispose()
        {
            UiSupport.LoadCatalogSafe(); // forgets the problems of these tests
            redirect.Dispose();
            Directory.Delete(directory, recursive: true);
        }

        private string Catalogs => Path.Combine(directory, "catalogs");

        private string Sections => Path.Combine(Catalogs, "secciones.csv");

        private RackCatalog Read() => new JsonRackCatalogProvider(Catalogs).Load();

        private CatalogLoadProblem Problem()
        {
            UiSupport.LoadCatalogSafe(Read, out var problem);
            return problem;
        }

        // ------------------------------------------------------------------ the state the pages share

        [Fact]
        public void ACatalogWithBlocksAndNoProfilesIsAProblemOfItsOwn()
        {
            Assert.Equal(CatalogLoadProblem.None, Problem());

            File.Delete(Sections);

            var catalog = UiSupport.LoadCatalogSafe(Read, out var problem);
            Assert.NotEmpty(catalog.Blocks);
            Assert.Empty(catalog.PostProfiles);
            Assert.Empty(catalog.BeamProfiles);
            Assert.Equal(CatalogLoadProblem.NoProfiles, problem);
        }

        [Fact]
        public void EachCauseHasItsTextAndNoneHasAPath()
        {
            var texts = new[] { CatalogLoadProblem.Unreadable, CatalogLoadProblem.Empty, CatalogLoadProblem.NoProfiles }
                .Select(problem => CatalogNotices.Of(problem, "vuelve a entrar")).ToList();

            Assert.Equal(3, texts.Distinct().Count());
            Assert.All(texts, text => Assert.EndsWith(" y vuelve a entrar.", text, StringComparison.Ordinal));
            Assert.All(texts, NoPath);
            Assert.Equal(string.Empty, CatalogNotices.Of(CatalogLoadProblem.None, "vuelve a entrar"));
        }

        [Fact]
        public void NuevoSaysACatalogWithoutProfiles()
        {
            File.Delete(Sections);
            var rig = new DraftRig(() => UiSupport.LoadCatalogSafe(Read));
            rig.Window.CatalogNoticeLoader = Read;

            rig.Window.ShowPage(RackCadWindowPage.Nuevo);

            Assert.Equal(RackCadWindowViewModel.CatalogNoProfilesText, rig.Window.CatalogNotice);
        }

        // ------------------------------------------------------------------ the two pages in the window

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void BothPagesSayTheProblemAndStopSayingItWithTheNextRead(bool locked)
        {
            var door = new PagesDoor();
            var kept = File.ReadAllBytes(Sections);
            FileStream? excel = null;
            if (locked) excel = new FileStream(Sections, FileMode.Open, FileAccess.ReadWrite, FileShare.None); // as Excel keeps it
            else File.Delete(Sections);
            var window = Window(door); // after the lock: a catalog already read is served from memory while its files do not change
            string variables, templates;
            try
            {
                window.ShowPage(RackCadWindowPage.Variables);
                door.AnswerVariables();
                variables = window.VariablesPage.CatalogNotice;
                window.ShowPage(RackCadWindowPage.Plantillas);
                door.AnswerTemplates();
                templates = window.TemplatesPage.CatalogNotice;
            }
            finally
            {
                excel?.Dispose();
            }

            var cause = locked ? "El catálogo de RackCad no se pudo leer" : "El catálogo de RackCad no tiene perfiles";
            Assert.StartsWith(cause, variables, StringComparison.Ordinal);
            Assert.StartsWith(cause, templates, StringComparison.Ordinal);
            Assert.Contains("«Volver a leer del dibujo»", variables, StringComparison.Ordinal);
            Assert.Contains("vuelve a entrar", templates, StringComparison.Ordinal);
            NoPath(variables);
            NoPath(templates);

            // What each notice asks for.
            File.WriteAllBytes(Sections, kept);
            window.ShowPage(RackCadWindowPage.Variables);
            window.VariablesPage.RequestRead();
            door.AnswerVariables();
            window.ShowPage(RackCadWindowPage.Plantillas);
            door.AnswerTemplates();

            Assert.False(window.VariablesPage.HasCatalogNotice);
            Assert.False(window.TemplatesPage.HasCatalogNotice);
        }

        // The reader keeps the catalog while its files do not change: a file that Excel only holds open leaves the lists full, so nothing is said.
        [Fact]
        public void AFileLockedAfterTheCatalogWasReadGivesNoNotice()
        {
            var door = new PagesDoor { Variables = OneBeamVariable() };
            var window = Window(door);
            Assert.NotEmpty(Read().BeamProfiles);

            using (new FileStream(Sections, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                window.ShowPage(RackCadWindowPage.Variables);
                door.AnswerVariables();
                window.VariablesPage.Select(window.VariablesPage.Rows.Single());
                window.ShowPage(RackCadWindowPage.Plantillas);
                door.AnswerTemplates();

                Assert.False(window.VariablesPage.HasCatalogNotice);
                Assert.NotEmpty(window.VariablesPage.InspectorChoiceOptions);
                Assert.False(window.TemplatesPage.HasCatalogNotice);
            }
        }

        // The list of a page was read once and kept: after a failure it stayed empty, with the catalog put right and the drawing read again.
        [Fact]
        public void VariablesFillsItsListsAgainWhenTheNoticeGoes()
        {
            var door = new PagesDoor { Variables = OneBeamVariable() };
            var window = Window(door);
            var kept = File.ReadAllBytes(Sections);
            File.Delete(Sections);

            window.ShowPage(RackCadWindowPage.Variables);
            door.AnswerVariables();
            var page = window.VariablesPage;
            page.Select(page.Rows.Single());
            Assert.True(page.HasCatalogNotice);
            Assert.Empty(page.InspectorChoiceOptions);

            File.WriteAllBytes(Sections, kept);
            page.RequestRead();
            door.AnswerVariables();
            page.Select(page.Rows.Single());

            Assert.False(page.HasCatalogNotice);
            Assert.Equal(SelectiveChoiceOffers.Options(VariableType.ChoiceBeam, Read()).Select(option => option.Text), page.InspectorChoiceOptions.Select(option => option.Text));
            Assert.NotEmpty(page.InspectorChoiceOptions);
        }

        [Fact]
        public void AReadWithTheSameCatalogKeepsTheListsOfVariables()
        {
            var door = new PagesDoor { Variables = OneBeamVariable() };
            var window = Window(door);
            window.ShowPage(RackCadWindowPage.Variables);
            door.AnswerVariables();
            var page = window.VariablesPage;
            page.Select(page.Rows.Single());
            var options = page.InspectorChoiceOptions;
            Assert.NotEmpty(options);

            page.RequestRead();
            door.AnswerVariables();
            page.Select(page.Rows.Single());

            Assert.Same(options, page.InspectorChoiceOptions);
            Assert.False(page.HasCatalogNotice);
        }

        [Fact]
        public void TheTwoViewsShowTheNoticeOnlyWhenThereIsOne()
        {
            StaTestRunner.Run(() =>
            {
                var door = new PagesDoor();
                var window = Window(door);
                var kept = File.ReadAllBytes(Sections);
                File.Delete(Sections);
                window.ShowPage(RackCadWindowPage.Variables);
                door.AnswerVariables();
                window.ShowPage(RackCadWindowPage.Plantillas);
                door.AnswerTemplates();

                var variables = new VariablesPageView(window.VariablesPage);
                var templates = new TemplatesPageView(window.TemplatesPage);
                Lay(variables);
                Lay(templates);
                Assert.Equal(Visibility.Visible, variables.CatalogNoticePanel.Visibility);
                Assert.Equal(window.VariablesPage.CatalogNotice, variables.CatalogNoticeText.Text);
                Assert.True(variables.CatalogNoticeText.ActualHeight > 0);
                Assert.Equal(Visibility.Visible, templates.CatalogNoticePanel.Visibility);
                Assert.Equal(window.TemplatesPage.CatalogNotice, templates.CatalogNoticeText.Text);
                Assert.True(templates.CatalogNoticeText.ActualHeight > 0);

                File.WriteAllBytes(Sections, kept);
                window.ShowPage(RackCadWindowPage.Variables);
                window.VariablesPage.RequestRead();
                door.AnswerVariables();
                window.ShowPage(RackCadWindowPage.Plantillas);
                door.AnswerTemplates();
                Lay(variables);
                Lay(templates);
                Assert.Equal(Visibility.Collapsed, variables.CatalogNoticePanel.Visibility);
                Assert.Equal(Visibility.Collapsed, templates.CatalogNoticePanel.Visibility);
            });
        }

        // ------------------------------------------------------------------ the window of the tests

        private RackCadWindowViewModel Window(PagesDoor door)
        {
            var host = new WorkspacePortDouble { Snapshot = WorkspacePanelFixtures.Ready(session: Session.Value) };
            var summary = new WorkspaceBrowserSummaryPortDouble { ListResponder = (_, _) => BrowserRackList.Ready(Array.Empty<BrowserRackListEntry>()) };
            var panel = new WorkspacePanelViewModel(host, _ => { }, new WorkspaceNavigationPortDouble(), summary, new WorkspacePilotEditPortDouble());
            var window = new RackCadWindowViewModel(panel, null, null, door, () => UiSupport.LoadCatalogSafe(Read)) { CatalogNoticeLoader = Read };
            window.Refresh();
            return window;
        }

        private static ProjectVariablesReadResult OneBeamVariable() => SelectiveWindowFixtures.Variables(new ProjectVariableDocument
        {
            VariableId = "6a1f0c3e-2b4d-4e8a-9c1f-7d3e5b2a0d01",
            Name = "LARGUERO",
            Type = nameof(VariableType.ChoiceBeam),
            Definition = new ProjectVariableDefinitionDocument { Kind = "choice", Text = "LARGUERO-DE-PRUEBA" },
        });

        private static void NoPath(string text)
        {
            Assert.DoesNotContain("\\", text, StringComparison.Ordinal);
            Assert.DoesNotContain("/", text, StringComparison.Ordinal);
            Assert.DoesNotContain(".csv", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(Environment.UserName, text, StringComparison.OrdinalIgnoreCase);
        }

        private static void Lay(FrameworkElement view)
        {
            view.Measure(new Size(1000, 900));
            view.Arrange(new Rect(0, 0, 1000, 900));
            view.UpdateLayout();
        }

        /// <summary>A door that has the two pages; each read waits until the test answers it.</summary>
        private sealed class PagesDoor : IRackCadVariablesDoorPort, IRackCadTemplatesDoorPort
        {
            private readonly List<long> variableReads = new();
            private readonly List<long> templateReads = new();

            public ProjectVariablesReadResult Variables { get; set; } = ProjectVariablesReadResult.Absent();

            public event Action<RackDesignRead>? DesignRead { add { } remove { } }

            public event Action<RackDesignWritten>? DesignWritten { add { } remove { } }

            public event Action<long>? RequestStarted { add { } remove { } }

            public event Action<VariablesDoorRead>? VariablesRead;

            public event Action<VariablesDoorWritten>? VariablesWritten { add { } remove { } }

            public event Action<TemplatesDoorRead>? TemplatesRead;

            public event Action<TemplatesDoorWritten>? TemplatesWritten { add { } remove { } }

            public RackCadClassicResult RequestDesign(RackDoorRequest request) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestVariablesUpdate(VariablesDoorWrite write) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestTemplatesWrite(TemplatesDoorWrite write) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestVariables(VariablesDoorRequest request)
            {
                variableReads.Add(request.RequestId);
                return RackCadClassicResult.Started();
            }

            public RackCadClassicResult RequestTemplates(TemplatesDoorRequest request)
            {
                templateReads.Add(request.RequestId);
                return RackCadClassicResult.Started();
            }

            public void Abandon(long requestId)
            {
            }

            public void AnswerVariables() => VariablesRead?.Invoke(new VariablesDoorRead(Take(variableReads), true, Variables,
                Array.Empty<ProjectVariableScanEntry>(), CustomPropertiesReadResult.Absent(), null));

            public void AnswerTemplates() => TemplatesRead?.Invoke(new TemplatesDoorRead(Take(templateReads),
                DrawingTemplatesRules.Read(DrawingTemplatesRegister.Empty, Array.Empty<TemplateRackSource>(), Variables, new RackCatalog())));

            // Each read is answered once: a page that did not ask for one fails here.
            private static long Take(List<long> reads)
            {
                var id = Assert.Single(reads);
                reads.Clear();
                return id;
            }
        }
    }
}
