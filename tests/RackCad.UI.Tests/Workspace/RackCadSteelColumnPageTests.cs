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
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-88 (ADR-0086): «Nuevo › Columna» of the RackCad window: the page describes a loose column with its tabs and its pictures; what it asks AutoCAD is ONE request of the window; a column
    /// of the drawing opens in it with «Editar aquí» or RACKEDITAR; and the templates of the drawing are taken and written from it.
    /// </summary>
    public class RackCadSteelColumnPageTests
    {
        private static readonly SessionId Session = new(7);

        private sealed class ColumnDoor : IRackCadSteelColumnDoorPort, IRackCadSteelBeamDoorPort, IRackCadTemplatesDoorPort, IRackCadShortcutPort
        {
            public List<RackDoorRequest> Reads { get; } = new();

            public List<SteelColumnWriteRequest> Writes { get; } = new();

            public List<long> Abandoned { get; } = new();

            public RackCadClassicResult Answer { get; set; } = RackCadClassicResult.Started();

            /// <summary>What AutoCAD does during the call: RACKEDITAR runs the read inside its command.</summary>
            public Action<RackDoorRequest>? DuringTheRead { get; set; }

            public event Action<RackDesignRead>? DesignRead { add { } remove { } }

            public event Action<RackDesignWritten>? DesignWritten { add { } remove { } }

            public event Action<long>? RequestStarted;

            public event Action<SteelColumnRead>? SteelColumnRead;

            public event Action<SteelColumnWritten>? SteelColumnWritten;

            public event Action<RackCadShortcutAsk>? ShortcutAsked;

            public event Action<RackCadShortcutAsk>? ShortcutDone;

            public RackCadClassicResult RequestDesign(RackDoorRequest request) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestSteelColumn(RackDoorRequest request)
            {
                Reads.Add(request);
                DuringTheRead?.Invoke(request);
                return Answer;
            }

            public RackCadClassicResult RequestSteelColumnWrite(SteelColumnWriteRequest request)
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

            // As the command does, the templates of columns come with the ones of beams.
            public void Read(SteelColumnRead read) => SteelColumnRead?.Invoke(read.Templates == null || read.Beams != null ? read : read with { Beams = Array.Empty<SteelBeamTemplate>() });

            public void Written(SteelColumnWritten answer) => SteelColumnWritten?.Invoke(answer);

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
            public Rig(bool withDoor = true, string library = "", SteelBeamTemplate[]? beams = null, params SteelColumnTemplateEntry[] templates)
            {
                Host = new WorkspacePortDouble { Snapshot = WorkspacePanelFixtures.Ready(session: 7) };
                var summary = new WorkspaceBrowserSummaryPortDouble
                {
                    ListResponder = (_, _) => BrowserRackList.Ready(new[]
                    {
                        new BrowserRackListEntry("DIN-1", "Dinámico sur", "dynamic", new[] { "lateral" }),
                        new BrowserRackListEntry("COL-1", "C-1", "columna", new[] { "columna-frontal" }),
                        new BrowserRackListEntry("COL-2", "C-2", "columna", new[] { "columna-frontal" }),
                    }),
                };
                Panel = new WorkspacePanelViewModel(Host, _ => { }, new WorkspaceNavigationPortDouble(), summary, new WorkspacePilotEditPortDouble());
                Door.DuringTheRead = request =>
                {
                    if (request.RackId == null) Door.Read(new SteelColumnRead(request.RequestId, null, false, null, null, null, templates) { Beams = beams ?? Array.Empty<SteelBeamTemplate>() });
                };
                Window = new RackCadWindowViewModel(Panel, Classic, new SettingsDouble { DesignLibraryPath = library }, withDoor ? Door : null, UiSupport.LoadCatalogSafe);
                Window.StructuralSectionCatalogLoader = () => Sections;
                Window.Refresh();
            }

            public WorkspacePortDouble Host { get; }

            public WorkspacePanelViewModel Panel { get; }

            public ColumnDoor Door { get; } = new();

            public ClassicDouble Classic { get; } = new();

            public RackCadWindowViewModel Window { get; }

            public SteelColumnPageViewModel Page => Window.SteelColumn;

            public RackCadNewSystemCard Card => Window.NewSystems.Single(card => card.Action == RackCadClassicAction.SteelColumn);

            /// <summary>The page, shown from its card.</summary>
            public SteelColumnPageViewModel Open()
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

            /// <summary>«Editar aquí» of COL-1, answered.</summary>
            public SteelColumn OpenFirst(SteelColumn? column = null, params SteelColumnTemplateEntry[] templates)
            {
                column = (column ?? Start) with { Name = "C-1" };
                Window.OpenRack("COL-1");
                Window.EditSteelColumnHere();
                Door.Read(new SteelColumnRead(Door.Reads.Last().RequestId, "COL-1", true, column.Name, column, null, templates));
                return column;
            }
        }

        private static SteelColumn Start => SteelColumnEditing.Start(Sections);

        private static SteelColumnTemplateEntry Entry(string id, string name, SteelColumnContent content, params string[] columns) =>
            new(new SteelColumnTemplate(id, name, content), columns.Select(column => new SteelColumnOfDrawing(column, column, Start with { TemplateId = id })).ToArray());

        private static IEnumerable<MezzanineCell> Cells(SteelColumnPageViewModel page) =>
            page.Blocks.SelectMany(block => block.Cells).SelectMany(cell => cell is MezzanineButtons buttons ? (IEnumerable<MezzanineCell>)buttons.Buttons : new[] { cell });

        private static SteelBeamMeasure Box(SteelColumnPageViewModel page, string name) => Cells(page).OfType<SteelBeamMeasure>().Single(cell => cell.Name == name);

        private static MezzanineList List(SteelColumnPageViewModel page, string name) => Cells(page).OfType<MezzanineList>().Single(cell => cell.Name == name);

        private static MezzanineCheck Check(SteelColumnPageViewModel page, string name) => Cells(page).OfType<MezzanineCheck>().Single(cell => cell.Name == name);

        private static void Press(SteelColumnPageViewModel page, string name) => Cells(page).OfType<MezzanineButton>().Single(cell => cell.Name == name).Press();

        private static void Choose(MezzanineList list, string label) => list.Selected = list.Options.Single(option => option.Label == label);

        // ------------------------------------------------------------------ the page

        [Fact]
        public void TheCardTheCommandAndTheHelpOpenThePageAndNothingClassicRuns()
        {
            var rig = new Rig();
            Assert.Equal("Columna", rig.Card.Title);
            rig.Open();
            Assert.True(rig.Window.IsSteelColumnPage);
            Assert.Equal(new[] { RackCadWindowPage.Nuevo }, rig.Window.Sections.Where(section => section.IsActive).Select(section => section.Page).ToArray());
            Assert.Empty(rig.Classic.Runs);

            rig.Page.GoHome();
            Assert.True(rig.Window.IsNuevoPage);

            var ask = rig.Door.Ask(RackCadShortcutTarget.SteelColumn, null);
            Assert.True(ask.Taken);
            Assert.True(rig.Window.IsSteelColumnPage);
            Assert.Equal("RackCad: «Nuevo» › «Columna» en la ventana RackCad.", RackCadShortcutRules.CommandLineText(ask));

            rig.Window.ShowPage(RackCadWindowPage.Bom);
            rig.Window.Help.GoTo(RackCadHelpViewModel.AllRows.Single(row => row.Command == "RACKCOLUMNA"));
            Assert.True(rig.Window.IsSteelColumnPage);
        }

        [Fact]
        public void ThePageStartsWithAColumnThatCanBeDrawn()
        {
            var page = new Rig().Open();
            Assert.Equal(SteelColumnEditing.StartSection, page.Column.Content.SectionId);
            Assert.Equal((false, false, false, "Sin insertar"), (page.HasErrors, page.IsDirty, page.IsEditing, page.StateText));
            Assert.Equal((true, string.Empty), (page.CanInsert, page.InsertReason));
            Assert.Equal((false, SteelColumnPageViewModel.NotInsertedText), (page.CanUpdate, page.UpdateTip));
            Assert.Equal(new[] { "Columna", "Placa base", "Cartabones", "Punta", "Vigas que recibe", "Atiesadores", "Troqueles", "BOM" }, page.Tabs.Buttons.Select(tab => tab.Text).ToArray());
            Assert.Equal(new[] { SteelColumnViewKind.Frontal, SteelColumnViewKind.LateralRight, SteelColumnViewKind.Planta }, page.ChosenViews.ToArray());
        }

        // Fail closed: without the catalog there is no column to describe, and the page says it.
        [Fact]
        public void WithoutTheCatalogThePageSaysItAndAsksNothing()
        {
            var rig = new Rig();
            rig.Window.StructuralSectionCatalogLoader = () => throw new IOException("dañado");
            var page = rig.Open();
            Assert.False(page.HasColumn);
            Assert.True(page.HasCatalogNotice);
            Assert.False(page.CanInsert);
            Assert.Empty(rig.Door.Reads);

            rig.Window.StructuralSectionCatalogLoader = () => Sections;
            page.Shown();
            Assert.Equal((true, false), (page.HasColumn, page.HasCatalogNotice));
        }

        private static readonly string[] SomeSections =
        {
            "AISC-W-W12X65", "AISC-W-W6X9", "AISC-HSS-RECT-HSS8X4X_250", "AISC-C-C10X15_3", "AISC-L-L6X4X1_2",
        };

        // A W21X44 with an end plate and a gusset closed by a plate at its left end, and connection angles at the right one.
        private static SteelBeamContent Haunched => new SteelBeamContent
        {
            SectionId = "AISC-W-W21X44",
            Left = new SteelBeamEnd(SteelBeamEndKind.EndPlate, new SteelBeamPlate { Width = 8, Height = 31, Thickness = 0.5, HeightMode = SteelBeamPlateHeight.BelowTop, Holes = new SteelBeamHoles(0.8125, 5, 2, 3.5, 5.5, 3, 1.5) }),
            Right = new SteelBeamEnd(SteelBeamEndKind.WebAngles, null, SteelBeamEditing.AnglesFor(SteelBeamSection.Of(new SteelBeamContent { SectionId = "AISC-W-W21X44" }, Sections))),
            Gussets = new[] { new SteelBeamGusset { Count = 1, Spacing = 4, Thickness = 0.375, Along = 12, Tall = 6, Plate = new SteelBeamGussetPlate(0.5) } },
        };

        private static readonly SteelBeamTemplate Beam = new("B1", "V-1", Haunched);

        private static SteelColumnContent Full(string section, int rotation = 0)
        {
            var content = SteelColumnEditing.WithPosition(SteelColumnEditing.WithSection(SteelColumnEditing.Start(Sections).Content, section, Sections), rotation, false, Sections);
            var own = SteelColumnSection.Of(content, Sections);
            SteelColumnArrival Arrival(SteelColumnFace face, double at, SteelColumnArrivalKind kind) => SteelColumnEditing.WithKind(SteelColumnEditing.NewArrival(240, Sections) with { Face = face, At = at }, kind, Sections);
            return content with
            {
                Base = content.Base with { MoveX = 1, MoveZ = -1, AnchorsAcross = 3, AnchorsDeep = 3, GroutHole = SteelColumnEditing.GroutHoleFor(own) },
                Gussets = own.GussetPlaces().Select(place => SteelColumnEditing.GussetFor(own, content.Base, place.Place) with { Count = 2, Spacing = 3 }).ToArray(),
                Cap = SteelColumnEditing.CapFor(own) with { BeamSectionId = "AISC-W-W16X31" },
                Arrivals = Enum.GetValues<SteelColumnFace>().SelectMany(face => new[] { Arrival(face, 220, SteelColumnArrivalKind.Seat) is var seat ? seat with { Seat = seat.Seat with { IsBolted = true, StiffenerThickness = 0.375 } } : null, Arrival(face, 180, SteelColumnArrivalKind.ShearTab), Arrival(face, 140, SteelColumnArrivalKind.Bracket) })
                    .Append(SteelColumnEditing.WithBeam(new SteelColumnArrival { Face = SteelColumnFace.Right, At = 100 }, Haunched, Beam, Sections)).Append(SteelColumnEditing.WithBeam(new SteelColumnArrival { Face = SteelColumnFace.Left, At = 100, AtRightEnd = true }, Haunched, Beam, Sections)).ToArray()!,
                Stiffeners = own.TakesStiffeners ? new[] { new SteelColumnStiffener { Arrival = 0, Thickness = 0.5, Clip = 0.25 }, new SteelColumnStiffener { At = 60, Thickness = 0.5, Clip = 0.25, Sides = SteelColumnStiffenerSides.Open } } : Array.Empty<SteelColumnStiffener>(),
                HoleGroups = own.HolePlaces().Select(place => SteelColumnEditing.NewHoleGroup(own) with { Place = place.Place, Gage = SteelColumnEditing.GageFor(own, place.Place), Rows = 2, Count = 2, SlotLength = 1.5 }).ToArray(),
            };
        }

        // Everything a tab shows reads, whatever the column has, and every name is said once: a screen reader and a test find one thing.
        [Fact]
        public void EveryTabShowsItsPartsAndNoNameRepeats()
        {
            foreach (var section in SomeSections)
            {
                var page = new Rig(beams: new[] { Beam }).Open();
                page.ChangeContent(_ => Full(section));
                Assert.False(page.HasErrors, section + ": " + string.Join(" ", page.Errors));
                foreach (var tab in Enum.GetValues<SteelColumnPageTab>())
                {
                    page.Tab = tab;
                    var count = tab switch
                    {
                        SteelColumnPageTab.Gussets => page.Column.Content.Gussets.Count, SteelColumnPageTab.Arrivals => page.Column.Content.Arrivals.Count, SteelColumnPageTab.Stiffeners => page.Column.Content.Stiffeners.Count,
                        SteelColumnPageTab.Holes => page.Column.Content.HoleGroups.Count, _ => 0,
                    };
                    for (var at = 0; at < Math.Max(1, count); at++)
                    {
                        if (count > 0) Press(page, tab switch { SteelColumnPageTab.Gussets => "Cartabones de la columna ", SteelColumnPageTab.Arrivals => "Viga que llega ", SteelColumnPageTab.Stiffeners => "Atiesadores de la columna ", _ => "Troqueles de la columna " } + (at + 1));
                        var names = Cells(page).Select(cell => cell.Name).Where(name => name.Length > 0).ToList();
                        Assert.Equal(names.Distinct(), names);
                        Assert.NotEmpty(page.Blocks);
                        foreach (var list in Cells(page).OfType<MezzanineList>())
                        {
                            Assert.True(list.Options.Count > 0 && list.Options.All(one => one.Label.Length > 0), section + ", " + list.Name);
                            Assert.True(list.Selected != null, section + ", " + tab + " " + at + ", " + list.Name + " has none chosen");
                        }

                        foreach (var box in Cells(page).OfType<SteelBeamMeasure>())
                        {
                            Assert.Equal(string.Empty, box.Problem);
                            Assert.True(SteelBeamNumbers.TryParse(box.Text, out _), section + ", " + box.Name + ": " + box.Text);
                        }

                        Assert.All(page.Blocks.OfType<MezzanineNote>(), note => Assert.DoesNotContain("NaN", note.Text.Text));
                    }
                }
            }
        }

        [Fact]
        public void ABoxWritesTheColumnAndUndoBringsItBack()
        {
            var page = new Rig().Open();
            var before = page.Column;
            Box(page, "Alto de la columna").Text = "292 3/8\"";
            Assert.Equal(292.375, page.Column.Height);
            Assert.Equal("292 3/8", Box(page, "Alto de la columna").Text);
            Assert.True(page.IsDirty);
            page.Undo();
            Assert.Equal(before, page.Column);
            Assert.False(page.IsDirty);
        }

        [Fact]
        public void WhatIsNotAMeasureStaysInItsBoxUntilItIsCorrected()
        {
            var page = new Rig().Open();
            var box = Box(page, "Alto de la columna");
            box.Text = "alto";
            Assert.Equal(("alto", "Escribe una medida en pulgadas de 6 a 2400."), (box.Text, box.Problem));
            Assert.Equal((false, SteelColumnPageViewModel.FixFirstText), (page.CanInsert, page.InsertReason));
            box.Text = string.Empty;
            Assert.Equal(("240", string.Empty), (box.Text, box.Problem));
            Assert.True(page.CanInsert);

            box.Text = "3"; // out of what a column may be
            Assert.Equal(240, page.Column.Height);
            Assert.NotEqual(string.Empty, box.Problem);
            page.Tab = SteelColumnPageTab.Base; // what could not be read went with its tab
            Assert.True(page.CanInsert);
        }

        [Fact]
        public void AThicknessIsAGaugeAFractionOrAnyOther()
        {
            var page = new Rig().Open();
            page.Tab = SteelColumnPageTab.Base;
            Assert.Equal("1 1/4\"", List(page, "Espesor de la placa base").Selected.Label);
            Choose(List(page, "Espesor de la placa base"), "Personalizado…");
            Assert.Equal(1.25, page.Column.Content.Base.Thickness); // nothing changes until it is written
            Box(page, "Espesor de la placa base, personalizado").Text = "1 5/32";
            Assert.Equal(1.15625, page.Column.Content.Base.Thickness);
            Choose(List(page, "Espesor de la placa base"), "1\"");
            Assert.Equal(1, page.Column.Content.Base.Thickness);
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Espesor de la placa base, personalizado");
        }

        [Fact]
        public void TheBaseIsDescribedAndRemembered()
        {
            var page = new Rig().Open();
            page.Tab = SteelColumnPageTab.Base;
            SteelColumnBasePlate Plate() => page.Column.Content.Base!;
            Box(page, "Ancho de la placa base").Text = "24";
            Choose(List(page, "Diámetro del ancla"), "1 1/4\"");
            Assert.Equal("Recomendado: 2 1/8\"", List(page, "Barreno para el ancla").Selected.Label); // the one of the table for it
            Assert.Null(Plate().HoleDiameter);
            Choose(List(page, "Barreno para el ancla"), "Otra medida…");
            Assert.Equal(2.125, Plate().HoleDiameter); // the one it had, now its own
            Box(page, "Barreno para el ancla, medida").Text = "2";
            Assert.Equal(2, Plate().HoleDiameter);
            Choose(List(page, "Barreno para el ancla"), "Recomendado: 2 1/8\"");
            Assert.Null(Plate().HoleDiameter);

            // Moved to a side and to the other.
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Corrida de la placa base a un lado, cuánto");
            Choose(List(page, "Corrida de la placa base a un lado"), "Corrida a la izquierda");
            Box(page, "Corrida de la placa base a un lado, cuánto").Text = "2 1/2";
            Assert.Equal((-2.5, 0.0), (Plate().MoveX, Plate().MoveZ));
            Choose(List(page, "Corrida de la placa base a un lado"), "Corrida a la derecha");
            Assert.Equal(2.5, Plate().MoveX);
            Choose(List(page, "Corrida de la placa base a un lado"), "Centrada en la columna");
            Assert.Equal(0, Plate().MoveX);

            // Only with three rows both ways there is something inside.
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Anclas solo en la orilla");
            Box(page, "Anclas a lo ancho").Text = "3";
            Box(page, "Anclas a lo fondo").Text = "3";
            Assert.Equal(8, page.Parts.Anchors.Count);
            Check(page, "Anclas solo en la orilla").IsChecked = false;
            Assert.Equal(9, page.Parts.Anchors.Count);
            Box(page, "Anclas a lo ancho").Text = "1";
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Orilla de las anclas a los lados"); // one row goes in the middle

            Check(page, "Barreno para el grout").IsChecked = true;
            Box(page, "Diámetro del barreno para el grout").Text = "3";
            Check(page, "Barreno para el grout").IsChecked = false;
            Assert.Null(Plate().GroutHole);
            Check(page, "Barreno para el grout").IsChecked = true;
            Assert.Equal(3, Plate().GroutHole.Diameter);

            // The grout goes with its hole, and comes back with it as it was.
            Box(page, "Grueso del grout").Text = "2";
            Check(page, "Grout debajo de la placa").IsChecked = false;
            Assert.Equal(0, Plate().Grout);
            Assert.Null(Plate().GroutHole);
            Assert.DoesNotContain(Cells(page), cell => cell.Name is "Grueso del grout" or "Barreno para el grout");
            Assert.False(page.HasErrors);
            Check(page, "Grout debajo de la placa").IsChecked = true;
            Assert.Equal((2.0, 3.0), (Plate().Grout, Plate().GroutHole.Diameter));

            // The anchors are only not drawn: everything else about them stays.
            var drawn = Plate();
            Check(page, "Dibujar las anclas").IsChecked = false;
            Assert.Equal(drawn with { AnchorsDrawn = false }, Plate());
            Assert.Contains(Cells(page), cell => cell.Name == "Diámetro del ancla");
            Check(page, "Dibujar las anclas").IsChecked = true;
            Assert.Equal(drawn, Plate());

            var plate = Plate();
            Choose(List(page, "Lo que lleva abajo la columna"), "Nada: va soldada a otra pieza");
            Assert.Null(page.Column.Content.Base);
            Assert.False(page.HasErrors);
            Choose(List(page, "Lo que lleva abajo la columna"), "Placa base");
            Assert.Equal(plate, Plate());

            // The one it had was for its section: another one takes the one offered for it.
            Choose(List(page, "Lo que lleva abajo la columna"), "Nada: va soldada a otra pieza");
            page.ChangeContent(content => SteelColumnEditing.WithSection(content, "AISC-W-W8X31", Sections));
            Choose(List(page, "Lo que lleva abajo la columna"), "Placa base");
            Assert.Equal(SteelColumnEditing.BaseFor(page.Parts.Section), Plate());
        }

        [Fact]
        public void TheTopIsDescribedAndRemembered()
        {
            var page = new Rig().Open();
            page.Tab = SteelColumnPageTab.Top;
            Choose(List(page, "Lo que lleva arriba la columna"), "Tapa");
            SteelColumnCap Cap() => page.Column.Content.Cap;
            Assert.Equal(SteelColumnEditing.CapFor(page.Parts.Section), Cap());
            Box(page, "Barrenos de la tapa a lo ancho").Text = "1";
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Barrenos de la tapa a lo ancho, cada cuánto");
            Check(page, "La tapa lleva barrenos").IsChecked = false;
            Assert.Null(Cap().Holes);
            Check(page, "La tapa lleva barrenos").IsChecked = true;
            Assert.Equal(1, Cap().Holes.Across);
            Choose(List(page, "Viga que va sobre la tapa"), "W16X31");
            Choose(List(page, "Hacia dónde corre la viga de encima"), "De atrás al frente");
            Assert.Equal(("AISC-W-W16X31", true), (Cap().BeamSectionId, Cap().BeamRunsDeep));
            Assert.True(page.HasNotices); // one row in the middle is under its web
            Choose(List(page, "Viga que va sobre la tapa"), "Ninguna");
            Assert.False(page.HasNotices, string.Join(" ", page.Notices));
            Choose(List(page, "Corrida de la tapa al frente"), "Corrida atrás");
            Assert.Equal(-1, Cap().MoveZ);
        }

        [Fact]
        public void AnotherSectionTakesWhatWasOfferedForItAndTheSearchFollows()
        {
            var page = new Rig().Open();
            page.SectionFilter = "w8x31";
            page.Section = Assert.Single(page.Sections);
            Assert.Equal(("AISC-W-W8X31", 18.0), (page.Column.Content.SectionId, page.Column.Content.Base.Width));
            page.SectionFilter = "nada de esto";
            Assert.Equal((0, "Ningún perfil del catálogo coincide."), (page.Sections.Count, page.SectionsText));
            Assert.Null(page.Section); // the search does not show it: the column keeps it
            page.ChangeContent(content => SteelColumnEditing.WithSection(content, "AISC-C-C10X15_3", Sections));
            Assert.Equal(("C10X15.3", "Canal (C)", string.Empty), (page.Section!.Designation, page.SectionFamily.Label, page.SectionFilter));
            Assert.Equal(new[] { "Abierto al frente", "Abierto atrás", "Abierto a la derecha", "Abierto a la izquierda" }, List(page, "Posición del perfil de la columna").Options.Select(option => option.Label).ToArray());
            Choose(List(page, "Posición del perfil de la columna"), "Abierto a la derecha");
            Assert.Equal((13.0, 20.0), (page.Column.Content.Base.Width, page.Column.Content.Base.Depth)); // the plate offered turned with it
            page.ChangeContent(content => SteelColumnEditing.WithSection(content, "AISC-L-L6X4X1_2", Sections));
            Assert.Equal("L6X4X1/2: alas de 6\" y 4\", espesor 1/2\".", page.SectionText);
        }

        // D-46: several groups of gussets, each with its place and its measures.
        [Fact]
        public void TheGussetsAreInGroupsEachWithItsMeasures()
        {
            var page = new Rig().Open();
            page.Tab = SteelColumnPageTab.Gussets;
            Assert.Contains("Esta columna no lleva cartabones.", page.Blocks.OfType<MezzanineNote>().Select(note => note.Text.Text));
            Press(page, "Agregar: cartabones de la columna");
            Box(page, "Alto del cartabón de la columna").Text = "10";
            Press(page, "Agregar: cartabones de la columna");
            Box(page, "Cartabones en cada cara").Text = "2";
            Choose(List(page, "Espesor del cartabón de la columna"), "3/8\"");
            Press(page, "Agregar: cartabones de la columna");
            Assert.Equal(new[] { SteelColumnPlace.FirstAndSecond, SteelColumnPlace.OpenAndBehind, SteelColumnPlace.FlangeTips }, page.Column.Content.Gussets.Select(gusset => gusset.Place).ToArray());
            Assert.Equal(new[] { (1, 10.0, 0.5), (2, 12.0, 0.375) }, page.Column.Content.Gussets.Take(2).Select(gusset => (gusset.Count, gusset.Tall, gusset.Thickness)).ToArray());
            Assert.Equal(10, page.Parts.Gussets.Count); // 2, 4 and 4
            Assert.False(page.HasNotices, string.Join(" ", page.Notices));
            Assert.Equal("1. 2 de 1/2\" × 4 1/2\" × 10\", los dos patines", page.Blocks.SelectMany(block => block.Cells).OfType<MezzanineButtons>().First().Buttons[0].Text);
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Cartabones en cada cara"); // at the tips there is always one

            // What was offered for a place is not for another; what was changed stays.
            Choose(List(page, "Dónde van los cartabones de la columna"), "Solo el patín derecho");
            Assert.Equal(4.5, page.Column.Content.Gussets[2].Along);
            Box(page, "Cartabón de la columna a lo largo").Text = "3";
            Choose(List(page, "Dónde van los cartabones de la columna"), "Solo el alma, atrás");
            Assert.Equal(3, page.Column.Content.Gussets[2].Along);

            Press(page, "Cartabones de la columna 1");
            Choose(List(page, "Espesor del cartabón de la columna"), "Personalizado…");
            Press(page, "Quitar: cartabones de la columna");
            Assert.Equal(2, page.Column.Content.Gussets.Count);
            Assert.Equal("3/8\"", List(page, "Espesor del cartabón de la columna").Selected.Label); // the one that took its place
            page.Undo();
            Assert.Equal(3, page.Column.Content.Gussets.Count);
        }

        // D-85: under the cap too, where a cap that is not there is asked for.
        [Fact]
        public void TheGussetsGoUnderTheCapToo()
        {
            var page = new Rig().Open();
            page.Tab = SteelColumnPageTab.Gussets;
            Press(page, "Agregar: cartabones de la columna");
            Assert.False(page.Column.Content.Gussets[0].IsAtTop);
            Choose(List(page, "En qué placa van los cartabones"), "Arriba, bajo la tapa");
            Assert.True(page.Column.Content.Gussets[0].IsAtTop);
            Assert.Contains("Van bajo la tapa y la columna no la lleva: ponla en «Punta».", page.Notices);
            page.ChangeContent(content => content with { Cap = SteelColumnEditing.CapFor(page.Parts.Section) with { Width = 20 } });
            // The one offered below is not the one offered above; one that was changed stays.
            Choose(List(page, "En qué placa van los cartabones"), "Abajo, en la placa base");
            Assert.Equal(SteelColumnEditing.GussetFor(page.Parts.Section, page.Column.Content.Base) with { Along = page.Column.Content.Gussets[0].Along, Tall = page.Column.Content.Gussets[0].Tall }, page.Column.Content.Gussets[0] with { Clip = 0.75 });
            page.ChangeContent(content => content with { Gussets = new[] { SteelColumnEditing.GussetFor(page.Parts.Section, content.Base) } });
            Choose(List(page, "En qué placa van los cartabones"), "Arriba, bajo la tapa");
            Assert.Equal(SteelColumnEditing.GussetFor(page.Parts.Section, page.Column.Content.Cap), page.Column.Content.Gussets[0]);
            Assert.False(page.HasNotices, string.Join(" ", page.Notices));
            Assert.Equal("1. 2 de 1/2\" × 3 1/2\" × 6\", bajo la tapa, los dos patines", page.Blocks.SelectMany(block => block.Cells).OfType<MezzanineButtons>().First().Buttons[0].Text);
            Box(page, "Alto del cartabón de la columna").Text = "7";
            Choose(List(page, "En qué placa van los cartabones"), "Abajo, en la placa base");
            Assert.Equal((7.0, false), (page.Column.Content.Gussets[0].Tall, page.Column.Content.Gussets[0].IsAtTop));
        }

        // ------------------------------------------------------------------ the beams that arrive

        // D-85: the plates of the flanges, with the one of the web, and the angle over the beam of a bracket.
        [Fact]
        public void ABeamIsHeldByPlatesInItsFlanges()
        {
            var page = new Rig(beams: new[] { Beam }).Open();
            page.Tab = SteelColumnPageTab.Arrivals;
            Press(page, "Agregar: viga que llega");
            Choose(List(page, "Lo que lleva la columna para la viga"), "Placas en los patines");
            SteelColumnArrival One() => page.Column.Content.Arrivals[0];
            Assert.Equal((SteelColumnArrivalKind.FlangePlates, true, true), (One().Kind, One().FlangePlates != null, One().Tab != null));
            Assert.Null(One().Seat);
            Box(page, "Ancho de las placas de los patines").Text = "8";
            Box(page, "Holgura sobre la viga").Text = "1/8";
            Choose(List(page, "Espesor de las placas de los patines"), "3/4\"");
            Box(page, "Gramil de los barrenos de los patines").Text = "4";
            Assert.Equal((8.0, 0.125, 0.75, 4.0), (One().FlangePlates.Width, One().FlangePlates.Shim, One().FlangePlates.Thickness, One().FlangePlates.Gage));

            // As long as its rows need, while nobody writes another length.
            Box(page, "Filas de las placas de los patines").Text = "4";
            Assert.Equal((4, 13.0), (One().FlangePlates.Rows, One().FlangePlates.Reach));
            Box(page, "De la columna a la primera fila de los patines").Text = "3";
            Assert.Equal(13.5, One().FlangePlates.Reach);
            Box(page, "Lo que salen las placas de los patines").Text = "15";
            Box(page, "Filas de las placas de los patines").Text = "3";
            Assert.Equal(15, One().FlangePlates.Reach);
            Box(page, "Ancho de la placa de cortante").Text = "5"; // and the plate of its web is there with its own measures
            Assert.Equal(5, One().Tab.Width);
            Assert.False(page.HasErrors, string.Join(" ", page.Errors));

            Choose(List(page, "Lo que lleva la columna para la viga"), "Ménsula");
            Check(page, "Ángulo arriba de la viga").IsChecked = true;
            Assert.True(One().Bracket.HasTopAngle);
            Assert.Null(One().FlangePlates);
            Choose(List(page, "Lo que lleva la columna para la viga"), "Placas en los patines");
            Assert.Equal((15.0, 5.0), (One().FlangePlates.Reach, One().Tab.Width)); // what was written of a kind is there when it comes back
        }

        [Fact]
        public void ABeamArrivesFromATemplateOrFromTheCatalog()
        {
            var page = new Rig(beams: new[] { Beam }).Open();
            page.Tab = SteelColumnPageTab.Arrivals;
            Press(page, "Agregar: viga que llega");
            SteelColumnArrival One() => page.Column.Content.Arrivals[0];
            Assert.Equal((SteelColumnArrivalKind.Seat, SteelColumnFace.Right, 120.0), (One().Kind, One().Face, One().At));
            Assert.Equal(new[] { "Ángulo de asiento", "Placa de cortante", "Ménsula", "Placas en los patines" }, List(page, "Lo que lleva la columna para la viga").Options.Select(option => option.Label).ToArray());

            Choose(List(page, "Viga o plantilla que llega"), "V-1 · W21X44");
            Assert.Equal((SteelColumnArrivalKind.BeamPlate, "B1", "V-1"), (One().Kind, One().BeamTemplateId, One().BeamTemplateName));
            Assert.Equal(12, page.Parts.Arrivals[0].Holes.Count);
            Assert.Contains("Salen de la placa de la viga: 12 barrenos Ø 13/16\". Se cambian en la viga, no aquí.", page.Blocks.OfType<MezzanineNote>().Select(note => note.Text.Text));
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Perfil de la viga que llega");

            // Turned around, the holes are the ones of its angles; and it goes where it is told, at the same height however it is measured.
            Choose(List(page, "Extremo con el que llega la viga"), "Su extremo derecho");
            Assert.Equal(SteelColumnArrivalKind.BeamAngles, One().Kind);
            Choose(List(page, "A dónde llega la viga"), "Alma, atrás");
            Box(page, "Altura de la viga que llega").Text = "200";
            Choose(List(page, "Altura de la viga que llega, desde dónde"), "Desde la punta");
            Assert.Equal((SteelColumnFace.Back, SteelColumnFrom.Top, 40.0, 200.0), (One().Face, One().From, One().At, page.Parts.Arrivals[0].Top));

            // Only its section, received as any other.
            Choose(List(page, "Viga o plantilla que llega"), "Un perfil del catálogo");
            Assert.Equal((null, "AISC-W-W21X44", SteelColumnArrivalKind.Seat), (One().BeamTemplateId, One().Beam.SectionId, One().Kind));
            Assert.Equal(SteelBeamEnd.Nothing, One().Beam.Left);
            Choose(List(page, "Lo que lleva la columna para la viga"), "Placa de cortante");
            Choose(List(page, "Perfil de la viga que llega"), "W12X26");
            Assert.Equal((SteelColumnArrivalKind.ShearTab, 3), (One().Kind, One().Tab.Rows));
        }

        [Fact]
        public void EachWayOfReceivingABeamHasItsMeasuresAndIsRemembered()
        {
            var page = new Rig().Open();
            page.Tab = SteelColumnPageTab.Arrivals;
            Press(page, "Agregar: viga que llega");
            SteelColumnArrival One() => page.Column.Content.Arrivals[0];
            Box(page, "Largo del asiento").Text = "9";
            Choose(List(page, "Cómo va el asiento a la columna"), "Atornillado");
            Check(page, "Cartabón debajo del asiento").IsChecked = true;
            Choose(List(page, "Espesor del cartabón del asiento"), "1/2\"");
            Check(page, "Ángulo arriba de la viga").IsChecked = false;
            Assert.Equal((9.0, true, 0.5, false), (One().Seat.Length, One().Seat.IsBolted, One().Seat.StiffenerThickness, One().Seat.HasTopAngle));
            Choose(List(page, "Ángulo de asiento"), "L3X2X1/4"); // its short leg is of 2": the holes stay on it
            Assert.Equal(0.5, One().Seat.FromColumn);
            Assert.False(page.HasErrors);

            Choose(List(page, "Lo que lleva la columna para la viga"), "Placa de cortante");
            Box(page, "Filas de la placa de cortante").Text = "4";
            Assert.Equal((4, 12.0), (One().Tab.Rows, One().Tab.Height)); // the plate is as tall as they need
            Choose(List(page, "Altura de la placa de cortante"), "Otra medida…");
            Assert.Equal(0.125, One().Tab.Top); // where it was: (12.2 − 12) / 2, to the eighth

            Choose(List(page, "Lo que lleva la columna para la viga"), "Ménsula");
            Box(page, "Lo que sale la ménsula").Text = "14";
            Box(page, "Cartabones de la ménsula").Text = "3";
            Assert.Equal((14.0, 3), (One().Bracket.Reach, One().Bracket.Ribs));
            Assert.Null(One().Tab);

            Choose(List(page, "Lo que lleva la columna para la viga"), "Ángulo de asiento");
            Assert.Equal((9.0, null), (One().Seat.Length, One().Bracket));
            Choose(List(page, "Lo que lleva la columna para la viga"), "Ménsula");
            Assert.Equal(14, One().Bracket.Reach);
        }

        // What was written for a beam is not for another one: neither for the one that comes in its place, nor for the one that takes its number.
        [Fact]
        public void WhatIsRememberedOfABeamGoesWithIt()
        {
            var page = new Rig().Open();
            page.Tab = SteelColumnPageTab.Arrivals;
            Press(page, "Agregar: viga que llega");
            Choose(List(page, "Lo que lleva la columna para la viga"), "Placa de cortante");
            Box(page, "Filas de la placa de cortante").Text = "4";
            Choose(List(page, "Lo que lleva la columna para la viga"), "Ángulo de asiento");
            page.ChangeContent(content => content); // nothing changes: it is still remembered
            Choose(List(page, "Perfil de la viga que llega"), "W24X76");
            Choose(List(page, "Lo que lleva la columna para la viga"), "Placa de cortante");
            Assert.Equal(6, page.Column.Content.Arrivals[0].Tab.Rows); // the ones for a W24

            Choose(List(page, "Lo que lleva la columna para la viga"), "Ángulo de asiento");
            Check(page, "Cartabón debajo del asiento").IsChecked = true;
            Choose(List(page, "Espesor del cartabón del asiento"), "Personalizado…");
            Press(page, "Agregar: viga que llega");
            Check(page, "Cartabón debajo del asiento").IsChecked = true;
            Press(page, "Viga que llega 1");
            Press(page, "Quitar: viga que llega");
            Assert.Equal("3/8\"", List(page, "Espesor del cartabón del asiento").Selected.Label);
        }

        // The column keeps the beam as it was chosen: when its template changes in the drawing the page says it, and takes it when it is told.
        [Fact]
        public void ATemplateOfABeamThatChangedIsSaidAndTakenWhenItIsTold()
        {
            var rig = new Rig(beams: new[] { Beam });
            var page = rig.Open();
            page.Tab = SteelColumnPageTab.Arrivals;
            Press(page, "Agregar: viga que llega");
            Choose(List(page, "Viga o plantilla que llega"), "V-1 · W21X44");
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Traer la plantilla de viga como está ahora");

            // The page «Viga» of this same window writes it: AutoCAD does not have to be asked.
            var changed = Haunched with { Left = Haunched.Left with { Plate = Haunched.Left.Plate with { Holes = Haunched.Left.Plate.Holes with { Gage = 4 } } } };
            page.BeamsRead(new[] { new SteelBeamTemplate("B1", "Trabe 1", changed) }, new SessionId(8));
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Traer la plantilla de viga como está ahora"); // of another drawing
            page.BeamsRead(new[] { new SteelBeamTemplate("B1", "Trabe 1", changed) }, Session);
            Assert.Contains("La plantilla «Trabe 1» cambió desde que se eligió: esta columna sigue con la de antes.", page.Blocks.OfType<MezzanineNote>().Select(note => note.Text.Text));
            Assert.Equal(Haunched, page.Column.Content.Arrivals[0].Beam);
            Press(page, "Traer la plantilla de viga como está ahora");
            Assert.Equal((changed, "Trabe 1"), (page.Column.Content.Arrivals[0].Beam, page.Column.Content.Arrivals[0].BeamTemplateName));
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Traer la plantilla de viga como está ahora");

            // One that is not in the drawing any more stays with the column, and it is said.
            page.BeamsRead(Array.Empty<SteelBeamTemplate>(), Session);
            Assert.Equal("Trabe 1 · W21X44 (no está en el dibujo)", List(page, "Viga o plantilla que llega").Selected.Label);
            Assert.False(page.HasErrors);
        }

        [Fact]
        public void TheTemplatesOfThePageOfTheBeamReachTheColumns()
        {
            var rig = new Rig(beams: new[] { Beam });
            var page = rig.Open();
            page.Tab = SteelColumnPageTab.Arrivals;
            Press(page, "Agregar: viga que llega");
            Assert.Equal(2, List(page, "Viga o plantilla que llega").Options.Count);
            rig.Window.ShowPage(RackCadWindowPage.Viga);
            rig.Window.SteelBeam.Ask(SteelBeamTemplateQuestion.Save);
            rig.Window.SteelBeam.QuestionName = "Trabe nueva";
            rig.Window.SteelBeam.ConfirmTemplate();
            var request = Assert.Single(rig.Door.BeamWrites);
            rig.Door.Written(new SteelBeamWritten(request.RequestId, true, false, "Se guardó.", Templates: new[] { new SteelBeamTemplateEntry(Beam, Array.Empty<SteelBeamOfDrawing>()), new SteelBeamTemplateEntry(request.Template, Array.Empty<SteelBeamOfDrawing>()) }));
            Assert.Equal(new[] { "Un perfil del catálogo", "V-1 · W21X44", "Trabe nueva · W21X44" }, List(page, "Viga o plantilla que llega").Options.Select(option => option.Label).ToArray());
        }

        [Fact]
        public void StiffenersGoInFrontOfABeamOrAtAHeight()
        {
            var page = new Rig(beams: new[] { Beam }).Open();
            page.Tab = SteelColumnPageTab.Arrivals;
            Press(page, "Agregar: viga que llega");
            Choose(List(page, "Viga o plantilla que llega"), "V-1 · W21X44");
            page.Tab = SteelColumnPageTab.Stiffeners;
            Press(page, "Agregar: atiesadores de la columna");
            Assert.Equal((int?)0, page.Column.Content.Stiffeners[0].Arrival);
            Assert.Equal("Frente a la viga 1 (V-1)", List(page, "Dónde van los atiesadores de la columna").Selected.Label);
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Altura de los atiesadores de la columna");
            var first = page.Parts.Stiffeners.Max(one => one.Y);
            Choose(List(page, "Dónde van los atiesadores de la columna"), "A una altura");
            Assert.Equal((null, Math.Round(first, 3)), (page.Column.Content.Stiffeners[0].Arrival, page.Column.Content.Stiffeners[0].At)); // where the first of the two was
            Choose(List(page, "Lados del alma de los atiesadores de la columna"), "Uno, al frente");
            Assert.Equal((SteelColumnStiffenerSides.Open, 1), (page.Column.Content.Stiffeners[0].Sides, page.Parts.Stiffeners.Count));

            // Without the beam they followed, they go with it; and the size being written of them, too.
            Choose(List(page, "Dónde van los atiesadores de la columna"), "Frente a la viga 1 (V-1)");
            page.Tab = SteelColumnPageTab.Arrivals;
            Press(page, "Quitar: viga que llega");
            Assert.Empty(page.Column.Content.Stiffeners);
            page.Undo();
            Assert.Single(page.Column.Content.Stiffeners);

            page.Tab = SteelColumnPageTab.Stiffeners;
            Press(page, "Agregar: atiesadores de la columna"); // at a height: they stay when the beam goes
            Press(page, "Atiesadores de la columna 1");
            Choose(List(page, "Espesor del atiesador de la columna"), "Personalizado…");
            page.Tab = SteelColumnPageTab.Arrivals;
            Press(page, "Quitar: viga que llega");
            page.Tab = SteelColumnPageTab.Stiffeners;
            Assert.Null(Assert.Single(page.Column.Content.Stiffeners).Arrival);
            Assert.Equal("1/2\"", List(page, "Espesor del atiesador de la columna").Selected.Label);
            Press(page, "Quitar: atiesadores de la columna");
            page.ChangeContent(content => SteelColumnEditing.WithSection(content, "AISC-HSS-RECT-HSS8X8X_375", Sections));
            Assert.StartsWith("Un HSS no lleva atiesadores", Assert.Single(page.Blocks.OfType<MezzanineNote>()).Text.Text);
        }

        [Fact]
        public void TheHolesAreInGroupsThatRepeat()
        {
            var page = new Rig().Open();
            page.Tab = SteelColumnPageTab.Holes;
            Press(page, "Agregar: troqueles de la columna");
            Assert.Equal(new[] { "Patín derecho", "Patín izquierdo", "Los dos patines", "El alma" }, List(page, "Dónde van los troqueles de la columna").Options.Select(option => option.Label).ToArray());
            SteelColumnHoleGroup One() => page.Column.Content.HoleGroups[0];
            Assert.Equal((SteelColumnPlace.Open, 5.5), (One().Place, One().Gage));
            page.ChangeContent(content => SteelColumnEditing.WithSection(content, "AISC-C-C10X15_3", Sections));
            Choose(List(page, "Dónde van los troqueles de la columna"), "Patín derecho");
            Assert.Equal(1, One().Gage); // the one offered there: its flange is narrow
            Choose(List(page, "Forma de los troqueles de la columna"), "Ovalado, a lo alto");
            Assert.Equal(2, One().SlotLength);
            Box(page, "Troqueles de la columna a lo ancho").Text = "1";
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Troqueles de la columna a lo ancho, cada cuánto");
            Box(page, "Veces que se repite el grupo de la columna").Text = "4";
            Box(page, "Separación entre grupos de la columna").Text = "30";
            Choose(List(page, "Altura de los troqueles de la columna, desde dónde"), "Desde la punta");
            Assert.Equal((4, 30.0, 216.0, SteelColumnFrom.Top), (One().Count, One().Every, One().At, One().From));
            Box(page, "Altura de los troqueles de la columna").Text = "40";
            Assert.Equal(new[] { 110.0, 140, 170, 200 }, page.Parts.GroupHoles.Select(hole => hole.Hole.Y).OrderBy(y => y).ToArray()); // measured from the top, they go on down
        }

        // A template of beams with the same name may be another one: the list has the one there is.
        [Fact]
        public void ATemplateMadeAgainWithTheSameNameIsAnotherOne()
        {
            var page = new Rig(beams: new[] { Beam }).Open();
            page.Tab = SteelColumnPageTab.Arrivals;
            Press(page, "Agregar: viga que llega");
            page.BeamsRead(new[] { Beam with { Id = "B2" } }, Session);
            Choose(List(page, "Viga o plantilla que llega"), "V-1 · W21X44");
            Assert.Equal("B2", page.Column.Content.Arrivals[0].BeamTemplateId);
        }

        // What is remembered is of the piece as it was: another beam, another way of standing, a template or «Deshacer» have nothing of it.
        [Fact]
        public void WhatIsRememberedIsOnlyOfWhatItWas()
        {
            // Turned with no base plate: the one it has again is the one offered for how it stands.
            var page = new Rig().Open();
            page.ChangeContent(content => SteelColumnEditing.WithSection(content, "AISC-W-W12X26", Sections));
            page.Tab = SteelColumnPageTab.Base;
            Choose(List(page, "Lo que lleva abajo la columna"), "Nada: va soldada a otra pieza");
            page.ChangeContent(content => SteelColumnEditing.WithPosition(content, 90, false, Sections));
            Choose(List(page, "Lo que lleva abajo la columna"), "Placa base");
            Assert.Equal(SteelColumnEditing.BaseFor(page.Parts.Section), page.Column.Content.Base);

            // The plate of a column that «Deshacer» took away does not come to the one it brings back.
            page.Reset();
            page.ChangeContent(content => content with { Base = null });
            page.Reset();
            page.Tab = SteelColumnPageTab.Base;
            Box(page, "Ancho de la placa base").Text = "40";
            Choose(List(page, "Lo que lleva abajo la columna"), "Nada: va soldada a otra pieza");
            for (var time = 0; time < 3; time++) page.Undo();
            Assert.Null(page.Column.Content.Base);
            Choose(List(page, "Lo que lleva abajo la columna"), "Placa base");
            Assert.Equal(22, page.Column.Content.Base!.Width);

            // Nor the plate for a beam to the one of a template of the same section.
            var tall = Start.Content with { Arrivals = new[] { SteelColumnEditing.WithBeam(SteelColumnEditing.NewArrival(240, Sections), SteelColumnEditing.BeamOf("AISC-W-W24X76"), null, Sections) } };
            page = new Rig(templates: Entry("T1", "C-1", tall)).Open();
            page.Tab = SteelColumnPageTab.Arrivals;
            Press(page, "Agregar: viga que llega");
            Choose(List(page, "Lo que lleva la columna para la viga"), "Placa de cortante");
            Choose(List(page, "Lo que lleva la columna para la viga"), "Ángulo de asiento");
            Choose(page.TemplateList, "C-1");
            Choose(List(page, "Lo que lleva la columna para la viga"), "Placa de cortante");
            Assert.Equal((18.0, 6), (page.Column.Content.Arrivals[0].Tab.Height, page.Column.Content.Arrivals[0].Tab.Rows)); // as deep as a W24
        }

        // Every read and every write that brings the templates of columns brings the ones of beams; without them the page says it and offers to read again.
        [Fact]
        public void TheTemplatesOfBeamsAreNeverTakenAsReadWithoutThem()
        {
            var rig = new Rig(beams: new[] { Beam });
            rig.Door.DuringTheRead = null;
            var page = rig.Open();
            rig.Window.StopWaiting();
            page.Tab = SteelColumnPageTab.Arrivals;
            Press(page, "Agregar: viga que llega");
            Assert.Contains("Todavía no se leen las plantillas de viga del dibujo.", page.Blocks.OfType<MezzanineNote>().Select(note => note.Text.Text));
            page.Insert();
            rig.Door.Written(new SteelColumnWritten(rig.Door.Writes[0].RequestId, true, false, "Hecho.", "COL-9", rig.Door.Writes[0].Column, Array.Empty<SteelColumnTemplateEntry>()));
            Assert.True(page.CanReread);
            page.UpdateDrawing();
            rig.Door.Written(new SteelColumnWritten(rig.Door.Writes[1].RequestId, true, false, "Hecho.", "COL-9", rig.Door.Writes[1].Column, Array.Empty<SteelColumnTemplateEntry>()) { Beams = new[] { Beam } });
            Assert.False(page.CanReread);
            Assert.Equal(new[] { "Un perfil del catálogo", "V-1 · W21X44" }, List(page, "Viga o plantilla que llega").Options.Select(option => option.Label).ToArray());
            page.UpdateDrawing(); // the ones of before are not the ones of now
            rig.Door.Written(new SteelColumnWritten(rig.Door.Writes[2].RequestId, true, false, "Hecho.", "COL-9", rig.Door.Writes[2].Column, Array.Empty<SteelColumnTemplateEntry>()));
            Assert.True(page.CanReread);
        }

        // «Personalizado…» is of the size being written: not of the column that comes in its place.
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void ASizeBeingWrittenIsNotOfTheColumnThatComes(int way)
        {
            var template = Start.Content with { Base = Start.Content.Base with { Thickness = 1 } };
            var page = new Rig(templates: Entry("T1", "C-1", template)).Open();
            if (way == 0) page.Reset();
            if (way == 2)
            {
                Choose(page.TemplateList, "C-1");
                page.ChangeContent(content => content with { Base = content.Base with { Width = 20 } });
            }

            page.Tab = SteelColumnPageTab.Base;
            Choose(List(page, "Espesor de la placa base"), "Personalizado…");
            if (way == 0) page.Undo();
            else if (way == 1) Choose(page.TemplateList, "C-1");
            else page.BackToTemplate();
            Assert.Equal(way == 0 ? "1 1/4\"" : "1\"", List(page, "Espesor de la placa base").Selected.Label);
        }

        // A group out of the section is only a notice: its picture is drawn all the same.
        [Theory]
        [InlineData(240, 300)]
        [InlineData(12, 24)]
        [InlineData(240, 0)]
        [InlineData(6, 2400)]
        public void HolesOutOfTheSectionAreDrawn(double height, double at)
        {
            StaTestRunner.Run(() =>
            {
                var page = new Rig().Open();
                page.Tab = SteelColumnPageTab.Holes;
                Press(page, "Agregar: troqueles de la columna");
                page.Change(column => column with { Height = height });
                Box(page, "Altura de los troqueles de la columna").Text = at.ToString(CultureInfo.InvariantCulture);
                Assert.False(page.HasErrors);
                Assert.True(page.HasNotices);
                Assert.Equal(2, page.BuildPictures().Count);
            });
        }

        // What an error is keeps it from being drawn; a notice does not.
        [Fact]
        public void AnErrorKeepsItFromBeingDrawnAndANoticeDoesNot()
        {
            var page = new Rig().Open();
            page.Tab = SteelColumnPageTab.Base;
            Box(page, "Orilla de las anclas a los lados").Text = "1";
            Assert.True(page.HasNotices); // their washers go past the plate
            Assert.Equal("Placa base (1 aviso)", page.Tabs.Buttons[(int)SteelColumnPageTab.Base].Text);
            Assert.True(page.CanInsert);

            page.Tab = SteelColumnPageTab.Stiffeners;
            Press(page, "Agregar: atiesadores de la columna");
            Box(page, "Altura de los atiesadores de la columna").Text = "400";
            Assert.True(page.HasErrors);
            Assert.Equal((false, SteelColumnPageViewModel.FixFirstText), (page.CanInsert, page.InsertReason));
            Assert.False(page.CanSaveToLibrary);
            page.Undo();
            Assert.True(page.CanInsert);
        }

        // The cells of another group are other cells, although they are called the same.
        [Fact]
        public void TheCellsAreOfTheGroupThatIsShown()
        {
            var page = new Rig().Open();
            page.Tab = SteelColumnPageTab.Stiffeners;
            Press(page, "Agregar: atiesadores de la columna");
            Press(page, "Agregar: atiesadores de la columna");
            Press(page, "Atiesadores de la columna 1");
            Choose(List(page, "Espesor del atiesador de la columna"), "Personalizado…");
            Box(page, "Espesor del atiesador de la columna, personalizado").Text = "0.3";
            Assert.Equal((0.3, 0.5), (page.Column.Content.Stiffeners[0].Thickness, page.Column.Content.Stiffeners[1].Thickness));
            Box(page, "Altura de los atiesadores de la columna").Text = "lejos";
            Press(page, "Quitar: atiesadores de la columna");
            Assert.Equal(string.Empty, Box(page, "Altura de los atiesadores de la columna").Problem); // the other group is not to be corrected
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Espesor del atiesador de la columna, personalizado");
        }

        // ------------------------------------------------------------------ the pictures

        // Whatever the column has, what is drawn is on the sheet: no number that is not one, and nothing out of the whole.
        [Fact]
        public void EveryTabIsDrawnWhateverTheColumnHas()
        {
            StaTestRunner.Run(() =>
            {
                foreach (var section in SomeSections)
                    foreach (var rotation in new[] { 0, 90 })
                        foreach (var height in new[] { 240.0, 600 })
                            foreach (var isBare in new[] { false, true })
                            {
                                var content = Full(section, rotation);
                                if (isBare) content = content with { Base = null, Cap = null };
                                var parts = SteelColumnParts.Of(new SteelColumn { Height = height, Content = content }, Sections);
                                foreach (var tab in Enum.GetValues<SteelColumnPageTab>().Where(tab => tab != SteelColumnPageTab.Bom))
                                    for (var at = 0; at <= tab switch { SteelColumnPageTab.Gussets => content.Gussets.Count, SteelColumnPageTab.Arrivals => content.Arrivals.Count, SteelColumnPageTab.Stiffeners => content.Stiffeners.Count, SteelColumnPageTab.Holes => content.HoleGroups.Count, _ => 0 }; at++)
                                    {
                                        var pictures = SteelColumnPictures.Of(parts, tab, at); // the last one is of nothing: there is none
                                        Assert.NotEmpty(pictures);
                                        foreach (var picture in pictures)
                                        {
                                            var canvas = picture.Sheet.Done();
                                            var what = string.Join(", ", section, rotation, height.ToString(CultureInfo.InvariantCulture), isBare, tab, at, picture.Sheet.Name);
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

        // The measures of a gusset go at its side: at the left of the column when there is only one there.
        [Theory]
        [InlineData(SteelColumnPlace.First, true)]
        [InlineData(SteelColumnPlace.Second, false)]
        public void TheMeasuresOfAGussetAreAtItsSide(SteelColumnPlace place, bool isRight)
        {
            StaTestRunner.Run(() =>
            {
                var section = SteelColumnSection.Of(Start.Content, Sections);
                var parts = SteelColumnParts.Of(Start with { Content = Start.Content with { Gussets = new[] { SteelColumnEditing.GussetFor(section, Start.Content.Base, place) } } }, Sections);
                var canvas = SteelColumnPictures.Of(parts, SteelColumnPageTab.Gussets, 0).Single(picture => picture.Sheet.Name == "El cartabón, de lado").Sheet.Done();
                var text = canvas.Children.OfType<System.Windows.Controls.TextBlock>().Single(one => one.Text.StartsWith("a lo largo"));
                Assert.Equal(isRight, System.Windows.Controls.Canvas.GetLeft(text) + text.DesiredSize.Width / 2 > canvas.Width / 2);
            });
        }

        // Holes that do not fit in their plate are only a notice, or an error of the page: they are drawn where they go, and that is still on the sheet.
        [Fact]
        public void HolesOutOfTheirPlateStayOnTheSheet()
        {
            StaTestRunner.Run(() =>
            {
                var section = SteelColumnSection.Of(Start.Content, Sections);
                var seated = SteelColumnEditing.NewArrival(240, Sections);
                var column = Start with
                {
                    Content = Start.Content with
                    {
                        Base = Start.Content.Base with { AnchorsAcross = 4, EdgeX = -30 },
                        Cap = SteelColumnEditing.CapFor(section) is var cap ? cap with { Holes = cap.Holes with { Across = 4, SpacingX = 35 } } : null,
                        Arrivals = new[] { seated with { Seat = seated.Seat with { FromColumn = 25 } } },
                    },
                };
                var parts = SteelColumnParts.Of(column, Sections);
                foreach (var tab in new[] { SteelColumnPageTab.Base, SteelColumnPageTab.Top, SteelColumnPageTab.Arrivals })
                    foreach (var picture in SteelColumnPictures.Of(parts, tab, 0))
                    {
                        var canvas = picture.Sheet.Done();
                        foreach (var path in canvas.Children.OfType<System.Windows.Shapes.Path>())
                        {
                            var bounds = path.Data.Bounds;
                            Assert.True(bounds.Left > -1 && bounds.Top > -1 && bounds.Right < canvas.Width + 1 && bounds.Bottom < canvas.Height + 1, tab + ", " + picture.Sheet.Name + ": " + bounds);
                        }
                    }
            });
        }

        // D-66 and D-67: a column whose grout was left at zero, and a hole for it, before there was a mark for it.
        [Fact]
        public void TheGroutCanBeLeftOutAndTheTitleSaysWhatIsSeen()
        {
            var page = new Rig().Open();
            page.Tab = SteelColumnPageTab.Base;
            var hole = new SteelColumnGroutHole(2, 0, 8);
            page.ChangeContent(content => content with { Base = content.Base with { Grout = 0, GroutHole = hole } });
            Assert.False(Check(page, "Grout debajo de la placa").IsChecked);
            Assert.True(Check(page, "Barreno para el grout").IsChecked); // the hole is there: it is said, and it can be taken away
            Check(page, "Grout debajo de la placa").IsChecked = true;
            Assert.Equal((SteelColumnEditing.StartGrout, hole), (page.Column.Content.Base.Grout, page.Column.Content.Base.GroutHole));

            // Taken away, it stays remembered through another change, «Deshacer», another section and another way of standing; its hole goes in front of the section there is.
            SteelColumnBasePlate Plate() => page.Column.Content.Base!;
            Box(page, "Grueso del grout").Text = "3";
            Box(page, "Diámetro del barreno para el grout").Text = "2 1/2";
            Check(page, "Grout debajo de la placa").IsChecked = false;
            Box(page, "Ancho de la placa base").Text = "24";
            page.Undo();
            Assert.Equal((22.0, 0.0), (Plate().Width, Plate().Grout));
            Check(page, "Grout debajo de la placa").IsChecked = true;
            Assert.Equal((3.0, new SteelColumnGroutHole(2.5, 0, 8)), (Plate().Grout, Plate().GroutHole));
            Check(page, "Grout debajo de la placa").IsChecked = false;
            page.ChangeContent(content => SteelColumnEditing.WithSection(content, "AISC-W-W24X68", Sections));
            page.ChangeContent(content => SteelColumnEditing.WithPosition(content, 90, false, Sections));
            Check(page, "Grout debajo de la placa").IsChecked = true;
            var offered = SteelColumnEditing.GroutHoleFor(page.Parts.Section);
            Assert.NotEqual(8, offered.Z);
            Assert.Equal((3.0, offered with { Diameter = 2.5 }), (Plate().Grout, Plate().GroutHole));

            // Another column has nothing of it.
            Check(page, "Grout debajo de la placa").IsChecked = false;
            page.Reset();
            page.Tab = SteelColumnPageTab.Column;
            Assert.Contains(page.Blocks.OfType<MezzanineNote>().Select(one => one.Text.Text), note => note.Contains("el grout va aparte", StringComparison.Ordinal));
            page.ChangeContent(content => content with { Base = content.Base with { Grout = 0 } });
            Assert.DoesNotContain(page.Blocks.OfType<MezzanineNote>().Select(one => one.Text.Text), note => note.Contains("grout", StringComparison.Ordinal));
            page.Tab = SteelColumnPageTab.Base;
            Check(page, "Grout debajo de la placa").IsChecked = true;
            Assert.Equal((SteelColumnEditing.StartGrout, (SteelColumnGroutHole?)null), (Plate().Grout, Plate().GroutHole));

            StaTestRunner.Run(() =>
            {
                string Title() => SteelColumnPictures.Of(page.Parts, SteelColumnPageTab.Base, 0).SelectMany(picture => picture.Sheet.Texts).Single(text => text.StartsWith("Placa base, desde arriba", StringComparison.Ordinal));
                Assert.Equal("Placa base, desde arriba · 4 anclas de 1\", barreno Ø 1 7/8\"", Title());
                Check(page, "Dibujar las anclas").IsChecked = false;
                Assert.Equal("Placa base, desde arriba · 4 barrenos Ø 1 7/8\" para ancla de 1\"", Title());
            });
        }

        [Fact]
        public void ThePicturesSayTheMeasuresOfWhatTheyShow()
        {
            StaTestRunner.Run(() =>
            {
                var parts = SteelColumnParts.Of(SteelColumnEditing.Start(Sections) with
                {
                    Content = SteelColumnEditing.Start(Sections).Content with
                    {
                        Gussets = new[] { new SteelColumnGusset { Place = SteelColumnPlace.FirstAndSecond, Thickness = 0.5, Along = 4, Tall = 9, Clip = 0.75 } },
                        Cap = SteelColumnEditing.CapFor(SteelColumnSection.Of(SteelColumnEditing.Start(Sections).Content, Sections)),
                        Arrivals = new[] { SteelColumnEditing.WithBeam(new SteelColumnArrival { Face = SteelColumnFace.Right, At = 228 }, Haunched, Beam, Sections), SteelColumnEditing.NewArrival(240, Sections) with { Face = SteelColumnFace.Left } },
                        HoleGroups = new[] { SteelColumnEditing.NewHoleGroup(null) with { Gage = 4, At = 60 } },
                    },
                }, Sections);
                string[] Texts(SteelColumnPageTab tab, int at = 0) => SteelColumnPictures.Of(parts, tab, at).SelectMany(picture => picture.Sheet.Texts).ToArray();
                Assert.Subset(Texts(SteelColumnPageTab.Column).ToHashSet(), new HashSet<string> { "240\"", "20 ft", "Frontal", "Lateral derecha", "Planta", "1", "2" });
                Assert.Subset(Texts(SteelColumnPageTab.Base).ToHashSet(), new HashSet<string> { "ancho 22\"", "fondo 22\"", "17\"", "orilla 2 1/2\"", "placa 1 1/4\"", "grout 1 1/2\"" });
                Assert.Subset(Texts(SteelColumnPageTab.Gussets).ToHashSet(), new HashSet<string> { "a lo largo 4\"", "alto 9\"", "chaflán 3/4\"" });
                Assert.Subset(Texts(SteelColumnPageTab.Top).ToHashSet(), new HashSet<string> { "ancho 14\"", "fondo 14\"", "4\"", "3 1/2\"" });
                Assert.Subset(Texts(SteelColumnPageTab.Arrivals).ToHashSet(), new HashSet<string> { "arriba: 228\"", "placa 31\"", "gramil 5 1/2\"", "paso 3 1/2\"", "3\"" });
                Assert.Subset(Texts(SteelColumnPageTab.Arrivals, 1).ToHashSet(), new HashSet<string> { "asiento a 107.8\"", "6\"", "barreno a 2 1/2\"", "largo 8\"" });
                Assert.Subset(Texts(SteelColumnPageTab.Holes).ToHashSet(), new HashSet<string> { "cada 4\"", "el primero, a 60\" desde abajo" });
            });
        }

        // ------------------------------------------------------------------ AutoCAD

        [Fact]
        public void InsertHandsTheColumnAndItsViewsAndItBecomesTheOneOpened()
        {
            var rig = new Rig();
            var page = rig.Open();
            page.IsViewsOpen = true;
            page.Insert();
            var request = Assert.Single(rig.Door.Writes);
            Assert.Equal((Session, true, 3), (request.Session, request.IsNew, request.Insert.Count));
            Assert.Equal(page.Column, request.Column);
            Assert.Equal(SteelColumnDoorTexts.InsertWaiting, page.StatusText);
            Assert.True(rig.Window.IsWaitingForAutoCad);
            rig.Door.Start(request.RequestId);
            Assert.Equal(SteelColumnDoorTexts.InsertTaken, page.StatusText);
            Assert.False(rig.Window.CanStopWaiting);

            rig.Door.Written(new SteelColumnWritten(request.RequestId, true, false, "Se insertó.", "COL-9", request.Column with { Name = "Columna 3" }));
            Assert.Equal((true, "COL-9", "Columna 3", false), (page.IsEditing, page.OpenedRackId, page.NameText, page.IsDirty));
            Assert.Equal(("Se insertó.", false, "Del dibujo"), (page.StatusText, page.StatusFailed, page.StateText));
            Assert.Equal((false, false), (page.IsViewsOpen, page.CanInsert)); // no view is marked to be added
            Assert.True(page.CanUpdate);

            Box(page, "Alto de la columna").Text = "300";
            Assert.Equal("Del dibujo, con cambios sin escribir", page.StateText);
            page.UpdateDrawing();
            Assert.Equal(("COL-9", 300.0, false), (rig.Door.Writes[1].RackId, rig.Door.Writes[1].Column.Height, rig.Door.Writes[1].Inserts));

            // What is changed while it is written is still to write.
            Box(page, "Alto de la columna").Text = "305";
            rig.Door.Written(new SteelColumnWritten(rig.Door.Writes[1].RequestId, true, false, "Hecho.", "COL-9", rig.Door.Writes[1].Column));
            Assert.Equal((305.0, true), (page.Column.Height, page.IsDirty));
        }

        // The name the drawing gave is not a change of the page: undoing another one does not take it away.
        [Fact]
        public void UndoingAChangeKeepsWhatTheDrawingGave()
        {
            var rig = new Rig();
            var page = rig.Open();
            page.Tab = SteelColumnPageTab.Base;
            Box(page, "Ancho de la placa base").Text = "24";
            page.Insert();
            rig.Door.Written(new SteelColumnWritten(rig.Door.Writes[0].RequestId, true, false, "Se insertó.", "COL-9", rig.Door.Writes[0].Column with { Name = "Columna 3" }));
            page.Undo();
            Assert.Equal((22.0, "Columna 3", true), (page.Column.Content.Base.Width, page.NameText, page.IsDirty));

            page.StopEditing();
            Assert.Equal((false, string.Empty), (page.IsEditing, page.NameText)); // a copy is another column, with a name of its own
        }

        [Fact]
        public void OnlyTheAnswerOfItsRequestCountsAndARefusalIsSaid()
        {
            var rig = new Rig();
            var page = rig.Open();
            page.Insert();
            var id = rig.Door.Writes[0].RequestId;
            rig.Door.Written(new SteelColumnWritten(id + 5, true, false, "De otra.", "COL-9", page.Column));
            Assert.False(page.IsEditing);
            rig.Window.StopWaiting();
            Assert.Equal(new[] { id }, rig.Door.Abandoned);
            Assert.Equal(SteelColumnDoorTexts.WriteStopped, page.StatusText);
            rig.Door.Written(new SteelColumnWritten(id, true, false, "Tarde.", "COL-9", page.Column));
            Assert.False(page.IsEditing);

            rig.Door.Answer = RackCadClassicResult.Without(RackCadClassicStatus.Busy, "AutoCAD está ocupado.");
            page.Insert();
            Assert.True(page.StatusFailed);
            Assert.False(rig.Window.IsWaitingForAutoCad);
        }

        [Fact]
        public void WithoutADoorThePageDescribesTheColumnAndSaysItCannotWrite()
        {
            var page = new Rig(withDoor: false).Open();
            Assert.Equal((false, SteelColumnPageViewModel.NoDoorText), (page.CanInsert, page.InsertReason));
            Assert.False(page.CanSaveTemplate);
            page.Tab = SteelColumnPageTab.Bom;
            Assert.Contains(page.Blocks.OfType<MezzanineTable>().Single().Rows, row => row.Cells.OfType<MezzanineText>().Any(cell => cell.Text == "Perfil W12X65"));
        }

        [Fact]
        public void AColumnOfTheListOpensInThePage()
        {
            var rig = new Rig();
            rig.Window.OpenRack("COL-1");
            Assert.True(rig.Window.ShowSteelColumnOffer);
            var column = rig.OpenFirst(Start with { Height = 150 });
            Assert.Equal((true, "C-1", 150.0, false), (rig.Window.IsSteelColumnPage, rig.Page.OpenedName, rig.Page.Column.Height, rig.Page.IsDirty));
            Assert.Single(rig.Door.Reads); // the read brought the templates too

            // With changes to write, another one does not take its place.
            Box(rig.Page, "Alto de la columna").Text = "160";
            rig.Window.OpenRack("COL-2");
            rig.Window.EditSteelColumnHere();
            Assert.Single(rig.Door.Reads);
            Assert.Equal(SteelColumnDoorTexts.Unwritten("C-1"), rig.Window.ActionMessage);
            Assert.Equal(160, rig.Page.Column.Height);

            // And the very one only shows the page.
            rig.Window.OpenRack("COL-1");
            rig.Window.EditSteelColumnHere();
            Assert.Single(rig.Door.Reads);
            Assert.True(rig.Window.IsSteelColumnPage);
            rig.Page.StopEditing();
            Assert.Equal((false, 160.0, "C-1"), (rig.Page.IsEditing, rig.Page.Column.Height, column.Name));
        }

        [Fact]
        public void RackEditarOpensItInsideItsCommandAndSaysIt()
        {
            var rig = new Rig();
            rig.Door.DuringTheRead = request => rig.Door.Read(new SteelColumnRead(request.RequestId, request.RackId, true, "C-1", Start with { Name = "C-1" }, null, Array.Empty<SteelColumnTemplateEntry>()));
            var ask = rig.Door.Ask(RackCadShortcutTarget.SteelColumnRack, "COL-1");
            Assert.Equal("se abrió la columna «C-1».", ask.Said);
            Assert.Equal("COL-1", Assert.Single(rig.Door.Reads).RackId); // one read: the page did not ask for the templates before it
            Assert.True(rig.Page.IsEditing);

            rig.Door.DuringTheRead = request => rig.Door.Read(SteelColumnRead.Refused(request.RequestId, request.RackId, "C-2", "no se lee."));
            Assert.Equal("no se lee.", rig.Door.Ask(RackCadShortcutTarget.SteelColumnRack, "COL-2").Said);
            Assert.Equal("COL-1", rig.Page.OpenedRackId);
        }

        [Fact]
        public void TheWindowKnowsTheColumnHasChangesToWrite()
        {
            var rig = new Rig();
            rig.OpenFirst();
            Assert.Equal(string.Empty, rig.Window.UnwrittenWorkOf(Session) ?? string.Empty);
            Box(rig.Page, "Alto de la columna").Text = "160";
            Assert.Contains("C-1", rig.Window.UnwrittenWorkOf(Session));
            IRackBomPageHost bom = rig.Window;
            Assert.True(bom.HasUnwrittenDraft(Session, "COL-1"));
            Assert.Contains(bom.UnwrittenDraftsOf(Session), draft => draft.RackId == "COL-1");
            Assert.Null(bom.DraftBomProblem(Session, "COL-1"));
            rig.Page.Undo();
            Assert.False(bom.HasUnwrittenDraft(Session, "COL-1"));
        }

        [Fact]
        public void AnotherDrawingDoesNotTakeItAndHasItsOwnTemplates()
        {
            var rig = new Rig(templates: Entry("T1", "C-1", Start.Content));
            rig.Open();
            Assert.Single(rig.Page.Templates);
            rig.OpenFirst();
            rig.Present(8);
            Assert.Equal((false, SteelColumnDoorTexts.OtherDrawingOf("C-1")), (rig.Page.CanUpdate, rig.Page.UpdateTip));
            Assert.Equal(new long[] { 7, 7, 8 }, rig.Door.Reads.Select(read => read.Session.Value).ToArray()); // the templates of the new one, once
        }

        [Fact]
        public void ResetAndUndoBringBackTheOneOfTheDrawing()
        {
            var rig = new Rig();
            rig.OpenFirst(Start with { Height = 150 });
            rig.Page.Reset();
            Assert.Equal((false, 240.0), (rig.Page.IsEditing, rig.Page.Column.Height));
            rig.Page.Undo();
            Assert.Equal((true, 150.0, false), (rig.Page.IsEditing, rig.Page.Column.Height, rig.Page.IsDirty));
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
            rig.Door.Read(new SteelColumnRead(rig.Door.Reads.Last().RequestId, null, false, null, null, null, new[] { Entry("T1", "C-1", Start.Content) }));
            Assert.Single(page.Templates);
            var after = rig.Door.Reads.Count;
            rig.Window.Refresh();
            Assert.Equal(after, rig.Door.Reads.Count);

            // Nor when it could not read them: that drawing is asked once.
            var other = new Rig();
            other.Door.DuringTheRead = request => other.Door.Read(RackCad.Application.VentanaRackCad.SteelColumnRead.Refused(request.RequestId, null, null, "No se pudo leer el dibujo."));
            other.Open();
            after = other.Door.Reads.Count;
            other.Window.Refresh();
            Assert.Equal(after, other.Door.Reads.Count);
        }

        // «Plantillas de dibujo» has the columns of the drawing too: what the page writes is a change for it.
        [Fact]
        public void WhatThePageWritesIsSaidInThePageOfTheTemplates()
        {
            var rig = new Rig();
            rig.Window.ShowPage(RackCadWindowPage.Plantillas);
            var templates = rig.Window.TemplatesPage;
            Assert.Equal((true, false), (templates!.IsLoaded, templates.ShowReadButton));
            rig.Open().Insert();
            rig.Door.Written(new SteelColumnWritten(rig.Door.Writes[0].RequestId, true, false, "Se insertó.", "COL-9", rig.Door.Writes[0].Column, Array.Empty<SteelColumnTemplateEntry>()));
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
            Assert.Equal("COL-1", rig.Door.Reads[1].RackId); // the column has nothing to write: it is read too
            rig.Door.Read(new SteelColumnRead(rig.Door.Reads[1].RequestId, "COL-1", true, "C-1", Start with { Name = "C-1", Height = 99 }, null, Array.Empty<SteelColumnTemplateEntry>()));
            Assert.Equal((99.0, false, 0), (rig.Page.Column.Height, rig.Page.IsStale, rig.Page.Templates.Count));

            // With changes to write, only the templates are; and showing the page is enough.
            Box(rig.Page, "Alto de la columna").Text = "120";
            rig.Page.DrawingChanged(Session);
            rig.Window.ShowPage(RackCadWindowPage.Bom);
            rig.Window.ShowPage(RackCadWindowPage.Columna);
            Assert.Null(rig.Door.Reads.Last().RackId);
            Assert.Equal(120.0, rig.Page.Column.Height);

            // The column was not read, and what the page shows of it may not be what the drawing has: it goes on saying it, until the changes are written or undone.
            Assert.Equal((true, false), (rig.Page.IsStale, rig.Page.CanReread));
            Assert.Contains("«Actualizar» la escribe como se ve aquí", rig.Page.StaleText);
            rig.Page.Undo();
            Assert.Equal((true, true), (rig.Page.IsStale, rig.Page.CanReread));

            // The templates come with the page «Plantillas de dibujo» too: the column is as old as it was.
            rig.Page.TemplatesRead(Array.Empty<SteelColumnTemplateEntry>(), Session, Array.Empty<SteelBeamTemplate>());
            Assert.True(rig.Page.IsStale);
            rig.Page.StopEditing();
            Assert.False(rig.Page.IsStale);

            // So is one that comes back with «Deshacer», when the drawing changed while another one was in its place.
            var back = new Rig();
            back.OpenFirst();
            back.Page.Reset();
            back.Page.DrawingChanged(Session);
            back.Page.TemplatesRead(Array.Empty<SteelColumnTemplateEntry>(), Session, Array.Empty<SteelBeamTemplate>());
            Assert.False(back.Page.IsStale);
            back.Page.Undo();
            Assert.Equal((true, true), (back.Page.IsEditing, back.Page.IsStale));

            // What is changed while it is read again is not lost: the column read does not take its place, which is said.
            told.Page.Reread();
            Box(told.Page, "Alto de la columna").Text = "150";
            told.Door.Read(new SteelColumnRead(told.Door.Reads.Last().RequestId, "COL-1", true, "C-1", Start with { Name = "C-1", Height = 99 }, null, Array.Empty<SteelColumnTemplateEntry>()));
            Assert.Equal((150.0, SteelColumnDoorTexts.ChangedWhileReading, true), (told.Page.Column.Height, told.Page.StatusText, told.Page.IsStale));

            // A template that went tells the same.
            var other = new Rig(templates: Entry("T1", "C-1", Start.Content));
            Choose(other.Open().TemplateList, "C-1");
            other.Page.Ask(SteelColumnTemplateQuestion.Delete);
            other.Page.ConfirmTemplate();
            other.Door.Written(SteelColumnDoorTexts.Refused(other.Door.Writes[0], SteelColumnDoorTexts.TemplateGone));
            Assert.Equal((true, true), (other.Page.StatusFailed, other.Page.IsStale));
        }

        // Reading again the column that is there does not take away what «Deshacer» has of another one, nor takes the user back to the page.
        [Fact]
        public void ReadingAgainKeepsTheColumnsOfBefore()
        {
            var rig = new Rig();
            var page = rig.Open();
            Box(page, "Alto de la columna").Text = "77"; // a column that is nowhere else
            page.Reset();
            page.Insert();
            var written = rig.Door.Writes[0].Column with { Name = "Columna 1" };
            rig.Door.Written(new SteelColumnWritten(rig.Door.Writes[0].RequestId, true, false, "Se insertó.", "COL-9", written, Array.Empty<SteelColumnTemplateEntry>()));

            void ReadAgain(SteelColumn column)
            {
                page.DrawingChanged(Session);
                rig.Window.ShowPage(RackCadWindowPage.Bom);
                rig.Window.ShowPage(RackCadWindowPage.Columna);
                Assert.Equal("COL-9", rig.Door.Reads.Last().RackId);
                rig.Window.ShowPage(RackCadWindowPage.Biblioteca);
                rig.Door.Read(new SteelColumnRead(rig.Door.Reads.Last().RequestId, "COL-9", true, column.Name, column, null, Array.Empty<SteelColumnTemplateEntry>()));
                Assert.False(rig.Window.IsSteelColumnPage); // the user is somewhere else by now
                Assert.Equal((column.Height, false, false), (page.Column.Height, page.IsDirty, page.IsStale));
            }

            ReadAgain(written);
            ReadAgain(written with { Height = 99 }); // the drawing has another one
            page.Undo();
            Assert.Equal((77.0, false, string.Empty), (page.Column.Height, page.IsEditing, page.NameText)); // the name was for the other one
        }

        [Fact]
        public void ACopyDoesNotTakeTheNameBackWithUndo()
        {
            var rig = new Rig();
            rig.OpenFirst();
            Box(rig.Page, "Alto de la columna").Text = "160";
            rig.Page.StopEditing();
            rig.Page.Undo();
            Assert.Equal((string.Empty, 240.0), (rig.Page.NameText, rig.Page.Column.Height));
        }

        // A drawing and its copy have the same templates: what is written in one is not in the other.
        [Fact]
        public void ATemplateOfAnotherDrawingDoesNotReachTheColumnsOfThisOne()
        {
            var entry = Entry("T1", "C-1", Start.Content, "COL-1");
            var rig = new Rig(templates: entry);
            rig.OpenFirst(SteelColumnTemplates.Follow(Start, entry.Template), entry);
            var page = rig.Page;
            page.Reset();
            rig.Present(8);
            Choose(page.TemplateList, "C-1");
            page.Tab = SteelColumnPageTab.Base;
            Box(page, "Ancho de la placa base").Text = "9";
            page.UpdateTemplate();
            var saved = rig.Door.Writes[0].Template;
            rig.Door.Written(new SteelColumnWritten(rig.Door.Writes[0].RequestId, true, false, "Hecho.", Templates: new[] { Entry("T1", "C-1", saved.Content, "COL-1") }));
            while (!page.IsEditing) page.Undo();
            Assert.Equal(22.0, page.Column.Content.Base.Width);
        }

        // The search of the list goes with the column it was made for.
        [Fact]
        public void TheListShowsTheSectionOfTheColumnThatOpens()
        {
            var rig = new Rig();
            rig.Open().SectionFilter = "w21";
            Assert.Null(rig.Page.Section);
            rig.OpenFirst();
            Assert.Equal("W12X65", rig.Page.Section?.Designation);
        }

        // The question is about the template it names, whatever is undone while it is open.
        [Fact]
        public void TheTemplateThatIsDeletedIsTheOneThatWasAsked()
        {
            var rig = new Rig(templates: new[] { Entry("T1", "C-1", Start.Content), Entry("T2", "C-2", Start.Content with { Cap = SteelColumnEditing.CapFor(null) }) });
            var page = rig.Open();
            Choose(page.TemplateList, "C-2");
            Choose(page.TemplateList, "C-1");
            page.Ask(SteelColumnTemplateQuestion.Delete);
            Assert.Contains("«C-1»", page.QuestionText);
            page.Undo();
            Assert.False(page.IsAsking);
            page.ConfirmTemplate();
            Assert.Empty(rig.Door.Writes);
        }

        // What a write did to the columns of the drawing is done to the ones «Deshacer» brings back.
        [Fact]
        public void UndoDoesNotBringBackWhatTheDrawingNoLongerHas()
        {
            var template = new SteelColumnTemplate("T1", "C-1", Start.Content);
            var rig = new Rig();
            rig.OpenFirst(SteelColumnTemplates.Follow(Start, template), Entry("T1", "C-1", Start.Content, "COL-1"));
            var page = rig.Page;
            page.Reset();
            Choose(page.TemplateList, "C-1");
            page.Tab = SteelColumnPageTab.Base;
            Box(page, "Ancho de la placa base").Text = "9";
            Assert.Equal("Actualizar plantilla y su columna", page.UpdateTemplateText); // the one of the page is not in the drawing
            page.UpdateTemplate();
            var saved = rig.Door.Writes[0].Template;
            rig.Door.Written(new SteelColumnWritten(rig.Door.Writes[0].RequestId, true, false, "Hecho.", Templates: new[] { Entry("T1", "C-1", saved.Content, "COL-1") }));
            while (page.CanUndo && !page.IsEditing) page.Undo();
            Assert.Equal((true, 9.0, false, false), (page.IsEditing, page.Column.Content.Base.Width, page.IsDirty, page.IsOffTemplate)); // it was redrawn with the template

            page.Reset();
            Choose(page.TemplateList, "C-1");
            page.Ask(SteelColumnTemplateQuestion.Delete);
            page.ConfirmTemplate();
            rig.Door.Written(new SteelColumnWritten(rig.Door.Writes[1].RequestId, true, false, "Hecho.", Templates: Array.Empty<SteelColumnTemplateEntry>()));
            while (page.CanUndo) page.Undo();
            Assert.Equal((true, null, false), (page.IsEditing, page.Column.TemplateId, page.IsDirty));
        }

        [Fact]
        public void ATemplateIsSavedAndTheColumnFollowsIt()
        {
            var rig = new Rig();
            var page = rig.Open();
            Assert.Equal((true, false), (page.CanSaveTemplate, page.CanChangeTemplate));
            page.Ask(SteelColumnTemplateQuestion.Save);
            Assert.Equal((true, "C-1", true), (page.IsAskingName, page.QuestionName, page.CanConfirmTemplate));
            page.QuestionName = " Poste norte ";
            page.ConfirmTemplate();
            var request = Assert.Single(rig.Door.Writes);
            Assert.Equal((SteelColumnTemplateAction.Save, "Poste norte", true, false), (request.TemplateAction, request.Template.Name, request.Column == null, request.Inserts));
            Assert.Equal(page.Column.Content, request.Template.Content);
            rig.Door.Written(new SteelColumnWritten(request.RequestId, true, false, "Se guardó.", Templates: new[] { Entry(request.Template.Id, "Poste norte", request.Template.Content) }));
            Assert.Equal((request.Template.Id, "Poste norte"), (page.Column.TemplateId, page.Column.TemplateName));
            Assert.Equal("Poste norte", page.TemplateList.Selected.Label);
            Assert.StartsWith("Igual que «Poste norte»", page.TemplateStateText);
            Assert.True(page.CanChangeTemplate);
            Assert.Equal((false, false), (page.IsEditing, page.IsDirty)); // it is still a column that is not in the drawing, and there is nothing of it to lose
        }

        [Fact]
        public void ATemplateGivesItsContentAndNotTheHeight()
        {
            var other = Start.Content with { Cap = SteelColumnEditing.CapFor(null), Base = null };
            var rig = new Rig(templates: new[] { Entry("T1", "C-1", Start.Content, "COL-1", "COL-2"), Entry("T2", "C-2", other) });
            var page = rig.Open();
            Assert.Equal(new[] { "Ninguna", "C-1", "C-2" }, page.TemplateList.Options.Select(option => option.Label).ToArray());
            Box(page, "Alto de la columna").Text = "300";
            Choose(page.TemplateList, "C-2");
            Assert.Equal((other, 300.0, "T2"), (page.Column.Content, page.Column.Height, page.Column.TemplateId));

            // Changed, it says it and offers both ways out.
            Choose(page.TemplateList, "C-1");
            page.Tab = SteelColumnPageTab.Base;
            Box(page, "Ancho de la placa base").Text = "9";
            Assert.True(page.IsOffTemplate);
            Assert.Equal("Actualizar plantilla y sus 2 columnas", page.UpdateTemplateText);
            page.BackToTemplate();
            Assert.Equal((false, Start.Content), (page.IsOffTemplate, page.Column.Content));

            Box(page, "Ancho de la placa base").Text = "9";
            page.UpdateTemplate();
            var request = Assert.Single(rig.Door.Writes);
            Assert.Equal((SteelColumnTemplateAction.Save, "T1", 9.0), (request.TemplateAction, request.Template.Id, request.Template.Content.Base.Width));

            // Let go, it stays as it is.
            rig.Door.Written(new SteelColumnWritten(request.RequestId, true, false, "Hecho.", Templates: new[] { Entry("T1", "C-1", request.Template.Content, "COL-1", "COL-2") }));
            page.Tab = SteelColumnPageTab.Base;
            Box(page, "Grueso del grout").Text = "3";
            Check(page, "Grout debajo de la placa").IsChecked = false;
            Choose(page.TemplateList, "Ninguna");
            Assert.Equal((null, 9.0), (page.Column.TemplateId, page.Column.Content.Base.Width));
            Check(page, "Grout debajo de la placa").IsChecked = true;
            Assert.Equal(3, page.Column.Content.Base.Grout); // the column is the same, and so is what it had
        }

        // The column opened goes with the template it changes, and it is counted apart from the others.
        [Fact]
        public void TheColumnOpenedIsWrittenWithItsTemplate()
        {
            var column = SteelColumnTemplates.Follow(Start, new SteelColumnTemplate("T1", "C-1", Start.Content));
            var rig = new Rig();
            rig.OpenFirst(column, Entry("T1", "C-1", Start.Content, "COL-1", "COL-2"));
            var page = rig.Page;
            page.Tab = SteelColumnPageTab.Base;
            Box(page, "Ancho de la placa base").Text = "9";
            Assert.Equal("Actualizar plantilla y su otra columna", page.UpdateTemplateText);
            page.UpdateTemplate();
            Assert.Equal(("COL-1", 9.0), (rig.Door.Writes[0].RackId, rig.Door.Writes[0].Column.Content.Base.Width));
            rig.Door.Written(new SteelColumnWritten(rig.Door.Writes[0].RequestId, true, false, "Hecho.", "COL-1", rig.Door.Writes[0].Column, new[] { Entry("T1", "C-1", rig.Door.Writes[0].Template.Content, "COL-1", "COL-2") }));
            Assert.Equal((false, false), (page.IsDirty, page.IsOffTemplate));
        }

        [Fact]
        public void ATemplateIsRenamedAndDeletedAndTheColumnStaysAsItIs()
        {
            var rig = new Rig(templates: new[] { Entry("T1", "C-1", Start.Content), Entry("T2", "C-2", Start.Content with { Cap = SteelColumnEditing.CapFor(null) }) });
            var page = rig.Open();
            Choose(page.TemplateList, "C-1");
            page.Ask(SteelColumnTemplateQuestion.Rename);
            page.QuestionName = "c-2";
            Assert.Equal((false, true), (page.CanConfirmTemplate, page.QuestionProblem.Length > 0)); // another one has it
            page.QuestionName = "Poste";
            page.ConfirmTemplate();
            Assert.Equal((SteelColumnTemplateAction.Rename, "Poste"), (rig.Door.Writes[0].TemplateAction, rig.Door.Writes[0].Template.Name));
            rig.Door.Written(new SteelColumnWritten(rig.Door.Writes[0].RequestId, true, false, "Hecho.", Templates: new[] { Entry("T1", "Poste", Start.Content) }));
            Assert.Equal("Poste", page.Column.TemplateName);

            page.Ask(SteelColumnTemplateQuestion.Delete);
            Assert.Contains("No la usa ninguna columna", page.QuestionText);
            page.ConfirmTemplate();
            Assert.Equal(SteelColumnTemplateAction.Delete, rig.Door.Writes[1].TemplateAction);
            rig.Door.Written(new SteelColumnWritten(rig.Door.Writes[1].RequestId, true, false, "Hecho.", Templates: Array.Empty<SteelColumnTemplateEntry>()));
            Assert.Equal((null, Start.Content), (page.Column.TemplateId, page.Column.Content));
            Assert.Equal("Esta columna no sigue ninguna plantilla.", page.TemplateStateText);
        }

        // ------------------------------------------------------------------ the library

        [Fact]
        public void TheColumnGoesToTheLibraryAndComesBackAsANewOne()
        {
            var folder = Directory.CreateTempSubdirectory("rackcad-columna-").FullName;
            try
            {
                var rig = new Rig(library: folder);
                var page = rig.Open();
                Box(page, "Alto de la columna").Text = "123.5";
                page.SaveToLibrary();
                Assert.True(rig.Window.IsBibliotecaPage);
                rig.Window.Library.SaveName = "Poste corta";
                rig.Window.Library.Save();
                var row = Assert.Single(rig.Window.Library.Rows);
                Assert.Equal(("Poste corta", "Columna"), (row.Name, row.KindLabel));

                // Another window opens it; one with changes does not lose them.
                var other = new Rig(library: folder);
                other.Door.DuringTheRead = null; // the templates are answered later, as AutoCAD does
                other.Window.ShowPage(RackCadWindowPage.Biblioteca);
                other.Window.Library.Select(other.Window.Library.Rows[0]);
                Assert.True(other.Window.Library.SelectionOpensHere);
                other.Window.Library.OpenSelected();
                Assert.Equal((true, 123.5, "Poste corta", false), (other.Window.IsSteelColumnPage, other.Page.Column.Height, other.Page.NameText, other.Page.IsEditing));
                Box(other.Page, "Alto de la columna").Text = "90";
                other.Window.ShowPage(RackCadWindowPage.Biblioteca);
                other.Window.Library.OpenSelected();
                Assert.Equal(90, other.Page.Column.Height);
                Assert.True(other.Window.ActionFailed);

                // What is saved is the column that asked for it: with another one in the page, nothing is.
                rig.Window.ShowPage(RackCadWindowPage.Columna);
                page.SaveToLibrary();
                page.Reset();
                rig.Window.Library.SaveName = "Otra";
                rig.Window.Library.Save();
                Assert.Single(rig.Window.Library.Rows);
                Assert.Contains("ya tiene otra columna", rig.Window.ActionMessage);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        // The column that waits to be saved was read again from the drawing: it is the same one, as it is there now.
        [Fact]
        public void AColumnReadAgainIsStillTheOneThatIsSaved()
        {
            var folder = Directory.CreateTempSubdirectory("rackcad-columna-").FullName;
            try
            {
                var rig = new Rig(library: folder);
                rig.OpenFirst();
                rig.Page.SaveToLibrary();
                rig.Page.DrawingChanged(Session);
                rig.Page.Reread();
                rig.Door.Read(new SteelColumnRead(rig.Door.Reads.Last().RequestId, "COL-1", true, "C-1", Start with { Name = "C-1", Height = 99 }, null, Array.Empty<SteelColumnTemplateEntry>()));
                rig.Window.Library.Save();
                Assert.Equal(99, new RackProjectStore().Load(Path.Combine(folder, rig.Window.Library.Rows.Single().FileName)).SteelColumn.Height);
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

        private static SteelColumnPageView ShownIn(Rig rig, out RackCadWindowView window)
        {
            window = new RackCadWindowView(rig.Window);
            rig.Open();
            var page = Assert.IsType<SteelColumnPageView>(window.SteelColumnPage.Content);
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
                Assert.Equal(Visibility.Visible, window.SteelColumnPage.Visibility);
                rig.Page.Tab = SteelColumnPageTab.Holes;
                Press(rig.Page, "Agregar: troqueles de la columna");
                foreach (var tab in Enum.GetValues<SteelColumnPageTab>())
                {
                    Click(Descendants<Button>(page.SteelColumnTabs).Single(button => ((MezzanineButton)button.DataContext).Name == rig.Page.Tabs.Buttons[(int)tab].Name));
                    Assert.Equal(tab, rig.Page.Tab);
                    page.Show();
                    Lay(window);

                    // Every box, list and mark of the tab is on the screen with its name, and its pictures are drawn.
                    var names = Descendants<Control>(page).Select(AutomationProperties.GetName).ToHashSet(StringComparer.Ordinal);
                    Assert.All(Cells(rig.Page).Where(cell => cell.Name.Length > 0), cell => Assert.Contains(cell.Name, names));
                    Assert.Equal(tab == SteelColumnPageTab.Bom, page.Pictures.Count == 0);
                    Assert.Equal(tab == SteelColumnPageTab.Column, page.SteelColumnSectionPanel.Visibility == Visibility.Visible);
                    if (tab == SteelColumnPageTab.Column) Assert.NotNull(page.SteelColumnSections.ItemContainerGenerator.ContainerFromItem(rig.Page.Section)); // the section of the column is on the screen, not somewhere in the list
                }

                Assert.False(page.SteelColumnUpdateButton.IsEnabled);
                Assert.Equal(Visibility.Collapsed, page.SteelColumnViewsPanel.Visibility);
                Click(page.SteelColumnViewsButton);
                Assert.Equal(Visibility.Visible, page.SteelColumnViewsPanel.Visibility);
                Click(page.SteelColumnInsertButton);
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
                rig.Page.Tab = SteelColumnPageTab.Base;
                page.Show();
                Lay(window);
                ComboBox Combo(string name) => Descendants<ComboBox>(page).Single(box => AutomationProperties.GetName(box) == name);
                var combo = Combo("Lo que lleva abajo la columna");
                combo.IsDropDownOpen = true;
                combo.SelectedIndex = 1;
                Assert.Null(rig.Page.Column.Content.Base);
                Assert.Contains(combo, Descendants<ComboBox>(page)); // still there until the gesture ends
                combo.IsDropDownOpen = false;
                page.Show();
                Lay(window);
                Assert.NotSame(combo, Combo("Lo que lleva abajo la columna"));
                Assert.Equal(1, Combo("Lo que lleva abajo la columna").SelectedIndex);

                // A template the drawing does not have goes from the list when the column lets it go.
                rig.Page.Undo();
                rig.OpenFirst(SteelColumnTemplates.Follow(Start, new SteelColumnTemplate("T9", "De otro dibujo", Start.Content)));
                page.Show();
                Lay(window);
                var templates = Combo("Plantilla de la columna");
                Assert.Equal(new[] { "Ninguna", "De otro dibujo" }, templates.Items.Cast<MezzanineOption>().Select(option => option.Label).ToArray());
                templates.IsDropDownOpen = true;
                templates.SelectedIndex = 0;
                templates.IsDropDownOpen = false;
                Assert.Null(rig.Page.Column.TemplateId);
                page.Show();
                Lay(window);
                Assert.Single(Combo("Plantilla de la columna").Items);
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
                rig.Window.OpenRack("COL-1");
                Lay(window);
                Assert.Equal(Visibility.Visible, window.SteelColumnOfferPanel.Visibility);
                Click(Descendants<Button>(window.SteelColumnOfferPanel).Single(button => button.Name == "EditSteelColumnHereButton"));
                Assert.Equal("COL-1", Assert.Single(rig.Door.Reads).RackId);
            });
        }
    }
}
