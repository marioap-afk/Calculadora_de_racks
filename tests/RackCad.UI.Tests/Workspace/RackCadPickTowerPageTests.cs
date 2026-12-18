#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.PickTower;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-79 (Lote 1): «Nuevo › Torre de picking» of the RackCad window: the card and RACKTORRE open the page; the page reads its fields and its
    /// table into a cross-section, says what is wrong, counts the positions and previews the schematic; «Insertar en el dibujo…» is a request
    /// of the door with the rules of «Perfil estructural» (RACKTORREINSERTAR). Nothing is saved.
    /// </summary>
    public class RackCadPickTowerPageTests
    {
        private static readonly SessionId Session = new(7);

        private sealed class TowerDoor : IRackCadPickTowerDoorPort, IRackCadShortcutPort
        {
            public List<PickTowerInsertRequest> Inserts { get; } = new();

            public List<long> Abandoned { get; } = new();

            public List<RackDoorRequest> DesignReads { get; } = new();

            public RackCadClassicResult Answer { get; set; } = RackCadClassicResult.Started();

            /// <summary>What AutoCAD does during the call: it may take the request and answer before the call returns.</summary>
            public Action<PickTowerInsertRequest>? DuringTheCall { get; set; }

            public event Action<RackDesignRead>? DesignRead { add { } remove { } }

            public event Action<RackDesignWritten>? DesignWritten { add { } remove { } }

            public event Action<long>? RequestStarted;

            public event Action<PickTowerInserted>? PickTowerInserted;

            public event Action<PickTowerDesignRead>? PickTowerRead;

            public event Action<PickTowerUpdated>? PickTowerUpdated;

            public List<RackDoorRequest> TowerReads { get; } = new();

            public List<PickTowerUpdateRequest> Updates { get; } = new();

            /// <summary>Lote 5: what AutoCAD does during the call of a read (RACKEDITAR runs it inside the command).</summary>
            public Action<RackDoorRequest>? DuringTheRead { get; set; }

            public RackCadClassicResult RequestPickTowerDesign(RackDoorRequest request)
            {
                TowerReads.Add(request);
                DuringTheRead?.Invoke(request);
                return Answer;
            }

            public RackCadClassicResult RequestPickTowerUpdate(PickTowerUpdateRequest request)
            {
                Updates.Add(request);
                return Answer;
            }

            public void ReadTower(PickTowerDesignRead read) => PickTowerRead?.Invoke(read);

            public void UpdatedTower(PickTowerUpdated answer) => PickTowerUpdated?.Invoke(answer);

            public RackCadShortcutAsk RackEditar(string rackId) => Ask(RackCadShortcutTarget.PickTowerRack, rackId);

            public RackCadShortcutAsk Ask(RackCadShortcutTarget target, string rackId)
            {
                var ask = new RackCadShortcutAsk(target, rackId, null!);
                ShortcutAsked?.Invoke(ask);
                if (ask.Taken) ShortcutDone?.Invoke(ask);
                return ask;
            }

            public event Action<RackCadShortcutAsk>? ShortcutAsked;

            public event Action<RackCadShortcutAsk>? ShortcutDone;

            public RackCadClassicResult RequestDesign(RackDoorRequest request)
            {
                DesignReads.Add(request);
                return RackCadClassicResult.Started();
            }

            public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestPickTowerInsert(PickTowerInsertRequest request)
            {
                Inserts.Add(request);
                DuringTheCall?.Invoke(request);
                return Answer;
            }

            public void Abandon(long requestId) => Abandoned.Add(requestId);

            public void Start(long requestId) => RequestStarted?.Invoke(requestId);

            public void Answered(PickTowerInserted answer) => PickTowerInserted?.Invoke(answer);

            public RackCadShortcutAsk RackTorre()
            {
                var ask = new RackCadShortcutAsk(RackCadShortcutTarget.PickTower, null!, null!);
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

            public string DesignLibraryPath => string.Empty;

            public void SetBlockLibraryPath(string? path)
            {
            }
        }

        private sealed class Rig
        {
            public Rig(bool withDoor = true)
            {
                Host = new WorkspacePortDouble { Snapshot = WorkspacePanelFixtures.Ready(session: 7) };
                Summary = new WorkspaceBrowserSummaryPortDouble
                {
                    ListResponder = (_, _) => BrowserRackList.Ready(new[]
                    {
                        new BrowserRackListEntry("DIN-1", "Dinámico sur", "dynamic", new[] { "lateral" }),
                        new BrowserRackListEntry("TOR-1", "Torre 3", "picktower", new[] { "corte", "posiciones" }), // Lote 5
                        new BrowserRackListEntry("TOR-2", "Torre 4", "picktower", new[] { "corte" }), // Lote 5 (review): another tower
                    }),
                };
                Panel = new WorkspacePanelViewModel(Host, _ => { }, new WorkspaceNavigationPortDouble(), Summary, new WorkspacePilotEditPortDouble());
                Window = new RackCadWindowViewModel(Panel, Classic, new SettingsDouble(), withDoor ? Door : null, UiSupport.LoadCatalogSafe);
                Window.Refresh();
            }

            public WorkspacePortDouble Host { get; }

            public WorkspaceBrowserSummaryPortDouble Summary { get; }

            public WorkspacePanelViewModel Panel { get; }

            public TowerDoor Door { get; } = new();

            public ClassicDouble Classic { get; } = new();

            public RackCadWindowViewModel Window { get; }

            public PickTowerPageViewModel Page => Window.PickTower;

            public RackCadNewSystemCard Card => Window.NewSystems.Single(c => c.Action == RackCadClassicAction.PickTower);

            public void Open()
            {
                Window.ShowPage(RackCadWindowPage.Nuevo);
                Window.OpenNewSystem(Card);
            }

            public void Present(long session)
            {
                Host.Snapshot = WorkspacePanelFixtures.Ready(session: session);
                Window.Refresh();
            }
        }

        // ------------------------------------------------------------------ opening the page

        [Fact]
        public void TheCardOfNuevoOpensThePageUnderNuevoAndRunsNothingClassic()
        {
            var rig = new Rig();

            Assert.Equal("Torre de picking", rig.Card.Title);
            rig.Open();

            Assert.True(rig.Window.IsPickTowerPage);
            Assert.Equal(RackCadWindowPage.TorrePicking, rig.Window.Page);
            Assert.Equal(new[] { RackCadWindowPage.Nuevo }, rig.Window.Sections.Where(s => s.IsActive).Select(s => s.Page).ToArray());
            Assert.Empty(rig.Classic.Runs);
            Assert.Empty(rig.Door.Inserts);
            Assert.False(rig.Window.IsStructuralSectionPage);

            rig.Page.GoHome();
            Assert.True(rig.Window.IsNuevoPage);
            Assert.False(rig.Window.IsPickTowerPage);
        }

        [Fact]
        public void RackTorreOpensThePageAndSaysItInTheCommandLine()
        {
            var rig = new Rig();
            rig.Window.ShowPage(RackCadWindowPage.Bom);

            var ask = rig.Door.RackTorre();

            Assert.True(ask.Taken);
            Assert.True(rig.Window.IsPickTowerPage);
            Assert.Equal("RackCad: «Nuevo» › «Torre de picking» en la ventana RackCad.", RackCadShortcutRules.CommandLineText(ask));
        }

        [Fact]
        public void TheHelpGoesToThePage()
        {
            var rig = new Rig();
            var row = RackCadHelpViewModel.AllRows.Single(r => r.Command == "RACKTORRE");

            rig.Window.Help.GoTo(row);

            Assert.True(rig.Window.IsPickTowerPage);
        }

        // ------------------------------------------------------------------ the cross-section

        [Fact]
        public void ThePageStartsWithTheExampleCountedAndDrawn()
        {
            var rig = new Rig();
            var page = rig.Page;

            Assert.Equal("Torre 1", page.NameText);
            Assert.Equal("20", page.FrontsText);
            Assert.Equal("45", page.FrontWidthText);
            Assert.Equal(("50", "42"), (page.HeaderDepthText, page.BeamHeaderDepthText));
            Assert.Equal(new[] { "196", "292", "87", "14", "196", "60" },
                new[] { page.LeftBlockText, page.TunnelWidthText, page.TunnelClearText, page.TunnelBeamText, page.RightBlockText, page.LoadHeightText });
            Assert.Equal(4, page.Levels.Count);
            Assert.Equal(new[] { "N1", "N2", "N3", "N4" }, page.Levels.Select(l => l.NumberText).ToArray());
            Assert.Equal(PickTowerExample.Create() with { Levels = null! }, page.Section! with { Levels = null! });
            Assert.False(page.HasErrors);
            Assert.False(page.HasWarnings);
            Assert.True(page.HasSchematic);
            Assert.Same(page.Section, page.Schematic!.Section);
            Assert.Equal(4, page.CountLines.Count);
            Assert.Equal("Total de la torre: 900 posiciones (45 por frente × 20 frentes).", page.TotalText);
            Assert.Equal("Dinámico: 420 · Push Back: 480", page.ByTypeText);
        }

        [Fact]
        public void AFieldThatIsNotANumberStopsTheCountAndThePreview()
        {
            var rig = new Rig();

            rig.Page.TunnelWidthText = "ancho";

            Assert.True(rig.Page.HasErrors);
            Assert.Equal(new[] { "Ancho del túnel: escribe una medida en pulgadas." }, rig.Page.Errors.ToArray());
            Assert.Null(rig.Page.Section);
            Assert.False(rig.Page.HasSchematic);
            Assert.False(rig.Page.HasCount);
            Assert.False(rig.Page.CanInsert);
            Assert.Equal(PickTowerPageViewModel.FixFirstText, rig.Page.InsertReason);

            rig.Page.TunnelWidthText = "292\"";
            Assert.False(rig.Page.HasErrors);
            Assert.True(rig.Page.CanInsert);
        }

        [Fact]
        public void ARuleBrokenInALevelIsSaidUnderItsRowAndStopsTheInsertion()
        {
            var rig = new Rig();
            var first = rig.Page.Levels[0];

            first.LeftPositionsText = "5";

            var expected = "Nivel 1, izquierda: 5 posiciones miden 245\" y el bloque izquierdo tiene 196\"; este nivel queda bajo la viga del túnel (6\" es menos que 101\") y no puede entrar al túnel.";
            Assert.Equal(new[] { expected }, rig.Page.Errors.ToArray());
            Assert.Equal(expected, first.ErrorText);
            Assert.True(first.HasError);
            Assert.False(rig.Page.Levels[1].HasError);
            Assert.False(rig.Page.HasSchematic);
            // The count still follows what was typed.
            Assert.Equal("Total de la torre: 920 posiciones (46 por frente × 20 frentes).", rig.Page.TotalText);
            Assert.False(rig.Page.CanInsert);

            first.LeftPositionsText = "abc";
            Assert.Equal("Nivel 1: las posiciones de la izquierda no son un número entero.", first.ErrorText);
        }

        [Fact]
        public void ALaneTypeOfNoneEmptiesItsPositionsAndAChosenTypeStartsWithOne()
        {
            var rig = new Rig();
            var fourth = rig.Page.Levels[3];

            fourth.LeftType = PickTowerPageViewModel.OptionOf(PickTowerLaneType.None);
            Assert.Equal("0", fourth.LeftPositionsText);
            Assert.Contains("Nivel 4: no tiene carriles.", rig.Page.Warnings);
            Assert.True(rig.Page.CanInsert); // a warning does not stop it

            fourth.RightType = PickTowerPageViewModel.OptionOf(PickTowerLaneType.PickCell);
            Assert.Equal("1", fourth.RightPositionsText);
            Assert.Equal(PickTowerLaneType.PickCell, rig.Page.Section!.Levels[3].Right.Type);
            Assert.Equal(1, rig.Page.Section.Levels[3].Right.Positions);
            Assert.False(rig.Page.HasWarnings);
        }

        [Fact]
        public void ASideThatLosesItsLaneAndGetsItBackKeepsItsPositions()
        {
            var rig = new Rig();
            var second = rig.Page.Levels[1];
            second.LeftPositionsText = "5";

            second.LeftType = PickTowerPageViewModel.OptionOf(PickTowerLaneType.None);
            Assert.Equal("0", second.LeftPositionsText);
            second.LeftType = PickTowerPageViewModel.OptionOf(PickTowerLaneType.Dynamic);
            Assert.Equal("5", second.LeftPositionsText);

            second.RightType = PickTowerPageViewModel.OptionOf(PickTowerLaneType.None);
            second.RightType = PickTowerPageViewModel.OptionOf(PickTowerLaneType.PickCell);
            Assert.Equal("6", second.RightPositionsText);

            // A side that never had positions starts with one.
            var fourth = rig.Page.Levels[3];
            fourth.RightType = PickTowerPageViewModel.OptionOf(PickTowerLaneType.PushBack);
            Assert.Equal("1", fourth.RightPositionsText);
        }

        [Fact]
        public void ANegativeCountIsSaidByItsRule()
        {
            var rig = new Rig();

            rig.Page.FrontsText = "-3";
            Assert.Equal(new[] { "Frentes: pon al menos 1 frente." }, rig.Page.Errors.ToArray());

            rig.Page.FrontsText = "20";
            rig.Page.Levels[0].LeftPositionsText = "-1";
            Assert.Equal("Nivel 1, izquierda: pon cuántas posiciones de fondo tiene el carril.", rig.Page.Levels[0].ErrorText);
        }

        [Fact]
        public void AddRemoveAndTheExampleAgain()
        {
            var rig = new Rig();

            rig.Page.AddLevel();
            Assert.Equal(5, rig.Page.Levels.Count);
            var added = rig.Page.Levels[4];
            Assert.Equal(("N5", "315", "49"), (added.NumberText, added.ElevationText, added.PositionDepthText));
            Assert.Equal(PickTowerLaneType.None, added.LeftType.Type);
            Assert.Contains("Nivel 5: no tiene carriles.", rig.Page.Warnings);

            rig.Page.RemoveLevel(rig.Page.Levels[0]);
            Assert.Equal(new[] { "N1", "N2", "N3", "N4" }, rig.Page.Levels.Select(l => l.NumberText).ToArray());
            Assert.Equal(105, rig.Page.Section!.Levels[0].Elevation);

            while (rig.Page.Levels.Count > 0) rig.Page.RemoveLevel(rig.Page.Levels[0]);
            Assert.Contains("Agrega al menos un nivel.", rig.Page.Errors);
            Assert.Equal(PickTowerPageViewModel.NoLevelsText, rig.Page.InsertReason);

            rig.Page.ResetExample();
            Assert.Equal(4, rig.Page.Levels.Count);
            Assert.False(rig.Page.HasErrors);
            Assert.True(rig.Page.HasSchematic);
        }

        // ------------------------------------------------------------------ Lote 2: the width of a front, the views and the preview

        [Fact]
        public void TheWidthOfAFrontIsReadAndCheckedAndLengthensThePlans()
        {
            var rig = new Rig();

            rig.Page.FrontWidthText = "ancho";
            Assert.Equal(new[] { "Ancho de frente: escribe una medida en pulgadas." }, rig.Page.Errors.ToArray());
            Assert.Empty(rig.Page.Views);

            rig.Page.FrontWidthText = "0";
            Assert.Equal(new[] { "Ancho de frente: debe ser mayor que 0." }, rig.Page.Errors.ToArray());
            Assert.False(rig.Page.CanInsert);

            rig.Page.FrontWidthText = "50";
            Assert.False(rig.Page.HasErrors);
            Assert.Equal(50, rig.Page.Section!.FrontWidth);
            var plan = rig.Page.Views.Single(v => v.View == PickTowerViewKind.Plan && v.Level == 1);
            Assert.Equal(1000, plan.Curves.Where(c => c.Role == PickTowerSchematicRole.Outline).SelectMany(c => c.Points).Max(p => p.Y));

            rig.Page.FrontsText = "500";
            Assert.Equal(new[] { "Largo de la torre: 500 frentes de 50\" miden 25000\"; como máximo 20000\"." }, rig.Page.Errors.ToArray());
        }

        [Fact]
        public void TheDepthsOfTheHeadersAreReadCheckedAndChangeTheStructure()
        {
            var rig = new Rig();
            var page = rig.Page;
            Assert.Equal(4, PickTowerStructure.Of(page.Section!).Pieces.Count(p => p.Kind == PickTowerPieceKind.PickHeader));

            // Lote 3: a header of 100" leaves one per block (two would need 200" + 24" of separators); its separator takes the rest.
            page.HeaderDepthText = "100";
            Assert.False(page.HasErrors);
            Assert.Equal(100, page.Section!.HeaderDepth);
            var structure = PickTowerStructure.Of(page.Section);
            Assert.Equal(new PickTowerBlockFrames(1, 92), structure.Left);
            Assert.Equal(structure.Pieces, page.Schematic!.Pieces);

            page.BeamHeaderDepthText = "x";
            Assert.Equal(new[] { "Fondo de cabecera sobre viga: escribe una medida en pulgadas." }, page.Errors.ToArray());
            Assert.Null(page.Schematic);
            page.BeamHeaderDepthText = "0";
            Assert.Equal(new[] { "Fondo de cabecera sobre viga: debe ser mayor que 0." }, page.Errors.ToArray());

            // A header that does not fit is a warning, not an error: the tower is still drawn, without headers there.
            page.BeamHeaderDepthText = "42";
            page.HeaderDepthText = "190";
            Assert.False(page.HasErrors);
            Assert.True(page.HasWarnings);
            Assert.Contains(page.Warnings, w => w.StartsWith("Bloque izquierdo: en 196\" no cabe una cabecera de 190\"", StringComparison.Ordinal));
            Assert.DoesNotContain(page.Schematic!.Pieces, p => p.Kind == PickTowerPieceKind.PickHeader);

            // The example brings the depths of the drawings back.
            page.ResetExample();
            Assert.Equal(("50", "42"), (page.HeaderDepthText, page.BeamHeaderDepthText));
        }

        [Fact]
        public void OnlyTheViewsChosenGoToTheDoorAndNoneSwitchesInsertarOff()
        {
            var rig = new Rig();
            rig.Open();
            Assert.Equal(PickTowerViewSet.All, rig.Page.IncludedViews);

            rig.Page.IncludeFaces = false;
            rig.Page.IncludePlans = false;
            rig.Page.IncludePieces = false;
            Assert.Equal(PickTowerViewSet.Lateral | PickTowerViewSet.Table, rig.Page.IncludedViews);
            rig.Page.Insert();

            var request = Assert.Single(rig.Door.Inserts);
            Assert.Equal(new[] { PickTowerViewKind.Lateral, PickTowerViewKind.Table }, request.Sheet.Views.Select(v => v.Schematic.View).ToArray());
            Assert.All(request.Sheet.Views, v => Assert.Contains(v.Schematic, rig.Page.Views));
            rig.Window.StopWaiting();

            rig.Page.IncludeLateral = false;
            rig.Page.IncludeTable = false;
            Assert.Equal(PickTowerViewSet.None, rig.Page.IncludedViews);
            Assert.False(rig.Page.CanInsert);
            Assert.Equal(PickTowerDoorRules.NoViewsText, rig.Page.InsertReason);
            rig.Page.Insert();
            Assert.Single(rig.Door.Inserts);

            rig.Page.IncludeTable = true;
            Assert.True(rig.Page.CanInsert);

            // Lote 3: the pieces alone are a sheet too.
            rig.Page.IncludeTable = false;
            rig.Page.IncludePieces = true;
            Assert.Equal(PickTowerViewSet.Pieces, rig.Page.IncludedViews);
            Assert.True(rig.Page.CanInsert);
        }

        [Fact]
        public void ThePreviewShowsTheViewChosenAndKeepsItWhileTheTowerChanges()
        {
            var rig = new Rig();
            var page = rig.Page;
            Assert.Equal(new[] { "Lateral (corte)", "Cara izquierda", "Cara derecha", "Planta del nivel 1", "Planta del nivel 2", "Planta del nivel 3",
                "Planta del nivel 4", "Tabla de posiciones", "Piezas de la estructura" }, page.PreviewViews.Select(o => o.Caption).ToArray());
            Assert.Equal(PickTowerViewKind.Lateral, page.Schematic!.View);

            var options = page.PreviewViews;
            page.PreviewView = page.PreviewViews.Single(o => o.Caption == "Planta del nivel 2");
            Assert.Equal((PickTowerViewKind.Plan, 2), (page.Schematic!.View, page.Schematic.Level));

            // A change of the tower draws the same view again, and the list is the same object: nothing to choose again.
            page.FrontsText = "10";
            Assert.Same(options, page.PreviewViews);
            Assert.Equal((PickTowerViewKind.Plan, 2), (page.Schematic!.View, page.Schematic.Level));
            Assert.Equal(10, page.Schematic.Section.Fronts);

            // An error hides the preview and keeps the choice; fixing it brings the view back.
            page.FrontsText = "x";
            Assert.Null(page.Schematic);
            page.FrontsText = "20";
            Assert.Equal((PickTowerViewKind.Plan, 2), (page.Schematic!.View, page.Schematic.Level));

            // A choice that is not in the list, or none, is ignored.
            page.PreviewView = null!;
            page.PreviewView = new PickTowerViewOption(PickTowerViewKind.Plan, 9, "Planta del nivel 9");
            Assert.Equal(2, page.PreviewView.Level);

            // The plan of a level that goes away falls back to the lateral.
            page.PreviewView = page.PreviewViews.Single(o => o.Caption == "Planta del nivel 4");
            page.RemoveLevel(page.Levels[3]);
            Assert.Equal(8, page.PreviewViews.Count);
            Assert.Equal(PickTowerViewOption.Lateral, page.PreviewView);
            Assert.Equal(PickTowerViewKind.Lateral, page.Schematic!.View);
        }

        // ------------------------------------------------------------------ «Insertar en el dibujo…»

        [Fact]
        public void InsertarHandsTheDoorTheSectionAndItsViewsAndTheWindowWaits()
        {
            var rig = new Rig();
            rig.Open();
            var section = rig.Page.Section;
            var schematic = rig.Page.Schematic;

            rig.Page.Insert();

            var request = Assert.Single(rig.Door.Inserts);
            Assert.Equal(Session, request.Session);
            Assert.Same(section, request.Section);
            // Lote 2: every view, the very objects of the page; the lateral, the one of the preview, first and at the point.
            Assert.Equal(9, request.Sheet.Views.Count);
            Assert.Same(schematic, request.Sheet.Views[0].Schematic);
            Assert.Equal(0, request.Sheet.Views[0].OffsetX);
            Assert.Equal(rig.Page.Views, request.Sheet.Views.Select(v => v.Schematic));
            Assert.Null(PickTowerDoorRules.RefusalOf(request));
            Assert.True(rig.Window.IsWaitingForAutoCad);
            Assert.True(rig.Window.CanStopWaiting);
            Assert.Equal(PickTowerDoorRules.WaitingText, rig.Window.WaitingText);
            Assert.True(rig.Page.IsWaiting);
            Assert.False(rig.Page.CanInsert);
            Assert.Equal(PickTowerDoorRules.WaitingText, rig.Page.InsertReason);

            // What the user types now does not reach the request.
            rig.Page.FrontsText = "3";
            Assert.Equal(20, request.Section.Fronts);

            rig.Door.Start(request.RequestId);
            Assert.Equal(PickTowerDoorRules.TakenText, rig.Window.WaitingText);
            Assert.Equal(PickTowerDoorRules.TakenText, rig.Page.InsertReason);
            rig.Window.StopWaiting(); // AutoCAD asks the point: the window keeps waiting and says it
            Assert.True(rig.Window.IsWaitingForAutoCad);
            Assert.Equal(PickTowerDoorRules.TakenText, rig.Window.ActionMessage);
            Assert.Empty(rig.Door.Abandoned);

            // I-79 Lote 4: the answer names the rack the tower is now.
            rig.Door.Answered(PickTowerDoorRules.Inserted(request.RequestId, new[] { "RACKCAD_TORRE_Torre_1" },
                PickTowerDoorRules.ReportOf(request.Sheet, new[] { "RACKCAD_TORRE_Torre_1" }, true, null, "Torre 1"), unitsWarned: true, rackName: "Torre 1"));

            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.False(rig.Page.IsWaiting);
            Assert.StartsWith("AutoCAD insertó la torre «Torre 1» como el bloque «RACKCAD_TORRE_Torre_1». " + PickTowerDoorRules.SavedText, rig.Page.StatusText);
            Assert.False(rig.Page.StatusFailed);
            Assert.Equal("RackCad: torre 'Torre 1' insertada como bloque 'RACKCAD_TORRE_Torre_1'. 900 posiciones.", rig.Page.ReportText);
            Assert.True(rig.Page.HasUnitsNotice);
            Assert.Equal(PickTowerDoorRules.UnitsText, rig.Page.UnitsText);
            Assert.True(rig.Page.CanInsert);
        }

        [Fact]
        public void OnlyTheAnswerOfItsRequestCountsAndACancelledPointIsSaid()
        {
            var rig = new Rig();
            rig.Open();
            rig.Page.Insert();
            var request = Assert.Single(rig.Door.Inserts);

            rig.Door.Answered(PickTowerDoorRules.Cancelled(request.RequestId + 99, null, false));
            Assert.True(rig.Page.IsWaiting);

            rig.Door.Answered(PickTowerDoorRules.Cancelled(request.RequestId, null, false));
            Assert.False(rig.Page.IsWaiting);
            Assert.Equal(PickTowerDoorRules.CancelledText, rig.Page.StatusText);
            Assert.False(rig.Page.StatusFailed);

            rig.Page.Insert();
            var second = rig.Door.Inserts[1];
            rig.Door.Answered(PickTowerDoorRules.Failed(second.RequestId, "sin capa.", null, false));
            Assert.True(rig.Page.StatusFailed);
            Assert.Equal("No se pudo dibujar la torre: sin capa. El dibujo no cambió.", rig.Page.StatusText);
        }

        [Fact]
        public void DejarDeEsperarBeforeAutoCadTakesItAbandonsTheRequest()
        {
            var rig = new Rig();
            rig.Open();
            rig.Page.Insert();
            var request = Assert.Single(rig.Door.Inserts);

            rig.Window.StopWaiting();

            Assert.Equal(new[] { request.RequestId }, rig.Door.Abandoned);
            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.False(rig.Page.IsWaiting);
            Assert.Equal(PickTowerDoorRules.StoppedText, rig.Page.StatusText);
            Assert.True(rig.Page.CanInsert);
        }

        [Fact]
        public void AClosedDrawingDropsTheInsertionThatWaited()
        {
            var rig = new Rig();
            rig.Open();
            rig.Page.Insert();
            var id = rig.Door.Inserts.Single().RequestId;

            rig.Summary.Dead.Add(Session);
            rig.Present(session: 8);

            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.False(rig.Page.IsWaiting);
            Assert.Contains(id, rig.Door.Abandoned);
            Assert.Equal(PickTowerDoorRules.DrawingClosedText, rig.Page.StatusText);
            Assert.True(rig.Page.CanInsert);
        }

        [Fact]
        public void AnAnswerDuringTheCallReachesThePage()
        {
            var rig = new Rig();
            rig.Open();
            rig.Door.DuringTheCall = request =>
            {
                rig.Door.Start(request.RequestId);
                rig.Door.Answered(PickTowerDoorRules.Inserted(request.RequestId, new[] { "RACKCAD_TORRE_Torre_1" }, "RackCad: torre insertada", false));
            };

            rig.Page.Insert();

            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.False(rig.Page.IsWaiting);
            Assert.StartsWith("AutoCAD insertó la torre como el bloque «RACKCAD_TORRE_Torre_1».", rig.Page.StatusText);
            Assert.True(rig.Page.CanInsert);
        }

        [Fact]
        public void AnotherRequestOfTheWindowSwitchesInsertarOff()
        {
            var rig = new Rig();
            rig.Open();

            // «Editar aquí» of a Dinámico: the window waits for that request.
            rig.Window.OpenRack("DIN-1");
            rig.Window.EditDynamicHere();
            Assert.Single(rig.Door.DesignReads);
            Assert.False(rig.Page.CanInsert);
            Assert.Equal(PickTowerPageViewModel.OtherRequestText, rig.Page.InsertReason);
            rig.Page.Insert();
            Assert.Empty(rig.Door.Inserts);

            rig.Window.StopWaiting();
            Assert.True(rig.Page.CanInsert);
        }

        [Fact]
        public void ARefusalOfTheDoorIsSaidAndNothingWaits()
        {
            var rig = new Rig();
            rig.Open();
            rig.Door.Answer = RackCadClassicResult.Without(RackCadClassicStatus.Busy, "hay una orden en curso.");

            rig.Page.Insert();

            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.False(rig.Page.IsWaiting);
            Assert.True(rig.Page.StatusFailed);
            Assert.True(rig.Page.HasStatus);
        }

        [Fact]
        public void WithoutADoorOrADrawingThePageCountsButDoesNotInsert()
        {
            var noDoor = new Rig(withDoor: false);
            Assert.True(noDoor.Page.HasSchematic);
            Assert.False(noDoor.Page.CanInsert);
            Assert.Equal(PickTowerPageViewModel.NoDoorText, noDoor.Page.InsertReason);

            var rig = new Rig();
            rig.Host.Snapshot = WorkspacePanelFixtures.NoDocument();
            rig.Window.Refresh();
            Assert.False(rig.Page.CanInsert);
            Assert.Equal(PickTowerPageViewModel.NoDrawingText, rig.Page.InsertReason);
        }

        // ------------------------------------------------------------------ the view (WPF in STA, no window shown)

        private static IEnumerable<T> Descendants<T>(DependencyObject root)
            where T : DependencyObject
        {
            var count = VisualTreeHelper.GetChildrenCount(root);
            for (var i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is T match) yield return match;
                foreach (var nested in Descendants<T>(child)) yield return nested;
            }
        }

        private static void Lay(FrameworkElement view, double width = 1100)
        {
            view.Measure(new Size(width, 1600));
            view.Arrange(new Rect(0, 0, width, 1600));
            view.UpdateLayout();
        }

        private static void Click(ButtonBase button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

        // The preview draws every curve and every text of the schematic; the curves go in a path per look of line (four at most), so the
        // elements of the canvas do not grow with the curves (review of Lote 2).
        private static void PreviewDraws(PickTowerPageView page, PickTowerSchematic schematic)
        {
            // Lote 3: the pieces of the structure with their provisional geometry, on top of the curves of the schematic.
            Assert.Equal(schematic.PiecesOrEmpty.Count, page.PreviewPieceCount);
            var pieceCurves = schematic.PiecesOrEmpty.Sum(p => PickTowerProvisionalBlocks.CurvesOf(p.Kind, p.Width, p.Height).Count(c => c.Points.Count > 0));
            Assert.Equal(schematic.Curves.Count(c => c.Points.Count > 0) + pieceCurves, page.PreviewCurveCount);
            Assert.Equal(schematic.Texts.Count, page.PreviewTextCount);
            Assert.InRange(page.PreviewPathCount, 1, 4);
            Assert.Equal(page.PreviewPathCount + schematic.Texts.Count, page.PreviewShapeCount);
        }

        [Fact]
        public void TheCardOpensTheViewOfThePageWithItsRowsItsCountAndItsPreview()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                rig.Window.ShowPage(RackCadWindowPage.Nuevo);
                Lay(view);

                var card = Descendants<Button>(view.NewSystemList).Single(b => b.DataContext is RackCadNewSystemCard c && c.Action == RackCadClassicAction.PickTower);
                Click(card);
                Lay(view);

                Assert.Empty(rig.Classic.Runs);
                Assert.Equal(Visibility.Visible, view.PickTowerPage.Visibility);
                var page = Assert.IsType<PickTowerPageView>(view.PickTowerPage.Content);
                Assert.Equal("Página Torre de picking", AutomationProperties.GetName(page));

                // Four rows, each with its two lists of the four types.
                var combos = Descendants<ComboBox>(page.TowerLevelsList).ToList();
                Assert.Equal(8, combos.Count);
                Assert.All(combos, c => Assert.Equal(new[] { "—", "Dinámico", "Push Back", "Célula de picking" }, c.Items.Cast<PickTowerLaneTypeOption>().Select(o => o.Label).ToArray()));

                // The count and the preview: every curve and text of the schematic, the curves in a path per look of line.
                Assert.Equal(4, page.TowerCountList.Items.Count);
                PreviewDraws(page, rig.Page.Schematic!);
                Assert.Equal(PickTowerStructure.Of(rig.Page.Section!).Pieces.Count, page.PreviewPieceCount); // the lateral draws its structure

                // Lote 3: the two depths of the headers, typed in their boxes.
                page.TowerHeaderDepthBox.Text = "80";
                page.TowerBeamHeaderDepthBox.Text = "40";
                Lay(view);
                Assert.Equal((80.0, 40.0), (rig.Page.Section!.HeaderDepth, rig.Page.Section.BeamHeaderDepth));
                PreviewDraws(page, rig.Page.Schematic!);
                page.TowerHeaderDepthBox.Text = "50";
                page.TowerBeamHeaderDepthBox.Text = "42";
                Lay(view);
                Assert.Equal(Visibility.Visible, page.TowerPreviewPanel.Visibility);
                Assert.True(page.TowerInsertButton.IsEnabled);

                // «Agregar nivel» and «Quitar» of a row.
                Click(page.TowerAddLevelButton);
                Lay(view);
                Assert.Equal(5, rig.Page.Levels.Count);
                var remove = Descendants<Button>(page.TowerLevelsList).Where(b => (string)b.Content == "Quitar").ToList();
                Assert.Equal(5, remove.Count);
                Click(remove[4]);
                Lay(view);
                Assert.Equal(4, rig.Page.Levels.Count);

                // An error hides the preview and switches the button off.
                rig.Page.LoadHeightText = "x";
                Lay(view);
                Assert.Equal(0, page.PreviewShapeCount);
                Assert.Equal(Visibility.Collapsed, page.TowerPreviewPanel.Visibility);
                Assert.Equal(Visibility.Visible, page.TowerErrorsPanel.Visibility);
                Assert.False(page.TowerInsertButton.IsEnabled);

                Click(page.TowerExampleButton);
                Lay(view);
                Assert.True(page.TowerInsertButton.IsEnabled);

                Click(page.TowerInsertButton);
                Assert.Single(rig.Door.Inserts);

                Click(page.TowerCrumbNuevoButton);
                Assert.True(rig.Window.IsNuevoPage);
                Assert.Equal(Visibility.Collapsed, view.PickTowerPage.Visibility);
            });
        }

        [Fact]
        public void ThePageWrapsItsTextsToTheWindowAndOnlyTheTableScrollsSideways()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                rig.Window.OpenPickTowerPage();
                Lay(view, 700);
                var page = (PickTowerPageView)view.PickTowerPage.Content;

                // Review of I-79 L01 (finding 1): the page gets the width of the window, so its long texts wrap instead of running off.
                Assert.Equal(ScrollBarVisibility.Disabled, page.TowerPageScroll.HorizontalScrollBarVisibility);
                Assert.True(page.TowerIntroText.ActualWidth <= page.TowerPageScroll.ViewportWidth, page.TowerIntroText.ActualWidth + " > " + page.TowerPageScroll.ViewportWidth);
                Assert.True(page.TowerIntroText.ActualHeight > 2 * page.TowerIntroText.FontSize, "the intro did not wrap");

                // The table of levels, which cannot shrink, scrolls sideways on its own.
                Assert.True(page.TowerLevelsScroll.ExtentWidth > page.TowerLevelsScroll.ViewportWidth,
                    page.TowerLevelsScroll.ExtentWidth + " <= " + page.TowerLevelsScroll.ViewportWidth);
            });
        }

        [Fact]
        public void TheListOfThePreviewDrawsTheViewChosenAndTheBoxesChooseTheViews()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                rig.Window.OpenPickTowerPage();
                Lay(view);
                var page = (PickTowerPageView)view.PickTowerPage.Content;

                Assert.Equal(9, page.TowerPreviewViewBox.Items.Count);
                Assert.Equal(PickTowerViewOption.Lateral, page.TowerPreviewViewBox.SelectedItem);
                page.TowerPreviewViewBox.SelectedItem = page.TowerPreviewViewBox.Items.Cast<PickTowerViewOption>().Single(o => o.Caption == "Tabla de posiciones");
                Lay(view);
                Assert.Equal(PickTowerViewKind.Table, rig.Page.Schematic!.View);
                PreviewDraws(page, rig.Page.Schematic);

                // A level added: the list grows and keeps the choice; a lane type chosen in a row keeps it too.
                Click(page.TowerAddLevelButton);
                Lay(view);
                Assert.Equal(10, page.TowerPreviewViewBox.Items.Count);
                Assert.Equal("Tabla de posiciones", ((PickTowerViewOption)page.TowerPreviewViewBox.SelectedItem).Caption);
                var lane = Descendants<ComboBox>(page.TowerLevelsList).Last();
                lane.SelectedItem = lane.Items.Cast<PickTowerLaneTypeOption>().Single(o => o.Type == PickTowerLaneType.Dynamic);
                Lay(view);
                Assert.Equal("Tabla de posiciones", ((PickTowerViewOption)page.TowerPreviewViewBox.SelectedItem).Caption);
                PreviewDraws(page, rig.Page.Schematic!);

                // Review of Lote 2: the plan of the last level shown, then that level removed with its «Quitar»: the list loses it and the
                // preview falls back to the lateral, in the real list too.
                page.TowerPreviewViewBox.SelectedItem = page.TowerPreviewViewBox.Items.Cast<PickTowerViewOption>().Single(o => o.Caption == "Planta del nivel 5");
                Lay(view);
                Assert.Equal(PickTowerViewKind.Plan, rig.Page.Schematic!.View);
                Click(Descendants<Button>(page.TowerLevelsList).Where(b => (string)b.Content == "Quitar").Last());
                Lay(view);
                Assert.Equal(9, page.TowerPreviewViewBox.Items.Count);
                Assert.Equal(PickTowerViewOption.Lateral, page.TowerPreviewViewBox.SelectedItem);
                Assert.Equal(PickTowerViewKind.Lateral, rig.Page.Schematic!.View);
                PreviewDraws(page, rig.Page.Schematic);

                // A long tower: a face of many fronts still takes a few paths, not a shape per curve.
                rig.Page.FrontsText = "400";
                Lay(view);
                page.TowerPreviewViewBox.SelectedItem = page.TowerPreviewViewBox.Items.Cast<PickTowerViewOption>().Single(o => o.View == PickTowerViewKind.LeftFace);
                Lay(view);
                Assert.True(rig.Page.Schematic!.Curves.Count > 1000, rig.Page.Schematic.Curves.Count.ToString());
                PreviewDraws(page, rig.Page.Schematic);
                rig.Page.FrontsText = "20";
                Lay(view);

                // Lote 3: the table of pieces in the preview, a table: no piece of its own.
                page.TowerPreviewViewBox.SelectedItem = page.TowerPreviewViewBox.Items.Cast<PickTowerViewOption>().Single(o => o.Caption == "Piezas de la estructura");
                Lay(view);
                Assert.Equal(PickTowerViewKind.Pieces, rig.Page.Schematic!.View);
                Assert.Equal(0, page.PreviewPieceCount);
                PreviewDraws(page, rig.Page.Schematic);

                // The boxes of «Vistas a insertar».
                Assert.True(page.TowerIncludePlans.IsChecked);
                page.TowerIncludePlans.IsChecked = false;
                Assert.False(rig.Page.IncludePlans);
                Assert.True(page.TowerIncludePieces.IsChecked);
                foreach (var box in new[] { page.TowerIncludeLateral, page.TowerIncludeFaces, page.TowerIncludeTable, page.TowerIncludePieces }) box.IsChecked = false;
                Lay(view);
                Assert.False(page.TowerInsertButton.IsEnabled);
                Assert.Equal(PickTowerDoorRules.NoViewsText, page.TowerInsertReasonText.Text);
            });
        }

        [Fact]
        public void TheNamesOfThePageDoNotRepeatTheOnesOfTheWindow()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                rig.Window.ShowPage(RackCadWindowPage.Nuevo);
                Lay(view);
                rig.Window.OpenPickTowerPage();
                Lay(view);
                var page = (PickTowerPageView)view.PickTowerPage.Content;

                var pageElements = new[] { (FrameworkElement)page }.Concat(Descendants<FrameworkElement>(page)).ToList();
                var named = pageElements.Select(AutomationProperties.GetName).Where(n => !string.IsNullOrEmpty(n)).ToList();
                // Each row names its controls by its level, so no name repeats inside the page either.
                Assert.Contains("Quitar el nivel N2", named);
                Assert.Contains("Carril de la derecha del nivel N4", named);
                Assert.Equal(named.Count, named.Distinct(StringComparer.Ordinal).Count());
                var outside = Descendants<FrameworkElement>(view).Except(pageElements)
                    .Select(AutomationProperties.GetName).Where(n => !string.IsNullOrEmpty(n)).ToHashSet(StringComparer.Ordinal);
                Assert.Contains("Torre de picking", outside); // the card of «Nuevo»
                Assert.DoesNotContain(named, outside.Contains);
            });
        }
        // ------------------------------------------------------------------ Lote 5: a tower of the drawing in the page

        private static PickTowerSection Tower3 => PickTowerExample.Create() with { Name = "Torre 3" };

        // «Editar aquí» of TOR-1 and its read answered: the tower opened in the page.
        private static RackDoorRequest OpenTower(Rig rig)
        {
            rig.Window.OpenRack("TOR-1");
            rig.Window.EditPickTowerHere();
            var read = rig.Door.TowerReads.Last();
            rig.Door.ReadTower(new PickTowerDesignRead(read.RequestId, "TOR-1", true, "Torre 3", Tower3, null));
            return read;
        }

        [Fact]
        public void ATowerOffersEditHereAndOnlyTheAnswerToItsReadOpensItInThePage()
        {
            var rig = new Rig();
            rig.Window.OpenRack("TOR-1");
            Assert.True(rig.Window.IsPickTowerRack);
            Assert.True(rig.Window.ShowPickTowerOffer);
            Assert.False(rig.Window.ShowCamaOffer);

            rig.Window.EditPickTowerHere();
            var read = Assert.Single(rig.Door.TowerReads);
            Assert.Equal(("TOR-1", Session), (read.RackId, read.Session));
            Assert.True(rig.Window.IsWaitingForAutoCad);
            Assert.Equal(PickTowerEditRules.ReadingText, rig.Window.WaitingText);

            // Another number, or an insertion answer with this number, is not for this read.
            rig.Door.ReadTower(new PickTowerDesignRead(read.RequestId + 9, "TOR-1", true, "Torre 3", Tower3, null));
            rig.Door.Answered(PickTowerDoorRules.Inserted(read.RequestId, new[] { "X" }, null, false, "Torre 9"));
            Assert.False(rig.Page.IsEditingTower);
            Assert.True(rig.Window.IsWaitingForAutoCad);

            rig.Door.ReadTower(new PickTowerDesignRead(read.RequestId, "TOR-1", true, "Torre 3", Tower3, null));

            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.True(rig.Window.IsPickTowerPage);
            Assert.True(rig.Page.IsEditingTower);
            Assert.Equal(("TOR-1", "Torre 3", "Torre 3", false), (rig.Page.OpenedRackId, rig.Page.OpenedName, rig.Page.NameText, rig.Page.IsDirty));
            Assert.Equal(PickTowerEditRules.EditingText("Torre 3"), rig.Page.EditingText);
            Assert.True(rig.Page.CanUpdate);
            Assert.True(rig.Page.CanInsert);
        }

        [Fact]
        public void AReadRefusedSaysWhyAndOpensNothing()
        {
            var rig = new Rig();
            rig.Window.OpenRack("TOR-1");
            rig.Window.EditPickTowerHere();
            var read = rig.Door.TowerReads.Single();

            rig.Door.ReadTower(PickTowerDesignRead.Refused(read.RequestId, "TOR-1", "Torre 3", PickTowerEditRules.DivergentText("Torre 3")));

            Assert.False(rig.Page.IsEditingTower);
            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.Equal((PickTowerEditRules.DivergentText("Torre 3"), true), (rig.Window.ActionMessage, rig.Window.ActionFailed));
        }

        [Fact]
        public void UpdateSendsTheSectionOfThePageForTheTowerOpenedAndItsAnswerWritesThePage()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Page.FrontsText = "12";
            Assert.True(rig.Page.IsDirty);

            rig.Page.UpdateTower();

            var update = Assert.Single(rig.Door.Updates);
            Assert.Equal(("TOR-1", Session, 12), (update.RackId, update.Session, update.Section.Fronts));
            Assert.Same(rig.Page.Section, update.Section);
            Assert.True(rig.Page.IsWaiting);
            Assert.False(rig.Page.CanUpdate);
            Assert.False(rig.Page.CanInsert);
            Assert.Equal(PickTowerEditRules.UpdateWaitingText, rig.Window.WaitingText);

            // AutoCAD took it: «Dejar de esperar» does not let it go.
            rig.Door.Start(update.RequestId);
            Assert.Equal(PickTowerEditRules.UpdateTakenText, rig.Window.WaitingText);
            rig.Window.StopWaiting();
            Assert.True(rig.Window.IsWaitingForAutoCad);
            Assert.Empty(rig.Door.Abandoned);

            // An insertion answer with its number is not its answer.
            rig.Door.Answered(PickTowerDoorRules.Inserted(update.RequestId, new[] { "X" }, null, false, "Torre 9"));
            Assert.True(rig.Window.IsWaitingForAutoCad);

            rig.Door.UpdatedTower(new PickTowerUpdated(update.RequestId, "TOR-1", true, "AutoCAD volvió a dibujar la torre «Torre 3» en su lugar.", "Torre 3", 9, 0));

            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.False(rig.Page.IsDirty);
            Assert.True(rig.Page.IsEditingTower);
            Assert.Equal(("AutoCAD volvió a dibujar la torre «Torre 3» en su lugar.", false), (rig.Page.StatusText, rig.Page.StatusFailed));
            Assert.True(rig.Page.CanUpdate);
        }

        [Fact]
        public void AnUpdateWithTheNameInBlankShowsTheNameTheTowerKeptAndOneNotWrittenKeepsTheChanges()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Page.NameText = "";
            rig.Page.UpdateTower();
            var update = rig.Door.Updates.Single();
            rig.Door.UpdatedTower(new PickTowerUpdated(update.RequestId, "TOR-1", true, "ok", "Torre 3", 9, 0));
            Assert.Equal(("Torre 3", false), (rig.Page.NameText, rig.Page.IsDirty));

            rig.Page.FrontsText = "11";
            rig.Page.UpdateTower();
            var second = rig.Door.Updates.Last();
            rig.Door.UpdatedTower(new PickTowerUpdated(second.RequestId, "TOR-1", false, "No se escribió."));
            Assert.Equal((true, "No se escribió.", true, "11"), (rig.Page.IsDirty, rig.Page.StatusText, rig.Page.StatusFailed, rig.Page.FrontsText));
        }

        [Fact]
        public void AChangeTypedWhileAutoCadWritesStaysToWrite()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Page.FrontsText = "12";
            rig.Page.UpdateTower();
            var update = rig.Door.Updates.Single();
            rig.Page.FrontsText = "13";

            rig.Door.UpdatedTower(new PickTowerUpdated(update.RequestId, "TOR-1", true, "ok", "Torre 3", 9, 0));

            Assert.True(rig.Page.IsDirty);
            Assert.Equal("13", rig.Page.FrontsText);
        }

        [Fact]
        public void AnotherTowerDoesNotOpenOverChangesNotWritten()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Page.FrontsText = "12";

            rig.Window.OpenRack("TOR-2");
            rig.Window.EditPickTowerHere();

            Assert.Single(rig.Door.TowerReads);
            Assert.Equal((PickTowerEditRules.UnwrittenText("Torre 3"), true), (rig.Window.ActionMessage, rig.Window.ActionFailed));
            Assert.Equal("La página tiene cambios sin escribir de la torre «Torre 3»: escríbelos con «Actualizar en el dibujo» o descártalos con «Volver al ejemplo» antes de abrir otra.",
                rig.Window.ActionMessage);
            Assert.True(rig.Window.IsPickTowerPage);
            Assert.Equal("12", rig.Page.FrontsText);

            // A section typed and not inserted neither.
            var fresh = new Rig();
            fresh.Window.OpenPickTowerPage();
            fresh.Page.FrontsText = "7";
            fresh.Window.OpenRack("TOR-1");
            fresh.Window.EditPickTowerHere();
            Assert.Empty(fresh.Door.TowerReads);
            Assert.Equal(PickTowerPageViewModel.UnsavedNewText, fresh.Window.ActionMessage);

            // «Volver al ejemplo» lets it go: the tower opens.
            fresh.Page.ResetExample();
            fresh.Window.OpenRack("TOR-1");
            fresh.Window.EditPickTowerHere();
            Assert.Single(fresh.Door.TowerReads);
        }

        [Fact]
        public void InsertWithATowerOpenedInsertsAnotherOneWithTheAutomaticNameWhenThePageKeepsItsName()
        {
            var rig = new Rig();
            OpenTower(rig);

            rig.Page.Insert();
            var insert = rig.Door.Inserts.Single();
            Assert.Equal(string.Empty, insert.Section.Name);
            Assert.Null(PickTowerDoorRules.RefusalOf(insert));
            Assert.All(insert.Sheet.ViewsOrEmpty, v => Assert.Same(insert.Section, v.Schematic.Section));
            rig.Door.Answered(PickTowerDoorRules.Inserted(insert.RequestId, new[] { "X" }, null, false, "Torre 4"));
            Assert.True(rig.Page.IsEditingTower); // still the tower opened

            rig.Page.NameText = "Torre norte";
            rig.Page.Insert();
            Assert.Equal("Torre norte", rig.Door.Inserts.Last().Section.Name);
        }

        [Fact]
        public void LettingTheTowerGoKeepsTheSectionAndUpdateGoesAway()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Page.FrontsText = "12";

            rig.Page.StopEditing();

            Assert.False(rig.Page.IsEditingTower);
            Assert.False(rig.Page.CanUpdate);
            Assert.Equal(string.Empty, rig.Page.UpdateReason);
            Assert.Equal("12", rig.Page.FrontsText);

            // Review of Lote 5: its changes are still not written: another tower does not open over them.
            Assert.True(rig.Page.IsDirty);
            rig.Window.OpenRack("TOR-2");
            rig.Window.EditPickTowerHere();
            Assert.Single(rig.Door.TowerReads);
            Assert.Equal(PickTowerPageViewModel.UnsavedNewText, rig.Window.ActionMessage);
        }

        [Fact]
        public void WhatIsTypedWhileAReadWaitsIsNotLostAndTheTowerDoesNotOpenOverIt()
        {
            var rig = new Rig();
            rig.Window.OpenRack("TOR-1");
            rig.Window.EditPickTowerHere();
            var read = rig.Door.TowerReads.Single();
            rig.Page.FrontsText = "7";

            rig.Door.ReadTower(new PickTowerDesignRead(read.RequestId, "TOR-1", true, "Torre 3", Tower3, null));

            Assert.False(rig.Page.IsEditingTower);
            Assert.Equal(("7", true), (rig.Page.FrontsText, rig.Page.IsDirty));
            Assert.Equal((PickTowerEditRules.ChangedWhileReadingText, true), (rig.Page.StatusText, rig.Page.StatusFailed));
        }

        [Fact]
        public void WhatIsTypedWhileAnInsertionWaitsStaysNotWritten()
        {
            var rig = new Rig();
            rig.Window.OpenPickTowerPage();
            rig.Page.FrontsText = "9";
            rig.Page.Insert();
            var insert = rig.Door.Inserts.Single();
            rig.Page.FrontsText = "10";

            rig.Door.Answered(PickTowerDoorRules.Inserted(insert.RequestId, new[] { "X" }, null, false, "Torre 5"));

            Assert.True(rig.Page.IsDirty);

            // Without a change while it waited, the section inserted is written.
            rig.Page.Insert();
            rig.Door.Answered(PickTowerDoorRules.Inserted(rig.Door.Inserts.Last().RequestId, new[] { "X" }, null, false, "Torre 6"));
            Assert.False(rig.Page.IsDirty);
        }

        [Fact]
        public void TheExampleAndLettingGoAreOffWhileARequestWaits()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Page.FrontsText = "12";
            Assert.True(rig.Page.CanLetGo);
            rig.Page.UpdateTower();
            Assert.False(rig.Page.CanLetGo);

            rig.Page.ResetExample();
            rig.Page.StopEditing();

            Assert.Equal("12", rig.Page.FrontsText);
            Assert.True(rig.Page.IsEditingTower);
            rig.Door.UpdatedTower(new PickTowerUpdated(rig.Door.Updates.Single().RequestId, "TOR-1", true, "ok", "Torre 3", 9, 0));
            Assert.True(rig.Page.CanLetGo);
            Assert.False(rig.Page.IsDirty);
        }

        [Fact]
        public void ARefusedReadOfTheTowerOpenedAsGoneLetsItGoAndRackEditarSaysWhatThisReadDid()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Door.DuringTheRead = read => rig.Door.ReadTower(PickTowerDesignRead.Refused(read.RequestId, "TOR-1", "Torre 3", PickTowerEditRules.GoneText));

            var ask = rig.Door.RackEditar("TOR-1");

            Assert.False(rig.Page.IsEditingTower);
            Assert.False(rig.Page.CanUpdate);
            Assert.Equal("RackCad: la torre en «Torre de picking» de la ventana RackCad: " + PickTowerEditRules.GoneText, RackCadShortcutRules.CommandLineText(ask));

            // A refusal that is not «gone» (the views do not coincide) keeps it opened: «Actualizar» says why itself.
            var other = new Rig();
            OpenTower(other);
            other.Door.DuringTheRead = read => other.Door.ReadTower(PickTowerDesignRead.Refused(read.RequestId, "TOR-1", "Torre 3", PickTowerEditRules.DivergentText("Torre 3")));
            var divergent = other.Door.RackEditar("TOR-1");
            Assert.True(other.Page.IsEditingTower);
            Assert.EndsWith(PickTowerEditRules.DivergentText("Torre 3"), RackCadShortcutRules.CommandLineText(divergent), StringComparison.Ordinal);
        }

        [Fact]
        public void TheTowerOpenedWithChangesIsShownAndNotReadAgain()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Page.FrontsText = "12";
            rig.Window.ShowPage(RackCadWindowPage.Bom);

            var ask = rig.Door.RackEditar("TOR-1");

            Assert.Single(rig.Door.TowerReads);
            Assert.True(rig.Window.IsPickTowerPage);
            Assert.Equal("RackCad: la torre en «Torre de picking» de la ventana RackCad: " + PickTowerEditRules.AlreadyOpenText("Torre 3"), RackCadShortcutRules.CommandLineText(ask));
            Assert.Equal("12", rig.Page.FrontsText);

            rig.Window.OpenRack("TOR-1");
            rig.Window.EditPickTowerHere();
            Assert.Single(rig.Door.TowerReads);
            Assert.Equal((PickTowerEditRules.AlreadyOpenText("Torre 3"), false), (rig.Window.ActionMessage, rig.Window.ActionFailed));
        }

        [Fact]
        public void RackPropiedadesOnATowerSaysWhereItIsEdited()
        {
            var rig = new Rig();

            var ask = rig.Door.Ask(RackCadShortcutTarget.RackProperties, "TOR-1");

            Assert.Equal(PickTowerEditRules.NoPropertiesText, ask.Said);
            Assert.Empty(rig.Door.TowerReads);
        }

        [Fact]
        public void UpdateWaitsForTheDrawingOfTheTowerAndItsClosingLetsItGo()
        {
            var rig = new Rig();
            OpenTower(rig);

            rig.Present(8);
            Assert.False(rig.Page.CanUpdate);
            Assert.Equal(PickTowerEditRules.OtherDrawingOfText("Torre 3"), rig.Page.UpdateReason);
            rig.Present(7);
            Assert.True(rig.Page.CanUpdate);

            rig.Summary.Dead.Add(Session);
            rig.Present(8);
            Assert.False(rig.Page.IsEditingTower);
        }

        [Fact]
        public void StopWaitingForAReadSaysTheTowerDidNotOpen()
        {
            var rig = new Rig();
            rig.Window.OpenRack("TOR-1");
            rig.Window.EditPickTowerHere();
            var read = rig.Door.TowerReads.Single();

            rig.Window.StopWaiting();

            Assert.Equal(new[] { read.RequestId }, rig.Door.Abandoned);
            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.Equal("Se dejó de esperar a AutoCAD: la torre no se abrió.", rig.Window.ActionMessage);
            Assert.False(rig.Page.IsEditingTower);
        }

        [Fact]
        public void RackEditarOnATowerOpensItInThePageInsideTheCommand()
        {
            var rig = new Rig();
            rig.Window.ShowPage(RackCadWindowPage.Bom);
            rig.Door.DuringTheRead = read => rig.Door.ReadTower(new PickTowerDesignRead(read.RequestId, "TOR-1", true, "Torre 3", Tower3, null));

            var ask = rig.Door.RackEditar("TOR-1");

            Assert.True(ask.Taken);
            Assert.True(rig.Window.IsPickTowerPage);
            Assert.True(rig.Page.IsEditingTower);
            Assert.Equal("RackCad: la torre en «Torre de picking» de la ventana RackCad: se abrió la torre «Torre 3».", RackCadShortcutRules.CommandLineText(ask));

            // A tower that does not open says why, in the command line.
            var other = new Rig();
            other.Door.DuringTheRead = read => other.Door.ReadTower(PickTowerDesignRead.Refused(read.RequestId, "TOR-1", "Torre 3", PickTowerEditRules.GoneText));
            var refused = other.Door.RackEditar("TOR-1");
            Assert.Equal("RackCad: la torre en «Torre de picking» de la ventana RackCad: " + PickTowerEditRules.GoneText, RackCadShortcutRules.CommandLineText(refused));
            Assert.False(other.Page.IsEditingTower);
        }

        [Fact]
        public void TheOfferAndTheBandOfThePageShowWhatTheyDo()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                rig.Window.OpenRack("TOR-1");
                Lay(view);
                Assert.Equal(Visibility.Visible, view.PickTowerOfferPanel.Visibility);
                var offer = Descendants<Button>(view.PickTowerOfferPanel).Single(b => b.Name == "EditPickTowerHereButton");
                offer.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                var read = rig.Door.TowerReads.Single();
                rig.Door.ReadTower(new PickTowerDesignRead(read.RequestId, "TOR-1", true, "Torre 3", Tower3, null));
                Lay(view);

                var page = (PickTowerPageView)view.PickTowerPage.Content;
                Assert.Equal(Visibility.Visible, page.TowerEditingPanel.Visibility);
                Assert.Equal(PickTowerEditRules.EditingText("Torre 3"), page.TowerEditingText.Text);
                Assert.Equal(Visibility.Visible, page.TowerUpdateRow.Visibility);
                Assert.True(page.TowerUpdateButton.IsEnabled);

                page.TowerUpdateButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Single(rig.Door.Updates);
                rig.Door.UpdatedTower(new PickTowerUpdated(rig.Door.Updates[0].RequestId, "TOR-1", true, "ok", "Torre 3", 9, 0));
                Lay(view);

                page.TowerStopEditingButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Lay(view);
                Assert.Equal(Visibility.Collapsed, page.TowerEditingPanel.Visibility);
                Assert.Equal(Visibility.Collapsed, page.TowerUpdateRow.Visibility);
            });
        }
    }
}
