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
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-78 (Lote 5, ADR-0077): «Nuevo › Mezzanine» of the RackCad window: the page describes a modular mezzanine with its tabs, its matrix and its drawing; what it
    /// asks AutoCAD is ONE request of the window; and a mezzanine of the drawing opens in it with «Editar aquí» or RACKEDITAR.
    /// </summary>
    public class RackCadMezzaninePageTests
    {
        private static readonly SessionId Session = new(7);

        private sealed class MezzanineDoor : IRackCadMezzanineDoorPort, IRackCadShortcutPort
        {
            public List<RackDoorRequest> Reads { get; } = new();

            public List<MezzanineWriteRequest> Writes { get; } = new();

            public List<long> Abandoned { get; } = new();

            public RackCadClassicResult Answer { get; set; } = RackCadClassicResult.Started();

            /// <summary>What AutoCAD does during the call: RACKEDITAR runs the read inside its command.</summary>
            public Action<RackDoorRequest>? DuringTheRead { get; set; }

            public event Action<RackDesignRead>? DesignRead { add { } remove { } }

            public event Action<RackDesignWritten>? DesignWritten { add { } remove { } }

            public event Action<long>? RequestStarted;

            public event Action<MezzanineDesignRead>? MezzanineRead;

            public event Action<MezzanineWritten>? MezzanineWritten;

            public event Action<RackCadShortcutAsk>? ShortcutAsked;

            public event Action<RackCadShortcutAsk>? ShortcutDone;

            public RackCadClassicResult RequestDesign(RackDoorRequest request) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestMezzanineDesign(RackDoorRequest request)
            {
                Reads.Add(request);
                DuringTheRead?.Invoke(request);
                return Answer;
            }

            public RackCadClassicResult RequestMezzanineWrite(MezzanineWriteRequest request)
            {
                Writes.Add(request);
                return Answer;
            }

            public void Abandon(long requestId) => Abandoned.Add(requestId);

            public void Start(long requestId) => RequestStarted?.Invoke(requestId);

            public void Read(MezzanineDesignRead read) => MezzanineRead?.Invoke(read);

            public void Written(MezzanineWritten answer) => MezzanineWritten?.Invoke(answer);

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

            public string DesignLibraryPath => string.Empty;

            public void SetBlockLibraryPath(string? path)
            {
            }
        }

        private static readonly Lazy<RackCatalog> LoadedCatalog = new(UiSupport.LoadCatalogSafe);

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
                        new BrowserRackListEntry("MEZ-1", "Norte", "mezzanine", new[] { "planta-general" }),
                        new BrowserRackListEntry("MEZ-2", "Sur", "mezzanine", new[] { "planta-general" }),
                    }),
                };
                Panel = new WorkspacePanelViewModel(Host, _ => { }, new WorkspaceNavigationPortDouble(), Summary, new WorkspacePilotEditPortDouble());
                Window = new RackCadWindowViewModel(Panel, Classic, new SettingsDouble(), withDoor ? Door : null, () => LoadedCatalog.Value);
                Window.Refresh();
            }

            public WorkspacePortDouble Host { get; }

            public WorkspaceBrowserSummaryPortDouble Summary { get; }

            public WorkspacePanelViewModel Panel { get; }

            public MezzanineDoor Door { get; } = new();

            public ClassicDouble Classic { get; } = new();

            public RackCadWindowViewModel Window { get; }

            public MezzaninePageViewModel Page => Window.Mezzanine;

            public RackCadNewSystemCard Card => Window.NewSystems.Single(card => card.Action == RackCadClassicAction.Mezzanine);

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

            /// <summary>«Editar aquí» of MEZ-1, answered.</summary>
            public MezzanineRack OpenNorte()
            {
                var rack = Example with { Name = "Norte" };
                Window.OpenRack("MEZ-1");
                Window.EditMezzanineHere();
                Door.Read(Answered(Door.Reads.Last(), rack));
                return rack;
            }
        }

        private static MezzanineRack Example => MezzanineExample.Create(LoadedCatalog.Value);

        private static MezzanineDesignRead Answered(RackDoorRequest request, MezzanineRack rack, params MezzanineLevelSet[] sources) =>
            new(request.RequestId, request.RackId, true, rack.Name, rack, null, sources);

        private static MezzanineWritten Done(MezzanineWriteRequest request, string rackId, string name) => new(request.RequestId, true, false, "Hecho.", rackId, name);

        private static IEnumerable<MezzanineCell> Cells(MezzaninePageViewModel page) =>
            page.Blocks.Concat(page.SideBlocks).SelectMany(block => block.Cells).SelectMany(cell => cell is MezzanineButtons buttons ? (IEnumerable<MezzanineCell>)buttons.Buttons : new[] { cell });

        private static MezzanineBox Box(MezzaninePageViewModel page, string name) => Cells(page).OfType<MezzanineBox>().Single(cell => cell.Name == name);

        private static MezzanineList List(MezzaninePageViewModel page, string name) => Cells(page).OfType<MezzanineList>().Single(cell => cell.Name == name);

        private static MezzanineCheck Check(MezzaninePageViewModel page, string name) => Cells(page).OfType<MezzanineCheck>().Single(cell => cell.Name == name);

        private static void Press(MezzaninePageViewModel page, string name) => Cells(page).OfType<MezzanineButton>().Single(cell => cell.Name == name).Press();

        private static void Choose(MezzanineList list, string label) => list.Selected = list.Options.Single(option => option.Label == label);

        // ------------------------------------------------------------------ the page

        [Fact]
        public void TheCardTheCommandAndTheHelpOpenThePageAndNothingClassicRuns()
        {
            var rig = new Rig();
            Assert.Equal("Mezzanine", rig.Card.Title);
            rig.Open();
            Assert.True(rig.Window.IsMezzaninePage);
            Assert.Equal(new[] { RackCadWindowPage.Nuevo }, rig.Window.Sections.Where(section => section.IsActive).Select(section => section.Page).ToArray());
            Assert.Empty(rig.Classic.Runs);

            rig.Page.GoHome();
            Assert.True(rig.Window.IsNuevoPage);

            var ask = rig.Door.Ask(RackCadShortcutTarget.Mezzanine, null);
            Assert.True(ask.Taken);
            Assert.True(rig.Window.IsMezzaninePage);
            Assert.Equal("RackCad: «Nuevo» › «Mezzanine» en la ventana RackCad.", RackCadShortcutRules.CommandLineText(ask));

            rig.Window.ShowPage(RackCadWindowPage.Bom);
            rig.Window.Help.GoTo(RackCadHelpViewModel.AllRows.Single(row => row.Command == "RACKMEZZANINE"));
            Assert.True(rig.Window.IsMezzaninePage);
        }

        [Fact]
        public void ThePageStartsWithTheExampleWholeAndNotChanged()
        {
            var page = new Rig().Page;
            Assert.Equal((false, false, false, "Sin insertar"), (page.HasProblems, page.IsDirty, page.IsEditing, page.StateText));
            Assert.Equal((true, string.Empty), (page.CanInsert, page.InsertReason));
            Assert.Equal((false, MezzaninePageViewModel.NotInsertedText), (page.CanUpdate, page.UpdateTip));
            Assert.Equal(new[] { "Mezzanine", "Matriz", "Frentes y niveles", "Pisos y pasillos", "Postes y cabeceras", "Extremos y accesos", "BOM" }, page.Tabs.Buttons.Select(tab => tab.Text).ToArray());
            Assert.Equal(new[] { "Planta general", "Planta del Piso 1", "Planta del Piso 2", "Planta del Piso 3", "Corte por la celda 1" },
                page.ViewGroups.SelectMany(group => group.Views).Where(view => view.IsChecked).Select(view => view.Text).ToArray());
            Assert.Equal(new[] { "Plantas", "Cortes", "Línea P1", "Línea A" }, page.ViewGroups.Take(4).Select(group => group.Title).ToArray());
            Assert.NotNull(page.BuildPreview());
        }

        // Everything that is shown in each tab reads, and every name is said once: a screen reader and a test find one thing.
        [Fact]
        public void EveryTabShowsItsPartsAndNoNameRepeats()
        {
            var page = new Rig().Page;
            foreach (MezzanineTab tab in Enum.GetValues(typeof(MezzanineTab)))
            {
                page.Tab = tab;
                var names = Cells(page).Select(cell => cell.Name).Where(name => name.Length > 0).ToList();
                Assert.Equal(names.Distinct(), names);
                Assert.Equal(tab != MezzanineTab.Bom, names.Count > 0);
                Assert.True(page.Blocks.Count > 0 || tab == MezzanineTab.Matrix);
                foreach (var list in Cells(page).OfType<MezzanineList>()) Assert.True(list.Options.Count > 0 && list.Options.All(option => option.Label.Length > 0), list.Name);
                foreach (var box in Cells(page).OfType<MezzanineBox>()) Assert.Equal((string.Empty, string.Empty), (box.Problem, box.Hint));
            }
        }

        // I-91: «Cotas» of the tab «Mezzanine»: the level, with the words of the other systems, and the families of view that have them.
        [Fact]
        public void TheDimensionsAreChosenInTheMezzanineTabAndUndoBringsThemBack()
        {
            var page = new Rig().Page;
            Assert.Equal(MezzanineTab.Mezzanine, page.Tab);
            var before = page.Rack;
            var level = List(page, "Cotas");
            Assert.Equal(new[] { "Ninguna", "Mínimo", "Estándar", "Detallado" }, level.Options.Select(option => option.Label).ToArray());
            Assert.Equal("Estándar", level.Selected?.Label);
            var boxes = new[] { "Mostrar cotas en las frontales", "Mostrar cotas en los cortes y laterales", "Mostrar cotas en las plantas" };
            Assert.Equal(new[] { "Frontales", "Cortes y laterales", "Plantas" }, boxes.Select(name => Check(page, name).Text).ToArray());
            Assert.All(boxes, name => Assert.True(Check(page, name).IsChecked));
            Assert.Contains(page.Blocks.OfType<MezzanineNote>(), note => note.Text.Text == MezzaninePageViewModel.DimensionsHint);

            Choose(List(page, "Cotas"), "Detallado");
            Assert.Equal((DimensionDetail.Detailed, (DimensionViewVisibility?)null, true), (page.Rack.Dimensions, page.Rack.DimensionViews, page.IsDirty));
            Check(page, "Mostrar cotas en los cortes y laterales").IsChecked = false;
            Assert.Equal(DimensionViewVisibility.Frontal | DimensionViewVisibility.Planta, page.Rack.DimensionViews);
            Assert.Equal((false, true, true), (Check(page, boxes[1]).IsChecked, Check(page, boxes[0]).IsChecked, Check(page, boxes[2]).IsChecked));
            Assert.Equal("Detallado", List(page, "Cotas").Selected?.Label);
            Assert.NotNull(page.BuildPreview());

            // The box on again is every family, as before: the mezzanine is saved without the field.
            Check(page, "Mostrar cotas en los cortes y laterales").IsChecked = true;
            Assert.Null(page.Rack.DimensionViews);
            Assert.DoesNotContain("DimensionViews", MezzanineDesign.JsonOf(page.Rack));
            Check(page, "Mostrar cotas en los cortes y laterales").IsChecked = false;

            // Nothing but the dimensions changes: the same views are chosen and the same pieces counted.
            Assert.Equal(before with { Dimensions = page.Rack.Dimensions, DimensionViews = page.Rack.DimensionViews }, page.Rack);

            page.Undo();
            page.Undo();
            page.Undo();
            page.Undo();
            Assert.Same(before, page.Rack);
            Assert.Equal((false, "Estándar"), (page.IsDirty, List(page, "Cotas").Selected?.Label));
            Assert.All(boxes, name => Assert.True(Check(page, name).IsChecked));
        }

        // «Actualizar» hands the dimensions with the mezzanine, for every view of the drawing, and «Insertar vista…» gives them to the new ones.
        [Fact]
        public void UpdateAndInsertHandTheDimensionsOfThePage()
        {
            var rig = new Rig();
            rig.OpenNorte();
            var page = rig.Page;
            Choose(List(page, "Cotas"), "Ninguna");
            Check(page, "Mostrar cotas en las plantas").IsChecked = false;
            page.UpdateDrawing();
            var update = rig.Door.Writes.Last();
            Assert.Equal(("MEZ-1", 0, DimensionDetail.None, (DimensionViewVisibility?)(DimensionViewVisibility.Frontal | DimensionViewVisibility.Lateral)),
                (update.RackId, update.Insert.Count, update.Rack.Dimensions, update.Rack.DimensionViews));
            rig.Door.Written(Done(update, "MEZ-1", "Norte"));
            Assert.False(page.IsDirty);

            Choose(List(page, "Cotas"), "Estándar");
            page.IsViewsOpen = true;
            page.ViewGroups[0].Views[0].IsChecked = true; // the general plan
            page.Insert();
            var insert = rig.Door.Writes.Last();
            Assert.Equal((DimensionDetail.Standard, 1), (insert.Rack.Dimensions, insert.Insert.Count));
        }

        [Fact]
        public void ABoxWritesTheMezzanineAndUndoBringsItBack()
        {
            var page = new Rig().Page;
            var before = page.Rack;
            Box(page, "Largo del larguero").Text = "96 1/2\"";
            Assert.Equal(96.5, page.Rack.BeamLength);
            Assert.Equal("96.5", Box(page, "Largo del larguero").Text);
            Assert.True(page.IsDirty);

            // The fields of the tab are the same ones: what is used stays where it is.
            var blocks = page.Blocks;
            Box(page, "Fondo de la línea B").Text = "42";
            Assert.Same(blocks, page.Blocks);
            Assert.Equal(42, page.Rack.Lines[2].Depth);

            page.Undo();
            page.Undo();
            Assert.Same(before, page.Rack);
            Assert.Equal((false, false), (page.IsDirty, page.CanUndo));
        }

        [Fact]
        public void WhatIsNotANumberStaysInItsBoxUntilItIsCorrected()
        {
            var page = new Rig().Page;
            var before = page.Rack;
            var box = Box(page, "Celdas a lo largo");
            box.Text = "doce";
            Assert.Equal(("doce", "Escribe un número entero de 1 a " + MezzanineRules.MaxCells + "."), (box.Text, box.Problem));
            Assert.Same(before, page.Rack);
            Assert.Equal((false, MezzaninePageViewModel.FixFirstText), (page.CanInsert, page.InsertReason));

            // Another change makes the tab again: the text goes on in the box of that name.
            Press(page, "Repetir la línea B");
            Assert.NotSame(box, Box(page, "Celdas a lo largo"));
            Assert.Equal("doce", Box(page, "Celdas a lo largo").Text);

            Box(page, "Celdas a lo largo").Text = "";
            Assert.Equal(("12", string.Empty), (Box(page, "Celdas a lo largo").Text, Box(page, "Celdas a lo largo").Problem));
            Assert.True(page.CanInsert);
        }

        [Fact]
        public void TheTabsWriteEachPartOfTheMezzanine()
        {
            var page = new Rig().Page;
            Press(page, "Agregar línea de postes");
            Assert.Equal((7, MezzanineLineKind.Posts), (page.Rack.Lines.Count, page.Rack.Lines[6].Kind));
            Choose(List(page, "Qué es la línea B"), "Línea de postes");
            Assert.Equal(MezzanineLineKind.Posts, page.Rack.Lines[2].Kind);
            page.Undo();

            page.Tab = MezzanineTab.Floors;
            Box(page, "Altura del Piso 2").Text = "230";
            Assert.Equal(230, page.Rack.Floors[1].Height);
            Box(page, "Ancho, Pasillo entre A y B").Text = "60";
            Choose(List(page, "Apoyo del piso, Pasillo entre A y B"), "Viga IPR en cada poste");
            Check(page, "Piso 3, Pasillo entre A y B").IsChecked = false;
            var aisle = page.Rack.Aisles[2];
            Assert.Equal((60, MezzanineAisleSupport.Beam, true, true), (aisle.Width, aisle.Support, aisle.Floors.All(cell => cell[0]), aisle.Floors.All(cell => !cell[2])));
            Press(page, "Agregar piso");
            Assert.Equal(4, page.Rack.FloorCount);
            page.Undo();

            page.Tab = MezzanineTab.Frames;
            Check(page, "Altura automática de Cabecera 340").IsChecked = false;
            Box(page, "Altura de Cabecera 340").Text = "360";
            Assert.Equal((false, 360), (page.Rack.Frames[0].AutoHeight, page.Rack.Frames[0].Height));

            page.Tab = MezzanineTab.Ends;
            Box(page, "Cuánto suben los postes").Text = "72";
            Check(page, "Extremo izquierdo de la línea A").IsChecked = false;
            Choose(List(page, "Extremo derecho del pasillo entre B y C"), "Pared");
            Press(page, "Agregar escalera");
            Assert.Equal((72, false, (MezzanineEnd.Railing, MezzanineEnd.Wall), 3), (page.Rack.Railing.Rise, page.Rack.Lines[1].RailLeft, (page.Rack.Aisles[3].Left[0], page.Rack.Aisles[3].Right[0]), page.Rack.Accesses.Count));
        }

        // Each end of an aisle says what it has, on all the floors or on one, and the first row says it for all the aisles at once.
        [Fact]
        public void EachFrontSaysWhatItHasLevelByLevel()
        {
            var rig = new Rig();
            var page = rig.Page;
            page.Tab = MezzanineTab.Ends;
            var face = List(page, "Cara de los frentes");
            Assert.Equal(new[] { "Línea P1, de postes", "Línea C, cara de abajo", "Línea D, cara de abajo", "Línea E, cara de abajo" }, face.Options.Select(option => option.Label).ToArray());
            Assert.Equal(("Línea P1, de postes", "todos"), (face.Selected.Label, Box(page, "Frentes de la cara").Text));
            string All(string level) => Cells(page).OfType<MezzanineText>().Select(text => text.Text).ElementAt(Cells(page).OfType<MezzanineText>().ToList().FindLastIndex(text => text.Text == level) + 1);
            MezzanineList At(string level) => List(page, "Qué hay en esos frentes, " + level);
            Assert.Equal(("1 a 12: barandal", "1 a 12: largueros"), (All("Piso 2"), All("Planta baja")));
            Assert.Equal(new[] { "Largueros", "Entrada" }, At("planta baja").Options.Take(2).Select(option => option.Label).ToArray());

            // One front, then some; the rest stay.
            Box(page, "Frentes de la cara").Text = "3";
            Choose(At("planta baja"), "Entrada");
            Box(page, "Frentes de la cara").Text = "3, 7-9";
            Assert.Equal("3, 7 a 9", Box(page, "Frentes de la cara").Text);
            Assert.Equal((null, "varía"), (At("planta baja").Selected, At("planta baja").Hint));
            Choose(At("Piso 1"), "Pared");
            Assert.Equal(("1 a 2: largueros; 3: entrada; 4 a 12: largueros", "1 a 2: barandal; 3: pared; 4 a 6: barandal; 7 a 9: pared; 10 a 12: barandal", "1 a 12: barandal"), (All("Planta baja"), All("Piso 1"), All("Piso 2")));

            // What cannot be read changes nothing, and it says what is expected; with nothing written, all of them.
            Box(page, "Frentes de la cara").Text = "13";
            Assert.Equal("Escribe frentes de 1 a 12, como «3, 7 a 9», o «todos».", Box(page, "Frentes de la cara").Problem);
            Box(page, "Frentes de la cara").Text = string.Empty;
            Box(page, "Frentes de la cara").Text = "todos";
            Assert.Equal(("todos", string.Empty), (Box(page, "Frentes de la cara").Text, Box(page, "Frentes de la cara").Problem));
            Choose(At("Piso 3"), "Otro mezzanine");
            Assert.Equal("1 a 12: otro mezzanine", All("Piso 3"));
            page.Undo();
            Assert.Equal("1 a 12: barandal", All("Piso 3"));

            // Another face has its own places: only the fronts with nothing over the floor of its levels, and no ground.
            Choose(List(page, "Cara de los frentes"), "Línea E, cara de abajo");
            Assert.Equal(("5 a 6, 10: barandal", "3 a 12: barandal"), (All("Piso 1"), All("Piso 3")));
            Assert.Empty(Cells(page).OfType<MezzanineList>().Where(list => list.Name == "Qué hay en esos frentes, planta baja"));
            Box(page, "Frentes de la cara").Text = "4";
            Assert.Equal((false, true), (At("Piso 1").IsEnabled, At("Piso 3").IsEnabled));
            Assert.Equal(("no hay", string.Empty), (At("Piso 1").Hint, At("Piso 3").Hint));
            Box(page, "Frentes de la cara").Text = "4 a 5";
            Choose(At("Piso 1"), "Puerta");
            Assert.Equal(new[] { (6, 4, 0, MezzanineFace.Down, MezzanineEnd.Door) }, page.Rack.Openings.Where(one => one.LineId != 1).Select(one => (one.LineId, one.Cell, one.Floor, one.Face, one.End)).ToArray());

            // Without that line, the first face again; with no rails, what is at the ground says nothing.
            page.Tab = MezzanineTab.Mezzanine;
            Press(page, "Quitar la línea E");
            page.Tab = MezzanineTab.Ends;
            Assert.Equal("Línea P1, de postes", List(page, "Cara de los frentes").Selected.Label);
            Choose(List(page, "Largueros del barandal, Piso 2"), "No lleva");
            Assert.Equal(("1 a 12: nada", "1 a 12: barandal"), (All("Piso 2"), All("Piso 3")));
            Choose(List(page, "Tipo de barandal"), "Solo los postes");
            Assert.Equal(("1 a 2: nada; 3: entrada; 4 a 12: nada", "1 a 12: nada", "1 a 12: barandal"), (All("Planta baja"), All("Piso 2"), All("Piso 3"))); // only over the last floor

            // What is written to look at some fronts is not of the mezzanine: it can be drawn though it cannot be read.
            Box(page, "Frentes de la cara").Text = "99";
            Assert.Equal((true, true), (Box(page, "Frentes de la cara").Problem.Length > 0, page.IsValid));

            // Another mezzanine starts with all its fronts, and with fewer cells the ones that are left.
            page.Reset();
            page.Tab = MezzanineTab.Ends;
            Assert.Equal("todos", Box(page, "Frentes de la cara").Text);
            Box(page, "Frentes de la cara").Text = "2, 11";
            page.Tab = MezzanineTab.Mezzanine;
            Box(page, "Celdas a lo largo").Text = "4";
            page.Tab = MezzanineTab.Ends;
            Assert.Equal("2", Box(page, "Frentes de la cara").Text);
        }

        [Fact]
        public void ARackTakesItsFondosFromItsRow()
        {
            var page = new Rig().Page;
            string Names() => string.Join(" ", page.Rack.Lines.Select(line => line.Name));
            Assert.Equal("1", Box(page, "Cuántos fondos de la línea A").Text);
            Assert.Empty(Cells(page).OfType<MezzanineBox>().Where(box => box.Name == "Cuántos fondos de la línea P1"));
            Box(page, "Cuántos fondos de la línea A").Text = "3";
            Assert.Equal("P1 A A-2 A-3 B C D E", Names());
            Assert.Contains("fondo 3 de A", Cells(page).OfType<MezzanineText>().Select(text => text.Text));
            Assert.Empty(Cells(page).OfType<MezzanineBox>().Where(box => box.Name == "Cuántos fondos de la línea A-2"));
            Assert.Equal((false, true), (List(page, "Qué es la línea A-2").IsEnabled, List(page, "Qué es la línea B").IsEnabled));

            // What is between two fondos is a separator, measured where the aisles are.
            Assert.Equal(("12", "12", "38.4"), (Box(page, "Separador después de la línea A").Text, Box(page, "Separador después de la línea A-2").Text, Box(page, "Pasillo después de la línea A-3").Text));
            Box(page, "Separador después de la línea A-2").Text = "8";
            Assert.Equal(8, page.Rack.Aisles[3].Width);

            // A rack moves and is repeated with all of them; each can go on its own.
            Assert.Empty(Cells(page).OfType<MezzanineButton>().Where(button => button.Name == "Subir la línea A-2" || button.Name == "Repetir la línea A-3"));
            Press(page, "Subir la línea B");
            Assert.Equal("P1 B A A-2 A-3 C D E", Names());
            Press(page, "Quitar la línea A");
            Assert.Equal("P1 B A-2 A-3 C D E", Names());
            Assert.Equal("2", Box(page, "Cuántos fondos de la línea A-2").Text);

            // All at once, and back.
            Assert.Equal("varía", Box(page, "Fondos de cada rack").Hint);
            Box(page, "Fondos de cada rack").Text = "2";
            Assert.Equal("P1 B B-2 A-2 A-3 C C-2 D D-2 E E-2", Names());
            Assert.Equal("2", Box(page, "Fondos de cada rack").Text);
            page.Undo();
            Assert.Equal("P1 B A-2 A-3 C D E", Names());
            Box(page, "Fondos de cada rack").Text = "11";
            Assert.Equal("Escribe un número entero de 1 a 10.", Box(page, "Fondos de cada rack").Problem);

            // No more than the ones that fit in a mezzanine: they are not cut short without saying it.
            page.Reset();
            for (var rack = 0; rack < 4; rack++) Press(page, "Agregar rack");
            Box(page, "Fondos de cada rack").Text = "9";
            Assert.Equal(("Escribe un número entero de 1 a 8.", 10), (Box(page, "Fondos de cada rack").Problem, page.Rack.Lines.Count));
            Box(page, "Fondos de cada rack").Text = "8";
            Assert.Equal(73, page.Rack.Lines.Count);
            Box(page, "Cuántos fondos de la línea A").Text = "10";
            Box(page, "Cuántos fondos de la línea B").Text = "10";
            Box(page, "Cuántos fondos de la línea C").Text = "10";
            Box(page, "Cuántos fondos de la línea D").Text = "10";
            Assert.Equal(("Escribe un número entero de 1 a 9.", 79), (Box(page, "Cuántos fondos de la línea D").Problem, page.Rack.Lines.Count));

            // Joined by hand where the aisles are is the same; and in the matrix the separator says the floors that go on over it.
            page.Reset();
            page.Tab = MezzanineTab.Floors;
            Choose(List(page, "Uso, Pasillo entre A y B"), "Separador (racks espalda con espalda)");
            Assert.Contains("Separador entre A y B", Cells(page).OfType<MezzanineText>().Select(text => text.Text)); // and its row says what it is now
            Assert.Equal(new bool?[] { null, null, true }, Enumerable.Range(1, 3).Select(floor => Check(page, "Piso " + floor + ", Separador entre A y B").IsChecked).ToArray());
            Assert.False(Check(page, "Piso 1, Separador entre A y B").IsEnabled);
            page.Tab = MezzanineTab.Mezzanine;
            Assert.Equal("2", Box(page, "Cuántos fondos de la línea A").Text);
            Assert.Equal(("Separador", "3", "Separador entre A y B, celda 1, piso 3"), (page.MatrixHead(4), page.MatrixCell(4, 0).Text, page.MatrixCell(4, 0).Name));
            Assert.Equal("123", page.MatrixCell(4, 4).Text);

            // Its marks say the same, and with an aisle beside it they are the ones of the aisle, that can be changed.
            page.Tab = MezzanineTab.Matrix;
            page.Pick(4, 0);
            string[] Marks() => Enumerable.Range(1, 3).Select(floor => SideCheck("Piso " + floor + " en lo seleccionado")).Select(check => check.IsChecked + (check.IsEnabled ? "" : "-")).ToArray();
            MezzanineCheck SideCheck(string name) => page.SideBlocks.SelectMany(block => block.Cells).OfType<MezzanineCheck>().Single(check => check.Name == name);
            Assert.Equal(new[] { "False-", "False-", "True-" }, Marks());
            page.Pick(6, 0, extend: true);
            Assert.Equal(new[] { "True", "True", "True" }, Marks());
            SideCheck("Piso 1 en lo seleccionado").IsChecked = false;
            Assert.Equal(new[] { "False", "True", "True" }, Marks());
        }

        // The square metres of floor, where the floors are, in all the mezzanine and in what is selected.
        [Fact]
        public void TheFloorIsMeasured()
        {
            var page = new Rig().Page;
            string Meters(double meters) => meters.ToString("#,0.#", System.Globalization.CultureInfo.InvariantCulture);
            (double Racks, double Aisles) Of(int floor) => MezzanineAreas.Of(new MezzanineAssembly(page.Rack, LoadedCatalog.Value), floor);
            var all = Enumerable.Range(0, 3).Select(Of).ToArray();
            string[] Texts(string of) => page.Blocks.OfType<MezzanineTable>().SelectMany(table => table.Rows).Single(row => row.Cells[0] is MezzanineText { IsStrong: true } name && name.Text == of && row.Cells.Count == 9)
                .Cells.Skip(5).Take(3).Cast<MezzanineText>().Select(text => text.Text).ToArray();
            Assert.Contains(Meters(all.Sum(one => one.Racks + one.Aisles)) + " m²", Cells(page).OfType<MezzanineText>().Select(text => text.Text));

            page.Tab = MezzanineTab.Floors;
            for (var floor = 0; floor < 3; floor++) Assert.Equal(new[] { Meters(all[floor].Racks), Meters(all[floor].Aisles), Meters(all[floor].Racks + all[floor].Aisles) }, Texts("Piso " + (floor + 1)));
            Assert.Equal(new[] { Meters(all.Sum(one => one.Racks)), Meters(all.Sum(one => one.Aisles)), Meters(all.Sum(one => one.Racks + one.Aisles)) }, Texts("Todos"));
            Choose(List(page, "Cubierta del Piso 2"), "Losacero");
            Assert.Equal(MezzanineDeck.SteelDeck, page.Rack.Floors[1].Deck);

            // It changes with the mezzanine.
            var before = Texts("Piso 1");
            Box(page, "Ancho, Pasillo entre A y B").Text = "60";
            Assert.Equal((before[0], Meters(Of(0).Aisles), true), (Texts("Piso 1")[0], Texts("Piso 1")[1], Of(0).Aisles > all[0].Aisles));

            page.Tab = MezzanineTab.Matrix;
            string Note() => page.SideBlocks.OfType<MezzanineNote>().Select(note => note.Text.Text).Single(text => text.Contains("iso aquí") || text.Contains("no hay piso"));
            var assembly = new MezzanineAssembly(page.Rack, LoadedCatalog.Value);
            page.Pick(3, 0);
            Assert.Equal("Piso aquí: Piso 3, " + Meters(MezzanineAreas.OfFront(assembly, 1, 0, 2)) + " m².", Note());
            page.Pick(3, 4, extend: true);
            Assert.Contains("; Piso 3, " + Meters(5 * MezzanineAreas.OfFront(assembly, 1, 0, 2)) + " m².", Note());
            page.Pick(1, 0);
            Assert.Equal("Aquí no hay piso.", Note());
            page.Pick(4, 0);
            var aisle = Meters(MezzanineAreas.OfAisle(assembly, 2, 0, 0));
            Assert.Equal("Piso aquí: Piso 1, " + aisle + " m²; Piso 2, " + aisle + " m²; Piso 3, " + aisle + " m².", Note());
        }

        [Fact]
        public void TheEndsOfTheAislesSayWhatTheyHave()
        {
            var page = new Rig().Page;
            page.Tab = MezzanineTab.Ends;
            string Ends(int aisle, bool isLeft) => string.Join(",", isLeft ? page.Rack.Aisles[aisle].Left : page.Rack.Aisles[aisle].Right);
            var all = List(page, "Extremo izquierdo de todos los pasillos");
            var one = List(page, "Extremo izquierdo del pasillo entre A y B");
            Assert.Equal(new[] { "Barandal", "Entrada", "Puerta", "Elevador", "Otro mezzanine", "Pared", "Otro, sin barandal" }, one.Options.Select(option => option.Label).ToArray());
            Assert.Equal(("Barandal", "Barandal"), (all.Selected.Label, one.Selected.Label));

            Choose(one, "Elevador");
            Assert.Equal(("Elevator,Elevator,Elevator", "Railing,Railing,Railing"), (Ends(2, true), Ends(2, false)));
            Assert.Equal((null, "varía"), (all.Selected, all.Hint));

            // Only one floor: the others stay, and the lists say what that floor has.
            Choose(List(page, "Pisos de los finales de pasillo"), "Solo el Piso 2");
            Choose(List(page, "Extremo izquierdo del pasillo entre A y B"), "Puerta");
            Assert.Equal("Elevator,Door,Elevator", Ends(2, true));
            Choose(List(page, "Extremo derecho de todos los pasillos"), "Pared");
            Assert.All(Enumerable.Range(1, 5), aisle => Assert.Equal("Railing,Wall,Railing", Ends(aisle, false)));
            Assert.Equal("Railing,Railing,Railing", Ends(0, false)); // an edge is no aisle
            Choose(List(page, "Pisos de los finales de pasillo"), "Todos los pisos");
            Assert.Equal("varía", List(page, "Extremo izquierdo del pasillo entre A y B").Hint);

            page.Undo();
            Assert.Equal(("Railing,Railing,Railing", "Elevator,Door,Elevator"), (Ends(2, false), Ends(2, true)));

            // Without the floor it was showing, it shows them all.
            Choose(List(page, "Pisos de los finales de pasillo"), "Solo el Piso 3");
            page.Tab = MezzanineTab.Floors;
            Press(page, "Quitar el Piso 3");
            page.Tab = MezzanineTab.Ends;
            Assert.Equal("Todos los pisos", List(page, "Pisos de los finales de pasillo").Selected.Label);
            Choose(List(page, "Extremo izquierdo de todos los pasillos"), "Pared");
            Assert.All(Enumerable.Range(1, 5), aisle => Assert.Equal("Wall,Wall", Ends(aisle, true)));

            // Another mezzanine starts with all its floors.
            Choose(List(page, "Pisos de los finales de pasillo"), "Solo el Piso 2");
            page.Reset();
            page.Tab = MezzanineTab.Ends;
            Assert.Equal("Todos los pisos", List(page, "Pisos de los finales de pasillo").Selected.Label);
        }

        // With walls at the end of all its aisles, no line rises there: its mark says so and cannot be written.
        [Fact]
        public void TheEndsOfTheLinesAreMarkedAllAtOnceAndNotWhereThereIsAWall()
        {
            var page = new Rig().Page;
            page.Tab = MezzanineTab.Ends;
            Check(page, "Extremo derecho de todas las líneas").IsChecked = false;
            Assert.All(page.Rack.Lines, line => Assert.Equal((true, false), (line.RailLeft, line.RailRight)));

            Choose(List(page, "Extremo izquierdo del pasillo entre A y B"), "Pared");
            Assert.Equal((true, true), (Check(page, "Extremo izquierdo de la línea A").IsChecked, Check(page, "Extremo izquierdo de la línea A").IsEnabled)); // at its other side there is railing
            Choose(List(page, "Extremo izquierdo de todos los pasillos"), "Pared");
            Assert.Equal((false, false), (Check(page, "Extremo izquierdo de la línea A").IsChecked, Check(page, "Extremo izquierdo de la línea A").IsEnabled));
            Assert.True(page.Rack.Lines[1].RailLeft); // it comes back with the railing
            page.Undo();
            Assert.Equal((true, true), (Check(page, "Extremo izquierdo de la línea A").IsChecked, Check(page, "Extremo izquierdo de la línea A").IsEnabled));

            // In two stretches, the mark still decides where the second one starts.
            Choose(List(page, "Extremo izquierdo de todos los pasillos"), "Pared");
            page.Change(rack => MezzanineEditing.WithFronts(rack, new[] { (1, 5), (1, 6) }, null));
            Assert.Equal((true, true), (Check(page, "Extremo izquierdo de la línea A").IsChecked, Check(page, "Extremo izquierdo de la línea A").IsEnabled));
        }

        [Fact]
        public void TheRailingSaysWhatEachLevelHas()
        {
            var page = new Rig().Page;
            page.Tab = MezzanineTab.Ends;
            string Row(string name) => ((MezzanineText)page.Blocks.OfType<MezzanineTable>().SelectMany(table => table.Rows).First(row => row.Cells[0] is MezzanineText text && text.Text == name).Cells[^1]).Text;
            const string three = "separadores a 4.1, 26.1, 48.1; largueros a 6.4, 28.4, 48.4"; // over the larguero, its entrepaños and the cover
            Assert.Equal(new[] { three, three, three, "largueros a 41.5, 79.5" }, new[] { "Piso 3", "Piso 2", "Piso 1", "Planta baja" }.Select(Row).ToArray());

            // Each level has its own; the others do not change.
            Box(page, "Separadores del barandal, Piso 2").Text = "4";
            Box(page, "Cuántos largueros de barandal, Piso 2").Text = "2";
            Box(page, "Altura del barandal, Piso 2").Text = "60";
            Assert.Equal((three, "separadores a 4.1, 22.1, 42.1, 60.1; largueros a 6.4, 60.4"), (Row("Piso 3"), Row("Piso 2")));
            Choose(List(page, "Largueros del barandal, Piso 1"), "No lleva");
            Assert.Equal((false, false, true), (Box(page, "Cuántos largueros de barandal, Piso 1").IsEnabled, Box(page, "Claro entre largueros, Piso 1").IsEnabled, Box(page, "Altura del barandal, Piso 1").IsEnabled));
            Box(page, "Separadores del barandal, Piso 1").Text = "0";
            Assert.Equal(("nada", false), (Row("Piso 1"), Box(page, "Altura del barandal, Piso 1").IsEnabled));

            // The ground: no separators, and largueros as few as leave the clear asked.
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Separadores del barandal, planta baja");
            Assert.Equal((false, true), (Box(page, "Cuántos largueros de barandal, planta baja").IsEnabled, Box(page, "Claro entre largueros, planta baja").IsEnabled));
            Box(page, "Claro entre largueros, planta baja").Text = "36";
            Assert.Equal(3, Row("Planta baja").Split(',').Length);
            Assert.True(page.IsValid);

            // Of what they are is the same on every level.
            Choose(List(page, "Separador del barandal"), "Estructural");
            Assert.StartsWith("separadores a 6, 28, 48;", Row("Piso 3"));
            Choose(List(page, "Larguero del barandal"), "Tubo 1.9\"");
            Assert.False(List(page, "Peralte del larguero del barandal").IsEnabled); // the tube has one
            Assert.DoesNotContain("Ninguno", List(page, "Larguero del barandal").Options.Select(option => option.Label));
            Box(page, "Altura del barandal, Piso 3").Text = "60";
            Assert.False(page.IsValid); // the posts of the last floor are short for it, and the page says how much
            Box(page, "Cuánto suben los postes").Text = "72";
            Assert.True(page.IsValid);
            Assert.Equal((MezzanineSeparator.Structural, MezzanineBeam.Tube), (page.Rack.Railing.Separator, page.Rack.Railing.Beam));
            Assert.Equal(new[]
            {
                new MezzanineRailLevel(0, MezzanineRailBeams.Bracing, 3, 48, 36), new MezzanineRailLevel(0, MezzanineRailBeams.None, 3, 48, 48), new MezzanineRailLevel(4, MezzanineRailBeams.Railing, 2, 60, 48), new MezzanineRailLevel(3, MezzanineRailBeams.Railing, 3, 60, 48),
            }, page.Rack.Railing.Levels);

            // What the marks of over the table take away has nothing to write, and the ground has none with no line of posts.
            bool[] On() => new[] { "Separadores del barandal, Piso 3", "Cuántos largueros de barandal, Piso 3", "Altura del barandal, Piso 3" }.Select(name => Box(page, name).IsEnabled).Append(List(page, "Largueros del barandal, Piso 3").IsEnabled).ToArray();
            Assert.Equal(new[] { true, true, true, true }, On());
            page.Change(rack => rack with { Railing = rack.Railing with { LongFaces = false } });
            Assert.Equal(new[] { true, false, true, false }, On());
            Assert.StartsWith("separadores a 6,", Row("Piso 3"));
            Assert.DoesNotContain("largueros", Row("Piso 3"));
            page.Change(rack => rack with { Railing = rack.Railing with { Ends = false } });
            Assert.Equal(new[] { false, false, false, false }, On());
            Assert.Equal("nada", Row("Piso 3"));
            Assert.Equal((true, 3), (Box(page, "Claro entre largueros, planta baja").IsEnabled, Row("Planta baja").Split(',').Length)); // those brace: no mark takes them away
            page.Change(rack => MezzanineEditing.RemoveLine(rack, 0));
            Assert.Equal((false, false, "no hay líneas de postes"), (Box(page, "Claro entre largueros, planta baja").IsEnabled, List(page, "Largueros del barandal, planta baja").IsEnabled, Row("Planta baja")));
            for (var undo = 0; undo < 3; undo++) page.Undo();

            // With posts only there is nothing to say of the rails; what there is at the ends of the aisles is still there.
            Choose(List(page, "Tipo de barandal"), "Solo los postes");
            Assert.Equal(MezzanineRailingKind.Posts, page.Rack.Railing.Kind);
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Altura del barandal, Piso 3");
            Assert.Contains(Cells(page), cell => cell.Name == "Extremo izquierdo del pasillo entre A y B");
            page.Undo();
            Assert.Equal(4, page.Rack.Railing.Levels[2].Separators);
            Assert.Contains(Cells(page), cell => cell.Name == "Extremo izquierdo del pasillo entre A y B");
        }

        [Fact]
        public void TheEntrepañosGoByFrontOrByDistance()
        {
            var page = new Rig().Page;
            page.Tab = MezzanineTab.Floors;
            string Left(string name) => ((MezzanineText)page.Blocks.OfType<MezzanineTable>().SelectMany(table => table.Rows).Single(row => row.Cells[0] is MezzanineText text && text.Text == name).Cells[^1]).Text;
            Assert.Equal(("4 por frente, a 24 in", "4 por frente, a 24 in", "4 por frente, a 24 in"), (Left("Pasillo entre A y B"), Left("Todos los pasillos"), Left("Dentro de los racks")));
            Assert.Equal((true, false), (Box(page, "Entrepaños por frente, Pasillo entre A y B").IsEnabled, Box(page, "Distancia entre entrepaños, Pasillo entre A y B").IsEnabled));

            Choose(List(page, "Entrepaños, Pasillo entre A y B"), "Por distancia");
            Assert.Equal((false, true, "18"), (Box(page, "Entrepaños por frente, Pasillo entre A y B").IsEnabled, Box(page, "Distancia entre entrepaños, Pasillo entre A y B").IsEnabled, Box(page, "Distancia entre entrepaños, Pasillo entre A y B").Text));
            Assert.Equal(("6 por frente, a 16 in", "4 por frente, a 24 in", "4 a 6 por frente, a 16 a 24 in"), (Left("Pasillo entre A y B"), Left("Pasillo entre B y C"), Left("Todos los pasillos")));
            Assert.Equal((null, "varía"), (List(page, "Entrepaños, todos los pasillos").Selected, List(page, "Entrepaños, todos los pasillos").Hint));
            Box(page, "Distancia entre entrepaños, Pasillo entre A y B").Text = "3";
            Assert.Equal("Escribe una medida en pulgadas desde 4.", Box(page, "Distancia entre entrepaños, Pasillo entre A y B").Problem);
            Box(page, "Distancia entre entrepaños, Pasillo entre A y B").Text = "";

            // All the aisles at once, and the racks apart.
            Choose(List(page, "Entrepaños, todos los pasillos"), "Por distancia");
            Box(page, "Distancia entre entrepaños, todos los pasillos").Text = "12";
            Assert.Equal(("8 por frente, a 12 in", "4 por frente, a 24 in"), (Left("Pasillo entre D y E"), Left("Dentro de los racks")));
            Choose(List(page, "Entrepaños, dentro de los racks"), "Por distancia");
            Assert.Equal(("6 por frente, a 16 in", new MezzanineJoists(true, 4, 18)), (Left("Dentro de los racks"), page.Rack.InsideJoists));
            page.Undo();
            Assert.Equal("4 por frente, a 24 in", Left("Dentro de los racks"));

            // An IPR beam carries no entrepaños.
            Choose(List(page, "Apoyo del piso, Pasillo entre A y B"), "Viga IPR en cada poste");
            Assert.Equal((string.Empty, false), (Left("Pasillo entre A y B"), List(page, "Entrepaños, Pasillo entre A y B").IsEnabled));
            Assert.True(List(page, "Entrepaños, todos los pasillos").IsEnabled);
            page.Change(rack => rack with { Aisles = rack.Aisles.Select(aisle => aisle with { Support = MezzanineAisleSupport.Beam }).ToArray() });
            Assert.Equal((string.Empty, false, true), (Left("Todos los pasillos"), List(page, "Entrepaños, todos los pasillos").IsEnabled, List(page, "Entrepaños, dentro de los racks").IsEnabled));
        }

        [Fact]
        public void AStairIsAtTheEndOfAnAisleOrBesideALine()
        {
            var page = new Rig().Page;
            page.Tab = MezzanineTab.Ends;
            var place = List(page, "Junto a de Escalera 1");
            Assert.Equal("Pasillo entre A y B", place.Selected?.Label);
            Choose(place, "Línea C");
            Assert.Equal((3, false), (page.Rack.Accesses[0].At, page.Rack.Accesses[0].InAisle));
            Choose(List(page, "Junto a de Escalera 1"), "Pasillo entre D y E");
            Assert.Equal((5, true), (page.Rack.Accesses[0].At, page.Rack.Accesses[0].InAisle));
            Choose(List(page, "Lado de Escalera 1"), "Arriba");
            Assert.Equal("Celda 1", List(page, "Junto a de Escalera 1").Selected?.Label);
            Assert.True(page.IsValid);
        }

        [Fact]
        public void TheLevelsOfATypeAreEditedOneByOne()
        {
            var page = new Rig().Page;
            page.Tab = MezzanineTab.Fronts;
            var type = page.Rack.Types[0];
            Press(page, "Agregar nivel, Entre el Piso 1 y el Piso 2");
            Assert.Equal(type.Sections[1].Count + 1, page.Rack.Types[0].Sections[1].Count);
            page.Undo();
            Box(page, "Separación del nivel 2").Text = "18";
            Choose(List(page, "Larguero del nivel 2"), "Tubo 1.9\"");
            Choose(List(page, "Superficie del nivel 2"), "Nada");
            var level = page.Rack.Types[0].Sections[0][1];
            Assert.Equal((18, MezzanineBeam.Tube, MezzanineSurface.None), (level.Separation, level.Beam, level.Surface));

            Press(page, "Duplicar el tipo de frente");
            Assert.Equal(5, page.Rack.Types.Count);
            Press(page, "Quitar el tipo de frente"); // the copy is the one shown, and nothing uses it
            Assert.Equal(4, page.Rack.Types.Count);
        }

        // ------------------------------------------------------------------ the matrix

        [Fact]
        public void TheMatrixSelectsAndChangesOnlyWhatIsSelected()
        {
            var page = new Rig().Page;
            page.Tab = MezzanineTab.Matrix;
            page.Pick(3, 1); // line A, cell 2
            page.Pick(5, 3, extend: true); // to line B, cell 4
            Assert.Equal(6, page.Selection.Count);
            Choose(List(page, "Tipo de frente"), "Columna");
            Assert.All(new[] { 1, 2 }, line => Assert.Equal(new[] { "m1", "co", "co", "co", "pa" }, page.Rack.Lines[line].Cells.Take(5)));
            Assert.Equal("m2", page.Rack.Lines[3].Cells[1]);

            page.Pick(3, 5);
            Choose(List(page, "Larguero del Piso 1, cara de arriba"), "Ninguno");
            Assert.Equal(MezzanineBeam.None, MezzanineRules.BeamAt(page.Rack, 1, 5, 0, MezzanineFace.Up));
            Assert.Equal(MezzanineBeam.Inverted, MezzanineRules.BeamAt(page.Rack, 1, 6, 0, MezzanineFace.Up));

            page.Pick(4, 6); // the aisle between A and B: a hole for a stair
            page.Pick(4, 7, toggle: true);
            Check(page, "Piso 1 en lo seleccionado").IsChecked = false;
            Assert.Equal(new[] { true, false, false, true }, Enumerable.Range(5, 4).Select(cell => MezzanineRules.HasFloor(page.Rack, 2, cell, 0)).ToArray());
            Assert.Equal("23", page.MatrixCell(4, 6).Text);
        }

        [Fact]
        public void SomeFrontsTakeLevelsOfTheirOwn()
        {
            var page = new Rig().Page;
            page.Tab = MezzanineTab.Matrix;
            page.Pick(3, 0);
            Press(page, "Niveles solo para lo seleccionado");
            Assert.Equal(MezzanineTab.Fronts, page.Tab);
            Box(page, "Separación del nivel 2").Text = "20";
            Assert.Equal((20, 12), (page.Rack.Types.Single(type => type.Id == page.Rack.Lines[1].Cells[0]).Sections[0][1].Separation, page.Rack.Types[0].Sections[0][1].Separation));
            Assert.Equal("m1", page.Rack.Lines[1].Cells[1]);
        }

        [Fact]
        public void WithFewerCellsTheSelectionStaysInside()
        {
            var page = new Rig().Page;
            page.Pick(11, 11);
            page.Change(rack => MezzanineEditing.WithCells(rack, 5));
            Assert.Equal(new[] { (0, 0) }, page.Selection);
            page.Tab = MezzanineTab.Matrix;
            Assert.True(Cells(page).Any());
        }

        // ------------------------------------------------------------------ what it asks AutoCAD

        [Fact]
        public void InsertHandsTheMezzanineAndItsViewsAndItBecomesTheOneOpened()
        {
            var rig = new Rig();
            rig.Open();
            var page = rig.Page;
            page.NameText = "Norte";
            var sent = page.Rack;
            page.Insert();
            var request = Assert.Single(rig.Door.Writes);
            Assert.Same(sent, request.Rack);
            Assert.Equal((Session, (string?)null, 5), (request.Session, request.RackId, request.Insert.Count));
            Assert.Equal((true, false, MezzanineDoorRules.InsertWaitingText), (rig.Window.IsWaitingForAutoCad, page.CanInsert, page.StatusText));

            rig.Door.Start(request.RequestId);
            Assert.Equal(MezzanineDoorRules.InsertTakenText, page.StatusText);

            // What changes meanwhile does not reach the request, and stays to be written.
            page.Change(rack => rack with { Net = true });
            rig.Door.Written(Done(request, "MEZ-9", "Norte 2"));
            Assert.Equal((true, "MEZ-9", "Norte 2", true, "Norte 2"), (page.IsEditing, page.OpenedRackId, page.OpenedName, page.IsDirty, page.NameText));
            Assert.Equal((false, "Hecho.", false), (rig.Window.IsWaitingForAutoCad, page.StatusText, page.StatusFailed));
            Assert.Empty(page.ChosenViews); // the next insertion starts with none
            Assert.Equal((true, false), (page.CanUpdate, page.CanInsert));

            page.UpdateDrawing();
            var update = rig.Door.Writes.Last();
            Assert.Equal(("MEZ-9", 0, true), (update.RackId, update.Insert.Count, update.Rack.Net));
            rig.Door.Written(Done(update, "MEZ-9", "Norte 2"));
            Assert.False(page.IsDirty);
        }

        [Fact]
        public void OnlyTheAnswerOfItsRequestCounts()
        {
            var rig = new Rig();
            rig.Page.Insert();
            var request = rig.Door.Writes.Single();
            rig.Door.Written(new MezzanineWritten(request.RequestId + 1, true, false, "otro", "X", "X"));
            Assert.True(rig.Page.IsWaiting);
            rig.Door.Written(MezzanineDoorRules.Cancelled(request));
            Assert.Equal((false, false, MezzanineDoorRules.CancelledText, false), (rig.Page.IsWaiting, rig.Page.IsEditing, rig.Page.StatusText, rig.Page.StatusFailed));

            rig.Page.Insert();
            rig.Window.StopWaiting();
            Assert.Equal(rig.Door.Writes.Last().RequestId, Assert.Single(rig.Door.Abandoned));
            Assert.Equal(MezzanineDoorRules.WriteStoppedText, rig.Page.StatusText);
        }

        [Fact]
        public void ARefusalIsSaidAndNothingWaits()
        {
            var rig = new Rig();
            rig.Door.Answer = RackCadClassicResult.Without(RackCadClassicStatus.Busy, "hay una orden en curso.");
            rig.Page.Insert();
            Assert.Equal((false, true, true), (rig.Page.IsWaiting, rig.Page.StatusFailed, rig.Page.CanInsert));

            var blind = new Rig(withDoor: false);
            Assert.Equal((false, MezzaninePageViewModel.NoDoorText), (blind.Page.CanInsert, blind.Page.InsertReason));
            Assert.True(blind.Page.IsValid);
        }

        [Fact]
        public void AMezzanineOfTheListOpensInThePage()
        {
            var rig = new Rig();
            rig.Window.OpenRack("DIN-1");
            Assert.False(rig.Window.ShowMezzanineOffer);
            var norte = rig.OpenNorte();
            Assert.Equal(("MEZ-1", Session), (rig.Door.Reads[0].RackId, rig.Door.Reads[0].Session));
            Assert.True(rig.Window.ShowMezzanineOffer);
            Assert.True(rig.Window.IsMezzaninePage);
            Assert.Same(norte, rig.Page.Rack);
            Assert.Equal((true, false, false, "Del dibujo", true, 0), (rig.Page.IsEditing, rig.Page.IsDirty, rig.Page.CanUndo, rig.Page.StateText, rig.Page.CanUpdate, rig.Page.ChosenViews.Count));

            // With changes not written another one does not open over it, and the same one is only shown.
            rig.Page.Change(rack => rack with { Net = true });
            rig.Window.OpenRack("MEZ-2");
            rig.Window.EditMezzanineHere();
            Assert.Single(rig.Door.Reads);
            Assert.Equal(MezzanineDoorRules.UnwrittenText("Norte"), rig.Window.ActionMessage);
            rig.Window.OpenRack("MEZ-1");
            rig.Window.EditMezzanineHere();
            Assert.Single(rig.Door.Reads);
            Assert.Equal(MezzanineDoorRules.AlreadyOpenText("Norte"), rig.Window.ActionMessage);

            rig.Page.StopEditing();
            Assert.Equal((false, true), (rig.Page.IsEditing, rig.Page.Rack.Net));
        }

        [Fact]
        public void AReadDoesNotOpenOverWhatWasChangedWhileItWaited()
        {
            var rig = new Rig();
            rig.Window.OpenRack("MEZ-1");
            rig.Window.EditMezzanineHere();
            rig.Page.Change(rack => rack with { Net = true });
            rig.Door.Read(Answered(rig.Door.Reads.Single(), Example with { Name = "Norte" }));
            Assert.Equal((false, true, MezzanineDoorRules.ChangedWhileReadingText, true), (rig.Page.IsEditing, rig.Page.Rack.Net, rig.Page.StatusText, rig.Page.StatusFailed));
        }

        [Fact]
        public void RackEditarOpensItInsideItsCommandAndSaysIt()
        {
            var rig = new Rig();
            rig.Door.DuringTheRead = read => rig.Door.Read(Answered(read, Example with { Name = "Norte" }));
            var ask = rig.Door.Ask(RackCadShortcutTarget.MezzanineRack, "MEZ-1");
            Assert.True(ask.Taken);
            Assert.True(rig.Window.IsMezzaninePage);
            Assert.Equal("RackCad: el mezzanine en «Mezzanine» de la ventana RackCad: se abrió el mezzanine «Norte».", RackCadShortcutRules.CommandLineText(ask));

            var other = new Rig();
            other.Door.DuringTheRead = read => other.Door.Read(MezzanineDesignRead.Refused(read.RequestId, read.RackId, "Norte", MezzanineDoorRules.GoneText));
            Assert.EndsWith(MezzanineDoorRules.GoneText, RackCadShortcutRules.CommandLineText(other.Door.Ask(RackCadShortcutTarget.MezzanineRack, "MEZ-1")));
            Assert.False(other.Page.IsEditing);
        }

        [Fact]
        public void AnotherDrawingDoesNotTakeItAndItsClosingLetsItGo()
        {
            var rig = new Rig();
            rig.OpenNorte();
            rig.Present(8);
            Assert.Equal((false, MezzanineDoorRules.OtherDrawingOfText("Norte")), (rig.Page.CanUpdate, rig.Page.UpdateTip));

            rig.Page.Reset(); // «Deshacer» does not go back to a drawing that is no longer there
            rig.Summary.Dead.Add(Session);
            rig.Present(9);
            rig.Page.Undo();
            Assert.Equal((false, "Norte", true), (rig.Page.IsEditing, rig.Page.Rack.Name, rig.Page.IsDirty));

            var open = new Rig();
            var norte = open.OpenNorte();
            open.Summary.Dead.Add(Session);
            open.Present(8);
            Assert.Equal((false, true, "Sin insertar"), (open.Page.IsEditing, open.Page.IsDirty, open.Page.StateText));
            Assert.Same(norte, open.Page.Rack);
            Assert.StartsWith("Se cerró el dibujo", open.Page.StatusText);
        }

        [Fact]
        public void ResetAndUndoBringBackTheOneOfTheDrawing()
        {
            var rig = new Rig();
            var norte = rig.OpenNorte();
            rig.Page.Reset();
            Assert.Equal((false, false, "Sin insertar"), (rig.Page.IsEditing, rig.Page.IsDirty, rig.Page.StateText));
            rig.Page.Undo();
            Assert.Same(norte, rig.Page.Rack);
            Assert.Equal(("MEZ-1", false, true), (rig.Page.OpenedRackId, rig.Page.IsDirty, rig.Page.CanUpdate));

            // While a write waits, its answer is about the mezzanine of the page: another one does not take its place.
            rig.Page.Reset();
            rig.Page.IsViewsOpen = true;
            rig.Page.ViewGroups[0].Views[0].IsChecked = true; // the general plan
            rig.Page.Insert();
            Assert.Equal((true, false), (rig.Page.IsWaiting, rig.Page.CanUndo));
            rig.Page.Undo();
            Assert.NotSame(norte, rig.Page.Rack);
            rig.Window.StopWaiting();
            Assert.True(rig.Page.CanUndo);
        }

        // «Actualizar» of one that is gone from the drawing: what the page shows stays, as a new one that can be inserted.
        [Fact]
        public void AMezzanineThatIsGoneLetsGo()
        {
            var rig = new Rig();
            rig.OpenNorte();
            rig.Page.Change(rack => rack with { Net = true });
            rig.Page.UpdateDrawing();
            rig.Door.Written(MezzanineDoorRules.Refused(rig.Door.Writes.Single(), MezzanineDoorRules.GoneText));
            Assert.Equal((false, true, MezzanineDoorRules.GoneText, true), (rig.Page.IsEditing, rig.Page.Rack.Net, rig.Page.StatusText, rig.Page.StatusFailed));

            // Any other refusal keeps it opened.
            var other = new Rig();
            other.OpenNorte();
            other.Page.Change(rack => rack with { Net = true });
            other.Page.UpdateDrawing();
            other.Door.Written(MezzanineDoorRules.Refused(other.Door.Writes.Single(), "Una capa está bloqueada."));
            Assert.Equal((true, true), (other.Page.IsEditing, other.Page.IsDirty));
        }

        // What the window says of any other rack with changes not written: the list, the BOM and the warning before closing.
        [Fact]
        public void TheWindowKnowsTheMezzanineHasChangesToWrite()
        {
            var rig = new Rig();
            rig.OpenNorte();
            var bom = (IRackBomPageHost)rig.Window;
            Assert.Null(rig.Window.UnwrittenWorkOf(Session));
            Assert.DoesNotContain(bom.UnwrittenDraftsOf(Session), draft => draft.RackId == "MEZ-1");

            rig.Page.Change(rack => rack with { Net = true });
            Assert.Contains("Norte", rig.Window.UnwrittenWorkOf(Session));
            Assert.Contains(bom.UnwrittenDraftsOf(Session), draft => draft.RackId == "MEZ-1");
            Assert.NotNull(bom.DraftBomOf(Session, "MEZ-1"));
            Assert.Null(bom.DraftBomOf(Session, "MEZ-2"));
            Assert.Null(rig.Window.UnwrittenWorkOf(new SessionId(8)));

            rig.Page.UpdateDrawing();
            Assert.Contains("Norte", rig.Window.UnwrittenWorkOf(Session)); // AutoCAD is writing it
            rig.Door.Written(Done(rig.Door.Writes.Single(), "MEZ-1", "Norte"));
            Assert.Null(rig.Window.UnwrittenWorkOf(Session));
        }

        // The number of a line is in its views of the drawing: one that was given is not given again, not even after «Deshacer».
        [Fact]
        public void ANumberOfALineIsNotGivenTwice()
        {
            var page = new Rig().Page;
            Press(page, "Agregar línea de postes");
            var first = page.Rack.Lines.Last().Id;
            page.Undo();
            Assert.Equal((6, false), (page.Rack.Lines.Count, page.IsDirty));
            Press(page, "Agregar línea de postes");
            Assert.True(page.Rack.Lines.Last().Id > first);
        }

        [Fact]
        public void ABoxThatCannotBeWrittenHasNothingToCorrect()
        {
            var page = new Rig().Page;
            page.Tab = MezzanineTab.Frames;
            Check(page, "Altura automática de Cabecera 340").IsChecked = false;
            Box(page, "Altura de Cabecera 340").Text = "alta";
            Assert.False(page.CanInsert);
            Check(page, "Altura automática de Cabecera 340").IsChecked = true;
            Assert.Equal((false, string.Empty), (Box(page, "Altura de Cabecera 340").IsEnabled, Box(page, "Altura de Cabecera 340").Problem));
            Assert.True(page.CanInsert);
        }

        [Fact]
        public void TheCutsMarkedOfOtherCellsStay()
        {
            var page = new Rig().Page;
            MezzanineViewKey Cut(int cell) => new(MezzanineViewKind.Section, cell);
            Choose((MezzanineList)PreviewFields(page, () => Press(page.PreviewBar, "Dibujo: Corte")).Single(cell => cell.Name == "Celda del corte"), "Por la celda 4");
            Assert.Equal("Cortes", page.ViewGroups[1].Title);
            page.ViewGroups[1].Views.Single(view => view.Key == Cut(4)).IsChecked = true;
            Choose((MezzanineList)page.PreviewBar.Fields.Single(cell => cell.Name == "Celda del corte"), "Por la celda 7");
            Assert.Equal(new[] { 1, 4, 7 }, page.ViewGroups[1].Views.Select(view => view.Key.Number));
            Assert.Equal(new[] { 1, 4 }, page.ChosenViews.Where(key => key.Kind == MezzanineViewKind.Section).Select(key => key.Number));
        }

        [Fact]
        public void ManyViewsAreMarkedAtOnce()
        {
            var page = new Rig().Page;
            void Mark(string name) => page.ViewMarks.Buttons.Single(button => button.Text == name).Press();
            int[] Cuts() => page.ChosenViews.Where(key => key.Kind == MezzanineViewKind.Section).Select(key => key.Number).ToArray();
            int Count(params MezzanineViewKind[] kinds) => page.ChosenViews.Count(key => kinds.Contains(key.Kind));

            Mark("Todos los cortes");
            page.Change(rack => MezzanineEditing.WithCells(rack, 8)); // the ones of the cells that go, go with them
            Assert.Equal(Enumerable.Range(1, 8), Cuts());
            Assert.Equal(8, page.ViewGroups[1].Views.Count);
            page.Undo();
            Mark("Todos los cortes");
            Assert.Equal(Enumerable.Range(1, 12), Cuts());
            Assert.Equal(4, Count(MezzanineViewKind.Plan)); // the others keep their marks

            // Of the equal ones, the first, which says the ones it stands for.
            Mark("Solo los cortes distintos");
            Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 12 }, Cuts());
            Assert.Equal(new[] { "Corte por la celda 3", "Corte por la celda 4 (igual en la 7 a 9, 11)" }, page.ViewGroups[1].Views.Skip(2).Take(2).Select(view => view.Text).ToArray());
            page.ViewGroups[1].Views[0].IsChecked = false;
            Assert.Equal(6, Cuts().Length);

            Mark("Todas las frontales");
            Assert.Equal(1 + 2 * 5, Count(MezzanineViewKind.FrontUp, MezzanineViewKind.FrontDown)); // a line of posts has one
            Mark("Todas las laterales");
            Assert.Equal(5, Count(MezzanineViewKind.Lateral));
            Assert.Equal((6, 4), (Cuts().Length, Count(MezzanineViewKind.Plan)));

            // With another change in the mezzanine the equal ones may be others: the marks stay, and nothing is said of them.
            page.Change(rack => MezzanineEditing.WithAisleFloor(rack, new[] { (3, 7) }, 1, false));
            Assert.Equal(6, Cuts().Length);
            Assert.DoesNotContain(page.ViewGroups[1].Views, view => view.Text.Contains("igual"));

            Mark("Ninguna");
            Assert.Empty(page.ChosenViews);
            Assert.False(page.CanInsert);
        }

        private static void Press(MezzanineFields bar, string name) => bar.Fields.OfType<MezzanineButtons>().SelectMany(buttons => buttons.Buttons).Single(button => button.Name == name).Press();

        private static IEnumerable<MezzanineCell> PreviewFields(MezzaninePageViewModel page, Action first)
        {
            first();
            return page.PreviewBar.Fields;
        }

        // The floor moved: the levels a type takes from a Selectivo are cut again at its height.
        [Fact]
        public void ALinkedTypeIsCutAgainWhenAFloorMoves()
        {
            var rig = new Rig();
            var page = rig.Page;
            page.Tab = MezzanineTab.Fronts;
            Press(page, "Leer los niveles del dibujo");
            var floor = page.Rack.Floors[0].Height;
            var from = MezzanineGrid.Of(page.Rack, LoadedCatalog.Value).Base;
            rig.Door.Read(new MezzanineDesignRead(rig.Door.Reads.Single().RequestId, null, false, null, null, null, new[]
            {
                new MezzanineLevelSet(new MezzanineLevelSource(MezzanineSourceKind.Selective, "S1", 1, "Selectivo «Uno», frente 1"),
                    Enumerable.Range(1, 6).Select(level => new MezzanineSourceLevel(from + 24 * level, MezzanineBeam.Step, 4, MezzanineSurface.None)).ToArray()),
            }));
            Choose(List(page, "Niveles tomados de"), "Selectivo «Uno», frente 1");
            var below = page.Rack.Types[0].Sections[0].Count;
            page.Tab = MezzanineTab.Floors;
            Box(page, "Altura del Piso 1").Text = MezzanineNumbers.Plain(floor - 24);
            Assert.True(page.Rack.Types[0].Sections[0].Count < below, below + " → " + page.Rack.Types[0].Sections[0].Count);
            page.Undo();
            Assert.Equal(below, page.Rack.Types[0].Sections[0].Count);
        }

        [Fact]
        public void ATypeTakesItsLevelsFromTheDrawing()
        {
            var rig = new Rig();
            var page = rig.Page;
            page.Tab = MezzanineTab.Fronts;
            Press(page, "Leer los niveles del dibujo");
            var request = rig.Door.Reads.Single();
            Assert.Null(request.RackId);
            var grid = MezzanineGrid.Of(page.Rack, LoadedCatalog.Value);
            MezzanineLevelSet Set(double first) => new(new MezzanineLevelSource(MezzanineSourceKind.Selective, "S1", 1, "Selectivo «Uno», frente 1"),
                new[] { new MezzanineSourceLevel(grid.Base + first, MezzanineBeam.Step, 4, MezzanineSurface.None) });
            rig.Door.Read(new MezzanineDesignRead(request.RequestId, null, false, null, null, null, new[] { Set(10) }));
            Choose(List(page, "Niveles tomados de"), "Selectivo «Uno», frente 1");
            Assert.Equal(("S1", 10.0), (page.Rack.Types[0].Source.Id, page.Rack.Types[0].Sections[0].Single().Separation));
            Assert.False(Box(page, "Separación del nivel 1").IsEnabled); // they are the ones of the Selectivo

            // The Selectivo changed: reading again brings its levels.
            Press(page, "Leer los niveles del dibujo");
            rig.Door.Read(new MezzanineDesignRead(rig.Door.Reads.Last().RequestId, null, false, null, null, null, new[] { Set(16) }));
            Assert.Equal(16.0, page.Rack.Types[0].Sections[0].Single().Separation);
            Assert.StartsWith("«Módulo 1» tomó los niveles", page.StatusText);

            Choose(List(page, "Niveles tomados de"), "Definidos aquí");
            Assert.Null(page.Rack.Types[0].Source);
            Assert.Equal(16.0, page.Rack.Types[0].Sections[0].Single().Separation);
        }

        // The fronts of a Selectivo that are equal are one row of the list, also for a type linked to one that is not the first.
        [Fact]
        public void TheEqualFrontsOfASelectivoAreOneRow()
        {
            var rig = new Rig();
            var page = rig.Page;
            page.Tab = MezzanineTab.Fronts;
            var grid = MezzanineGrid.Of(page.Rack, LoadedCatalog.Value);
            MezzanineLevelSet Set(string name, double first, params int[] fronts) => new(new MezzanineLevelSource(MezzanineSourceKind.Selective, "S1", fronts[0], name),
                new[] { new MezzanineSourceLevel(grid.Base + first, MezzanineBeam.Step, 4, MezzanineSurface.None) }) { Fronts = fronts };
            void Read(params MezzanineLevelSet[] sets)
            {
                Press(page, "Leer los niveles del dibujo");
                rig.Door.Read(new MezzanineDesignRead(rig.Door.Reads.Last().RequestId, null, false, null, null, null, sets));
            }

            page.Change(rack => MezzanineEditing.WithSource(rack, grid, "m1", Set("Selectivo «Uno», frente 3", 10, 3)));
            Read(Set("Selectivo «Uno», frentes 1 a 3", 10, 1, 2, 3), Set("Selectivo «Uno», frente 4", 20, 4));
            Assert.Equal(new[] { "Definidos aquí", "Selectivo «Uno», frentes 1 a 3", "Selectivo «Uno», frente 4" }, List(page, "Niveles tomados de").Options.Select(option => option.Label).ToArray());
            Assert.Equal("Selectivo «Uno», frentes 1 a 3", List(page, "Niveles tomados de").Selected?.Label);
            Assert.Equal((3, 10.0), (page.Rack.Types[0].Source.Front, page.Rack.Types[0].Sections[0].Single().Separation));

            // The day front 3 is not like the others, the type goes on with front 3.
            Read(Set("Selectivo «Uno», frentes 1 a 2", 10, 1, 2), Set("Selectivo «Uno», frentes 3 a 4", 20, 3, 4));
            Assert.Equal((3, 20.0), (page.Rack.Types[0].Source.Front, page.Rack.Types[0].Sections[0].Single().Separation));
            Assert.Equal("Selectivo «Uno», frentes 3 a 4", List(page, "Niveles tomados de").Selected?.Label);
        }

        [Fact]
        public void TheCabeceraIsEditedInItsOwnEditor()
        {
            var page = new Rig().Page;
            page.Tab = MezzanineTab.Frames;
            Press(page, "Editar la cabecera Cabecera 340");
            var editor = page.Cabecera;
            Assert.NotNull(editor);
            Assert.Equal((false, "Para sus postes"), (editor.OffersCopy, editor.StatusText));
            Assert.DoesNotContain("plantilla", editor.SubLine, StringComparison.OrdinalIgnoreCase);
            editor.Back();
            Assert.Null(page.Cabecera);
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

        private static MezzaninePageView ShownIn(Rig rig, out RackCadWindowView window)
        {
            window = new RackCadWindowView(rig.Window);
            rig.Open();
            var page = Assert.IsType<MezzaninePageView>(window.MezzaninePage.Content);
            page.Show();
            Lay(window);
            return page;
        }

        [Fact]
        public void TheViewShowsEveryTabAndItsButtonsDoWhatTheySay()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var page = ShownIn(rig, out var window);
                Assert.Equal(Visibility.Visible, window.MezzaninePage.Visibility);
                Assert.True(page.Painted.Pieces > 100);
                foreach (MezzanineTab tab in Enum.GetValues(typeof(MezzanineTab)))
                {
                    Click(Descendants<Button>(page.MezzanineTabs).Single(button => ((MezzanineButton)button.DataContext).Name == "Pestaña " + rig.Page.Tabs.Buttons[(int)tab].Text));
                    Assert.Equal(tab, rig.Page.Tab);
                    page.Show();
                    Lay(window);

                    // Every box, list and mark of the tab is on the screen with its name.
                    var names = Descendants<Control>(page).Select(AutomationProperties.GetName).ToHashSet(StringComparer.Ordinal);
                    Assert.All(Cells(rig.Page).Where(cell => cell.Name.Length > 0), cell => Assert.Contains(cell.Name, names));
                    Assert.Equal(tab == MezzanineTab.Matrix, page.MezzanineMatrixPanel.Visibility == Visibility.Visible);
                }

                Assert.False(page.MezzanineUpdateButton.IsEnabled);
                Assert.Equal(Visibility.Collapsed, page.MezzanineViewsPanel.Visibility);
                Click(page.MezzanineViewsButton);
                Assert.Equal(Visibility.Visible, page.MezzanineViewsPanel.Visibility);
                Click(page.MezzanineInsertButton);
                Assert.Single(rig.Door.Writes);
            });
        }

        [Fact]
        public void TheMatrixIsPressedWhereItsCellsAre()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var page = ShownIn(rig, out var window);
                rig.Page.Tab = MezzanineTab.Matrix;
                page.Show();
                Lay(window);
                var matrix = page.MezzanineMatrix;
                for (var row = 0; row < rig.Page.MatrixRows; row++)
                    for (var cell = 0; cell < rig.Page.MatrixColumns; cell++) Assert.Equal((row, cell), matrix.At(matrix.Middle(row, cell)));

                matrix.Press(3, 2, System.Windows.Input.ModifierKeys.None);
                matrix.Press(7, 4, System.Windows.Input.ModifierKeys.Shift);
                Assert.Equal(9, rig.Page.Selection.Count);
                matrix.Press(4, -1, System.Windows.Input.ModifierKeys.None); // the head of an aisle: all of it
                Assert.Equal((12, true), (rig.Page.Selection.Count, rig.Page.AreAislesSelected));
            });
        }

        // The list whose own choice makes the tab again: its options cannot be replaced inside its commit (WPF throws, and AutoCAD with it).
        [Fact]
        public void AListThatMakesItsTabAgainIsReplacedAfterItsGesture()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var page = ShownIn(rig, out var window);
                ComboBox Combo(string name) => Descendants<ComboBox>(page).Single(box => AutomationProperties.GetName(box) == name);
                var combo = Combo("Qué es la línea B");
                combo.IsDropDownOpen = true;
                combo.SelectedIndex = 1;
                Assert.Equal(MezzanineLineKind.Posts, rig.Page.Rack.Lines[2].Kind);
                Assert.Contains(combo, Descendants<ComboBox>(page)); // still there until the gesture ends
                combo.IsDropDownOpen = false;
                page.Show();
                Lay(window);
                Assert.NotSame(combo, Combo("Qué es la línea B"));
                Assert.Equal(1, Combo("Qué es la línea B").SelectedIndex);
            });
        }

        [Fact]
        public void TheNamesOfThePageDoNotRepeatTheOnesOfTheWindow()
        {
            StaTestRunner.Run(() =>
            {
                var page = ShownIn(new Rig(), out var window);
                var inside = new FrameworkElement[] { page }.Concat(Descendants<FrameworkElement>(page)).ToList();
                var named = inside.OfType<Control>().Select(AutomationProperties.GetName).Where(name => !string.IsNullOrEmpty(name)).ToList();
                Assert.Equal(named.Distinct(StringComparer.Ordinal), named);
                var outside = Descendants<FrameworkElement>(window).Except(inside).Select(AutomationProperties.GetName).Where(name => !string.IsNullOrEmpty(name)).ToHashSet(StringComparer.Ordinal);
                Assert.DoesNotContain(named, outside.Contains);
            });
        }

        [Fact]
        public void TheOfferOfTheListOpensIt()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var window = new RackCadWindowView(rig.Window);
                rig.Window.OpenRack("MEZ-1");
                Lay(window);
                Assert.Equal(Visibility.Visible, window.MezzanineOfferPanel.Visibility);
                Click(Descendants<Button>(window.MezzanineOfferPanel).Single(button => button.Name == "EditMezzanineHereButton"));
                Assert.Single(rig.Door.Reads);
                Assert.Equal("MEZ-1", rig.Door.Reads[0].RackId);
            });
        }
    }
}
