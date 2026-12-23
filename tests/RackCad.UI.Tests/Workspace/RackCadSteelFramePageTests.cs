#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-88 (ADR-0087): «Nuevo › Marco rígido» of the RackCad window: the page describes a rigid frame with its tabs and its pictures; what it asks AutoCAD is ONE request of the window; a frame
    /// of the drawing opens in it with «Editar aquí» or RACKEDITAR; and the templates of the drawing are taken and written from it.
    /// </summary>
    public partial class RackCadSteelFramePageTests
    {
        private static readonly SessionId Session = new(7);

        private sealed class FrameDoor : IRackCadSteelFrameDoorPort, IRackCadSteelBeamDoorPort, IRackCadTemplatesDoorPort, IRackCadShortcutPort
        {
            public List<RackDoorRequest> Reads { get; } = new();

            public List<SteelFrameWriteRequest> Writes { get; } = new();

            public List<long> Abandoned { get; } = new();

            public RackCadClassicResult Answer { get; set; } = RackCadClassicResult.Started();

            /// <summary>What AutoCAD does during the call: RACKEDITAR runs the read inside its command.</summary>
            public Action<RackDoorRequest>? DuringTheRead { get; set; }

            public event Action<RackDesignRead>? DesignRead { add { } remove { } }

            public event Action<RackDesignWritten>? DesignWritten { add { } remove { } }

            public event Action<long>? RequestStarted;

            public event Action<SteelFrameRead>? SteelFrameRead;

            public event Action<SteelFrameWritten>? SteelFrameWritten;

            public event Action<RackCadShortcutAsk>? ShortcutAsked;

            public event Action<RackCadShortcutAsk>? ShortcutDone;

            public RackCadClassicResult RequestDesign(RackDoorRequest request) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestSteelFrame(RackDoorRequest request)
            {
                Reads.Add(request);
                DuringTheRead?.Invoke(request);
                return Answer;
            }

            public RackCadClassicResult RequestSteelFrameWrite(SteelFrameWriteRequest request)
            {
                Writes.Add(request);
                return Answer;
            }

            // The page «Viga» of the same window.
            public List<SteelBeamWriteRequest> BeamWrites { get; } = new();

            public event Action<SteelBeamRead>? SteelBeamRead;

            public event Action<SteelBeamWritten>? SteelBeamWritten;

            public RackCadClassicResult RequestSteelBeam(RackDoorRequest request)
            {
                SteelBeamRead?.Invoke(new SteelBeamRead(request.RequestId, null, false, null, null, null, Array.Empty<SteelBeamTemplateEntry>()));
                return RackCadClassicResult.Started();
            }

            public RackCadClassicResult RequestSteelBeamWrite(SteelBeamWriteRequest request)
            {
                BeamWrites.Add(request);
                return RackCadClassicResult.Started();
            }

            public void Written(SteelBeamWritten answer) => SteelBeamWritten?.Invoke(answer);

            // «Plantillas de dibujo», of a drawing with nothing.
            public event Action<TemplatesDoorRead>? TemplatesRead;

            public event Action<TemplatesDoorWritten>? TemplatesWritten { add { } remove { } }

            public RackCadClassicResult RequestTemplates(TemplatesDoorRequest request)
            {
                TemplatesRead?.Invoke(new TemplatesDoorRead(request.RequestId, DrawingTemplatesRules.Read(DrawingTemplatesRegister.Empty, Array.Empty<TemplateRackSource>(), ProjectVariablesReadResult.Absent(), UiSupport.LoadCatalogSafe())));
                return RackCadClassicResult.Started();
            }

            public RackCadClassicResult RequestTemplatesWrite(TemplatesDoorWrite write) => RackCadClassicResult.Started();

            public void Abandon(long requestId) => Abandoned.Add(requestId);

            public void Start(long requestId) => RequestStarted?.Invoke(requestId);

            // As the command does, the templates of frames come with the ones of columns and of beams.
            public void Read(SteelFrameRead read) => SteelFrameRead?.Invoke(read.Templates == null || read.Beams != null ? read : read with { Columns = Array.Empty<SteelColumnTemplateEntry>(), Beams = Array.Empty<SteelBeamTemplateEntry>() });

            public void Written(SteelFrameWritten answer) => SteelFrameWritten?.Invoke(answer);

            public RackCadShortcutAsk Ask(RackCadShortcutTarget target, string? rackId)
            {
                var ask = new RackCadShortcutAsk(target, rackId!, null!);
                ShortcutAsked?.Invoke(ask);
                if (ask.Taken) ShortcutDone?.Invoke(ask);
                return ask;
            }
        }

        private sealed class ClassicDouble : IRackCadClassicCommandPort
        {
            public List<RackCadClassicAction> Runs { get; } = new();

            public RackCadClassicResult Run(RackCadClassicAction action)
            {
                Runs.Add(action);
                return RackCadClassicResult.Started();
            }
        }

        private sealed class SettingsDouble : IRackCadSettingsAccess
        {
            public string BlockLibraryPath => string.Empty;

            public bool BlockLibraryOverridden => false;

            public bool BlockLibraryExists => false;

            public string DesignLibraryPath { get; init; } = string.Empty;

            public void SetBlockLibraryPath(string? path)
            {
            }
        }

        private static readonly StructuralSectionCatalog Sections = StructuralSectionCatalogSource.Load();

        private sealed class Rig
        {
            /// <param name="templates">What the first read of the templates answers; null leaves it waiting.</param>
            public Rig(bool withDoor = true, string library = "", SteelBeamTemplateEntry[]? beams = null, SteelColumnTemplateEntry[]? columns = null, params SteelFrameTemplateEntry[] templates)
            {
                Host = new WorkspacePortDouble { Snapshot = WorkspacePanelFixtures.Ready(session: 7) };
                var summary = new WorkspaceBrowserSummaryPortDouble
                {
                    ListResponder = (_, _) => BrowserRackList.Ready(new[]
                    {
                        new BrowserRackListEntry("DIN-1", "Dinámico sur", "dynamic", new[] { "lateral" }),
                        new BrowserRackListEntry("MAR-1", "C-1", "marco", new[] { "marco-frontal" }),
                        new BrowserRackListEntry("MAR-2", "C-2", "marco", new[] { "marco-frontal" }),
                    }),
                };
                Panel = new WorkspacePanelViewModel(Host, _ => { }, new WorkspaceNavigationPortDouble(), summary, new WorkspacePilotEditPortDouble());
                Door.DuringTheRead = request =>
                {
                    if (request.RackId == null) Door.Read(new SteelFrameRead(request.RequestId, null, false, null, null, null, templates) { Columns = columns ?? Array.Empty<SteelColumnTemplateEntry>(), Beams = beams ?? Array.Empty<SteelBeamTemplateEntry>() });
                };
                Window = new RackCadWindowViewModel(Panel, Classic, new SettingsDouble { DesignLibraryPath = library }, withDoor ? Door : null, UiSupport.LoadCatalogSafe);
                Window.StructuralSectionCatalogLoader = () => Sections;
                Window.Refresh();
            }

            public WorkspacePortDouble Host { get; }

            public WorkspacePanelViewModel Panel { get; }

            public FrameDoor Door { get; } = new();

            public ClassicDouble Classic { get; } = new();

            public RackCadWindowViewModel Window { get; }

            public SteelFramePageViewModel Page => Window.SteelFrame;

            public RackCadNewSystemCard Card => Window.NewSystems.Single(card => card.Action == RackCadClassicAction.SteelFrame);

            /// <summary>The page, shown from its card.</summary>
            public SteelFramePageViewModel Open()
            {
                Window.ShowPage(RackCadWindowPage.Nuevo);
                Window.OpenNewSystem(Card);
                return Page;
            }

            public void Present(long session)
            {
                Host.Snapshot = WorkspacePanelFixtures.Ready(session: session);
                Window.Refresh();
            }

            /// <summary>«Editar aquí» of MAR-1, answered.</summary>
            public SteelFrame OpenFirst(SteelFrame? frame = null, params SteelFrameTemplateEntry[] templates)
            {
                frame = (frame ?? Start) with { Name = "C-1" };
                Window.OpenRack("MAR-1");
                Window.EditSteelFrameHere();
                Door.Read(new SteelFrameRead(Door.Reads.Last().RequestId, "MAR-1", true, frame.Name, frame, null, templates));
                return frame;
            }
        }

        private static SteelFrame Start => SteelFrameEditing.Start(Sections);

        private static readonly SteelBeamContent OtherBeam = SteelFrameEditing.BeamOf("AISC-W-W18X50");

        private static SteelFrameTemplateEntry Entry(string id, string name, SteelFrameContent content, params string[] frames) =>
            new(new SteelFrameTemplate(id, name, content), frames.Select(frame => new SteelFrameOfDrawing(frame, frame, Start with { TemplateId = id })).ToArray());

        private static IEnumerable<MezzanineCell> Cells(SteelFramePageViewModel page) =>
            page.Blocks.SelectMany(block => block.Cells).SelectMany(cell => cell is MezzanineButtons buttons ? (IEnumerable<MezzanineCell>)buttons.Buttons : new[] { cell });

        private static SteelBeamMeasure Box(SteelFramePageViewModel page, string name) => Cells(page).OfType<SteelBeamMeasure>().Single(cell => cell.Name == name);

        private static MezzanineList List(SteelFramePageViewModel page, string name) => Cells(page).OfType<MezzanineList>().Single(cell => cell.Name == name);

        private static MezzanineCheck Check(SteelFramePageViewModel page, string name) => Cells(page).OfType<MezzanineCheck>().Single(cell => cell.Name == name);

        private static void Press(SteelFramePageViewModel page, string name) => Cells(page).OfType<MezzanineButton>().Single(cell => cell.Name == name).Press();

        // A measure of the content of the frame, with its box in «Marco».
        private const string Above = "La columna sigue arriba de la viga";

        private static double AboveOf(SteelFramePageViewModel page) => page.Frame.Content.Left.Above;

        private static void Choose(MezzanineList list, string label) => list.Selected = list.Options.Single(option => option.Label == label);

        // ------------------------------------------------------------------ the page

        [Fact]
        public void TheCardTheCommandAndTheHelpOpenThePageAndNothingClassicRuns()
        {
            var rig = new Rig();
            Assert.Equal("Marco rígido", rig.Card.Title);
            rig.Open();
            Assert.True(rig.Window.IsSteelFramePage);
            Assert.Equal(new[] { RackCadWindowPage.Nuevo }, rig.Window.Sections.Where(section => section.IsActive).Select(section => section.Page).ToArray());
            Assert.Empty(rig.Classic.Runs);

            rig.Page.GoHome();
            Assert.True(rig.Window.IsNuevoPage);

            var ask = rig.Door.Ask(RackCadShortcutTarget.SteelFrame, null);
            Assert.True(ask.Taken);
            Assert.True(rig.Window.IsSteelFramePage);
            Assert.Equal("RackCad: «Nuevo» › «Marco rígido» en la ventana RackCad.", RackCadShortcutRules.CommandLineText(ask));

            rig.Window.ShowPage(RackCadWindowPage.Bom);
            rig.Window.Help.GoTo(RackCadHelpViewModel.AllRows.Single(row => row.Command == "RACKMARCO"));
            Assert.True(rig.Window.IsSteelFramePage);
        }

        [Fact]
        public void ThePageStartsWithAFrameThatCanBeDrawn()
        {
            var page = new Rig().Open();
            Assert.Equal((240.0, 144.0, "AISC-W-W12X65", "AISC-W-W21X44", true), (page.Frame.Span, page.Frame.Height, page.Frame.Content.Left.Column.SectionId, page.Frame.Content.Beam.SectionId, new SteelFrameCheck(page.Parts).Fits));
            Assert.Equal((false, false, false, "Sin insertar"), (page.HasErrors, page.IsDirty, page.IsEditing, page.StateText));
            Assert.Equal((true, string.Empty), (page.CanInsert, page.InsertReason));
            Assert.Equal((false, SteelFramePageViewModel.NotInsertedText), (page.CanUpdate, page.UpdateTip));
            Assert.Equal(new[] { "Marco", "Uniones ✓", "Columna", "Viga", "BOM" }, page.Tabs.Buttons.Select(tab => tab.Text).ToArray());
            Assert.Equal(new[] { SteelColumnViewKind.Frontal, SteelColumnViewKind.LateralRight, SteelColumnViewKind.Planta }, page.ChosenViews.ToArray());
        }

        // Fail closed: without the catalog there is no frame to describe, and the page says it.
        [Fact]
        public void WithoutTheCatalogThePageSaysItAndAsksNothing()
        {
            var rig = new Rig();
            rig.Window.StructuralSectionCatalogLoader = () => throw new IOException("dañado");
            var page = rig.Open();
            Assert.False(page.HasFrame);
            Assert.True(page.HasCatalogNotice);
            Assert.False(page.CanInsert);
            Assert.Empty(rig.Door.Reads);

            rig.Window.StructuralSectionCatalogLoader = () => Sections;
            page.Shown();
            Assert.Equal((true, false), (page.HasFrame, page.HasCatalogNotice));
        }

        // ------------------------------------------------------------------ the pieces of the tests

        // The column of the case that was reported: a base with gussets, and nothing for a beam.
        private static readonly SteelColumnContent WithGussets = SteelFrameEditing.ColumnOf("AISC-W-W12X65", Sections) with
        {
            Gussets = new[] { new SteelColumnGusset { Place = SteelColumnPlace.FirstAndSecond, Thickness = 0.5, Along = 4, Tall = 9, Clip = 0.5 } },
        };

        private static SteelFrame Of(SteelColumnContent column, SteelBeamContent beam)
        {
            var side = SteelFrameEditing.WithColumn(Start.Content.Left, column, null);
            return Start with { Content = SteelFrameEditing.WithBeam(Start.Content with { Left = side, Right = side }, beam, null) };
        }

        private static SteelFrame Bare(string column = "AISC-W-W12X65") => Of(SteelFrameEditing.ColumnOf(column, Sections), SteelFrameEditing.BeamOf("AISC-W-W21X44"));

        /// <summary>That joint in both pieces, as RackCad puts it; null when they do not take it.</summary>
        private static SteelFrame? Joined(SteelFrame frame, SteelFrameJointKind kind, bool isRight = false) => SteelFrameFixes.With(new SteelFrameCheck(SteelFrameParts.Of(frame, Sections)), isRight, kind, Sections)?.Frame;

        private static SteelColumnContent ColumnFor(SteelFrameJointKind kind) => Joined(Bare(), kind)!.Content.Left.Column;

        private static SteelBeamContent BeamFor(SteelFrameJointKind kind) => Joined(Bare(), kind)!.Content.Beam;

        private static SteelColumnTemplateEntry C(string name, SteelColumnContent content, int followers = 0) =>
            new(new SteelColumnTemplate("K" + name, name, content), Enumerable.Range(1, followers).Select(at => new SteelColumnOfDrawing("COL-" + at, "Columna " + at, null)).ToArray());

        private static SteelBeamTemplateEntry V(string name, SteelBeamContent content, int followers = 0) =>
            new(new SteelBeamTemplate("B" + name, name, content), Enumerable.Range(1, followers).Select(at => new SteelBeamOfDrawing("VIG-" + at, "Viga " + at, null)).ToArray());

        // The templates of the sketch. «C-2» is the one of the case, with two loose columns that follow it.
        private static SteelColumnTemplateEntry[] SomeColumns => new[] { C("C-1", ColumnFor(SteelFrameJointKind.HaunchPlate)), C("C-2", WithGussets, 2), C("C-3", ColumnFor(SteelFrameJointKind.Seat)), C("C-4", ColumnFor(SteelFrameJointKind.EndPlate)) };

        private static SteelBeamTemplateEntry[] SomeBeams => new[] { V("V-1", BeamFor(SteelFrameJointKind.HaunchPlate), 1), V("V-2", SteelFrameEditing.BeamOf("AISC-W-W21X44")), V("V-3", BeamFor(SteelFrameJointKind.Seat)) };

        private static Rig RigWithPieces() => new(beams: SomeBeams, columns: SomeColumns);

        /// <summary>The page with those two templates, chosen from its lists.</summary>
        private static SteelFramePageViewModel Opened(Rig rig, string column, string beam)
        {
            var page = rig.Open();
            Choose(List(page, "Columna del marco"), column + " · W12X65");
            Choose(List(page, "Viga del marco"), beam + " · W21X44");
            return page;
        }

        private static IEnumerable<MezzanineBlock> Every(IEnumerable<MezzanineBlock> blocks) => blocks.SelectMany(block => block is SteelFrameCard card ? Every(card.Blocks).Prepend(block) : new[] { block });

        private static IReadOnlyList<string> Notes(SteelFramePageViewModel page) => Every(page.Blocks).OfType<MezzanineNote>().Select(note => note.Text.Text).ToList();

        private static IReadOnlyList<string> TableTexts(SteelFramePageViewModel page) => page.Blocks.OfType<MezzanineTable>().SelectMany(table => table.Rows).SelectMany(row => row.Cells).OfType<MezzanineText>().Select(cell => cell.Text).ToList();

        private static SteelFrameCard Card(SteelFramePageViewModel page, string title) => page.Blocks.OfType<SteelFrameCard>().Single(card => card.Title == title);

        private static string Fact(SteelFramePageViewModel page, string card, string label) => Card(page, card).Blocks.OfType<SteelFrameFacts>().Single().Facts.Single(fact => fact.Label == label).Text;

        private static IReadOnlyList<SteelFrameChoice> Ways(SteelFramePageViewModel page, string group) => Cells(page).OfType<SteelFrameChoice>().Where(choice => choice.Group == group).ToList();

        private static SteelFrameChoice Way(SteelFramePageViewModel page, string header) => Cells(page).OfType<SteelFrameChoice>().Single(choice => choice.Header == header);

        private static SteelFrameNameBox NameBox(SteelFramePageViewModel page, string name) => Cells(page).OfType<SteelFrameNameBox>().Single(cell => cell.Name == name);

        // Every line of what a proposal changes, with its sign.
        private static IReadOnlyList<string> Changes(SteelFramePageViewModel page) => Card(page, "Lo que cambiaría").Blocks.OfType<SteelFrameLines>().SelectMany(lines => lines.Lines).Select(line => line.Sign + " " + line.Text).ToList();

        private static string State(SteelFramePageViewModel page) => page.Blocks.OfType<SteelFrameState>().Single().Title;

        private static string Done(SteelFramePageViewModel page) => page.Blocks.OfType<SteelFrameDone>().Single().Text;

        private static string[] TabTexts(SteelFramePageViewModel page) => page.Tabs.Buttons.Select(tab => tab.Text).ToArray();

        private static void Show(SteelFramePageViewModel page, string tab) => page.Tabs.Buttons.Single(button => button.Text.StartsWith(tab, StringComparison.Ordinal)).Press();

        // Nothing over it is hidden; no window is shown here, so «IsVisible» does not say it.
        private static bool IsShown(DependencyObject element, DependencyObject root)
        {
            for (var at = element; at != null && at != root; at = VisualTreeHelper.GetParent(at))
                if (at is UIElement { Visibility: not Visibility.Visible }) return false;
            return true;
        }

        private static MezzanineCell InPiece(SteelFramePageViewModel page, string name) => (page.PiecePage switch
        {
            SteelColumnPageViewModel column => column.Blocks,
            SteelBeamPageViewModel beam => beam.Blocks,
            _ => throw new InvalidOperationException("Ninguna pieza se ve."),
        }).SelectMany(block => block.Cells).Single(cell => cell.Name == name);

        // As AutoCAD answers a write of templates of pieces: the ones there were, with the ones written.
        private static void AnswerPieces(Rig rig, IEnumerable<SteelColumnTemplateEntry> columns, IEnumerable<SteelBeamTemplateEntry> beams)
        {
            var request = rig.Door.Writes.Last();
            var nowColumns = columns.Where(entry => entry.Template.Id != request.ColumnTemplate?.Id).ToList();
            if (request.ColumnTemplate != null) nowColumns.Add(new SteelColumnTemplateEntry(request.ColumnTemplate, Array.Empty<SteelColumnOfDrawing>()));
            var nowBeams = beams.Where(entry => entry.Template.Id != request.BeamTemplate?.Id).ToList();
            if (request.BeamTemplate != null) nowBeams.Add(new SteelBeamTemplateEntry(request.BeamTemplate, Array.Empty<SteelBeamOfDrawing>()));
            rig.Door.Written(new SteelFrameWritten(request.RequestId, true, false, "Se guardó.", Templates: Array.Empty<SteelFrameTemplateEntry>()) { Columns = nowColumns, Beams = nowBeams });
        }

        // ------------------------------------------------------------------ the tabs

        // Everything a tab shows reads, whatever the frame has, and every name is said once: a screen reader and a test find one thing.
        [Fact]
        public void EveryTabShowsItsPartsAndNoNameRepeats()
        {
            var beam = SomeBeams[0].Template;
            foreach (var section in new[] { "AISC-W-W12X65", "AISC-HSS-RECT-HSS8X8X_375", "AISC-W-W8X31" })
                foreach (var kind in Enum.GetValues<SteelFrameJointKind>().Cast<SteelFrameJointKind?>().Append(null))
                    foreach (var isBoth in new[] { true, false })
                    {
                        var bare = Bare(section);
                        if ((kind is { } one ? Joined(bare, one) : bare) is not { } frame) continue; // a tube does not take them all
                        var page = RigWithPieces().Open();
                        page.Change(_ => isBoth ? frame : frame with { Content = SteelFrameEditing.WithBeam(frame.Content, beam.Content, beam) with { Right = Start.Content.Right } });
                        for (var at = 0; at < page.Tabs.Buttons.Count; at++)
                        {
                            page.Tabs.Buttons[at].Press();
                            foreach (var side in page.Tab == SteelFramePageTab.Joints && Cells(page).Any(cell => cell.Name.StartsWith("Unión B,", StringComparison.Ordinal)) ? new[] { "Unión A,", "Unión B," } : new[] { string.Empty })
                            {
                                if (side.Length > 0) Press(page, Cells(page).Single(cell => cell.Name.StartsWith(side, StringComparison.Ordinal)).Name);
                                var where = string.Join(", ", section, kind, isBoth, page.Tab, side);
                                if (page.PieceShown != null)
                                {
                                    Assert.True(page.HasPiecePage && page.Blocks.Count == 0, where);
                                    continue;
                                }

                                Assert.NotEmpty(page.Blocks);
                                var names = Cells(page).Concat(page.SideBlocks.SelectMany(block => block.Cells)).Select(cell => cell.Name).Where(name => name.Length > 0).ToList();
                                Assert.Equal(names.Distinct(), names);
                                foreach (var list in Cells(page).OfType<MezzanineList>())
                                    Assert.True(list.Selected != null && list.Options.All(option => option.Label.Length > 0), where + ", " + list.Name);
                                foreach (var box in Cells(page).OfType<SteelBeamMeasure>())
                                    Assert.True(box.Problem.Length == 0 && SteelBeamNumbers.TryParse(box.Text, out _), where + ", " + box.Name + ": " + box.Text);
                                foreach (var group in Cells(page).OfType<SteelFrameChoice>().GroupBy(choice => choice.Group)) Assert.True(group.Count(choice => choice.IsChosen) == 1, where + ", " + group.Key);

                                var texts = Notes(page).Concat(TableTexts(page)).Concat(Every(page.Blocks).OfType<SteelFrameFacts>().SelectMany(facts => facts.Facts).Select(fact => fact.Text))
                                    .Concat(Every(page.Blocks).OfType<SteelFrameLines>().SelectMany(lines => lines.Lines).Select(line => line.Text)).Concat(Every(page.Blocks).Concat(page.SideBlocks).OfType<SteelFrameState>().Select(state => state.Title + state.Why)).ToList();
                                Assert.All(texts, text => Assert.True(text.Length > 0 && !text.Contains("NaN") && !text.Contains("--") && !text.Contains(" ."), where + ": " + text));
                            }
                        }
                    }
        }

        // The same tab with the same cells reads the frame again and is not another one: the box being written stays where it is.
        [Fact]
        public void ABoxWritesTheFrameAndUndoBringsItBack()
        {
            var page = new Rig().Open();
            Press(page, "Las cuentas de los largos");
            var (before, blocks) = (page.Frame, page.Blocks);
            Box(page, "Altura de arriba de la viga").Text = "151 3/8\"";
            Assert.Equal((151.375, SteelFrameHeightMode.TopOfBeam), (page.Frame.Height, page.Frame.HeightMode));
            Assert.Same(blocks, page.Blocks);
            Assert.Equal("151 3/8", Box(page, "Altura de arriba de la viga").Text);
            Assert.Contains("157 3/8\"", TableTexts(page)); // the sum of the column, with the 6" it goes on
            Assert.True(page.IsDirty);
            page.Undo();
            Assert.Equal(before, page.Frame);
            Assert.False(page.IsDirty);
        }

        // Either measure is given; the other one comes out of it, and the one given is the one that stays with another column.
        [Fact]
        public void TheSpanAndTheHeightAreGivenEitherWay()
        {
            var page = new Rig(columns: new[] { C("C-1", ColumnFor(SteelFrameJointKind.HaunchPlate)), C("C-8", Joined(Bare("AISC-W-W8X31"), SteelFrameJointKind.HaunchPlate)!.Content.Left.Column) }).Open();
            Assert.Equal(("240", "227.9"), (Box(page, "Claro de eje a eje").Text, Box(page, "Claro entre caras").Text));
            Choose(List(page, "Columna del marco"), "C-8 · W8X31");
            Assert.Equal(("240", "232"), (Box(page, "Claro de eje a eje").Text, Box(page, "Claro entre caras").Text));

            Box(page, "Claro entre caras").Text = "230";
            Assert.Equal((SteelFrameSpanMode.Faces, 230.0), (page.Frame.SpanMode, page.Frame.Span));
            Assert.Equal("238", Box(page, "Claro de eje a eje").Text);
            Choose(List(page, "Columna del marco"), "C-1 · W12X65");
            Assert.Equal(("242.1", "230"), (Box(page, "Claro de eje a eje").Text, Box(page, "Claro entre caras").Text));

            Box(page, "Altura libre, abajo").Text = "120";
            Assert.Equal((SteelFrameHeightMode.Clear, 120.0), (page.Frame.HeightMode, page.Frame.Height));
            Assert.Equal(151, page.Parts.Top, 6); // the end plate goes 31" down from the top of the beam
            Box(page, "Altura de arriba de la viga").Text = "144";
            Assert.Equal((SteelFrameHeightMode.TopOfBeam, 144.0), (page.Frame.HeightMode, page.Frame.Height));
        }

        [Fact]
        public void WhatIsNotAMeasureStaysInItsBoxUntilItIsCorrected()
        {
            var page = new Rig().Open();
            var box = Box(page, "Claro de eje a eje");
            box.Text = "ancho";
            Assert.Equal(("ancho", true), (box.Text, box.Problem.Length > 0));
            Assert.Equal((false, SteelFramePageViewModel.FixFirstText), (page.CanInsert, page.InsertReason));
            box.Text = string.Empty;
            Assert.Equal(("240", string.Empty), (box.Text, box.Problem));
            Assert.True(page.CanInsert);
            box.Text = "ancho";
            Show(page, "Uniones"); // what could not be read went with its tab
            Assert.True(page.CanInsert);

            // One of a piece is one of the frame too.
            Show(page, "Columna");
            var piece = (SteelColumnPageViewModel)page.PiecePage;
            piece.Tab = SteelColumnPageTab.Base;
            ((SteelBeamMeasure)InPiece(page, "Ancho de la placa base")).Text = "ancha";
            Assert.Equal((false, SteelFramePageViewModel.FixFirstText), (page.CanInsert, page.InsertReason));
            Show(page, "Marco");
            Assert.True(page.CanInsert);
        }

        // ------------------------------------------------------------------ the pieces come whole

        // The case that was reported: the column with its gussets, saved as a template, is the one the frame has, and none of its fields is in the page.
        [Fact]
        public void APieceComesWholeFromItsTemplateAndItsFieldsAreNotHere()
        {
            var page = RigWithPieces().Open();
            Assert.Equal(new[] { "Marco", "Uniones ✓", "Columna", "Viga", "BOM" }, TabTexts(page));
            Assert.Equal(new[] { "C-1 · W12X65", "C-2 · W12X65", "C-3 · W12X65", "C-4 · W12X65", "Sin plantilla: hacerla aquí" }, List(page, "Columna del marco").Options.Select(option => option.Label));
            Assert.Contains(Notes(page), note => note.StartsWith("Sin plantilla, sus campos salen en la pestaña «Columna»", StringComparison.Ordinal));

            Choose(List(page, "Columna del marco"), "C-2 · W12X65");
            foreach (var side in new[] { page.Frame.Content.Left, page.Frame.Content.Right })
                Assert.Equal((WithGussets, "KC-2", "C-2", false), (side.Column, side.ColumnTemplateId, side.ColumnTemplateName, side.IsColumnChanged));
            Assert.Equal(new[] { "Marco", "Uniones (2 por arreglar)", "Viga", "BOM" }, TabTexts(page));
            Assert.Equal(4, page.Parts.Left.Parts.Gussets.Count + page.Parts.Right.Parts.Gussets.Count);
            Assert.Contains("2 cartabones", Fact(page, "Las columnas", "Abajo"));
            Assert.Equal("No trae nada", Fact(page, "Las columnas", "Para la viga"));
            Assert.Contains(Cells(page), cell => cell.Name == "Columna: abrir en su página");

            Choose(List(page, "Viga del marco"), "V-2 · W21X44");
            Assert.Equal(new[] { "Marco", "Uniones (2 por arreglar)", "BOM" }, TabTexts(page));
            Assert.Equal((240.0, 144.0), (page.Frame.Span, page.Frame.Height)); // the measures of the frame stay

            // Let go, each one stays as it is and its fields come back.
            Choose(List(page, "Columna del marco"), "Sin plantilla: hacerla aquí");
            Assert.Equal((WithGussets, null), (page.Frame.Content.Left.Column, page.Frame.Content.Left.ColumnTemplateId));
            Assert.Equal(new[] { "Marco", "Uniones (2 por arreglar)", "Columna", "BOM" }, TabTexts(page));
        }

        // The tab of a piece with no template is the page of the piece: the same tabs, without the BOM, and what is changed there is of the frame.
        [Fact]
        public void WithoutTemplateThePieceHasTheFieldsOfItsOwnPage()
        {
            var rig = new Rig();
            var page = rig.Open();
            Press(page, "Columna: ver sus campos");
            Assert.Equal((SteelFramePageTab.ColumnA, SteelFramePiece.ColumnA), (page.Tab, page.PieceShown));
            var column = Assert.IsType<SteelColumnPageViewModel>(page.PiecePage);
            Assert.True(column.IsPiece);
            Assert.Equal(rig.Window.SteelColumn.Tabs.Buttons.Select(tab => tab.Text.Split(' ')[0]).Where(text => text != "BOM"), column.Tabs.Buttons.Select(tab => tab.Text.Split(' ')[0]));
            Assert.Equal((page.Frame.Content.Left.Column, 150.0), (column.Column.Content, column.Column.Height)); // its height comes out of the frame

            column.Tab = SteelColumnPageTab.Base;
            ((SteelBeamMeasure)InPiece(page, "Ancho de la placa base")).Text = "24";
            Assert.Equal((24.0, 24.0), (page.Frame.Content.Left.Column.Base.Width, page.Frame.Content.Right.Column.Base.Width));
            page.Undo();
            Assert.Equal(("22", SteelColumnPageTab.Base), (((SteelBeamMeasure)InPiece(page, "Ancho de la placa base")).Text, column.Tab));

            Show(page, "Viga");
            var beam = Assert.IsType<SteelBeamPageViewModel>(page.PiecePage);
            Assert.True(beam.IsPiece);
            Assert.Equal((page.Frame.Content.Beam, page.Parts.Beam.Beam.Length), (beam.Beam.Content, beam.Beam.Length));

            // Two columns that are not the same have a tab each.
            Show(page, "Marco");
            Check(page, "Las dos columnas iguales").IsChecked = false;
            Assert.Equal(new[] { "Marco", "Uniones ✓", "Columna A", "Columna B", "Viga", "BOM" }, TabTexts(page));
            Show(page, "Columna B");
            ((SteelColumnPageViewModel)page.PiecePage).Tab = SteelColumnPageTab.Base;
            ((SteelBeamMeasure)InPiece(page, "Ancho de la placa base")).Text = "26";
            Assert.Equal((22.0, 26.0), (page.Frame.Content.Left.Column.Base.Width, page.Frame.Content.Right.Column.Base.Width));
        }

        // Opened with its button, a piece of a template is changed only in this frame; «Volver a la plantilla» brings it back.
        [Fact]
        public void AnOpenedPieceIsChangedOnlyInThisFrame()
        {
            var rig = RigWithPieces();
            var page = Opened(rig, "C-1", "V-1");
            Press(page, "Columna: abrir en su página");
            Assert.Equal((true, false, "Columna › C-1", false, false), (page.IsPieceOpen, page.HasTabs, page.PieceTitle, page.CanBringPieceBack, page.CanUpdatePieceTemplate));
            ((SteelColumnPageViewModel)page.PiecePage).Tab = SteelColumnPageTab.Base;
            ((SteelBeamMeasure)InPiece(page, "Ancho de la placa base")).Text = "24";
            Assert.Equal((24.0, true, true, true), (page.Frame.Content.Left.Column.Base.Width, page.Frame.Content.Left.IsColumnChanged, page.CanBringPieceBack, page.CanUpdatePieceTemplate));
            Assert.Equal("KC-1", page.Frame.Content.Left.ColumnTemplateId);
            page.ClosePiece();
            Assert.Equal((false, SteelFramePageTab.Frame), (page.IsPieceOpen, page.Tab));
            Assert.Contains("Con cambios solo de este marco: la plantilla «C-1» no cambió.", Notes(page));
            Assert.Empty(rig.Door.Writes);

            Press(page, "Columna: volver a la plantilla");
            Assert.Equal((22.0, false), (page.Frame.Content.Left.Column.Base.Width, page.Frame.Content.Left.IsColumnChanged));
            page.Undo();
            Assert.True(page.Frame.Content.Left.IsColumnChanged);

            // Or the template takes it, with the loose columns that follow it.
            Press(page, "Columna: abrir en su página");
            page.UpdatePieceTemplate();
            var request = Assert.Single(rig.Door.Writes);
            Assert.Equal(("KC-1", "C-1", 24.0, true, true), (request.ColumnTemplate.Id, request.ColumnTemplate.Name, request.ColumnTemplate.Content.Base.Width, request.BeamTemplate == null, request.Frame == null));
            AnswerPieces(rig, SomeColumns, SomeBeams);
            Assert.Equal((false, 24.0), (page.Frame.Content.Left.IsColumnChanged, page.Frame.Content.Left.Column.Base.Width));
            Assert.False(page.CanUpdatePieceTemplate);

            Press(page, "Abrir la viga");
            void Press(SteelFramePageViewModel of, string name)
            {
                if (name == "Abrir la viga") of.OpenPiece(SteelFramePiece.Beam);
                else RackCadSteelFramePageTests.Press(of, name);
            }

            Assert.Equal("Viga › V-1", page.PieceTitle);
            Assert.IsType<SteelBeamPageViewModel>(page.PiecePage);
        }

        // One is changed at a time when they are not the same; marked again, the B takes what the A has, and «Deshacer» gives it back.
        [Fact]
        public void TheTwoColumnsAreTheSameUntilTheMarkIsTakenAway()
        {
            var rig = RigWithPieces();
            var page = Opened(rig, "C-1", "V-1");
            SteelFrameSide Left() => page.Frame.Content.Left;
            SteelFrameSide Right() => page.Frame.Content.Right;
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Columna B del marco");

            Check(page, "Las dos columnas iguales").IsChecked = false;
            Assert.Equal(Left(), Right()); // nothing of the frame changed
            Choose(List(page, "Columna B del marco"), "C-2 · W12X65");
            Assert.Equal(("KC-1", "KC-2"), (Left().ColumnTemplateId, Right().ColumnTemplateId));
            Assert.Equal(new[] { "Marco", "Uniones (1 por arreglar)", "BOM" }, TabTexts(page));
            Box(page, "La columna B sigue arriba de la viga").Text = "10";
            Assert.Equal((6.0, 10.0), (Left().Above, Right().Above));

            var apart = page.Frame;
            Check(page, "Las dos columnas iguales").IsChecked = true;
            Assert.Equal(Left(), Right());
            Assert.Equal("KC-1", Right().ColumnTemplateId);
            page.Undo();
            Assert.Equal(apart, page.Frame);
            Assert.False(Check(page, "Las dos columnas iguales").IsChecked);

            // A frame that comes from the drawing says by itself whether they are.
            page.StopEditing();
            page.Reset();
            Assert.True(Check(page, "Las dos columnas iguales").IsChecked);
        }

        [Fact]
        public void APieceMadeHereIsSavedAsATemplateAndFollowsIt()
        {
            var rig = RigWithPieces();
            var page = rig.Open();
            Press(page, "Columna: guardar como plantilla");
            var box = NameBox(page, "Columna: nombre de la plantilla nueva");
            Assert.Equal(("C-5", string.Empty), (box.Text, box.Problem)); // the next one free
            box.Text = "c-1";
            MezzanineButton SaveButton() => Cells(page).OfType<MezzanineButton>().Single(cell => cell.Name == "Columna: guardar plantilla");
            Assert.True(NameBox(page, "Columna: nombre de la plantilla nueva").Problem.Length > 0 && !SaveButton().IsEnabled);
            NameBox(page, "Columna: nombre de la plantilla nueva").Text = "Poste";
            Assert.True(SaveButton().IsEnabled);
            SaveButton().Press();
            var request = Assert.Single(rig.Door.Writes);
            Assert.Equal(("Poste", page.Frame.Content.Left.Column, true), (request.ColumnTemplate.Name, request.ColumnTemplate.Content, request.SavesPieces));
            Assert.Null(page.Frame.Content.Left.ColumnTemplateId); // until AutoCAD did it
            AnswerPieces(rig, SomeColumns, SomeBeams);
            Assert.Equal((request.ColumnTemplate.Id, "Poste", request.ColumnTemplate.Id), (page.Frame.Content.Left.ColumnTemplateId, page.Frame.Content.Left.ColumnTemplateName, page.Frame.Content.Right.ColumnTemplateId));
            Assert.Equal((false, "Se guardó."), (page.IsDirty, page.StatusText)); // a frame nobody changed is still that one
            Assert.Equal(new[] { "Marco", "Uniones ✓", "Viga", "BOM" }, TabTexts(page));

            Press(page, "Viga: guardar como plantilla");
            Assert.Equal("V-4", NameBox(page, "Viga: nombre de la plantilla nueva").Text);
            Press(page, "Viga: no guardar plantilla");
            Assert.DoesNotContain(Cells(page), cell => cell is SteelFrameNameBox);
        }

        // D-73: a frame keeps the copy it took. Another drawing of the template is said, and taken when it is asked.
        [Fact]
        public void ATemplateThatChangedIsSaidAndTakenWhenItIsAsked()
        {
            var rig = RigWithPieces();
            var page = Opened(rig, "C-1", "V-1");
            var wider = SomeColumns[0].Template.Content with { Base = SomeColumns[0].Template.Content.Base with { Width = 25 } };
            page.TemplatesRead(Array.Empty<SteelFrameTemplateEntry>(), Session, new[] { C("C-1", wider) }, Array.Empty<SteelBeamTemplateEntry>());
            Assert.Equal(22, page.Frame.Content.Left.Column.Base.Width);
            Assert.Contains("La plantilla «C-1» cambió desde que se eligió: el marco sigue con la de antes.", Notes(page));
            Press(page, "Columna: traer la plantilla de ahora");
            Assert.Equal((wider, false), (page.Frame.Content.Right.Column, page.Frame.Content.Right.IsColumnChanged));
            Assert.DoesNotContain(Notes(page), note => note.Contains("cambió desde que se eligió", StringComparison.Ordinal));

            // One that is not in this drawing stays chosen, and says it.
            Assert.Equal("V-1 · W21X44 (no está en el dibujo)", List(page, "Viga del marco").Selected.Label);
            Assert.DoesNotContain("Viga", TabTexts(page));
        }

        // The column says how far it goes on over the beam when its own beam is measured from its tip: the frame does not ask it.
        [Fact]
        public void HowFarTheColumnGoesOnIsAskedOnlyWhenItDoesNotSayIt()
        {
            var page = new Rig(columns: SomeColumns).Open();
            Assert.Contains(Cells(page), cell => cell.Name == "La columna sigue arriba de la viga");
            var arrival = page.Frame.Content.Left.Column.Arrivals.Single();
            page.Change(frame => SteelFrameEditing.With(frame, false, true, side => SteelFrameEditing.WithColumn(side, side.Column with { Arrivals = new[] { arrival with { From = SteelColumnFrom.Top, At = 9 } } }, null)));
            Assert.Equal((true, 9.0), (page.Parts.Left.SaysAbove, page.Parts.Left.Above));
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "La columna sigue arriba de la viga");
        }

        // ------------------------------------------------------------------ the joints

        // The case that was reported, all the way: the page says what is missing, proposes it, and nothing changes until it is applied.
        [Fact]
        public void AJointThatDoesNotAgreeIsProposedAndChangesNothingUntilItIsApplied()
        {
            var rig = RigWithPieces();
            var page = Opened(rig, "C-2", "V-1");
            var state = Assert.IsType<SteelFrameState>(Assert.Single(page.SideBlocks));
            Assert.Equal(("Las dos uniones: a la columna le falta su parte", false, "Ver la propuesta"), (state.Title, state.Fits, state.Button.Text));
            Assert.True(page.CanInsert); // D-86
            Assert.StartsWith("Hay dos uniones sin arreglar", page.OpenJointsText);

            var before = page.Frame;
            state.Button.Press();
            Assert.Equal((SteelFramePageTab.Joints, state.Title, true), (page.Tab, State(page), page.IsProposing));
            Assert.Equal(new[] { "Arreglar la columna", "Poner otra unión en las dos piezas" }, Ways(page, "Cómo se arregla").Select(way => way.Header));
            Assert.Equal((true, "recomendada"), (Ways(page, "Cómo se arregla")[0].IsChosen, Ways(page, "Cómo se arregla")[0].Extra));
            var changes = Changes(page);
            Assert.Contains(changes, line => line.StartsWith("+ Atiesador", StringComparison.Ordinal) && line.EndsWith("4 piezas", StringComparison.Ordinal));
            Assert.Contains(changes, line => line.StartsWith("+ 12 barrenos Ø 13/16\" en su patín derecho", StringComparison.Ordinal));
            Assert.Contains("· Se queda como está", changes); // the beam
            Assert.DoesNotContain(changes, line => line.StartsWith("−", StringComparison.Ordinal));
            Assert.Equal(new[] { "Solo en este marco", "En una plantilla nueva", "En la plantilla «C-2»" }, Ways(page, "Dónde queda el cambio").Select(way => way.Header));
            Assert.Empty(rig.Door.Writes);
            Assert.Contains("las 2 columnas sueltas", Way(page, "En la plantilla «C-2»").Text);
            Assert.True(Way(page, "Solo en este marco").IsChosen);
            Assert.Equal(before, page.Frame);

            Press(page, "Aplicar la propuesta");
            var column = page.Frame.Content.Left.Column;
            Assert.Equal((WithGussets.Gussets.Single(), WithGussets.Base, "KC-2", true), (column.Gussets.Single(), column.Base, page.Frame.Content.Left.ColumnTemplateId, page.Frame.Content.Left.IsColumnChanged)); // what it had is still there
            Assert.Equal((page.Frame.Content.Left, before.Content.Beam), (page.Frame.Content.Right, page.Frame.Content.Beam));
            Assert.Equal(("Las dos uniones: coinciden", false, string.Empty), (State(page), page.IsProposing, page.OpenJointsText));
            Assert.Contains("Solo en este marco: la plantilla no se tocó.", Done(page));
            Assert.Equal("Uniones ✓", page.Tabs.Buttons[1].Text);
            Assert.Empty(rig.Door.Writes);

            Press(page, "Deshacer lo que se aplicó");
            Assert.Equal((before, true), (page.Frame, page.IsProposing));
        }

        [Fact]
        public void WhatIsAppliedCanStayInANewTemplate()
        {
            var rig = RigWithPieces();
            var page = Opened(rig, "C-2", "V-1");
            Show(page, "Uniones");
            Way(page, "En una plantilla nueva").IsChosen = true;
            var box = NameBox(page, "Nombre de la plantilla nueva de columna");
            Assert.Equal("C-5", box.Text);
            MezzanineButton ApplyButton() => Cells(page).OfType<MezzanineButton>().Single(cell => cell.Name == "Aplicar la propuesta");
            box.Text = "C-1";
            Assert.False(ApplyButton().IsEnabled); // another one has it
            NameBox(page, "Nombre de la plantilla nueva de columna").Text = "C-2 con unión";
            Assert.True(ApplyButton().IsEnabled);
            ApplyButton().Press();
            var request = Assert.Single(rig.Door.Writes);
            Assert.Equal(("C-2 con unión", page.Frame.Content.Left.Column, false), (request.ColumnTemplate.Name, request.ColumnTemplate.Content, SomeColumns.Any(entry => entry.Template.Id == request.ColumnTemplate.Id)));
            Assert.Equal("KC-2", page.Frame.Content.Left.ColumnTemplateId); // until it is written
            AnswerPieces(rig, SomeColumns, SomeBeams);
            Assert.Equal((request.ColumnTemplate.Id, "C-2 con unión", false, false), (page.Frame.Content.Left.ColumnTemplateId, page.Frame.Content.Right.ColumnTemplateName, page.Frame.Content.Left.IsColumnChanged, page.StatusFailed));
            Assert.Contains("en la plantilla nueva «C-2 con unión»", Done(page));
            Press(page, "Deshacer lo que se aplicó");
            Assert.Equal((WithGussets, "KC-2"), (page.Frame.Content.Left.Column, page.Frame.Content.Left.ColumnTemplateId));
        }

        // Or in the one it follows: the drawing writes it, with the loose ones. When AutoCAD does not write it, the change stays only here, and it is said.
        [Fact]
        public void WhatIsAppliedCanStayInItsTemplate()
        {
            var rig = RigWithPieces();
            var page = Opened(rig, "C-2", "V-1");
            Show(page, "Uniones");
            Way(page, "En la plantilla «C-2»").IsChosen = true;
            Press(page, "Aplicar la propuesta");
            var request = Assert.Single(rig.Door.Writes);
            Assert.Equal(("KC-2", "C-2", page.Frame.Content.Left.Column), (request.ColumnTemplate.Id, request.ColumnTemplate.Name, request.ColumnTemplate.Content));
            AnswerPieces(rig, SomeColumns, SomeBeams);
            Assert.Equal(("KC-2", false), (page.Frame.Content.Left.ColumnTemplateId, page.Frame.Content.Left.IsColumnChanged));
            Assert.Contains("en la plantilla «C-2»", Done(page));

            var other = RigWithPieces();
            page = Opened(other, "C-2", "V-1");
            Show(page, "Uniones");
            Way(page, "En la plantilla «C-2»").IsChosen = true;
            Press(page, "Aplicar la propuesta");
            other.Door.Written(SteelFrameDoorTexts.Failed(other.Door.Writes[0], "La capa está bloqueada."));
            Assert.Equal((true, true, true), (page.StatusFailed, page.StatusText.EndsWith("El cambio quedó solo en este marco.", StringComparison.Ordinal), page.Frame.Content.Left.IsColumnChanged));

            // One that could not even be asked leaves the page as it was.
            other = RigWithPieces();
            page = Opened(other, "C-2", "V-1");
            Show(page, "Uniones");
            Way(page, "En la plantilla «C-2»").IsChosen = true;
            other.Door.Answer = RackCadClassicResult.Without(RackCadClassicStatus.Busy, "AutoCAD está ocupado.");
            var before = page.Frame;
            Press(page, "Aplicar la propuesta");
            Assert.Equal((before, true), (page.Frame, page.StatusFailed));

            // While the templates of the drawing are not read there is none to write: only here.
            other = RigWithPieces();
            page = Opened(other, "C-2", "V-1");
            Show(page, "Uniones");
            Way(page, "En una plantilla nueva").IsChosen = true;
            other.Door.DuringTheRead = null;
            other.Present(8);
            Assert.True(Way(page, "Solo en este marco").IsChosen);
            Assert.False(Way(page, "En una plantilla nueva").IsEnabled);
        }

        // Whatever the two pieces have, every way of joining them is right once it is applied, and it says what it changed.
        [Fact]
        public void EveryProposalAgreesOnceItIsApplied()
        {
            var seen = new HashSet<string>();
            foreach (var column in SomeColumns)
                foreach (var beam in SomeBeams.Append(V("V-5", BeamFor(SteelFrameJointKind.EndPlate))).Append(V("V-6", BeamFor(SteelFrameJointKind.WebAngles))))
                {
                    var page = RigWithPieces().Open();
                    page.Change(_ => Of(column.Template.Content, beam.Template.Content));
                    Show(page, "Uniones");
                    if (!page.IsProposing) continue;
                    var before = page.Frame;
                    var ways = Ways(page, "Cómo se arregla").Select(way => way.Header + ". " + way.Text).ToArray();
                    Assert.Equal(ways.Distinct(), ways);
                    for (var at = 0; at < ways.Length; at++)
                    {
                        Ways(page, "Cómo se arregla")[at].IsChosen = true;
                        seen.Add(ways[at]);
                        Assert.True(Changes(page).Any(line => line[0] != '·'), column.Template.Name + " y " + beam.Template.Name + ", " + ways[at]);
                        Press(page, "Aplicar la propuesta");
                        Assert.True(State(page).EndsWith("coinciden", StringComparison.Ordinal), column.Template.Name + " y " + beam.Template.Name + ", " + ways[at] + ": " + State(page));
                        Assert.StartsWith("Listo. ", Done(page));
                        Assert.DoesNotContain("plantilla", Done(page)); // they follow none
                        page.Undo();
                        Assert.Equal(before, page.Frame);
                    }
                }

            Assert.True(seen.Count >= 6, string.Join(", ", seen));
        }

        // «Poner otra unión»: every one of the list, in both pieces.
        [Fact]
        public void AnotherJointIsChosenFromTheListForBothPieces()
        {
            var page = Opened(RigWithPieces(), "C-2", "V-2");
            Show(page, "Uniones");
            Assert.Equal("Las dos uniones: ninguna de las dos trae la unión", State(page));
            Assert.Equal(new[] { "Ponerles la unión a las dos" }, Ways(page, "Cómo se arregla").Select(way => way.Header));
            Assert.Equal((new[] { "Solo en este marco", "En plantillas nuevas", "En las plantillas «C-2» y «V-2»" }), Ways(page, "Dónde queda el cambio").Select(way => way.Header));
            var labels = List(page, "Unión para las dos piezas").Options.Select(option => option.Label).ToArray();
            Assert.Equal(Enum.GetValues<SteelFrameJointKind>().Length, labels.Length); // a W12X65 and a W21X44 take them all
            foreach (var label in labels)
            {
                Choose(List(page, "Unión para las dos piezas"), label);
                Assert.Equal(label, List(page, "Unión para las dos piezas").Selected.Label);
                Press(page, "Aplicar la propuesta");
                Assert.True(page.Tabs.Buttons[1].Text.StartsWith("Uniones", StringComparison.Ordinal) && State(page).EndsWith("coinciden", StringComparison.Ordinal), label + ": " + State(page));
                Assert.Equal(WithGussets.Gussets.Single(), page.Frame.Content.Left.Column.Gussets.First(gusset => !gusset.IsAtTop)); // the gussets of the base are always there
                page.Undo();
            }
        }

        // Two columns that are not the same: each joint is looked at and fixed on its own.
        [Fact]
        public void EachJointIsFixedOnItsOwnWhenTheColumnsAreNotTheSame()
        {
            var page = Opened(RigWithPieces(), "C-1", "V-1");
            Check(page, "Las dos columnas iguales").IsChecked = false;
            Choose(List(page, "Columna B del marco"), "C-2 · W12X65");
            Assert.Equal(new[] { "La unión A: coinciden", "La unión B: a la columna le falta su parte" }, page.SideBlocks.Cast<SteelFrameState>().Select(state => state.Title));
            Assert.StartsWith("Hay una unión sin arreglar", page.OpenJointsText);
            page.SideBlocks.Cast<SteelFrameState>().Last().Button.Press();
            Assert.Equal("La unión B: a la columna le falta su parte", State(page));
            var (left, beam) = (page.Frame.Content.Left, page.Frame.Content.Beam);
            Press(page, "Aplicar la propuesta");
            Assert.Equal(("La unión B: coinciden", left, beam), (State(page), page.Frame.Content.Left, page.Frame.Content.Beam));
            Press(page, "Unión A, ya coincide");
            Assert.Equal("La unión A: coinciden", State(page));

            Press(page, "Abrir la columna de la unión");
            Assert.Equal((SteelFramePiece.ColumnA, "Columna A › C-1"), (page.PieceShown, page.PieceTitle));
            page.ClosePiece();
            Assert.Equal(SteelFramePageTab.Joints, page.Tab);
        }

        // ------------------------------------------------------------------ what is wrong, and the BOM

        // What an error is keeps it from being drawn; a notice does not, and it is counted in its tab.
        [Fact]
        public void AnErrorKeepsItFromBeingDrawnAndANoticeDoesNot()
        {
            var page = new Rig().Open();
            Assert.Equal(string.Empty, page.NoNoticesText);
            Show(page, "Uniones");
            Assert.StartsWith("Sin avisos", page.NoNoticesText);
            page.Change(_ => Joined(Bare(), SteelFrameJointKind.WebAngles)!); // it lets the beam turn on both sides
            Show(page, "Marco");
            Assert.Equal((true, true, "Marco (1 aviso)"), (page.HasNotices, page.CanInsert, page.Tabs.Buttons[0].Text));

            Box(page, "Claro de eje a eje").Text = "12";
            Assert.True(page.HasErrors);
            Assert.Equal((false, SteelFramePageViewModel.FixFirstText, false), (page.CanInsert, page.InsertReason, page.CanSaveToLibrary));
            foreach (var tab in new[] { "Uniones", "BOM" })
            {
                Show(page, tab);
                Assert.Equal(SteelFramePageViewModel.FixFirstText, Assert.Single(Notes(page)));
            }

            page.Undo();
            Assert.True(page.CanInsert);
        }

        // Each piece is counted as its own page counts it.
        [Fact]
        public void TheBomTellsEachPieceAsItsPageDoes()
        {
            var page = Opened(RigWithPieces(), "C-2", "V-1");
            Show(page, "BOM");
            var tables = page.Blocks.OfType<MezzanineTable>().ToList();
            Assert.Equal(2, tables.Count);
            string[] Row(MezzanineTableRow row) => row.Cells.OfType<MezzanineText>().Select(cell => cell.Text).ToArray();
            Assert.Contains(tables[0].Rows, row => Row(row).SequenceEqual(new[] { "Perfil W12X65", "2", "148 3/4\"" }));
            Assert.Contains(tables[0].Rows.Select(row => string.Join(" | ", Row(row))), row => row.StartsWith("Cartabón ", StringComparison.Ordinal) && row.Contains(" | 4 | ", StringComparison.Ordinal));
            Assert.Contains(tables[1].Rows, row => Row(row).SequenceEqual(new[] { "Perfil W21X44", "1", "226 5/8\"" }));
            Assert.Contains(Notes(page), note => note.StartsWith("Hay uniones sin arreglar", StringComparison.Ordinal));
            var own = SteelColumnBom.Build(page.Parts.Left.Own, Sections).Components.Single();
            Assert.Equal(own.Pieces.Count, tables[0].Rows.Count);

            page.ChangeContent(content => content with { Right = SteelFrameEditing.WithColumn(content.Right, SomeColumns[0].Template.Content, SomeColumns[0].Template) });
            Assert.Equal(new[] { "La columna A: ", "La columna B: ", "La viga: " }, page.Blocks.OfType<MezzanineTitle>().Select(title => title.Text.Substring(0, title.Text.IndexOf(':') + 2)));
        }

        // ------------------------------------------------------------------ the pictures

        // Whatever the frame has, what is drawn is on the sheet: no number that is not one, and nothing out of the whole.
        [Fact]
        public void EverythingIsDrawnWhateverTheFrameHas()
        {
            StaTestRunner.Run(() =>
            {
                static void Check(IReadOnlyList<SteelBeamPicture> pictures, string where)
                {
                    Assert.NotEmpty(pictures);
                    foreach (var picture in pictures)
                    {
                        var canvas = picture.Sheet.Done();
                        var what = where + ", " + picture.Sheet.Name;
                        Assert.True(canvas.Width > 0 && canvas.Height > 0 && canvas.Height < 700, what + ": " + canvas.Height);
                        Assert.DoesNotContain(picture.Sheet.Texts, text => text.Contains("NaN") || text.Contains("∞") || text.Contains("--"));
                        foreach (var path in canvas.Children.OfType<System.Windows.Shapes.Path>())
                        {
                            var bounds = path.Data.Bounds;
                            Assert.True(bounds.Left > -1 && bounds.Top > -1 && bounds.Right < canvas.Width + 1 && bounds.Bottom < canvas.Height + 1, what + ": " + bounds);
                        }
                    }
                }

                foreach (var section in new[] { "AISC-W-W12X65", "AISC-HSS-RECT-HSS8X8X_375", "AISC-W-W8X31" })
                    foreach (var kind in Enum.GetValues<SteelFrameJointKind>())
                        foreach (var (span, height) in new[] { (144.0, 144.0), (720, 120), (120, 480) })
                        {
                            var bare = Bare(section) with { Span = span, Height = height };
                            var (parts, where) = (SteelFrameParts.Of(bare, Sections), string.Join(", ", section, kind, span));
                            var check = new SteelFrameCheck(parts);
                            if (SteelFrameFixes.With(check, false, kind, Sections) is not { } fix) continue;
                            var after = new SteelFrameCheck(SteelFrameParts.Of(fix.Frame, Sections));
                            Check(SteelFramePictures.Whole(after.Parts), where);
                            Check(SteelFramePictures.Joint(after.Left), where);
                            Check(SteelFramePictures.Joint(after.Right), where);
                            Check(SteelFramePictures.BeforeAndAfter(check.Left, after.Left), where + ", antes y después");
                            Check(SteelFramePictures.BeforeAndAfter(after.Right, check.Right), where + ", al revés");
                        }
            });
        }

        [Fact]
        public void ThePicturesSayTheMeasuresOfWhatTheyShow()
        {
            StaTestRunner.Run(() =>
            {
                static SteelFrameCheck Check(SteelFrame frame) => new(SteelFrameParts.Of(frame, Sections));
                static string[] Texts(IReadOnlyList<SteelBeamPicture> pictures) => pictures.SelectMany(picture => picture.Sheet.Texts).ToArray();
                static void Says(string[] texts, params string[] wanted) => Assert.All(wanted, text => Assert.Contains(text, texts));
                Says(Texts(SteelFramePictures.Whole(Check(Start).Parts)), "Frontal", "Planta", "Lateral derecha", "El marco en 3D", "A", "B", "claro 240\" (20 ft)", "viga, de punta a punta 227 5/8\"", "144\"", "113\"", "150\"");
                Says(Texts(SteelFramePictures.Joint(Check(Start).Left)), "La unión de la columna A, de lado", "placa 31\"", "a lo largo 12\"", "alto 6\"", "viga a 144\"", "caen juntos");
                Says(Texts(SteelFramePictures.Joint(Check(Start).Right)), "La unión de la columna B, de lado");
                Says(Texts(SteelFramePictures.Joint(Check(Joined(Bare(), SteelFrameJointKind.OverPlates)!).Left)), "vuelo 6\"", "columna: tapa 3/4\" × 14\"", "viga: placa 1/2\" × 14\"");
                var open = Check(Of(WithGussets, BeamFor(SteelFrameJointKind.HaunchPlate)));
                var fix = SteelFrameFixes.Of(open, false, Sections).First();
                Says(Texts(SteelFramePictures.BeforeAndAfter(open.Left, Check(fix.Frame).Left)), "Así están, separadas", "Con la propuesta, separadas", "Así están, de lado", "Con la propuesta, de lado", "+ columna: ninguno", "caen juntos");
            });
        }

        // ------------------------------------------------------------------ AutoCAD

        [Fact]
        public void InsertHandsTheFrameAndItsViewsAndItBecomesTheOneOpened()
        {
            var rig = new Rig();
            var page = rig.Open();
            page.IsViewsOpen = true;
            page.Insert();
            var request = Assert.Single(rig.Door.Writes);
            Assert.Equal((Session, true, 3), (request.Session, request.IsNew, request.Insert.Count));
            Assert.Equal(page.Frame, request.Frame);
            Assert.Equal(SteelFrameDoorTexts.InsertWaiting, page.StatusText);
            Assert.True(rig.Window.IsWaitingForAutoCad);
            rig.Door.Start(request.RequestId);
            Assert.Equal(SteelFrameDoorTexts.InsertTaken, page.StatusText);
            Assert.False(rig.Window.CanStopWaiting);

            rig.Door.Written(new SteelFrameWritten(request.RequestId, true, false, "Se insertó.", "MAR-9", request.Frame with { Name = "Marco 3" }));
            Assert.Equal((true, "MAR-9", "Marco 3", false), (page.IsEditing, page.OpenedRackId, page.NameText, page.IsDirty));
            Assert.Equal(("Se insertó.", false, "Del dibujo"), (page.StatusText, page.StatusFailed, page.StateText));
            Assert.Equal((false, false), (page.IsViewsOpen, page.CanInsert)); // no view is marked to be added
            Assert.True(page.CanUpdate);

            Box(page, "Altura de arriba de la viga").Text = "300";
            Assert.Equal("Del dibujo, con cambios sin escribir", page.StateText);
            page.UpdateDrawing();
            Assert.Equal(("MAR-9", 300.0, false), (rig.Door.Writes[1].RackId, rig.Door.Writes[1].Frame.Height, rig.Door.Writes[1].Inserts));

            // What is changed while it is written is still to write.
            Box(page, "Altura de arriba de la viga").Text = "305";
            rig.Door.Written(new SteelFrameWritten(rig.Door.Writes[1].RequestId, true, false, "Hecho.", "MAR-9", rig.Door.Writes[1].Frame));
            Assert.Equal((305.0, true), (page.Frame.Height, page.IsDirty));
        }

        // The name the drawing gave is not a change of the page: undoing another one does not take it away.
        [Fact]
        public void UndoingAChangeKeepsWhatTheDrawingGave()
        {
            var rig = new Rig();
            var page = rig.Open();
            page.Tab = SteelFramePageTab.Frame;
            Box(page, Above).Text = "24";
            page.Insert();
            rig.Door.Written(new SteelFrameWritten(rig.Door.Writes[0].RequestId, true, false, "Se insertó.", "MAR-9", rig.Door.Writes[0].Frame with { Name = "Marco 3" }));
            page.Undo();
            Assert.Equal((6.0, "Marco 3", true), (AboveOf(page), page.NameText, page.IsDirty));

            page.StopEditing();
            Assert.Equal((false, string.Empty), (page.IsEditing, page.NameText)); // a copy is another frame, with a name of its own
        }

        // Between two points the span is the one of the drawing: neither «Deshacer» nor a change made while AutoCAD asks brings back the one of the page.
        [Fact]
        public void TheSpanBetweenTwoPointsStays()
        {
            var rig = new Rig();
            var page = rig.Open();
            page.Tab = SteelFramePageTab.Frame;
            Box(page, Above).Text = "24";
            page.Insert();
            Box(page, Above).Text = "25"; // while it asks
            rig.Door.Written(new SteelFrameWritten(rig.Door.Writes[0].RequestId, true, false, "Se insertó.", "MAR-9", rig.Door.Writes[0].Frame with { Name = "Marco 3", Span = 300 }));
            Assert.Equal((300.0, 25.0, "Marco 3", true), (page.Frame.Span, AboveOf(page), page.NameText, page.IsDirty));
            page.Undo();
            Assert.Equal((300.0, 24.0, false), (page.Frame.Span, AboveOf(page), page.IsDirty));
            page.Undo();
            Assert.Equal((300.0, 6.0, true), (page.Frame.Span, AboveOf(page), page.IsDirty));
            page.UpdateDrawing();
            Assert.Equal(300, rig.Door.Writes[1].Frame.Span);

            // One written meanwhile is a change to write.
            rig = new Rig();
            page = rig.Open();
            page.Insert();
            page.Change(frame => frame with { Span = 200 });
            rig.Door.Written(new SteelFrameWritten(rig.Door.Writes[0].RequestId, true, false, "Se insertó.", "MAR-9", rig.Door.Writes[0].Frame with { Span = 300 }));
            Assert.Equal((200.0, true), (page.Frame.Span, page.IsDirty));
        }

        [Fact]
        public void OnlyTheAnswerOfItsRequestCountsAndARefusalIsSaid()
        {
            var rig = new Rig();
            var page = rig.Open();
            page.Insert();
            var id = rig.Door.Writes[0].RequestId;
            rig.Door.Written(new SteelFrameWritten(id + 5, true, false, "De otra.", "MAR-9", page.Frame));
            Assert.False(page.IsEditing);
            rig.Window.StopWaiting();
            Assert.Equal(new[] { id }, rig.Door.Abandoned);
            Assert.Equal(SteelFrameDoorTexts.WriteStopped, page.StatusText);
            rig.Door.Written(new SteelFrameWritten(id, true, false, "Tarde.", "MAR-9", page.Frame));
            Assert.False(page.IsEditing);

            rig.Door.Answer = RackCadClassicResult.Without(RackCadClassicStatus.Busy, "AutoCAD está ocupado.");
            page.Insert();
            Assert.True(page.StatusFailed);
            Assert.False(rig.Window.IsWaitingForAutoCad);
        }

        [Fact]
        public void WithoutADoorThePageDescribesTheFrameAndSaysItCannotWrite()
        {
            var page = new Rig(withDoor: false).Open();
            Assert.Equal((false, SteelFramePageViewModel.NoDoorText), (page.CanInsert, page.InsertReason));
            Assert.False(page.CanSaveTemplate);
            page.Tab = SteelFramePageTab.Bom;
            Assert.Contains(page.Blocks.OfType<MezzanineTable>().First().Rows, row => row.Cells.OfType<MezzanineText>().Any(cell => cell.Text == "Perfil W12X65"));
        }

        [Fact]
        public void AFrameOfTheListOpensInThePage()
        {
            var rig = new Rig();
            rig.Window.OpenRack("MAR-1");
            Assert.True(rig.Window.ShowSteelFrameOffer);
            var frame = rig.OpenFirst(Start with { Height = 150 });
            Assert.Equal((true, "C-1", 150.0, false), (rig.Window.IsSteelFramePage, rig.Page.OpenedName, rig.Page.Frame.Height, rig.Page.IsDirty));
            Assert.Single(rig.Door.Reads); // the read brought the templates too

            // With changes to write, another one does not take its place.
            Box(rig.Page, "Altura de arriba de la viga").Text = "160";
            rig.Window.OpenRack("MAR-2");
            rig.Window.EditSteelFrameHere();
            Assert.Single(rig.Door.Reads);
            Assert.Equal(SteelFrameDoorTexts.Unwritten("C-1"), rig.Window.ActionMessage);
            Assert.Equal(160, rig.Page.Frame.Height);

            // And the very one only shows the page.
            rig.Window.OpenRack("MAR-1");
            rig.Window.EditSteelFrameHere();
            Assert.Single(rig.Door.Reads);
            Assert.True(rig.Window.IsSteelFramePage);
            rig.Page.StopEditing();
            Assert.Equal((false, 160.0, "C-1"), (rig.Page.IsEditing, rig.Page.Frame.Height, frame.Name));
        }

        [Fact]
        public void RackEditarOpensItInsideItsCommandAndSaysIt()
        {
            var rig = new Rig();
            rig.Door.DuringTheRead = request => rig.Door.Read(new SteelFrameRead(request.RequestId, request.RackId, true, "C-1", Start with { Name = "C-1" }, null, Array.Empty<SteelFrameTemplateEntry>()));
            var ask = rig.Door.Ask(RackCadShortcutTarget.SteelFrameRack, "MAR-1");
            Assert.Equal("se abrió el marco «C-1».", ask.Said);
            Assert.Equal("MAR-1", Assert.Single(rig.Door.Reads).RackId); // one read: the page did not ask for the templates before it
            Assert.True(rig.Page.IsEditing);

            rig.Door.DuringTheRead = request => rig.Door.Read(SteelFrameRead.Refused(request.RequestId, request.RackId, "C-2", "no se lee."));
            Assert.Equal("no se lee.", rig.Door.Ask(RackCadShortcutTarget.SteelFrameRack, "MAR-2").Said);
            Assert.Equal("MAR-1", rig.Page.OpenedRackId);
        }

        [Fact]
        public void TheWindowKnowsTheFrameHasChangesToWrite()
        {
            var rig = new Rig();
            rig.OpenFirst();
            Assert.Equal(string.Empty, rig.Window.UnwrittenWorkOf(Session) ?? string.Empty);
            Box(rig.Page, "Altura de arriba de la viga").Text = "160";
            Assert.Contains("C-1", rig.Window.UnwrittenWorkOf(Session));
            IRackBomPageHost bom = rig.Window;
            Assert.True(bom.HasUnwrittenDraft(Session, "MAR-1"));
            Assert.Contains(bom.UnwrittenDraftsOf(Session), draft => draft.RackId == "MAR-1");
            Assert.Null(bom.DraftBomProblem(Session, "MAR-1"));
            rig.Page.Undo();
            Assert.False(bom.HasUnwrittenDraft(Session, "MAR-1"));
        }

        [Fact]
        public void AnotherDrawingDoesNotTakeItAndHasItsOwnTemplates()
        {
            var rig = new Rig(templates: Entry("T1", "C-1", Start.Content));
            rig.Open();
            Assert.Single(rig.Page.Templates);
            rig.OpenFirst();
            rig.Present(8);
            Assert.Equal((false, SteelFrameDoorTexts.OtherDrawingOf("C-1")), (rig.Page.CanUpdate, rig.Page.UpdateTip));
            Assert.Equal(new long[] { 7, 7, 8 }, rig.Door.Reads.Select(read => read.Session.Value).ToArray()); // the templates of the new one, once
        }

        [Fact]
        public void ResetAndUndoBringBackTheOneOfTheDrawing()
        {
            var rig = new Rig();
            rig.OpenFirst(Start with { Height = 150 });
            rig.Page.Reset();
            Assert.Equal((false, 144.0), (rig.Page.IsEditing, rig.Page.Frame.Height));
            rig.Page.Undo();
            Assert.Equal((true, 150.0, false), (rig.Page.IsEditing, rig.Page.Frame.Height, rig.Page.IsDirty));
        }

        // ------------------------------------------------------------------ the templates

        // AutoCAD was busy when the page was shown, or there was no drawing for a while: the templates are read as soon as they can, once, and until then the page says so.
        [Fact]
        public void TheTemplatesAreReadWhenAutoCadCan()
        {
            var rig = new Rig(templates: Entry("T1", "C-1", Start.Content));
            rig.Door.DuringTheRead = null;
            rig.Door.Answer = RackCadClassicResult.Without(RackCadClassicStatus.Busy, "AutoCAD está ocupado.");
            var page = rig.Open();
            Assert.Equal("Todavía no se leen las plantillas del dibujo.", page.TemplateStateText);
            Assert.False(page.HasStatus); // nobody asked for it
            var reads = rig.Door.Reads.Count;
            Assert.InRange(reads, 1, 3); // it does not go on asking by itself

            rig.Door.Answer = RackCadClassicResult.Started();
            rig.Window.Refresh();
            rig.Door.Read(new SteelFrameRead(rig.Door.Reads.Last().RequestId, null, false, null, null, null, new[] { Entry("T1", "C-1", Start.Content) }));
            Assert.Single(page.Templates);
            var after = rig.Door.Reads.Count;
            rig.Window.Refresh();
            Assert.Equal(after, rig.Door.Reads.Count);

            // Nor when it could not read them: that drawing is asked once.
            var other = new Rig();
            other.Door.DuringTheRead = request => other.Door.Read(RackCad.Application.VentanaRackCad.SteelFrameRead.Refused(request.RequestId, null, null, "No se pudo leer el dibujo."));
            other.Open();
            after = other.Door.Reads.Count;
            other.Window.Refresh();
            Assert.Equal(after, other.Door.Reads.Count);
        }

        // «Plantillas de dibujo» has the frames of the drawing too: what the page writes is a change for it.
        [Fact]
        public void WhatThePageWritesIsSaidInThePageOfTheTemplates()
        {
            var rig = new Rig();
            rig.Window.ShowPage(RackCadWindowPage.Plantillas);
            var templates = rig.Window.TemplatesPage;
            Assert.Equal((true, false), (templates!.IsLoaded, templates.ShowReadButton));
            rig.Open().Insert();
            rig.Door.Written(new SteelFrameWritten(rig.Door.Writes[0].RequestId, true, false, "Se insertó.", "MAR-9", rig.Door.Writes[0].Frame, Array.Empty<SteelFrameTemplateEntry>()));
            Assert.True(templates.ShowReadButton);
        }

        // Another command, or a «U», changed the drawing: the page says it and reads it again when it is asked, or when it is shown.
        [Fact]
        public void AChangeOfTheDrawingIsSaidAndReadAgain()
        {
            var rig = new Rig();
            rig.OpenFirst(templates: Entry("T1", "C-1", Start.Content));
            Assert.False(rig.Page.IsStale);
            rig.Page.DrawingChanged(new SessionId(8));
            Assert.False(rig.Page.IsStale); // of another drawing
            rig.Page.DrawingChanged(Session);
            Assert.True(rig.Page.IsStale);
            Assert.Single(rig.Door.Reads); // nothing leaves the window by itself

            // The window tells the page what AutoCAD says of its drawing.
            var told = new Rig();
            told.OpenFirst();
            told.Host.Snapshot = WorkspacePanelFixtures.Ready(session: 7) with { DrawingChangeCount = 1, CommandStartCount = 1 };
            told.Window.Refresh();
            Assert.True(told.Page.IsStale);
            rig.Page.Reread();
            Assert.Equal("MAR-1", rig.Door.Reads[1].RackId); // the frame has nothing to write: it is read too
            rig.Door.Read(new SteelFrameRead(rig.Door.Reads[1].RequestId, "MAR-1", true, "C-1", Start with { Name = "C-1", Height = 99 }, null, Array.Empty<SteelFrameTemplateEntry>()));
            Assert.Equal((99.0, false, 0), (rig.Page.Frame.Height, rig.Page.IsStale, rig.Page.Templates.Count));

            // With changes to write, only the templates are; and showing the page is enough.
            Box(rig.Page, "Altura de arriba de la viga").Text = "120";
            rig.Page.DrawingChanged(Session);
            rig.Window.ShowPage(RackCadWindowPage.Bom);
            rig.Window.ShowPage(RackCadWindowPage.Marco);
            Assert.Null(rig.Door.Reads.Last().RackId);
            Assert.Equal(120.0, rig.Page.Frame.Height);

            // The frame was not read, and what the page shows of it may not be what the drawing has: it goes on saying it, until the changes are written or undone.
            Assert.Equal((true, false), (rig.Page.IsStale, rig.Page.CanReread));
            Assert.Contains("«Actualizar» lo escribe como se ve aquí", rig.Page.StaleText);
            rig.Page.Undo();
            Assert.Equal((true, true), (rig.Page.IsStale, rig.Page.CanReread));

            // The templates come with the page «Plantillas de dibujo» too: the frame is as old as it was.
            rig.Page.TemplatesRead(Array.Empty<SteelFrameTemplateEntry>(), Session, Array.Empty<SteelColumnTemplateEntry>(), Array.Empty<SteelBeamTemplateEntry>());
            Assert.True(rig.Page.IsStale);
            rig.Page.StopEditing();
            Assert.False(rig.Page.IsStale);

            // So is one that comes back with «Deshacer», when the drawing changed while another one was in its place.
            var back = new Rig();
            back.OpenFirst();
            back.Page.Reset();
            back.Page.DrawingChanged(Session);
            back.Page.TemplatesRead(Array.Empty<SteelFrameTemplateEntry>(), Session, Array.Empty<SteelColumnTemplateEntry>(), Array.Empty<SteelBeamTemplateEntry>());
            Assert.False(back.Page.IsStale);
            back.Page.Undo();
            Assert.Equal((true, true), (back.Page.IsEditing, back.Page.IsStale));

            // What is changed while it is read again is not lost: the frame read does not take its place, which is said.
            told.Page.Reread();
            Box(told.Page, "Altura de arriba de la viga").Text = "150";
            told.Door.Read(new SteelFrameRead(told.Door.Reads.Last().RequestId, "MAR-1", true, "C-1", Start with { Name = "C-1", Height = 99 }, null, Array.Empty<SteelFrameTemplateEntry>()));
            Assert.Equal((150.0, SteelFrameDoorTexts.ChangedWhileReading, true), (told.Page.Frame.Height, told.Page.StatusText, told.Page.IsStale));

            // A template that went tells the same.
            var other = new Rig(templates: Entry("T1", "C-1", Start.Content));
            Choose(other.Open().TemplateList, "C-1");
            other.Page.Ask(SteelFrameTemplateQuestion.Delete);
            other.Page.ConfirmTemplate();
            other.Door.Written(SteelFrameDoorTexts.Refused(other.Door.Writes[0], SteelFrameDoorTexts.TemplateGone));
            Assert.Equal((true, true), (other.Page.StatusFailed, other.Page.IsStale));
        }

        // Reading again the frame that is there does not take away what «Deshacer» has of another one, nor takes the user back to the page.
        [Fact]
        public void ReadingAgainKeepsTheFramesOfBefore()
        {
            var rig = new Rig();
            var page = rig.Open();
            Box(page, "Altura de arriba de la viga").Text = "77"; // a frame that is nowhere else
            page.Reset();
            page.Insert();
            var written = rig.Door.Writes[0].Frame with { Name = "Marco 1" };
            rig.Door.Written(new SteelFrameWritten(rig.Door.Writes[0].RequestId, true, false, "Se insertó.", "MAR-9", written, Array.Empty<SteelFrameTemplateEntry>()));

            void ReadAgain(SteelFrame frame)
            {
                page.DrawingChanged(Session);
                rig.Window.ShowPage(RackCadWindowPage.Bom);
                rig.Window.ShowPage(RackCadWindowPage.Marco);
                Assert.Equal("MAR-9", rig.Door.Reads.Last().RackId);
                rig.Window.ShowPage(RackCadWindowPage.Biblioteca);
                rig.Door.Read(new SteelFrameRead(rig.Door.Reads.Last().RequestId, "MAR-9", true, frame.Name, frame, null, Array.Empty<SteelFrameTemplateEntry>()));
                Assert.False(rig.Window.IsSteelFramePage); // the user is somewhere else by now
                Assert.Equal((frame.Height, false, false), (page.Frame.Height, page.IsDirty, page.IsStale));
            }

            ReadAgain(written);
            ReadAgain(written with { Height = 99 }); // the drawing has another one
            page.Undo();
            Assert.Equal((77.0, false, string.Empty), (page.Frame.Height, page.IsEditing, page.NameText)); // the name was for the other one
        }

        [Fact]
        public void ACopyDoesNotTakeTheNameBackWithUndo()
        {
            var rig = new Rig();
            rig.OpenFirst();
            Box(rig.Page, "Altura de arriba de la viga").Text = "160";
            rig.Page.StopEditing();
            rig.Page.Undo();
            Assert.Equal((string.Empty, 144.0), (rig.Page.NameText, rig.Page.Frame.Height));
        }

        // A drawing and its copy have the same templates: what is written in one is not in the other.
        [Fact]
        public void ATemplateOfAnotherDrawingDoesNotReachTheFramesOfThisOne()
        {
            var entry = Entry("T1", "C-1", Start.Content, "MAR-1");
            var rig = new Rig(templates: entry);
            rig.OpenFirst(SteelFrameTemplates.Follow(Start, entry.Template), entry);
            var page = rig.Page;
            page.Reset();
            rig.Present(8);
            Choose(page.TemplateList, "C-1");
            page.Tab = SteelFramePageTab.Frame;
            Box(page, Above).Text = "9";
            page.UpdateTemplate();
            var saved = rig.Door.Writes[0].Template;
            rig.Door.Written(new SteelFrameWritten(rig.Door.Writes[0].RequestId, true, false, "Hecho.", Templates: new[] { Entry("T1", "C-1", saved.Content, "MAR-1") }));
            while (!page.IsEditing) page.Undo();
            Assert.Equal(6.0, AboveOf(page));
        }

        // The question is about the template it names, whatever is undone while it is open.
        [Fact]
        public void TheTemplateThatIsDeletedIsTheOneThatWasAsked()
        {
            var rig = new Rig(templates: new[] { Entry("T1", "C-1", Start.Content), Entry("T2", "C-2", Start.Content with { Beam = OtherBeam }) });
            var page = rig.Open();
            Choose(page.TemplateList, "C-2");
            Choose(page.TemplateList, "C-1");
            page.Ask(SteelFrameTemplateQuestion.Delete);
            Assert.Contains("«C-1»", page.QuestionText);
            page.Undo();
            Assert.False(page.IsAsking);
            page.ConfirmTemplate();
            Assert.Empty(rig.Door.Writes);
        }

        // What a write did to the frames of the drawing is done to the ones «Deshacer» brings back.
        [Fact]
        public void UndoDoesNotBringBackWhatTheDrawingNoLongerHas()
        {
            var template = new SteelFrameTemplate("T1", "C-1", Start.Content);
            var rig = new Rig();
            rig.OpenFirst(SteelFrameTemplates.Follow(Start, template), Entry("T1", "C-1", Start.Content, "MAR-1"));
            var page = rig.Page;
            page.Reset();
            Choose(page.TemplateList, "C-1");
            page.Tab = SteelFramePageTab.Frame;
            Box(page, Above).Text = "9";
            Assert.Equal("Actualizar plantilla y su marco", page.UpdateTemplateText); // the one of the page is not in the drawing
            page.UpdateTemplate();
            var saved = rig.Door.Writes[0].Template;
            rig.Door.Written(new SteelFrameWritten(rig.Door.Writes[0].RequestId, true, false, "Hecho.", Templates: new[] { Entry("T1", "C-1", saved.Content, "MAR-1") }));
            while (page.CanUndo && !page.IsEditing) page.Undo();
            Assert.Equal((true, 9.0, false, false), (page.IsEditing, AboveOf(page), page.IsDirty, page.IsOffTemplate)); // it was redrawn with the template

            page.Reset();
            Choose(page.TemplateList, "C-1");
            page.Ask(SteelFrameTemplateQuestion.Delete);
            page.ConfirmTemplate();
            rig.Door.Written(new SteelFrameWritten(rig.Door.Writes[1].RequestId, true, false, "Hecho.", Templates: Array.Empty<SteelFrameTemplateEntry>()));
            while (page.CanUndo) page.Undo();
            Assert.Equal((true, null, false), (page.IsEditing, page.Frame.TemplateId, page.IsDirty));
        }

        [Fact]
        public void ATemplateIsSavedAndTheFrameFollowsIt()
        {
            var rig = new Rig();
            var page = rig.Open();
            Assert.Equal((true, false), (page.CanSaveTemplate, page.CanChangeTemplate));
            page.Ask(SteelFrameTemplateQuestion.Save);
            Assert.Equal((true, "M-1", true), (page.IsAskingName, page.QuestionName, page.CanConfirmTemplate));
            page.QuestionName = " Marco norte ";
            page.ConfirmTemplate();
            var request = Assert.Single(rig.Door.Writes);
            Assert.Equal((SteelFrameTemplateAction.Save, "Marco norte", true, false), (request.TemplateAction, request.Template.Name, request.Frame == null, request.Inserts));
            Assert.Equal(page.Frame.Content, request.Template.Content);
            rig.Door.Written(new SteelFrameWritten(request.RequestId, true, false, "Se guardó.", Templates: new[] { Entry(request.Template.Id, "Marco norte", request.Template.Content) }));
            Assert.Equal((request.Template.Id, "Marco norte"), (page.Frame.TemplateId, page.Frame.TemplateName));
            Assert.Equal("Marco norte", page.TemplateList.Selected.Label);
            Assert.StartsWith("Igual que «Marco norte»", page.TemplateStateText);
            Assert.True(page.CanChangeTemplate);
            Assert.Equal((false, false), (page.IsEditing, page.IsDirty)); // it is still a frame that is not in the drawing, and there is nothing of it to lose
        }

        [Fact]
        public void ATemplateGivesItsContentAndNotTheHeight()
        {
            var other = Start.Content with { Beam = OtherBeam };
            var rig = new Rig(templates: new[] { Entry("T1", "C-1", Start.Content, "MAR-1", "MAR-2"), Entry("T2", "C-2", other) });
            var page = rig.Open();
            Assert.Equal(new[] { "Ninguna", "C-1", "C-2" }, page.TemplateList.Options.Select(option => option.Label).ToArray());
            Box(page, "Altura de arriba de la viga").Text = "300";
            Choose(page.TemplateList, "C-2");
            Assert.Equal((other, 300.0, "T2"), (page.Frame.Content, page.Frame.Height, page.Frame.TemplateId));

            // Changed, it says it and offers both ways out.
            Choose(page.TemplateList, "C-1");
            page.Tab = SteelFramePageTab.Frame;
            Box(page, Above).Text = "9";
            Assert.True(page.IsOffTemplate);
            Assert.Equal("Actualizar plantilla y sus 2 marcos", page.UpdateTemplateText);
            page.BackToTemplate();
            Assert.Equal((false, Start.Content), (page.IsOffTemplate, page.Frame.Content));

            Box(page, Above).Text = "9";
            page.UpdateTemplate();
            var request = Assert.Single(rig.Door.Writes);
            Assert.Equal((SteelFrameTemplateAction.Save, "T1", 9.0), (request.TemplateAction, request.Template.Id, request.Template.Content.Left.Above));

            // Let go, it stays as it is.
            rig.Door.Written(new SteelFrameWritten(request.RequestId, true, false, "Hecho.", Templates: new[] { Entry("T1", "C-1", request.Template.Content, "MAR-1", "MAR-2") }));
            Choose(page.TemplateList, "Ninguna");
            Assert.Equal((null, 9.0), (page.Frame.TemplateId, AboveOf(page)));
        }

        // The frame opened goes with the template it changes, and it is counted apart from the others.
        [Fact]
        public void TheFrameOpenedIsWrittenWithItsTemplate()
        {
            var frame = SteelFrameTemplates.Follow(Start, new SteelFrameTemplate("T1", "C-1", Start.Content));
            var rig = new Rig();
            rig.OpenFirst(frame, Entry("T1", "C-1", Start.Content, "MAR-1", "MAR-2"));
            var page = rig.Page;
            page.Tab = SteelFramePageTab.Frame;
            Box(page, Above).Text = "9";
            Assert.Equal("Actualizar plantilla y su otro marco", page.UpdateTemplateText);
            page.UpdateTemplate();
            Assert.Equal(("MAR-1", 9.0), (rig.Door.Writes[0].RackId, rig.Door.Writes[0].Frame.Content.Left.Above));
            rig.Door.Written(new SteelFrameWritten(rig.Door.Writes[0].RequestId, true, false, "Hecho.", "MAR-1", rig.Door.Writes[0].Frame, new[] { Entry("T1", "C-1", rig.Door.Writes[0].Template.Content, "MAR-1", "MAR-2") }));
            Assert.Equal((false, false), (page.IsDirty, page.IsOffTemplate));
        }

        [Fact]
        public void ATemplateIsRenamedAndDeletedAndTheFrameStaysAsItIs()
        {
            var rig = new Rig(templates: new[] { Entry("T1", "C-1", Start.Content), Entry("T2", "C-2", Start.Content with { Beam = OtherBeam }) });
            var page = rig.Open();
            Choose(page.TemplateList, "C-1");
            page.Ask(SteelFrameTemplateQuestion.Rename);
            page.QuestionName = "c-2";
            Assert.Equal((false, true), (page.CanConfirmTemplate, page.QuestionProblem.Length > 0)); // another one has it
            page.QuestionName = "Poste";
            page.ConfirmTemplate();
            Assert.Equal((SteelFrameTemplateAction.Rename, "Poste"), (rig.Door.Writes[0].TemplateAction, rig.Door.Writes[0].Template.Name));
            rig.Door.Written(new SteelFrameWritten(rig.Door.Writes[0].RequestId, true, false, "Hecho.", Templates: new[] { Entry("T1", "Poste", Start.Content) }));
            Assert.Equal("Poste", page.Frame.TemplateName);

            page.Ask(SteelFrameTemplateQuestion.Delete);
            Assert.Contains("No la usa ningún marco", page.QuestionText);
            page.ConfirmTemplate();
            Assert.Equal(SteelFrameTemplateAction.Delete, rig.Door.Writes[1].TemplateAction);
            rig.Door.Written(new SteelFrameWritten(rig.Door.Writes[1].RequestId, true, false, "Hecho.", Templates: Array.Empty<SteelFrameTemplateEntry>()));
            Assert.Equal((null, Start.Content), (page.Frame.TemplateId, page.Frame.Content));
            Assert.Equal("Este marco no sigue ninguna plantilla.", page.TemplateStateText);
        }

        // ------------------------------------------------------------------ the library

        [Fact]
        public void TheFrameGoesToTheLibraryAndComesBackAsANewOne()
        {
            var folder = Directory.CreateTempSubdirectory("rackcad-marco-").FullName;
            try
            {
                var rig = new Rig(library: folder);
                var page = rig.Open();
                Box(page, "Altura de arriba de la viga").Text = "123.5";
                page.SaveToLibrary();
                Assert.True(rig.Window.IsBibliotecaPage);
                rig.Window.Library.SaveName = "Marco corto";
                rig.Window.Library.Save();
                var row = Assert.Single(rig.Window.Library.Rows);
                Assert.Equal(("Marco corto", "Marco rígido"), (row.Name, row.KindLabel));

                // Another window opens it; one with changes does not lose them.
                var other = new Rig(library: folder);
                other.Door.DuringTheRead = null; // the templates are answered later, as AutoCAD does
                other.Window.ShowPage(RackCadWindowPage.Biblioteca);
                other.Window.Library.Select(other.Window.Library.Rows[0]);
                Assert.True(other.Window.Library.SelectionOpensHere);
                other.Window.Library.OpenSelected();
                Assert.Equal((true, 123.5, "Marco corto", false), (other.Window.IsSteelFramePage, other.Page.Frame.Height, other.Page.NameText, other.Page.IsEditing));
                Box(other.Page, "Altura de arriba de la viga").Text = "90";
                other.Window.ShowPage(RackCadWindowPage.Biblioteca);
                other.Window.Library.OpenSelected();
                Assert.Equal(90, other.Page.Frame.Height);
                Assert.True(other.Window.ActionFailed);

                // What is saved is the frame that asked for it: with another one in the page, nothing is.
                rig.Window.ShowPage(RackCadWindowPage.Marco);
                page.SaveToLibrary();
                page.Reset();
                rig.Window.Library.SaveName = "Otra";
                rig.Window.Library.Save();
                Assert.Single(rig.Window.Library.Rows);
                Assert.Contains("ya tiene otro marco", rig.Window.ActionMessage);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        // The frame that waits to be saved was read again from the drawing: it is the same one, as it is there now.
        [Fact]
        public void AFrameReadAgainIsStillTheOneThatIsSaved()
        {
            var folder = Directory.CreateTempSubdirectory("rackcad-marco-").FullName;
            try
            {
                var rig = new Rig(library: folder);
                rig.OpenFirst();
                rig.Page.SaveToLibrary();
                rig.Page.DrawingChanged(Session);
                rig.Page.Reread();
                rig.Door.Read(new SteelFrameRead(rig.Door.Reads.Last().RequestId, "MAR-1", true, "C-1", Start with { Name = "C-1", Height = 99 }, null, Array.Empty<SteelFrameTemplateEntry>()));
                rig.Window.Library.Save();
                Assert.Equal(99, new RackProjectStore().Load(Path.Combine(folder, rig.Window.Library.Rows.Single().FileName)).SteelFrame.Height);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        // ------------------------------------------------------------------ the view (WPF in STA, no window shown)

        private static IEnumerable<T> Descendants<T>(DependencyObject root)
            where T : DependencyObject
        {
            for (var at = 0; at < VisualTreeHelper.GetChildrenCount(root); at++)
            {
                var child = VisualTreeHelper.GetChild(root, at);
                if (child is T match) yield return match;
                foreach (var deeper in Descendants<T>(child)) yield return deeper;
            }
        }

        private static void Lay(FrameworkElement view, double width = 1100)
        {
            view.Measure(new Size(width, 2000));
            view.Arrange(new Rect(0, 0, width, 2000));
            view.UpdateLayout();
        }

        private static void Click(ButtonBase button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

        private static SteelFramePageView ShownIn(Rig rig, out RackCadWindowView window)
        {
            window = new RackCadWindowView(rig.Window);
            rig.Open();
            var page = Assert.IsType<SteelFramePageView>(window.SteelFramePage.Content);
            page.Show();
            Lay(window);
            return page;
        }

        private static Button ButtonOf(DependencyObject root, string name) => Descendants<Button>(root).Single(button => AutomationProperties.GetName(button) == name);

        [Fact]
        public void TheViewShowsEveryTabAndItsButtonsDoWhatTheySay()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var page = ShownIn(rig, out var window);
                Assert.Equal(Visibility.Visible, window.SteelFramePage.Visibility);
                for (var at = 0; at < rig.Page.Tabs.Buttons.Count; at++)
                {
                    Click(Descendants<Button>(page.SteelFrameTabs).Single(button => ((MezzanineButton)button.DataContext).Name == rig.Page.Tabs.Buttons[at].Name));
                    page.Show();
                    Lay(window);

                    // Every box, list and mark of the tab is on the screen with its name, and its pictures are drawn; a piece is its own page.
                    var names = Descendants<Control>(page).Select(AutomationProperties.GetName).ToHashSet(StringComparer.Ordinal);
                    Assert.All(Cells(rig.Page).Where(cell => cell.Name.Length > 0), cell => Assert.Contains(cell.Name, names));
                    var isPiece = rig.Page.PieceShown != null;
                    Assert.Equal(isPiece || rig.Page.Tab == SteelFramePageTab.Bom, page.Pictures.Count == 0);
                    Assert.Equal((isPiece, isPiece ? Visibility.Collapsed : Visibility.Visible), (page.SteelFramePieceHost.Content != null, page.SteelFrameOwn.Visibility));
                    if (rig.Page.Tab == SteelFramePageTab.ColumnA) Assert.IsType<SteelColumnPageView>(page.SteelFramePieceHost.Content);
                    if (rig.Page.Tab == SteelFramePageTab.Beam) Assert.IsType<SteelBeamPageView>(page.SteelFramePieceHost.Content);
                }

                Assert.False(page.SteelFrameUpdateButton.IsEnabled);
                Assert.Equal(Visibility.Collapsed, page.SteelFrameViewsPanel.Visibility);
                Click(page.SteelFrameViewsButton);
                Assert.Equal(Visibility.Visible, page.SteelFrameViewsPanel.Visibility);
                Click(page.SteelFrameInsertButton);
                Assert.Single(rig.Door.Writes);
            });
        }

        // The page of a piece, inside this one, has only its fields: what is of a loose piece is not there, and the buttons of the strip go back and bring the template.
        [Fact]
        public void TheViewOpensAPieceAndGoesBack()
        {
            StaTestRunner.Run(() =>
            {
                var rig = RigWithPieces();
                var page = ShownIn(rig, out var window);
                void Again()
                {
                    page.Show();
                    (page.SteelFramePieceHost.Content as SteelColumnPageView)?.Show();
                    Lay(window);
                }

                Choose(List(rig.Page, "Columna del marco"), "C-2 · W12X65");
                Again();
                Assert.Equal(Visibility.Collapsed, page.SteelFramePieceStrip.Visibility);
                Click(ButtonOf(page, "Columna: abrir en su página"));
                Again();
                Assert.Equal((Visibility.Visible, Visibility.Collapsed, "Columna › C-2"), (page.SteelFramePieceStrip.Visibility, page.SteelFrameTabs.Visibility, page.SteelFramePieceTitle.Text));
                Assert.Equal((false, false), (IsShown(page.SteelFramePieceTemplateBack, page), IsShown(page.SteelFramePieceTemplateUpdate, page)));
                var piece = Assert.IsType<SteelColumnPageView>(page.SteelFramePieceHost.Content);
                var seen = Descendants<Control>(piece).Where(element => IsShown(element, page)).Select(AutomationProperties.GetName).ToList();
                Assert.Contains("Buscar el perfil de la columna", seen);
                Assert.DoesNotContain(seen, name => name.Contains("Insertar", StringComparison.Ordinal) || name.Contains("Nombre", StringComparison.Ordinal) || name.Contains("plantilla", StringComparison.OrdinalIgnoreCase));

                var column = (SteelColumnPageViewModel)rig.Page.PiecePage;
                column.Tab = SteelColumnPageTab.Base;
                ((SteelBeamMeasure)InPiece(rig.Page, "Ancho de la placa base")).Text = "24";
                Again();
                Assert.Equal((true, true), (IsShown(page.SteelFramePieceTemplateBack, page), page.SteelFramePieceTemplateUpdate.IsEnabled));
                Click(page.SteelFramePieceTemplateBack);
                Assert.Equal(WithGussets, rig.Page.Frame.Content.Left.Column);
                Again();
                Click(page.SteelFramePieceBack);
                Again();
                Assert.Equal((Visibility.Collapsed, Visibility.Visible, true), (page.SteelFramePieceStrip.Visibility, page.SteelFrameTabs.Visibility, page.SteelFramePieceHost.Content == null));
            });
        }

        // The proposal, on the screen: what there is and what there would be, side by side, and the button that puts it.
        [Fact]
        public void TheViewShowsTheProposalAndAppliesIt()
        {
            StaTestRunner.Run(() =>
            {
                var rig = RigWithPieces();
                var page = ShownIn(rig, out var window);
                Choose(List(rig.Page, "Columna del marco"), "C-2 · W12X65");
                Choose(List(rig.Page, "Viga del marco"), "V-1 · W21X44");
                page.Show();
                Lay(window);
                Click(ButtonOf(page, "Las dos uniones: ver"));
                page.Show();
                Lay(window);
                Assert.Equal((SteelFramePageTab.Joints, Visibility.Visible, 6), (rig.Page.Tab, page.SteelFrameKey.Visibility, page.Pictures.Count));
                RadioButton Way(string header) => Descendants<RadioButton>(page).Single(button => (button.DataContext as SteelFrameChoice)?.Header == header);
                Assert.Equal((true, false), (Way("Arreglar la columna").IsChecked, Way("En una plantilla nueva").IsChecked));
                Way("En una plantilla nueva").IsChecked = true;
                page.Show();
                Lay(window);
                Assert.Equal((false, true), (Way("Solo en este marco").IsChecked, Way("En una plantilla nueva").IsChecked));
                var box = Descendants<TextBox>(page).Single(one => AutomationProperties.GetName(one) == "Nombre de la plantilla nueva de columna");
                Assert.Equal("C-5", box.Text);
                Way("Solo en este marco").IsChecked = true;
                page.Show();
                Lay(window);
                Assert.DoesNotContain(Descendants<TextBox>(page), one => AutomationProperties.GetName(one) == "Nombre de la plantilla nueva de columna");

                Click(ButtonOf(page, "Aplicar la propuesta"));
                page.Show();
                Lay(window);
                Assert.True(rig.Page.Frame.Content.Left.IsColumnChanged);
                Assert.Equal(Visibility.Collapsed, page.SteelFrameKey.Visibility);
                Click(ButtonOf(page, "Deshacer lo que se aplicó"));
                Assert.False(rig.Page.Frame.Content.Left.IsColumnChanged);
            });
        }

        // The list whose own choice makes the tab again, and the one of the templates: their options cannot be replaced inside their commit (WPF throws, and AutoCAD with it).
        [Fact]
        public void AListThatMakesItsTabAgainIsReplacedAfterItsGesture()
        {
            StaTestRunner.Run(() =>
            {
                var rig = RigWithPieces();
                var page = ShownIn(rig, out var window);
                ComboBox Combo(string name) => Descendants<ComboBox>(page).Single(box => AutomationProperties.GetName(box) == name);
                var combo = Combo("Columna del marco");
                combo.IsDropDownOpen = true;
                combo.SelectedIndex = 1;
                Assert.Equal("KC-2", rig.Page.Frame.Content.Left.ColumnTemplateId);
                Assert.Contains(combo, Descendants<ComboBox>(page)); // still there until the gesture ends
                combo.IsDropDownOpen = false;
                page.Show();
                Lay(window);
                Assert.NotSame(combo, Combo("Columna del marco"));
                Assert.Equal(1, Combo("Columna del marco").SelectedIndex);

                // The one of the joints too.
                Choose(List(rig.Page, "Viga del marco"), "V-2 · W21X44");
                rig.Page.Tab = SteelFramePageTab.Joints;
                page.Show();
                Lay(window);
                combo = Combo("Unión para las dos piezas");
                combo.IsDropDownOpen = true;
                combo.SelectedIndex = 3;
                combo.IsDropDownOpen = false;
                page.Show();
                Lay(window);
                Assert.Equal(3, Combo("Unión para las dos piezas").SelectedIndex);

                // A template the drawing does not have goes from the list when the frame lets it go.
                rig.Page.Undo();
                rig.Page.Undo();
                rig.OpenFirst(SteelFrameTemplates.Follow(Start, new SteelFrameTemplate("T9", "De otro dibujo", Start.Content)));
                page.Show();
                Lay(window);
                var templates = Combo("Plantilla del marco");
                Assert.Equal(new[] { "Ninguna", "De otro dibujo" }, templates.Items.Cast<MezzanineOption>().Select(option => option.Label).ToArray());
                templates.IsDropDownOpen = true;
                templates.SelectedIndex = 0;
                templates.IsDropDownOpen = false;
                Assert.Null(rig.Page.Frame.TemplateId);
                page.Show();
                Lay(window);
                Assert.Single(Combo("Plantilla del marco").Items);
            });
        }

        [Fact]
        public void TheNamesOfThePageDoNotRepeatTheOnesOfTheWindow()
        {
            StaTestRunner.Run(() =>
            {
                var rig = RigWithPieces();
                var page = ShownIn(rig, out var window);
                for (var at = 0; at < 6; at++)
                {
                    if (at < 5) rig.Page.Tabs.Buttons[at].Press();
                    else rig.Page.Change(_ => Of(WithGussets, SomeBeams[0].Template.Content)); // the BOM, and then a proposal
                    if (at == 5) rig.Page.Tab = SteelFramePageTab.Joints;
                    page.Show();
                    (page.SteelFramePieceHost.Content as SteelColumnPageView)?.Show();
                    (page.SteelFramePieceHost.Content as SteelBeamPageView)?.Show();
                    Lay(window);
                    var inside = new FrameworkElement[] { page }.Concat(Descendants<FrameworkElement>(page)).ToList();
                    var named = inside.OfType<Control>().Where(control => control is not ListBoxItem && IsShown(control, window)).Select(AutomationProperties.GetName).Where(name => !string.IsNullOrEmpty(name)).ToList();
                    Assert.Equal(named.Distinct(StringComparer.Ordinal), named);
                    var outside = Descendants<FrameworkElement>(window).Except(inside).Where(element => IsShown(element, window)).Select(AutomationProperties.GetName).Where(name => !string.IsNullOrEmpty(name)).ToHashSet(StringComparer.Ordinal);
                    Assert.DoesNotContain(named, outside.Contains);
                }
            });
        }

        [Fact]
        public void TheOfferOfTheListOpensIt()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var window = new RackCadWindowView(rig.Window);
                rig.Window.OpenRack("MAR-1");
                Lay(window);
                Assert.Equal(Visibility.Visible, window.SteelFrameOfferPanel.Visibility);
                Click(Descendants<Button>(window.SteelFrameOfferPanel).Single(button => button.Name == "EditSteelFrameHereButton"));
                Assert.Equal("MAR-1", Assert.Single(rig.Door.Reads).RackId);
            });
        }
    }
}
