using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;
using RackCad.Application.Persistence;
using RackCad.Application.Renaming;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Shared;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-88 (ADR-0086): how a column and a template of columns are stored, and what a write of the page «Columna» does to the drawing, by its pure rules: which columns are redrawn, which
    /// follow a template and what the register of the drawing keeps.
    /// </summary>
    public class SteelColumnDoorTests
    {
        private static readonly SessionId Session = new SessionId(7);

        private static SteelColumn Column => SteelColumnTestKit.Sketch();

        private static readonly SteelColumnTemplate C1 = new SteelColumnTemplate("T1", "C-1", SteelColumnTestKit.Sketch().Content);

        private static SteelColumnContent Other => Column.Content with { SectionId = "AISC-W-W12X72" };

        private static RackEmbedDocument View(SteelColumn column, string id, SteelColumnViewKind kind = SteelColumnViewKind.Frontal, string name = null) =>
            new RackEmbedStore().Deserialize(SteelColumnDesign.PayloadOf(SteelColumnDesign.JsonOf(column), id, name ?? column.Name, kind));

        private static DrawingTemplatesRegister Register(params SteelColumnTemplate[] templates) =>
            templates.Length == 0 ? DrawingTemplatesRegister.Empty : DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.WithColumns(templates));

        private static SteelColumnDrawing Drawing(DrawingTemplatesRegister register, params RackEmbedDocument[] views) => new SteelColumnDrawing(views, register);

        private static SteelColumnWriteRequest Ask(SteelColumn column, string rackId, params SteelColumnViewKind[] insert) => new SteelColumnWriteRequest(1, Session, column, rackId, insert);

        private static SteelColumnWriteRequest Template(SteelColumnTemplateAction action, SteelColumnTemplate template, SteelColumn column = null, string rackId = null) =>
            new SteelColumnWriteRequest(1, Session, column, rackId, Array.Empty<SteelColumnViewKind>()) { TemplateAction = action, Template = template };

        private static SteelColumnWritePlan Plan(SteelColumnWriteRequest request, SteelColumnDrawing drawing) => SteelColumnDoorRules.PlanWrite(request, "Columna 1", drawing, SteelColumnTestKit.Catalog);

        // ------------------------------------------------------------------ what is stored

        [Fact]
        public void EveryValueOfAColumnIsStoredAndReadBack()
        {
            var content = (SteelColumnContent)Filled(typeof(SteelColumnContent), new[] { 0 });
            var column = new SteelColumn { Name = "C-9", Height = 123.4, TemplateId = "T9", TemplateName = "Nueve", Content = content };
            var read = SteelColumnDesign.Read(SteelColumnDesign.JsonOf(column)).SteelColumn;
            Assert.Equal(column, read);
            Assert.Equal(column.Content.Stiffeners[0], read.Content.Stiffeners[0]); // the lists are compared by what they have
            Assert.NotEqual(column.Content, column.Content with { Stiffeners = new[] { column.Content.Stiffeners[0] with { Clip = -1 } } });
        }

        // A column stored before the anchors could be left out has nothing about them: they are drawn. And one that has them drawn is stored as it was.
        [Fact]
        public void TheAnchorsAreDrawnUnlessItIsSaidThatTheyAreNot()
        {
            var json = SteelColumnDesign.JsonOf(Column);
            Assert.DoesNotContain("AnchorsDrawn", json);
            Assert.True(SteelColumnDesign.Read(json).SteelColumn.Content.Base.AnchorsDrawn);
            var without = Column with { Content = Column.Content with { Base = Column.Content.Base with { AnchorsDrawn = false } } };
            Assert.Contains("\"AnchorsDrawn\": false", SteelColumnDesign.JsonOf(without));
            Assert.Equal(without, SteelColumnDesign.Read(SteelColumnDesign.JsonOf(without)).SteelColumn);
        }

        // Every property with a value of its own, so one forgotten in the document is read as another one.
        private static object Filled(Type type, int[] next)
        {
            if (type == typeof(string)) return "x" + next[0]++;
            if (type == typeof(bool)) return true;
            if (type.IsEnum) return Enum.GetValues(type).Cast<object>().Last();
            if (Nullable.GetUnderlyingType(type) is { } inner) return Filled(inner, next);
            if (type == typeof(int)) return ++next[0];
            if (type == typeof(double)) return ++next[0] + 0.5;
            if (typeof(IEnumerable).IsAssignableFrom(type))
            {
                var list = Array.CreateInstance(type.GetGenericArguments()[0], 2);
                for (var at = 0; at < 2; at++) list.SetValue(Filled(type.GetGenericArguments()[0], next), at);
                return list;
            }

            var constructor = type.GetConstructors().OrderByDescending(one => one.GetParameters().Length).First();
            var made = constructor.Invoke(constructor.GetParameters().Select(parameter => Filled(parameter.ParameterType, next)).ToArray());
            var given = constructor.GetParameters().Select(parameter => parameter.Name).ToHashSet(StringComparer.Ordinal);
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(property => property.CanWrite && !given.Contains(property.Name)))
                property.SetValue(made, Filled(property.PropertyType, next));
            return made;
        }

        [Fact]
        public void WhatIsMissingOrUnknownIsNotReadAsAnotherColumn()
        {
            var json = SteelColumnDesign.JsonOf(Column);
            string Without(params string[] path)
            {
                var root = JsonNode.Parse(json)!;
                var node = root["SteelColumn"]!;
                foreach (var step in path.SkipLast(1)) node = node[step]!;
                node.AsObject().Remove(path.Last());
                return root.ToJsonString();
            }

            Assert.Contains("Height", Assert.Throws<InvalidOperationException>(() => SteelColumnDesign.Read(Without("Height"))).Message);
            Assert.Contains("Content.Arrivals", Assert.Throws<InvalidOperationException>(() => SteelColumnDesign.Read(Without("Content", "Arrivals"))).Message);
            Assert.Null(SteelColumnDesign.Read(Without("Content", "Base")).SteelColumn.Content.Base); // with none, it is welded to another piece
            Assert.Contains("EdgeX", Assert.Throws<InvalidOperationException>(() => SteelColumnDesign.Read(Without("Content", "Base", "EdgeX"))).Message);
            Assert.Throws<InvalidOperationException>(() => SteelColumnDesign.Read(json.Replace("\"SchemaVersion\": \"" + SteelColumnDocument.CurrentSchemaVersion + "\",\r\n    \"Name\"", "\"SchemaVersion\": \"9.0\",\"Name\"").Replace("\"SchemaVersion\": \"" + SteelColumnDocument.CurrentSchemaVersion + "\",\n    \"Name\"", "\"SchemaVersion\": \"9.0\",\"Name\"")));
            Assert.Throws<InvalidOperationException>(() => SteelColumnDesign.Read("{}"));
        }

        [Fact]
        public void WhatALaterVersionAddedSurvivesAndACopyOnlyChangesItsName()
        {
            var root = JsonNode.Parse(SteelColumnDesign.JsonOf(Column with { TemplateId = "T1", TemplateName = "C-1" }))!;
            root["SteelColumn"]!["Pintura"] = "gris";
            var source = SteelColumnDesign.Read(root.ToJsonString());
            Assert.Contains("\"Pintura\": \"gris\"", SteelColumnDesign.JsonOf(source.SteelColumn with { Height = 200 }, source));

            var copy = SteelColumnDesign.Renamed(root.ToJsonString(), "C-2");
            Assert.Contains("Pintura", copy);
            Assert.Equal(Column with { Name = "C-2", TemplateId = "T1", TemplateName = "C-1" }, SteelColumnDesign.Read(copy).SteelColumn);
            Assert.Equal("C-2", RackDesignName.Read(RackEmbedDocument.KindSteelColumn, copy));
        }

        [Fact]
        public void AColumnIsADesignOfTheLibraryLikeAnyOther()
        {
            var store = new RackProjectStore();
            var project = store.Deserialize(store.Serialize(RackProject.ForSteelColumn(Column)));
            Assert.Equal(RackSystemKind.SteelColumn, project.Kind);
            Assert.Equal((RackSystemKind)10, project.Kind); // FROZEN
            Assert.Equal("C-1", RackDesignLibrary.EntryOf("x.rackcad.json", project, RackCad.Application.Systems.Shared.SystemRegistry.Default).Name);
            Assert.Throws<InvalidOperationException>(() => store.Serialize(RackProject.ForSteelColumn(null)));
        }

        [Fact]
        public void TheWordsOfItsViewsAreItsOwn()
        {
            Assert.Equal(new[] { "columna-frontal", "columna-lateral-derecha", "columna-planta" }, SteelColumnViews.Kinds.Select(SteelColumnViewWords.Of)); // FROZEN
            Assert.All(SteelColumnViews.Kinds, kind => Assert.Equal(kind, SteelColumnViewWords.KindOf(SteelColumnViewWords.Of(kind))));
            Assert.Null(SteelColumnViewWords.KindOf(RackEmbedDocument.ViewPlanta));
        }

        // ------------------------------------------------------------------ the register of the drawing

        [Fact]
        public void TheRegisterKeepsTheTemplatesOfColumnsAndTheyKeepTheRest()
        {
            var register = Register(C1);
            Assert.Equal(C1, Assert.Single(register.Columns));
            var with = JsonNode.Parse(register.Json)!;
            with["Otra"] = 5;
            var read = DrawingTemplatesRegister.Parse(with.ToJsonString());
            Assert.Contains("\"Otra\":5", read.WithColumns(new[] { C1 with { Name = "C-1B" } }));
            Assert.Equal(C1, Assert.Single(DrawingTemplatesRegister.Parse(read.With(read.Cabeceras, read.Systems)).Columns)); // the page of the other templates does not lose them
            Assert.DoesNotContain("Columnas", register.WithColumns(Array.Empty<SteelColumnTemplate>()));

            with["Columnas"]![0]!["SchemaVersion"] = "9.0";
            var later = DrawingTemplatesRegister.Parse(with.ToJsonString()); // of a later version: it is said and never written over (H264)
            Assert.Empty(later.Columns);
            Assert.Contains("versión más nueva", later.Notice);
            Assert.Contains("\"SchemaVersion\":\"9.0\"", later.WithColumns(Array.Empty<SteelColumnTemplate>()));
            Assert.Equal((false, DrawingTemplatesRegister.UnreadText, null), (Plan(Template(SteelColumnTemplateAction.Save, C1), Drawing(later)) is var refused && refused.CanWrite, refused.Reason, refused.RegisterJson));
        }

        // ------------------------------------------------------------------ opening one

        [Fact]
        public void AColumnOfTheDrawingOpensWithTheNameOfItsRackAndTheTemplatesOfTheDrawing()
        {
            var linked = SteelColumnTemplates.Follow(Column, C1);
            var read = SteelColumnDoorRules.AnswerForOpen(4, "r1", Drawing(Register(C1), View(linked, "R1", name: "Norte"), View(linked, "R1", SteelColumnViewKind.Planta, "Norte")));
            Assert.Equal((true, "Norte", (string)null), (read.Opens, read.Name, read.Reason));
            Assert.Equal(linked with { Name = "Norte" }, read.Column);
            Assert.Equal(("C-1", 1), (read.Templates[0].Template.Name, read.Templates[0].Columns.Count)); // one column, whatever views it has

            // With no rack asked, only the templates; one a column brought from another drawing is there too.
            var templates = SteelColumnDoorRules.AnswerForOpen(5, null, Drawing(Register(), View(linked, "R1")));
            Assert.False(templates.Opens);
            Assert.Null(templates.Reason);
            Assert.Equal(C1, Assert.Single(templates.Templates).Template);
        }

        [Fact]
        public void TheReadBringsTheTemplatesOfBeamsToo()
        {
            var beam = new SteelBeamTemplate("B1", "V-1", SteelColumnTestKit.Haunched);
            var register = DrawingTemplatesRegister.Parse(Register(C1).WithBeams(new[] { beam }));
            Assert.Equal(C1, Assert.Single(register.Columns)); // each list keeps the other
            Assert.Equal(beam, Assert.Single(DrawingTemplatesRegister.Parse(register.WithColumns(Array.Empty<SteelColumnTemplate>())).Beams));
            Assert.Equal(beam, Assert.Single(SteelColumnDoorRules.AnswerForOpen(1, null, Drawing(register)).Beams));
            Assert.Equal(beam, Assert.Single(SteelColumnDoorRules.AnswerForOpen(1, "R1", Drawing(register, View(Column, "R1"))).Beams));

            // One that only a beam of the drawing carries is offered as well.
            var carried = SteelBeamTemplates.Follow(new SteelBeam { Name = "Viga 1", Length = 100, Content = beam.Content }, beam);
            var view = new RackEmbedStore().Deserialize(SteelBeamDesign.PayloadOf(SteelBeamDesign.JsonOf(carried), "V1", "Viga 1", SteelBeamViewKind.Frontal));
            Assert.Equal(beam, Assert.Single(SteelColumnDoorRules.AnswerForOpen(1, null, Drawing(Register(), view)).Beams));
        }

        [Fact]
        public void WhatIsNotOneWholeColumnDoesNotOpenNorIsWritten()
        {
            var view = View(Column, "R1");
            void Why(string reason, params RackEmbedDocument[] views)
            {
                Assert.StartsWith(reason, SteelColumnDoorRules.AnswerForOpen(1, "R1", Drawing(Register(), views)).Reason);
                Assert.StartsWith(reason, Plan(Ask(Column, "R1"), Drawing(Register(), views)).Reason);
            }

            Why(SteelColumnDoorTexts.Gone);
            Why(SteelColumnDoorTexts.Divergent("C-1"), view, View(Column with { Height = 200 }, "R1", SteelColumnViewKind.Planta));
            var unknown = View(Column, "R1");
            unknown.View = "de-otra-version";
            Why(SteelColumnDoorTexts.UnknownView("C-1"), view, unknown);
            var other = View(Column, "R1");
            other.Kind = RackEmbedDocument.KindSelective;
            Why(SteelColumnDoorTexts.NotAColumn, other);
            var broken = View(Column, "R1");
            broken.Design = "{}";
            Why("Los datos de la columna «C-1» no se leen", broken);
        }

        // ------------------------------------------------------------------ writing one

        [Fact]
        public void ANewColumnTakesItsNameAndEveryViewOfAnOldOneIsRedrawn()
        {
            var made = Plan(Ask(Column with { Name = string.Empty }, null, SteelColumnViewKind.Planta, SteelColumnViewKind.Frontal, SteelColumnViewKind.Planta), Drawing(Register()));
            Assert.True(made.CanWrite, made.Reason);
            Assert.Equal("Columna 1", made.Column.Name);
            Assert.Equal(new[] { SteelColumnViewKind.Frontal, SteelColumnViewKind.Planta }, made.Insert);
            Assert.Empty(made.Racks);
            Assert.Null(made.RegisterJson); // nothing of the templates changes
            Assert.Equal(SteelColumnDoorTexts.NoViews, Plan(Ask(Column, null), Drawing(Register())).Reason);

            var drawing = Drawing(Register(), View(Column, "R0"), View(Column, "R1"), View(Column, "R1", SteelColumnViewKind.Planta));
            var update = Plan(Ask(Column with { Height = 300, Name = " " }, "r1", SteelColumnViewKind.LateralRight), drawing);
            Assert.True(update.CanWrite, update.Reason);
            var rack = Assert.Single(update.Racks);
            Assert.Equal(("C-1", 300.0), (rack.Column.Name, rack.Column.Height)); // in blank it keeps its name
            Assert.Equal(new[] { (1, SteelColumnViewKind.Frontal), (2, SteelColumnViewKind.Planta) }, rack.Views);
            Assert.Equal(rack.DesignJson, update.DesignJson); // the new view keeps the same design

            Assert.StartsWith("La columna tiene errores", Plan(Ask(Column with { Height = 1 }, "R1"), drawing).Reason);
        }

        [Fact]
        public void AColumnFollowsItsTemplateWhileItIsAsItIs()
        {
            var linked = SteelColumnTemplates.Follow(Column, C1);
            var drawing = Drawing(Register(C1 with { Name = "C-1 nueva" }), View(linked, "R1"));

            var longer = Plan(Ask(linked with { Height = 500 }, "R1"), drawing); // its length is its own
            Assert.Equal(("T1", "C-1 nueva"), (longer.Column.TemplateId, longer.Column.TemplateName));
            Assert.Empty(longer.Notes);

            var changed = Plan(Ask(linked with { Content = Other }, "R1"), drawing);
            Assert.Null(changed.Column.TemplateId);
            Assert.Contains("Ya no sigue a la plantilla «C-1 nueva»", Assert.Single(changed.Notes));
            Assert.Null(changed.RegisterJson);

            // One of the library brings its template to the drawing.
            var joined = Plan(Ask(linked, null, SteelColumnViewKind.Frontal), Drawing(Register()));
            Assert.Equal("T1", joined.Column.TemplateId);
            Assert.Equal(C1, Assert.Single(DrawingTemplatesRegister.Parse(joined.RegisterJson).Columns));
            Assert.Null(Plan(Ask(linked, null, SteelColumnViewKind.Frontal), Drawing(Register(C1 with { Id = "T2" }))).Column.TemplateId); // another one has its name
        }

        // ------------------------------------------------------------------ the templates

        [Fact]
        public void SavingATemplateRedrawsEveryColumnThatFollowsItAndNoOther()
        {
            var linked = SteelColumnTemplates.Follow(Column, C1);
            var drawing = Drawing(Register(C1), View(Column, "R0"), View(linked with { Height = 235 }, "R1"), View(linked, "R2"), View(linked, "R2", SteelColumnViewKind.Planta), View(linked with { Height = 300 }, "R3"));
            var changed = C1 with { Content = Other };

            var plan = Plan(Template(SteelColumnTemplateAction.Save, changed, linked with { Content = Other, Height = 290 }, "R2"), drawing);
            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(new[] { ("R2", 290.0), ("R1", 235.0), ("R3", 300.0) }, plan.Racks.Select(rack => (rack.RackId, rack.Column.Height)));
            Assert.All(plan.Racks, rack => Assert.Equal((Other, "T1"), (rack.Column.Content, rack.Column.TemplateId)));
            Assert.Equal(changed, Assert.Single(DrawingTemplatesRegister.Parse(plan.RegisterJson).Columns));
            Assert.Equal("Se guardó la plantilla «C-1» y AutoCAD volvió a dibujar la columna «C-1» y otras 2 columnas que la siguen. Un «U» lo deshace.",
                SteelColumnDoorTexts.Done(Template(SteelColumnTemplateAction.Save, changed, linked, "R2"), "R2", plan, null).Message);

            // Without a column of the drawing in the page, only the ones that follow it; a new one changes no column but the one of the page.
            Assert.Equal(new[] { "R1", "R2", "R3" }, Plan(Template(SteelColumnTemplateAction.Save, changed), drawing).Racks.Select(rack => rack.RackId));
            var made = Plan(Template(SteelColumnTemplateAction.Save, new SteelColumnTemplate("T2", "C-2", Column.Content), Column, "R0"), drawing);
            Assert.Equal(("R0", "T2", "C-2"), (Assert.Single(made.Racks).RackId, made.Racks[0].Column.TemplateId, made.Racks[0].Column.TemplateName));
            Assert.Equal(2, DrawingTemplatesRegister.Parse(made.RegisterJson).Columns.Count);
        }

        [Fact]
        public void ATemplateThatAColumnCannotTakeIsNotSaved()
        {
            var linked = SteelColumnTemplates.Follow(Column, C1);
            var far = C1 with { Content = C1.Content with { Arrivals = C1.Content.Arrivals.Select(one => one with { At = 239 }).ToArray() } };
            var plan = Plan(Template(SteelColumnTemplateAction.Save, far), Drawing(Register(C1), View(linked, "R1"), View(linked with { Name = "Corta", Height = 200 }, "R2")));
            Assert.False(plan.CanWrite);
            Assert.StartsWith("La columna «Corta», que mide 200\", no puede tomar esta plantilla: Viga 1", plan.Reason);

            Assert.Contains("Ya hay otra plantilla", Plan(Template(SteelColumnTemplateAction.Save, new SteelColumnTemplate("T2", "c-1 ", Column.Content)), Drawing(Register(C1))).Reason);
            Assert.Equal(SteelColumnDoorTexts.TemplateGone, Plan(Template(SteelColumnTemplateAction.Delete, C1), Drawing(Register())).Reason);
            Assert.False(Plan(Template(SteelColumnTemplateAction.Save, C1), Drawing(DrawingTemplatesRegister.Parse("no"))).CanWrite); // a register that is not read is never written over
            Assert.True(Plan(Ask(Column, "R1"), Drawing(DrawingTemplatesRegister.Parse("no"), View(Column, "R1"))).CanWrite); // and does not keep a column from being written
        }

        // What a later version wrote in a column stays when this one writes it, the one of the page and the ones of its template.
        [Fact]
        public void WhatThisVersionDoesNotKnowIsWrittenBack()
        {
            RackEmbedDocument Later(string id)
            {
                var view = View(SteelColumnTemplates.Follow(Column, C1), id);
                var root = JsonNode.Parse(view.Design)!;
                root["SteelColumn"]!["Pintura"] = "gris";
                view.Design = root.ToJsonString();
                return view;
            }

            var drawing = Drawing(Register(C1), Later("R1"), Later("R2"));
            Assert.Contains("Pintura", Plan(Ask(Column with { Height = 300 }, "R1"), drawing).DesignJson);
            Assert.All(Plan(Template(SteelColumnTemplateAction.Rename, C1 with { Name = "Otra" }), drawing).Racks, rack => Assert.Contains("Pintura", rack.DesignJson));
        }

        // A column whose height is short for what its template has now is drawn with it, and it is named.
        [Fact]
        public void AColumnThatIsShortForItsTemplateIsNamed()
        {
            var template = C1 with { Content = C1.Content with { Stiffeners = Array.Empty<SteelColumnStiffener>() } };
            var linked = SteelColumnTemplates.Follow(Column, template);
            var plan = Plan(Template(SteelColumnTemplateAction.Save, template), Drawing(Register(template), View(linked, "R1"), View(linked with { Name = "Baja", Height = 228.5 }, "R2")));
            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal("Por su alto, revisa los avisos de la columna «Baja»: ábrela en la página.", Assert.Single(plan.Notes));
        }

        [Fact]
        public void ATemplateIsRenamedAndDeletedWithoutChangingItsColumns()
        {
            var linked = SteelColumnTemplates.Follow(Column, C1);
            var drawing = Drawing(Register(C1), View(linked, "R1"), View(Column, "R0"));

            var renamed = Plan(Template(SteelColumnTemplateAction.Rename, C1 with { Name = "Túnel", Content = null }), drawing);
            Assert.Equal((linked with { TemplateName = "Túnel" }, "R1"), (Assert.Single(renamed.Racks).Column, renamed.Racks[0].RackId));
            Assert.Equal(C1 with { Name = "Túnel" }, Assert.Single(DrawingTemplatesRegister.Parse(renamed.RegisterJson).Columns));

            var deleted = Plan(Template(SteelColumnTemplateAction.Delete, C1), drawing);
            Assert.Equal(Column, Assert.Single(deleted.Racks).Column);
            Assert.Empty(DrawingTemplatesRegister.Parse(deleted.RegisterJson).Columns);
        }

        [Fact]
        public void TheBlocksOfAColumnHaveTheirName()
        {
            Assert.Equal("RACKCAD_COLUMNA_Columna_nino_3_FRONTAL", SteelColumnBlockNames.Suggest("Columna niño 3", SteelColumnViewKind.Frontal));
            Assert.Equal("RACKCAD_COLUMNA_C-1_PLANTA_3", SteelColumnBlockNames.Free("C-1", SteelColumnViewKind.Planta, name => name.EndsWith("PLANTA") || name.EndsWith("_2")));
            Assert.InRange(SteelColumnBlockNames.Suggest(new string('x', 400), SteelColumnViewKind.LateralRight).Length, 100, 240);
        }
    }
}
