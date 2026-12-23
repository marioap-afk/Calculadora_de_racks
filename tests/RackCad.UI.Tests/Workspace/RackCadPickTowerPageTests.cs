#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-79 (Lote 1; Lote 7, front by front): «Nuevo › Torre de picking» of the RackCad window: the card and RACKTORRE open the page; the page
    /// edits a tower with its boxes, its matrix of fronts by levels and «Avanzado», says what is wrong, counts the positions and previews the
    /// views; «Insertar en el dibujo…» is a request of the door with the rules of «Perfil estructural» (RACKTORREINSERTAR). Lote 8 (ADR-0079): its
    /// head is the one of the editors of the other systems; its variables and templates are in <see cref="RackCadPickTowerLinksTests"/>.
    /// </summary>
    public partial class RackCadPickTowerPageTests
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

        private static readonly Lazy<RackCatalog> LoadedCatalog = new(UiSupport.LoadCatalogSafe);

        private static RackCatalog SharedCatalog() => LoadedCatalog.Value;

        private sealed class Rig
        {
            public Rig(bool withDoor = true, Func<RackCatalog>? catalog = null)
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
                Panel = new WorkspacePanelViewModel(Host, _ => { }, new WorkspaceNavigationPortDouble(), Summary, Pilot);
                Window = new RackCadWindowViewModel(Panel, Classic, new SettingsDouble(), withDoor ? Door : null, catalog ?? SharedCatalog);
                Window.Refresh();
            }

            public WorkspacePortDouble Host { get; }

            public WorkspaceBrowserSummaryPortDouble Summary { get; }

            public WorkspacePilotEditPortDouble Pilot { get; } = new(); // Lote 15 (review): a draft that asks before its tab closes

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

        // ------------------------------------------------------------------ the tower (Lote 7: front by front)

        [Fact]
        public void ThePageStartsWithTheExampleCountedAndDrawn()
        {
            var rig = new Rig();
            var page = rig.Page;

            Assert.Equal("Torre 1", page.NameText);
            // Lote 15: the length of the beams is the one its pallet asks for, so its box is empty and shows it.
            Assert.Equal(new[] { "34", "48", "40", "38", "48" },
                new[] { page.FrontCount, page.FrontWidth, page.PalletFront, page.PalletDepth, page.PalletHeight }.Select(f => f.Text.Length > 0 ? f.Text : f.Placeholder).ToArray());
            Assert.Equal(string.Empty, page.FrontWidth.Text);
            Assert.Equal(new[] { "3", "3", "40", "40", "292", "86.6", "21", "18", "48" },
                new[] { page.HeadersA, page.HeadersB, page.HeaderDepth, page.SeparatorDepth, page.TunnelWidth, page.TunnelClear, page.TunnelBeam, page.CrossTunnelBeam, page.UpperHeaderDepth }
                    .Select(f => f.Text).ToArray());
            // Lote 8: a measure says the unit it is typed in, and its meters aside; a count has neither.
            Assert.Equal(("in", "7.42 m", string.Empty, string.Empty), (page.TunnelWidth.Unit, page.TunnelWidth.MetersText, page.FrontCount.Unit, page.FrontCount.MetersText));
            Assert.Equal(new[] { "Tipo de cabecera", "Poste", "Plantilla de cabecera" }, page.HeaderChoices.Select(o => o.Label).ToArray());
            Assert.Equal((nameof(FrameConstruction.StructuralBolted), "POSTE_CPS_4_X_6.7_TROQUEL_REDONDO", "calc", true, true),
                (page.HeaderChoices[0].SelectedValue, page.HeaderChoices[1].SelectedValue, page.HeaderChoices[2].SelectedValue, page.HasTunnel, page.DrawPallets));
            Assert.Equal(new[] { "Nivel 1", "Nivel 2", "Nivel 3" }, page.Levels.Select(l => l.Name).ToArray());
            Assert.Equal(new[] { "109", "189", "269" }, page.Levels.Select(l => l.Elevation.Text).ToArray());
            Assert.Equal(new[] { ("B", "9", "13"), ("B", "23", "27") }, page.Tunnels.Select(t => (t.Side.Value.ToString(), t.From.Text, t.To.Text)).ToArray());

            Assert.Same(page.Rack, page.Rack);
            Assert.True(page.IsValid);
            Assert.False(page.HasErrors);
            // Lote 13: the round troquel of its posts has its larguero with an angle, and its floors have entrepaños in every field: nothing to say.
            Assert.Empty(page.Warnings);
            Assert.Equal(7, page.CountLines.Count);
            Assert.Equal("Piso, lado A: Picking a piso, 22 frentes × 5 = 110.", page.CountLines[0]);
            Assert.Equal("Nivel 3, de A hacia B: Dinámico de lado a lado, 32 frentes × 18 = 576.", page.CountLines[6]);
            Assert.Equal("Total de la torre: 1,918 posiciones.", page.TotalText);
            Assert.Equal("Fondo total: 692\" (17.58 m).", page.TotalDepthText);
            Assert.Equal("Se dibuja un corte por cada grupo de frentes iguales, 5 en total: frentes 1, 2, 7, 9 y 10.", page.CutsText);

            // A new tower: nothing to update nor to discard yet.
            Assert.Equal(("Nueva, sin insertar", true, false, false, false), (page.StateText, page.IsNewTower, page.CanUpdate, page.CanDiscard, page.CanCopy));
            Assert.Equal(PickTowerPageViewModel.NotInsertedText, page.UpdateToolTip);

            // The first front with pallets is the one chosen, and its cut the one previewed.
            Assert.Equal("Frente 1, nivel 1, lado A", page.ChosenText);
            Assert.StartsWith("Corte del frente 1, igual en frentes 1, 3, 4, 6, 8", page.SectionCaption);
            Assert.Equal(new PickTowerViewKey(PickTowerViewKind.Section, 1), page.SectionView.Key);
            Assert.Equal(new PickTowerViewKey(PickTowerViewKind.Face, 0), page.OtherView.Key);
            Assert.False(page.HasPreviewProblem, page.PreviewProblem);
        }

        [Fact]
        public void ABoxThatIsNotANumberStopsTheCountAndThePreviewAndChangesNothing()
        {
            var rig = new Rig();
            var page = rig.Page;

            page.TunnelWidth.Text = "ancho";

            Assert.Equal(new[] { "Ancho del túnel: escribe una medida en pulgadas." }, page.Errors.ToArray());
            Assert.Null(page.Rack);
            Assert.Null(page.SectionView);
            Assert.Null(page.OtherView);
            Assert.False(page.HasCount);
            Assert.Equal((false, PickTowerPageViewModel.FixFirstText), (page.CanInsert, page.InsertReason));

            // Another change keeps what is wrong in its box, to correct it there.
            page.FrontCount.Text = "3.5";
            Assert.Equal(new[] { "Frentes: escribe un número entero de 1 a 200.", "Ancho del túnel: escribe una medida en pulgadas." }, page.Errors.ToArray());
            Assert.Equal(("ancho", 34), (page.TunnelWidth.Text, page.MatrixFronts));

            page.TunnelWidth.Text = "292\"";
            page.FrontCount.Text = "34";
            Assert.False(page.HasErrors);
            Assert.True(page.CanInsert);
            Assert.Equal(292, page.Rack!.TunnelWidth);
        }

        // The size of the tunnel is changed before the beds that go over it: the structure is seen meanwhile, and nothing can be inserted.
        [Fact]
        public void ABedThatDoesNotFitLeavesThePreviewAndStopsTheInsertion()
        {
            var page = new Rig().Page;
            var whole = page.SectionView!.Plan.Flatten().Instances;
            page.PreviewView = page.PreviewViews.Single(o => o.Key.Equals(new PickTowerViewKey(PickTowerViewKind.Section, 10)));
            int Of(HeaderBlockRole role) => page.SectionView!.Plan.Flatten().Instances.Count(piece => piece.Role == role);

            page.TunnelWidth.Text = "140";
            Assert.Equal((3, false, false, false), (page.Errors.Count, page.CanInsert, page.HasNoPreview, page.HasPreviewProblem));
            Assert.Equal("Corte del frente 1, sin las tarimas que no caben. Fondo total: 540\" (13.72 m).", page.SectionCaption);
            Assert.Equal((0, 10), (Of(HeaderBlockRole.Rail), Of(HeaderBlockRole.Pallet))); // the pallets of the floor stay
            Assert.True(Of(HeaderBlockRole.Post) > 0);
            Assert.Equal((10, 10), (page.PreviewView.Key.Number, page.OtherView!.Key.Number)); // and the choice too

            page.TunnelWidth.Text = "292";
            Assert.Equal((true, whole.Count), (page.CanInsert, page.SectionView!.Plan.Flatten().Instances.Count));
            Assert.StartsWith("Corte del frente 1, igual en frentes", page.SectionCaption);

            // What is wrong is the tower: nothing is shown.
            page.Height.Text = "100";
            Assert.Equal((true, false), (page.HasNoPreview, page.CanInsert));
            Assert.Null(page.SectionView);
            Assert.Equal("Corte del frente 1. Fondo total: 692\" (17.58 m).", page.SectionCaption);
        }

        [Fact]
        public void ARuleBrokenInALevelIsSaidUnderItsRowAndStopsTheInsertion()
        {
            var rig = new Rig();
            var page = rig.Page;

            page.Levels[1].Elevation.Text = "90";

            Assert.True(page.HasErrors);
            Assert.NotEqual(string.Empty, page.Levels[1].ErrorText);
            Assert.Contains(page.Levels[1].ErrorText, page.Errors);
            Assert.Equal(string.Empty, page.Levels[0].ErrorText);
            Assert.False(page.CanInsert);
            Assert.Null(page.SectionView);
            Assert.Equal("Total de la torre: 1,918 posiciones.", page.TotalText); // the count still follows what was typed

            page.Levels[1].Elevation.Text = "x";
            Assert.Equal(new[] { "Elevación del nivel 2: escribe una medida en pulgadas." }, page.Errors.ToArray());
            page.Levels[1].Elevation.Text = "180";
            Assert.True(page.CanInsert);
        }

        [Fact]
        public void TheMatrixWritesOnlyTheCellsChosen()
        {
            var rig = new Rig();
            var page = rig.Page;
            Assert.Equal((34, 4), (page.MatrixFronts, page.MatrixLevels));
            Assert.Equal(("PB 9", "→ 18", "P 5", "P 5", "7\npasillo"),
                (page.MatrixCell(1, 1).Text, page.MatrixCell(1, 3).Text, page.MatrixCell(1, 0).Text, page.MatrixCell(9, 0).Text, page.FrontHead(7)));
            Assert.Equal(PickTowerCellLook.Off, page.MatrixCell(7, 1).Look);

            // One cell of side A, then Ctrl on another front: two cells, and only they change.
            page.ChooseCell(3, 1, extend: false);
            page.ChooseCell(4, 1, extend: true);
            Assert.Equal(("2 celdas elegidas", "Frentes 3 y 4"), (page.ChosenText, page.ChosenFrontsText));
            Assert.Equal((PickTowerLoad.PushBack, "9"), (page.CellLoad.Value, page.Pallets.Text));
            page.Pallets.Text = "7";
            Assert.Equal(new[] { "PB 9", "PB 7", "PB 7", "PB 9" }, new[] { 2, 3, 4, 5 }.Select(front => page.MatrixCell(front, 1).Text).ToArray());
            page.SideMode = PickTowerSideMode.B;
            Assert.Equal("PB 9", page.MatrixCell(3, 1).Text);
            Assert.Equal((PickTowerSide.B, "9"), (page.Chosen[0].Side, page.Pallets.Text));

            // Both sides at once; where they differ the cell says the two.
            page.SideMode = PickTowerSideMode.Both;
            Assert.Equal("PB 7\nPB 9", page.MatrixCell(3, 1).Text);
            Assert.Equal((4, string.Empty), (page.Chosen.Count, page.Pallets.Text));
            page.CellLoad = page.Loads.Single(o => o.Value == PickTowerLoad.Dynamic);
            Assert.Equal((PickTowerBedKind.Dynamic, PickTowerBedKind.Dynamic), (page.Rack!.FrontAt(3).At(1).A.Kind, page.Rack.FrontAt(4).At(1).B.Kind));

            // «Dinámico de lado a lado» takes the two sides of the cell, and its way can be turned.
            page.ChooseCell(3, 2, extend: false);
            Assert.False(page.CanChooseDirection);
            page.CellLoad = page.Loads.Single(o => o.Value == PickTowerLoad.Through);
            Assert.True(page.CanChooseDirection);
            page.Direction = page.Directions.Single(o => o.Value);
            Assert.True(page.Rack!.FrontAt(3).At(2).Through.LoadedAtB);
            Assert.StartsWith("← ", page.MatrixCell(3, 2).Text);
            // Lote 13: it was «Cama corrida»; the Owner says it is a Dinámico.
            Assert.Equal("Dinámico de lado a lado", page.Loads.Single(o => o.Value == PickTowerLoad.Through).Label);
            Assert.Contains("Dinámico de lado a lado, de B hacia A, ", page.MatrixCell(3, 2).Name, StringComparison.Ordinal);

            // A level whole: the crossing bed does not go on the floor, and the page says it.
            page.ChooseFront(5, extend: false);
            Assert.False(page.HasChosenNote);
            page.CellLoad = page.Loads.Single(o => o.Value == PickTowerLoad.Through);
            Assert.Equal("El dinámico de lado a lado va en los niveles de arriba: el piso quedó como estaba.", page.ChosenNote);
            page.ChooseCell(5, 0, extend: false);
            Assert.False(page.Loads.Single(o => o.Value == PickTowerLoad.Through).IsEnabled);
            Assert.True(page.Loads.Single(o => o.Value == PickTowerLoad.Floor).IsEnabled);

            page.ChooseLevel(1, extend: false);
            Assert.Equal(68, page.Chosen.Count);
            page.ChooseAll();
            Assert.Equal(34 * 4 * 2, page.Chosen.Count);
            Assert.True(page.IsDirty);
            Assert.True(page.CanInsert);
        }

        [Fact]
        public void AFrontCanBeAnAisleBlankOrHaveItsOwnWidth()
        {
            var rig = new Rig();
            var page = rig.Page;

            page.ChooseFront(2, extend: false);
            Assert.Equal(PickTowerFrontUse.Loaded, page.FrontUse.Value);
            page.FrontUse = page.FrontUses.Single(o => o.Value == PickTowerFrontUse.Blank);
            Assert.Equal(("2\nblanco", "Está en blanco: no lleva camas."), (page.FrontHead(2), page.ChosenNote));
            Assert.Null(page.SectionView);
            Assert.Equal("Corte del frente 2: está en blanco y no tiene corte.", page.SectionCaption);
            Assert.True(page.CanInsert);

            // Back to pallets: what its cells carried was kept.
            page.FrontUse = page.FrontUses.Single(o => o.Value == PickTowerFrontUse.Loaded);
            Assert.Equal("PB 9", page.MatrixCell(2, 1).Text);

            page.Width.Text = "120";
            Assert.Equal((120, 48), (page.Rack!.WidthOf(page.Rack.FrontAt(2)), page.Rack!.WidthOf(page.Rack.FrontAt(1))));
            page.Width.Text = string.Empty;
            Assert.Equal(48, page.Rack!.WidthOf(page.Rack.FrontAt(2)));

            // A cell where a tunnel passes: it says so, and nothing is drawn there.
            page.SideMode = PickTowerSideMode.B;
            page.ChooseCell(10, 0, extend: false);
            Assert.Equal((PickTowerCellLook.Tunnel, "Aquí pasa un túnel transversal: el piso queda libre."), (page.MatrixCell(10, 0).Look, page.ChosenNote));
        }

        [Fact]
        public void TheTunnelsAndTheHeadersAreEditedWithTheirBoxes()
        {
            var rig = new Rig();
            var page = rig.Page;

            page.AddTunnel();
            Assert.Equal(3, page.Tunnels.Count);
            page.Tunnels[2].Side = page.Tunnels[2].Sides.Single(o => o.Value == PickTowerSide.A);
            page.Tunnels[2].From.Text = "30";
            page.Tunnels[2].To.Text = "31";
            Assert.Equal(new PickTowerCrossTunnel(PickTowerSide.A, 30, 31), page.Rack!.CrossTunnels[2]);
            page.RemoveTunnel(page.Tunnels[0]);
            Assert.Equal(new[] { "23", "30" }, page.Tunnels.Select(t => t.From.Text).ToArray());

            page.HasTunnel = false;
            Assert.False(page.TunnelWidth.IsEnabled);
            Assert.True(page.TunnelClear.IsEnabled); // the tunnels across still need it
            Assert.Equal(11, page.Modules.Count);
            page.HasTunnel = true;
            Assert.Equal(16, page.Modules.Count);

            page.HeadersA.Text = "4";
            Assert.Equal(18, page.Modules.Count);
            page.HeaderChoices[0].SelectedValue = nameof(FrameConstruction.Formed);
            Assert.Equal((4, FrameConstruction.Formed), (page.Rack!.HeadersA, page.Rack.Construction));
        }

        // «…modificar el fondo de cada cabecera y separadores»: one box per piece, one side or both.
        [Fact]
        public void AvanzadoChangesTheDepthOfEachHeaderAndSeparator()
        {
            var rig = new Rig();
            var page = rig.Page;
            Assert.Equal(new[] { "Cabecera 1", "Separador 1", "Cabecera 2", "Separador 2", "Cabecera 3", "Separador 3", "Cabecera 4", "Separador 4" },
                page.Modules.Take(8).Select(m => m.Name).ToArray());
            Assert.Equal(new[] { "Piso, lado A", "Viga del túnel", "Piso, lado B" }, page.Modules.Select(m => m.StandsOn).Distinct().ToArray());
            Assert.True(page.ChangeBothSides);
            Assert.False(page.HasOwnDepths);

            page.Modules[0].Depth.Text = "48";
            Assert.Equal((48, 48), (page.Layout.Modules[0].Depth, page.Layout.Modules[15].Depth));
            Assert.Equal(("48", true, "calculado: 40\""), (page.Modules[15].Depth.Text, page.Modules[15].IsOwn, page.Modules[15].CalculatedText));
            Assert.Equal("Fondo total: 708\" (17.98 m).", page.TotalDepthText);
            Assert.True(page.HasOwnDepths);

            page.ChangeBothSides = false;
            page.Modules[1].Depth.Text = "44";
            Assert.Equal((44, 40), (page.Layout.Modules[1].Depth, page.Layout.Modules[14].Depth));

            // Over the tunnel: the box of its width says the real one.
            page.Modules[5].Depth.Text = "60";
            Assert.Equal("303", page.TunnelWidth.Text);

            // An emptied box goes back to the calculated depth; one that is not a measure is said and changes nothing.
            page.Modules[1].Depth.Text = string.Empty;
            Assert.Equal(("40", false), (page.Modules[1].Depth.Text, page.Modules[1].IsOwn));
            page.Modules[2].Depth.Text = "x";
            Assert.Equal(new[] { "Fondo de la pieza 3: escribe una medida en pulgadas." }, page.Errors.ToArray());

            page.ResetDepths();
            Assert.False(page.HasErrors);
            Assert.False(page.HasOwnDepths);
            Assert.Equal("Fondo total: 692\" (17.58 m).", page.TotalDepthText);
            Assert.Equal("292", page.TunnelWidth.Text);
        }

        [Fact]
        public void LevelsAndFrontsAreAddedAndRemovedAndTheExampleComesBack()
        {
            var rig = new Rig();
            var page = rig.Page;

            page.AddLevel();
            Assert.Equal(("349", 5), (page.Levels[3].Elevation.Text, page.MatrixLevels));
            Assert.Equal("→ 18", page.MatrixCell(1, 4).Text); // it carries what the top one carries
            Assert.True(page.CanInsert); // Lote 8: the headers grew with it
            page.ChooseCell(6, 4, extend: false);
            page.RemoveLevel(page.Levels[3]);
            Assert.Equal((3, "Frente 1, nivel 1, lado A"), (page.Levels.Count, page.ChosenText));

            // Fewer fronts and the same again: what they carried was kept.
            page.ChooseCell(20, 1, extend: false);
            page.Pallets.Text = "6";
            page.FrontCount.Text = "8";
            Assert.Equal(8, page.MatrixFronts);
            page.FrontCount.Text = "34";
            Assert.Equal("PB 6", page.MatrixCell(20, 1).Text);

            while (page.Levels.Count > 0) page.RemoveLevel(page.Levels[0]);
            page.ChooseAll();
            page.CellLoad = page.Loads.Single(o => o.Value == PickTowerLoad.Nothing);
            Assert.Equal(1, page.MatrixLevels); // the floor stays

            page.Discard();
            Assert.Equal((3, 34, false, false), (page.Levels.Count, page.MatrixFronts, page.IsDirty, page.CanDiscard));
            Assert.Equal(PickTowerPageViewModel.DiscardedNewText, page.StatusText);
            Assert.True(page.CanInsert);
            Assert.Equal("Total de la torre: 1,918 posiciones.", page.TotalText);
        }

        // «…al agregar niveles no recalcula cabecera»: the levels give the height, and it can be fixed by hand.
        [Fact]
        public void TheHeightOfTheHeadersFollowsTheLevelsUntilItIsWrittenByHand()
        {
            var page = new Rig().Page;
            Assert.Equal((string.Empty, "324", "8.23 m", 324.0), (page.Height.Text, page.Height.Placeholder, page.Height.MetersText, page.Rack!.Height));
            Assert.Equal("La calculan los niveles; escribe una medida para fijarla.", page.Height.Note);

            page.AddLevel();
            Assert.Equal((string.Empty, "408", 408.0), (page.Height.Text, page.Height.Placeholder, page.Rack!.Height));
            page.Levels[3].Elevation.Text = "369";
            Assert.Equal(("420", 420.0), (page.Height.Placeholder, page.Rack!.Height));
            page.RemoveLevel(page.Levels[3]);
            Assert.Equal(324, page.Rack!.Height);

            // By hand: the levels do not move it any more, and the page says what they ask for.
            page.Height.Text = "360";
            Assert.Equal(("360", string.Empty, 360.0), (page.Height.Text, page.Height.Placeholder, page.Rack!.Height));
            Assert.Equal("Fijada a mano. Los niveles piden 324\": bórrala para que la calculen.", page.Height.Note);
            page.AddLevel();
            Assert.Equal((360.0, false), (page.Rack?.Height ?? 360, page.CanInsert)); // the level does not fit: the page says so
            page.Height.Text = string.Empty;
            Assert.Equal((408.0, true), (page.Rack!.Height, page.CanInsert));
        }

        // Review of Lote 7: the fronts taken away follow the levels of the tower, so they never come back with the beds of another level.
        [Fact]
        public void TheFrontsTakenAwayComeBackWithTheLevelsTheTowerHasNow()
        {
            var page = new Rig().Page;
            while (page.Tunnels.Count > 0) page.RemoveTunnel(page.Tunnels[0]);
            page.ChooseCell(11, 1, extend: false);
            page.Pallets.Text = "6"; // level 1 of front 11: the one that goes

            page.FrontCount.Text = "10";
            page.RemoveLevel(page.Levels[0]);
            page.FrontCount.Text = "34";
            Assert.Equal(new[] { "P 5", "PB 9", "→ 18" }, Enumerable.Range(0, 3).Select(level => page.MatrixCell(11, level).Text).ToArray());

            page.FrontCount.Text = "10";
            page.AddLevel();
            page.FrontCount.Text = "34";
            Assert.Equal(new[] { "→ 18", "→ 18" }, new[] { 10, 30 }.Select(front => page.MatrixCell(front, 3).Text).ToArray());
            Assert.True(page.CanInsert);
        }

        // Review of Lote 7: what a box could not read stays in the box of the same thing until it is corrected; it goes only with that thing.
        [Fact]
        public void WhatABoxCouldNotReadStaysWithItsPiece()
        {
            var page = new Rig().Page;

            page.Tunnels[1].To.Text = "2x";
            page.AddTunnel();
            Assert.Equal(("2x", 3), (page.Tunnels[1].To.Text, page.Tunnels.Count));
            page.RemoveTunnel(page.Tunnels[0]);
            Assert.Equal(("2x", "Túnel transversal 1"), (page.Tunnels[0].To.Text, page.Tunnels[0].Name));
            Assert.Equal(new[] { "Túnel transversal 1, al frente: escribe un número entero de 1 a 200." }, page.Errors.ToArray());
            page.Tunnels[0].To.Text = "27";
            Assert.Equal(new PickTowerCrossTunnel(PickTowerSide.B, 23, 27), page.Rack!.CrossTunnels[0]);

            page.Levels[1].Elevation.Text = "18O";
            page.AddLevel();
            Assert.Equal("18O", page.Levels[1].Elevation.Text);
            page.RemoveLevel(page.Levels[0]);
            Assert.Equal(("18O", "Nivel 1", 1), (page.Levels[0].Elevation.Text, page.Levels[0].Name, page.Levels[0].Level));
            Assert.Equal(new[] { "Elevación del nivel 1: escribe una medida en pulgadas." }, page.Errors.ToArray());
            page.Levels[0].Elevation.Text = "180";
            Assert.Equal(180, page.Rack!.Levels[0]);

            // «Avanzado»: the first header of each side, then another number of headers on side A. The last piece is still the first header of B.
            page.ChangeBothSides = false;
            page.Modules[15].Depth.Text = "4o";
            page.HeadersA.Text = "2";
            Assert.Equal((14, "4o", string.Empty), (page.Modules.Count, page.Modules[13].Depth.Text, string.Concat(page.Modules.Take(13).Select(m => m.Depth.Problem))));
            page.Modules[13].Depth.Text = "44";
            Assert.Equal(44, page.Layout.Modules[13].Depth);
            page.Modules[2].Depth.Text = "x"; // the second header of side A goes with it
            page.HeadersA.Text = "1";
            Assert.DoesNotContain(page.Modules, m => m.Depth.HasProblem);

            // The cell of a front that is gone.
            page.Discard();
            page.ChooseCell(30, 1, extend: false);
            page.Pallets.Text = "nueve";
            Assert.True(page.HasErrors);
            while (page.Tunnels.Count > 0) page.RemoveTunnel(page.Tunnels[0]);
            page.FrontCount.Text = "20";
            Assert.Equal(("Frente 1, nivel 1, lado A", "9", false), (page.ChosenText, page.Pallets.Text, page.HasErrors));
        }

        // Review of Lote 7: a cell is one square of the matrix, and a box that is only emptied changes nothing.
        [Fact]
        public void OneCellOfBothSidesIsOneCellAndAnEmptiedBoxIsNoChange()
        {
            var page = new Rig().Page;
            page.SideMode = PickTowerSideMode.Both;
            page.ChooseCell(3, 1, extend: false);
            Assert.Equal("Frente 3, nivel 1, los dos lados", page.ChosenText);
            page.ChooseCell(4, 1, extend: true);
            Assert.Equal("2 celdas elegidas, de los dos lados", page.ChosenText);

            page.Pallets.Text = string.Empty;
            page.Modules[0].Depth.Text = string.Empty;
            Assert.Equal(("9", "40", false), (page.Pallets.Text, page.Modules[0].Depth.Text, page.IsDirty));
            page.Modules[0].Depth.Text = "48";
            Assert.True(page.IsDirty);
        }

        [Fact]
        public void OnlyTheViewsChosenGoToTheDoorAndNoneSwitchesInsertarOff()
        {
            var rig = new Rig();
            rig.Open();
            Assert.Equal(PickTowerViewSet.All, rig.Page.IncludedViews);

            rig.Page.IncludeFaces = false;
            rig.Page.IncludePlans = false;
            rig.Page.IncludeStructure = false;
            rig.Page.Insert();
            Assert.Equal(PickTowerViewSet.Sections | PickTowerViewSet.Positions, Assert.Single(rig.Door.Inserts).Views);
            rig.Window.StopWaiting();

            rig.Page.IncludeSections = false;
            rig.Page.IncludePositions = false;
            Assert.Equal(PickTowerViewSet.None, rig.Page.IncludedViews);
            Assert.Equal((false, PickTowerDoorRules.NoViewsText), (rig.Page.CanInsert, rig.Page.InsertReason));
            rig.Page.Insert();
            Assert.Single(rig.Door.Inserts);

            rig.Page.IncludeStructure = true;
            Assert.Equal(PickTowerViewSet.Structure, rig.Page.IncludedViews);
            Assert.True(rig.Page.CanInsert);
        }

        [Fact]
        public void TheSecondPreviewShowsTheViewChosenAndKeepsItWhileTheTowerChanges()
        {
            var rig = new Rig();
            var page = rig.Page;
            Assert.Equal(PickTowerViews.KeysOf(page.Rack!).Select(PickTowerViews.CaptionOf), page.PreviewViews.Select(o => o.Caption));
            Assert.Equal(13, page.PreviewViews.Count);

            PickTowerViewOption PlanOf(int level) => page.PreviewViews.Single(o => o.Key == new PickTowerViewKey(PickTowerViewKind.LevelPlan, level + 1));
            var options = page.PreviewViews;
            page.PreviewView = PlanOf(2);
            Assert.Equal(PlanOf(2).Key, page.OtherView?.Key);

            // A change of the tower draws the same view again, and the list is the same object: nothing to choose again.
            page.FrontWidth.Text = "50";
            Assert.Same(options, page.PreviewViews);
            Assert.Equal(PlanOf(2).Key, page.OtherView?.Key);

            // An error hides the preview and keeps the choice; fixing it brings the view back.
            page.FrontWidth.Text = "x";
            Assert.Null(page.OtherView);
            page.FrontWidth.Text = "48";
            Assert.Equal(PlanOf(2).Key, page.OtherView?.Key);

            // A choice that is not in the list, or none, is ignored.
            page.PreviewView = null!;
            page.PreviewView = PickTowerViewOption.Of(new PickTowerViewKey(PickTowerViewKind.LevelPlan, 9));
            Assert.Equal(PlanOf(2), page.PreviewView);

            // The plan of a level that goes away falls back to the front view; the front view follows the side of the matrix.
            page.PreviewView = PlanOf(3);
            page.RemoveLevel(page.Levels[2]);
            Assert.Equal(new PickTowerViewKey(PickTowerViewKind.Face, 0), page.PreviewView.Key);
            page.SideMode = PickTowerSideMode.B;
            Assert.Equal(new PickTowerViewKey(PickTowerViewKind.Face, 1), page.OtherView?.Key);

            // The cut is the one of the front chosen.
            page.ChooseCell(10, 1, extend: false);
            Assert.Equal(new PickTowerViewKey(PickTowerViewKind.Section, 10), page.SectionView.Key);
        }

        [Fact]
        public void ACatalogThatFailsIsSaidAndTheTowerCanStillBeRead()
        {
            // The page alone, in a window that could read it: since I-78 Lote 5 the window reads the catalog for its mezzanine page when it is built.
            var page = new PickTowerPageViewModel(new Rig().Window, () => throw new InvalidOperationException("sin catálogo"));

            Assert.Null(page.SectionView);
            Assert.Equal("No se pudo dibujar la vista previa: sin catálogo", page.PreviewProblem);
            Assert.Equal("Total de la torre: 1,918 posiciones.", page.TotalText);
        }

        // ------------------------------------------------------------------ «Insertar en el dibujo…»

        [Fact]
        public void InsertarHandsTheDoorTheTowerAndItsViewsAndTheWindowWaits()
        {
            var rig = new Rig();
            rig.Open();
            var rack = rig.Page.Rack;

            rig.Page.Insert();

            var request = Assert.Single(rig.Door.Inserts);
            Assert.Equal((Session, PickTowerViewSet.All, false), (request.Session, request.Views, request.IsOfATowerOfTheDrawing));
            Assert.Same(rack, request.Rack);
            Assert.Null(PickTowerDoorRules.RefusalOf(request));
            Assert.True(rig.Window.IsWaitingForAutoCad);
            Assert.True(rig.Window.CanStopWaiting);
            Assert.Equal(PickTowerDoorRules.WaitingText, rig.Window.WaitingText);
            Assert.True(rig.Page.IsWaiting);
            Assert.Equal(("Escribiendo", false, false), (rig.Page.StateText, rig.Page.CanInsert, rig.Page.CanOpenInsertPanel));
            Assert.Equal((PickTowerDoorRules.WaitingText, PickTowerDoorRules.WaitingText), (rig.Page.InsertReason, rig.Page.HeadReason));

            // What the user types now does not reach the request.
            rig.Page.FrontCount.Text = "3";
            Assert.Equal(34, request.Rack.Fronts.Count);

            rig.Door.Start(request.RequestId);
            Assert.Equal(PickTowerDoorRules.TakenText, rig.Window.WaitingText);
            Assert.Equal(PickTowerDoorRules.TakenText, rig.Page.InsertReason);
            rig.Window.StopWaiting(); // AutoCAD asks the point: the window keeps waiting and says it
            Assert.True(rig.Window.IsWaitingForAutoCad);
            Assert.Equal(PickTowerDoorRules.TakenText, rig.Window.ActionMessage);
            Assert.Empty(rig.Door.Abandoned);

            // I-79 Lote 4: the answer names the rack the tower is now.
            rig.Door.Answered(PickTowerDoorRules.Inserted(request.RequestId, new[] { "RACKCAD_TORRE_Torre_1" },
                PickTowerDoorRules.ReportOf(request.Rack, new[] { "RACKCAD_TORRE_Torre_1" }, true, null, "Torre 1"), unitsWarned: true, rackName: "Torre 1") with { RackId = "TOR-9" });

            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.False(rig.Page.IsWaiting);
            Assert.StartsWith("AutoCAD insertó la torre «Torre 1» como el bloque «RACKCAD_TORRE_Torre_1». " + PickTowerDoorRules.SavedText, rig.Page.StatusText);
            Assert.False(rig.Page.StatusFailed);
            Assert.Equal("RackCad: torre 'Torre 1' insertada como bloque 'RACKCAD_TORRE_Torre_1'. 1,918 posiciones.", rig.Page.ReportText);
            Assert.True(rig.Page.HasUnitsNotice);
            Assert.Equal(PickTowerDoorRules.UnitsText, rig.Page.UnitsText);

            // Lote 8 (D-71): the page stays with the tower, which is of the drawing now; what was typed meanwhile is still to write.
            Assert.Equal(("TOR-9", "Torre 1", "Modificado"), (rig.Page.OpenedRackId, rig.Page.OpenedName, rig.Page.StateText));
            Assert.False(rig.Page.CanInsert); // three fronts and a tunnel across from front 9
            rig.Page.FrontCount.Text = "34";
            Assert.True(rig.Page.CanInsert);
            rig.Page.UpdateTower();
            Assert.Equal(("TOR-9", "Torre 1"), (Assert.Single(rig.Door.Updates).RackId, rig.Door.Updates[0].Rack.Name));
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
            Assert.Equal((PickTowerPageViewModel.OtherRequestText, PickTowerPageViewModel.OtherRequestText), (rig.Page.InsertReason, rig.Page.HeadReason));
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
            Assert.NotNull(noDoor.Page.SectionView);
            Assert.False(noDoor.Page.CanInsert);
            Assert.Equal((PickTowerPageViewModel.NoDoorText, PickTowerPageViewModel.NoDoorText), (noDoor.Page.InsertReason, noDoor.Page.HeadReason));

            var rig = new Rig();
            rig.Host.Snapshot = WorkspacePanelFixtures.NoDocument();
            rig.Window.Refresh();
            Assert.False(rig.Page.CanInsert);
            Assert.Equal((PickTowerPageViewModel.NoDrawingText, PickTowerPageViewModel.NoDrawingText), (rig.Page.InsertReason, rig.Page.HeadReason));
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
            view.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Loaded); // a template just applied binds in its own turn (review of Lote 9)
            view.UpdateLayout();
        }

        // Lote 9: one tab of the page at a time is in sight.
        private static void See(Rig rig, PickTowerPageView page, FrameworkElement view, int tab)
        {
            rig.Page.SelectedTab = tab;
            page.Refresh(evenUnseen: true);
            Lay(view);
        }

        private static void Click(ButtonBase button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

        // The previews draw every piece and every text of the view; the pieces go in a path per look of line, so the elements of the canvas do
        // not grow with the tower.
        private static void PreviewDraws(PickTowerPainted painted, PickTowerView view)
        {
            Assert.NotNull(painted);
            var pieces = view.Plan.Flatten().Instances;
            Assert.True(painted.Pieces > 0 || view.Lines.Count > 0, view.Caption);
            Assert.True(painted.Texts >= pieces.Count(p => p.Role == HeaderBlockRole.Annotation), view.Caption);
            Assert.InRange(painted.Paths, 1, 12);
        }

        [Fact]
        public void TheCardOpensTheViewOfThePageWithItsMatrixItsCountAndItsPreviews()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                rig.Window.ShowPage(RackCadWindowPage.Nuevo);
                Lay(view);

                var card = Descendants<Button>(view.NewSystemList).Single(b => b.DataContext is RackCadNewSystemCard c && c.Action == RackCadClassicAction.PickTower);
                Click(card);
                var page = Assert.IsType<PickTowerPageView>(view.PickTowerPage.Content);
                page.Refresh(evenUnseen: true);
                Lay(view);

                Assert.Empty(rig.Classic.Runs);
                Assert.Equal(Visibility.Visible, view.PickTowerPage.Visibility);
                Assert.Equal("Página Torre de picking", AutomationProperties.GetName(page));

                // The matrix: a button per front and level, with the numbers of the fronts and the names of the levels; the floor at the bottom.
                string Says(Button button) => PickTowerPageView.TextOf(button).Text;
                Assert.Equal(PickTowerPageViewModel.MatrixTabIndex, page.Tabs.SelectedIndex); // the first one, as in the other editors
                Assert.Equal((34 + 1) * (4 + 1), page.TowerMatrix.Children.Count);
                Assert.Equal(("PB 9", "→ 18", "7\npasillo"), (Says(page.CellButton(1, 1)), Says(page.CellButton(1, 3)), Says(page.FrontButton(7))));
                Assert.True(Grid.GetRow(page.CellButton(1, 0)) > Grid.GetRow(page.CellButton(1, 3)));
                PreviewDraws(page.SectionPainted, rig.Page.SectionView);
                PreviewDraws(page.OtherPainted, rig.Page.OtherView);
                Assert.Equal(7, page.TowerCountList.Items.Count);
                Assert.Equal(7, page.Tabs.Items.Count); // Lote 16: «Túneles»
                // Lote 13: the bed from face to face is a Dinámico, as the Owner says; it was «cama corrida».
                Assert.Equal("Sentido de lado a lado", AutomationProperties.GetName(page.TowerDirectionBox));
                Assert.Contains("→, Dinámico de lado a lado", page.TowerLegend.Children.OfType<StackPanel>().SelectMany(one => one.Children.OfType<TextBlock>()).Select(label => label.Text));

                // A cell chosen with its button, and what it carries with its list; the other buttons are the same ones.
                var other = page.CellButton(5, 2);
                Click(page.CellButton(3, 1));
                page.TowerLoadBox.SelectedItem = rig.Page.Loads.Single(o => o.Value == PickTowerLoad.Dynamic);
                page.Refresh(evenUnseen: true);
                Lay(view);
                Assert.Equal("Frente 3, nivel 1, lado A", page.TowerChosenText.Text);
                Assert.Equal("D 9", Says(page.CellButton(3, 1)));
                Assert.Equal(2, page.CellButton(3, 1).BorderThickness.Left);
                Assert.Equal(1, page.CellButton(1, 1).BorderThickness.Left);
                Assert.Same(other, page.CellButton(5, 2));
                Assert.Equal("Frente 3, nivel 1, lado A: Dinámico, 9 de fondo, con guía de entrada", AutomationProperties.GetName(page.CellButton(3, 1)));

                // «Avanzado»: its box is written when it is left.
                See(rig, page, view, PickTowerPageViewModel.AdvancedTabIndex);
                var box = Descendants<TextBox>(page.TowerModulesList).First();
                box.Text = "48";
                box.GetBindingExpression(TextBox.TextProperty).UpdateSource();
                page.Refresh(evenUnseen: true);
                Lay(view);
                Assert.Equal((48, 48), (rig.Page.Layout.Modules[0].Depth, rig.Page.Layout.Modules[15].Depth));
                Assert.Equal("48", Descendants<TextBox>(page.TowerModulesList).Last().Text);
                Click(page.TowerResetDepthsButton);
                Assert.False(rig.Page.HasOwnDepths);

                // «Agregar nivel» and its «Quitar», in «Rack»: the matrix has a row more, and one less.
                See(rig, page, view, PickTowerPageViewModel.RackTabIndex);
                Click(page.TowerAddLevelButton);
                page.Refresh(evenUnseen: true);
                Lay(view);
                Assert.Equal((34 + 1) * (5 + 1), page.TowerMatrix.Children.Count);
                Click(Descendants<Button>(page.TowerLevelsList).Where(b => (string)b.Content == "Quitar").Last());
                page.Refresh(evenUnseen: true);
                Assert.Equal((34 + 1) * (4 + 1), page.TowerMatrix.Children.Count);

                // An error hides the previews, and the head says why nothing can be inserted.
                rig.Page.TunnelClear.Text = "x";
                page.Refresh(evenUnseen: true);
                Lay(view);
                Assert.Null(page.SectionPainted);
                Assert.Equal((Visibility.Collapsed, Visibility.Collapsed, Visibility.Visible, Visibility.Visible),
                    (page.TowerSectionPanel.Visibility, page.TowerOtherPanel.Visibility, page.TowerErrorsPanel.Visibility, page.TowerNoPreviewText.Visibility));
                Assert.Equal(PickTowerPageViewModel.FixFirstText, page.TowerHeadReasonText.Text);

                Click(page.TowerDiscardButton);
                Lay(view);
                Assert.Equal(string.Empty, page.TowerHeadReasonText.Text);
                Assert.Equal(Visibility.Collapsed, page.TowerInsertPanel.Visibility);
                Click(page.TowerInsertButton);
                Lay(view);
                Assert.Equal((Visibility.Visible, Visibility.Collapsed), (page.TowerInsertPanel.Visibility, page.TowerOnlyMissing.Visibility));
                Assert.Empty(rig.Door.Inserts); // the panel asks the views first, as in the other editors
                Click(page.TowerInsertConfirmButton);
                Assert.Single(rig.Door.Inserts);

                Click(page.TowerCrumbNuevoButton);
                Assert.True(rig.Window.IsNuevoPage);
                Assert.Equal(Visibility.Collapsed, view.PickTowerPage.Visibility);
            });
        }

        [Theory]
        [InlineData(FrameConstruction.StructuralBolted)]
        [InlineData(FrameConstruction.Formed)]
        public void APreviewDrawsEachPieceWhereItStandsAndAPlanLyingDown(FrameConstruction construction)
        {
            StaTestRunner.Run(() =>
            {
                var rack = PickTowerExample.Create() with { Construction = construction };
                var brushes = new Dictionary<string, Brush>();
                Brush Token(string name) => brushes.TryGetValue(name, out var known) ? known : brushes[name] = new SolidColorBrush(Colors.Black);
                PickTowerView ViewOf(PickTowerViewKey key) => PickTowerViews.Build(new PickTowerPlans(rack, SharedCatalog()), key);
                Rect BoundsOf(Canvas canvas, string token) => canvas.Children.OfType<System.Windows.Shapes.Path>().Where(path => ReferenceEquals(path.Stroke, Token(token)) && path.StrokeThickness > 0.7 * Math.Max(0.5, canvas.Width / 900))
                    .Select(path => path.Data.Bounds).Aggregate(Rect.Union);

                // The cut: the lattice and the pallets stand over the floor, between the two faces, and no stop is as wide as its beam.
                var cut = ViewOf(new PickTowerViewKey(PickTowerViewKind.Section, 1));
                var canvas = new Canvas();
                var painted = PickTowerPreviewPainter.Paint(canvas, cut, SharedCatalog(), Token);
                PreviewDraws(painted, cut);
                Assert.Contains(cut.Plan.Flatten().Instances, piece => piece.Role == HeaderBlockRole.Diagonal && piece.MirroredX);
                foreach (var token in new[] { "ShellTextSecondaryBrush", "ShellStatusWarningBrush" })
                {
                    var bounds = BoundsOf(canvas, token);
                    Assert.InRange(bounds.Left, -cut.MinX - 3, -cut.MinX + 8);
                    Assert.InRange(bounds.Right, -cut.MinX + 692 - 8, -cut.MinX + 692 + 3);
                    Assert.True(bounds.Bottom <= cut.MaxY + 1, token + ": " + bounds.Bottom + " > " + cut.MaxY);
                }

                // A front wider than half the tower: a rear stop seen end-on is never as long as its beam.
                var wide = PickTowerViews.Build(new PickTowerPlans(rack with { FrontWidth = 400 }, SharedCatalog()), new PickTowerViewKey(PickTowerViewKind.Section, 1));
                PreviewDraws(PickTowerPreviewPainter.Paint(canvas, wide, SharedCatalog(), Token), wide);
                Assert.InRange(BoundsOf(canvas, "ShellStatusWarningBrush").Right, 0, -wide.MinX + 692 + 3);

                // The plan: the fronts go from left to right, and its title is over it.
                var plan = ViewOf(new PickTowerViewKey(PickTowerViewKind.LevelPlan, 2));
                PreviewDraws(PickTowerPreviewPainter.Paint(canvas, plan, SharedCatalog(), Token), plan);
                Assert.Equal((plan.MaxY - plan.MinY, plan.MaxX - plan.MinX), (canvas.Width, canvas.Height));
                TextBlock Says(string text) => canvas.Children.OfType<TextBlock>().First(block => block.Text == text);
                Assert.True(Canvas.GetLeft(Says("1")) < Canvas.GetLeft(Says("34")));
                var title = canvas.Children.OfType<TextBlock>().Single(block => block.Text.StartsWith("Torre 1: ", StringComparison.Ordinal));
                Assert.Equal(canvas.Width / 2, Canvas.GetLeft(title) + title.DesiredSize.Width / 2, 6);
                Assert.InRange(Canvas.GetTop(title), 0, 40);
            });
        }

        [Fact]
        public void ThePageWrapsItsTextsToTheWindowAndOnlyTheMatrixScrollsSideways()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                rig.Window.OpenPickTowerPage();
                var page = (PickTowerPageView)view.PickTowerPage.Content;
                See(rig, page, view, PickTowerPageViewModel.RackTabIndex);
                Lay(view, 700);

                // Review of I-79 L01 (finding 1): the page gets the width of the window, so its long texts wrap instead of running off.
                Assert.Equal(ScrollBarVisibility.Disabled, page.TowerPageScroll.HorizontalScrollBarVisibility);
                Assert.True(page.TowerIntroText.ActualWidth <= page.TowerPageScroll.ViewportWidth, page.TowerIntroText.ActualWidth + " > " + page.TowerPageScroll.ViewportWidth);
                Assert.True(page.TowerIntroText.ActualHeight > 2 * page.TowerIntroText.FontSize, "the intro did not wrap");

                // The matrix, which cannot shrink, scrolls sideways on its own, with the inspector under it in a narrow window (Lote 9).
                See(rig, page, view, PickTowerPageViewModel.MatrixTabIndex);
                Assert.False(page.InspectorBelow);
                Lay(view, 700);
                Assert.True(page.InspectorBelow);
                Assert.True(page.TowerMatrixScroll.ExtentWidth > page.TowerMatrixScroll.ViewportWidth,
                    page.TowerMatrixScroll.ExtentWidth + " <= " + page.TowerMatrixScroll.ViewportWidth);
                Assert.True(page.TowerMatrixScroll.ActualWidth <= page.TowerMatrixPageScroll.ViewportWidth);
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
                rig.Page.SelectedTab = PickTowerPageViewModel.RackTabIndex;
                Lay(view);
                var page = (PickTowerPageView)view.PickTowerPage.Content;

                // Every view the tower has can be drawn in the page.
                Assert.Equal(14, page.TowerPreviewViewBox.Items.Count); // the cut of the ends is another one, with its lateral guard (Lote 9)
                foreach (var option in page.TowerPreviewViewBox.Items.Cast<PickTowerViewOption>().ToList())
                {
                    page.TowerPreviewViewBox.SelectedItem = option;
                    page.Refresh(evenUnseen: true);
                    Assert.Equal(option.Key, rig.Page.OtherView.Key);
                    PreviewDraws(page.OtherPainted, rig.Page.OtherView);
                }

                Assert.False(rig.Page.HasPreviewProblem, rig.Page.PreviewProblem);

                // A level added: the list grows and keeps the choice. The plan of a level that goes away falls back to the front view.
                PickTowerViewOption Option(PickTowerViewKind kind, int number) =>
                    page.TowerPreviewViewBox.Items.Cast<PickTowerViewOption>().Single(o => o.Key == new PickTowerViewKey(kind, number));
                page.TowerPreviewViewBox.SelectedItem = Option(PickTowerViewKind.Positions, -1);
                Click(page.TowerAddLevelButton);
                Lay(view);
                Assert.Equal(15, page.TowerPreviewViewBox.Items.Count);
                Assert.Equal(PickTowerViewKind.Positions, ((PickTowerViewOption)page.TowerPreviewViewBox.SelectedItem).Key.Kind);
                page.TowerPreviewViewBox.SelectedItem = Option(PickTowerViewKind.LevelPlan, 5);
                Click(Descendants<Button>(page.TowerLevelsList).Where(b => (string)b.Content == "Quitar").Last());
                Lay(view);
                Assert.Equal(14, page.TowerPreviewViewBox.Items.Count);
                Assert.Equal(Option(PickTowerViewKind.Face, 0), page.TowerPreviewViewBox.SelectedItem);

                // The boxes of «Vistas a insertar», in the panel of «Insertar en el dibujo…».
                Click(page.TowerInsertButton);
                Lay(view);
                Assert.True(page.TowerIncludePlans.IsChecked);
                page.TowerIncludePlans.IsChecked = false;
                Assert.False(rig.Page.IncludePlans);
                foreach (var box in new[] { page.TowerIncludeSections, page.TowerIncludeFaces, page.TowerIncludePositions, page.TowerIncludeStructure }) box.IsChecked = false;
                Lay(view);
                Assert.Equal((true, false), (page.TowerInsertButton.IsEnabled, page.TowerInsertConfirmButton.IsEnabled));
                Assert.Equal(PickTowerDoorRules.NoViewsText, page.TowerInsertReasonText.Text);
                Click(page.TowerInsertCancelButton);
                Lay(view);
                Assert.Equal(Visibility.Collapsed, page.TowerInsertPanel.Visibility);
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
                var page = (PickTowerPageView)view.PickTowerPage.Content;
                var all = new HashSet<string>(StringComparer.Ordinal);
                for (var tab = 0; tab < page.Tabs.Items.Count; tab++)
                {
                    See(rig, page, view, tab);
                    var pageElements = new[] { (FrameworkElement)page }.Concat(Descendants<FrameworkElement>(page)).ToList();
                    var named = pageElements.Select(AutomationProperties.GetName).Where(n => !string.IsNullOrEmpty(n)).ToList();
                    // Each row names its controls by its level, its tunnel or its piece, so no name repeats in what is seen either.
                    Assert.Equal(named.Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal), named.OrderBy(n => n, StringComparer.Ordinal));
                    var outside = Descendants<FrameworkElement>(view).Except(pageElements)
                        .Select(AutomationProperties.GetName).Where(n => !string.IsNullOrEmpty(n)).ToHashSet(StringComparer.Ordinal);
                    Assert.Contains("Torre de picking", outside); // the card of «Nuevo»
                    Assert.DoesNotContain(named, outside.Contains);
                    all.UnionWith(named);
                }

                foreach (var name in new[] { "Quitar el Nivel 2", "Fondo de la pieza 16", "Guía de entrada en lo elegido" }) Assert.Contains(name, all);
            });
        }

        // ------------------------------------------------------------------ Lote 5: a tower of the drawing in the page

        private static PickTowerRack Tower3 => PickTowerExample.Create() with { Name = "Torre 3" };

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
            Assert.Equal((PickTowerEditRules.EditingText("Torre 3"), "Limpio"), (rig.Page.SubText, rig.Page.StateText));
            Assert.True(rig.Page.CanInsert);

            // Nothing to write yet: «Actualizar» says so, as in the other editors.
            Assert.Equal((false, PickTowerPageViewModel.NothingToUpdateText), (rig.Page.CanUpdate, rig.Page.UpdateReason));
            rig.Page.FrontCount.Text = "42";
            Assert.Equal((true, "Modificado"), (rig.Page.CanUpdate, rig.Page.StateText));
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
        public void UpdateSendsTheTowerOfThePageForTheOneOpenedAndItsAnswerWritesThePage()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Page.FrontCount.Text = "42";
            Assert.True(rig.Page.IsDirty);

            rig.Page.UpdateTower();

            var update = Assert.Single(rig.Door.Updates);
            Assert.Equal(("TOR-1", Session, 42), (update.RackId, update.Session, update.Rack.Fronts.Count));
            Assert.Same(rig.Page.Rack, update.Rack);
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
            Assert.Equal(("Limpio", false), (rig.Page.StateText, rig.Page.CanUpdate));

            // «Descartar» goes back to what was written last.
            rig.Page.FrontCount.Text = "43";
            rig.Page.Discard();
            Assert.Equal(("42", "Limpio", PickTowerPageViewModel.DiscardedText), (rig.Page.FrontCount.Text, rig.Page.StateText, rig.Page.StatusText));
            rig.Page.FrontCount.Text = "44";
            Assert.Equal(("Modificado", string.Empty), (rig.Page.StateText, rig.Page.StatusText));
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

            rig.Page.FrontCount.Text = "41";
            rig.Page.UpdateTower();
            var second = rig.Door.Updates.Last();
            rig.Door.UpdatedTower(new PickTowerUpdated(second.RequestId, "TOR-1", false, "No se escribió."));
            Assert.Equal((true, "No se escribió.", true, "41"), (rig.Page.IsDirty, rig.Page.StatusText, rig.Page.StatusFailed, rig.Page.FrontCount.Text));
        }

        [Fact]
        public void AChangeTypedWhileAutoCadWritesStaysToWrite()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Page.FrontCount.Text = "42";
            rig.Page.UpdateTower();
            var update = rig.Door.Updates.Single();
            rig.Page.FrontCount.Text = "43";

            rig.Door.UpdatedTower(new PickTowerUpdated(update.RequestId, "TOR-1", true, "ok", "Torre 3", 9, 0));

            Assert.True(rig.Page.IsDirty);
            Assert.Equal("43", rig.Page.FrontCount.Text);
        }

        [Fact]
        public void AnotherTowerDoesNotOpenOverChangesNotWritten()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Page.FrontCount.Text = "42";

            rig.Window.OpenRack("TOR-2");
            rig.Window.EditPickTowerHere();

            Assert.Single(rig.Door.TowerReads);
            Assert.Equal((PickTowerEditRules.UnwrittenText("Torre 3"), true), (rig.Window.ActionMessage, rig.Window.ActionFailed));
            Assert.Equal("La página tiene cambios sin escribir de la torre «Torre 3»: escríbelos con «Actualizar» o quítalos con «Descartar» antes de abrir otra.",
                rig.Window.ActionMessage);
            Assert.True(rig.Window.IsPickTowerPage);
            Assert.Equal("42", rig.Page.FrontCount.Text);

            // A tower typed and not inserted neither.
            var fresh = new Rig();
            fresh.Window.OpenPickTowerPage();
            fresh.Page.FrontCount.Text = "37";
            fresh.Window.OpenRack("TOR-1");
            fresh.Window.EditPickTowerHere();
            Assert.Empty(fresh.Door.TowerReads);
            Assert.Equal(PickTowerPageViewModel.UnsavedNewText, fresh.Window.ActionMessage);

            // «Descartar» lets it go: the tower opens.
            fresh.Page.Discard();
            fresh.Window.OpenRack("TOR-1");
            fresh.Window.EditPickTowerHere();
            Assert.Single(fresh.Door.TowerReads);
        }

        // Lote 8 (D-72): «Insertar vista…» of a tower of the drawing, as in the other editors: the same tower, written with the views added.
        [Fact]
        public void InsertarVistaAddsTheViewsToTheTowerOpenedAndWritesIt()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Page.FrontCount.Text = "42";
            rig.Page.OpenInsertPanel();
            Assert.True(rig.Page.IsInsertPanelOpen);
            rig.Page.IncludeSections = rig.Page.IncludeFaces = rig.Page.IncludePlans = false;

            rig.Page.Insert();
            var insert = rig.Door.Inserts.Single();
            Assert.Equal(("TOR-1", true, "Torre 3", 42), (insert.RackId, insert.OnlyMissing, insert.Rack.Name, insert.Rack.Fronts.Count));
            Assert.Equal(PickTowerViewSet.Positions | PickTowerViewSet.Structure, insert.Views);
            Assert.Null(PickTowerDoorRules.RefusalOf(insert));

            // Its answer is the one of an insertion, not of an update.
            rig.Door.UpdatedTower(new PickTowerUpdated(insert.RequestId, "TOR-1", true, "no", "Torre 3", 9, 0));
            Assert.True(rig.Page.IsWaiting);
            rig.Door.Answered(PickTowerDoorRules.Added(insert.RequestId, new[] { "A", "B" }, null, false, "Torre 3") with { RackId = "TOR-1" });
            Assert.Equal(("TOR-1", "Limpio", false), (rig.Page.OpenedRackId, rig.Page.StateText, rig.Page.IsInsertPanelOpen));
            Assert.Equal("AutoCAD agregó 2 vistas a la torre «Torre 3»: «A», «B». Las que ya tenía quedaron como esta página. Un «U» lo deshace.", rig.Page.StatusText);

            // Every view chosen again, also the ones it has.
            rig.Page.OnlyMissing = false;
            rig.Page.Insert();
            Assert.False(rig.Door.Inserts.Last().OnlyMissing);
            rig.Door.Answered(PickTowerDoorRules.Refused(rig.Door.Inserts.Last().RequestId, "x"));
            Assert.Equal(("TOR-1", "x", true), (rig.Page.OpenedRackId, rig.Page.StatusText, rig.Page.StatusFailed));

            // In another drawing nothing is added to it.
            rig.Present(8);
            Assert.Equal((false, PickTowerEditRules.OtherDrawingOfText("Torre 3")), (rig.Page.CanInsert, rig.Page.InsertReason));
        }

        [Fact]
        public void CerrarElEditorAsksOverChangesAndGoesBackToTheRack()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Page.FrontCount.Text = "42";

            rig.Page.RequestClose();
            Assert.True(rig.Page.IsConfirmingClose);
            rig.Page.CancelClose();
            Assert.Equal((false, true, "42"), (rig.Page.IsConfirmingClose, rig.Page.IsEditingTower, rig.Page.FrontCount.Text));

            rig.Page.RequestClose();
            rig.Page.ConfirmClose();
            Assert.Equal((false, "34", "Nueva, sin insertar"), (rig.Page.IsEditingTower, rig.Page.FrontCount.Text, rig.Page.StateText));
            Assert.True(rig.Window.IsRackPage);
            Assert.True(rig.Window.ShowPickTowerOffer);

            // Without changes it closes at once.
            OpenTower(rig);
            rig.Page.RequestClose();
            Assert.Equal((false, false), (rig.Page.IsConfirmingClose, rig.Page.IsEditingTower));
        }

        // «Nuevo › Torre de picking» is a new tower: the one of the drawing gives way, unless it has changes.
        [Fact]
        public void NuevoStartsANewTowerAndLeavesTheOneWithChanges()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Open();
            Assert.Equal((true, "Torre 1"), (rig.Page.IsNewTower, rig.Page.NameText));

            OpenTower(rig);
            rig.Page.FrontCount.Text = "42";
            rig.Open();
            Assert.Equal((true, "42", PickTowerEditRules.UnwrittenText("Torre 3")), (rig.Page.IsEditingTower, rig.Page.FrontCount.Text, rig.Page.StatusText));

            // And what was typed in a new one stays.
            var fresh = new Rig();
            fresh.Open();
            fresh.Page.FrontCount.Text = "37";
            fresh.Window.ShowPage(RackCadWindowPage.Bom);
            fresh.Open();
            Assert.Equal("37", fresh.Page.FrontCount.Text);
        }

        [Fact]
        public void TheWindowTakesTheTowerOpenedAsOneMoreEditor()
        {
            var rig = new Rig();
            OpenTower(rig);
            Assert.Equal((null, "3 racks · todo escrito"), (rig.Window.UnwrittenWorkOf(Session), rig.Window.HeaderText));

            rig.Page.FrontCount.Text = "42";
            Assert.Equal(("Torre 3", "3 racks · 1 con cambios sin escribir"), (rig.Window.UnwrittenWorkOf(Session), rig.Window.HeaderText));
            Assert.Null(rig.Window.UnwrittenWorkOf(new SessionId(8)));

            // A new one with changes is of the drawing in front, as the drafts of the other editors (review of Lote 8).
            var fresh = new Rig();
            fresh.Open();
            Assert.Null(fresh.Window.UnwrittenWorkOf(Session));
            fresh.Page.NameText = "Torre de prueba";
            Assert.Equal("Torre de prueba", fresh.Window.UnwrittenWorkOf(Session));
            Assert.Null(fresh.Window.UnwrittenWorkOf(new SessionId(8)));
            fresh.Page.NameText = string.Empty;
            Assert.Equal("una torre de picking nueva", fresh.Window.UnwrittenWorkOf(Session));

            // A command that is not of the window changed the drawing: over changes «Actualizar» asks, and «Volver a leer» drops them.
            rig.Window.MarkDrawingChanged(Session);
            Assert.True(rig.Page.DrawingChange.IsChanged);
            Assert.False(rig.Page.CanInsert);
            rig.Page.UpdateTower();
            Assert.True(rig.Page.DrawingChange.IsConfirmingUpdate);
            Assert.Empty(rig.Door.Updates);
            rig.Page.DrawingChange.Reread();
            var read = rig.Door.TowerReads.Last();
            Assert.Equal(2, rig.Door.TowerReads.Count);
            rig.Door.ReadTower(new PickTowerDesignRead(read.RequestId, "TOR-1", true, "Torre 3", Tower3, null));
            Assert.Equal(("34", "Limpio", false), (rig.Page.FrontCount.Text, rig.Page.StateText, rig.Page.DrawingChange.IsChanged));

            rig.Page.FrontCount.Text = "42";
            rig.Window.MarkDrawingChanged(Session);
            rig.Page.UpdateTower();
            rig.Page.DrawingChange.ConfirmUpdate();
            Assert.Single(rig.Door.Updates);
        }

        [Fact]
        public void CopiarComoNuevaKeepsThePageWithoutTheNameAndUpdateGoesOff()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Page.FrontCount.Text = "42";

            rig.Page.StopEditing();

            Assert.False(rig.Page.IsEditingTower);
            Assert.Equal((false, PickTowerPageViewModel.NotInsertedText, string.Empty), (rig.Page.CanUpdate, rig.Page.UpdateToolTip, rig.Page.HeadReason));
            Assert.Equal((string.Empty, "42"), (rig.Page.NameText, rig.Page.FrontCount.Text));
            Assert.StartsWith("Es una torre nueva, copia de «Torre 3»", rig.Page.StatusText);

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
            rig.Page.FrontCount.Text = "37";

            rig.Door.ReadTower(new PickTowerDesignRead(read.RequestId, "TOR-1", true, "Torre 3", Tower3, null));

            Assert.False(rig.Page.IsEditingTower);
            Assert.Equal(("37", true), (rig.Page.FrontCount.Text, rig.Page.IsDirty));
            Assert.Equal((PickTowerEditRules.ChangedWhileReadingText, true), (rig.Page.StatusText, rig.Page.StatusFailed));
        }

        [Fact]
        public void WhatIsTypedWhileAnInsertionWaitsStaysNotWritten()
        {
            var rig = new Rig();
            rig.Window.OpenPickTowerPage();
            rig.Page.FrontCount.Text = "39";
            rig.Page.Insert();
            var insert = rig.Door.Inserts.Single();
            rig.Page.FrontCount.Text = "40";

            rig.Door.Answered(PickTowerDoorRules.Inserted(insert.RequestId, new[] { "X" }, null, false, "Torre 5"));

            Assert.True(rig.Page.IsDirty);

            // Without a change while it waited, the tower inserted is written.
            rig.Page.Insert();
            rig.Door.Answered(PickTowerDoorRules.Inserted(rig.Door.Inserts.Last().RequestId, new[] { "X" }, null, false, "Torre 6") with { RackId = "TOR-6" });
            Assert.Equal((false, "Torre 6", "Limpio"), (rig.Page.IsDirty, rig.Page.NameText, rig.Page.StateText));
        }

        [Fact]
        public void DescartarCopiarAndCerrarAreOffWhileARequestWaits()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Page.FrontCount.Text = "42";
            Assert.Equal((true, true), (rig.Page.CanDiscard, rig.Page.CanCopy));
            rig.Page.UpdateTower();
            Assert.Equal((false, false), (rig.Page.CanDiscard, rig.Page.CanCopy));

            rig.Page.Discard();
            rig.Page.StopEditing();
            rig.Page.RequestClose();

            Assert.Equal("42", rig.Page.FrontCount.Text);
            Assert.True(rig.Page.IsEditingTower);
            rig.Door.UpdatedTower(new PickTowerUpdated(rig.Door.Updates.Single().RequestId, "TOR-1", true, "ok", "Torre 3", 9, 0));
            Assert.Equal((false, true), (rig.Page.CanDiscard, rig.Page.CanCopy));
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
            rig.Page.FrontCount.Text = "42";
            rig.Window.ShowPage(RackCadWindowPage.Bom);

            var ask = rig.Door.RackEditar("TOR-1");

            Assert.Single(rig.Door.TowerReads);
            Assert.True(rig.Window.IsPickTowerPage);
            Assert.Equal("RackCad: la torre en «Torre de picking» de la ventana RackCad: " + PickTowerEditRules.AlreadyOpenText("Torre 3"), RackCadShortcutRules.CommandLineText(ask));
            Assert.Equal("42", rig.Page.FrontCount.Text);

            rig.Window.OpenRack("TOR-1");
            rig.Window.EditPickTowerHere();
            Assert.Single(rig.Door.TowerReads);
            Assert.Equal((PickTowerEditRules.AlreadyOpenText("Torre 3"), false), (rig.Window.ActionMessage, rig.Window.ActionFailed));
        }

        [Fact]
        public void RackPropiedadesOnATowerOpensItsTabPropiedades()
        {
            var rig = new Rig();
            rig.Door.DuringTheRead = read => rig.Door.ReadTower(new PickTowerDesignRead(read.RequestId, "TOR-1", true, "Torre 3", Tower3, null));

            var ask = rig.Door.Ask(RackCadShortcutTarget.RackProperties, "TOR-1");

            Assert.Null(ask.Said);
            Assert.Single(rig.Door.TowerReads);
            Assert.Equal((true, true, PickTowerPageViewModel.PropertiesTabIndex), (rig.Window.IsPickTowerPage, rig.Page.IsEditingTower, rig.Page.SelectedTab));

            // Opened already, nothing is read: its tab is shown over the changes it has.
            rig.Page.SelectedTab = PickTowerPageViewModel.MatrixTabIndex;
            rig.Page.FrontCount.Text = "42";
            rig.Window.ShowPage(RackCadWindowPage.Bom);
            Assert.Null(rig.Door.Ask(RackCadShortcutTarget.RackProperties, "TOR-1").Said);
            Assert.Single(rig.Door.TowerReads);
            Assert.Equal((true, PickTowerPageViewModel.PropertiesTabIndex, "42"), (rig.Window.IsPickTowerPage, rig.Page.SelectedTab, rig.Page.FrontCount.Text));
        }

        [Fact]
        public void UpdateWaitsForTheDrawingOfTheTowerAndItsClosingLetsItGo()
        {
            var rig = new Rig();
            OpenTower(rig);
            rig.Page.FrontCount.Text = "42";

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
        public void TheOfferAndTheHeadOfThePageShowWhatTheyDo()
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
                Button[] head = { page.TowerUpdateButton, page.TowerInsertButton, page.TowerInsertViewButton, page.TowerDiscardButton, page.TowerCopyButton, page.TowerCloseButton };
                string[] Shown() => head.Where(b => b.Visibility == Visibility.Visible).Select(b => (string)b.Content).ToArray();

                // The buttons are over the page, in the order of the other editors, and do not scroll away with it.
                Assert.Equal(new[] { "Actualizar", "Insertar vista…", "Descartar", "Copiar como nueva", "Cerrar el editor" }, Shown());
                Assert.False(page.Tabs.IsAncestorOf(page.TowerUpdateButton));
                Assert.True(page.TowerUpdateButton.TranslatePoint(new Point(), page).Y < page.Tabs.TranslatePoint(new Point(), page).Y);
                Assert.Equal((PickTowerEditRules.EditingText("Torre 3"), "Limpio"), (page.TowerSubText.Text, page.TowerStateText.Text));
                Assert.False(page.TowerUpdateButton.IsEnabled);
                rig.Page.FrontCount.Text = "42";
                Lay(view);
                Assert.Equal((true, "Modificado"), (page.TowerUpdateButton.IsEnabled, page.TowerStateText.Text));

                page.TowerUpdateButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Single(rig.Door.Updates);
                rig.Door.UpdatedTower(new PickTowerUpdated(rig.Door.Updates[0].RequestId, "TOR-1", true, "ok", "Torre 3", 9, 0));
                Lay(view);

                Click(page.TowerInsertViewButton);
                Lay(view);
                Assert.Equal((Visibility.Visible, Visibility.Visible, true), (page.TowerInsertPanel.Visibility, page.TowerOnlyMissing.Visibility, page.TowerOnlyMissing.IsChecked));
                rig.Page.FrontCount.Text = "43";
                Click(page.TowerCloseButton);
                Lay(view);
                Assert.Equal((Visibility.Collapsed, Visibility.Visible), (page.TowerInsertPanel.Visibility, page.TowerCloseConfirmPanel.Visibility));
                Click(page.TowerCloseNoButton);
                Click(page.TowerCopyButton);
                Lay(view);
                Assert.Equal(new[] { "Actualizar", "Insertar en el dibujo…", "Descartar" }, Shown());
                Assert.False(page.TowerUpdateButton.IsEnabled);
            });
        }
    }
}
