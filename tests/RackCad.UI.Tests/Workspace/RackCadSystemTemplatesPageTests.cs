#nullable enable
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveTemplatesEditorTests;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-76: the frente and level templates of Selectivo in the page «Plantillas de dibujo» and in the editor of a Selectivo (the Owner,
    /// 2026-12-14), over the same drawing in memory as the cabeceras. Generic sample racks, no data of a client.
    /// </summary>
    public sealed partial class RackCadTemplatesPageTests
    {
        private const string FrenteId = "f-1";

        private static DrawingSystemTemplate ThreeLevels(int levels = 3)
        {
            var template = new DrawingSystemTemplate { Id = FrenteId, Name = "Tres niveles", Kind = DrawingSystemTemplateKind.Frente, FloorBeam = true, FloorBeamRise = 4.0 };
            for (var i = 0; i < levels; i++) template.Levels.Add(Cell(40.0, 60.0));
            return template;
        }

        // The design with those fronts on the frente template, as the editor leaves it.
        private static SelectivePalletDesign WithFrente(SelectivePalletDesign design, params int[] fronts)
        {
            var draft = new SelectiveDraftEditor(UiSupport.LoadCatalogSafe());
            Assert.True(draft.LoadFrom(design, null, "A"), draft.LastError);
            var edit = draft.UseFrenteTemplate(fronts, ThreeLevels());
            Assert.False(edit.Refused, edit.Error);
            Assert.True(draft.Recompose(), draft.LastError);
            return draft.Design;
        }

        private static Rig SystemRacks() => new Rig(("SEL-1", "Selectivo A", WithFrente(Structure(), 0)), ("SEL-2", "Selectivo B", WithFrente(Structure(), 0, 1)),
            ("SEL-3", "Selectivo C", Structure()));

        private static void AnswerWriteAndRead(Rig rig)
        {
            var reads = rig.Door.Reads.Count;
            rig.Door.AnswerWrite();
            if (rig.Door.Reads.Count > reads) rig.Door.AnswerRead();
        }

        [Fact]
        public void Systems_ThePageListsTheFrenteTemplatesAndUpdatesEveryRackThatUsesOne()
        {
            var rig = SystemRacks();
            var page = rig.Show();
            var systems = page.Systems;

            var row = Assert.Single(systems.FrenteRows);
            Assert.Equal("Tres niveles", row.Name);
            Assert.Equal("2 racks", row.Uses);
            Assert.Equal("Al día", row.State);
            Assert.Empty(systems.NivelRows);
            Assert.Contains("Ninguna todavía", systems.NivelEmptyText);

            page.OpenSystem(FrenteId);
            Assert.True(systems.IsDetail);
            Assert.True(page.IsAnyDetail);
            Assert.False(page.IsDetail);
            Assert.Equal("Frente · 3 niveles · 2 racks", systems.Caption);
            Assert.Equal(new[] { "N3", "N2", "N1" }, systems.LevelRows.Select(r => r.Label));
            Assert.Equal("F1", systems.Uses.Single(u => u.RackId == "SEL-1").Where);

            // A value of the top level: a draft, and the drawing does not change yet.
            systems.LevelRows[0].Count = "3";
            Assert.Equal("Modificada", systems.State);
            Assert.Contains("El dibujo todavía no cambia", systems.ChangesText);
            Assert.Empty(rig.Door.Writes);

            systems.AskUpdate();
            Assert.True(systems.IsAskingUpdate);
            Assert.Equal(2, systems.UpdateRows.Count);
            Assert.Equal("Actualizar 2 racks", systems.ConfirmLabel);
            systems.Confirm();
            AnswerWriteAndRead(rig);

            Assert.False(systems.IsAsking);
            Assert.Equal("Al día", systems.State);
            var design = rig.Door.Design("SEL-2");
            Assert.Equal(3, design.Bays[1].Levels[2].PalletCount);
            Assert.Equal(FrenteId, SelectiveSystemTemplates.FrenteOf(design, design.Bays[1])?.Id);
            Assert.Equal(2, rig.Door.Design("SEL-3").Bays[1].Levels[0].PalletCount); // it uses none
        }

        // I-78 L05: a mezzanine that takes the levels of a front from the template is no rack the page redraws, but it is not «ningún rack la usa» either.
        [Fact]
        public void Systems_TheMezzaninesThatTakeTheirLevelsFromAFrenteAreNamed()
        {
            var rack = MezzanineExample.Create(UiSupport.LoadCatalogSafe());
            var linked = rack with
            {
                Types = rack.Types.Select((type, at) => at > 0 ? type : type with
                {
                    Source = new MezzanineLevelSource(MezzanineSourceKind.Template, FrenteId, 0, "Plantilla «Tres niveles»"),
                }).ToList(),
            };
            TemplatesPageViewModel Opened(Rig rig)
            {
                rig.Door.Racks.Add(new TemplateRackSource("MEZ-1", "Norte", MezzanineDesign.JsonOf(linked), RackEmbedDocument.KindMezzanine));
                rig.Door.Register = DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.WithSystems(new[] { ThreeLevels() }));
                var shown = rig.Show();
                shown.OpenSystem(FrenteId);
                return shown;
            }

            var page = Opened(new Rig(("SEL-1", "Selectivo A", WithFrente(Structure(), 0))));
            Assert.Empty(page.Systems.UnusedText); // the Selectivo uses it
            page.Systems.AskDelete();
            Assert.Contains("1 rack", page.Systems.DeleteText);
            Assert.Contains("El mezzanine «Norte» toma de ella los niveles de un frente: sin ella se quedan los que ya tiene.", page.Systems.DeleteText);

            page = Opened(new Rig()); // only the mezzanine takes it
            Assert.Equal("El mezzanine «Norte» toma de ella los niveles de un frente: los pone al día cuando lo abres en su página.", page.Systems.UnusedText);
            page.Systems.AskDelete();
            Assert.False(page.Systems.DeleteIsInUse);
            Assert.StartsWith("El mezzanine «Norte»", page.Systems.DeleteText);
        }

        // I-88: the page lists the beam templates with the beams that follow them; they are changed in the page «Viga», which it opens.
        [Fact]
        public void TheBeamTemplatesAreListedAndOpenInThePageOfTheBeam()
        {
            var content = new SteelBeamContent { SectionId = "AISC-W-W21X44" };
            var rig = new Rig();
            var page = rig.Show();
            Assert.Empty(page.BeamRows);
            Assert.Contains("Guardar como plantilla…", page.BeamEmptyText);

            var beam = new SteelBeam { Name = "Viga 1", Length = 240, Content = content, TemplateId = "T1", TemplateName = "V-1" };
            rig.Door.Racks.Add(new TemplateRackSource("VIG-1", "Viga 1", SteelBeamDesign.JsonOf(beam), RackEmbedDocument.KindSteelBeam));
            rig.Door.Register = DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.WithBeams(new[] { new SteelBeamTemplate("T1", "V-1", content), new SteelBeamTemplate("T2", "Trabe", content with { CopeRadius = 1 }) }));
            rig.Window.ShowPage(RackCadWindowPage.Nuevo);
            page = rig.Show();
            Assert.Equal(new[] { ("Trabe", "No la usa ninguna viga"), ("V-1", "La usa 1 viga") }, page.BeamRows.Select(row => (row.Name, row.Uses)).ToArray());
            Assert.Equal("W21X44", page.BeamRows[0].What);
            page.Search = "trabe";
            Assert.Equal("Trabe", Assert.Single(page.BeamRows).Name);
            page.Search = "nada";
            Assert.Equal("Ninguna coincide con la búsqueda.", page.BeamEmptyText);

            page.OpenBeam("T2");
            Assert.True(rig.Window.IsSteelBeamPage);
            Assert.Equal(("T2", 1.0, false), (rig.Window.SteelBeam.Beam.TemplateId, rig.Window.SteelBeam.Beam.Content.CopeRadius, rig.Window.SteelBeam.IsEditing));

            // With a beam that is not in the drawing it does not take its place, and says it.
            rig.Window.SteelBeam.Change(one => one with { Length = 77 });
            page.OpenBeam("T1");
            Assert.Equal(("T2", 77.0), (rig.Window.SteelBeam.Beam.TemplateId, rig.Window.SteelBeam.Beam.Length));
            Assert.StartsWith("No se abrió la plantilla. ", rig.Window.ActionMessage);
        }

        // I-88: and the frame templates, which are changed in the page «Marco rígido»; the ones of its column and of its beam go with them.
        [Fact]
        public void TheFrameTemplatesAreListedAndOpenInThePageOfTheFrame()
        {
            var sections = RackCad.Application.StructuralSections.StructuralSectionCatalogSource.Load();
            var frame = SteelFrameEditing.Start(sections) with { Name = "Marco 1", TemplateId = "T1", TemplateName = "M-1" };
            var rig = new Rig();
            var page = rig.Show();
            Assert.Empty(page.FrameRows);
            Assert.Contains("«Nuevo» › «Marco rígido»", page.FrameEmptyText);

            rig.Door.Racks.Add(new TemplateRackSource("MAR-1", "Marco 1", SteelFrameDesign.JsonOf(frame), RackEmbedDocument.KindSteelFrame));
            var other = frame.Content with { Beam = new SteelBeamContent { SectionId = "AISC-W-W18X50" } };
            var register = DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.WithFrames(new[] { new SteelFrameTemplate("T1", "M-1", frame.Content), new SteelFrameTemplate("T2", "Tope", other) }));
            register = DrawingTemplatesRegister.Parse(register.WithColumns(new[] { new SteelColumnTemplate("K1", "C-1", new SteelColumnContent { SectionId = "AISC-W-W12X65" }) }));
            rig.Door.Register = DrawingTemplatesRegister.Parse(register.WithBeams(new[] { new SteelBeamTemplate("B1", "V-1", new SteelBeamContent { SectionId = "AISC-W-W21X44" }) }));
            rig.Window.ShowPage(RackCadWindowPage.Nuevo);
            page = rig.Show();
            Assert.Equal(new[] { ("M-1", "La usa 1 marco"), ("Tope", "No la usa ningún marco") }, page.FrameRows.Select(row => (row.Name, row.Uses)).ToArray());
            Assert.Contains("W18X50", page.FrameRows[1].What);
            Assert.Equal(("C-1", "V-1"), (Assert.Single(page.ColumnRows).Name, Assert.Single(page.BeamRows).Name)); // each list its own
            page.Search = "tope";
            Assert.Equal("Tope", Assert.Single(page.FrameRows).Name);
            page.Search = "nada";
            Assert.Equal("Ninguna coincide con la búsqueda.", page.FrameEmptyText);

            page.OpenFrame("T2");
            Assert.True(rig.Window.IsSteelFramePage);
            Assert.Equal(("T2", "AISC-W-W18X50", false), (rig.Window.SteelFrame.Frame.TemplateId, rig.Window.SteelFrame.Frame.Content.Beam.SectionId, rig.Window.SteelFrame.IsEditing));
            MezzanineList List(string name) => rig.Window.SteelFrame.Blocks.SelectMany(block => block.Cells).OfType<MezzanineList>().Single(list => list.Name == name);
            Assert.Contains(List("Columna del marco").Options, option => option.Label == "C-1 · W12X65");
            rig.Window.SteelFrame.Tab = SteelFramePageTab.Beam;
            Assert.Contains(List("Viga del marco").Options, option => option.Label == "V-1 · W21X44");
            Assert.False(rig.Window.SteelFrame.IsStale);
            // With a frame that is not in the drawing it does not take its place, and says it.
            rig.Window.SteelFrame.Change(one => one with { Span = 177 });
            page.OpenFrame("T1");
            Assert.Equal(("T2", 177.0), (rig.Window.SteelFrame.Frame.TemplateId, rig.Window.SteelFrame.Frame.Span));
            Assert.StartsWith("No se abrió la plantilla. ", rig.Window.ActionMessage);
        }

        // I-88: and the column templates, which are changed in the page «Columna».
        [Fact]
        public void TheColumnTemplatesAreListedAndOpenInThePageOfTheColumn()
        {
            var content = new SteelColumnContent { SectionId = "AISC-W-W12X65" };
            var rig = new Rig();
            var page = rig.Show();
            Assert.Empty(page.ColumnRows);
            Assert.Contains("«Nuevo» › «Columna»", page.ColumnEmptyText);

            var column = new SteelColumn { Name = "Columna 1", Height = 240, Content = content, TemplateId = "T1", TemplateName = "C-1" };
            rig.Door.Racks.Add(new TemplateRackSource("COL-1", "Columna 1", SteelColumnDesign.JsonOf(column), RackEmbedDocument.KindSteelColumn));
            var register = DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.WithColumns(new[] { new SteelColumnTemplate("T1", "C-1", content), new SteelColumnTemplate("T2", "Poste", content with { Rotation = 90 }) }));
            rig.Door.Register = DrawingTemplatesRegister.Parse(register.WithBeams(new[] { new SteelBeamTemplate("B1", "V-1", new SteelBeamContent { SectionId = "AISC-W-W21X44" }) }));
            rig.Window.ShowPage(RackCadWindowPage.Nuevo);
            page = rig.Show();
            Assert.Equal(new[] { ("C-1", "La usa 1 columna"), ("Poste", "No la usa ninguna columna") }, page.ColumnRows.Select(row => (row.Name, row.Uses)).ToArray());
            Assert.Equal("W12X65", page.ColumnRows[0].What);
            Assert.Equal("V-1", Assert.Single(page.BeamRows).Name); // each list its own
            page.Search = "poste";
            Assert.Equal("Poste", Assert.Single(page.ColumnRows).Name);
            page.Search = "nada";
            Assert.Equal("Ninguna coincide con la búsqueda.", page.ColumnEmptyText);

            page.OpenColumn("T2");
            Assert.True(rig.Window.IsSteelColumnPage);
            Assert.Equal(("T2", 90, false), (rig.Window.SteelColumn.Column.TemplateId, rig.Window.SteelColumn.Column.Content.Rotation, rig.Window.SteelColumn.IsEditing));

            // The beams of the drawing come with it, for the ones that arrive.
            rig.Window.SteelColumn.Tab = SteelColumnPageTab.Arrivals;
            rig.Window.SteelColumn.ChangeContent(one => one with { Arrivals = new[] { SteelColumnEditing.NewArrival(240, rig.Window.SteelColumn.Catalog) } });
            Assert.Contains(rig.Window.SteelColumn.Blocks.SelectMany(block => block.Cells).OfType<MezzanineList>().Single(list => list.Name == "Viga o plantilla que llega").Options, option => option.Label == "V-1 · W21X44");
            Assert.False(rig.Window.SteelColumn.IsStale);
            page.OpenColumn("T1"); // with a column that is not in the drawing it does not take its place, and says it
            Assert.Equal("T2", rig.Window.SteelColumn.Column.TemplateId);
            Assert.StartsWith("No se abrió la plantilla. ", rig.Window.ActionMessage);
        }

        [Fact]
        public void Systems_EachLevelSaysItsParrillaAndItsTope_AndANewLevelIsLikeTheTopOne()
        {
            var rig = SystemRacks();
            var page = rig.Show();
            var systems = page.Systems;
            page.OpenSystem(FrenteId);

            var top = systems.LevelRows[0];
            Assert.Equal(new[] { "Cada rack", "Con", "Sin", "Variable…" }, top.Parrilla.Options.Select(o => o.Label)); // «Variable…»: I-74 Lote 24
            Assert.Equal("Cada rack", top.Parrilla.Options.Single(o => o.Value == top.Parrilla.SelectedValue).Label);
            Assert.Equal("Parrilla de N3", top.Parrilla.Label);
            Assert.Equal("Tope de N3", top.Tope.Label);

            top.Parrilla.SelectedValue = top.Parrilla.Options.Single(o => o.Label == "Sin").Value;
            systems.LevelRows[1].Tope.SelectedValue = systems.LevelRows[1].Tope.Options.Single(o => o.Label == "Con").Value;
            Assert.Equal("Modificada", systems.State);
            Assert.Contains("N3: parrilla cada rack → sin", systems.ChangesText);
            Assert.Contains("N2: tope cada rack → con", systems.ChangesText);
            Assert.Empty(rig.Door.Writes);

            systems.AddLevel();
            Assert.Equal(new[] { "N4", "N3", "N2", "N1" }, systems.LevelRows.Select(r => r.Label));
            Assert.Equal("Sin", systems.LevelRows[0].Parrilla.Options.Single(o => o.Value == systems.LevelRows[0].Parrilla.SelectedValue).Label);

            // Without «larguero a piso», N1 rests on the floor: no larguero there, so nothing to choose.
            systems.FloorBeam = false;
            var floor = systems.LevelRows[^1];
            Assert.False(floor.Parrilla.IsEnabled);
            Assert.Equal(("Sin larguero", false), (floor.Parrilla.Options[0].Label, floor.Parrilla.IsEnabled)); // and «Variable…», which is not chosen there
            systems.FloorBeam = true;

            systems.AskUpdate();
            systems.Confirm();
            AnswerWriteAndRead(rig);

            Assert.Equal("Al día", systems.State);
            var design = rig.Door.Design("SEL-2");
            var used = SelectiveSystemTemplates.FrenteOf(design, design.Bays[1]);
            Assert.Equal(FrenteId, used?.Id);
            Assert.False(SelectiveSystemTemplates.SafetyAt(used, 2).Parrilla);
            Assert.False(SelectiveSystemTemplates.SafetyAt(used, 3).Parrilla);
            Assert.True(SelectiveSystemTemplates.SafetyAt(used, 1).Tope);
            Assert.Null(SelectiveSystemTemplates.SafetyAt(used, 0).Parrilla);
            Assert.Contains("parrilla y tope", systems.WhatText);
        }

        [Fact]
        public void Systems_ARackWhoseFixedCabeceraWouldNoLongerReachIsAskedAgain_AndCanStayAsItIs()
        {
            var rig = new Rig(("SEL-1", "Selectivo A", WithFrente(With(Reinforced()), 0)), ("SEL-2", "Selectivo B", WithFrente(Structure(), 0)));
            var page = rig.Show();
            var systems = page.Systems;
            page.OpenSystem(FrenteId);
            systems.AddLevel();
            systems.AddLevel();
            Assert.Equal(5, systems.LevelRows.Count);

            systems.AskUpdate();
            systems.Confirm();
            AnswerWriteAndRead(rig);

            // Nothing was written; the question is back with what fails in that rack.
            Assert.True(systems.IsAskingUpdate);
            var problem = systems.UpdateRows.Single(r => r.RackId == "SEL-1");
            Assert.True(problem.HasProblem);
            Assert.Contains("ya no llegaría al último nivel", problem.Problem);
            Assert.False(systems.CanConfirm);
            Assert.Equal(3, rig.Door.Design("SEL-2").Bays[0].Levels.Count);

            problem.KeepsOwn = true;
            Assert.True(systems.CanConfirm);
            Assert.Contains("dejar 1 como están", systems.ConfirmLabel);
            systems.Confirm();
            AnswerWriteAndRead(rig);

            Assert.False(systems.IsAsking);
            var kept = rig.Door.Design("SEL-1");
            Assert.Equal(3, kept.Bays[0].Levels.Count);
            Assert.Null(SelectiveSystemTemplates.FrenteOf(kept, kept.Bays[0]));
            var updated = rig.Door.Design("SEL-2");
            Assert.Equal(5, updated.Bays[0].Levels.Count);
            Assert.Equal(FrenteId, SelectiveSystemTemplates.FrenteOf(updated, updated.Bays[0])?.Id);
        }

        [Fact]
        public void Systems_ANewLevelTemplateFromTheListIsSavedInTheDrawing()
        {
            var rig = SystemRacks();
            var page = rig.Show();
            var systems = page.Systems;

            page.AskNewSystem(DrawingSystemTemplateKind.Nivel);
            Assert.True(systems.IsAskingName);
            Assert.Equal("Nueva plantilla de nivel", systems.QuestionTitle);
            systems.QuestionName = "Tres niveles"; // the name of the frente one
            systems.Confirm();
            Assert.NotEmpty(systems.QuestionError);
            systems.QuestionName = "Tarima chica";
            systems.Confirm();

            Assert.True(systems.IsDetail);
            Assert.False(systems.IsFrente);
            Assert.Equal("Nueva", systems.State);
            Assert.Single(systems.LevelRows);
            systems.LevelRows[0].Frente = "36";
            systems.LevelRows[0].Alto = "x";
            Assert.NotEmpty(systems.LevelRows[0].Error);
            // The box takes «=» (I-74 Lote 24): a text it does not take stops the save, as in every field that takes a variable, until it is a number.
            Assert.False(systems.CanUpdate);
            systems.LevelRows[0].Alto = "48";
            Assert.Empty(systems.LevelRows[0].Error);

            systems.AskUpdate(); // no rack uses it: written at once
            AnswerWriteAndRead(rig);

            var saved = Assert.Single(rig.Door.Register.Systems, t => t.Kind == DrawingSystemTemplateKind.Nivel);
            Assert.Equal("Tarima chica", saved.Name);
            Assert.Equal(36.0, saved.Levels[0].Pallet.Frente);
            Assert.Equal(48.0, saved.Levels[0].Pallet.Alto);
            Assert.Equal("Al día", systems.State);
            Assert.Equal("Tarima chica", Assert.Single(systems.NivelRows).Name);
        }

        [Fact]
        public void Systems_TheEditorOfASelectivoUsesAndMakesThem_AndWhatItMakesReachesThePage()
        {
            var rig = SystemRacks();
            var editor = rig.EditHere("SEL-3");

            editor.SelectFront(1);
            var choice = editor.FrenteTemplateChoice;
            Assert.Equal(new[] { "Propio, de este rack", "Tres niveles" }, choice.Options.Select(o => o.Label));
            Assert.Equal("own", choice.SelectedValue);
            choice.SelectedValue = choice.Options[1].Value;

            Assert.Equal(string.Empty, choice.Error);
            Assert.Same(choice, editor.FrenteTemplateChoice); // refreshed in place: the list that commits is never taken away
            Assert.Equal(FrenteId, editor.Draft.FrenteTemplateAt(0, 1)?.Id);
            Assert.Equal(3, editor.Draft.LevelCount(0, 1));
            Assert.Equal("Tres niveles", editor.Columns[1].TemplateName);
            var cell = editor.Rows.SelectMany(r => r.Cells).First(c => c.FrontIndex == 1 && c.LevelIndex == 0);
            Assert.Equal("F", cell.TemplateBadge);
            Assert.True(editor.IsDirty);

            // A cell of its own becomes a level template.
            editor.ClickCell(0, 0, false, false);
            Assert.True(editor.CanMakeNivelTemplate);
            editor.AskMakeSystemTemplate(DrawingSystemTemplateKind.Nivel);
            Assert.Equal("Nueva plantilla de nivel con la celda F1 · N1", editor.MakeSystemTitle);
            editor.NewSystemName = "Chica";
            editor.ConfirmMakeSystemTemplate();
            Assert.Empty(editor.NewSystemError);
            Assert.Equal("Chica", editor.Draft.NivelTemplateAt(0, 0, 0)?.Name);

            editor.RequestWrite();
            rig.Door.AnswerSelectiveWrite();

            var page = rig.Show();
            Assert.Equal("3 racks", page.Systems.FrenteRows.Single().Uses); // SEL-1, SEL-2 and now SEL-3
            Assert.Equal("Chica", Assert.Single(page.Systems.NivelRows).Name);
        }

        [Fact]
        public void Systems_SeeTemplateFromTheEditorOpensItInThePage()
        {
            var rig = SystemRacks();
            var editor = rig.EditHere("SEL-1");

            editor.ClickCell(0, 1, false, false);
            Assert.True(editor.CanSeeSystemTemplate);
            editor.SeeSystemTemplate();
            Assert.Equal(RackCadWindowPage.Plantillas, rig.Window.Page);
            rig.Door.AnswerRead();

            var page = rig.Window.TemplatesPage!;
            Assert.True(page.Systems.IsDetail, page.Message);
            Assert.Equal("Tres niveles", page.Systems.Name);
        }

        [Fact]
        public void Systems_AnotherDrawingAndBackKeepTheEditorAndThePage()
        {
            var rig = SystemRacks();
            var editor = rig.EditHere("SEL-1");
            editor.SelectFront(1);
            editor.FrenteTemplateChoice.SelectedValue = editor.FrenteTemplateChoice.Options[1].Value;
            rig.Show();

            // Another drawing becomes the active one (a second document opened), and then this one again.
            rig.Host.Snapshot = WorkspacePanelFixtures.Ready(session: 8);
            rig.Window.Refresh();
            rig.Host.Snapshot = WorkspacePanelFixtures.Ready(session: 7);
            rig.Window.Refresh();
            rig.Summary.Dead.Add(new RackCad.Application.Workspace.SessionId(8));
            rig.Window.Refresh();

            Assert.Equal(FrenteId, editor.Draft.FrenteTemplateAt(0, 1)?.Id);
        }

        // The same design with those fronts on another frente template.
        private static SelectivePalletDesign WithFrenteOf(SelectivePalletDesign design, DrawingSystemTemplate template, params int[] fronts)
        {
            var draft = new SelectiveDraftEditor(UiSupport.LoadCatalogSafe());
            Assert.True(draft.LoadFrom(design, null, "A"), draft.LastError);
            var edit = draft.UseFrenteTemplate(fronts, template);
            Assert.False(edit.Refused, edit.Error);
            Assert.True(draft.Recompose(), draft.LastError);
            return draft.Design;
        }

        private static DrawingSystemTemplate FiveLevels()
        {
            var template = ThreeLevels(5);
            template.Id = "f-2";
            template.Name = "Cinco niveles";
            return template;
        }

        // Review of e9aa0ed2, 3: a delete whose other template a rack cannot take (its fixed cabecera would no longer reach) asks again, and
        // that rack may stay as it is, with its frentes as its own, while the others take the other template.
        [Fact]
        public void Systems_ADeleteWhoseOtherTemplateARackCannotTake_IsAskedAgain_AndThatRackCanStayAsItIs()
        {
            var rig = new Rig(("SEL-1", "Selectivo A", WithFrente(With(Reinforced()), 0)), ("SEL-2", "Selectivo B", WithFrente(Structure(), 0)),
                ("SEL-3", "Selectivo C", WithFrenteOf(Structure(), FiveLevels(), 0)));
            var page = rig.Show();
            var systems = page.Systems;
            page.OpenSystem(FrenteId);

            systems.AskDelete();
            Assert.True(systems.CanReplace);
            Assert.False(systems.ShowsUpdateRows);
            systems.DeleteReplaces = true;
            systems.Confirm();
            AnswerWriteAndRead(rig);

            // Nothing was written; the question is back, with the same other template and what fails in that rack.
            Assert.True(systems.IsAskingDelete);
            Assert.True(systems.DeleteReplaces);
            Assert.Equal("f-2", systems.Replacement.SelectedValue);
            Assert.True(systems.ShowsUpdateRows);
            var problem = systems.UpdateRows.Single(r => r.RackId == "SEL-1");
            Assert.True(problem.HasProblem);
            Assert.False(systems.UpdateRows.Single(r => r.RackId == "SEL-2").HasProblem);
            Assert.False(systems.CanConfirm);
            Assert.Equal(FrenteId, SelectiveSystemTemplates.FrenteOf(rig.Door.Design("SEL-2"), rig.Door.Design("SEL-2").Bays[0])?.Id);

            problem.KeepsOwn = true;
            Assert.True(systems.CanConfirm);
            systems.Confirm();
            AnswerWriteAndRead(rig);

            Assert.False(systems.IsAsking);
            var kept = rig.Door.Design("SEL-1");
            Assert.Null(SelectiveSystemTemplates.FrenteOf(kept, kept.Bays[0]));
            Assert.Equal(3, kept.Bays[0].Levels.Count);
            var replaced = rig.Door.Design("SEL-2");
            Assert.Equal("f-2", SelectiveSystemTemplates.FrenteOf(replaced, replaced.Bays[0])?.Id);
            Assert.Equal(5, replaced.Bays[0].Levels.Count);
            Assert.DoesNotContain(systems.FrenteRows, r => r.Name == "Tres niveles");
            Assert.Contains("usa ahora «Cinco niveles»", page.Message);
            Assert.Contains("se quedó con esos frentes como propios", page.Message);
        }

        // Review of e9aa0ed2, 4: one question at a time, between the cabeceras and the frentes.
        [Fact]
        public void Systems_ACabeceraQuestionDropsTheQuestionOfANewFrente()
        {
            var rig = new Rig(("SEL-1", "Selectivo A", WithFrente(With(Reinforced()), 0)));
            var page = rig.Show();
            var systems = page.Systems;

            page.AskNewSystem(DrawingSystemTemplateKind.Frente);
            Assert.True(systems.IsAsking);
            page.AskNew();
            Assert.True(page.IsAskingNew);
            Assert.False(systems.IsAsking);

            page.CancelQuestion();
            page.AskNewSystem(DrawingSystemTemplateKind.Nivel);
            Assert.True(systems.IsAsking);
            page.Open(page.Rows.First().Id);
            Assert.True(page.IsDetail);
            Assert.False(systems.IsAsking);
        }

        // The crash of the smoke of 2026-12-14 (stack overflow, AutoCAD closed): a second drawing opened and closed with the window open. The
        // view of the page of each drawing is out of any window for a moment (here, all the time: the window is not shown), and WPF groups their
        // options «Dejar su copia» / «Cambiarla por otra» together: each one unchecked the other through its page, without end.
        [Fact]
        public void Systems_TheViewsOfTwoDrawingsDoNotShareTheirOptions()
        {
            StaTestRunner.Run(() =>
            {
                var rig = SystemRacks();
                var window = new RackCadWindowView(rig.Window);
                rig.Show();
                Pump();
                var first = window.TemplatesView!;

                rig.Host.Snapshot = WorkspacePanelFixtures.Ready(session: 8);
                rig.Window.Refresh();
                Pump();
                var other = window.TemplatesView!;
                Assert.NotSame(first, other);

                rig.Host.Snapshot = WorkspacePanelFixtures.Ready(session: 7);
                rig.Window.Refresh();
                rig.Summary.Dead.Add(new RackCad.Application.Workspace.SessionId(8));
                rig.Window.Refresh();
                Pump();
                var back = window.TemplatesView!;

                foreach (var view in new[] { first, other, back })
                {
                    Assert.True(view.ViewModel.DeleteKeepsCopies);
                    Assert.True(view.ViewModel.Systems.DeleteKeepsCopies);
                    Assert.True(view.DeleteKeepOption.IsChecked);
                    Assert.False(view.DeleteReplaceOption.IsChecked);
                }

                Assert.Equal(3, new[] { first, other, back }.Select(v => v.DeleteKeepOption.GroupName).Distinct().Count());
                Assert.Equal(3, new[] { first, other, back }.Select(v => v.FixedHeightOption.GroupName).Distinct().Count());
            });
        }

        [Fact]
        public void Systems_TheViewShowsTheListsTheDetailAndItsQuestions()
        {
            StaTestRunner.Run(() =>
            {
                var rig = SystemRacks();
                var window = new RackCadWindowView(rig.Window);
                var shell = new Window { Content = window, Width = 1300, Height = 900, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
                shell.Show();
                try
                {
                    rig.Show();
                    Pump();
                    var view = window.TemplatesView!;
                    Assert.Contains("Tres niveles", Descendants<Button>(view.FrenteList).Select(b => b.Content as string));
                    Assert.True(view.NivelEmptyText.IsVisible);

                    Click(Descendants<Button>(view.FrenteList).Single());
                    Assert.True(view.SystemDetailPanel.IsVisible);
                    Assert.True(view.SystemDetailHead.IsVisible);
                    Assert.False(view.ListPanel.IsVisible);
                    Assert.False(view.DetailPanel.IsVisible);
                    Assert.Equal("Tres niveles", view.SystemNameText.Text);
                    // Five lists a level: larguero, trasero, peralte, parrilla and tope.
                    Assert.Equal(3, Descendants<ComboBox>(view.SystemLevelList).Count(c => c.IsVisible) / 5);
                    Assert.True(view.SystemFloorBeamBox.IsChecked);
                    // I-74 Lote 24 (ADR-0070): «Todos» above the levels, «Niveles» above the table, and no section «Variables y fórmulas».
                    Assert.True(view.SystemAllLevelsRow.IsVisible);
                    Assert.Contains("Todos", Descendants<TextBlock>(view.SystemAllLevelsRow).Select(t => t.Text));
                    Assert.Equal(5, Descendants<ComboBox>(view.SystemAllLevelsRow).Count(c => c.IsVisible));
                    Assert.True(view.SystemLevelsField.IsVisible);
                    Assert.Null(view.FindName("SystemLinksCard"));

                    Click(view.AddLevelButton);
                    Assert.Equal(4, view.ViewModel.Systems.LevelRows.Count);
                    Assert.Equal("Modificada", view.SystemStateText.Text);
                    Assert.NotEmpty(view.SystemChangesText.Text);

                    // A larguero of a level from its list, which stays the same list.
                    var beam = Descendants<ComboBox>(view.SystemLevelList).First();
                    beam.SelectedIndex = beam.Items.Cast<SelectiveChoiceOption>().ToList().FindLastIndex(o => o.Value != ListVariable.Value); // not «Variable…»
                    Pump();
                    Assert.Same(beam, Descendants<ComboBox>(view.SystemLevelList).First());

                    // «Todos» with the mouse, on its open list (I-74 Lote 24): the larguero goes to every level, and no list is made again under the
                    // mouse (one that was closed AutoCAD, I-73).
                    var all = Descendants<ComboBox>(view.SystemAllLevelsRow).First();
                    var levelLists = Descendants<ComboBox>(view.SystemLevelList).ToList();
                    Assert.Null(all.SelectedValue); // the levels differ: «varía»
                    all.IsDropDownOpen = true;
                    Pump();
                    var option = Assert.IsType<ComboBoxItem>(all.ItemContainerGenerator.ContainerFromIndex(1));
                    option.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left)
                    {
                        RoutedEvent = UIElement.MouseLeftButtonUpEvent,
                    });
                    Pump();
                    Assert.Same(all, Descendants<ComboBox>(view.SystemAllLevelsRow).First());
                    Assert.Equal(levelLists, Descendants<ComboBox>(view.SystemLevelList).ToList());
                    var chosen = ((SelectiveChoiceOption)all.Items[1]).Value;
                    Assert.All(view.ViewModel.Systems.LevelRows, row => Assert.Equal(chosen, row.Beam.SelectedValue));

                    Click(view.SystemUpdateButton);
                    Assert.True(view.SystemQuestionPanel.IsVisible);
                    Assert.Contains("Selectivo B", Descendants<TextBlock>(view.SystemUpdateList).Where(t => t.IsVisible).Select(t => t.Text));
                    Click(view.SystemCancelButton);
                    Assert.False(view.SystemQuestionPanel.IsVisible);

                    Click(view.SystemRenameButton);
                    Assert.True(view.SystemQuestionNameBox.IsKeyboardFocusWithin || view.SystemQuestionNameBox.IsFocused);
                    view.SystemQuestionNameBox.Text = "Tres niveles altos";
                    Click(view.SystemConfirmButton);
                    Assert.Equal("Tres niveles altos", view.SystemNameText.Text); // a change of the draft, as the others
                    Assert.Empty(rig.Door.Writes);

                    Click(view.SystemBackButton);
                    Assert.True(view.ListPanel.IsVisible);
                    Click(view.NewFrenteButton);
                    Assert.True(view.SystemQuestionPanel.IsVisible);
                    Assert.Equal("Nueva plantilla de frente", view.SystemQuestionTitle.Text);
                }
                finally
                {
                    shell.Close();
                }
            });
        }
    }
}
