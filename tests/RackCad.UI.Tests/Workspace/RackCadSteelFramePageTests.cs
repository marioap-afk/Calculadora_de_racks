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
    public class RackCadSteelFramePageTests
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
            public void Read(SteelFrameRead read) => SteelFrameRead?.Invoke(read.Templates == null || read.Beams != null ? read : read with { Columns = Array.Empty<SteelColumnTemplate>(), Beams = Array.Empty<SteelBeamTemplate>() });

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
            public Rig(bool withDoor = true, string library = "", SteelBeamTemplate[]? beams = null, SteelColumnTemplate[]? columns = null, params SteelFrameTemplateEntry[] templates)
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
                    if (request.RackId == null) Door.Read(new SteelFrameRead(request.RequestId, null, false, null, null, null, templates) { Columns = columns ?? Array.Empty<SteelColumnTemplate>(), Beams = beams ?? Array.Empty<SteelBeamTemplate>() });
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

        private static SteelFrameTemplateEntry Entry(string id, string name, SteelFrameContent content, params string[] frames) =>
            new(new SteelFrameTemplate(id, name, content), frames.Select(frame => new SteelFrameOfDrawing(frame, frame, Start with { TemplateId = id })).ToArray());

        private static IEnumerable<MezzanineCell> Cells(SteelFramePageViewModel page) =>
            page.Blocks.SelectMany(block => block.Cells).SelectMany(cell => cell is MezzanineButtons buttons ? (IEnumerable<MezzanineCell>)buttons.Buttons : new[] { cell });

        private static SteelBeamMeasure Box(SteelFramePageViewModel page, string name) => Cells(page).OfType<SteelBeamMeasure>().Single(cell => cell.Name == name);

        private static MezzanineList List(SteelFramePageViewModel page, string name) => Cells(page).OfType<MezzanineList>().Single(cell => cell.Name == name);

        private static MezzanineCheck Check(SteelFramePageViewModel page, string name) => Cells(page).OfType<MezzanineCheck>().Single(cell => cell.Name == name);

        private static void Press(SteelFramePageViewModel page, string name) => Cells(page).OfType<MezzanineButton>().Single(cell => cell.Name == name).Press();

        // Of the base the column A has, its own or the one of its column.
        private static double WidthOf(SteelFramePageViewModel page) => page.Parts.Left.Parts.Column.Content.Base.Width;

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
            Assert.Equal((240.0, 144.0, "AISC-W-W12X65", "AISC-W-W21X44", SteelFrameJointKind.HaunchPlate), (page.Frame.Span, page.Frame.Height, page.Frame.Content.Left.Column.SectionId, page.Frame.Content.Beam.SectionId, page.Frame.Content.Left.Joint.Kind));
            Assert.Equal((false, false, false, "Sin insertar"), (page.HasErrors, page.IsDirty, page.IsEditing, page.StateText));
            Assert.Equal((true, string.Empty), (page.CanInsert, page.InsertReason));
            Assert.Equal((false, SteelFramePageViewModel.NotInsertedText), (page.CanUpdate, page.UpdateTip));
            Assert.Equal(new[] { "Marco", "Uniones", "Columnas", "Viga", "Bases", "BOM" }, page.Tabs.Buttons.Select(tab => tab.Text).ToArray());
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

        private static readonly string[] SomeColumns = { "AISC-W-W12X65", "AISC-HSS-RECT-HSS8X8X_375", "AISC-W-W8X31" };

        private static readonly SteelBeamTemplate Beam = new("B1", "V-1", SteelFrameEditing.BeamOf("AISC-W-W18X50"));

        private static readonly SteelColumnTemplate Column = new("K1", "C-1", SteelFrameEditing.ColumnOf("AISC-W-W10X49", Sections));

        private static SteelFrame With(SteelFrame frame, bool isRight, bool isBoth, Func<SteelFrameSide, SteelFrameSide> change) => SteelFrameEditing.With(frame, isRight, isBoth, change);

        private static SteelFrame Of(string column, SteelFrameJointKind kind, SteelFrame? frame = null, bool isRight = false, bool isBoth = true) =>
            With(frame ?? Start, isRight, isBoth, side => SteelFrameEditing.WithColumn(side, SteelFrameEditing.ColumnOf(column, Sections), null, Sections) with { Joint = SteelFrameJoints.New(kind) });

        private static SteelFrameJoint Joint(SteelFramePageViewModel page) => page.Frame.Content.Left.Joint;

        // Everything a tab shows reads, whatever the frame has, and every name is said once: a screen reader and a test find one thing.
        [Fact]
        public void EveryTabShowsItsPartsAndNoNameRepeats()
        {
            foreach (var section in SomeColumns)
                foreach (var kind in Enum.GetValues<SteelFrameJointKind>())
                    foreach (var isBoth in new[] { true, false })
                    {
                        var page = new Rig(beams: new[] { Beam }, columns: new[] { Column }).Open();
                        page.Change(frame => Of(section, kind, frame, isRight: true, isBoth));
                        if (!isBoth) page.ChangeContent(content => content with { Beam = Beam.Content, BeamTemplateId = Beam.Id, BeamTemplateName = Beam.Name, Right = content.Right with { Base = SteelFrameEditing.BaseFor(content.Right, Sections), Top = new SteelFrameTop(null, 0.5) } });
                        foreach (var tab in Enum.GetValues<SteelFramePageTab>())
                        {
                            page.Tab = tab;
                            foreach (var side in tab switch { SteelFramePageTab.Joints => new[] { "Unión con la columna A", "Unión con la columna B" }, SteelFramePageTab.Columns => new[] { "Ver la columna A", "Ver la columna B" }, SteelFramePageTab.Bases => new[] { "Base de la columna A", "Base de la columna B" }, _ => new[] { "" } })
                            {
                                if (side.Length > 0) Press(page, side);
                                var where = string.Join(", ", section, kind, isBoth, tab, side);
                                var names = Cells(page).Select(cell => cell.Name).Where(name => name.Length > 0).ToList();
                                Assert.Equal(names.Distinct(), names);
                                Assert.NotEmpty(page.Blocks);
                                foreach (var list in Cells(page).OfType<MezzanineList>())
                                {
                                    Assert.True(list.Options.Count > 0 && list.Options.All(one => one.Label.Length > 0), where + ", " + list.Name);
                                    Assert.True(list.Selected != null, where + ", " + list.Name + " has none chosen");
                                }

                                foreach (var box in Cells(page).OfType<SteelBeamMeasure>())
                                {
                                    Assert.Equal(string.Empty, box.Problem);
                                    Assert.True(SteelBeamNumbers.TryParse(box.Text, out _), where + ", " + box.Name + ": " + box.Text);
                                }

                                var texts = page.Blocks.OfType<MezzanineNote>().Select(note => note.Text.Text).Concat(page.Blocks.OfType<MezzanineTable>().SelectMany(table => table.Rows).SelectMany(row => row.Cells).OfType<MezzanineText>().Select(cell => cell.Text)).ToList();
                                Assert.All(texts, text => Assert.DoesNotContain("NaN", text));
                                Assert.All(texts, text => Assert.DoesNotContain("--", text));
                            }
                        }
                    }
        }

        // The same tab with the same cells reads the frame again and is not another one: the box being written stays where it is.
        [Fact]
        public void ABoxWritesTheFrameAndUndoBringsItBack()
        {
            var page = new Rig().Open();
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

        private static IReadOnlyList<string> TableTexts(SteelFramePageViewModel page) => page.Blocks.OfType<MezzanineTable>().SelectMany(table => table.Rows).SelectMany(row => row.Cells).OfType<MezzanineText>().Select(cell => cell.Text).ToList();

        private static IReadOnlyList<string> Notes(SteelFramePageViewModel page) => page.Blocks.OfType<MezzanineNote>().Select(note => note.Text.Text).ToList();

        // Either measure is given; the other one comes out of it, and the one given is the one that stays with another column.
        [Fact]
        public void TheSpanAndTheHeightAreGivenEitherWay()
        {
            var page = new Rig().Open();
            Assert.Equal(("240", "227.9"), (Box(page, "Claro de eje a eje").Text, Box(page, "Claro entre caras").Text));
            Choose(List(page, "Perfil de la columna"), "W8X31");
            Assert.Equal(("240", "232"), (Box(page, "Claro de eje a eje").Text, Box(page, "Claro entre caras").Text));

            Box(page, "Claro entre caras").Text = "230";
            Assert.Equal((SteelFrameSpanMode.Faces, 230.0), (page.Frame.SpanMode, page.Frame.Span));
            Assert.Equal("238", Box(page, "Claro de eje a eje").Text);
            Choose(List(page, "Perfil de la columna"), "W12X65");
            Assert.Equal(("242.1", "230"), (Box(page, "Claro de eje a eje").Text, Box(page, "Claro entre caras").Text));

            Box(page, "Altura libre abajo").Text = "120";
            Assert.Equal((SteelFrameHeightMode.Clear, 120.0), (page.Frame.HeightMode, page.Frame.Height));
            Assert.Equal(151, page.Parts.Top, 6); // the end plate goes 31" down from the top of the beam
            Box(page, "Altura de arriba de la viga").Text = "144";
            Assert.Equal((SteelFrameHeightMode.TopOfBeam, 144.0), (page.Frame.HeightMode, page.Frame.Height));

            // The same number, given the other way, is given that way.
            page.Undo();
            Box(page, "Claro de eje a eje").Text = "242 1/8";
            Assert.Equal((SteelFrameSpanMode.Axes, 242.125), (page.Frame.SpanMode, page.Frame.Span));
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
            page.Tab = SteelFramePageTab.Joints; // what could not be read went with its tab
            Assert.True(page.CanInsert);
            Box(page, "Holgura de la unión").Text = "poca";
            Press(page, "Unión con la columna B"); // and with its side
            Assert.True(page.CanInsert);
        }

        // One side is changed at a time when they are not the same; marked again, the other one takes what A has, and «Deshacer» gives it back.
        [Fact]
        public void TheTwoSidesAreTheSameUntilTheMarkIsTakenAway()
        {
            var page = new Rig().Open();
            SteelFrameSide Left() => page.Frame.Content.Left;
            SteelFrameSide Right() => page.Frame.Content.Right;
            Choose(List(page, "Perfil de la columna"), "W10X49");
            Assert.Equal(Left(), Right());
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Columna B del marco");

            Check(page, "Los dos lados iguales").IsChecked = false;
            Assert.Equal(Left(), Right()); // nothing of the frame changed
            Choose(List(page, "Perfil de la columna B"), "HSS8X8X3/8");
            Choose(List(page, "Unión de la columna B"), "Encima, placa con placa");
            Assert.Equal(("AISC-W-W10X49", SteelFrameJointKind.HaunchPlate), (Left().Column.SectionId, Left().Joint.Kind));
            Assert.Equal(("AISC-HSS-RECT-HSS8X8X_375", SteelFrameJointKind.OverPlates), (Right().Column.SectionId, Right().Joint.Kind));
            Assert.Contains("La columna B", page.Blocks.OfType<MezzanineTable>().SelectMany(table => table.Heads).Select(head => head.Text));

            var apart = page.Frame;
            Check(page, "Los dos lados iguales").IsChecked = true;
            Assert.Equal(Left(), Right());
            Assert.True(Check(page, "Los dos lados iguales").IsChecked);
            page.Undo();
            Assert.Equal(apart, page.Frame);
            Assert.False(Check(page, "Los dos lados iguales").IsChecked);

            // Each tab has its own mark, and copies the side it shows.
            page.Tab = SteelFramePageTab.Joints;
            Assert.False(Check(page, "Las dos uniones iguales").IsChecked);
            Press(page, "Unión con la columna B");
            Check(page, "Las dos uniones iguales").IsChecked = true;
            Assert.Equal((SteelFrameJointKind.OverPlates, SteelFrameJointKind.OverPlates), (Left().Joint.Kind, Right().Joint.Kind));
            Assert.NotEqual(Left().Column, Right().Column);
            page.Tab = SteelFramePageTab.Bases;
            Assert.False(Check(page, "Las dos bases iguales").IsChecked); // each one is of its column
            Check(page, "Las dos bases iguales").IsChecked = true;
            Assert.Equal((18.0, 18.0), (Left().Base.Plate.Width, Right().Base.Plate.Width)); // the one of the tube, which was shown
            page.Tab = SteelFramePageTab.Columns;
            Check(page, "Las dos columnas iguales").IsChecked = true;
            Assert.Equal(Left().Column, Right().Column);
            Assert.Equal("AISC-W-W10X49", Right().Column.SectionId);
            page.Tab = SteelFramePageTab.Frame;
            Assert.True(Check(page, "Los dos lados iguales").IsChecked);
        }

        // A frame that comes from the drawing says by itself which of its sides are the same.
        [Fact]
        public void TheMarksAreOfTheFrameThatOpens()
        {
            var rig = new Rig();
            rig.OpenFirst(Of("AISC-W-W8X31", SteelFrameJointKind.HaunchPlate, isRight: true, isBoth: false));
            Assert.False(Check(rig.Page, "Los dos lados iguales").IsChecked);
            rig.Page.Tab = SteelFramePageTab.Joints;
            Assert.True(Check(rig.Page, "Las dos uniones iguales").IsChecked);
            Box(rig.Page, "Holgura de la unión").Text = "1/4";
            Assert.Equal((0.25, 0.25), (rig.Page.Frame.Content.Left.Joint.Gap, rig.Page.Frame.Content.Right.Joint.Gap));
            rig.Page.Reset();
            rig.Page.Tab = SteelFramePageTab.Frame;
            Assert.True(Check(rig.Page, "Los dos lados iguales").IsChecked);
        }

        // A measure is proposed for the beam and the column there are, until it is written; emptied, it is proposed again.
        [Fact]
        public void AMeasureIsProposedUntilItIsWritten()
        {
            var page = new Rig().Open();
            page.Tab = SteelFramePageTab.Joints;
            Choose(List(page, "Tipo de unión"), "Rígida · Placas en los patines");
            var proposed = Box(page, "Ancho de las placas de los patines").Text;
            Assert.Null(Joint(page).FlangePlates.Width);
            page.Tab = SteelFramePageTab.Beam;
            Choose(List(page, "Perfil de la viga"), "W18X50");
            page.Tab = SteelFramePageTab.Joints;
            Assert.NotEqual(proposed, Box(page, "Ancho de las placas de los patines").Text); // another beam, another one

            Box(page, "Ancho de las placas de los patines").Text = "9";
            Assert.Equal(9, Joint(page).FlangePlates.Width);
            page.Tab = SteelFramePageTab.Beam;
            Choose(List(page, "Perfil de la viga"), "W21X44");
            page.Tab = SteelFramePageTab.Joints;
            Assert.Equal("9", Box(page, "Ancho de las placas de los patines").Text); // written: it stays
            Box(page, "Ancho de las placas de los patines").Text = string.Empty;
            Assert.Null(Joint(page).FlangePlates.Width);
            Assert.Equal(proposed, Box(page, "Ancho de las placas de los patines").Text);

            Box(page, "Filas de la placa de cortante").Text = "3";
            Assert.Equal(3, Joint(page).Tab.Rows);
            Box(page, "Filas de la placa de cortante").Text = string.Empty;
            Assert.Null(Joint(page).Tab.Rows);
            Assert.Equal("5", Box(page, "Filas de la placa de cortante").Text);
        }

        // Every measure of every joint is written where it goes: the box reads back what was written, and nothing else of the frame changes with it.
        [Fact]
        public void EveryBoxOfEveryJointWritesItsMeasure()
        {
            foreach (var section in SomeColumns.Take(2))
                foreach (var kind in Enum.GetValues<SteelFrameJointKind>())
                {
                    var page = new Rig().Open();
                    page.Change(frame => Of(section, kind, frame));
                    page.Tab = SteelFramePageTab.Joints;
                    foreach (var mark in Cells(page).OfType<MezzanineCheck>().Where(cell => cell.IsChecked != true).ToList()) Check(page, mark.Name).IsChecked = true; // with everything it may have
                    foreach (var name in Cells(page).OfType<SteelBeamMeasure>().Select(box => box.Name).ToList())
                    {
                        var before = page.Frame;
                        var others = Cells(page).OfType<SteelBeamMeasure>().Where(box => box.Name != name).ToDictionary(box => box.Name, box => box.Text);
                        SteelBeamNumbers.TryParse(Box(page, name).Text, out var value);
                        var written = name.StartsWith("Filas", StringComparison.Ordinal) || name == "Cartabones de la ménsula" ? value + 1 : value + 0.25;
                        Box(page, name).Text = SteelBeamNumbers.Plain(written);
                        Assert.Equal(SteelBeamNumbers.Plain(written), Box(page, name).Text);
                        Assert.NotEqual(before, page.Frame);
                        Assert.Equal(page.Frame.Content.Left, page.Frame.Content.Right);
                        page.Undo();
                        Assert.Equal(before, page.Frame);
                        Assert.All(others, other => Assert.Equal(other.Value, Box(page, other.Key).Text));
                    }
                }
        }

        [Fact]
        public void AJointIsRememberedAndTheTwoThatGoOverShareWhatTheyHave()
        {
            var page = new Rig().Open();
            page.Tab = SteelFramePageTab.Joints;
            Box(page, "Alto del cartabón").Text = "8";
            Choose(List(page, "Tipo de unión"), "Deja girar · Ángulo de asiento");
            Choose(List(page, "Cómo va el asiento a la columna"), "Atornillado");
            Choose(List(page, "Tipo de unión"), "Rígida · Placa de extremo con cartabón");
            Assert.Equal(8, Joint(page).EndPlate.Haunch.Tall);
            Choose(List(page, "Tipo de unión"), "Deja girar · Ángulo de asiento");
            Assert.True(Joint(page).Seat.IsBolted);

            Choose(List(page, "Tipo de unión"), "Encima, por su patín");
            Box(page, "Vuelo de la viga").Text = "10";
            Choose(List(page, "Tipo de unión"), "Encima, placa con placa");
            Assert.Equal((10.0, true), (Joint(page).Over.Overhang, Joint(page).Over.Bearing != null));
            Box(page, "Vuelo de la viga").Text = "12";
            Choose(List(page, "Tipo de unión"), "Encima, por su patín");
            Assert.Equal((12.0, true), (Joint(page).Over.Overhang, Joint(page).Over.Bearing == null));

            // Of another beam nothing is remembered: its measures were for the one before.
            page.Tab = SteelFramePageTab.Beam;
            Choose(List(page, "Perfil de la viga"), "W18X50");
            page.Tab = SteelFramePageTab.Joints;
            Choose(List(page, "Tipo de unión"), "Rígida · Placa de extremo con cartabón");
            Assert.Equal(SteelFrameJoints.New(SteelFrameJointKind.HaunchPlate), Joint(page));
        }

        [Fact]
        public void ThePartsOfAJointGoAndComeBackAsTheyWere()
        {
            var page = new Rig().Open();
            page.Tab = SteelFramePageTab.Joints;
            Choose(List(page, "Espesor de los atiesadores de la columna"), "3/8\"");
            Check(page, "Atiesadores frente a la viga").IsChecked = false;
            Assert.Null(Joint(page).StiffenerThickness);
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Espesor de los atiesadores de la columna");
            Check(page, "Atiesadores frente a la viga").IsChecked = true;
            Assert.Equal(0.375, Joint(page).StiffenerThickness);

            Choose(List(page, "Tipo de unión"), "Rígida · Placa de extremo");
            Box(page, "Lo que sube la placa de extremo").Text = "4";
            Choose(List(page, "Hasta dónde va la placa de extremo"), "Al ras de la viga");
            Assert.Equal((0.0, 0.0), (Joint(page).EndPlate.Above, Joint(page).EndPlate.Below));
            Choose(List(page, "Hasta dónde va la placa de extremo"), "Extendida arriba");
            Assert.Equal((4.0, 0.0), (Joint(page).EndPlate.Above, Joint(page).EndPlate.Below));

            Choose(List(page, "Tipo de unión"), "Deja girar · Placa de cortante");
            Assert.Null(Joint(page).Tab.Top);
            Choose(List(page, "Altura de la placa de cortante"), "Desde arriba…");
            Assert.Equal(2.875, Joint(page).Tab.Top); // where it was centred, to an eighth
            Box(page, "Altura de la placa de cortante, desde arriba").Text = "2";
            Choose(List(page, "Altura de la placa de cortante"), "Centrada en la viga");
            Assert.Null(Joint(page).Tab.Top);

            Choose(List(page, "Tipo de unión"), "Encima, por su patín");
            Check(page, "Cartabones debajo de la tapa").IsChecked = true;
            Box(page, "Alto de los cartabones de la tapa").Text = "9";
            Check(page, "Cartabones debajo de la tapa").IsChecked = false;
            Assert.Null(Joint(page).Over.CapGusset);
            Check(page, "Cartabones debajo de la tapa").IsChecked = true;
            Assert.Equal(9, Joint(page).Over.CapGusset.Tall);
            Assert.False(page.HasErrors, string.Join(" ", page.Errors));
        }

        // Whoever looks at a tube does not find stiffeners to put in it.
        [Fact]
        public void ATubeHasNoStiffenersToPut()
        {
            var page = new Rig().Open();
            page.Change(frame => Of("AISC-HSS-RECT-HSS8X8X_375", SteelFrameJointKind.FlangePlates, frame));
            page.Tab = SteelFramePageTab.Joints;
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Atiesadores frente a la viga");
            Assert.Contains(Notes(page), note => note.StartsWith("Un tubo no lleva atiesadores", StringComparison.Ordinal));
            Choose(List(page, "Tipo de unión"), "Encima, por su patín");
            Assert.Equal(new[] { "A los lados del tubo", "Adelante y atrás del tubo", "En las dos partes" }, List(page, "Dónde van los barrenos de la tapa").Options.Select(option => option.Label).ToArray());
        }

        [Fact]
        public void TheColumnGoesOnOverTheBeamOrEndsThere()
        {
            var page = new Rig().Open();
            SteelFrameTop Top() => page.Frame.Content.Left.Top;
            Box(page, "Lo que sigue arriba la columna").Text = "12";
            Choose(List(page, "Cómo termina la columna"), "Termina ahí, con una tapa");
            Assert.Equal((false, SteelFrameEditing.StartCap), (Top().GoesOn, Top().CapThickness));
            Assert.Equal(page.Frame.Content.Left, page.Frame.Content.Right);
            Choose(List(page, "Espesor de la tapa de la columna"), "3/8\"");
            Choose(List(page, "Cómo termina la columna"), "Sigue arriba de la viga");
            Assert.Equal(12, Top().Above);

            // The upper plate of the joint is the cap too: there is no other one to write.
            Choose(List(page, "Cómo termina la columna"), "Termina ahí, con una tapa");
            Choose(List(page, "Unión de los dos lados"), "Rígida · Placas en los patines");
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Espesor de la tapa de la columna");
            Assert.Contains("La placa de arriba de la unión se alarga y es también la tapa.", Notes(page));

            // Under a beam it ends by itself.
            Choose(List(page, "Unión de los dos lados"), "Encima, por su patín");
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Cómo termina la columna");
            Assert.DoesNotContain(page.Blocks.OfType<MezzanineNote>(), note => note.Text.Text == "Arriba de la viga");
        }

        [Fact]
        public void TheBaseIsTheOneOfTheTemplateOrItsOwn()
        {
            var rig = new Rig(columns: new[] { Column });
            var page = rig.Open();
            Choose(List(page, "Columna del marco"), "C-1 · W10X49");
            Assert.Equal((Column.Content, "K1", "C-1"), (page.Frame.Content.Left.Column, page.Frame.Content.Left.ColumnTemplateId, page.Frame.Content.Left.ColumnTemplateName));
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Perfil de la columna");
            page.Tab = SteelFramePageTab.Bases;
            Assert.Null(page.Frame.Content.Left.Base);
            Assert.DoesNotContain(Cells(page), cell => cell is SteelBeamMeasure); // the one of the template is only said
            Choose(List(page, "De dónde sale la base"), "Otra, solo para este marco");
            SteelFrameBase Base() => page.Frame.Content.Left.Base!;
            Assert.Equal(Column.Content.Base, Base().Plate);
            Box(page, "Ancho de la placa base").Text = "26";
            Assert.Equal((26.0, 26.0), (Base().Plate.Width, page.Frame.Content.Right.Base.Plate.Width));
            Assert.Equal(Column.Content, page.Frame.Content.Left.Column); // the template does not change
            Choose(List(page, "De dónde sale la base"), "La de la plantilla «C-1»");
            Assert.Null(Base());
            Choose(List(page, "De dónde sale la base"), "Otra, solo para este marco");
            Assert.Equal(26, Base().Plate.Width);

            // The grout and the drawn anchors are up to whoever describes it.
            Box(page, "Grueso del grout").Text = "2";
            Check(page, "Grout debajo de la placa").IsChecked = false;
            Assert.Equal(0, Base().Plate.Grout);
            Check(page, "Grout debajo de la placa").IsChecked = true;
            Assert.Equal(2, Base().Plate.Grout);
            Check(page, "Dibujar las anclas").IsChecked = false;
            Assert.False(Base().Plate.AnchorsDrawn);

            Choose(List(page, "Dónde van las anclas"), "Entre los patines, junto al alma");
            Assert.True(SteelFrameEditing.AreAnchorsInside(Base().Plate, page.Parts.Left.Section));
            Assert.Equal("Entre los patines, junto al alma", List(page, "Dónde van las anclas").Selected.Label);
            Check(page, "Cartabones de la base").IsChecked = true;
            Box(page, "Alto del cartabón de la base").Text = "11";
            Check(page, "Cartabones de la base").IsChecked = false;
            Check(page, "Cartabones de la base").IsChecked = true;
            Assert.Equal(11, Base().Gusset.Tall);
            Choose(List(page, "Dónde van las anclas"), "Afuera de los patines");
            Assert.False(SteelFrameEditing.AreAnchorsInside(Base().Plate, page.Parts.Left.Section));
            Assert.False(page.HasErrors, string.Join(" ", page.Errors));
        }

        // Without a template the base is of the frame, and it starts being the one its column would have.
        [Fact]
        public void TheBaseOfASectionIsWrittenRightAway()
        {
            var page = new Rig().Open();
            page.Tab = SteelFramePageTab.Bases;
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "De dónde sale la base");
            Assert.Null(page.Frame.Content.Left.Base);
            Box(page, "Fondo de la placa base").Text = "20";
            Assert.Equal((22.0, 20.0, 20.0), (page.Frame.Content.Left.Base!.Plate.Width, page.Frame.Content.Left.Base.Plate.Depth, page.Frame.Content.Right.Base.Plate.Depth));
            page.Undo();
            Assert.Null(page.Frame.Content.Left.Base);
        }

        // The templates of the drawing that cannot be of a frame are not offered, and it is said; one the drawing does not have stays with its name.
        [Fact]
        public void TheTemplatesOfThePiecesAreOffered()
        {
            var angle = new SteelColumnTemplate("K2", "Ángulo", SteelColumnEditing.WithSection(SteelColumnEditing.Start(Sections).Content, "AISC-L-L6X4X1_2", Sections));
            var channel = new SteelBeamTemplate("B2", "Canal", new SteelBeamContent { SectionId = "AISC-C-C10X15_3" });
            var rig = new Rig(beams: new[] { Beam, channel }, columns: new[] { Column, angle });
            var page = rig.Open();
            Assert.Equal(new[] { "Un perfil del catálogo", "C-1 · W10X49" }, List(page, "Columna del marco").Options.Select(option => option.Label).ToArray());
            Assert.Contains(Notes(page), note => note.StartsWith("Las plantillas de canal o de ángulo no se ofrecen", StringComparison.Ordinal));
            page.Tab = SteelFramePageTab.Beam;
            Assert.Equal(new[] { "Un perfil del catálogo", "V-1 · W18X50" }, List(page, "Viga del marco").Options.Select(option => option.Label).ToArray());
            Choose(List(page, "Viga del marco"), "V-1 · W18X50");
            Assert.Equal((Beam.Content, "B1"), (page.Frame.Content.Beam, page.Frame.Content.BeamTemplateId));
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Perfil de la viga");

            // The page «Viga» wrote it again: the frame stays as it was, and offers to bring it.
            var newer = Beam with { Content = SteelFrameEditing.BeamOf("AISC-W-W21X44") };
            page.PiecesRead(null, new[] { newer }, Session);
            Assert.Contains(Notes(page), note => note.Contains("«V-1» cambió desde que se eligió", StringComparison.Ordinal));
            Assert.Equal("AISC-W-W18X50", page.Frame.Content.Beam.SectionId);
            Press(page, "Traer la plantilla de la viga como está ahora");
            Assert.Equal("AISC-W-W21X44", page.Frame.Content.Beam.SectionId);
            Assert.DoesNotContain(Notes(page), note => note.Contains("cambió desde que se eligió", StringComparison.Ordinal));

            // Deleted, the frame keeps what it took from it.
            page.PiecesRead(Array.Empty<SteelColumnTemplate>(), Array.Empty<SteelBeamTemplate>(), Session);
            Assert.Equal("V-1 · W21X44 (no está en el dibujo)", List(page, "Viga del marco").Selected.Label);
            Choose(List(page, "Viga del marco"), "Un perfil del catálogo");
            Assert.Equal((null, "AISC-W-W21X44"), (page.Frame.Content.BeamTemplateId, page.Frame.Content.Beam.SectionId));

            page.PiecesRead(new[] { Column }, null, new SessionId(8)); // of another drawing
            page.Tab = SteelFramePageTab.Columns;
            Assert.Single(List(page, "Columna del marco").Options);
        }

        [Fact]
        public void AThicknessIsAGaugeAFractionOrAnyOther()
        {
            var page = new Rig().Open();
            page.Tab = SteelFramePageTab.Joints;
            Choose(List(page, "Espesor de la placa de extremo"), "Personalizado…");
            Assert.Equal(0.5, Joint(page).EndPlate.Thickness); // nothing changes until it is written
            Box(page, "Espesor de la placa de extremo, personalizado").Text = "19/32";
            Assert.Equal(0.59375, Joint(page).EndPlate.Thickness);
            Choose(List(page, "Espesor de la placa de extremo"), "1\"");
            Assert.Equal(1, Joint(page).EndPlate.Thickness);
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Espesor de la placa de extremo, personalizado");
        }

        // What an error is keeps it from being drawn; a notice does not, and it is counted in its tab.
        [Fact]
        public void AnErrorKeepsItFromBeingDrawnAndANoticeDoesNot()
        {
            var page = new Rig().Open();
            Assert.Equal(string.Empty, page.NoNoticesText);
            page.Tab = SteelFramePageTab.Joints;
            Assert.StartsWith("Sin avisos", page.NoNoticesText);
            Choose(List(page, "Tipo de unión"), "Deja girar · Placa de cortante");
            Assert.Equal((true, true, "Uniones (1 aviso)", string.Empty), (page.HasNotices, page.CanInsert, page.Tabs.Buttons[(int)SteelFramePageTab.Joints].Text, page.NoNoticesText));

            page.Tab = SteelFramePageTab.Frame;
            Box(page, "Claro de eje a eje").Text = "30";
            Assert.True(page.HasErrors);
            Assert.Equal((false, SteelFramePageViewModel.FixFirstText, false), (page.CanInsert, page.InsertReason, page.CanSaveToLibrary));
            page.Tab = SteelFramePageTab.Bom;
            Assert.Equal(SteelFramePageViewModel.FixFirstText, Assert.Single(Notes(page)));
            page.Undo();
            Assert.True(page.CanInsert);
        }

        [Fact]
        public void TheBomTellsEachPieceAndItsTwoColumns()
        {
            var page = new Rig().Open();
            page.Tab = SteelFramePageTab.Bom;
            Assert.Equal(2, page.Blocks.OfType<MezzanineTable>().Count());
            Assert.Contains(page.Blocks.OfType<MezzanineTable>().First().Rows, row => row.Cells.OfType<MezzanineText>().Select(cell => cell.Text).SequenceEqual(new[] { "Perfil W12X65", "2", "148 3/4\"" }));
            Assert.Contains(page.Blocks.OfType<MezzanineTable>().Last().Rows, row => row.Cells.OfType<MezzanineText>().Select(cell => cell.Text).SequenceEqual(new[] { "Perfil W21X44", "1", "226 5/8\"" }));
            page.Change(frame => Of("AISC-HSS-RECT-HSS8X8X_375", SteelFrameJointKind.OverPlates, frame, isRight: true, isBoth: false));
            Assert.Equal(3, page.Blocks.OfType<MezzanineTable>().Count());
        }

        // ------------------------------------------------------------------ the pictures

        // Whatever the frame has, what is drawn is on the sheet: no number that is not one, and nothing out of the whole.
        // One angle, at the front of the beam: at the right of a column and at the left of the other.
        [Fact]
        public void TwoColumnsThatAreMirroredAreSaidApart()
        {
            var rig = new Rig();
            var page = rig.Open();
            page.Tab = SteelFramePageTab.Columns;
            Assert.Contains("Las dos columnas son la misma pieza: la B es la A girada.", Notes(page));
            var angle = SteelFrameJoints.New(SteelFrameJointKind.WebAngles);
            rig.OpenFirst(With(Start, false, true, side => side with { Joint = angle with { Angles = angle.Angles with { AtBothSides = false } } }));
            page.Tab = SteelFramePageTab.Columns;
            const string Mirrored = "Las dos columnas son piezas distintas: una es el espejo de la otra, porque lo que recibe a la viga va de un solo lado.";
            Assert.Contains(Mirrored, Notes(page));
            page.Tab = SteelFramePageTab.Bom;
            var titles = page.Blocks.OfType<MezzanineTitle>().Select(title => title.Text).ToList();
            Assert.Equal(new[] { "La columna A: ", "La columna B: ", "La viga: " }, titles.Select(title => title.Substring(0, title.IndexOf(':') + 2)));
            Assert.Contains(Mirrored, Notes(page));
            page.ChangeContent(content => content with { Right = content.Right with { Joint = SteelFrameJoints.New(SteelFrameJointKind.Seat) } });
            page.Tab = SteelFramePageTab.Columns;
            Assert.Contains("Las dos columnas son piezas distintas.", Notes(page));
        }

        [Fact]
        public void TheClearHeightSaysWhatTheCapGoesDown()
        {
            var rig = new Rig();
            var page = rig.Open();
            Assert.DoesNotContain(Notes(page), note => note.Contains("la tapa baja", StringComparison.Ordinal));
            rig.OpenFirst(With(Start, false, true, side => side with { Joint = SteelFrameJoints.New(SteelFrameJointKind.OverPlates) }));
            page.Tab = SteelFramePageTab.Frame;
            Assert.Contains(Notes(page), note => note.EndsWith("Junto a la columna, la tapa baja 1 1/4\" más que la libre.", StringComparison.Ordinal));
        }

        [Fact]
        public void EveryTabIsDrawnWhateverTheFrameHas()
        {
            StaTestRunner.Run(() =>
            {
                foreach (var section in SomeColumns)
                    foreach (var kind in Enum.GetValues<SteelFrameJointKind>())
                        foreach (var goesOn in new[] { true, false })
                            foreach (var (span, height) in new[] { (144.0, 144.0), (720, 120), (120, 480) })
                            {
                                var frame = Of(section, kind);
                                frame = With(frame, true, false, side => SteelFrameEditing.WithColumn(side, SteelFrameEditing.ColumnOf("AISC-W-W10X49", Sections), null, Sections));
                                if (!goesOn) frame = With(frame, false, true, side => side with { Top = new SteelFrameTop(null, 0.5) });
                                var parts = SteelFrameParts.Of(frame with { Span = span, Height = height }, Sections);
                                foreach (var tab in Enum.GetValues<SteelFramePageTab>().Where(tab => tab != SteelFramePageTab.Bom))
                                    foreach (var isRight in new[] { false, true })
                                    {
                                        var pictures = SteelFramePictures.Of(parts, tab, isRight);
                                        Assert.NotEmpty(pictures);
                                        foreach (var picture in pictures)
                                        {
                                            var canvas = picture.Sheet.Done();
                                            var what = string.Join(", ", section, kind, goesOn, span, tab, isRight, picture.Sheet.Name);
                                            Assert.True(picture.Sheet.Shapes > 0, what);
                                            Assert.True(canvas.Width > 0 && canvas.Height > 0 && canvas.Height < 700, what + ": " + canvas.Height);
                                            Assert.DoesNotContain(picture.Sheet.Texts, text => text.Contains("NaN") || text.Contains("∞") || text.Contains("--"));
                                            foreach (var path in canvas.Children.OfType<System.Windows.Shapes.Path>())
                                            {
                                                var bounds = path.Data.Bounds;
                                                Assert.True(bounds.Left > -1 && bounds.Top > -1 && bounds.Right < canvas.Width + 1 && bounds.Bottom < canvas.Height + 1, what + ": " + bounds);
                                            }
                                        }
                                    }
                            }
            });
        }

        [Fact]
        public void ThePicturesSayTheMeasuresOfWhatTheyShow()
        {
            StaTestRunner.Run(() =>
            {
                string[] Texts(SteelFrame frame, SteelFramePageTab tab, bool isRight = false) => SteelFramePictures.Of(SteelFrameParts.Of(frame, Sections), tab, isRight).SelectMany(picture => picture.Sheet.Texts).ToArray();
                void Says(string[] texts, params string[] wanted) => Assert.All(wanted, text => Assert.Contains(text, texts));
                Says(Texts(Start, SteelFramePageTab.Frame), "Frontal", "Planta", "Lateral derecha", "El marco en 3D", "A", "B", "claro 240\" (20 ft)", "viga, de punta a punta 227 5/8\"", "144\"", "113\"", "150\"");
                Says(Texts(Start, SteelFramePageTab.Joints), "La unión de la columna A, de lado", "placa 31\"", "a lo largo 12\"", "alto 6\"", "gramil 5 1/2\"", "ancho 8\"", "viga a 144\"");
                Says(Texts(Start, SteelFramePageTab.Joints, isRight: true), "La unión de la columna B, de lado");
                Says(Texts(Start, SteelFramePageTab.Columns), "150\"", "144\"");
                Says(Texts(Start, SteelFramePageTab.Beam), "de punta a punta 227 5/8\"", "el perfil se corta a 226 5/8\"");
                Says(Texts(Start, SteelFramePageTab.Bases), "ancho 22\"", "fondo 22\"", "orilla 2 1/2\"");
                Says(Texts(Of("AISC-W-W12X65", SteelFrameJointKind.OverPlates), SteelFramePageTab.Joints), "vuelo 6\"", "placas 13\"", "placas 14\"", "columna: placa 3/4\" × 14\"", "viga: placa 1/2\" × 14\"");
                Says(Texts(Of("AISC-W-W12X65", SteelFrameJointKind.WebAngles), SteelFramePageTab.Joints), "la viga, 1/2\" corta", "barrenos a 2 1/4\"");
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
            page.Tab = SteelFramePageTab.Bases;
            Box(page, "Ancho de la placa base").Text = "24";
            page.Insert();
            rig.Door.Written(new SteelFrameWritten(rig.Door.Writes[0].RequestId, true, false, "Se insertó.", "MAR-9", rig.Door.Writes[0].Frame with { Name = "Marco 3" }));
            page.Undo();
            Assert.Equal((22.0, "Marco 3", true), (WidthOf(page), page.NameText, page.IsDirty));

            page.StopEditing();
            Assert.Equal((false, string.Empty), (page.IsEditing, page.NameText)); // a copy is another frame, with a name of its own
        }

        // Between two points the span is the one of the drawing: neither «Deshacer» nor a change made while AutoCAD asks brings back the one of the page.
        [Fact]
        public void TheSpanBetweenTwoPointsStays()
        {
            var rig = new Rig();
            var page = rig.Open();
            page.Tab = SteelFramePageTab.Bases;
            Box(page, "Ancho de la placa base").Text = "24";
            page.Insert();
            Box(page, "Ancho de la placa base").Text = "25"; // while it asks
            rig.Door.Written(new SteelFrameWritten(rig.Door.Writes[0].RequestId, true, false, "Se insertó.", "MAR-9", rig.Door.Writes[0].Frame with { Name = "Marco 3", Span = 300 }));
            Assert.Equal((300.0, 25.0, "Marco 3", true), (page.Frame.Span, WidthOf(page), page.NameText, page.IsDirty));
            page.Undo();
            Assert.Equal((300.0, 24.0, false), (page.Frame.Span, WidthOf(page), page.IsDirty));
            page.Undo();
            Assert.Equal((300.0, 22.0, true), (page.Frame.Span, WidthOf(page), page.IsDirty));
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
            rig.Page.TemplatesRead(Array.Empty<SteelFrameTemplateEntry>(), Session, Array.Empty<SteelColumnTemplate>(), Array.Empty<SteelBeamTemplate>());
            Assert.True(rig.Page.IsStale);
            rig.Page.StopEditing();
            Assert.False(rig.Page.IsStale);

            // So is one that comes back with «Deshacer», when the drawing changed while another one was in its place.
            var back = new Rig();
            back.OpenFirst();
            back.Page.Reset();
            back.Page.DrawingChanged(Session);
            back.Page.TemplatesRead(Array.Empty<SteelFrameTemplateEntry>(), Session, Array.Empty<SteelColumnTemplate>(), Array.Empty<SteelBeamTemplate>());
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
            page.Tab = SteelFramePageTab.Bases;
            Box(page, "Ancho de la placa base").Text = "9";
            page.UpdateTemplate();
            var saved = rig.Door.Writes[0].Template;
            rig.Door.Written(new SteelFrameWritten(rig.Door.Writes[0].RequestId, true, false, "Hecho.", Templates: new[] { Entry("T1", "C-1", saved.Content, "MAR-1") }));
            while (!page.IsEditing) page.Undo();
            Assert.Equal(22.0, WidthOf(page));
        }

        // The question is about the template it names, whatever is undone while it is open.
        [Fact]
        public void TheTemplateThatIsDeletedIsTheOneThatWasAsked()
        {
            var rig = new Rig(templates: new[] { Entry("T1", "C-1", Start.Content), Entry("T2", "C-2", Start.Content with { Beam = Beam.Content }) });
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
            page.Tab = SteelFramePageTab.Bases;
            Box(page, "Ancho de la placa base").Text = "9";
            Assert.Equal("Actualizar plantilla y su marco", page.UpdateTemplateText); // the one of the page is not in the drawing
            page.UpdateTemplate();
            var saved = rig.Door.Writes[0].Template;
            rig.Door.Written(new SteelFrameWritten(rig.Door.Writes[0].RequestId, true, false, "Hecho.", Templates: new[] { Entry("T1", "C-1", saved.Content, "MAR-1") }));
            while (page.CanUndo && !page.IsEditing) page.Undo();
            Assert.Equal((true, 9.0, false, false), (page.IsEditing, WidthOf(page), page.IsDirty, page.IsOffTemplate)); // it was redrawn with the template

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
            var other = Start.Content with { Beam = Beam.Content };
            var rig = new Rig(templates: new[] { Entry("T1", "C-1", Start.Content, "MAR-1", "MAR-2"), Entry("T2", "C-2", other) });
            var page = rig.Open();
            Assert.Equal(new[] { "Ninguna", "C-1", "C-2" }, page.TemplateList.Options.Select(option => option.Label).ToArray());
            Box(page, "Altura de arriba de la viga").Text = "300";
            Choose(page.TemplateList, "C-2");
            Assert.Equal((other, 300.0, "T2"), (page.Frame.Content, page.Frame.Height, page.Frame.TemplateId));

            // Changed, it says it and offers both ways out.
            Choose(page.TemplateList, "C-1");
            page.Tab = SteelFramePageTab.Bases;
            Box(page, "Ancho de la placa base").Text = "9";
            Assert.True(page.IsOffTemplate);
            Assert.Equal("Actualizar plantilla y sus 2 marcos", page.UpdateTemplateText);
            page.BackToTemplate();
            Assert.Equal((false, Start.Content), (page.IsOffTemplate, page.Frame.Content));

            Box(page, "Ancho de la placa base").Text = "9";
            page.UpdateTemplate();
            var request = Assert.Single(rig.Door.Writes);
            Assert.Equal((SteelFrameTemplateAction.Save, "T1", 9.0), (request.TemplateAction, request.Template.Id, request.Template.Content.Left.Base.Plate.Width));

            // Let go, it stays as it is.
            rig.Door.Written(new SteelFrameWritten(request.RequestId, true, false, "Hecho.", Templates: new[] { Entry("T1", "C-1", request.Template.Content, "MAR-1", "MAR-2") }));
            page.Tab = SteelFramePageTab.Bases;
            Box(page, "Grueso del grout").Text = "3";
            Check(page, "Grout debajo de la placa").IsChecked = false;
            Choose(page.TemplateList, "Ninguna");
            Assert.Equal((null, 9.0), (page.Frame.TemplateId, WidthOf(page)));
            Check(page, "Grout debajo de la placa").IsChecked = true;
            Assert.Equal(3, page.Frame.Content.Left.Base.Plate.Grout); // the frame is the same, and so is what it had
        }

        // The frame opened goes with the template it changes, and it is counted apart from the others.
        [Fact]
        public void TheFrameOpenedIsWrittenWithItsTemplate()
        {
            var frame = SteelFrameTemplates.Follow(Start, new SteelFrameTemplate("T1", "C-1", Start.Content));
            var rig = new Rig();
            rig.OpenFirst(frame, Entry("T1", "C-1", Start.Content, "MAR-1", "MAR-2"));
            var page = rig.Page;
            page.Tab = SteelFramePageTab.Bases;
            Box(page, "Ancho de la placa base").Text = "9";
            Assert.Equal("Actualizar plantilla y su otro marco", page.UpdateTemplateText);
            page.UpdateTemplate();
            Assert.Equal(("MAR-1", 9.0), (rig.Door.Writes[0].RackId, rig.Door.Writes[0].Frame.Content.Left.Base.Plate.Width));
            rig.Door.Written(new SteelFrameWritten(rig.Door.Writes[0].RequestId, true, false, "Hecho.", "MAR-1", rig.Door.Writes[0].Frame, new[] { Entry("T1", "C-1", rig.Door.Writes[0].Template.Content, "MAR-1", "MAR-2") }));
            Assert.Equal((false, false), (page.IsDirty, page.IsOffTemplate));
        }

        [Fact]
        public void ATemplateIsRenamedAndDeletedAndTheFrameStaysAsItIs()
        {
            var rig = new Rig(templates: new[] { Entry("T1", "C-1", Start.Content), Entry("T2", "C-2", Start.Content with { Beam = Beam.Content }) });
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

        [Fact]
        public void TheViewShowsEveryTabAndItsButtonsDoWhatTheySay()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var page = ShownIn(rig, out var window);
                Assert.Equal(Visibility.Visible, window.SteelFramePage.Visibility);
                foreach (var tab in Enum.GetValues<SteelFramePageTab>())
                {
                    Click(Descendants<Button>(page.SteelFrameTabs).Single(button => ((MezzanineButton)button.DataContext).Name == rig.Page.Tabs.Buttons[(int)tab].Name));
                    Assert.Equal(tab, rig.Page.Tab);
                    page.Show();
                    Lay(window);

                    // Every box, list and mark of the tab is on the screen with its name, and its pictures are drawn.
                    var names = Descendants<Control>(page).Select(AutomationProperties.GetName).ToHashSet(StringComparer.Ordinal);
                    Assert.All(Cells(rig.Page).Where(cell => cell.Name.Length > 0), cell => Assert.Contains(cell.Name, names));
                    Assert.Equal(tab == SteelFramePageTab.Bom, page.Pictures.Count == 0);
                }

                Assert.False(page.SteelFrameUpdateButton.IsEnabled);
                Assert.Equal(Visibility.Collapsed, page.SteelFrameViewsPanel.Visibility);
                Click(page.SteelFrameViewsButton);
                Assert.Equal(Visibility.Visible, page.SteelFrameViewsPanel.Visibility);
                Click(page.SteelFrameInsertButton);
                Assert.Single(rig.Door.Writes);
            });
        }

        // The list whose own choice makes the tab again, and the one of the templates: their options cannot be replaced inside their commit (WPF throws, and AutoCAD with it).
        [Fact]
        public void AListThatMakesItsTabAgainIsReplacedAfterItsGesture()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var page = ShownIn(rig, out var window);
                rig.Page.Tab = SteelFramePageTab.Joints;
                page.Show();
                Lay(window);
                ComboBox Combo(string name) => Descendants<ComboBox>(page).Single(box => AutomationProperties.GetName(box) == name);
                var combo = Combo("Tipo de unión");
                combo.IsDropDownOpen = true;
                combo.SelectedIndex = 1;
                Assert.Equal(SteelFrameJointKind.EndPlate, Joint(rig.Page).Kind);
                Assert.Contains(combo, Descendants<ComboBox>(page)); // still there until the gesture ends
                combo.IsDropDownOpen = false;
                page.Show();
                Lay(window);
                Assert.NotSame(combo, Combo("Tipo de unión"));
                Assert.Equal(1, Combo("Tipo de unión").SelectedIndex);

                // A template the drawing does not have goes from the list when the frame lets it go.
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
                rig.Window.OpenRack("MAR-1");
                Lay(window);
                Assert.Equal(Visibility.Visible, window.SteelFrameOfferPanel.Visibility);
                Click(Descendants<Button>(window.SteelFrameOfferPanel).Single(button => button.Name == "EditSteelFrameHereButton"));
                Assert.Equal("MAR-1", Assert.Single(rig.Door.Reads).RackId);
            });
        }
    }
}
