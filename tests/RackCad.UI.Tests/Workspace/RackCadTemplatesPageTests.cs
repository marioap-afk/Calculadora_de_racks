#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;
using static RackCad.UI.Tests.SelectiveTemplatesEditorTests;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-76: the page «Plantillas de dibujo» of the RackCad window over a drawing in memory that answers with the real rules of the commands
    /// (<see cref="DrawingTemplatesRules"/>): the list, one template, its changes, and the update of every rack that uses it, all or none.
    /// Generic sample racks, no data of a client.
    /// </summary>
    public sealed partial class RackCadTemplatesPageTests
    {
        /// <summary>The door of the Plugin over a drawing in memory: its register of templates and its Selectivo racks.</summary>
        private class DrawingDoor : IRackCadSelectiveDoorPort, IRackCadTemplatesDoorPort
        {
            public DrawingTemplatesRegister Register { get; set; } = DrawingTemplatesRegister.Empty;

            public List<TemplateRackSource> Racks { get; } = new();

            public List<TemplatesDoorRequest> Reads { get; } = new();

            public List<TemplatesDoorWrite> Writes { get; } = new();

            public List<RackDoorRequest> SelectiveReads { get; } = new();

            public List<SelectiveDoorWrite> SelectiveWrites { get; } = new();

            public List<RackDoorRequest> DynamicReads { get; } = new();

            public ProjectVariablesReadResult Variables { get; set; } = ProjectVariablesReadResult.Absent();

            public List<long> Abandoned { get; } = new();

            public RackCadClassicResult Answer { get; set; } = RackCadClassicResult.Started();

            public event Action<RackDesignRead>? DesignRead;

            public event Action<RackDesignWritten>? DesignWritten;

            public event Action<long>? RequestStarted;

            protected void Started(long requestId) => RequestStarted?.Invoke(requestId);

            public event Action<SelectiveDesignRead>? SelectiveRead;

            public event Action<TemplatesDoorRead>? TemplatesRead;

            public event Action<TemplatesDoorWritten>? TemplatesWritten;

            public RackCadClassicResult RequestDesign(RackDoorRequest request)
            {
                DynamicReads.Add(request);
                return Answer;
            }

            public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write) => Answer;

            public RackCadClassicResult RequestSelectiveDesign(RackDoorRequest request)
            {
                SelectiveReads.Add(request);
                return Answer;
            }

            public RackCadClassicResult RequestSelectiveUpdate(SelectiveDoorWrite write)
            {
                SelectiveWrites.Add(write);
                return Answer;
            }

            public RackCadClassicResult RequestTemplates(TemplatesDoorRequest request)
            {
                Reads.Add(request);
                return Answer;
            }

            public RackCadClassicResult RequestTemplatesWrite(TemplatesDoorWrite write)
            {
                Writes.Add(write);
                return Answer;
            }

            public void Abandon(long requestId) => Abandoned.Add(requestId);

            public void Put(string rackId, string name, SelectivePalletDesign design)
            {
                Racks.RemoveAll(r => r.RackId == rackId);
                Racks.Add(new TemplateRackSource(rackId, name, Store.Serialize(SelectivePalletDesignDocument.From(design, rackId, name))));
            }

            // I-76: a Dinámico of the drawing, as its envelope holds it.
            public void PutDynamic(string rackId, string name, DynamicRackDesign design)
            {
                Racks.RemoveAll(r => r.RackId == rackId);
                Racks.Add(new TemplateRackSource(rackId, name, new RackProjectStore().Serialize(RackProject.ForDynamic(design)), RackEmbedDocument.KindDynamic));
            }

            public DynamicRackDesign DynamicDesign(string rackId) => new RackProjectStore().Deserialize(Racks.Single(r => r.RackId == rackId).DesignJson).DynamicDesign;

            public SelectivePalletDesign Design(string rackId) => Store.Deserialize(Racks.Single(r => r.RackId == rackId).DesignJson).ToDomain();

            public DrawingTemplatesSnapshot Snapshot() => DrawingTemplatesRules.Read(Register, Racks, Variables, UiSupport.LoadCatalogSafe());

            // RACKPLANTILLASLEER
            public void AnswerRead() => TemplatesRead?.Invoke(new TemplatesDoorRead(Reads.Last().RequestId, Snapshot()));

            public void AnswerRead(DrawingTemplatesSnapshot snapshot) => TemplatesRead?.Invoke(new TemplatesDoorRead(Reads.Last().RequestId, snapshot));

            // RACKPLANTILLASAPLICAR
            public void AnswerWrite()
            {
                var write = Writes.Last();
                RequestStarted?.Invoke(write.RequestId);
                var plan = DrawingTemplatesRules.PlanWrite(Register, Racks, Variables, UiSupport.LoadCatalogSafe(), write);
                if (!plan.CanWrite)
                {
                    TemplatesWritten?.Invoke(new TemplatesDoorWritten(write.RequestId, false, plan.Reason) { Problems = plan.Problems });
                    return;
                }

                Register = DrawingTemplatesRegister.Parse(plan.RegisterJson);
                foreach (var item in plan.Racks)
                {
                    if (item.Dynamic != null) PutDynamic(item.RackId, item.Name, item.Dynamic.Design);
                    else Put(item.RackId, item.Name, item.Selective.Design);
                }

                TemplatesWritten?.Invoke(new TemplatesDoorWritten(write.RequestId, true, plan.DoneText, plan.Racks.Select(r => r.RackId).ToList()));
            }

            public void AnswerSelectiveRead()
            {
                var request = SelectiveReads.Last();
                var read = RackDoorRules.AnswerForSelectiveOpen(request.RequestId, request.RackId, RackEmbedDocument.KindSelective,
                    Racks.Single(r => r.RackId == request.RackId).DesignJson, Variables);
                SelectiveRead?.Invoke(read with
                {
                    LinkedOptions = null,
                    Templates = DrawingTemplatesRules.Offered(Register, Racks, Variables),
                    SystemTemplates = DrawingTemplatesRules.OfferedSystems(Register, Racks, Variables),
                });
            }

            // RACKDINAMICOABRIR, with the templates of the drawing (I-76)
            public void AnswerDynamicRead()
            {
                var request = DynamicReads.Last();
                var rack = Racks.Single(r => r.RackId == request.RackId);
                DesignRead?.Invoke(new RackDesignRead(request.RequestId, rack.RackId, true, RackEmbedDocument.KindDynamic, rack.Name, rack.DesignJson, null)
                {
                    Templates = DrawingTemplatesRules.Offered(Register, Racks, Variables),
                });
            }

            public void AnswerSelectiveWrite()
            {
                var write = SelectiveWrites.Last();
                Put(write.RackId, Racks.Single(r => r.RackId == write.RackId).Name, write.Design);
                DesignWritten?.Invoke(new RackDesignWritten(write.RequestId, write.RackId, true, "Escrito.", Confirmed: Confirmed(write)));
            }
        }

        private sealed class Rig
        {
            public Rig(params (string Id, string Name, SelectivePalletDesign Design)[] racks) : this(new DrawingDoor(), racks)
            {
            }

            public Rig(DrawingDoor door, params (string Id, string Name, SelectivePalletDesign Design)[] racks)
            {
                Door = door;
                foreach (var (id, name, design) in racks) Door.Put(id, name, design);
                Host = new WorkspacePortDouble { Snapshot = WorkspacePanelFixtures.Ready(session: 7) };
                Summary = new WorkspaceBrowserSummaryPortDouble
                {
                    ListResponder = (_, _) => BrowserRackList.Ready(racks.Select(r => new BrowserRackListEntry(r.Id, r.Name, "selective", new[] { "frontal" })).ToArray()),
                };
                Window = new RackCadWindowViewModel(new WorkspacePanelViewModel(Host, _ => { }, new WorkspaceNavigationPortDouble(), Summary, new WorkspacePilotEditPortDouble()),
                    null, null, Door, UiSupport.LoadCatalogSafe);
                Window.Refresh();
            }

            public DrawingDoor Door { get; }

            public WorkspacePortDouble Host { get; }

            public WorkspaceBrowserSummaryPortDouble Summary { get; }

            public RackCadWindowViewModel Window { get; }

            public TemplatesPageViewModel Show()
            {
                Window.ShowPage(RackCadWindowPage.Plantillas);
                Door.AnswerRead();
                var page = Window.TemplatesPage!;
                Assert.True(page.IsLoaded, page.ReadText + page.Message);
                return page;
            }

            public TemplatesPageViewModel ShowTemplate(string id = ReinforcedId)
            {
                var page = Show();
                page.Open(id);
                Assert.True(page.IsDetail, page.Message);
                return page;
            }

            // I-76: a Dinámico joins the drawing and the list of racks.
            public void AddDynamic(string rackId, string name, DynamicRackDesign design)
            {
                Door.PutDynamic(rackId, name, design);
                Summary.ListResponder = (_, _) => BrowserRackList.Ready(Door.Racks.Select(r => new BrowserRackListEntry(r.RackId, r.Name, r.Kind, new[] { "frontal" })).ToArray());
                Window.Refresh();
            }

            public DynamicEditorViewModel EditDynamicHere(string rackId)
            {
                Window.OpenRack(rackId);
                Window.EditDynamicHere();
                Door.AnswerDynamicRead();
                return Window.ActiveDynamicEditor!;
            }

            public SelectiveEditorViewModel EditHere(string rackId)
            {
                Window.OpenRack(rackId);
                Window.EditSelectiveHere();
                Door.AnswerSelectiveRead();
                return Window.ActiveSelectiveEditor!;
            }
        }

        private static SelectivePalletDesign With(DrawingCabeceraTemplate template, params int[] posts)
        {
            var design = Structure();
            design.CabeceraTemplates.Add(template);
            design.PostCabeceraTemplateIds.Add(Enumerable.Range(0, 3).Select(p => posts.Length == 0 || posts.Contains(p) ? template.Id : null).ToList());
            return design;
        }

        /// <summary>Two racks with the same template (SEL-2 only in its ends), and one that uses none.</summary>
        private static Rig TwoRacks() => new Rig(("SEL-1", "Selectivo A", With(Reinforced())), ("SEL-2", "Selectivo B", With(Reinforced(), 0, 2)), ("SEL-3", "Selectivo C", Structure()));

        // «Modificar cabecera…»: a height typed in the editor of cabeceras, applied to the template.
        private static void ChangeHeight(TemplatesPageViewModel page, string height)
        {
            page.Modify();
            var editor = page.Cabecera!;
            Write(editor.Essentials.OfType<DynamicFieldItem>().Single(f => f.Key == "alto"), height);
            if (editor.IsRegenOpen) editor.ConfirmRegen(true); // another height regenerates the panels of its own
            editor.Apply();
            Assert.Null(page.Cabecera);
        }

        // ------------------------------------------------------------------ the section and the list

        [Fact]
        public void TheSectionExistsOnlyWithItsDoorAndReadsTheDrawingWhenItIsShown()
        {
            var rig = TwoRacks();

            Assert.Equal(new[] { "Nuevo", "Variables", "Plantillas de dibujo", "BOM y lista de racks", "Almacén", "Biblioteca de diseños", "Configuración" }, rig.Window.Sections.Select(s => s.Label));
            Assert.Empty(rig.Door.Reads);

            rig.Window.ShowPage(RackCadWindowPage.Plantillas);
            var page = rig.Window.TemplatesPage!;
            Assert.True(page.IsReading);
            Assert.Contains("lea las plantillas", rig.Window.WaitingText);
            rig.Door.AnswerRead();

            Assert.False(rig.Window.IsWaitingForAutoCad);
            var row = Assert.Single(page.Rows);
            Assert.Equal("Cabecera reforzada", row.Name);
            Assert.StartsWith("240 in · ", row.What);
            Assert.Equal("2 racks", row.Uses);
            Assert.Equal("Al día", row.State);
            Assert.Empty(page.EmptyText);

            page.Search = "otra";
            Assert.Empty(page.Rows);
            Assert.Equal("Ninguna plantilla coincide con la búsqueda.", page.EmptyText);

            // Shown again: read again. A drawing without templates says how to make one.
            rig.Door.Racks.Clear();
            rig.Window.ShowPage(RackCadWindowPage.Nuevo);
            rig.Window.ShowPage(RackCadWindowPage.Plantillas);
            Assert.Equal(2, rig.Door.Reads.Count);
            rig.Door.AnswerRead();
            page.Search = string.Empty;
            Assert.Contains("todavía no tiene plantillas", page.EmptyText);
        }

        [Fact]
        public void ADrawingThatCannotBeReadSaysWhyAndCanBeReadAgain()
        {
            var rig = TwoRacks();
            rig.Window.ShowPage(RackCadWindowPage.Plantillas);
            rig.Door.AnswerRead(DrawingTemplatesSnapshot.Unreadable("El registro está dañado."));

            var page = rig.Window.TemplatesPage!;
            Assert.Equal("El registro está dañado.", page.ReadText);
            Assert.True(page.ShowReadButton);
            Assert.False(page.CanEdit);
            rig.Window.Refresh();
            Assert.Single(rig.Door.Reads); // it never insists by itself

            page.RequestRead();
            rig.Door.AnswerRead();
            Assert.True(page.CanEdit);
            Assert.Empty(page.ReadText);
        }

        [Fact]
        public void ATemplateSaysWhatItCarriesAndWhereItIsUsed()
        {
            var rig = TwoRacks();
            var page = rig.ShowTemplate();

            Assert.Equal("Cabecera reforzada", page.Name);
            Assert.Equal("Cabecera · 2 racks", page.Caption);
            Assert.Equal("Al día", page.State);
            Assert.Equal("240 in", page.Facts.Single(f => f.Label == "Alto").Value);
            Assert.Contains("1 celosía en X", page.Facts.Single(f => f.Label == "Paneles").Value);
            Assert.Equal(new[] { "Selectivo A · P1 a P3 · Al día", "Selectivo B · P1, P3 · Al día" }, page.Uses.Select(u => u.Rack + " · " + u.Where + " · " + u.State));
            Assert.NotNull(page.Preview);
            Assert.False(page.CanUpdate);
            Assert.False(page.IsDirty);
            Assert.DoesNotContain(page.Facts, f => f.Label.Contains("Fondo", StringComparison.OrdinalIgnoreCase));

            page.OpenRack("SEL-2");
            Assert.Equal("SEL-2", rig.Window.RackList.Groups.SelectMany(g => g.Items).Single(i => i.IsActive).RackId);
            Assert.Equal(RackCadWindowPage.Rack, rig.Window.Page);
        }

        // ------------------------------------------------------------------ the changes and the update

        [Fact]
        public void AChangeStaysInThePageUntilEveryRackIsUpdatedInOneWrite()
        {
            var rig = TwoRacks();
            var page = rig.ShowTemplate();

            ChangeHeight(page, "250");

            Assert.Equal("Modificada", page.State);
            Assert.True(page.IsDirty);
            Assert.StartsWith("El dibujo todavía no cambia. Cambios: Alto: 240 in → 250 in", page.ChangesText);
            Assert.Equal("Actualizar 2 racks…", page.UpdateLabel);
            Assert.All(page.Uses, u => Assert.Equal(("Por actualizar", true), (u.State, u.IsOld)));
            Assert.Equal("Plantillas de dibujo", rig.Window.UnwrittenWorkOf(page.Session));
            Assert.Empty(rig.Door.Writes);

            // The change survives another page and the read that follows.
            rig.Window.ShowPage(RackCadWindowPage.Nuevo);
            page = rig.Show();
            Assert.Equal("Modificada", page.State);

            page.AskUpdate();
            Assert.True(page.IsAskingUpdate);
            Assert.Equal(new[] { "Selectivo A: Se actualiza", "Selectivo B: Se actualiza" }, page.UpdateRows.Select(r => r.Rack + ": " + r.Result));
            Assert.Equal("Actualizar 2 racks", page.ConfirmLabel);
            page.Confirm();

            var write = Assert.Single(rig.Door.Writes);
            Assert.Equal(250.0, write.Template.Cabecera.Height);
            Assert.True(page.IsWriting);
            Assert.False(page.CanEdit);
            Assert.Contains("escriba la plantilla", rig.Window.WaitingText);

            rig.Door.AnswerWrite();
            Assert.Contains("se actualizaron 2 racks", page.Message);
            Assert.False(page.MessageIsError);
            Assert.Equal(3, rig.Door.Reads.Count); // the page reads what it wrote
            rig.Door.AnswerRead();

            Assert.Equal("Al día", page.State);
            Assert.False(page.IsDirty);
            Assert.Null(rig.Window.UnwrittenWorkOf(page.Session));
            Assert.All(new[] { "SEL-1", "SEL-2" }, id => Assert.Equal(250.0, rig.Door.Design(id).CabeceraTemplates.Single().Cabecera.Height));
            Assert.Equal(new string?[] { ReinforcedId, null, ReinforcedId }, rig.Door.Design("SEL-2").PostCabeceraTemplateIds[0].Select(id => string.IsNullOrEmpty(id) ? null : id));
            Assert.Contains("se actualizaron 2 racks", page.Message); // the answer is still there after the read
            Assert.All(page.Uses, u => Assert.Equal(("Al día", false), (u.State, u.IsOld)));
        }

        [Fact]
        public void WhatTheLastWriteSaidGoesWithTheNextChangeAndWithTheNextReadTheUserAsksFor()
        {
            var rig = TwoRacks();
            var page = rig.ShowTemplate();
            void Update()
            {
                page.AskUpdate();
                page.Confirm();
                rig.Door.AnswerWrite();
                rig.Door.AnswerRead();
                Assert.Contains("se actualizaron 2 racks", page.Message);
            }

            page.IsEachPostHeight = true;
            Update();
            page.IsFixedHeight = true; // a new change: the message was about the one before
            Assert.Empty(page.Message);

            Update();
            page.RequestRead(); // after a «U», the drawing is not the one the message tells
            Assert.Empty(page.Message);
            rig.Door.AnswerRead();
            Assert.Empty(page.Message);
        }

        [Fact]
        public void WhyThePageCouldNotReadGoesWhenItReads()
        {
            var rig = TwoRacks();
            rig.Door.Answer = RackCadClassicResult.Without(RackCadClassicStatus.Busy, "AutoCAD está ocupado.");
            rig.Window.ShowPage(RackCadWindowPage.Plantillas);
            var page = rig.Window.TemplatesPage!;
            Assert.True(page.MessageIsError);
            Assert.NotEmpty(page.Message);

            rig.Door.Answer = RackCadClassicResult.Started();
            rig.Window.Refresh(); // the window reads by itself when AutoCAD is free
            rig.Door.AnswerRead();

            Assert.Single(page.Rows);
            Assert.Empty(page.Message);
            Assert.False(page.MessageIsError);
        }

        [Fact]
        public void TheHeightIsTheOneOfTheTemplateOrTheOneEachPostCalculates()
        {
            var rig = TwoRacks();
            var page = rig.ShowTemplate();
            Assert.True(page.IsFixedHeight);

            page.IsEachPostHeight = true;

            Assert.False(page.IsFixedHeight);
            Assert.Contains("Alto: 240 in → Alto de cada poste", page.ChangesText);
            Assert.Contains("Los paneles que ves son los de 240 in", page.FactsNote); // each post has its own
            page.AskUpdate();
            page.Confirm();
            rig.Door.AnswerWrite();
            rig.Door.AnswerRead();
            Assert.True(rig.Door.Design("SEL-1").CabeceraTemplates.Single().EachPostHeight);
            Assert.Equal("Al día", page.State);

            // Back to what the drawing has: nothing to write.
            page.IsFixedHeight = true;
            Assert.True(page.IsDirty);
            page.IsEachPostHeight = true;
            Assert.False(page.IsDirty);
            page.IsFixedHeight = true;
            page.Discard();
            Assert.True(page.IsEachPostHeight);
            Assert.False(page.IsDirty);
        }

        [Fact]
        public void ARackWhereTheTemplateIsTooLowStopsTheUpdateUnlessItKeepsItsOwn()
        {
            var tall = With(Reinforced());
            tall.Bays[0] = Bay(5);
            var rig = new Rig(("SEL-1", "Selectivo A", With(Reinforced())), ("SEL-2", "Selectivo alto", tall));
            var page = rig.ShowTemplate();
            ChangeHeight(page, "220");

            page.AskUpdate();

            var low = page.UpdateRows.Single(r => r.Rack == "Selectivo alto");
            Assert.True(low.HasProblem);
            Assert.Contains("no llega al último nivel en P1, P2", low.Problem);
            Assert.Equal("No se puede actualizar", low.Result);
            Assert.False(page.CanConfirm);
            page.Confirm();
            Assert.Empty(rig.Door.Writes);

            low.KeepsOwn = true;
            Assert.Equal("Se queda como está, con una cabecera propia", low.Result);
            Assert.True(page.CanConfirm);
            page.Confirm();
            Assert.Equal(new[] { "SEL-2" }, Assert.Single(rig.Door.Writes).KeepOwnRackIds);
            rig.Door.AnswerWrite();
            rig.Door.AnswerRead();

            Assert.Equal("Selectivo A", Assert.Single(page.Uses).Rack);
            var kept = rig.Door.Design("SEL-2");
            Assert.Empty(kept.CabeceraTemplates);
            Assert.Equal(240.0, kept.PostCabeceras[0].Height);
        }

        [Fact]
        public void ARackWithChangesNotWrittenBlocksTheUpdateAndACleanOneIsMarked()
        {
            var rig = TwoRacks();
            var clean = rig.EditHere("SEL-1");
            var changed = rig.EditHere("SEL-2");
            changed.PostRows[1].Cabeceras[0].Use.SelectedValue = ReinforcedKey;
            Assert.True(changed.IsDirty);
            var page = rig.ShowTemplate();
            ChangeHeight(page, "250");

            Assert.False(page.CanUpdate);
            Assert.Contains("Selectivo B tiene cambios sin escribir", page.UpdateBlockedText);
            page.AskUpdate();
            Assert.False(page.IsAsking);

            changed.Discard();
            Assert.Empty(page.UpdateBlockedText);
            page.AskUpdate();
            page.Confirm();
            rig.Door.AnswerWrite();

            Assert.Contains("El editor de Selectivo A, Selectivo B muestra lo que había antes", page.Message);
            Assert.True(clean.DrawingChange.IsChanged);
            rig.Door.AnswerRead();
        }

        // ------------------------------------------------------------------ new, duplicate, rename, delete

        [Fact]
        public void ANewTemplateIsSavedAloneAndTheRacksCanChooseIt()
        {
            var rig = new Rig(("SEL-1", "Selectivo A", Structure()));
            var editor = rig.EditHere("SEL-1");
            Assert.Equal(new[] { "Calculada", "Propia, solo aquí" }, editor.PostRows[0].Cabeceras[0].Use.Options.Select(o => o.Label));
            var page = rig.Show();

            page.AskNew();
            page.Confirm();
            Assert.Equal("Escribe un nombre para la plantilla.", page.QuestionError);
            page.QuestionName = "Cabecera doble";
            Assert.Empty(page.QuestionError);
            page.Confirm();

            Assert.False(page.IsAsking);
            Assert.Equal("Nueva", page.State);
            Assert.True(page.IsEachPostHeight);
            Assert.Equal("Esta plantilla todavía no está en el dibujo.", page.ChangesText);
            Assert.Equal("Guardar en el dibujo", page.UpdateLabel);
            page.AskUpdate(); // no rack to change: nothing to ask
            var id = Assert.Single(rig.Door.Writes).Template.Id;
            rig.Door.AnswerWrite();
            rig.Door.AnswerRead();

            Assert.Equal("Al día", page.State);
            Assert.StartsWith("Ningún rack la usa todavía. Abre un rack", page.UnusedText); // it is saved: the next step is the rack
            Assert.Equal(new[] { "Calculada", "Cabecera doble", "Propia, solo aquí" }, editor.PostRows[0].Cabeceras[0].Use.Options.Select(o => o.Label));

            // And a rack uses it: its own «Actualizar» writes it.
            editor.PostRows[0].Cabeceras[0].Use.SelectedValue = "tpl:" + id.ToUpperInvariant();
            editor.RequestWrite();
            rig.Door.AnswerSelectiveWrite();
            Assert.Contains("cambió desde que se leyó", page.ReadText);
            rig.Window.ShowPage(RackCadWindowPage.Nuevo);
            Assert.Equal("Selectivo A", Assert.Single(rig.ShowTemplate(id).Uses).Rack);
        }

        [Fact]
        public void AStructuralTemplateStartsFromItsStandardCabecera()
        {
            var page = new Rig(("SEL-1", "Selectivo A", Structure())).Show();
            page.AskNew();
            page.QuestionName = "Estructural";
            page.From.SelectedValue = "std:estructural";
            page.Confirm();

            Assert.Equal(string.Empty, page.QuestionError);
            Assert.Equal("Estructural atornillada", page.Facts.Single(f => f.Label == "Tipo").Value);
            Assert.DoesNotContain(page.Facts, f => f.Label == "Refuerzo");
            Assert.Equal("Los de cada rack", page.Facts.Single(f => f.Label == "Postes").Value);
            Assert.Contains("El fondo y el poste los pone cada rack", page.FactsNote);
        }

        [Fact]
        public void ARackThatGrewAboveItsTemplateSaysSo()
        {
            var template = Reinforced();
            var design = With(template);
            foreach (var bay in design.Bays)
                while (bay.Levels.Count < 8) bay.Levels.Add(bay.Levels[bay.Levels.Count - 1]);
            var page = new Rig(("SEL-1", "Selectivo A", design), ("SEL-2", "Selectivo B", With(template))).ShowTemplate();

            Assert.Equal(new[] { "No llega al último nivel en P1 a P3", "Al día" }, page.Uses.Select(u => u.State));
            Assert.Equal(new[] { true, false }, page.Uses.Select(u => u.IsOld));
        }

        [Fact]
        public void DuplicateAndRenameKeepTheLinkOfTheRacks()
        {
            var rig = TwoRacks();
            var page = rig.ShowTemplate();

            page.AskDuplicate();
            Assert.Equal("Cabecera reforzada (copia)", page.QuestionName);
            page.Confirm();
            Assert.Equal("Nueva", page.State);
            Assert.Equal("240 in", page.Facts.Single(f => f.Label == "Alto").Value);
            page.Discard();
            Assert.False(page.IsDetail);

            page.Open(ReinforcedId);
            page.AskRename();
            page.QuestionName = "Reforzada de 240";
            page.Confirm();
            Assert.Contains("Nombre: Cabecera reforzada → Reforzada de 240", page.ChangesText);
            Assert.Equal("Guardar en el dibujo", page.UpdateLabel); // no rack is redrawn for a name
            page.AskUpdate();
            rig.Door.AnswerWrite();
            rig.Door.AnswerRead();

            Assert.Equal("Reforzada de 240", page.Name);
            Assert.Equal(2, page.Uses.Count);
            Assert.Equal("Al día", page.State);
        }

        [Fact]
        public void DeletingATemplateInUseLeavesACopyInEachRackOrPutsAnother()
        {
            var rig = new Rig(("SEL-1", "Selectivo A", With(Reinforced())), ("SEL-2", "Selectivo B", With(Reinforced(230.0, "Cabecera simple", "t-2"))));
            var page = rig.ShowTemplate();

            page.AskDelete();
            Assert.Contains("1 rack", page.DeleteText);
            Assert.True(page.DeleteIsInUse);
            Assert.Equal("Cabecera simple", Assert.Single(page.Replacement.Options).Label);
            page.DeleteReplaces = true;
            page.Confirm();
            Assert.Equal("t-2", rig.Door.Writes.Last().ReplacementId);
            rig.Door.AnswerWrite();
            rig.Door.AnswerRead();

            Assert.True(page.IsList);
            Assert.Contains("eliminada", page.Message);
            Assert.False(page.MessageIsError);
            Assert.Equal("2 racks", Assert.Single(page.Rows).Uses);

            page.Open("t-2");
            page.AskDelete();
            Assert.False(page.CanReplace);
            page.Confirm();
            rig.Door.AnswerWrite();
            rig.Door.AnswerRead();

            Assert.Empty(page.Rows);
            Assert.Empty(rig.Door.Design("SEL-1").CabeceraTemplates);
            Assert.Equal(230.0, rig.Door.Design("SEL-1").PostCabeceras[0].Height);
        }

        [Fact]
        public void AReplacementThatIsTooLowForARackIsNotPut()
        {
            var tall = With(Reinforced(300.0));
            tall.Bays[0] = Bay(5);
            var rig = new Rig(("SEL-1", "Selectivo alto", tall), ("SEL-2", "Selectivo B", With(Reinforced(230.0, "Cabecera simple", "t-2"))));
            var page = rig.ShowTemplate();
            page.AskDelete();
            page.DeleteReplaces = true;

            page.Confirm();

            Assert.Equal("«Cabecera simple» mide 230 in y no llega al último nivel en Selectivo alto (P1, P2). Elige otra, o deja en cada rack su propia copia.", page.QuestionError);
            Assert.Empty(rig.Door.Writes);
            page.DeleteReplaces = false;
            page.Confirm();
            Assert.Null(Assert.Single(rig.Door.Writes).ReplacementId);
        }

        // ------------------------------------------------------------------ what goes wrong

        [Fact]
        public void AWriteOverADrawingThatChangedWritesNothingAndKeepsTheChanges()
        {
            var rig = TwoRacks();
            var page = rig.ShowTemplate();
            ChangeHeight(page, "250");
            rig.Door.Put("SEL-4", "Selectivo D", With(Reinforced()));

            page.AskUpdate();
            page.Confirm();
            rig.Door.AnswerWrite();

            Assert.True(page.MessageIsError);
            Assert.Equal(DrawingTemplatesRules.ChangedText, page.Message);
            rig.Door.AnswerRead(); // and the page reads what there is now
            Assert.Equal("Modificada", page.State);
            Assert.Equal("Actualizar 3 racks…", page.UpdateLabel);
            Assert.Equal(240.0, rig.Door.Design("SEL-1").CabeceraTemplates.Single().Cabecera.Height);
        }

        [Fact]
        public void ABusyAutoCadOrAStoppedWaitLoseNothing()
        {
            var rig = TwoRacks();
            var page = rig.ShowTemplate();
            ChangeHeight(page, "250");

            rig.Door.Answer = RackCadClassicResult.Without(RackCadClassicStatus.Busy, "AutoCAD está ocupado.");
            page.AskUpdate();
            page.Confirm();
            Assert.True(page.MessageIsError);
            Assert.False(page.IsWriting);
            Assert.Equal("Modificada", page.State);
            Assert.True(page.CanUpdate);

            rig.Door.Answer = RackCadClassicResult.Started();
            page.AskUpdate();
            page.Confirm();
            rig.Window.StopWaiting();
            Assert.Contains("no escribirá nada", page.Message);
            Assert.Equal(rig.Door.Writes.Last().RequestId, Assert.Single(rig.Door.Abandoned));
            Assert.False(page.IsWriting);
            Assert.Equal("Modificada", page.State);

            // The read that follows a write is refused while its command still runs: the page reads when the window presents the drawing again.
            page.AskUpdate();
            page.Confirm();
            rig.Door.Answer = RackCadClassicResult.Without(RackCadClassicStatus.Busy, "AutoCAD está ocupado.");
            rig.Door.AnswerWrite();
            Assert.Contains("se actualizaron 2 racks", page.Message);
            Assert.False(page.MessageIsError);
            Assert.False(page.CanEdit);
            rig.Door.Answer = RackCadClassicResult.Started();
            rig.Window.Refresh();
            rig.Door.AnswerRead();
            Assert.Equal("Al día", page.State);
            Assert.True(page.CanEdit);
        }

        [Fact]
        public void AClosedDrawingSaysThatItsChangesWereLost()
        {
            var rig = TwoRacks();
            ChangeHeight(rig.ShowTemplate(), "250");

            rig.Summary.Dead.Add(new SessionId(7));
            rig.Host.Snapshot = WorkspacePanelFixtures.Ready(session: 8);
            rig.Window.Refresh();

            Assert.Contains("«Plantillas de dibujo»", rig.Window.ActionMessage);
        }

        // ------------------------------------------------------------------ the editors of the racks

        [Fact]
        public void ARackShowsItsTemplateInThePageAndTheOnesMadeInItReachTheDrawing()
        {
            var rig = new Rig(("SEL-1", "Selectivo A", With(Reinforced(), 0)), ("SEL-2", "Selectivo B", Structure()));
            var other = rig.EditHere("SEL-2");
            var editor = rig.EditHere("SEL-1");

            editor.SeeTemplate(0, 0);
            Assert.Equal(RackCadWindowPage.Plantillas, rig.Window.Page);
            rig.Door.AnswerRead();
            Assert.Equal("Cabecera reforzada", rig.Window.TemplatesPage!.Name);

            editor.AskMakeTemplate(0, 1);
            editor.NewTemplateName = "De P2";
            editor.ConfirmMakeTemplate();
            editor.RequestWrite();
            rig.Door.AnswerSelectiveWrite();

            Assert.Contains("De P2", other.PostRows[0].Cabeceras[0].Use.Options.Select(o => o.Label));
            rig.Window.ShowPage(RackCadWindowPage.Nuevo);
            Assert.Equal(new[] { "Cabecera reforzada", "De P2" }, DrawingNames(rig));
        }

        private static IEnumerable<string> DrawingNames(Rig rig)
        {
            var page = rig.Show();
            page.ShowList();
            return page.Rows.Select(r => r.Name);
        }

        // ------------------------------------------------------------------ I-76: a Dinámico chooses one template for the whole rack

        private static DynamicRackDesign NewDynamic(DrawingCabeceraTemplate? template = null)
        {
            var store = new RackProjectStore();
            var design = store.Deserialize(store.Serialize(RackProject.ForDynamic(DynamicDraftEditor.CreateNew(UiSupport.LoadCatalogSafe()).Design))).DynamicDesign;
            design.CabeceraTemplate = template;
            return design;
        }

        [Fact]
        public void ADinamicoOpenedHereIsOfferedTheTemplatesOfTheDrawing()
        {
            var rig = TwoRacks();
            rig.AddDynamic("DIN-1", "Dinámico A", NewDynamic());

            var editor = rig.EditDynamicHere("DIN-1");

            var choice = editor.HeaderChoices.Single(c => c.Key == "cabeceraTemplate");
            Assert.Equal(new[] { "Calculadas", "Cabecera reforzada" }, choice.Options.Select(o => o.Label));
            choice.SelectedValue = ReinforcedKey;
            Assert.Equal(ReinforcedId, editor.RackTemplate?.Id);
            Assert.True(editor.IsDirty);
        }

        [Fact]
        public void ThePageUpdatesADinamicoThatUsesTheTemplate_AndMarksItsEditor()
        {
            var rig = TwoRacks();
            rig.AddDynamic("DIN-1", "Dinámico A", NewDynamic(Reinforced()));
            var editor = rig.EditDynamicHere("DIN-1");
            var page = rig.ShowTemplate();
            Assert.Contains(page.Uses, u => u.RackId == "DIN-1" && u.Where == "Todo el rack");

            ChangeHeight(page, "250");
            page.AskUpdate();
            page.Confirm();
            rig.Door.AnswerWrite();

            Assert.Equal(250.0, rig.Door.DynamicDesign("DIN-1").CabeceraTemplate.Cabecera.Height, 6);
            Assert.Contains("Dinámico A", page.Message);
            Assert.True(editor.DrawingChange.IsChanged);
            rig.Door.AnswerRead();
        }

        [Fact]
        public void ANewSelectivoIsOfferedTheTemplatesOfTheDrawing()
        {
            var rig = TwoRacks();

            rig.Window.ShowPage(RackCadWindowPage.Nuevo);
            rig.Window.StartNewSelective();
            Assert.Single(rig.Door.Reads); // nothing had told the window which there are
            rig.Door.AnswerRead();

            var editor = rig.Window.NewSelectiveEditor!;
            Assert.Contains("Cabecera reforzada", editor.PostRows[0].Cabeceras[0].Use.Options.Select(o => o.Label));
            editor.AskMakeTemplate(0, 0);
            editor.NewTemplateName = "Nueva";
            editor.ConfirmMakeTemplate();
            Assert.Contains("«Insertar en el dibujo…»", editor.Message); // a rack that is not in the drawing has no «Actualizar»
            Assert.Empty(rig.Window.ActionMessage);
            rig.Window.StartNewSelective();
            Assert.Single(rig.Door.Reads);
        }

        // ------------------------------------------------------------------ the view

        private static void Pump() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background);

        private static void Click(Button button)
        {
            Assert.True(button.IsVisible && button.IsEnabled, (button.Content as string) + " no se puede pulsar");
            button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Pump();
        }

        [Fact]
        public void TheViewGoesFromTheListToTheTemplateItsCabeceraAndItsQuestions()
        {
            StaTestRunner.Run(() =>
            {
                var rig = TwoRacks();
                var window = new RackCadWindowView(rig.Window);
                var shell = new Window { Content = window, Width = 1300, Height = 900, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
                shell.Show();
                try
                {
                    rig.Show();
                    Pump();
                    var view = window.TemplatesView!;
                    Assert.True(view.IsVisible);
                    Assert.Equal(new[] { "Cabecera reforzada", "240 in · " + view.ViewModel.Rows[0].What.Split(" · ")[1], "2 racks", "Al día" },
                        Descendants<TextBlock>(view.TemplateList).Where(t => t.IsVisible).Select(t => t.Text));

                    Click(Descendants<Button>(view.TemplateList).Single());
                    Assert.True(view.DetailPanel.IsVisible);
                    Assert.False(view.ListPanel.IsVisible);
                    Assert.False(view.UpdateButton.IsEnabled);
                    Assert.True(view.FixedHeightOption.IsChecked);

                    // «Modificar cabecera…» puts the editor of cabeceras in the place of the page, with the words of a template.
                    Click(view.ModifyButton);
                    var cabecera = view.CabeceraView!;
                    Assert.True(cabecera.IsVisible);
                    Assert.False(view.PagePanel.IsVisible);
                    Assert.DoesNotContain(Descendants<Button>(cabecera), b => b.IsVisible && b.Content is string text && text.StartsWith("Copiar", StringComparison.Ordinal));
                    cabecera.ViewModel.Back();
                    Pump();
                    Assert.True(view.PagePanel.IsVisible);

                    // The height mode, the question of the update and its list.
                    view.EachPostHeightOption.IsChecked = true;
                    Pump();
                    Assert.True(view.ViewModel.IsEachPostHeight);
                    Assert.Equal("Modificada", view.StateText.Text);
                    Click(view.UpdateButton);
                    Assert.True(view.QuestionPanel.IsVisible);
                    Assert.Contains("Selectivo B", Descendants<TextBlock>(view.UpdateList).Where(t => t.IsVisible).Select(t => t.Text));
                    Click(view.ConfirmButton);
                    rig.Door.AnswerWrite();
                    rig.Door.AnswerRead();
                    Pump();
                    Assert.False(view.QuestionPanel.IsVisible);
                    Assert.Equal("Al día", view.StateText.Text);

                    // «Nueva cabecera…»: the name has the focus and the list of where it starts from works with the mouse.
                    Click(view.BackButton);
                    Click(view.NewButton);
                    view.QuestionNameBox.Text = "Otra";
                    var from = Descendants<ComboBox>(view.FromHost).Single();
                    from.IsDropDownOpen = true;
                    Pump();
                    var item = Assert.IsType<ComboBoxItem>(from.ItemContainerGenerator.ContainerFromIndex(2));
                    item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
                    Pump();
                    Assert.Same(from, Descendants<ComboBox>(view.FromHost).Single());
                    Click(view.ConfirmButton);
                    Assert.Equal("Otra", view.NameText.Text);
                    Assert.Equal("Nueva", view.StateText.Text);
                    Assert.Contains(Descendants<TextBlock>(view.FactList), t => t.Text.Contains("celosía en X", StringComparison.Ordinal));
                    Assert.Equal("Plantillas de dibujo", AutomationProperties.GetName(view));
                }
                finally
                {
                    shell.Close();
                }
            });
        }
    }
}
