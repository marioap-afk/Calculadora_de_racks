#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using RackCad.Application.Performance;
using RackCad.Application.VentanaRackCad;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>I-82: the page «Rendimiento» of the RackCad window, its button in the header and what it hands to AutoCAD.</summary>
    public sealed class I82PerformancePageTests
    {
        /// <summary>The door of a host with «Rendimiento»: it records what the page asked and answers only when the test says so.</summary>
        internal sealed class PerformanceDoor : IRackCadPerformancePort
        {
            public RackCadClassicResult Answer { get; set; } = RackCadClassicResult.Started();

            public int Analyses { get; private set; }

            public List<RackCadLightenRequest> Requests { get; } = new();

            public event Action<RackCadPerformanceShown>? PerformanceShown;

            public event Action<RackDesignRead>? DesignRead { add { } remove { } }

            public event Action<RackDesignWritten>? DesignWritten { add { } remove { } }

            public event Action<long>? RequestStarted { add { } remove { } }

            public RackCadClassicResult Analyze()
            {
                Analyses++;
                return Answer;
            }

            public RackCadClassicResult Lighten(RackCadLightenRequest request)
            {
                Requests.Add(request);
                return Answer;
            }

            public void Show(RackCadPerformanceShown shown) => PerformanceShown?.Invoke(shown);

            public RackCadClassicResult RequestDesign(RackDoorRequest request) => RackCadClassicResult.Without(RackCadClassicStatus.Failed, "no");

            public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write) => RackCadClassicResult.Without(RackCadClassicStatus.Failed, "no");

            public void Abandon(long requestId)
            {
            }
        }

        private sealed class Rig
        {
            public Rig()
            {
                var host = new WorkspacePortDouble { Snapshot = WorkspacePanelFixtures.Ready(session: 7) };
                var panel = new WorkspacePanelViewModel(host, _ => { }, new WorkspaceNavigationPortDouble(), new WorkspaceBrowserSummaryPortDouble(), new WorkspacePilotEditPortDouble());
                Window = new RackCadWindowViewModel(panel, null, null, Door, UiSupport.LoadCatalogSafe);
                Window.Refresh();
            }

            public PerformanceDoor Door { get; } = new();

            public RackCadWindowViewModel Window { get; }
        }

        private static readonly List<(string Text, bool Failed)> NoSay = new();

        private static RackCadPerformanceShown Shown(long id = 4, string? outcome = null, bool failed = false, IReadOnlyList<string>? before = null, params string[] candidates)
            => new(id, "prueba.dwg", new[] { "Dibujo: prueba.dwg", "Definiciones de bloque: 3" },
                candidates.Select((name, i) => new RackCadPerformanceRow("H" + i, name, i + 1, null)).ToList(),
                new[] { new RackCadPerformanceRow("P1", "POSTE", 9, DrawingPerformanceAnalyzer.LibraryReason) },
                outcome, failed, before, new DateTime(2026, 12, 21, 2, 3, 4));

        private static (RackCadPerformancePageViewModel Page, PerformanceDoor Door, List<(string Text, bool Failed)> Said) Page()
        {
            var door = new PerformanceDoor();
            var said = new List<(string, bool)>();
            var page = new RackCadPerformancePageViewModel(door.Analyze, door.Lighten, r => "rechazo: " + r.Status, (t, f) => said.Add((t, f)));
            return (page, door, said);
        }

        [Fact]
        public void WithoutADoorThePageSaysItAndAsksNothing()
        {
            var said = new List<(string Text, bool Failed)>();
            var page = new RackCadPerformancePageViewModel(null, null, null, (t, f) => said.Add((t, f)));
            page.Analyze();
            page.StartLighten();
            Assert.Equal(new[] { (RackCadPerformancePageViewModel.NoDoorText, true), (RackCadPerformancePageViewModel.NoDoorText, true) }, said);
            Assert.False(page.CanErase);
            Assert.Equal(RackCadPerformancePageViewModel.NoDoorText, page.EraseBlockedReason);
            Assert.True(page.HasNoAnalysis);
        }

        [Fact]
        public void AnalyzeAndLightenHandTheAnalysisToAutoCad()
        {
            var (page, door, said) = Page();
            page.Analyze();
            Assert.Equal(1, door.Analyses);
            Assert.False(said.Single().Failed);
            page.StartLighten();
            Assert.Equal(2, door.Analyses);
            Assert.Empty(door.Requests); // «Aligerar…» analyses again; nothing is erased without a choice and a confirmation
            Assert.False(page.IsChoosing); // no analysis has arrived yet
            page.Show(Shown(candidates: "A"));
            Assert.True(page.IsChoosing);
            page.Analyze();
            Assert.False(page.IsChoosing);
        }

        [Fact]
        public void ABusyAutoCadIsSaidAsARefusal()
        {
            var (page, door, said) = Page();
            door.Answer = RackCadClassicResult.Without(RackCadClassicStatus.Busy, "ocupado");
            page.Analyze();
            Assert.Equal(("rechazo: Busy", true), said.Single());
        }

        [Fact]
        public void NothingIsChosenAndTheConfirmationIsExpress()
        {
            var (page, door, said) = Page();
            page.StartLighten();
            page.Show(Shown(7, null, false, null, "BASURA", "VIEJO"));
            Assert.Equal(2, page.Candidates.Count);
            Assert.All(page.Candidates, c => Assert.False(c.IsChosen));
            Assert.Equal("Elige al menos una definición.", page.EraseBlockedReason);

            page.Candidates[1].IsChosen = true;
            Assert.Equal("1 de 2 elegidas", page.ChosenText);
            Assert.Equal("Marca la confirmación.", page.EraseBlockedReason);
            Assert.Contains("se borrará 1 definición", page.ConfirmText);

            page.Confirmed = true;
            Assert.True(page.CanErase);
            page.ChooseAll(); // changing the choice clears the confirmation: it confirmed another choice
            Assert.False(page.Confirmed);
            Assert.False(page.CanErase);
            Assert.Contains("se borrarán 2 definiciones", page.ConfirmText);

            page.Erase(); // refused by the page itself: nothing reaches AutoCAD
            Assert.Empty(door.Requests);
            Assert.Equal(("Marca la confirmación.", true), said.Last());

            page.Confirmed = true;
            page.Erase();
            var request = Assert.Single(door.Requests);
            Assert.Equal(7, request.AnalysisId);
            Assert.Equal(new[] { new DrawingLightenChoice("H0", "BASURA"), new DrawingLightenChoice("H1", "VIEJO") }, request.Choices);
            Assert.False(said.Last().Failed);
        }

        [Fact]
        public void ANewAnalysisClearsTheChoiceAndTheConfirmation()
        {
            var (page, _, _) = Page();
            page.StartLighten();
            page.Show(Shown(1, null, false, null, "A"));
            page.ChooseAll();
            page.Confirmed = true;
            page.Show(Shown(2, null, false, null, "A"));
            Assert.False(page.Confirmed);
            Assert.Equal(0, page.ChosenCount);
        }

        [Fact]
        public void ATypedRackAligerarOrARefusalAsksToChooseAndAWrittenCleanupShowsBeforeAndAfter()
        {
            var (page, _, _) = Page();
            page.Show(Shown(1, RackCadPerformanceCommands.ChooseText, false, null, "A"));
            Assert.True(page.IsChoosing);
            Assert.False(page.HasBefore);

            page.Show(Shown(2, "hecho", false, new[] { "antes" }, "B"));
            Assert.False(page.IsChoosing);
            Assert.True(page.HasBefore);
            Assert.Equal(new[] { "antes" }, page.BeforeLines);
            Assert.StartsWith("Después de aligerar · prueba.dwg", page.Title);
            Assert.True(page.HasOutcome);
            Assert.False(page.OutcomeFailed);

            page.Show(Shown(3, "cambió", true, null, "B"));
            Assert.True(page.IsChoosing);
            Assert.True(page.OutcomeFailed);
            Assert.True(page.HasProtected);
        }

        [Fact]
        public void AnAnswerOfTheCommandOpensThePageOfTheWindow()
        {
            var rig = new Rig();
            Assert.False(rig.Window.IsRendimientoPage);
            rig.Door.Show(Shown(9, null, false, null, "A"));
            Assert.Equal(RackCadWindowPage.Rendimiento, rig.Window.Page);
            Assert.True(rig.Window.IsRendimientoPage);
            Assert.True(rig.Window.Performance.HasAnalysis);
            Assert.Equal("A", Assert.Single(rig.Window.Performance.Candidates).Name);

            rig.Window.ShowHelp();
            Assert.False(rig.Window.IsRendimientoPage);
            rig.Window.ShowPerformance();
            Assert.True(rig.Window.IsRendimientoPage);
            Assert.True(rig.Window.Performance.HasAnalysis); // the page keeps the last analysis
        }

        [Fact]
        public void TheHeaderButtonOpensThePageAndStaysWholeInANarrowWindowWithTheListFolded()
        {
            StaTestRunner.Run(() => WithBindingErrors(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                rig.Window.SideCollapsed = true;
                Lay(view, 300);

                Assert.Equal("Rendimiento del dibujo: analizar y aligerar", Name(view.PerformanceButton));
                Assert.Equal(Visibility.Visible, view.PerformanceButton.Visibility);
                var performanceMargin = view.PerformanceButton.Margin.Left + view.PerformanceButton.Margin.Right; // DesiredSize counts the margin
                Assert.True(view.PerformanceButton.ActualWidth + performanceMargin >= view.PerformanceButton.DesiredSize.Width - 0.5,
                    "«Rendimiento» se recorta: " + view.PerformanceButton.ActualWidth + " + " + performanceMargin + " de " + view.PerformanceButton.DesiredSize.Width);
                Assert.Equal(Visibility.Collapsed, view.RendimientoPageHost.Visibility);

                Click(view.PerformanceButton);
                Lay(view, 300);
                Assert.Equal(Visibility.Visible, view.RendimientoPageHost.Visibility);
                Assert.Equal(Visibility.Collapsed, view.RackPage.Visibility);
                Assert.Equal(Visibility.Visible, view.RendimientoPage.NoAnalysisText.Visibility);

                Click(view.RendimientoPage.AnalyzeButton);
                Assert.Equal(1, rig.Door.Analyses);
                Click(view.RendimientoPage.LightenButton);
                Assert.Equal(2, rig.Door.Analyses);

                rig.Door.Show(Shown(5, null, false, null, "BASURA"));
                Lay(view, 300);
                Assert.Equal(Visibility.Visible, view.RendimientoPage.ChoosePanel.Visibility);
                Assert.False(view.RendimientoPage.EraseButton.IsEnabled);
                var box = Descendants<CheckBox>(view.RendimientoPage.CandidateList).Single();
                box.IsChecked = true;
                view.RendimientoPage.ConfirmCheck.IsChecked = true;
                Lay(view, 300);
                Assert.True(view.RendimientoPage.EraseButton.IsEnabled);
                Click(view.RendimientoPage.EraseButton);
                Assert.Equal("BASURA", Assert.Single(Assert.Single(rig.Door.Requests).Choices).Name);
                Assert.Contains(Descendants<TextBlock>(view.RendimientoPage.ProtectedList), t => t.Inlines.OfType<System.Windows.Documents.Run>().Any(r => r.Text.Contains("POSTE"))); // the line is made of Runs
            }));
        }

        /// <summary>
        /// H189 and I-82: in the narrowest window, with the list folded and every gesture of the header shown, nothing of the header is cut: it
        /// wraps to another row. «Mostrar la lista» is the way back to the list, and «Rendimiento» and «Posición y tamaño» must stay whole too.
        /// </summary>
        [Theory]
        [InlineData(300)]
        [InlineData(269)]
        public void NoGestureOfTheHeaderIsCutInTheNarrowestWindow(double width)
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                rig.Window.SideCollapsed = true;
                view.PlacementButton.Visibility = Visibility.Visible; // as UsePlacement leaves it
                view.UpdateAllButton.Visibility = Visibility.Visible; // as a drawing with drafts to write shows it
                view.UpdateAllButton.Content = "Actualizar todo (12)";
                Lay(view, width);

                var shown = view.HeaderActions.Children.OfType<FrameworkElement>().Where(e => e.Visibility == Visibility.Visible).ToList();
                Assert.Equal(6, shown.Count);
                foreach (var part in shown)
                {
                    var bounds = part.TransformToAncestor(view).TransformBounds(new Rect(0, 0, part.ActualWidth, part.ActualHeight));
                    var name = AutomationProperties(part);
                    Assert.True(part.ActualWidth >= part.DesiredSize.Width - part.Margin.Left - part.Margin.Right - 0.5, name + " se recorta: " + part.ActualWidth);
                    Assert.True(bounds.Left >= -0.5 && bounds.Right <= width + 0.5, name + " sale de la ventana: " + bounds);
                }

                Assert.Contains(view.SideToggleButton, shown);
                Assert.Contains(view.PerformanceButton, shown);
            });

            static string AutomationProperties(FrameworkElement part) => System.Windows.Automation.AutomationProperties.GetName(part);
        }

        // ------------------------------------------------------------------ helpers of the view

        private sealed class BindingErrors : TraceListener
        {
            public List<string> Messages { get; } = new();

            public override void Write(string? message)
            {
            }

            public override void WriteLine(string? message)
            {
                if (message != null) Messages.Add(message);
            }
        }

        private static void WithBindingErrors(Action body)
        {
            var errors = new BindingErrors();
            PresentationTraceSources.Refresh();
            var source = PresentationTraceSources.DataBindingSource;
            var level = source.Switch.Level;
            source.Listeners.Add(errors);
            source.Switch.Level = SourceLevels.Error;
            try
            {
                body();
            }
            finally
            {
                source.Listeners.Remove(errors);
                source.Switch.Level = level;
            }

            Assert.Empty(errors.Messages);
        }

        private static void Lay(FrameworkElement view, double width)
        {
            view.Measure(new Size(width, 900));
            view.Arrange(new Rect(0, 0, width, 900));
            view.UpdateLayout();
        }

        private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

        private static string Name(UIElement element) => UIElementAutomationPeer.CreatePeerForElement(element).GetName();

        private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
        {
            var count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
            for (var i = 0; i < count; i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
                if (child is T match) yield return match;
                foreach (var nested in Descendants<T>(child)) yield return nested;
            }
        }
    }
}
