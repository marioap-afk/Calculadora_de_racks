#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-78 (Lote 2): «Nuevo › Mezzanine» of the RackCad window: the card and RACKMEZZANINE open the page; the page reads its fields and its
    /// table of accesses into a floor, says what is wrong, counts its pieces and previews its plan; «Insertar en el dibujo…» is a request of
    /// the door with the rules of «Perfil estructural» and «Torre de picking» (RACKMEZZANINEINSERTAR). Nothing is saved.
    /// </summary>
    public class RackCadMezzaninePageTests
    {
        private static readonly SessionId Session = new(7);

        private sealed class MezzanineDoor : IRackCadMezzanineDoorPort, IRackCadShortcutPort
        {
            public List<MezzanineInsertRequest> Inserts { get; } = new();

            public List<long> Abandoned { get; } = new();

            public List<RackDoorRequest> DesignReads { get; } = new();

            public RackCadClassicResult Answer { get; set; } = RackCadClassicResult.Started();

            /// <summary>What AutoCAD does during the call: it may take the request and answer before the call returns.</summary>
            public Action<MezzanineInsertRequest>? DuringTheCall { get; set; }

            public event Action<RackDesignRead>? DesignRead { add { } remove { } }

            public event Action<RackDesignWritten>? DesignWritten { add { } remove { } }

            public event Action<long>? RequestStarted;

            public event Action<MezzanineInserted>? MezzanineInserted;

            public event Action<RackCadShortcutAsk>? ShortcutAsked;

            public event Action<RackCadShortcutAsk>? ShortcutDone;

            public RackCadClassicResult RequestDesign(RackDoorRequest request)
            {
                DesignReads.Add(request);
                return RackCadClassicResult.Started();
            }

            public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestMezzanineInsert(MezzanineInsertRequest request)
            {
                Inserts.Add(request);
                DuringTheCall?.Invoke(request);
                return Answer;
            }

            public void Abandon(long requestId) => Abandoned.Add(requestId);

            public void Start(long requestId) => RequestStarted?.Invoke(requestId);

            public void Answered(MezzanineInserted answer) => MezzanineInserted?.Invoke(answer);

            public RackCadShortcutAsk RackMezzanine()
            {
                var ask = new RackCadShortcutAsk(RackCadShortcutTarget.Mezzanine, null!, null!);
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
                    ListResponder = (_, _) => BrowserRackList.Ready(new[] { new BrowserRackListEntry("DIN-1", "Dinámico sur", "dynamic", new[] { "lateral" }) }),
                };
                Panel = new WorkspacePanelViewModel(Host, _ => { }, new WorkspaceNavigationPortDouble(), Summary, new WorkspacePilotEditPortDouble());
                Window = new RackCadWindowViewModel(Panel, Classic, new SettingsDouble(), withDoor ? Door : null, UiSupport.LoadCatalogSafe);
                Window.Refresh();
            }

            public WorkspacePortDouble Host { get; }

            public WorkspaceBrowserSummaryPortDouble Summary { get; }

            public WorkspacePanelViewModel Panel { get; }

            public MezzanineDoor Door { get; } = new();

            public ClassicDouble Classic { get; } = new();

            public RackCadWindowViewModel Window { get; }

            public MezzaninePageViewModel Page => Window.Mezzanine;

            public RackCadNewSystemCard Card => Window.NewSystems.Single(c => c.Action == RackCadClassicAction.Mezzanine);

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

            Assert.Equal("Mezzanine", rig.Card.Title);
            rig.Open();

            Assert.True(rig.Window.IsMezzaninePage);
            Assert.Equal(RackCadWindowPage.Mezzanine, rig.Window.Page);
            Assert.Equal(new[] { RackCadWindowPage.Nuevo }, rig.Window.Sections.Where(s => s.IsActive).Select(s => s.Page).ToArray());
            Assert.Empty(rig.Classic.Runs);
            Assert.Empty(rig.Door.Inserts);
            Assert.False(rig.Window.IsStructuralSectionPage);

            rig.Page.GoHome();
            Assert.True(rig.Window.IsNuevoPage);
            Assert.False(rig.Window.IsMezzaninePage);
        }

        [Fact]
        public void RackMezzanineOpensThePageAndSaysItInTheCommandLine()
        {
            var rig = new Rig();
            rig.Window.ShowPage(RackCadWindowPage.Bom);

            var ask = rig.Door.RackMezzanine();

            Assert.True(ask.Taken);
            Assert.True(rig.Window.IsMezzaninePage);
            Assert.Equal("RackCad: «Nuevo» › «Mezzanine» en la ventana RackCad.", RackCadShortcutRules.CommandLineText(ask));
        }

        [Fact]
        public void TheHelpGoesToThePage()
        {
            var rig = new Rig();
            var row = RackCadHelpViewModel.AllRows.Single(r => r.Command == "RACKMEZZANINE");

            rig.Window.Help.GoTo(row);

            Assert.True(rig.Window.IsMezzaninePage);
        }

        // ------------------------------------------------------------------ the floor

        [Fact]
        public void TheExampleHasNoErrorItsPiecesAndItsPlan()
        {
            var rig = new Rig();

            Assert.False(rig.Page.HasErrors);
            Assert.False(rig.Page.HasWarnings);
            Assert.True(rig.Page.HasDrawing);
            Assert.Equal(2, rig.Page.Accesses.Count);
            Assert.Equal(new[] { 1, 2 }, rig.Page.Accesses.Select(a => a.Number).ToArray());
            Assert.Contains("Barandal · Postes: 24 (a no más de 72\")", rig.Page.TakeoffLines);
            Assert.Contains("Escalera 1 · Peraltes: 18 de 6.67\"", rig.Page.TakeoffLines.Select(l => l.Split(" (")[0]));
            Assert.Same(rig.Page.Floor, rig.Page.Drawing!.Floor);
        }

        [Fact]
        public void AFieldThatIsNotANumberStopsItAndAnAccessThatDoesNotFitIsSaidOnItsRow()
        {
            var rig = new Rig();

            rig.Page.LengthText = "x";
            Assert.True(rig.Page.HasErrors);
            Assert.Contains("Largo: escribe una medida en pulgadas.", rig.Page.Errors);
            Assert.False(rig.Page.HasDrawing);
            Assert.Null(rig.Page.Floor);

            rig.Page.LengthText = "480";
            Assert.True(rig.Page.HasDrawing);

            rig.Page.Accesses[1].OffsetText = "200";
            Assert.True(rig.Page.HasErrors);
            Assert.Contains("no cabe en el lado Derecha", rig.Page.Accesses[1].ErrorText);
            Assert.False(rig.Page.Accesses[0].HasError);

            rig.Page.Accesses[1].OffsetText = "abc";
            Assert.Equal("Acceso 2: la posición no es un número.", rig.Page.Accesses[1].ErrorText);
        }

        [Fact]
        public void TheFieldsOfTheStructureCountOnlyWithItsOwnStructure()
        {
            var rig = new Rig();
            Assert.True(rig.Page.IsStructural);

            rig.Page.ColumnSpanXText = "x";
            Assert.True(rig.Page.HasErrors);

            rig.Page.Support = MezzaninePageViewModel.OptionOf(MezzanineSupport.OnRacks);
            Assert.False(rig.Page.IsStructural);
            Assert.False(rig.Page.HasErrors);
            Assert.Contains(rig.Page.TakeoffLines, l => l.StartsWith("Estructura · Apoyo: sobre racks", StringComparison.Ordinal));
            Assert.DoesNotContain(rig.Page.Drawing!.Plan.Blocks, b => b.BlockName == MezzaninePlan.ColumnBlock);
        }

        [Fact]
        public void ASideWithoutBarandalIsSaidAndTheCountFollows()
        {
            var rig = new Rig();

            rig.Page.GuardrailLeft = false;

            Assert.False(rig.Page.HasErrors);
            Assert.Contains("El lado Izquierda no lleva barandal: confirma que da a un muro o a otra estructura.", rig.Page.Warnings);
            Assert.Contains("Barandal · Postes: 21 (a no más de 72\")", rig.Page.TakeoffLines); // 23 on three sides, two corners shared
        }

        [Fact]
        public void TheTypeOfARowTakesItsDefaultWidthUnlessOneWasTyped()
        {
            var rig = new Rig();
            var gate = rig.Page.Accesses[1];

            gate.Type = MezzaninePageViewModel.OptionOf(MezzanineAccessType.Ladder);
            Assert.Equal("18", gate.WidthText);

            gate.WidthText = "20";
            gate.Type = MezzaninePageViewModel.OptionOf(MezzanineAccessType.Opening);
            Assert.Equal("20", gate.WidthText);

            gate.Side = MezzaninePageViewModel.OptionOf(MezzanineSide.Back);
            Assert.Equal("desde la izquierda", gate.OffsetHint);
        }

        [Fact]
        public void AddRemoveAndTheExampleAgain()
        {
            var rig = new Rig();

            rig.Page.AddAccess();
            Assert.Equal(3, rig.Page.Accesses.Count);
            var added = rig.Page.Accesses[2];
            Assert.Equal("Escalera", added.Type.Label);
            Assert.Equal("Frente", added.Side.Label);
            Assert.Equal("60", added.OffsetText); // after the stair of the example, which ends at 60"
            Assert.False(added.HasError);

            rig.Page.RemoveAccess(rig.Page.Accesses[0]);
            Assert.Equal(new[] { 1, 2 }, rig.Page.Accesses.Select(a => a.Number).ToArray());

            rig.Page.NameText = "Otro";
            rig.Page.ResetExample();
            Assert.Equal("MEZZANINE 1", rig.Page.NameText);
            Assert.Equal(2, rig.Page.Accesses.Count);
            Assert.False(rig.Page.HasErrors);
        }

        // ------------------------------------------------------------------ «Insertar en el dibujo…»

        [Fact]
        public void InsertarHandsTheDoorTheDrawingOfThePageAndTheWindowWaits()
        {
            var rig = new Rig();
            rig.Open();
            var drawing = rig.Page.Drawing;

            rig.Page.Insert();

            var request = Assert.Single(rig.Door.Inserts);
            Assert.Equal(Session, request.Session);
            Assert.Same(drawing, request.Drawing);
            Assert.Null(MezzanineDoorRules.RefusalOf(request));
            Assert.True(rig.Window.IsWaitingForAutoCad);
            Assert.True(rig.Window.CanStopWaiting);
            Assert.Equal(MezzanineDoorRules.WaitingText, rig.Window.WaitingText);
            Assert.True(rig.Page.IsWaiting);
            Assert.False(rig.Page.CanInsert);
            Assert.Equal(MezzanineDoorRules.WaitingText, rig.Page.InsertReason);

            // What the user types now does not reach the request.
            rig.Page.LengthText = "300";
            Assert.Equal(480, request.Drawing.Floor.Length);

            rig.Door.Start(request.RequestId);
            Assert.Equal(MezzanineDoorRules.TakenText, rig.Window.WaitingText);
            Assert.Equal(MezzanineDoorRules.TakenText, rig.Page.InsertReason);
            rig.Window.StopWaiting(); // AutoCAD asks the point: the window keeps waiting and says it
            Assert.True(rig.Window.IsWaitingForAutoCad);
            Assert.Equal(MezzanineDoorRules.TakenText, rig.Window.ActionMessage);
            Assert.Empty(rig.Door.Abandoned);

            rig.Door.Answered(MezzanineDoorRules.Inserted(request.RequestId, "RACKCAD_MEZZANINE_MEZZANINE_1",
                MezzanineDoorRules.ReportOf(request.Drawing, "RACKCAD_MEZZANINE_MEZZANINE_1", true, null, "Mezzanine 1"), unitsWarned: true, provisionalBlocks: 3,
                rackName: "Mezzanine 1"));

            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.False(rig.Page.IsWaiting);
            // I-78 Lote 4: the mezzanine is a rack of the drawing, with the name it was saved with.
            Assert.StartsWith("AutoCAD insertó el mezzanine «Mezzanine 1» como el bloque «RACKCAD_MEZZANINE_MEZZANINE_1». " + MezzanineDoorRules.SavedText,
                rig.Page.StatusText);
            Assert.Contains("3 bloques se dibujaron con geometría provisional", rig.Page.StatusText);
            Assert.False(rig.Page.StatusFailed);
            Assert.Equal("RackCad: mezzanine 'Mezzanine 1' insertado como bloque 'RACKCAD_MEZZANINE_MEZZANINE_1'. 480\" x 240\" a 120\".",
                rig.Page.ReportText);
            Assert.True(rig.Page.HasUnitsNotice);
            Assert.Equal(MezzanineDoorRules.UnitsText, rig.Page.UnitsText);
            Assert.True(rig.Page.CanInsert); // 300" long, the stair and the gate still fit
        }

        [Fact]
        public void OnlyTheAnswerOfItsRequestCountsAndACancelledPointIsSaid()
        {
            var rig = new Rig();
            rig.Open();
            rig.Page.Insert();
            var request = Assert.Single(rig.Door.Inserts);

            rig.Door.Answered(MezzanineDoorRules.Cancelled(request.RequestId + 99, null, false));
            Assert.True(rig.Page.IsWaiting);

            rig.Door.Answered(MezzanineDoorRules.Cancelled(request.RequestId, null, false));
            Assert.False(rig.Page.IsWaiting);
            Assert.Equal(MezzanineDoorRules.CancelledText, rig.Page.StatusText);
            Assert.False(rig.Page.StatusFailed);

            rig.Page.Insert();
            var second = rig.Door.Inserts[1];
            rig.Door.Answered(MezzanineDoorRules.Failed(second.RequestId, "sin capa.", null, false));
            Assert.True(rig.Page.StatusFailed);
            Assert.Equal("No se pudo dibujar el mezzanine: sin capa. El dibujo no cambió.", rig.Page.StatusText);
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
            Assert.Equal(MezzanineDoorRules.StoppedText, rig.Page.StatusText);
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
            Assert.Equal(MezzanineDoorRules.DrawingClosedText, rig.Page.StatusText);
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
                rig.Door.Answered(MezzanineDoorRules.Inserted(request.RequestId, "RACKCAD_MEZZANINE_MEZZANINE_1", "RackCad: mezzanine insertado", false));
            };

            rig.Page.Insert();

            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.False(rig.Page.IsWaiting);
            Assert.StartsWith("AutoCAD insertó el mezzanine como el bloque «RACKCAD_MEZZANINE_MEZZANINE_1».", rig.Page.StatusText);
            Assert.True(rig.Page.CanInsert);
        }

        // ------------------------------------------------------------------ I-78 Lote 3: «Traer del dibujo…» y «Actualizar en el dibujo»

        private static readonly Guid Design = new Guid("0f8fad5b-d9cb-469f-a165-70867728950e");

        private static long InsertAndAnswer(Rig rig, string block = "RACKCAD_MEZZANINE_MEZZANINE_1")
        {
            rig.Page.Insert();
            var request = rig.Door.Inserts.Last();
            rig.Door.Answered(MezzanineDoorRules.Inserted(request.RequestId, block, "r", false, 0, Design));
            return request.RequestId;
        }

        [Fact]
        public void TheInsertedBlockTiesThePage_AndUpdateRedrawsItWithWhatThePageShows()
        {
            var rig = new Rig();
            rig.Open();
            Assert.False(rig.Page.IsLinked);
            Assert.False(rig.Page.CanUpdate);
            Assert.False(rig.Page.HasUpdateReason); // nothing to say until the page is tied to a block
            Assert.True(rig.Page.CanBring);

            InsertAndAnswer(rig);

            Assert.True(rig.Page.IsLinked);
            Assert.Equal("Ligada al bloque «RACKCAD_MEZZANINE_MEZZANINE_1» del dibujo.", rig.Page.LinkText);
            Assert.True(rig.Page.CanUpdate);

            rig.Page.LengthText = "300";
            rig.Page.UpdateInDrawing();

            var update = rig.Door.Inserts[1];
            Assert.Equal(MezzanineDoorAction.Update, update.Action);
            Assert.Equal("RACKCAD_MEZZANINE_MEZZANINE_1", update.TargetBlock);
            Assert.Equal(Design, update.TargetDesign);
            Assert.Equal(300, update.Drawing.Floor.Length);
            Assert.Equal(Session, update.Session);
            Assert.Equal(MezzanineDoorRules.UpdateWaitingText, rig.Window.WaitingText);
            Assert.False(rig.Page.CanUpdate);
            Assert.False(rig.Page.CanBring);
            Assert.False(rig.Page.CanInsert);
            Assert.Equal(MezzanineDoorRules.UpdateWaitingText, rig.Page.InsertReason);

            rig.Door.Start(update.RequestId);
            Assert.Equal(MezzanineDoorRules.UpdateTakenText, rig.Window.WaitingText);

            rig.Door.Answered(MezzanineDoorRules.Updated(update.RequestId, "RACKCAD_MEZZANINE_MEZZANINE_1", 2,
                MezzanineDoorRules.UpdateReportOf(update.Drawing, "RACKCAD_MEZZANINE_MEZZANINE_1", 2, null), false, 0, Design));

            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.StartsWith("AutoCAD actualizó el mezzanine «RACKCAD_MEZZANINE_MEZZANINE_1» (2 inserciones) en su lugar.", rig.Page.StatusText);
            Assert.Equal("RackCad: mezzanine 'RACKCAD_MEZZANINE_MEZZANINE_1' actualizado en su lugar (2 insercion(es)). 300\" x 240\" a 120\".", rig.Page.ReportText);
            Assert.True(rig.Page.IsLinked);
            Assert.True(rig.Page.CanUpdate);
        }

        [Fact]
        public void BringingLoadsTheDesignOfTheBlockAndTiesThePageToIt()
        {
            var rig = new Rig();
            rig.Open();

            rig.Page.Bring();

            var bring = Assert.Single(rig.Door.Inserts);
            Assert.Equal(MezzanineDoorAction.Open, bring.Action);
            Assert.Null(bring.Drawing);
            Assert.Null(bring.TargetBlock);
            Assert.Equal(MezzanineDoorRules.OpenWaitingText, rig.Window.WaitingText);
            rig.Door.Start(bring.RequestId);
            Assert.Equal(MezzanineDoorRules.OpenTakenText, rig.Window.WaitingText);
            Assert.Equal(MezzanineDoorRules.OpenTakenText, rig.Page.InsertReason);

            // Numbers that are not two decimals (1/16", 1/3") come back EXACTLY: updating untouched redraws the same floor.
            var floor = MezzanineExample.Create() with
            {
                Name = "NORTE",
                Length = 600.0625,
                Width = 2000.0 / 3.0,
                GuardrailLeft = false,
                Accesses = new[] { new MezzanineAccess(MezzanineAccessType.Ladder, MezzanineSide.Left, 100.125, 18) },
            };
            rig.Door.Answered(MezzanineDoorRules.Opened(bring.RequestId, "RACKCAD_MEZZANINE_NORTE", floor, Design));

            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.Equal("NORTE", rig.Page.NameText);
            Assert.Equal("600 1/16", rig.Page.LengthText);
            Assert.False(rig.Page.GuardrailLeft);
            var row = Assert.Single(rig.Page.Accesses);
            Assert.Equal("Escala marina", row.Type.Label);
            Assert.Equal("Izquierda", row.Side.Label);
            Assert.Equal("100 1/8", row.OffsetText);
            Assert.Equal(floor, rig.Page.Floor with { Accesses = floor.Accesses });
            Assert.Equal(floor.Accesses, rig.Page.Floor.Accesses);
            Assert.Equal(2000.0 / 3.0, rig.Page.Floor.Width);
            Assert.StartsWith("Se trajo el mezzanine «RACKCAD_MEZZANINE_NORTE» del dibujo.", rig.Page.StatusText);
            Assert.False(rig.Page.StatusFailed);
            Assert.Equal("Ligada al bloque «RACKCAD_MEZZANINE_NORTE» del dibujo.", rig.Page.LinkText);
            Assert.True(rig.Page.CanUpdate);
        }

        [Fact]
        public void WhatIsNotAMezzanineOrACancelledPickLeavesThePageAsItWas()
        {
            var rig = new Rig();
            rig.Open();
            InsertAndAnswer(rig);
            rig.Page.NameText = "Mío";

            rig.Page.Bring();
            rig.Door.Answered(MezzanineDoorRules.NotOpened(rig.Door.Inserts.Last().RequestId, null, failed: false));
            Assert.Equal(MezzanineDoorRules.OpenCancelledText, rig.Page.StatusText);
            Assert.False(rig.Page.StatusFailed);

            rig.Page.Bring();
            rig.Door.Answered(MezzanineDoorRules.NotOpened(rig.Door.Inserts.Last().RequestId, MezzanineDoorRules.NotAMezzanineText, failed: true));
            Assert.Equal(MezzanineDoorRules.NotAMezzanineText, rig.Page.StatusText);
            Assert.True(rig.Page.StatusFailed);

            Assert.Equal("Mío", rig.Page.NameText);
            Assert.Equal("RACKCAD_MEZZANINE_MEZZANINE_1", rig.Page.LinkedBlock); // still tied to its block
            Assert.True(rig.Page.CanUpdate);
        }

        [Fact]
        public void TheTieBelongsToItsDrawing_AndTheExampleUntiesIt()
        {
            var rig = new Rig();
            rig.Open();
            InsertAndAnswer(rig);

            rig.Present(session: 8);
            Assert.False(rig.Page.CanUpdate);
            Assert.Equal(MezzaninePageViewModel.OtherDrawingLinkText, rig.Page.UpdateReason);
            rig.Page.UpdateInDrawing();
            Assert.Single(rig.Door.Inserts);
            Assert.True(rig.Page.CanBring); // a mezzanine of this drawing can come

            rig.Present(session: 7);
            Assert.True(rig.Page.CanUpdate);

            rig.Page.ResetExample();
            Assert.False(rig.Page.IsLinked);
            Assert.False(rig.Page.CanUpdate);
            Assert.Equal(string.Empty, rig.Page.LinkText);
        }

        [Fact]
        public void AFailedUpdateKeepsTheTie_AndErrorsInTheFloorSwitchUpdateOff()
        {
            var rig = new Rig();
            rig.Open();
            InsertAndAnswer(rig);

            rig.Page.UpdateInDrawing();
            var update = rig.Door.Inserts.Last();
            rig.Door.Answered(MezzanineDoorRules.NotUpdated(update.RequestId, MezzanineDoorRules.TargetGoneText("RACKCAD_MEZZANINE_MEZZANINE_1"), null, false));
            Assert.True(rig.Page.StatusFailed);
            Assert.StartsWith("No se actualizó el mezzanine: el bloque «RACKCAD_MEZZANINE_MEZZANINE_1» ya no está en el dibujo", rig.Page.StatusText);
            Assert.True(rig.Page.IsLinked);

            rig.Page.ElevationText = "x";
            Assert.False(rig.Page.CanUpdate);
            Assert.Equal(MezzaninePageViewModel.FixFirstUpdateText, rig.Page.UpdateReason);
            Assert.True(rig.Page.CanBring); // bringing replaces the fields: an error in them does not stop it
        }

        [Fact]
        public void AnAnswerWithoutTheIdOfItsDesignTiesNothing()
        {
            var rig = new Rig();
            rig.Open();
            rig.Page.Insert();
            rig.Door.Answered(MezzanineDoorRules.Inserted(rig.Door.Inserts[0].RequestId, "RACKCAD_MEZZANINE_MEZZANINE_1", "r", false));

            Assert.False(rig.Page.IsLinked);
            Assert.False(rig.Page.CanUpdate);
        }

        [Fact]
        public void VolverAlEjemploWhileAutoCadAnswersKeepsTheExample_AndTheAnswerTiesNothing()
        {
            var rig = new Rig();
            rig.Open();
            InsertAndAnswer(rig);

            rig.Page.UpdateInDrawing();
            var update = rig.Door.Inserts.Last();
            rig.Page.ResetExample();
            Assert.False(rig.Page.IsLinked);
            rig.Door.Answered(MezzanineDoorRules.Updated(update.RequestId, "RACKCAD_MEZZANINE_MEZZANINE_1", 1, "r", false, 0, Design));

            Assert.False(rig.Page.IsLinked);
            Assert.EndsWith(MezzaninePageViewModel.ResetDuringRequestText, rig.Page.StatusText);

            rig.Page.Bring();
            var bring = rig.Door.Inserts.Last();
            rig.Page.ResetExample();
            rig.Door.Answered(MezzanineDoorRules.Opened(bring.RequestId, "RACKCAD_MEZZANINE_NORTE", MezzanineExample.Create() with { Name = "NORTE" }, Design));

            Assert.Equal("MEZZANINE 1", rig.Page.NameText); // the example, not what came
            Assert.False(rig.Page.IsLinked);
            Assert.EndsWith(MezzaninePageViewModel.ResetDuringRequestText, rig.Page.StatusText);

            // The next request ties again.
            InsertAndAnswer(rig);
            Assert.True(rig.Page.IsLinked);
        }

        [Fact]
        public void ClosingTheDrawingOfTheBlockUntiesThePage_AndStoppingSaysTheAction()
        {
            var rig = new Rig();
            rig.Open();
            InsertAndAnswer(rig);

            rig.Page.UpdateInDrawing();
            rig.Window.StopWaiting();
            Assert.Equal(MezzanineDoorRules.StoppedTextOf(MezzanineDoorAction.Update), rig.Page.StatusText);
            Assert.True(rig.Page.IsLinked);

            rig.Page.Bring();
            rig.Summary.Dead.Add(Session);
            rig.Present(session: 8);

            Assert.Equal(MezzanineDoorRules.DrawingClosedTextOf(MezzanineDoorAction.Open), rig.Page.StatusText);
            Assert.False(rig.Page.IsLinked);
            Assert.False(rig.Page.CanUpdate);
            Assert.Equal(string.Empty, rig.Page.UpdateReason);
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
            Assert.Equal(MezzaninePageViewModel.OtherRequestText, rig.Page.InsertReason);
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
            Assert.True(noDoor.Page.HasDrawing);
            Assert.False(noDoor.Page.CanInsert);
            Assert.Equal(MezzaninePageViewModel.NoDoorText, noDoor.Page.InsertReason);

            var rig = new Rig();
            rig.Host.Snapshot = WorkspacePanelFixtures.NoDocument();
            rig.Window.Refresh();
            Assert.False(rig.Page.CanInsert);
            Assert.Equal(MezzaninePageViewModel.NoDrawingText, rig.Page.InsertReason);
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
            view.Measure(new Size(width, 2400));
            view.Arrange(new Rect(0, 0, width, 2400));
            view.UpdateLayout();
        }

        private static void Click(ButtonBase button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

        [Fact]
        public void TheCardOpensTheViewOfThePageWithItsRowsItsPiecesAndItsPreview()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                rig.Window.ShowPage(RackCadWindowPage.Nuevo);
                Lay(view);

                var card = Descendants<Button>(view.NewSystemList).Single(b => b.DataContext is RackCadNewSystemCard c && c.Action == RackCadClassicAction.Mezzanine);
                Click(card);
                Lay(view);

                Assert.Empty(rig.Classic.Runs);
                Assert.Equal(Visibility.Visible, view.MezzaninePage.Visibility);
                var page = Assert.IsType<MezzaninePageView>(view.MezzaninePage.Content);
                Assert.Equal("Página Mezzanine", AutomationProperties.GetName(page));

                // Two rows, each with its list of types and its list of sides.
                var combos = Descendants<ComboBox>(page.MezzanineAccessesList).ToList();
                Assert.Equal(4, combos.Count);
                Assert.Equal(new[] { "Escalera", "Puerta de tarima", "Escala marina", "Hueco" },
                    combos[0].Items.Cast<MezzanineOption<MezzanineAccessType>>().Select(o => o.Label).ToArray());
                Assert.Equal(new[] { "Frente", "Derecha", "Fondo", "Izquierda" },
                    combos[1].Items.Cast<MezzanineOption<MezzanineSide>>().Select(o => o.Label).ToArray());

                // The pieces and the preview: every curve (the ones of the blocks too) and text of the plan.
                Assert.Equal(rig.Page.TakeoffLines.Count, page.MezzanineTakeoffList.Items.Count);
                var plan = rig.Page.Drawing!.Plan;
                Assert.Equal(plan.AllCurves().Count() + plan.Texts.Count, page.PreviewShapeCount);
                Assert.Equal(Visibility.Visible, page.MezzaninePreviewPanel.Visibility);
                Assert.True(page.MezzanineInsertButton.IsEnabled);

                // «Agregar acceso» and «Quitar» of a row.
                Click(page.MezzanineAddAccessButton);
                Lay(view);
                Assert.Equal(3, rig.Page.Accesses.Count);
                var remove = Descendants<Button>(page.MezzanineAccessesList).Where(b => (string)b.Content == "Quitar").ToList();
                Assert.Equal(3, remove.Count);
                Click(remove[2]);
                Lay(view);
                Assert.Equal(2, rig.Page.Accesses.Count);

                // An error hides the preview and switches the button off.
                rig.Page.ElevationText = "x";
                Lay(view);
                Assert.Equal(0, page.PreviewShapeCount);
                Assert.Equal(Visibility.Collapsed, page.MezzaninePreviewPanel.Visibility);
                Assert.Equal(Visibility.Visible, page.MezzanineErrorsPanel.Visibility);
                Assert.False(page.MezzanineInsertButton.IsEnabled);

                Click(page.MezzanineExampleButton);
                Lay(view);
                Assert.True(page.MezzanineInsertButton.IsEnabled);

                Click(page.MezzanineInsertButton);
                Assert.Single(rig.Door.Inserts);

                // I-78 Lote 3: tied to the block AutoCAD answered, «Actualizar en el dibujo» and «Traer del dibujo…» go to the door.
                Assert.False(page.MezzanineUpdateButton.IsEnabled);
                Assert.Equal(Visibility.Collapsed, page.MezzanineLinkText.Visibility);
                rig.Door.Answered(MezzanineDoorRules.Inserted(rig.Door.Inserts[0].RequestId, "RACKCAD_MEZZANINE_MEZZANINE_1", "r", false, 0, Design));
                Lay(view);
                Assert.Equal(Visibility.Visible, page.MezzanineLinkText.Visibility);
                Assert.Equal("Ligada al bloque «RACKCAD_MEZZANINE_MEZZANINE_1» del dibujo.", page.MezzanineLinkText.Text);
                Assert.True(page.MezzanineUpdateButton.IsEnabled);
                Click(page.MezzanineUpdateButton);
                Assert.Equal(MezzanineDoorAction.Update, rig.Door.Inserts[1].Action);
                rig.Door.Answered(MezzanineDoorRules.Updated(rig.Door.Inserts[1].RequestId, "RACKCAD_MEZZANINE_MEZZANINE_1", 1, "r", false, 0, Design));
                Lay(view);
                Assert.True(page.MezzanineBringButton.IsEnabled);
                Click(page.MezzanineBringButton);
                Assert.Equal(MezzanineDoorAction.Open, rig.Door.Inserts[2].Action);

                Click(page.MezzanineCrumbNuevoButton);
                Assert.True(rig.Window.IsNuevoPage);
                Assert.Equal(Visibility.Collapsed, view.MezzaninePage.Visibility);
            });
        }

        [Fact]
        public void ThePageWrapsItsTextsToTheWindowAndOnlyTheTableScrollsSideways()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                rig.Window.OpenMezzaninePage();
                Lay(view, 560);
                var page = (MezzaninePageView)view.MezzaninePage.Content;

                Assert.Equal(ScrollBarVisibility.Disabled, page.MezzaninePageScroll.HorizontalScrollBarVisibility);
                Assert.True(page.MezzanineIntroText.ActualWidth <= page.MezzaninePageScroll.ViewportWidth,
                    page.MezzanineIntroText.ActualWidth + " > " + page.MezzaninePageScroll.ViewportWidth);
                Assert.True(page.MezzanineIntroText.ActualHeight > 2 * page.MezzanineIntroText.FontSize, "the intro did not wrap");

                // The table of accesses, which cannot shrink, scrolls sideways on its own.
                Assert.True(page.MezzanineAccessesScroll.ExtentWidth > page.MezzanineAccessesScroll.ViewportWidth,
                    page.MezzanineAccessesScroll.ExtentWidth + " <= " + page.MezzanineAccessesScroll.ViewportWidth);
            });
        }

        [Fact]
        public void TheFieldsOfTheStructureShowOnlyWithItsOwnStructure()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                rig.Window.OpenMezzaninePage();
                Lay(view);
                var page = (MezzaninePageView)view.MezzaninePage.Content;

                static Visibility Of(FrameworkElement box) => ((FrameworkElement)box.Parent).Visibility;
                Assert.Equal(Visibility.Visible, Of(page.MezzanineSpanXBox));
                rig.Page.Support = MezzaninePageViewModel.OptionOf(MezzanineSupport.OnRacks);
                Lay(view);
                Assert.Equal(Visibility.Collapsed, Of(page.MezzanineSpanXBox));
                Assert.Equal(Visibility.Collapsed, Of(page.MezzanineSpanYBox));
                Assert.Equal(Visibility.Collapsed, Of(page.MezzanineJoistBox));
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
                rig.Window.OpenMezzaninePage();
                Lay(view);
                var page = (MezzaninePageView)view.MezzaninePage.Content;

                var pageElements = new[] { (FrameworkElement)page }.Concat(Descendants<FrameworkElement>(page)).ToList();
                var named = pageElements.Select(AutomationProperties.GetName).Where(n => !string.IsNullOrEmpty(n)).ToList();
                // Each row names its controls by its number, so no name repeats inside the page either.
                Assert.Contains("Quitar el acceso 2", named);
                Assert.Contains("Lado del acceso 1", named);
                Assert.Equal(named.Count, named.Distinct(StringComparer.Ordinal).Count());
                var outside = Descendants<FrameworkElement>(view).Except(pageElements)
                    .Select(AutomationProperties.GetName).Where(n => !string.IsNullOrEmpty(n)).ToHashSet(StringComparer.Ordinal);
                Assert.Contains("Mezzanine", outside); // the card of «Nuevo»
                Assert.DoesNotContain(named, outside.Contains);
            });
        }
    }
}
