using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;
using RackCad.Application.Persistence;
using RackCad.Application.Renaming;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Shared;
using RackCad.Domain.Systems.SteelBeams;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-88 (ADR-0085): how a beam and a template of beams are stored, and what a write of the page «Viga» does to the drawing, by its pure rules: which beams are redrawn, which
    /// follow a template and what the register of the drawing keeps.
    /// </summary>
    public class SteelBeamDoorTests
    {
        private static readonly SessionId Session = new SessionId(7);

        private static SteelBeam Beam => SteelBeamTestKit.Beam();

        private static readonly SteelBeamTemplate V1 = new SteelBeamTemplate("T1", "V-1", SteelBeamTestKit.Beam().Content);

        private static SteelBeamContent Other => Beam.Content with { SectionId = "AISC-W-W18X35" };

        private static RackEmbedDocument View(SteelBeam beam, string id, SteelBeamViewKind kind = SteelBeamViewKind.Frontal, string name = null) =>
            new RackEmbedStore().Deserialize(SteelBeamDesign.PayloadOf(SteelBeamDesign.JsonOf(beam), id, name ?? beam.Name, kind));

        private static DrawingTemplatesRegister Register(params SteelBeamTemplate[] templates) =>
            templates.Length == 0 ? DrawingTemplatesRegister.Empty : DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.WithBeams(templates));

        private static SteelBeamDrawing Drawing(DrawingTemplatesRegister register, params RackEmbedDocument[] views) => new SteelBeamDrawing(views, register);

        private static SteelBeamWriteRequest Ask(SteelBeam beam, string rackId, params SteelBeamViewKind[] insert) => new SteelBeamWriteRequest(1, Session, beam, rackId, insert);

        private static SteelBeamWriteRequest Template(SteelBeamTemplateAction action, SteelBeamTemplate template, SteelBeam beam = null, string rackId = null) =>
            new SteelBeamWriteRequest(1, Session, beam, rackId, Array.Empty<SteelBeamViewKind>()) { TemplateAction = action, Template = template };

        private static SteelBeamWritePlan Plan(SteelBeamWriteRequest request, SteelBeamDrawing drawing) => SteelBeamDoorRules.PlanWrite(request, "Viga 1", drawing, SteelBeamTestKit.Catalog);

        // ------------------------------------------------------------------ what is stored

        [Fact]
        public void EveryValueOfABeamIsStoredAndReadBack()
        {
            var content = (SteelBeamContent)Filled(typeof(SteelBeamContent), new[] { 0 });
            var beam = new SteelBeam { Name = "V-9", Length = 123.4, TemplateId = "T9", TemplateName = "Nueve", Content = content };
            var read = SteelBeamDesign.Read(SteelBeamDesign.JsonOf(beam)).SteelBeam;
            Assert.Equal(beam, read);
            Assert.Equal(beam.Content.Stiffeners[0], read.Content.Stiffeners[0]); // the lists are compared by what they have
            Assert.NotEqual(beam.Content, beam.Content with { Stiffeners = new[] { beam.Content.Stiffeners[0] with { Clip = -1 } } });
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
        public void WhatIsMissingOrUnknownIsNotReadAsAnotherBeam()
        {
            var json = SteelBeamDesign.JsonOf(Beam);
            string Without(params string[] path)
            {
                var root = JsonNode.Parse(json)!;
                var node = root["SteelBeam"]!;
                foreach (var step in path.SkipLast(1)) node = node[step]!;
                node.AsObject().Remove(path.Last());
                return root.ToJsonString();
            }

            Assert.Contains("Length", Assert.Throws<InvalidOperationException>(() => SteelBeamDesign.Read(Without("Length"))).Message);
            Assert.Contains("Content.Left.Plate", Assert.Throws<InvalidOperationException>(() => SteelBeamDesign.Read(Without("Content", "Left", "Plate"))).Message);
            Assert.Contains("HoleGage", Assert.Throws<InvalidOperationException>(() => SteelBeamDesign.Read(Without("Content", "Left", "Plate", "HoleGage"))).Message);
            Assert.Throws<InvalidOperationException>(() => SteelBeamDesign.Read(json.Replace("\"SchemaVersion\": \"" + SteelBeamDocument.CurrentSchemaVersion + "\",\r\n    \"Name\"", "\"SchemaVersion\": \"9.0\",\"Name\"").Replace("\"SchemaVersion\": \"" + SteelBeamDocument.CurrentSchemaVersion + "\",\n    \"Name\"", "\"SchemaVersion\": \"9.0\",\"Name\"")));
            Assert.Throws<InvalidOperationException>(() => SteelBeamDesign.Read("{}"));
        }

        [Fact]
        public void WhatALaterVersionAddedSurvivesAndACopyOnlyChangesItsName()
        {
            var root = JsonNode.Parse(SteelBeamDesign.JsonOf(Beam with { TemplateId = "T1", TemplateName = "V-1" }))!;
            root["SteelBeam"]!["Pintura"] = "gris";
            var source = SteelBeamDesign.Read(root.ToJsonString());
            Assert.Contains("\"Pintura\": \"gris\"", SteelBeamDesign.JsonOf(source.SteelBeam with { Length = 100 }, source));

            var copy = SteelBeamDesign.Renamed(root.ToJsonString(), "V-2");
            Assert.Contains("Pintura", copy);
            Assert.Equal(Beam with { Name = "V-2", TemplateId = "T1", TemplateName = "V-1" }, SteelBeamDesign.Read(copy).SteelBeam);
            Assert.Equal("V-2", RackDesignName.Read(RackEmbedDocument.KindSteelBeam, copy));
        }

        [Fact]
        public void ABeamIsADesignOfTheLibraryLikeAnyOther()
        {
            var store = new RackProjectStore();
            var project = store.Deserialize(store.Serialize(RackProject.ForSteelBeam(Beam)));
            Assert.Equal(RackSystemKind.SteelBeam, project.Kind);
            Assert.Equal((RackSystemKind)9, project.Kind); // FROZEN
            Assert.Equal("V-1", RackDesignLibrary.EntryOf("x.rackcad.json", project, RackCad.Application.Systems.Shared.SystemRegistry.Default).Name);
            Assert.Throws<InvalidOperationException>(() => store.Serialize(RackProject.ForSteelBeam(null)));
        }

        [Fact]
        public void TheWordsOfItsViewsAreItsOwn()
        {
            Assert.Equal(new[] { "viga-frontal", "viga-planta", "viga-lateral-izquierda", "viga-lateral-derecha" }, SteelBeamViews.Kinds.Select(SteelBeamViewWords.Of)); // FROZEN
            Assert.All(SteelBeamViews.Kinds, kind => Assert.Equal(kind, SteelBeamViewWords.KindOf(SteelBeamViewWords.Of(kind))));
            Assert.Null(SteelBeamViewWords.KindOf(RackEmbedDocument.ViewPlanta));
        }

        // ------------------------------------------------------------------ the register of the drawing

        [Fact]
        public void TheRegisterKeepsTheTemplatesOfBeamsAndTheyKeepTheRest()
        {
            var register = Register(V1);
            Assert.Equal(V1, Assert.Single(register.Beams));
            var with = JsonNode.Parse(register.Json)!;
            with["Otra"] = 5;
            var read = DrawingTemplatesRegister.Parse(with.ToJsonString());
            Assert.Contains("\"Otra\":5", read.WithBeams(new[] { V1 with { Name = "V-1B" } }));
            Assert.Equal(V1, Assert.Single(DrawingTemplatesRegister.Parse(read.With(read.Cabeceras, read.Systems)).Beams)); // the page of the other templates does not lose them
            Assert.DoesNotContain("Vigas", register.WithBeams(Array.Empty<SteelBeamTemplate>()));

            with["Vigas"]![0]!["SchemaVersion"] = "9.0";
            var later = DrawingTemplatesRegister.Parse(with.ToJsonString()); // of a later version: it is said and never written over (H264)
            Assert.Empty(later.Beams);
            Assert.Contains("versión más nueva", later.Notice);
            Assert.Contains("\"SchemaVersion\":\"9.0\"", later.WithBeams(Array.Empty<SteelBeamTemplate>()));
            Assert.Equal((false, DrawingTemplatesRegister.UnreadText, null), (Plan(Template(SteelBeamTemplateAction.Save, V1), Drawing(later)) is var refused && refused.CanWrite, refused.Reason, refused.RegisterJson));
        }

        // ------------------------------------------------------------------ opening one

        [Fact]
        public void ABeamOfTheDrawingOpensWithTheNameOfItsRackAndTheTemplatesOfTheDrawing()
        {
            var linked = SteelBeamTemplates.Follow(Beam, V1);
            var read = SteelBeamDoorRules.AnswerForOpen(4, "r1", Drawing(Register(V1), View(linked, "R1", name: "Norte"), View(linked, "R1", SteelBeamViewKind.Planta, "Norte")));
            Assert.Equal((true, "Norte", (string)null), (read.Opens, read.Name, read.Reason));
            Assert.Equal(linked with { Name = "Norte" }, read.Beam);
            Assert.Equal(("V-1", 1), (read.Templates[0].Template.Name, read.Templates[0].Beams.Count)); // one beam, whatever views it has

            // With no rack asked, only the templates; one a beam brought from another drawing is there too.
            var templates = SteelBeamDoorRules.AnswerForOpen(5, null, Drawing(Register(), View(linked, "R1")));
            Assert.False(templates.Opens);
            Assert.Null(templates.Reason);
            Assert.Equal(V1, Assert.Single(templates.Templates).Template);
        }

        [Fact]
        public void WhatIsNotOneWholeBeamDoesNotOpenNorIsWritten()
        {
            var view = View(Beam, "R1");
            void Why(string reason, params RackEmbedDocument[] views)
            {
                Assert.StartsWith(reason, SteelBeamDoorRules.AnswerForOpen(1, "R1", Drawing(Register(), views)).Reason);
                Assert.StartsWith(reason, Plan(Ask(Beam, "R1"), Drawing(Register(), views)).Reason);
            }

            Why(SteelBeamDoorTexts.Gone);
            Why(SteelBeamDoorTexts.Divergent("V-1"), view, View(Beam with { Length = 100 }, "R1", SteelBeamViewKind.Planta));
            var unknown = View(Beam, "R1");
            unknown.View = "de-otra-version";
            Why(SteelBeamDoorTexts.UnknownView("V-1"), view, unknown);
            var other = View(Beam, "R1");
            other.Kind = RackEmbedDocument.KindSelective;
            Why(SteelBeamDoorTexts.NotABeam, other);
            var broken = View(Beam, "R1");
            broken.Design = "{}";
            Why("Los datos de la viga «V-1» no se leen", broken);
        }

        // ------------------------------------------------------------------ writing one

        [Fact]
        public void ANewBeamTakesItsNameAndEveryViewOfAnOldOneIsRedrawn()
        {
            var made = Plan(Ask(Beam with { Name = string.Empty }, null, SteelBeamViewKind.Planta, SteelBeamViewKind.Frontal, SteelBeamViewKind.Planta), Drawing(Register()));
            Assert.True(made.CanWrite, made.Reason);
            Assert.Equal("Viga 1", made.Beam.Name);
            Assert.Equal(new[] { SteelBeamViewKind.Frontal, SteelBeamViewKind.Planta }, made.Insert);
            Assert.Empty(made.Racks);
            Assert.Null(made.RegisterJson); // nothing of the templates changes
            Assert.Equal(SteelBeamDoorTexts.NoViews, Plan(Ask(Beam, null), Drawing(Register())).Reason);

            var drawing = Drawing(Register(), View(Beam, "R0"), View(Beam, "R1"), View(Beam, "R1", SteelBeamViewKind.Planta));
            var update = Plan(Ask(Beam with { Length = 300, Name = " " }, "r1", SteelBeamViewKind.LateralLeft), drawing);
            Assert.True(update.CanWrite, update.Reason);
            var rack = Assert.Single(update.Racks);
            Assert.Equal(("V-1", 300.0), (rack.Beam.Name, rack.Beam.Length)); // in blank it keeps its name
            Assert.Equal(new[] { (1, SteelBeamViewKind.Frontal), (2, SteelBeamViewKind.Planta) }, rack.Views);
            Assert.Equal(rack.DesignJson, update.DesignJson); // the new view keeps the same design

            Assert.StartsWith("La viga tiene errores", Plan(Ask(Beam with { Length = 1 }, "R1"), drawing).Reason);
        }

        [Fact]
        public void ABeamFollowsItsTemplateWhileItIsAsItIs()
        {
            var linked = SteelBeamTemplates.Follow(Beam, V1);
            var drawing = Drawing(Register(V1 with { Name = "V-1 nueva" }), View(linked, "R1"));

            var longer = Plan(Ask(linked with { Length = 500 }, "R1"), drawing); // its length is its own
            Assert.Equal(("T1", "V-1 nueva"), (longer.Beam.TemplateId, longer.Beam.TemplateName));
            Assert.Empty(longer.Notes);

            var changed = Plan(Ask(linked with { Content = Other }, "R1"), drawing);
            Assert.Null(changed.Beam.TemplateId);
            Assert.Contains("Ya no sigue a la plantilla «V-1 nueva»", Assert.Single(changed.Notes));
            Assert.Null(changed.RegisterJson);

            // One of the library brings its template to the drawing.
            var joined = Plan(Ask(linked, null, SteelBeamViewKind.Frontal), Drawing(Register()));
            Assert.Equal("T1", joined.Beam.TemplateId);
            Assert.Equal(V1, Assert.Single(DrawingTemplatesRegister.Parse(joined.RegisterJson).Beams));
            Assert.Null(Plan(Ask(linked, null, SteelBeamViewKind.Frontal), Drawing(Register(V1 with { Id = "T2" }))).Beam.TemplateId); // another one has its name
        }

        // ------------------------------------------------------------------ the templates

        [Fact]
        public void SavingATemplateRedrawsEveryBeamThatFollowsItAndNoOther()
        {
            var linked = SteelBeamTemplates.Follow(Beam, V1);
            var drawing = Drawing(Register(V1), View(Beam, "R0"), View(linked with { Length = 100 }, "R1"), View(linked, "R2"), View(linked, "R2", SteelBeamViewKind.Planta), View(linked with { Length = 80 }, "R3"));
            var changed = V1 with { Content = Other };

            var plan = Plan(Template(SteelBeamTemplateAction.Save, changed, linked with { Content = Other, Length = 290 }, "R2"), drawing);
            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(new[] { ("R2", 290.0), ("R1", 100.0), ("R3", 80.0) }, plan.Racks.Select(rack => (rack.RackId, rack.Beam.Length)));
            Assert.All(plan.Racks, rack => Assert.Equal((Other, "T1"), (rack.Beam.Content, rack.Beam.TemplateId)));
            Assert.Equal(changed, Assert.Single(DrawingTemplatesRegister.Parse(plan.RegisterJson).Beams));
            Assert.Equal("Se guardó la plantilla «V-1» y AutoCAD volvió a dibujar la viga «V-1» y otras 2 vigas que la siguen. Un «U» lo deshace.",
                SteelBeamDoorTexts.Done(Template(SteelBeamTemplateAction.Save, changed, linked, "R2"), "R2", plan, null).Message);

            // Without a beam of the drawing in the page, only the ones that follow it; a new one changes no beam but the one of the page.
            Assert.Equal(new[] { "R1", "R2", "R3" }, Plan(Template(SteelBeamTemplateAction.Save, changed), drawing).Racks.Select(rack => rack.RackId));
            var made = Plan(Template(SteelBeamTemplateAction.Save, new SteelBeamTemplate("T2", "V-2", Beam.Content), Beam, "R0"), drawing);
            Assert.Equal(("R0", "T2", "V-2"), (Assert.Single(made.Racks).RackId, made.Racks[0].Beam.TemplateId, made.Racks[0].Beam.TemplateName));
            Assert.Equal(2, DrawingTemplatesRegister.Parse(made.RegisterJson).Beams.Count);
        }

        [Fact]
        public void ATemplateThatABeamCannotTakeIsNotSaved()
        {
            var linked = SteelBeamTemplates.Follow(Beam, V1);
            var far = V1 with { Content = V1.Content with { Stiffeners = new[] { SteelBeamEditing.NewStiffener with { From = SteelBeamFrom.LeftEnd, At = 150 } } } };
            var plan = Plan(Template(SteelBeamTemplateAction.Save, far), Drawing(Register(V1), View(linked, "R1"), View(linked with { Name = "Corta", Length = 100 }, "R2")));
            Assert.False(plan.CanWrite);
            Assert.StartsWith("La viga «Corta», que mide 100\", no puede tomar esta plantilla: Atiesadores 1", plan.Reason);

            Assert.Contains("Ya hay otra plantilla", Plan(Template(SteelBeamTemplateAction.Save, new SteelBeamTemplate("T2", "v-1 ", Beam.Content)), Drawing(Register(V1))).Reason);
            Assert.Equal(SteelBeamDoorTexts.TemplateGone, Plan(Template(SteelBeamTemplateAction.Delete, V1), Drawing(Register())).Reason);
            Assert.False(Plan(Template(SteelBeamTemplateAction.Save, V1), Drawing(DrawingTemplatesRegister.Parse("no"))).CanWrite); // a register that is not read is never written over
            Assert.True(Plan(Ask(Beam, "R1"), Drawing(DrawingTemplatesRegister.Parse("no"), View(Beam, "R1"))).CanWrite); // and does not keep a beam from being written
        }

        [Fact]
        public void ATemplateIsRenamedAndDeletedWithoutChangingItsBeams()
        {
            var linked = SteelBeamTemplates.Follow(Beam, V1);
            var drawing = Drawing(Register(V1), View(linked, "R1"), View(Beam, "R0"));

            var renamed = Plan(Template(SteelBeamTemplateAction.Rename, V1 with { Name = "Túnel", Content = null }), drawing);
            Assert.Equal((linked with { TemplateName = "Túnel" }, "R1"), (Assert.Single(renamed.Racks).Beam, renamed.Racks[0].RackId));
            Assert.Equal(V1 with { Name = "Túnel" }, Assert.Single(DrawingTemplatesRegister.Parse(renamed.RegisterJson).Beams));

            var deleted = Plan(Template(SteelBeamTemplateAction.Delete, V1), drawing);
            Assert.Equal(Beam, Assert.Single(deleted.Racks).Beam);
            Assert.Empty(DrawingTemplatesRegister.Parse(deleted.RegisterJson).Beams);
        }

        // ------------------------------------------------------------------ where it goes

        [Theory]
        [InlineData(0, 0, 100, 0, 0, 0, 0)]
        [InlineData(100, 0, 0, 0, 0, 0, 0)] // picked from right to left: the frontal is not upside down
        [InlineData(5, 5, 5, 105, 5, 5, 90)]
        [InlineData(5, 105, 5, 5, 5, 5, 90)]
        public void BetweenTwoPointsTheLeftEndIsTheOneAtTheLeft(double x1, double y1, double x2, double y2, double x, double y, double degrees)
        {
            var (atX, atY, angle, length) = SteelBeamDoorRules.Between(x1, y1, x2, y2);
            Assert.Equal((x, y, degrees, 100.0), (atX, atY, Math.Round(angle * 180 / Math.PI, 6), length));
        }

        [Fact]
        public void TheBlocksOfABeamHaveTheirName()
        {
            Assert.Equal("RACKCAD_VIGA_Viga_nino_3_FRONTAL", SteelBeamBlockNames.Suggest("Viga niño 3", SteelBeamViewKind.Frontal));
            Assert.Equal("RACKCAD_VIGA_V-1_PLANTA_3", SteelBeamBlockNames.Free("V-1", SteelBeamViewKind.Planta, name => name.EndsWith("PLANTA") || name.EndsWith("_2")));
            Assert.InRange(SteelBeamBlockNames.Suggest(new string('x', 400), SteelBeamViewKind.LateralLeft).Length, 100, 240);
        }
    }
}
