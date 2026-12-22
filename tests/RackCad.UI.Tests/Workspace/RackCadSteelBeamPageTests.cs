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
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-88 (ADR-0085): «Nuevo › Viga» of the RackCad window: the page describes a loose beam with its tabs and its pictures; what it asks AutoCAD is ONE request of the window; a beam
    /// of the drawing opens in it with «Editar aquí» or RACKEDITAR; and the templates of the drawing are taken and written from it.
    /// </summary>
    public class RackCadSteelBeamPageTests
    {
        private static readonly SessionId Session = new(7);

        private sealed class BeamDoor : IRackCadSteelBeamDoorPort, IRackCadTemplatesDoorPort, IRackCadShortcutPort
        {
            public List<RackDoorRequest> Reads { get; } = new();

            public List<SteelBeamWriteRequest> Writes { get; } = new();

            public List<long> Abandoned { get; } = new();

            public RackCadClassicResult Answer { get; set; } = RackCadClassicResult.Started();

            /// <summary>What AutoCAD does during the call: RACKEDITAR runs the read inside its command.</summary>
            public Action<RackDoorRequest>? DuringTheRead { get; set; }

            public event Action<RackDesignRead>? DesignRead { add { } remove { } }

            public event Action<RackDesignWritten>? DesignWritten { add { } remove { } }

            public event Action<long>? RequestStarted;

            public event Action<SteelBeamRead>? SteelBeamRead;

            public event Action<SteelBeamWritten>? SteelBeamWritten;

            public event Action<RackCadShortcutAsk>? ShortcutAsked;

            public event Action<RackCadShortcutAsk>? ShortcutDone;

            public RackCadClassicResult RequestDesign(RackDoorRequest request) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestSteelBeam(RackDoorRequest request)
            {
                Reads.Add(request);
                DuringTheRead?.Invoke(request);
                return Answer;
            }

            public RackCadClassicResult RequestSteelBeamWrite(SteelBeamWriteRequest request)
            {
                Writes.Add(request);
                return Answer;
            }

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

            public void Read(SteelBeamRead read) => SteelBeamRead?.Invoke(read);

            public void Written(SteelBeamWritten answer) => SteelBeamWritten?.Invoke(answer);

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
            public Rig(bool withDoor = true, string library = "", params SteelBeamTemplateEntry[] templates)
            {
                Host = new WorkspacePortDouble { Snapshot = WorkspacePanelFixtures.Ready(session: 7) };
                var summary = new WorkspaceBrowserSummaryPortDouble
                {
                    ListResponder = (_, _) => BrowserRackList.Ready(new[]
                    {
                        new BrowserRackListEntry("DIN-1", "Dinámico sur", "dynamic", new[] { "lateral" }),
                        new BrowserRackListEntry("VIG-1", "V-1", "viga", new[] { "viga-frontal" }),
                        new BrowserRackListEntry("VIG-2", "V-2", "viga", new[] { "viga-frontal" }),
                    }),
                };
                Panel = new WorkspacePanelViewModel(Host, _ => { }, new WorkspaceNavigationPortDouble(), summary, new WorkspacePilotEditPortDouble());
                Door.DuringTheRead = request =>
                {
                    if (request.RackId == null) Door.Read(new SteelBeamRead(request.RequestId, null, false, null, null, null, templates));
                };
                Window = new RackCadWindowViewModel(Panel, Classic, new SettingsDouble { DesignLibraryPath = library }, withDoor ? Door : null, UiSupport.LoadCatalogSafe);
                Window.StructuralSectionCatalogLoader = () => Sections;
                Window.Refresh();
            }

            public WorkspacePortDouble Host { get; }

            public WorkspacePanelViewModel Panel { get; }

            public BeamDoor Door { get; } = new();

            public ClassicDouble Classic { get; } = new();

            public RackCadWindowViewModel Window { get; }

            public SteelBeamPageViewModel Page => Window.SteelBeam;

            public RackCadNewSystemCard Card => Window.NewSystems.Single(card => card.Action == RackCadClassicAction.SteelBeam);

            /// <summary>The page, shown from its card.</summary>
            public SteelBeamPageViewModel Open()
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

            /// <summary>«Editar aquí» of VIG-1, answered.</summary>
            public SteelBeam OpenFirst(SteelBeam? beam = null, params SteelBeamTemplateEntry[] templates)
            {
                beam = (beam ?? Start) with { Name = "V-1" };
                Window.OpenRack("VIG-1");
                Window.EditSteelBeamHere();
                Door.Read(new SteelBeamRead(Door.Reads.Last().RequestId, "VIG-1", true, beam.Name, beam, null, templates));
                return beam;
            }
        }

        private static SteelBeam Start => SteelBeamEditing.Start(Sections);

        private static SteelBeamTemplateEntry Entry(string id, string name, SteelBeamContent content, params string[] beams) =>
            new(new SteelBeamTemplate(id, name, content), beams.Select(beam => new SteelBeamOfDrawing(beam, beam, Start with { TemplateId = id })).ToArray());

        private static IEnumerable<MezzanineCell> Cells(SteelBeamPageViewModel page) =>
            page.Blocks.SelectMany(block => block.Cells).SelectMany(cell => cell is MezzanineButtons buttons ? (IEnumerable<MezzanineCell>)buttons.Buttons : new[] { cell });

        private static SteelBeamMeasure Box(SteelBeamPageViewModel page, string name) => Cells(page).OfType<SteelBeamMeasure>().Single(cell => cell.Name == name);

        private static MezzanineList List(SteelBeamPageViewModel page, string name) => Cells(page).OfType<MezzanineList>().Single(cell => cell.Name == name);

        private static MezzanineCheck Check(SteelBeamPageViewModel page, string name) => Cells(page).OfType<MezzanineCheck>().Single(cell => cell.Name == name);

        private static void Press(SteelBeamPageViewModel page, string name) => Cells(page).OfType<MezzanineButton>().Single(cell => cell.Name == name).Press();

        private static void Choose(MezzanineList list, string label) => list.Selected = list.Options.Single(option => option.Label == label);

        // ------------------------------------------------------------------ the page

        [Fact]
        public void TheCardTheCommandAndTheHelpOpenThePageAndNothingClassicRuns()
        {
            var rig = new Rig();
            Assert.Equal("Viga", rig.Card.Title);
            rig.Open();
            Assert.True(rig.Window.IsSteelBeamPage);
            Assert.Equal(new[] { RackCadWindowPage.Nuevo }, rig.Window.Sections.Where(section => section.IsActive).Select(section => section.Page).ToArray());
            Assert.Empty(rig.Classic.Runs);

            rig.Page.GoHome();
            Assert.True(rig.Window.IsNuevoPage);

            var ask = rig.Door.Ask(RackCadShortcutTarget.SteelBeam, null);
            Assert.True(ask.Taken);
            Assert.True(rig.Window.IsSteelBeamPage);
            Assert.Equal("RackCad: «Nuevo» › «Viga» en la ventana RackCad.", RackCadShortcutRules.CommandLineText(ask));

            rig.Window.ShowPage(RackCadWindowPage.Bom);
            rig.Window.Help.GoTo(RackCadHelpViewModel.AllRows.Single(row => row.Command == "RACKVIGA"));
            Assert.True(rig.Window.IsSteelBeamPage);
        }

        [Fact]
        public void ThePageStartsWithABeamThatCanBeDrawn()
        {
            var page = new Rig().Open();
            Assert.Equal(SteelBeamEditing.StartSection, page.Beam.Content.SectionId);
            Assert.Equal((false, false, false, "Sin insertar"), (page.HasErrors, page.IsDirty, page.IsEditing, page.StateText));
            Assert.Equal((true, string.Empty), (page.CanInsert, page.InsertReason));
            Assert.Equal((false, SteelBeamPageViewModel.NotInsertedText), (page.CanUpdate, page.UpdateTip));
            Assert.Equal(new[] { "Viga", "Extremos", "Despatinado", "Atiesadores", "Cartabones", "Troqueles", "BOM" }, page.Tabs.Buttons.Select(tab => tab.Text).ToArray());
            Assert.Equal(new[] { SteelBeamViewKind.Frontal, SteelBeamViewKind.Planta, SteelBeamViewKind.LateralLeft }, page.ChosenViews.ToArray());
        }

        // Fail closed: without the catalog there is no beam to describe, and the page says it.
        [Fact]
        public void WithoutTheCatalogThePageSaysItAndAsksNothing()
        {
            var rig = new Rig();
            rig.Window.StructuralSectionCatalogLoader = () => throw new IOException("dañado");
            var page = rig.Open();
            Assert.False(page.HasBeam);
            Assert.True(page.HasCatalogNotice);
            Assert.False(page.CanInsert);
            Assert.Empty(rig.Door.Reads);

            rig.Window.StructuralSectionCatalogLoader = () => Sections;
            page.Shown();
            Assert.Equal((true, false), (page.HasBeam, page.HasCatalogNotice));
        }

        private static readonly string[] SomeSections =
        {
            "AISC-W-W21X44", "AISC-W-W8X10", "AISC-HSS-RECT-HSS8X4X_250", "AISC-C-C10X15_3", "AISC-L-L6X4X1_2",
        };

        // Everything a tab shows reads, whatever the beam has, and every name is said once: a screen reader and a test find one thing.
        [Fact]
        public void EveryTabShowsItsPartsAndNoNameRepeats()
        {
            foreach (var section in SomeSections)
                foreach (var kind in Enum.GetValues<SteelBeamEndKind>())
                {
                    var page = new Rig().Open();
                    page.ChangeContent(content => SteelBeamEditing.WithSection(content, section, Sections));
                    page.Tab = SteelBeamTab.Ends;
                    if (List(page, "Lo que lleva el extremo").Options.FirstOrDefault(option => option.Value.Equals(kind)) is not { } option) continue;
                    List(page, "Lo que lleva el extremo").Selected = option;
                    foreach (var (tab, add) in new[] { (SteelBeamTab.Stiffeners, "Agregar: atiesadores"), (SteelBeamTab.Gussets, "Agregar: cartabones"), (SteelBeamTab.Holes, "Agregar: troqueles") })
                    {
                        page.Tab = tab;
                        if (Cells(page).Any(cell => cell.Name == add)) Press(page, add);
                    }

                    foreach (var tab in Enum.GetValues<SteelBeamTab>())
                    {
                        page.Tab = tab;
                        var names = Cells(page).Select(cell => cell.Name).Where(name => name.Length > 0).ToList();
                        Assert.Equal(names.Distinct(), names);
                        Assert.NotEmpty(page.Blocks);
                        foreach (var list in Cells(page).OfType<MezzanineList>())
                        {
                            Assert.True(list.Options.Count > 0 && list.Options.All(one => one.Label.Length > 0), section + ", " + list.Name);
                            Assert.True(list.Selected != null, section + ", " + kind + ", " + list.Name + " has none chosen");
                        }

                        foreach (var box in Cells(page).OfType<SteelBeamMeasure>())
                        {
                            Assert.Equal(string.Empty, box.Problem);
                            Assert.True(SteelBeamNumbers.TryParse(box.Text, out _), section + ", " + box.Name + ": " + box.Text);
                        }
                    }

                    Assert.False(page.HasErrors, section + ", " + kind + ": " + string.Join(" ", page.Errors));
                }
        }

        [Fact]
        public void ABoxWritesTheBeamAndUndoBringsItBack()
        {
            var page = new Rig().Open();
            var before = page.Beam;
            Box(page, "Largo de la viga").Text = "292 3/8\"";
            Assert.Equal(292.375, page.Beam.Length);
            Assert.Equal("292 3/8", Box(page, "Largo de la viga").Text);
            Assert.True(page.IsDirty);
            page.Undo();
            Assert.Equal(before, page.Beam);
            Assert.False(page.IsDirty);
        }

        [Fact]
        public void WhatIsNotAMeasureStaysInItsBoxUntilItIsCorrected()
        {
            var page = new Rig().Open();
            var box = Box(page, "Largo de la viga");
            box.Text = "largo";
            Assert.Equal(("largo", "Escribe una medida en pulgadas de 6 a 2400."), (box.Text, box.Problem));
            Assert.Equal((false, SteelBeamPageViewModel.FixFirstText), (page.CanInsert, page.InsertReason));
            box.Text = string.Empty;
            Assert.Equal(("240", string.Empty), (box.Text, box.Problem));
            Assert.True(page.CanInsert);

            box.Text = "3"; // out of what a beam may be
            Assert.Equal(240, page.Beam.Length);
            Assert.NotEqual(string.Empty, box.Problem);
            page.Tab = SteelBeamTab.Ends; // what could not be read went with its tab
            Assert.True(page.CanInsert);
        }

        [Fact]
        public void AThicknessIsAGaugeAFractionOrAnyOther()
        {
            var page = new Rig().Open();
            page.Tab = SteelBeamTab.Ends;
            SteelBeamPlate Plate() => page.Beam.Content.Left.Plate;
            Assert.Equal("3/8\"", List(page, "Espesor de la placa").Selected.Label);
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Espesor de la placa, personalizado");
            Choose(List(page, "Espesor de la placa"), "Calibre 12");
            Assert.Equal(0.1046, Plate().Thickness);

            Choose(List(page, "Espesor de la placa"), "Personalizado…");
            Assert.Equal(0.1046, Plate().Thickness); // nothing changes until it is written
            Box(page, "Espesor de la placa, personalizado").Text = "5/32";
            Assert.Equal(0.15625, Plate().Thickness);
            Assert.Equal("5/32", Box(page, "Espesor de la placa, personalizado").Text);
            Box(page, "Espesor de la placa, personalizado").Text = "3/8"; // one of the list, written by hand: the box stays
            Assert.Equal("Personalizado…", List(page, "Espesor de la placa").Selected.Label);
            Choose(List(page, "Espesor de la placa"), "3/8\"");
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Espesor de la placa, personalizado");
        }

        [Fact]
        public void TheEndsAreEqualUntilTheyAreToldNotToBe()
        {
            var page = new Rig().Open();
            page.Tab = SteelBeamTab.Ends;
            Box(page, "Ancho de la placa").Text = "9";
            Assert.Equal((9.0, 9.0), (page.Beam.Content.Left.Plate.Width, page.Beam.Content.Right.Plate.Width));

            Check(page, "Los dos extremos iguales").IsChecked = false;
            Press(page, "Extremo derecho");
            Choose(List(page, "Lo que lleva el extremo"), "Placa de apoyo");
            Assert.Equal((SteelBeamEndKind.EndPlate, SteelBeamEndKind.BearingPlate), (page.Beam.Content.Left.Kind, page.Beam.Content.Right.Kind));
            Assert.Equal(9.0, page.Beam.Content.Left.Plate.Width);

            // What the end had is remembered when it goes back to what it was.
            Choose(List(page, "Lo que lleva el extremo"), "Placa de extremo");
            Assert.Equal(9.0, page.Beam.Content.Right.Plate.Width);

            Choose(List(page, "Lo que lleva el extremo"), "Nada: va a un ángulo de asiento");
            Check(page, "Los dos extremos iguales").IsChecked = true;
            Assert.Equal(SteelBeamEndKind.None, page.Beam.Content.Left.Kind); // both are as the one shown
        }

        [Fact]
        public void AnotherSectionTakesThePlateOfferedForItAndKeepsTheOneChanged()
        {
            var page = new Rig().Open();
            page.SectionFilter = "w12x26";
            page.Section = Assert.Single(page.Sections);
            Assert.Equal("AISC-W-W12X26", page.Beam.Content.SectionId);
            Assert.False(page.HasErrors);
            Assert.True(page.Beam.Content.Left.Plate.Height < 12);
            page.SectionFilter = "nada de esto";
            Assert.Equal((0, "Ningún perfil del catálogo coincide."), (page.Sections.Count, page.SectionsText));
            Assert.Null(page.Section); // the search does not show it: the beam keeps it
            Assert.Equal("AISC-W-W12X26", page.Beam.Content.SectionId);

            // One that does not come from the list brings the list to it.
            page.ChangeContent(content => SteelBeamEditing.WithSection(content, "AISC-C-C10X15_3", Sections));
            Assert.Equal(("C10X15.3", "Canal (C)", string.Empty), (page.Section!.Designation, page.SectionFamily.Label, page.SectionFilter));
            page.Undo();
            Assert.Equal("W12X26", page.Section!.Designation);
        }

        [Fact]
        public void TheCopeIsWorkedOutOfTheOtherBeam()
        {
            var page = new Rig().Open();
            page.Tab = SteelBeamTab.Copes;
            Press(page, "Calcular el recorte"); // with no beam it does nothing
            Assert.Null(page.Beam.Content.Left.TopCope);
            Choose(List(page, "Viga que la recibe"), "W24X55");
            Assert.True(page.HasNotices); // the flange clashes
            Press(page, "Calcular el recorte");
            Assert.NotNull(page.Beam.Content.Left.TopCope);
            Assert.False(page.HasErrors);
            Assert.False(page.HasNotices, string.Join(" ", page.Notices));
            Assert.Equal("Sin avisos: libra a la otra viga.", page.NoNoticesText);
        }

        [Fact]
        public void TheGroupsAreAddedChangedAndRemoved()
        {
            var page = new Rig().Open();
            page.Tab = SteelBeamTab.Holes;
            Press(page, "Agregar: troqueles");
            Press(page, "Agregar: troqueles");
            Assert.Equal(2, page.Beam.Content.HoleGroups.Count);
            Choose(List(page, "Dónde van los troqueles"), "Los dos patines"); // of the second, the one just added
            Assert.Equal((SteelBeamHolePlace.Web, SteelBeamHolePlace.BothFlanges), (page.Beam.Content.HoleGroups[0].Place, page.Beam.Content.HoleGroups[1].Place));
            Choose(List(page, "Forma de los troqueles"), "Ovalado, a lo largo");
            Assert.Equal(2, page.Beam.Content.HoleGroups[1].SlotLength);
            Press(page, "Troqueles 1");
            Assert.Equal("El alma", List(page, "Dónde van los troqueles").Selected.Label);
            Press(page, "Quitar: troqueles");
            Assert.Equal(SteelBeamHolePlace.BothFlanges, Assert.Single(page.Beam.Content.HoleGroups).Place);

            page.Tab = SteelBeamTab.Stiffeners;
            Press(page, "Agregar: atiesadores");
            Box(page, "Lugares de los atiesadores").Text = "3";
            Assert.Equal(6, page.Parts.Stiffeners.Count); // both sides
            foreach (var from in new[] { "El extremo derecho", "El extremo izquierdo", "El centro" })
            {
                Choose(List(page, "Desde dónde se miden los atiesadores"), from);
                Assert.False(page.HasErrors, from + ": " + string.Join(" ", page.Errors)); // they are never put where there is no beam
            }

            Choose(List(page, "Ancho del atiesador"), "Otra medida…");
            Assert.Equal(3.0, page.Beam.Content.Stiffeners[0].Width); // the one it had, now its own
            page.Undo();
            Assert.Null(page.Beam.Content.Stiffeners[0].Width);
        }

        [Fact]
        public void AnErrorKeepsItFromBeingDrawnAndANoticeDoesNot()
        {
            var page = new Rig().Open();
            page.Tab = SteelBeamTab.Ends;
            Box(page, "Ancho de la placa").Text = "6";
            Assert.True(page.HasNotices); // the holes are by the edge
            Assert.Contains("aviso", page.Tabs.Buttons[(int)SteelBeamTab.Ends].Text);
            Assert.True(page.CanInsert);

            page.Tab = SteelBeamTab.Stiffeners;
            Press(page, "Agregar: atiesadores");
            Box(page, "Distancia de los atiesadores").Text = "400";
            Assert.True(page.HasErrors);
            Assert.Equal((false, SteelBeamPageViewModel.FixFirstText), (page.CanInsert, page.InsertReason));
            Assert.False(page.CanSaveToLibrary);
            page.Undo();
            Assert.True(page.CanInsert);
        }

        // What the review of the page found: the cells of the other end, or of another group, are other cells, although they are called the same.
        [Fact]
        public void TheCellsAreOfTheEndAndOfTheGroupThatAreShown()
        {
            var page = new Rig().Open();
            page.Tab = SteelBeamTab.Ends;
            Check(page, "Los dos extremos iguales").IsChecked = false;
            Press(page, "Extremo derecho");
            Choose(List(page, "Espesor de la placa"), "Personalizado…");
            Box(page, "Espesor de la placa, personalizado").Text = "5/16"; // the box is there
            Assert.Equal((0.375, 0.3125), (page.Beam.Content.Left.Plate.Thickness, page.Beam.Content.Right.Plate.Thickness));

            // What cannot be read stays with its end.
            Box(page, "Ancho de la placa").Text = "abc";
            Press(page, "Extremo izquierdo");
            Assert.DoesNotContain(Cells(page), cell => cell.Name == "Espesor de la placa, personalizado");
            Assert.Equal(("8", string.Empty), (Box(page, "Ancho de la placa").Text, Box(page, "Ancho de la placa").Problem));

            page.Tab = SteelBeamTab.Stiffeners;
            Press(page, "Agregar: atiesadores");
            Press(page, "Agregar: atiesadores");
            Press(page, "Atiesadores 1");
            Choose(List(page, "Espesor del atiesador"), "Personalizado…");
            Box(page, "Espesor del atiesador, personalizado").Text = "0.3";
            Assert.Equal((0.3, 0.25), (page.Beam.Content.Stiffeners[0].Thickness, page.Beam.Content.Stiffeners[1].Thickness));
            Box(page, "Distancia de los atiesadores").Text = "lejos";
            Press(page, "Quitar: atiesadores");
            Assert.Equal(string.Empty, Box(page, "Distancia de los atiesadores").Problem); // the other group is not to be corrected
        }

        [Fact]
        public void BothEndsStayTogetherAndRememberWhatTheyHad()
        {
            var page = new Rig().Open();
            page.Tab = SteelBeamTab.Ends;
            Box(page, "Ancho de la placa").Text = "9";
            Choose(List(page, "Lo que lleva el extremo"), "Nada: va a un ángulo de asiento");
            Press(page, "Extremo derecho");
            Choose(List(page, "Lo que lleva el extremo"), "Placa de extremo");
            Assert.Equal((9.0, 9.0), (page.Beam.Content.Left.Plate.Width, page.Beam.Content.Right.Plate.Width));

            Check(page, "Los dos extremos iguales").IsChecked = false;
            page.Reset();
            page.Undo();
            Assert.False(Check(page, "Los dos extremos iguales").IsChecked);

            // The plate it had was for its section: another one takes the one offered for it.
            Choose(List(page, "Lo que lleva el extremo"), "Nada: va a un ángulo de asiento");
            page.ChangeContent(content => SteelBeamEditing.WithSection(content, "AISC-W-W12X26", Sections));
            Choose(List(page, "Lo que lleva el extremo"), "Placa de extremo");
            Assert.Equal(SteelBeamEditing.PlateFor(SteelBeamEndKind.EndPlate, SteelBeamSection.Of(page.Beam.Content, Sections)), page.Beam.Content.Right.Plate);
        }

        // Ends that are not the same cannot stay together: the next change of one would write it over the other.
        [Fact]
        public void EndsThatComeDifferentAreNotTogether()
        {
            var content = Start.Content with { Right = SteelBeamEnd.Nothing };
            var page = new Rig(templates: Entry("T1", "V-1", content)).Open();
            page.Tab = SteelBeamTab.Ends;
            Assert.True(Check(page, "Los dos extremos iguales").IsChecked);
            Choose(page.TemplateList, "V-1");
            Assert.False(Check(page, "Los dos extremos iguales").IsChecked);
            Box(page, "Ancho de la placa").Text = "9";
            Assert.Equal(SteelBeamEndKind.None, page.Beam.Content.Right.Kind);
        }

        [Fact]
        public void TheWordsFollowHowTheSectionIsPlaced()
        {
            var page = new Rig().Open();
            page.Tab = SteelBeamTab.Holes;
            Press(page, "Agregar: troqueles");
            string[] Places() => List(page, "Dónde van los troqueles").Options.Select(option => option.Label).ToArray();
            Assert.Equal(new[] { "El alma", "El patín de arriba", "El patín de abajo", "Los dos patines" }, Places());
            page.ChangeContent(content => content with { Rotation = 90 });
            Assert.Equal(new[] { "El alma", "El patín del frente", "El patín de atrás", "Los dos patines" }, Places());

            page.Tab = SteelBeamTab.Copes;
            string Note() => string.Join(" ", page.Blocks.OfType<MezzanineNote>().Select(note => note.Text.Text));
            Assert.Contains("alma vertical", Note());
            page.ChangeContent(content => SteelBeamEditing.WithSection(content, "AISC-HSS-RECT-HSS8X4X_250", Sections));
            Assert.Contains("Un HSS no se despatina", Note());
            page.ChangeContent(content => SteelBeamEditing.WithSection(content, "AISC-L-L6X4X1_2", Sections));
            Assert.Contains("Un ángulo (L) no se despatina", Note());
        }

        // ------------------------------------------------------------------ the pictures

        // Whatever the beam has, what is drawn is on the sheet: no number that is not one, and nothing out of the whole.
        [Fact]
        public void EveryTabIsDrawnWhateverTheBeamHas()
        {
            StaTestRunner.Run(() =>
            {
                foreach (var section in SomeSections)
                    foreach (var kind in Enum.GetValues<SteelBeamEndKind>())
                        foreach (var isRight in new[] { false, true })
                        {
                            var content = new SteelBeamContent { SectionId = section, CopeRadius = 0.5 };
                            var measures = SteelBeamSection.Of(content, Sections);
                            if (kind == SteelBeamEndKind.WebAngles && !measures.TakesCopes) continue;
                            var end = new SteelBeamEnd(kind, SteelBeamEditing.PlateFor(kind, measures), kind == SteelBeamEndKind.WebAngles ? SteelBeamEditing.AnglesFor(measures) : null);
                            if (measures.TakesCopes) end = end with { TopCope = SteelBeamEditing.NewCope(measures), ReceivingSectionId = "AISC-W-W24X55" };
                            content = content with
                            {
                                Left = end,
                                Right = isRight ? end : SteelBeamEnd.Nothing,
                                Stiffeners = measures.TakesStiffeners ? new[] { SteelBeamEditing.NewStiffener with { Count = 3 } } : Array.Empty<SteelBeamStiffener>(),
                                Gussets = new[] { SteelBeamEditing.NewGusset with { Ends = SteelBeamGussetEnds.Both, Place = SteelBeamGussetPlace.Both, Plate = SteelBeamEditing.NewGussetPlate } },
                                HoleGroups = (measures.Definition.Family == StructuralSectionFamily.Angle ? new[] { SteelBeamHolePlace.Web } : Enum.GetValues<SteelBeamHolePlace>())
                                    .Select(place => SteelBeamEditing.NewHoleGroup with { Place = place, Columns = 2, From = SteelBeamFrom.RightEnd, SlotLength = 2 }).ToArray(),
                            };
                            foreach (var length in new[] { 24.0, 240, 480 })
                                foreach (var rotation in new[] { 0, 90 })
                                {
                                    var parts = SteelBeamParts.Of(new SteelBeam { Length = length, Content = content with { Rotation = rotation } }, Sections);
                                    foreach (var tab in Enum.GetValues<SteelBeamTab>().Where(tab => tab != SteelBeamTab.Bom))
                                        foreach (var picture in SteelBeamPictures.Of(parts, tab, isRight, tab == SteelBeamTab.Holes ? content.HoleGroups.Count - 1 : 0))
                                        {
                                            var canvas = picture.Sheet.Done();
                                            var what = string.Join(", ", section, kind, tab, length.ToString(CultureInfo.InvariantCulture), rotation, picture.Sheet.Name);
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

        // The first time a group is repeated is the one that is measured, also when the second one starts among its columns.
        [Fact]
        public void TheGroupIsMeasuredByItsFirstTime()
        {
            StaTestRunner.Run(() =>
            {
                var beam = Start with { Content = Start.Content with { HoleGroups = new[] { SteelBeamEditing.NewHoleGroup with { Rows = 1, Columns = 2, ColumnSpacing = 12, Count = 2, Every = 4, From = SteelBeamFrom.Center, At = 0 } } } };
                var texts = SteelBeamPictures.Of(SteelBeamParts.Of(beam, Sections), SteelBeamTab.Holes, false, 0)[0].Sheet.Texts;
                Assert.Contains("cada 12\"", texts);
                Assert.Contains("centro del grupo a 118\" del extremo izquierdo", texts);
            });
        }

        // ------------------------------------------------------------------ AutoCAD

        [Fact]
        public void InsertHandsTheBeamAndItsViewsAndItBecomesTheOneOpened()
        {
            var rig = new Rig();
            var page = rig.Open();
            page.IsViewsOpen = true;
            page.IsByTwoPoints = true;
            page.Insert();
            var request = Assert.Single(rig.Door.Writes);
            Assert.Equal((Session, true, true), (request.Session, request.IsNew, request.ByTwoPoints));
            Assert.Equal(page.Beam, request.Beam);
            Assert.Equal(SteelBeamDoorTexts.InsertWaiting, page.StatusText);
            Assert.True(rig.Window.IsWaitingForAutoCad);
            rig.Door.Start(request.RequestId);
            Assert.Equal(SteelBeamDoorTexts.InsertTaken, page.StatusText);
            Assert.False(rig.Window.CanStopWaiting);

            // The length comes from the two points, and the name, from the drawing.
            rig.Door.Written(new SteelBeamWritten(request.RequestId, true, false, "Se insertó.", "VIG-9", request.Beam with { Name = "Viga 3", Length = 311.5 }));
            Assert.Equal((true, "VIG-9", "Viga 3", 311.5, false), (page.IsEditing, page.OpenedRackId, page.NameText, page.Beam.Length, page.IsDirty));
            Assert.Equal(("Se insertó.", false, "Del dibujo"), (page.StatusText, page.StatusFailed, page.StateText));
            Assert.Equal((false, false, false), (page.IsViewsOpen, page.AsksHow, page.CanInsert)); // no view is marked to be added
            Assert.True(page.CanUpdate);

            Box(page, "Largo de la viga").Text = "300";
            Assert.Equal("Del dibujo, con cambios sin escribir", page.StateText);
            page.UpdateDrawing();
            Assert.Equal(("VIG-9", 300.0, false), (rig.Door.Writes[1].RackId, rig.Door.Writes[1].Beam.Length, rig.Door.Writes[1].Inserts));

            // What is changed while it is written is still to write.
            Box(page, "Largo de la viga").Text = "305";
            rig.Door.Written(new SteelBeamWritten(rig.Door.Writes[1].RequestId, true, false, "Hecho.", "VIG-9", rig.Door.Writes[1].Beam));
            Assert.Equal((305.0, true), (page.Beam.Length, page.IsDirty));
        }

        // The length and the name the drawing gave are not a change of the page: undoing another one does not take them away.
        [Fact]
        public void UndoingAChangeKeepsWhatTheDrawingGave()
        {
            var rig = new Rig();
            var page = rig.Open();
            page.Tab = SteelBeamTab.Ends;
            Box(page, "Ancho de la placa").Text = "9";
            page.IsByTwoPoints = true;
            page.Insert();
            rig.Door.Written(new SteelBeamWritten(rig.Door.Writes[0].RequestId, true, false, "Se insertó.", "VIG-9", rig.Door.Writes[0].Beam with { Name = "Viga 3", Length = 311.5 }));
            page.Undo();
            Assert.Equal((8.0, 311.5, "Viga 3", true), (page.Beam.Content.Left.Plate.Width, page.Beam.Length, page.NameText, page.IsDirty));

            page.StopEditing();
            Assert.Equal((false, string.Empty, 311.5), (page.IsEditing, page.NameText, page.Beam.Length)); // a copy is another beam, with a name of its own
        }

        [Fact]
        public void OnlyTheAnswerOfItsRequestCountsAndARefusalIsSaid()
        {
            var rig = new Rig();
            var page = rig.Open();
            page.Insert();
            var id = rig.Door.Writes[0].RequestId;
            rig.Door.Written(new SteelBeamWritten(id + 5, true, false, "De otra.", "VIG-9", page.Beam));
            Assert.False(page.IsEditing);
            rig.Window.StopWaiting();
            Assert.Equal(new[] { id }, rig.Door.Abandoned);
            Assert.Equal(SteelBeamDoorTexts.WriteStopped, page.StatusText);
            rig.Door.Written(new SteelBeamWritten(id, true, false, "Tarde.", "VIG-9", page.Beam));
            Assert.False(page.IsEditing);

            rig.Door.Answer = RackCadClassicResult.Without(RackCadClassicStatus.Busy, "AutoCAD está ocupado.");
            page.Insert();
            Assert.True(page.StatusFailed);
            Assert.False(rig.Window.IsWaitingForAutoCad);
        }

        [Fact]
        public void WithoutADoorThePageDescribesTheBeamAndSaysItCannotWrite()
        {
            var page = new Rig(withDoor: false).Open();
            Assert.Equal((false, SteelBeamPageViewModel.NoDoorText), (page.CanInsert, page.InsertReason));
            Assert.False(page.CanSaveTemplate);
            page.Tab = SteelBeamTab.Bom;
            Assert.Contains(page.Blocks.OfType<MezzanineTable>().Single().Rows, row => row.Cells.OfType<MezzanineText>().Any(cell => cell.Text == "Perfil W21X44"));
        }

        [Fact]
        public void ABeamOfTheListOpensInThePage()
        {
            var rig = new Rig();
            rig.Window.OpenRack("VIG-1");
            Assert.True(rig.Window.ShowSteelBeamOffer);
            var beam = rig.OpenFirst(Start with { Length = 150 });
            Assert.Equal((true, "V-1", 150.0, false), (rig.Window.IsSteelBeamPage, rig.Page.OpenedName, rig.Page.Beam.Length, rig.Page.IsDirty));
            Assert.Single(rig.Door.Reads); // the read brought the templates too

            // With changes to write, another one does not take its place.
            Box(rig.Page, "Largo de la viga").Text = "160";
            rig.Window.OpenRack("VIG-2");
            rig.Window.EditSteelBeamHere();
            Assert.Single(rig.Door.Reads);
            Assert.Equal(SteelBeamDoorTexts.Unwritten("V-1"), rig.Window.ActionMessage);
            Assert.Equal(160, rig.Page.Beam.Length);

            // And the very one only shows the page.
            rig.Window.OpenRack("VIG-1");
            rig.Window.EditSteelBeamHere();
            Assert.Single(rig.Door.Reads);
            Assert.True(rig.Window.IsSteelBeamPage);
            rig.Page.StopEditing();
            Assert.Equal((false, 160.0, "V-1"), (rig.Page.IsEditing, rig.Page.Beam.Length, beam.Name));
        }

        [Fact]
        public void RackEditarOpensItInsideItsCommandAndSaysIt()
        {
            var rig = new Rig();
            rig.Door.DuringTheRead = request => rig.Door.Read(new SteelBeamRead(request.RequestId, request.RackId, true, "V-1", Start with { Name = "V-1" }, null, Array.Empty<SteelBeamTemplateEntry>()));
            var ask = rig.Door.Ask(RackCadShortcutTarget.SteelBeamRack, "VIG-1");
            Assert.Equal("se abrió la viga «V-1».", ask.Said);
            Assert.Equal("VIG-1", Assert.Single(rig.Door.Reads).RackId); // one read: the page did not ask for the templates before it
            Assert.True(rig.Page.IsEditing);

            rig.Door.DuringTheRead = request => rig.Door.Read(SteelBeamRead.Refused(request.RequestId, request.RackId, "V-2", "no se lee."));
            Assert.Equal("no se lee.", rig.Door.Ask(RackCadShortcutTarget.SteelBeamRack, "VIG-2").Said);
            Assert.Equal("VIG-1", rig.Page.OpenedRackId);
        }

        [Fact]
        public void TheWindowKnowsTheBeamHasChangesToWrite()
        {
            var rig = new Rig();
            rig.OpenFirst();
            Assert.Equal(string.Empty, rig.Window.UnwrittenWorkOf(Session) ?? string.Empty);
            Box(rig.Page, "Largo de la viga").Text = "160";
            Assert.Contains("V-1", rig.Window.UnwrittenWorkOf(Session));
            IRackBomPageHost bom = rig.Window;
            Assert.True(bom.HasUnwrittenDraft(Session, "VIG-1"));
            Assert.Contains(bom.UnwrittenDraftsOf(Session), draft => draft.RackId == "VIG-1");
            Assert.Null(bom.DraftBomProblem(Session, "VIG-1"));
            rig.Page.Undo();
            Assert.False(bom.HasUnwrittenDraft(Session, "VIG-1"));
        }

        [Fact]
        public void AnotherDrawingDoesNotTakeItAndHasItsOwnTemplates()
        {
            var rig = new Rig(templates: Entry("T1", "V-1", Start.Content));
            rig.Open();
            Assert.Single(rig.Page.Templates);
            rig.OpenFirst();
            rig.Present(8);
            Assert.Equal((false, SteelBeamDoorTexts.OtherDrawingOf("V-1")), (rig.Page.CanUpdate, rig.Page.UpdateTip));
            Assert.Equal(new long[] { 7, 7, 8 }, rig.Door.Reads.Select(read => read.Session.Value).ToArray()); // the templates of the new one, once
        }

        [Fact]
        public void ResetAndUndoBringBackTheOneOfTheDrawing()
        {
            var rig = new Rig();
            rig.OpenFirst(Start with { Length = 150 });
            rig.Page.Reset();
            Assert.Equal((false, 240.0), (rig.Page.IsEditing, rig.Page.Beam.Length));
            rig.Page.Undo();
            Assert.Equal((true, 150.0, false), (rig.Page.IsEditing, rig.Page.Beam.Length, rig.Page.IsDirty));
        }

        // ------------------------------------------------------------------ the templates

        // AutoCAD was busy when the page was shown, or there was no drawing for a while: the templates are read as soon as they can, once, and until then the page says so.
        [Fact]
        public void TheTemplatesAreReadWhenAutoCadCan()
        {
            var rig = new Rig(templates: Entry("T1", "V-1", Start.Content));
            rig.Door.DuringTheRead = null;
            rig.Door.Answer = RackCadClassicResult.Without(RackCadClassicStatus.Busy, "AutoCAD está ocupado.");
            var page = rig.Open();
            Assert.Equal("Todavía no se leen las plantillas del dibujo.", page.TemplateStateText);
            Assert.False(page.HasStatus); // nobody asked for it
            var reads = rig.Door.Reads.Count;
            Assert.InRange(reads, 1, 3); // it does not go on asking by itself

            rig.Door.Answer = RackCadClassicResult.Started();
            rig.Window.Refresh();
            rig.Door.Read(new SteelBeamRead(rig.Door.Reads.Last().RequestId, null, false, null, null, null, new[] { Entry("T1", "V-1", Start.Content) }));
            Assert.Single(page.Templates);
            var after = rig.Door.Reads.Count;
            rig.Window.Refresh();
            Assert.Equal(after, rig.Door.Reads.Count);

            // Nor when it could not read them: that drawing is asked once.
            var other = new Rig();
            other.Door.DuringTheRead = request => other.Door.Read(RackCad.Application.VentanaRackCad.SteelBeamRead.Refused(request.RequestId, null, null, "No se pudo leer el dibujo."));
            other.Open();
            after = other.Door.Reads.Count;
            other.Window.Refresh();
            Assert.Equal(after, other.Door.Reads.Count);
        }

        // «Plantillas de dibujo» has the beams of the drawing too: what the page writes is a change for it.
        [Fact]
        public void WhatThePageWritesIsSaidInThePageOfTheTemplates()
        {
            var rig = new Rig();
            rig.Window.ShowPage(RackCadWindowPage.Plantillas);
            var templates = rig.Window.TemplatesPage;
            Assert.Equal((true, false), (templates!.IsLoaded, templates.ShowReadButton));
            rig.Open().Insert();
            rig.Door.Written(new SteelBeamWritten(rig.Door.Writes[0].RequestId, true, false, "Se insertó.", "VIG-9", rig.Door.Writes[0].Beam, Array.Empty<SteelBeamTemplateEntry>()));
            Assert.True(templates.ShowReadButton);
        }

        // Another command, or a «U», changed the drawing: the page says it and reads it again when it is asked, or when it is shown.
        [Fact]
        public void AChangeOfTheDrawingIsSaidAndReadAgain()
        {
            var rig = new Rig();
            rig.OpenFirst(templates: Entry("T1", "V-1", Start.Content));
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
            Assert.Equal("VIG-1", rig.Door.Reads[1].RackId); // the beam has nothing to write: it is read too
            rig.Door.Read(new SteelBeamRead(rig.Door.Reads[1].RequestId, "VIG-1", true, "V-1", Start with { Name = "V-1", Length = 99 }, null, Array.Empty<SteelBeamTemplateEntry>()));
            Assert.Equal((99.0, false, 0), (rig.Page.Beam.Length, rig.Page.IsStale, rig.Page.Templates.Count));

            // With changes to write, only the templates are; and showing the page is enough.
            Box(rig.Page, "Largo de la viga").Text = "120";
            rig.Page.DrawingChanged(Session);
            rig.Window.ShowPage(RackCadWindowPage.Bom);
            rig.Window.ShowPage(RackCadWindowPage.Viga);
            Assert.Null(rig.Door.Reads.Last().RackId);
            Assert.Equal(120.0, rig.Page.Beam.Length);

            // The beam was not read, and what the page shows of it may not be what the drawing has: it goes on saying it, until the changes are written or undone.
            Assert.Equal((true, false), (rig.Page.IsStale, rig.Page.CanReread));
            Assert.Contains("«Actualizar» la escribe como se ve aquí", rig.Page.StaleText);
            rig.Page.Undo();
            Assert.Equal((true, true), (rig.Page.IsStale, rig.Page.CanReread));

            // The templates come with the page «Plantillas de dibujo» too: the beam is as old as it was.
            rig.Page.TemplatesRead(Array.Empty<SteelBeamTemplateEntry>(), Session);
            Assert.True(rig.Page.IsStale);
            rig.Page.StopEditing();
            Assert.False(rig.Page.IsStale);

            // So is one that comes back with «Deshacer», when the drawing changed while another one was in its place.
            var back = new Rig();
            back.OpenFirst();
            back.Page.Reset();
            back.Page.DrawingChanged(Session);
            back.Page.TemplatesRead(Array.Empty<SteelBeamTemplateEntry>(), Session);
            Assert.False(back.Page.IsStale);
            back.Page.Undo();
            Assert.Equal((true, true), (back.Page.IsEditing, back.Page.IsStale));

            // What is changed while it is read again is not lost: the beam read does not take its place, which is said.
            told.Page.Reread();
            Box(told.Page, "Largo de la viga").Text = "150";
            told.Door.Read(new SteelBeamRead(told.Door.Reads.Last().RequestId, "VIG-1", true, "V-1", Start with { Name = "V-1", Length = 99 }, null, Array.Empty<SteelBeamTemplateEntry>()));
            Assert.Equal((150.0, SteelBeamDoorTexts.ChangedWhileReading, true), (told.Page.Beam.Length, told.Page.StatusText, told.Page.IsStale));

            // A template that went tells the same.
            var other = new Rig(templates: Entry("T1", "V-1", Start.Content));
            Choose(other.Open().TemplateList, "V-1");
            other.Page.Ask(SteelBeamTemplateQuestion.Delete);
            other.Page.ConfirmTemplate();
            other.Door.Written(SteelBeamDoorTexts.Refused(other.Door.Writes[0], SteelBeamDoorTexts.TemplateGone));
            Assert.Equal((true, true), (other.Page.StatusFailed, other.Page.IsStale));
        }

        // Reading again the beam that is there does not take away what «Deshacer» has of another one, nor takes the user back to the page.
        [Fact]
        public void ReadingAgainKeepsTheBeamsOfBefore()
        {
            var rig = new Rig();
            var page = rig.Open();
            Box(page, "Largo de la viga").Text = "77"; // a beam that is nowhere else
            page.Reset();
            page.Insert();
            var written = rig.Door.Writes[0].Beam with { Name = "Viga 1" };
            rig.Door.Written(new SteelBeamWritten(rig.Door.Writes[0].RequestId, true, false, "Se insertó.", "VIG-9", written, Array.Empty<SteelBeamTemplateEntry>()));

            void ReadAgain(SteelBeam beam)
            {
                page.DrawingChanged(Session);
                rig.Window.ShowPage(RackCadWindowPage.Bom);
                rig.Window.ShowPage(RackCadWindowPage.Viga);
                Assert.Equal("VIG-9", rig.Door.Reads.Last().RackId);
                rig.Window.ShowPage(RackCadWindowPage.Biblioteca);
                rig.Door.Read(new SteelBeamRead(rig.Door.Reads.Last().RequestId, "VIG-9", true, beam.Name, beam, null, Array.Empty<SteelBeamTemplateEntry>()));
                Assert.False(rig.Window.IsSteelBeamPage); // the user is somewhere else by now
                Assert.Equal((beam.Length, false, false), (page.Beam.Length, page.IsDirty, page.IsStale));
            }

            ReadAgain(written);
            ReadAgain(written with { Length = 99 }); // the drawing has another one
            page.Undo();
            Assert.Equal((77.0, false, string.Empty), (page.Beam.Length, page.IsEditing, page.NameText)); // the name was for the other one
        }

        [Fact]
        public void ACopyDoesNotTakeTheNameBackWithUndo()
        {
            var rig = new Rig();
            rig.OpenFirst();
            Box(rig.Page, "Largo de la viga").Text = "160";
            rig.Page.StopEditing();
            rig.Page.Undo();
            Assert.Equal((string.Empty, 240.0), (rig.Page.NameText, rig.Page.Beam.Length));
        }

        // A drawing and its copy have the same templates: what is written in one is not in the other.
        [Fact]
        public void ATemplateOfAnotherDrawingDoesNotReachTheBeamsOfThisOne()
        {
            var entry = Entry("T1", "V-1", Start.Content, "VIG-1");
            var rig = new Rig(templates: entry);
            rig.OpenFirst(SteelBeamTemplates.Follow(Start, entry.Template), entry);
            var page = rig.Page;
            page.Reset();
            rig.Present(8);
            Choose(page.TemplateList, "V-1");
            page.Tab = SteelBeamTab.Ends;
            Box(page, "Ancho de la placa").Text = "9";
            page.UpdateTemplate();
            var saved = rig.Door.Writes[0].Template;
            rig.Door.Written(new SteelBeamWritten(rig.Door.Writes[0].RequestId, true, false, "Hecho.", Templates: new[] { Entry("T1", "V-1", saved.Content, "VIG-1") }));
            while (!page.IsEditing) page.Undo();
            Assert.Equal(8.0, page.Beam.Content.Left.Plate.Width);
        }

        // The search of the list goes with the beam it was made for.
        [Fact]
        public void TheListShowsTheSectionOfTheBeamThatOpens()
        {
            var rig = new Rig();
            rig.Open().SectionFilter = "w12";
            Assert.Null(rig.Page.Section);
            rig.OpenFirst();
            Assert.Equal("W21X44", rig.Page.Section?.Designation);
        }

        // The question is about the template it names, whatever is undone while it is open.
        [Fact]
        public void TheTemplateThatIsDeletedIsTheOneThatWasAsked()
        {
            var rig = new Rig(templates: new[] { Entry("T1", "V-1", Start.Content), Entry("T2", "V-2", Start.Content with { CopeRadius = 1 }) });
            var page = rig.Open();
            Choose(page.TemplateList, "V-2");
            Choose(page.TemplateList, "V-1");
            page.Ask(SteelBeamTemplateQuestion.Delete);
            Assert.Contains("«V-1»", page.QuestionText);
            page.Undo();
            Assert.False(page.IsAsking);
            page.ConfirmTemplate();
            Assert.Empty(rig.Door.Writes);
        }

        // What a write did to the beams of the drawing is done to the ones «Deshacer» brings back.
        [Fact]
        public void UndoDoesNotBringBackWhatTheDrawingNoLongerHas()
        {
            var template = new SteelBeamTemplate("T1", "V-1", Start.Content);
            var rig = new Rig();
            rig.OpenFirst(SteelBeamTemplates.Follow(Start, template), Entry("T1", "V-1", Start.Content, "VIG-1"));
            var page = rig.Page;
            page.Reset();
            Choose(page.TemplateList, "V-1");
            page.Tab = SteelBeamTab.Ends;
            Box(page, "Ancho de la placa").Text = "9";
            Assert.Equal("Actualizar plantilla y su viga", page.UpdateTemplateText); // the one of the page is not in the drawing
            page.UpdateTemplate();
            var saved = rig.Door.Writes[0].Template;
            rig.Door.Written(new SteelBeamWritten(rig.Door.Writes[0].RequestId, true, false, "Hecho.", Templates: new[] { Entry("T1", "V-1", saved.Content, "VIG-1") }));
            while (page.CanUndo && !page.IsEditing) page.Undo();
            Assert.Equal((true, 9.0, false, false), (page.IsEditing, page.Beam.Content.Left.Plate.Width, page.IsDirty, page.IsOffTemplate)); // it was redrawn with the template

            page.Reset();
            Choose(page.TemplateList, "V-1");
            page.Ask(SteelBeamTemplateQuestion.Delete);
            page.ConfirmTemplate();
            rig.Door.Written(new SteelBeamWritten(rig.Door.Writes[1].RequestId, true, false, "Hecho.", Templates: Array.Empty<SteelBeamTemplateEntry>()));
            while (page.CanUndo) page.Undo();
            Assert.Equal((true, null, false), (page.IsEditing, page.Beam.TemplateId, page.IsDirty));
        }

        [Fact]
        public void ATemplateIsSavedAndTheBeamFollowsIt()
        {
            var rig = new Rig();
            var page = rig.Open();
            Assert.Equal((true, false), (page.CanSaveTemplate, page.CanChangeTemplate));
            page.Ask(SteelBeamTemplateQuestion.Save);
            Assert.Equal((true, "V-1", true), (page.IsAskingName, page.QuestionName, page.CanConfirmTemplate));
            page.QuestionName = " Trabe norte ";
            page.ConfirmTemplate();
            var request = Assert.Single(rig.Door.Writes);
            Assert.Equal((SteelBeamTemplateAction.Save, "Trabe norte", true, false), (request.TemplateAction, request.Template.Name, request.Beam == null, request.Inserts));
            Assert.Equal(page.Beam.Content, request.Template.Content);
            rig.Door.Written(new SteelBeamWritten(request.RequestId, true, false, "Se guardó.", Templates: new[] { Entry(request.Template.Id, "Trabe norte", request.Template.Content) }));
            Assert.Equal((request.Template.Id, "Trabe norte"), (page.Beam.TemplateId, page.Beam.TemplateName));
            Assert.Equal("Trabe norte", page.TemplateList.Selected.Label);
            Assert.StartsWith("Igual que «Trabe norte»", page.TemplateStateText);
            Assert.True(page.CanChangeTemplate);
            Assert.Equal((false, false), (page.IsEditing, page.IsDirty)); // it is still a beam that is not in the drawing, and there is nothing of it to lose
        }

        [Fact]
        public void ATemplateGivesItsContentAndNotTheLength()
        {
            var other = Start.Content with { CopeRadius = 0.75, Left = SteelBeamEnd.Nothing };
            var rig = new Rig(templates: new[] { Entry("T1", "V-1", Start.Content, "VIG-1", "VIG-2"), Entry("T2", "V-2", other) });
            var page = rig.Open();
            Assert.Equal(new[] { "Ninguna", "V-1", "V-2" }, page.TemplateList.Options.Select(option => option.Label).ToArray());
            Box(page, "Largo de la viga").Text = "300";
            Choose(page.TemplateList, "V-2");
            Assert.Equal((other, 300.0, "T2"), (page.Beam.Content, page.Beam.Length, page.Beam.TemplateId));

            // Changed, it says it and offers both ways out.
            Choose(page.TemplateList, "V-1");
            page.Tab = SteelBeamTab.Ends;
            Box(page, "Ancho de la placa").Text = "9";
            Assert.True(page.IsOffTemplate);
            Assert.Equal("Actualizar plantilla y sus 2 vigas", page.UpdateTemplateText);
            page.BackToTemplate();
            Assert.Equal((false, Start.Content), (page.IsOffTemplate, page.Beam.Content));

            Box(page, "Ancho de la placa").Text = "9";
            page.UpdateTemplate();
            var request = Assert.Single(rig.Door.Writes);
            Assert.Equal((SteelBeamTemplateAction.Save, "T1", 9.0), (request.TemplateAction, request.Template.Id, request.Template.Content.Left.Plate.Width));

            // Let go, it stays as it is.
            rig.Door.Written(new SteelBeamWritten(request.RequestId, true, false, "Hecho.", Templates: new[] { Entry("T1", "V-1", request.Template.Content, "VIG-1", "VIG-2") }));
            Choose(page.TemplateList, "Ninguna");
            Assert.Equal((null, 9.0), (page.Beam.TemplateId, page.Beam.Content.Left.Plate.Width));
        }

        // The beam opened goes with the template it changes, and it is counted apart from the others.
        [Fact]
        public void TheBeamOpenedIsWrittenWithItsTemplate()
        {
            var beam = SteelBeamTemplates.Follow(Start, new SteelBeamTemplate("T1", "V-1", Start.Content));
            var rig = new Rig();
            rig.OpenFirst(beam, Entry("T1", "V-1", Start.Content, "VIG-1", "VIG-2"));
            var page = rig.Page;
            page.Tab = SteelBeamTab.Ends;
            Box(page, "Ancho de la placa").Text = "9";
            Assert.Equal("Actualizar plantilla y su otra viga", page.UpdateTemplateText);
            page.UpdateTemplate();
            Assert.Equal(("VIG-1", 9.0), (rig.Door.Writes[0].RackId, rig.Door.Writes[0].Beam.Content.Left.Plate.Width));
            rig.Door.Written(new SteelBeamWritten(rig.Door.Writes[0].RequestId, true, false, "Hecho.", "VIG-1", rig.Door.Writes[0].Beam, new[] { Entry("T1", "V-1", rig.Door.Writes[0].Template.Content, "VIG-1", "VIG-2") }));
            Assert.Equal((false, false), (page.IsDirty, page.IsOffTemplate));
        }

        [Fact]
        public void ATemplateIsRenamedAndDeletedAndTheBeamStaysAsItIs()
        {
            var rig = new Rig(templates: new[] { Entry("T1", "V-1", Start.Content), Entry("T2", "V-2", Start.Content with { CopeRadius = 1 }) });
            var page = rig.Open();
            Choose(page.TemplateList, "V-1");
            page.Ask(SteelBeamTemplateQuestion.Rename);
            page.QuestionName = "v-2";
            Assert.Equal((false, true), (page.CanConfirmTemplate, page.QuestionProblem.Length > 0)); // another one has it
            page.QuestionName = "Trabe";
            page.ConfirmTemplate();
            Assert.Equal((SteelBeamTemplateAction.Rename, "Trabe"), (rig.Door.Writes[0].TemplateAction, rig.Door.Writes[0].Template.Name));
            rig.Door.Written(new SteelBeamWritten(rig.Door.Writes[0].RequestId, true, false, "Hecho.", Templates: new[] { Entry("T1", "Trabe", Start.Content) }));
            Assert.Equal("Trabe", page.Beam.TemplateName);

            page.Ask(SteelBeamTemplateQuestion.Delete);
            Assert.Contains("No la usa ninguna viga", page.QuestionText);
            page.ConfirmTemplate();
            Assert.Equal(SteelBeamTemplateAction.Delete, rig.Door.Writes[1].TemplateAction);
            rig.Door.Written(new SteelBeamWritten(rig.Door.Writes[1].RequestId, true, false, "Hecho.", Templates: Array.Empty<SteelBeamTemplateEntry>()));
            Assert.Equal((null, Start.Content), (page.Beam.TemplateId, page.Beam.Content));
            Assert.Equal("Esta viga no sigue ninguna plantilla.", page.TemplateStateText);
        }

        // ------------------------------------------------------------------ the library

        [Fact]
        public void TheBeamGoesToTheLibraryAndComesBackAsANewOne()
        {
            var folder = Directory.CreateTempSubdirectory("rackcad-viga-").FullName;
            try
            {
                var rig = new Rig(library: folder);
                var page = rig.Open();
                Box(page, "Largo de la viga").Text = "123.5";
                page.SaveToLibrary();
                Assert.True(rig.Window.IsBibliotecaPage);
                rig.Window.Library.SaveName = "Trabe corta";
                rig.Window.Library.Save();
                var row = Assert.Single(rig.Window.Library.Rows);
                Assert.Equal(("Trabe corta", "Viga"), (row.Name, row.KindLabel));

                // Another window opens it; one with changes does not lose them.
                var other = new Rig(library: folder);
                other.Door.DuringTheRead = null; // the templates are answered later, as AutoCAD does
                other.Window.ShowPage(RackCadWindowPage.Biblioteca);
                other.Window.Library.Select(other.Window.Library.Rows[0]);
                Assert.True(other.Window.Library.SelectionOpensHere);
                other.Window.Library.OpenSelected();
                Assert.Equal((true, 123.5, "Trabe corta", false), (other.Window.IsSteelBeamPage, other.Page.Beam.Length, other.Page.NameText, other.Page.IsEditing));
                Box(other.Page, "Largo de la viga").Text = "90";
                other.Window.ShowPage(RackCadWindowPage.Biblioteca);
                other.Window.Library.OpenSelected();
                Assert.Equal(90, other.Page.Beam.Length);
                Assert.True(other.Window.ActionFailed);

                // What is saved is the beam that asked for it: with another one in the page, nothing is.
                rig.Window.ShowPage(RackCadWindowPage.Viga);
                page.SaveToLibrary();
                page.Reset();
                rig.Window.Library.SaveName = "Otra";
                rig.Window.Library.Save();
                Assert.Single(rig.Window.Library.Rows);
                Assert.Contains("ya tiene otra viga", rig.Window.ActionMessage);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        // The beam that waits to be saved was read again from the drawing: it is the same one, as it is there now.
        [Fact]
        public void ABeamReadAgainIsStillTheOneThatIsSaved()
        {
            var folder = Directory.CreateTempSubdirectory("rackcad-viga-").FullName;
            try
            {
                var rig = new Rig(library: folder);
                rig.OpenFirst();
                rig.Page.SaveToLibrary();
                rig.Page.DrawingChanged(Session);
                rig.Page.Reread();
                rig.Door.Read(new SteelBeamRead(rig.Door.Reads.Last().RequestId, "VIG-1", true, "V-1", Start with { Name = "V-1", Length = 99 }, null, Array.Empty<SteelBeamTemplateEntry>()));
                rig.Window.Library.Save();
                Assert.Equal(99, new RackProjectStore().Load(Path.Combine(folder, rig.Window.Library.Rows.Single().FileName)).SteelBeam.Length);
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

        private static SteelBeamPageView ShownIn(Rig rig, out RackCadWindowView window)
        {
            window = new RackCadWindowView(rig.Window);
            rig.Open();
            var page = Assert.IsType<SteelBeamPageView>(window.SteelBeamPage.Content);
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
                Assert.Equal(Visibility.Visible, window.SteelBeamPage.Visibility);
                rig.Page.Tab = SteelBeamTab.Holes;
                Press(rig.Page, "Agregar: troqueles");
                foreach (var tab in Enum.GetValues<SteelBeamTab>())
                {
                    Click(Descendants<Button>(page.SteelBeamTabs).Single(button => ((MezzanineButton)button.DataContext).Name == rig.Page.Tabs.Buttons[(int)tab].Name));
                    Assert.Equal(tab, rig.Page.Tab);
                    page.Show();
                    Lay(window);

                    // Every box, list and mark of the tab is on the screen with its name, and its pictures are drawn.
                    var names = Descendants<Control>(page).Select(AutomationProperties.GetName).ToHashSet(StringComparer.Ordinal);
                    Assert.All(Cells(rig.Page).Where(cell => cell.Name.Length > 0), cell => Assert.Contains(cell.Name, names));
                    Assert.Equal(tab == SteelBeamTab.Bom, page.Pictures.Count == 0);
                    Assert.Equal(tab == SteelBeamTab.Beam, page.SteelBeamSectionPanel.Visibility == Visibility.Visible);
                    if (tab == SteelBeamTab.Beam) Assert.NotNull(page.SteelBeamSections.ItemContainerGenerator.ContainerFromItem(rig.Page.Section)); // the section of the beam is on the screen, not somewhere in the list
                }

                Assert.False(page.SteelBeamUpdateButton.IsEnabled);
                Assert.Equal(Visibility.Collapsed, page.SteelBeamViewsPanel.Visibility);
                Click(page.SteelBeamViewsButton);
                Assert.Equal(Visibility.Visible, page.SteelBeamViewsPanel.Visibility);
                Click(page.SteelBeamInsertButton);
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
                rig.Page.Tab = SteelBeamTab.Ends;
                page.Show();
                Lay(window);
                ComboBox Combo(string name) => Descendants<ComboBox>(page).Single(box => AutomationProperties.GetName(box) == name);
                var combo = Combo("Lo que lleva el extremo");
                combo.IsDropDownOpen = true;
                combo.SelectedIndex = 1;
                Assert.Equal(SteelBeamEndKind.BearingPlate, rig.Page.Beam.Content.Left.Kind);
                Assert.Contains(combo, Descendants<ComboBox>(page)); // still there until the gesture ends
                combo.IsDropDownOpen = false;
                page.Show();
                Lay(window);
                Assert.NotSame(combo, Combo("Lo que lleva el extremo"));
                Assert.Equal(1, Combo("Lo que lleva el extremo").SelectedIndex);

                // A template the drawing does not have goes from the list when the beam lets it go.
                rig.Page.Undo();
                rig.OpenFirst(SteelBeamTemplates.Follow(Start, new SteelBeamTemplate("T9", "De otro dibujo", Start.Content)));
                page.Show();
                Lay(window);
                var templates = Combo("Plantilla de la viga");
                Assert.Equal(new[] { "Ninguna", "De otro dibujo" }, templates.Items.Cast<MezzanineOption>().Select(option => option.Label).ToArray());
                templates.IsDropDownOpen = true;
                templates.SelectedIndex = 0;
                templates.IsDropDownOpen = false;
                Assert.Null(rig.Page.Beam.TemplateId);
                page.Show();
                Lay(window);
                Assert.Single(Combo("Plantilla de la viga").Items);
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
                rig.Window.OpenRack("VIG-1");
                Lay(window);
                Assert.Equal(Visibility.Visible, window.SteelBeamOfferPanel.Visibility);
                Click(Descendants<Button>(window.SteelBeamOfferPanel).Single(button => button.Name == "EditSteelBeamHereButton"));
                Assert.Equal("VIG-1", Assert.Single(rig.Door.Reads).RackId);
            });
        }
    }
}
