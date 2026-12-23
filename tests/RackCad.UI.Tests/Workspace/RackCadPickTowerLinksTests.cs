#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-79 Lote 8 (ADR-0079): the page «Torre de picking» takes the variables and the templates of the drawing, with the boundaries of the other
    /// editors: a new tower asks for them, one of the drawing opens with the values they give now, «Volver a abrir» takes new ones, the template
    /// of cabecera gives the type and, when it has one, the height; «Actualizar todo» writes the tower with the rest.
    /// </summary>
    public sealed partial class RackCadPickTowerLinksTests
    {
        private static readonly SessionId Session = new(7);

        private static readonly Lazy<RackCatalog> Catalog = new(UiSupport.LoadCatalogSafe);

        private static ProjectVariableDocument Variable(int n, string name, VariableType type, double? value, string? text = null) => new ProjectVariableDocument
        {
            VariableId = "3c9d1e2f-4c6e-4a7d-9b8f-0e2c4a6b8d" + n.ToString("00"), Name = name, Type = type.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = text == null ? "literal" : "choice", Value = value, Text = text },
        };

        /// <summary>FONDO (44 in), ALTO (189 in), N (30), T (8), SI (yes) and TIPO (formed).</summary>
        private static ProjectVariablesReadResult Register(double fondo = 44, double alto = 189, double n = 30, double t = 8, bool yes = true)
            => Variables(Variable(1, "FONDO", VariableType.Length, fondo), Variable(2, "ALTO", VariableType.Length, alto), Variable(3, "N", VariableType.Number, n),
                Variable(4, "T", VariableType.Number, t), Variable(5, "SI", VariableType.Boolean, yes ? 1.0 : 0.0),
                Variable(6, "TIPO", VariableType.ChoiceHeaderType, null, nameof(FrameConstruction.Formed)));

        private sealed class TowerDoor : IRackCadPickTowerDoorPort, IRackCadVariablesDoorPort, IRackCadTemplatesDoorPort, IRackCadUpdateAllDoorPort
        {
            public List<PickTowerInsertRequest> Inserts { get; } = new();

            public List<PickTowerUpdateRequest> Updates { get; } = new();

            public List<RackDoorRequest> TowerReads { get; } = new();

            public List<VariablesDoorRequest> VariablesReads { get; } = new();

            public List<VariablesDoorWrite> VariablesWrites { get; } = new();

            public List<TemplatesDoorRequest> TemplatesReads { get; } = new();

            public List<UpdateAllWrite> UpdateAlls { get; } = new();

            public List<long> Abandoned { get; } = new();

            public RackCadClassicResult VariablesAnswer { get; set; } = RackCadClassicResult.Started();

            public event Action<RackDesignRead>? DesignRead { add { } remove { } }

            public event Action<RackDesignWritten>? DesignWritten { add { } remove { } }

            public event Action<long>? RequestStarted { add { } remove { } }

            public event Action<PickTowerInserted>? PickTowerInserted;

            public event Action<PickTowerDesignRead>? PickTowerRead;

            public event Action<PickTowerUpdated>? PickTowerUpdated;

            public event Action<VariablesDoorRead>? VariablesRead;

            public event Action<VariablesDoorWritten>? VariablesWritten;

            public event Action<TemplatesDoorRead>? TemplatesRead;

            public event Action<TemplatesDoorWritten>? TemplatesWritten { add { } remove { } }

            public event Action<UpdateAllWritten>? UpdateAllWritten;

            public RackCadClassicResult RequestDesign(RackDoorRequest request) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestPickTowerInsert(PickTowerInsertRequest request) => Take(Inserts, request);

            public RackCadClassicResult RequestPickTowerDesign(RackDoorRequest request) => Take(TowerReads, request);

            public RackCadClassicResult RequestPickTowerUpdate(PickTowerUpdateRequest request) => Take(Updates, request);

            public RackCadClassicResult RequestVariables(VariablesDoorRequest request)
            {
                VariablesReads.Add(request);
                return VariablesAnswer;
            }

            public RackCadClassicResult RequestVariablesUpdate(VariablesDoorWrite write) => Take(VariablesWrites, write);

            public RackCadClassicResult RequestTemplates(TemplatesDoorRequest request) => Take(TemplatesReads, request);

            public RackCadClassicResult RequestTemplatesWrite(TemplatesDoorWrite write) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestUpdateAll(UpdateAllWrite write) => Take(UpdateAlls, write);

            public void Abandon(long requestId) => Abandoned.Add(requestId);

            private static RackCadClassicResult Take<T>(List<T> list, T request)
            {
                list.Add(request);
                return RackCadClassicResult.Started();
            }

            public void AnswerVariables(ProjectVariablesReadResult register) =>
                VariablesRead?.Invoke(new VariablesDoorRead(VariablesReads.Last().RequestId, true, register, Array.Empty<ProjectVariableScanEntry>(), null, null));

            public void RefuseVariables(string reason) => VariablesRead?.Invoke(VariablesDoorRead.Refused(VariablesReads.Last().RequestId, reason));

            public void AnswerVariablesWrite() =>
                VariablesWritten?.Invoke(new VariablesDoorWritten(VariablesWrites.Last().RequestId, true, "ok", RegistryWritten: true));

            public void AnswerTemplates(params DrawingCabeceraTemplate[] templates) =>
                TemplatesRead?.Invoke(new TemplatesDoorRead(TemplatesReads.Last().RequestId,
                    new DrawingTemplatesSnapshot(null, templates.Select(t => new DrawingTemplateEntry(t, Array.Empty<TemplateRackUse>())).ToList(), null, "f")));

            /// <summary>I-79 Lote 16: the templates of frames and beams of the drawing, with no cabecera template.</summary>
            public void AnswerSteelTemplates(IEnumerable<RackCad.Domain.Systems.SteelFrames.SteelFrameTemplate> frames, IEnumerable<RackCad.Domain.Systems.SteelBeams.SteelBeamTemplate> beams) =>
                TemplatesRead?.Invoke(new TemplatesDoorRead(TemplatesReads.Last().RequestId, new DrawingTemplatesSnapshot(null, Array.Empty<DrawingTemplateEntry>(), null, "f")
                {
                    Frames = frames.Select(t => new RackCad.Application.Systems.SteelFrames.SteelFrameTemplateEntry(t, Array.Empty<RackCad.Application.Systems.SteelFrames.SteelFrameOfDrawing>())).ToList(),
                    Beams = beams.Select(t => new RackCad.Application.Systems.SteelBeams.SteelBeamTemplateEntry(t, Array.Empty<RackCad.Application.Systems.SteelBeams.SteelBeamOfDrawing>())).ToList(),
                }));

            public void RefuseTemplates() =>
                TemplatesRead?.Invoke(new TemplatesDoorRead(TemplatesReads.Last().RequestId,
                    new DrawingTemplatesSnapshot("no se leen.", Array.Empty<DrawingTemplateEntry>(), null, null)));

            public void AnswerTower(PickTowerRack rack, ProjectVariablesReadResult? register, params DrawingCabeceraTemplate[] templates) =>
                PickTowerRead?.Invoke(new PickTowerDesignRead(TowerReads.Last().RequestId, "TOR-1", true, rack.Name, rack, null) { Variables = register, Templates = templates });

            public void AnswerUpdate() => PickTowerUpdated?.Invoke(new PickTowerUpdated(Updates.Last().RequestId, "TOR-1", true, "ok", "Torre 3", 9, 0));

            public void AnswerRead(PickTowerDesignRead read) => PickTowerRead?.Invoke(read);

            public void AnswerUpdate(PickTowerUpdated answer) => PickTowerUpdated?.Invoke(answer);

            public void AnswerInsert(PickTowerInserted answer) => PickTowerInserted?.Invoke(answer);

            public void AnswerUpdateAll(UpdateAllWritten answer) => UpdateAllWritten?.Invoke(answer);
        }

        private sealed class Rig
        {
            public Rig(Func<RackCatalog>? catalog = null)
            {
                Host = new WorkspacePortDouble { Snapshot = WorkspacePanelFixtures.Ready(session: 7) };
                Summary = new WorkspaceBrowserSummaryPortDouble
                {
                    ListResponder = (_, _) => BrowserRackList.Ready(new[] { new BrowserRackListEntry("TOR-1", "Torre 3", "picktower", new[] { "corte" }) }),
                };
                var panel = new WorkspacePanelViewModel(Host, _ => { }, new WorkspaceNavigationPortDouble(), Summary, new WorkspacePilotEditPortDouble());
                Window = new RackCadWindowViewModel(panel, null, null, Door, catalog ?? (() => Catalog.Value));
                Window.Refresh();
            }

            public WorkspacePortDouble Host { get; }

            public WorkspaceBrowserSummaryPortDouble Summary { get; }

            public TowerDoor Door { get; } = new();

            public RackCadWindowViewModel Window { get; }

            public PickTowerPageViewModel Page => Window.PickTower;

            public void Present(long session)
            {
                Host.Snapshot = WorkspacePanelFixtures.Ready(session: session);
                Window.Refresh();
            }

            /// <summary>«Nuevo › Torre de picking», with the variables of the drawing read.</summary>
            public PickTowerPageViewModel New(ProjectVariablesReadResult? register = null)
            {
                Window.OpenPickTowerPage();
                Door.AnswerVariables(register ?? Register());
                return Page;
            }

            /// <summary>«Editar aquí» of TOR-1, answered.</summary>
            public PickTowerPageViewModel Open(PickTowerRack rack, ProjectVariablesReadResult? register, params DrawingCabeceraTemplate[] templates)
            {
                Window.OpenRack("TOR-1");
                Window.EditPickTowerHere();
                Door.AnswerTower(rack, register, templates);
                return Page;
            }
        }

        private static PickTowerRack Tower3 => PickTowerExample.Create() with { Name = "Torre 3" };

        private static void Put(PickTowerField field, string text)
        {
            Assert.True(field.HasLink, field.Name + " no acepta variables.");
            field.Text = text;
            Assert.True(string.IsNullOrEmpty(field.Linked.Error), field.Name + ": " + field.Linked.Error);
        }

        /// <summary>The tower of the drawing with those links, as the page itself writes them.</summary>
        private static PickTowerRack Linked(Action<PickTowerPageViewModel> links)
        {
            var page = new Rig().New();
            links(page);
            return page.Rack! with { Name = "Torre 3" };
        }

        private static DrawingCabeceraTemplate Template(string id = "t1", string name = "Reforzada", double height = 360, bool eachPost = false)
        {
            var post = Catalog.Value.PostProfiles.First().Id;
            return new DrawingCabeceraTemplate
            {
                Id = id, Name = name, EachPostHeight = eachPost,
                Cabecera = new RackFrameConfigurationFactory(Catalog.Value).Build(RackFrameTemplateCatalog.FindStandardOrDefault(), post, height, 36.0),
            };
        }

        // ------------------------------------------------------------------ a new tower

        [Fact]
        public void ANewTowerAsksForTheVariablesOnceAndItsFieldsTakeThem()
        {
            var rig = new Rig();
            rig.Window.OpenPickTowerPage();
            Assert.Equal(Session, Assert.Single(rig.Door.VariablesReads).Session);
            Assert.False(rig.Page.HeaderDepth.HasLink); // until they come its boxes are the plain ones

            rig.Door.AnswerVariables(Register());
            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.All(new[] { rig.Page.FrontCount, rig.Page.FrontWidth, rig.Page.PalletFront, rig.Page.PalletDepth, rig.Page.PalletHeight, rig.Page.HeadersA, rig.Page.HeadersB,
                rig.Page.HeaderDepth, rig.Page.SeparatorDepth, rig.Page.Height, rig.Page.TunnelWidth, rig.Page.TunnelClear, rig.Page.TunnelBeam, rig.Page.CrossTunnelBeam,
                rig.Page.UpperHeaderDepth, rig.Page.Width, rig.Page.Pallets, rig.Page.Levels[0].Elevation }, field => Assert.True(field.HasLink, field.Name));
            Assert.Equal(("Nueva, sin insertar", false), (rig.Page.StateText, rig.Page.IsDirty));

            // The numbers are typed in the same boxes, and a variable or a formula after «=».
            Put(rig.Page.HeaderDepth, "=FONDO");
            Assert.Equal((44.0, "=FONDO", "1.12 m"), (rig.Page.Rack!.HeaderDepth, rig.Page.HeaderDepth.Text, rig.Page.HeaderDepth.MetersText));
            Assert.Equal(("Variable de proyecto «FONDO»", true), (rig.Page.HeaderDepth.Linked.SourceLine, rig.Page.HeaderDepth.Linked.ShowsUnlink));
            Put(rig.Page.SeparatorDepth, "=FONDO / 2 + 18");
            Assert.Equal(40.0, rig.Page.Rack!.SeparatorDepth);
            Put(rig.Page.PalletHeight, "50");
            Assert.Equal((50.0, "50"), (rig.Page.Rack!.PalletHeight, rig.Page.PalletHeight.Text));

            // It goes with the tower, links and all.
            rig.Page.Insert();
            Assert.Equal(new[] { PickTowerLinkedProperties.HeaderDepth, PickTowerLinkedProperties.SeparatorDepth }.Select(id => id.Value).OrderBy(id => id),
                rig.Door.Inserts.Single().Rack.ValueLinks.Keys.OrderBy(id => id));

            // «Desvincular»: the number stays.
            rig.Door.AnswerInsert(PickTowerDoorRules.Cancelled(rig.Door.Inserts.Single().RequestId, null, false));
            Assert.True(rig.Page.HeaderDepth.Linked.Unlink());
            Assert.Equal(("44", 1), (rig.Page.HeaderDepth.Text, rig.Page.Rack!.ValueLinks.Count));
        }

        // A level, the pallets of the cells chosen and the width of a front, each with its own variable; and what a list and a box carry.
        [Fact]
        public void TheLevelsTheCellsTheListsAndTheBoxesTakeVariablesToo()
        {
            var page = new Rig().New();

            Put(page.Levels[1].Elevation, "=ALTO");
            Assert.Equal(189, page.Rack!.Levels[1]);
            page.ChooseLevel(1, extend: false);
            Put(page.Pallets, "=T");
            Assert.Equal(("PB 8", "PB 8"), (page.MatrixCell(1, 1).Text, page.MatrixCell(34, 1).Text));
            page.ChooseCell(2, 1, extend: false);
            Put(page.Pallets, "7"); // a number typed in one cell takes only that one out
            Assert.Equal(("PB 7", "PB 8"), (page.MatrixCell(2, 1).Text, page.MatrixCell(3, 1).Text));
            Put(page.Width, "=FONDO + 10");
            Assert.Equal(54, page.Rack!.WidthOf(page.Rack.FrontAt(2)));

            Put(page.FrontCount, "=N + 4");
            Assert.Equal(34, page.MatrixFronts);

            // «Variable…» of the list, and the one beside a box: both are then given.
            var type = page.HeaderChoices[0];
            type.SelectedValue = type.Options.Single(o => o.Label == "Variable…").Value;
            type.Variable.Type("=TIPO");
            Assert.True(type.Variable.CommitByEnter(), type.Variable.Error);
            Assert.Equal(FrameConstruction.Formed, page.Rack!.Construction);
            page.DrawPalletsLink.Open();
            page.DrawPalletsLink.Type("=SI");
            Assert.True(page.DrawPalletsLink.CommitByEnter(), page.DrawPalletsLink.Error);
            Assert.False(page.CanWriteDrawPallets);

            // A level taken away: the link of the one over it follows it.
            page.RemoveLevel(page.Levels[0]);
            Assert.Equal(("=ALTO", 189.0), (page.Levels[0].Elevation.Text, page.Rack!.Levels[0]));
        }

        [Fact]
        public void WithoutVariablesThePageKeepsItsNumbersAndSaysWhy()
        {
            var rig = new Rig();
            rig.Window.OpenPickTowerPage();
            rig.Door.RefuseVariables("el registro no se lee.");
            Assert.Equal(("No se leyeron las variables del dibujo: el registro no se lee.", true), (rig.Page.StatusText, rig.Page.StatusFailed));
            Assert.False(rig.Page.HeaderDepth.HasLink);
            rig.Page.HeaderDepth.Text = "42";
            Assert.Equal(42, rig.Page.Rack!.HeaderDepth);

            // A floor may have no joists, a tower not zero fronts: the plain boxes have the limits of the linked ones.
            rig.Page.FloorJoists.Text = "0";
            Assert.Equal((0, false), (rig.Page.Rack!.Floors.Joists, rig.Page.FloorJoists.HasProblem));
            rig.Page.FloorJoists.Text = "21";
            Assert.Equal("escribe un número entero de 0 a 20.", rig.Page.FloorJoists.Problem);
            rig.Page.FloorJoists.Text = "3";
            var fronts = rig.Page.FrontCount.Text;
            rig.Page.FrontCount.Text = "0";
            Assert.StartsWith("escribe un número entero de 1 a ", rig.Page.FrontCount.Problem, StringComparison.Ordinal);
            rig.Page.FrontCount.Text = fronts;

            // It is not asked over and over (the templates are asked next), only when the page is shown again.
            rig.Window.Refresh();
            rig.Door.AnswerTemplates();
            rig.Window.Refresh();
            Assert.Equal((1, 1), (rig.Door.VariablesReads.Count, rig.Door.TemplatesReads.Count));
            rig.Window.ShowPage(RackCadWindowPage.Bom);
            rig.Window.OpenPickTowerPage();
            rig.Door.AnswerVariables(Register());
            Assert.Equal(("42", true), (rig.Page.HeaderDepth.Text, rig.Page.HeaderDepth.HasLink));

            // «Dejar de esperar» is not a failure, and AutoCAD is told.
            var waiting = new Rig();
            waiting.Window.OpenPickTowerPage();
            waiting.Window.StopWaiting();
            Assert.Equal((1, false, false), (waiting.Door.Abandoned.Count, waiting.Page.StatusFailed, waiting.Window.IsWaitingForAutoCad));
        }

        [Fact]
        public void AnotherDrawingGivesItsVariablesToTheNewTower()
        {
            var rig = new Rig();
            rig.New();
            Put(rig.Page.HeaderDepth, "=FONDO");
            rig.Window.Refresh();
            rig.Door.AnswerTemplates();

            rig.Present(8);
            Assert.Equal(new SessionId(8), rig.Door.TemplatesReads.Last().Session);
            rig.Door.RefuseTemplates();
            rig.Window.Refresh();
            Assert.Equal(new SessionId(8), rig.Door.VariablesReads.Last().Session);
            rig.Door.AnswerVariables(Register(fondo: 46));
            Assert.Equal((46.0, "=FONDO"), (rig.Page.Rack!.HeaderDepth, rig.Page.HeaderDepth.Text));
            Assert.Equal("El valor de lo que gobierna el fondo de cabecera cambió: el borrador ya los tiene.", rig.Page.StatusText);

            // Templates that could not be read are not asked after every command of AutoCAD.
            for (var i = 0; i < 3; i++) rig.Window.Refresh();
            Assert.Equal((2, 2), (rig.Door.VariablesReads.Count, rig.Door.TemplatesReads.Count));
        }

        // Review of Lote 8: what is typed is of all the headers; a variable that moves leaves the ones changed in «Avanzado».
        [Fact]
        public void AVariableThatMovesLeavesWhatAvanzadoChangedByHand()
        {
            var rig = new Rig();
            var page = rig.New();
            page.ChangeBothSides = false;
            page.Modules[0].Depth.Text = "50";
            Put(page.HeaderDepth, "42");
            Assert.Equal((42.0, false), (page.Layout.Modules[0].Depth, page.HasOwnDepths));

            Put(page.HeaderDepth, "=FONDO");
            page.Modules[2].Depth.Text = "50";
            Put(page.Levels[1].Elevation, "=ALTO");
            Assert.Equal((44.0, 50.0), (page.Layout.Modules[0].Depth, page.Layout.Modules[2].Depth));
            page.TakeVariables(Register(alto: 195), Session);
            Assert.Equal((195.0, 44.0, 50.0), (page.Rack!.Levels[1], page.Layout.Modules[0].Depth, page.Layout.Modules[2].Depth));
            page.TakeVariables(Register(fondo: 46, alto: 195), Session);
            Assert.Equal((46.0, 50.0), (page.Layout.Modules[0].Depth, page.Layout.Modules[2].Depth));
        }

        // Review of Lote 8: a register this version cannot use was read again after every command of AutoCAD, without an end.
        [Fact]
        public void ARegisterThatCannotBeUsedIsAskedOnceAndThePageSaysWhy()
        {
            var rig = new Rig();
            rig.Window.OpenPickTowerPage();
            rig.Door.AnswerVariables(Variables(Variable(1, "FONDO", VariableType.Length, 44), Variable(1, "OTRA", VariableType.Length, 50)));
            Assert.StartsWith("No se leyeron las variables del dibujo: ", rig.Page.StatusText, StringComparison.Ordinal);
            Assert.True(rig.Page.StatusFailed);
            Assert.False(rig.Page.HeaderDepth.HasLink);
            rig.Window.Refresh();
            rig.Door.AnswerTemplates();
            for (var i = 0; i < 12; i++) rig.Window.Refresh();
            Assert.Equal((1, 1), (rig.Door.VariablesReads.Count, rig.Door.TemplatesReads.Count));

            rig.Window.ShowPage(RackCadWindowPage.Bom);
            rig.Window.OpenPickTowerPage();
            rig.Door.AnswerVariables(Register());
            Assert.True(rig.Page.HeaderDepth.HasLink);
        }

        // Review of Lote 8: the notice of a variable the other drawing lacks goes when its field is right, and not before.
        [Fact]
        public void TheNoticeOfABrokenVariableGoesWhenItsFieldsAreRight()
        {
            var rig = new Rig();
            var page = rig.New();
            Put(page.HeaderDepth, "=FONDO");
            Put(page.SeparatorDepth, "=FONDO");
            rig.Window.Refresh();
            rig.Door.AnswerTemplates();
            rig.Present(8);
            rig.Door.RefuseTemplates();
            rig.Window.Refresh();
            rig.Door.AnswerVariables(ProjectVariablesReadResult.Absent());
            const string Broken = "Una variable de esta torre ya no da su valor: ";
            Assert.StartsWith(Broken, page.StatusText, StringComparison.Ordinal);
            Assert.True(page.StatusFailed);

            // Back in the drawing that has it: nothing to repair, and it is broken again in the other one.
            rig.Present(7);
            for (var i = 0; i < 3 && rig.Door.VariablesReads.Last().Session != Session; i++) Settle();
            rig.Door.AnswerVariables(Register());
            Assert.Equal((string.Empty, 44.0, "=FONDO"), (page.StatusText, page.Rack!.HeaderDepth, page.HeaderDepth.Text));
            rig.Present(8);
            for (var i = 0; i < 3 && rig.Door.VariablesReads.Last().Session == Session; i++) Settle();
            rig.Door.AnswerVariables(ProjectVariablesReadResult.Absent());
            Assert.StartsWith(Broken, page.StatusText, StringComparison.Ordinal);
            void Settle() // the templates of that drawing go first when the window asks for them
            {
                rig.Door.RefuseTemplates();
                rig.Window.Refresh();
            }

            page.HeaderDepth.Text = "44";
            Assert.StartsWith(Broken, page.StatusText, StringComparison.Ordinal);
            page.FrontWidth.Text = "97";
            Assert.StartsWith(Broken, page.StatusText, StringComparison.Ordinal);
            page.SeparatorDepth.Text = "40";
            Assert.Equal((string.Empty, 0, 44.0, 40.0), (page.StatusText, page.Rack!.ValueLinks.Count, page.Rack.HeaderDepth, page.Rack.SeparatorDepth));
        }

        // ------------------------------------------------------------------ a tower of the drawing

        [Fact]
        public void ATowerOpensWithTheNumbersItsVariablesGiveNow()
        {
            var stored = Linked(page =>
            {
                Put(page.HeaderDepth, "=FONDO");
                Put(page.Levels[1].Elevation, "=ALTO");
            });

            var same = new Rig().Open(stored, Register());
            Assert.Equal(("Limpio", "=FONDO", "=ALTO"), (same.StateText, same.HeaderDepth.Text, same.Levels[1].Elevation.Text));

            var rig = new Rig();
            var page = rig.Open(stored, Register(fondo: 46));
            Assert.Equal(("Modificado", 46.0), (page.StateText, page.Rack!.HeaderDepth));
            Assert.Equal("El valor de lo que gobierna el fondo de cabecera cambió: el borrador ya los tiene.", page.StatusText);
            page.UpdateTower();
            Assert.Equal((46.0, 2), (rig.Door.Updates.Single().Rack.HeaderDepth, rig.Door.Updates.Single().Rack.ValueLinks.Count));
            rig.Door.AnswerUpdate();
            Assert.Equal(("Limpio", "=FONDO"), (page.StateText, page.HeaderDepth.Text));

            // A variable that is not there any more: nothing opens, and it says where to repair it.
            var gone = new Rig();
            gone.Open(stored, ProjectVariablesReadResult.Absent());
            Assert.False(gone.Page.IsEditingTower);
            Assert.StartsWith("No se pudo abrir la torre: ", gone.Window.ActionMessage);
            Assert.EndsWith(" Repáralo en «Variables».", gone.Window.ActionMessage);
        }

        // «Variables» wrote the register: a tower that is not in the drawing offers «Volver a abrir»; one of the drawing with changes blocks it.
        [Fact]
        public void VariablesReachesTheTower()
        {
            var rig = new Rig();
            var page = rig.New();
            Put(page.HeaderDepth, "=FONDO");
            rig.Window.ShowPage(RackCadWindowPage.Variables);
            rig.Door.AnswerVariables(Register());
            var variables = rig.Window.VariablesPage!;
            variables.InspectorDefinition = "48";
            variables.CommitInspectorDefinition();
            variables.RequestWrite();
            rig.Door.AnswerVariablesWrite();
            rig.Window.Refresh();
            rig.Window.OpenPickTowerPage();
            if (page.OffersReopen) page.Reopen();
            rig.Door.AnswerVariables(Register(fondo: 48));
            Assert.Equal((48.0, "=FONDO", false), (page.Rack!.HeaderDepth, page.HeaderDepth.Text, page.OffersReopen));
        }

        // ------------------------------------------------------------------ «Plantilla de cabecera»

        private static SelectiveChoiceItem TemplateList(PickTowerPageViewModel page) => page.HeaderChoices.Single(c => c.Key == "cabeceraTemplate");

        private static void Choose(PickTowerPageViewModel page, string name) =>
            TemplateList(page).SelectedValue = TemplateList(page).Options.Single(o => o.Label == name).Value;

        [Fact]
        public void TheTowerTakesATemplateOfTheDrawingThatGivesItsTypeAndItsHeight()
        {
            var rig = new Rig();
            rig.New();
            rig.Window.Refresh(); // the templates are asked once the variables came
            rig.Door.AnswerTemplates(Template(), Template("t2", "Alta", 400, eachPost: true), Template("t3", "Baja", 120));
            var page = rig.Page;
            Assert.Equal(new[] { "Calculadas", "Alta", "Baja", "Reforzada" }, TemplateList(page).Options.Select(o => o.Label).ToArray());

            // Of the other type: refused, as in the other editors.
            Choose(page, "Reforzada");
            Assert.Null(page.Rack!.CabeceraTemplate);
            Assert.NotEqual(string.Empty, TemplateList(page).Error);
            page.HeaderChoices[0].SelectedValue = nameof(FrameConstruction.Formed);

            Choose(page, "Reforzada");
            Assert.Equal(string.Empty, TemplateList(page).Error);
            Assert.Equal(("t1", FrameConstruction.Formed, 360.0), (page.Rack!.CabeceraTemplate!.Id, page.Rack.Construction, page.Rack.Height));
            Assert.Equal((false, "360", "La da la plantilla «Reforzada»."), (page.Height.IsEnabled, page.Height.Text + page.Height.Placeholder, page.Height.Note));
            Assert.True(page.HeaderChoices[0].IsReadOnly);

            // One with the height of each post: the levels give it again.
            Choose(page, "Alta");
            Assert.Equal((324.0, true), (page.Rack!.Height, page.Height.IsEnabled));

            // One below the loads is refused in the list, and the tower stays as it was.
            Choose(page, "Baja");
            Assert.NotEqual(string.Empty, TemplateList(page).Error);
            Assert.Equal("t2", page.Rack!.CabeceraTemplate.Id);

            Choose(page, "Calculadas");
            Assert.Null(page.Rack!.CabeceraTemplate);
            Assert.False(page.HeaderChoices[0].IsReadOnly);
        }

        [Fact]
        public void ATowerOfTheDrawingBringsTheTemplatesOfItsDrawingAndKeepsItsOwn()
        {
            var rig = new Rig();
            var page = rig.Open(Tower3 with { Construction = FrameConstruction.Formed }, Register(), Template());
            Choose(page, "Reforzada");
            page.UpdateTower();
            Assert.Equal("t1", rig.Door.Updates.Single().Rack.CabeceraTemplate.Id);
            rig.Door.AnswerUpdate();
            Assert.Equal(("Limpio", "t1"), (page.StateText, page.Rack!.CabeceraTemplate.Id));

            // Opened where the drawing does not have it: the tower keeps the one it uses.
            var other = new Rig().Open(page.Rack! with { Name = "Torre 3" }, Register());
            Assert.Equal(new[] { "Calculadas", "Reforzada" }, TemplateList(other).Options.Select(o => o.Label).ToArray());
            Assert.Equal("Limpio", other.StateText);
        }

        // ------------------------------------------------------------------ «Actualizar todo»

        // Review of Lote 8: the page stayed «Escribiendo» for ever.
        [Fact]
        public void ADrawingClosedDuringActualizarTodoLetsThePageGo()
        {
            var rig = new Rig();
            var page = rig.Open(Tower3, Register());
            page.FrontCount.Text = "42";
            rig.Window.RequestUpdateAll();
            Assert.Equal("Escribiendo", page.StateText);

            rig.Summary.Dead.Add(Session);
            rig.Present(8);
            Assert.Contains(rig.Door.UpdateAlls.Single().RequestId, rig.Door.Abandoned);
            rig.Door.RefuseTemplates(); // the ones of the other drawing, where it is a new tower now
            Assert.Equal((false, false, false), (rig.Window.IsWaitingForAutoCad, page.IsWaiting, page.IsEditingTower));
            Assert.Equal(("42", true, "Nueva · modificada"), (page.FrontCount.Text, page.CanInsert, page.StateText));
        }

        [Fact]
        public void ActualizarTodoWritesTheTowerOpened()
        {
            var rig = new Rig();
            var page = rig.Open(Tower3, Register());
            page.FrontCount.Text = "42";
            Assert.Equal(string.Empty, rig.Window.UpdateAllBlockedText);

            rig.Window.RequestUpdateAll();
            var item = Assert.Single(Assert.Single(rig.Door.UpdateAlls).Items);
            Assert.Equal((UpdateAllSystem.PickTower, "TOR-1", true, 42), (item.System, item.RackId, item.IsWellFormed, item.PickTower.Rack.Fronts.Count));
            Assert.Equal(("Escribiendo", false), (page.StateText, page.CanUpdate));
            Assert.Empty(rig.Door.Updates);

            var id = rig.Door.UpdateAlls[0].RequestId;
            rig.Door.AnswerUpdateAll(new UpdateAllWritten(id, true, "Se escribió todo.", new[]
            {
                new UpdateAllItemResult(UpdateAllSystem.PickTower, "TOR-1", "Torre 3", UpdateAllOutcome.Applied, null,
                    new RackDesignWritten(id, "TOR-1", true, "AutoCAD volvió a dibujar la torre «Torre 3» en su lugar.", "Torre 3")),
            }));
            Assert.Equal(("Limpio", false), (page.StateText, page.IsWaiting));

            // Not written: the changes stay.
            page.FrontCount.Text = "43";
            rig.Window.RequestUpdateAll();
            id = rig.Door.UpdateAlls[1].RequestId;
            rig.Door.AnswerUpdateAll(new UpdateAllWritten(id, false, "No se escribió nada.", new[]
            {
                new UpdateAllItemResult(UpdateAllSystem.PickTower, "TOR-1", "Torre 3", UpdateAllOutcome.Failed, "la capa está bloqueada."),
            }));
            Assert.Equal(("Modificado", "43", true), (page.StateText, page.FrontCount.Text, page.StatusFailed));

            // One with errors stops it, and says which one.
            page.HeaderDepth.Text = "1";
            Assert.False(page.IsValid);
            Assert.Contains("Torre 3", rig.Window.UpdateAllBlockedText);
        }

        // ------------------------------------------------------------------ the view (WPF in STA, no window shown)

        private static IEnumerable<T> Descendants<T>(DependencyObject root)
            where T : DependencyObject
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is T match) yield return match;
                foreach (var nested in Descendants<T>(child)) yield return nested;
            }
        }

        private static void Lay(FrameworkElement view)
        {
            view.Measure(new Size(1100, 1800));
            view.Arrange(new Rect(0, 0, 1100, 1800));
            view.UpdateLayout();
            view.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Loaded); // a template just applied binds in its own turn (review of Lote 9)
            view.UpdateLayout();
        }

        // «…debería de indicar que es en in la que se introduce»: each box of a measure has its «in», and the linked ones are the ones of the other editors.
        [Fact]
        public void TheBoxesSayTheirUnitAndBecomeLinkable()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new PickTowerPageView(rig.Page);
                rig.Page.SelectedTab = PickTowerPageViewModel.RackTabIndex;
                Lay(view);

                string[] Boxes() => Descendants<TextBox>(view.TowerPageScroll).Where(b => b.IsVisibleIn(view)).Select(b => b.Text).ToArray();
                int Units() => Descendants<TextBlock>(view.TowerPageScroll).Count(t => t.Text == "in" && t.IsVisibleIn(view));
                var plain = Boxes();
                Assert.Equal(20, Units()); // 14 measures, the 3 levels and the floor of each one
                Assert.Empty(Descendants<SelectiveLinkedFieldControl>(view.TowerPageScroll));
                Assert.Contains(Descendants<TextBlock>(view.TowerPageScroll), t => t.Text == "324" && t.IsVisibleIn(view)); // the calculated height, in its empty box

                rig.New();
                Lay(view);
                Assert.Equal(20, Units());
                Assert.True(Descendants<SelectiveLinkedFieldControl>(view.TowerPageScroll).Count() >= 17);
                Assert.Equal(plain, Boxes());

                // The line of its variable under the row, with «Desvincular».
                Put(rig.Page.HeaderDepth, "=FONDO");
                Lay(view);
                Assert.Contains(Descendants<TextBlock>(view.TowerPageScroll), t => t.Text == "Variable de proyecto «FONDO»" && t.IsVisibleIn(view));
                var unlink = Descendants<Button>(view.TowerPageScroll).Single(b => (string)b.Content == "Desvincular" && b.IsVisibleIn(view));
                unlink.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                Assert.Equal("44", rig.Page.HeaderDepth.Text);
            });
        }
    }

    internal static class PickTowerViewProbe
    {
        /// <summary>Nothing from the element up to <paramref name="root"/> is collapsed: it is on the page, though no window shows it.</summary>
        public static bool IsVisibleIn(this UIElement element, Visual root)
        {
            for (DependencyObject at = element; at != null && !ReferenceEquals(at, root); at = VisualTreeHelper.GetParent(at))
                if (at is UIElement { Visibility: not Visibility.Visible }) return false;
            return true;
        }
    }
}
