using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Persistence;
using RackCad.Application.Renaming;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Shared;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-88 (ADR-0087): how a frame and a template of frames are stored, and what a write of the page «Marco rígido» does to the drawing, by its pure rules: which frames are redrawn, which
    /// follow a template and what the register of the drawing keeps.
    /// </summary>
    public class SteelFrameDoorTests
    {
        private static readonly SessionId Session = new SessionId(7);

        private static SteelFrame Frame => SteelFrameTestKit.Sketch();

        private static readonly SteelFrameTemplate M1 = new SteelFrameTemplate("T1", "M-1", SteelFrameTestKit.Sketch().Content);

        private static SteelFrameContent Other => Frame.Content with { Beam = Frame.Content.Beam with { SectionId = "AISC-W-W21X50" } };

        private static RackEmbedDocument View(SteelFrame frame, string id, SteelColumnViewKind kind = SteelColumnViewKind.Frontal, string name = null) =>
            new RackEmbedStore().Deserialize(SteelFrameDesign.PayloadOf(SteelFrameDesign.JsonOf(frame), id, name ?? frame.Name, kind));

        private static DrawingTemplatesRegister Register(params SteelFrameTemplate[] templates) =>
            templates.Length == 0 ? DrawingTemplatesRegister.Empty : DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.WithFrames(templates));

        private static SteelFrameDrawing Drawing(DrawingTemplatesRegister register, params RackEmbedDocument[] views) => new SteelFrameDrawing(views, register);

        private static SteelFrameWriteRequest Ask(SteelFrame frame, string rackId, params SteelColumnViewKind[] insert) => new SteelFrameWriteRequest(1, Session, frame, rackId, insert);

        private static SteelFrameWriteRequest Template(SteelFrameTemplateAction action, SteelFrameTemplate template, SteelFrame frame = null, string rackId = null) =>
            new SteelFrameWriteRequest(1, Session, frame, rackId, Array.Empty<SteelColumnViewKind>()) { TemplateAction = action, Template = template };

        private static SteelFrameWritePlan Plan(SteelFrameWriteRequest request, SteelFrameDrawing drawing) => SteelFrameDoorRules.PlanWrite(request, "Marco 1", drawing, SteelFrameTestKit.Catalog);

        // ------------------------------------------------------------------ what is stored

        [Fact]
        public void EveryValueOfAFrameIsStoredAndReadBack()
        {
            var content = (SteelFrameContent)Filled(typeof(SteelFrameContent), new[] { 0 });
            var frame = new SteelFrame { Name = "M-9", Span = 234.5, SpanMode = SteelFrameSpanMode.Faces, Height = 123.4, HeightMode = SteelFrameHeightMode.Clear, TemplateId = "T9", TemplateName = "Nueve", Content = content };
            // A joint has only the parts of its kind (it would not open): its document takes them all.
            var read = JsonSerializer.Deserialize<SteelFrameDocument>(JsonSerializer.Serialize(SteelFrameDocument.FromDomain(frame))).ToDomain();
            Assert.Equal(frame, read);
            Assert.NotEqual(frame, frame with { Content = frame.Content with { Right = frame.Content.Right with { Joint = frame.Content.Right.Joint with { Over = frame.Content.Right.Joint.Over with { Gage = -1 } } } } });
        }

        // A measure that is the one RackCad proposes is not written: it is proposed again when it is read, also with another beam.
        [Fact]
        public void WhatRackCadProposesIsNotStored()
        {
            foreach (var kind in SteelFrameTestKit.Kinds)
            {
                var frame = SteelFrameTestKit.Sketch(kind);
                var json = SteelFrameDesign.JsonOf(frame);
                Assert.Equal(frame, SteelFrameDesign.Read(json).SteelFrame);
                var joint = JsonNode.Parse(json)!["SteelFrame"]!["Content"]!["Left"]!["Joint"]!.AsObject();
                Assert.Equal(kind.ToString(), joint["Kind"]!.GetValue<string>()); // FROZEN words
                Assert.Equal(kind is SteelFrameJointKind.HaunchPlate or SteelFrameJointKind.EndPlate, joint.ContainsKey("EndPlate"));
                Assert.Equal(kind is SteelFrameJointKind.OverPlates or SteelFrameJointKind.OverFlange, joint.ContainsKey("Over"));
                if (joint["Over"] is JsonObject over) Assert.False(over.ContainsKey("CapAlong"));
            }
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
        public void WhatIsMissingOrUnknownIsNotReadAsAnotherFrame()
        {
            var json = SteelFrameDesign.JsonOf(Frame);
            string Without(params string[] path)
            {
                var root = JsonNode.Parse(json)!;
                var node = root["SteelFrame"]!;
                foreach (var step in path.SkipLast(1)) node = node[step]!;
                node.AsObject().Remove(path.Last());
                return root.ToJsonString();
            }

            Assert.Contains("Height", Assert.Throws<InvalidOperationException>(() => SteelFrameDesign.Read(Without("Height"))).Message);
            Assert.Contains("SpanMode", Assert.Throws<InvalidOperationException>(() => SteelFrameDesign.Read(Without("SpanMode"))).Message);
            Assert.Contains("Content.Right", Assert.Throws<InvalidOperationException>(() => SteelFrameDesign.Read(Without("Content", "Right"))).Message);
            Assert.Contains("Content.Left.Column.Gussets", Assert.Throws<InvalidOperationException>(() => SteelFrameDesign.Read(Without("Content", "Left", "Column", "Gussets"))).Message);
            Assert.Contains("Content.Left.Joint.EndPlate", Assert.Throws<InvalidOperationException>(() => SteelFrameDesign.Read(Without("Content", "Left", "Joint", "EndPlate"))).Message);
            Assert.Contains("Content.Left.Joint.EndPlate.Haunch", Assert.Throws<InvalidOperationException>(() => SteelFrameDesign.Read(Without("Content", "Left", "Joint", "EndPlate", "Haunch"))).Message);
            Assert.False(SteelFrameDesign.Read(Without("Content", "Left", "Above")).SteelFrame.Content.Left.Top.GoesOn); // without it, the column ends at the beam
            Assert.Throws<InvalidOperationException>(() => SteelFrameDesign.Read(json.Replace("\"SchemaVersion\": \"" + SteelFrameDocument.CurrentSchemaVersion + "\",\r\n    \"Name\"", "\"SchemaVersion\": \"9.0\",\"Name\"").Replace("\"SchemaVersion\": \"" + SteelFrameDocument.CurrentSchemaVersion + "\",\n    \"Name\"", "\"SchemaVersion\": \"9.0\",\"Name\"")));
            Assert.Throws<InvalidOperationException>(() => SteelFrameDesign.Read("{}"));
        }

        [Fact]
        public void WhatALaterVersionAddedSurvivesAndACopyOnlyChangesItsName()
        {
            var root = JsonNode.Parse(SteelFrameDesign.JsonOf(Frame with { TemplateId = "T1", TemplateName = "M-1" }))!;
            root["SteelFrame"]!["Pintura"] = "gris";
            var source = SteelFrameDesign.Read(root.ToJsonString());
            Assert.Contains("\"Pintura\": \"gris\"", SteelFrameDesign.JsonOf(source.SteelFrame with { Height = 200 }, source));

            var copy = SteelFrameDesign.Renamed(root.ToJsonString(), "M-2");
            Assert.Contains("Pintura", copy);
            Assert.Equal(Frame with { Name = "M-2", TemplateId = "T1", TemplateName = "M-1" }, SteelFrameDesign.Read(copy).SteelFrame);
            Assert.Equal("M-2", RackDesignName.Read(RackEmbedDocument.KindSteelFrame, copy));
        }

        [Fact]
        public void AFrameIsADesignOfTheLibraryLikeAnyOther()
        {
            var store = new RackProjectStore();
            var project = store.Deserialize(store.Serialize(RackProject.ForSteelFrame(Frame)));
            Assert.Equal(RackSystemKind.SteelFrame, project.Kind);
            Assert.Equal((RackSystemKind)11, project.Kind); // FROZEN
            Assert.Equal("Marco 1", RackDesignLibrary.EntryOf("x.rackcad.json", project, RackCad.Application.Systems.Shared.SystemRegistry.Default).Name);
            Assert.Throws<InvalidOperationException>(() => store.Serialize(RackProject.ForSteelFrame(null)));
        }

        [Fact]
        public void TheWordsOfItsViewsAreItsOwn()
        {
            Assert.Equal(new[] { "marco-frontal", "marco-lateral-derecha", "marco-planta" }, SteelColumnViews.Kinds.Select(SteelFrameViewWords.Of)); // FROZEN
            Assert.All(SteelColumnViews.Kinds, kind => Assert.Equal(kind, SteelFrameViewWords.KindOf(SteelFrameViewWords.Of(kind))));
            Assert.Null(SteelFrameViewWords.KindOf(RackEmbedDocument.ViewPlanta));
        }

        // ------------------------------------------------------------------ the register of the drawing

        [Fact]
        public void TheRegisterKeepsTheTemplatesOfFramesAndTheyKeepTheRest()
        {
            var register = Register(M1);
            Assert.Equal(M1, Assert.Single(register.Frames));
            var with = JsonNode.Parse(register.Json)!;
            with["Otra"] = 5;
            var read = DrawingTemplatesRegister.Parse(with.ToJsonString());
            Assert.Contains("\"Otra\":5", read.WithFrames(new[] { M1 with { Name = "M-1B" } }));
            Assert.Equal(M1, Assert.Single(DrawingTemplatesRegister.Parse(read.With(read.Cabeceras, read.Systems)).Frames)); // the page of the other templates does not lose them
            Assert.DoesNotContain("Marcos", register.WithFrames(Array.Empty<SteelFrameTemplate>()));

            with["Marcos"]![0]!["SchemaVersion"] = "9.0";
            Assert.False(DrawingTemplatesRegister.Parse(with.ToJsonString()).IsReadable); // of a later version: it is never written over
        }

        // ------------------------------------------------------------------ opening one

        [Fact]
        public void AFrameOfTheDrawingOpensWithTheNameOfItsRackAndTheTemplatesOfTheDrawing()
        {
            var linked = SteelFrameTemplates.Follow(Frame, M1);
            var read = SteelFrameDoorRules.AnswerForOpen(4, "r1", Drawing(Register(M1), View(linked, "R1", name: "Norte"), View(linked, "R1", SteelColumnViewKind.Planta, "Norte")));
            Assert.Equal((true, "Norte", (string)null), (read.Opens, read.Name, read.Reason));
            Assert.Equal(linked with { Name = "Norte" }, read.Frame);
            Assert.Equal(("M-1", 1), (read.Templates[0].Template.Name, read.Templates[0].Frames.Count)); // one frame, whatever views it has

            // With no rack asked, only the templates; one a frame brought from another drawing is there too.
            var templates = SteelFrameDoorRules.AnswerForOpen(5, null, Drawing(Register(), View(linked, "R1")));
            Assert.False(templates.Opens);
            Assert.Null(templates.Reason);
            Assert.Equal(M1, Assert.Single(templates.Templates).Template);
        }

        [Fact]
        public void TheReadBringsTheTemplatesOfColumnsAndBeamsToo()
        {
            var (beam, column) = (new SteelBeamTemplate("B1", "V-1", SteelColumnTestKit.Haunched), new SteelColumnTemplate("K1", "C-1", SteelFrameTestKit.ColumnC1));
            var register = DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Parse(Register(M1).WithBeams(new[] { beam })).WithColumns(new[] { column }));
            Assert.Equal(M1, Assert.Single(register.Frames)); // each list keeps the others
            var none = DrawingTemplatesRegister.Parse(register.WithFrames(Array.Empty<SteelFrameTemplate>()));
            Assert.Equal((beam, column), (Assert.Single(none.Beams), Assert.Single(none.Columns)));
            foreach (var read in new[] { SteelFrameDoorRules.AnswerForOpen(1, null, Drawing(register)), SteelFrameDoorRules.AnswerForOpen(1, "R1", Drawing(register, View(Frame, "R1"))) })
                Assert.Equal((beam, column), (Assert.Single(read.Beams), Assert.Single(read.Columns)));

            // The column a frame copied from a template does not follow it: the register of the drawing does not get it from the frame.
            var copied = Frame.Both(side => side with { ColumnTemplateId = "K1", ColumnTemplateName = "C-1" });
            Assert.Empty(SteelFrameDoorRules.AnswerForOpen(1, null, Drawing(Register(), View(copied, "R1"))).Columns);
            Assert.Null(Plan(Ask(copied, "R1"), Drawing(register, View(copied, "R1"))).RegisterJson);
        }

        [Fact]
        public void WhatIsNotOneWholeFrameDoesNotOpenNorIsWritten()
        {
            var view = View(Frame, "R1");
            void Why(string reason, params RackEmbedDocument[] views)
            {
                Assert.StartsWith(reason, SteelFrameDoorRules.AnswerForOpen(1, "R1", Drawing(Register(), views)).Reason);
                Assert.StartsWith(reason, Plan(Ask(Frame, "R1"), Drawing(Register(), views)).Reason);
            }

            Why(SteelFrameDoorTexts.Gone);
            Why(SteelFrameDoorTexts.Divergent("Marco 1"), view, View(Frame with { Height = 200 }, "R1", SteelColumnViewKind.Planta));
            var unknown = View(Frame, "R1");
            unknown.View = "de-otra-version";
            Why(SteelFrameDoorTexts.UnknownView("Marco 1"), view, unknown);
            var other = View(Frame, "R1");
            other.Kind = RackEmbedDocument.KindSelective;
            Why(SteelFrameDoorTexts.NotAFrame, other);
            var broken = View(Frame, "R1");
            broken.Design = "{}";
            Why("Los datos del marco «Marco 1» no se leen", broken);
        }

        // ------------------------------------------------------------------ writing one

        [Fact]
        public void ANewFrameTakesItsNameAndEveryViewOfAnOldOneIsRedrawn()
        {
            var made = Plan(Ask(Frame with { Name = string.Empty }, null, SteelColumnViewKind.Planta, SteelColumnViewKind.Frontal, SteelColumnViewKind.Planta), Drawing(Register()));
            Assert.True(made.CanWrite, made.Reason);
            Assert.Equal("Marco 1", made.Frame.Name);
            Assert.Equal(new[] { SteelColumnViewKind.Frontal, SteelColumnViewKind.Planta }, made.Insert);
            Assert.Empty(made.Racks);
            Assert.Null(made.RegisterJson); // nothing of the templates changes
            Assert.Equal(SteelFrameDoorTexts.NoViews, Plan(Ask(Frame, null), Drawing(Register())).Reason);

            var drawing = Drawing(Register(), View(Frame, "R0"), View(Frame, "R1"), View(Frame, "R1", SteelColumnViewKind.Planta));
            var update = Plan(Ask(Frame with { Height = 300, Name = " " }, "r1", SteelColumnViewKind.LateralRight), drawing);
            Assert.True(update.CanWrite, update.Reason);
            var rack = Assert.Single(update.Racks);
            Assert.Equal(("Marco 1", 300.0), (rack.Frame.Name, rack.Frame.Height)); // in blank it keeps its name
            Assert.Equal(new[] { (1, SteelColumnViewKind.Frontal), (2, SteelColumnViewKind.Planta) }, rack.Views);
            Assert.Equal(rack.DesignJson, update.DesignJson); // the new view keeps the same design

            Assert.StartsWith("El marco tiene errores", Plan(Ask(Frame with { Height = 1 }, "R1"), drawing).Reason);
        }

        [Fact]
        public void AFrameFollowsItsTemplateWhileItIsAsItIs()
        {
            var linked = SteelFrameTemplates.Follow(Frame, M1);
            var drawing = Drawing(Register(M1 with { Name = "M-1 nueva" }), View(linked, "R1"));

            var longer = Plan(Ask(linked with { Span = 300, Height = 200, HeightMode = SteelFrameHeightMode.Clear }, "R1"), drawing); // its measures are its own
            Assert.Equal(("T1", "M-1 nueva"), (longer.Frame.TemplateId, longer.Frame.TemplateName));
            Assert.Empty(longer.Notes);

            var changed = Plan(Ask(linked with { Content = Other }, "R1"), drawing);
            Assert.Null(changed.Frame.TemplateId);
            Assert.Contains("Ya no sigue a la plantilla «M-1 nueva»", Assert.Single(changed.Notes));
            Assert.Null(changed.RegisterJson);

            // One of the library brings its template to the drawing.
            var joined = Plan(Ask(linked, null, SteelColumnViewKind.Frontal), Drawing(Register()));
            Assert.Equal("T1", joined.Frame.TemplateId);
            Assert.Equal(M1, Assert.Single(DrawingTemplatesRegister.Parse(joined.RegisterJson).Frames));
            Assert.Null(Plan(Ask(linked, null, SteelColumnViewKind.Frontal), Drawing(Register(M1 with { Id = "T2" }))).Frame.TemplateId); // another one has its name
        }

        // ------------------------------------------------------------------ the templates

        [Fact]
        public void SavingATemplateRedrawsEveryFrameThatFollowsItAndNoOther()
        {
            var linked = SteelFrameTemplates.Follow(Frame, M1);
            var drawing = Drawing(Register(M1), View(Frame, "R0"), View(linked with { Height = 235 }, "R1"), View(linked, "R2"), View(linked, "R2", SteelColumnViewKind.Planta), View(linked with { Height = 300 }, "R3"));
            var changed = M1 with { Content = Other };

            var plan = Plan(Template(SteelFrameTemplateAction.Save, changed, linked with { Content = Other, Height = 290 }, "R2"), drawing);
            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(new[] { ("R2", 290.0), ("R1", 235.0), ("R3", 300.0) }, plan.Racks.Select(rack => (rack.RackId, rack.Frame.Height)));
            Assert.All(plan.Racks, rack => Assert.Equal((Other, "T1"), (rack.Frame.Content, rack.Frame.TemplateId)));
            Assert.Equal(changed, Assert.Single(DrawingTemplatesRegister.Parse(plan.RegisterJson).Frames));
            Assert.Equal("Se guardó la plantilla «M-1» y AutoCAD volvió a dibujar el marco «Marco 1» y otros 2 marcos que la siguen. Un «U» lo deshace.",
                SteelFrameDoorTexts.Done(Template(SteelFrameTemplateAction.Save, changed, linked, "R2"), "R2", plan, null).Message);

            // Without a frame of the drawing in the page, only the ones that follow it; a new one changes no frame but the one of the page.
            Assert.Equal(new[] { "R1", "R2", "R3" }, Plan(Template(SteelFrameTemplateAction.Save, changed), drawing).Racks.Select(rack => rack.RackId));
            var made = Plan(Template(SteelFrameTemplateAction.Save, new SteelFrameTemplate("T2", "M-2", Frame.Content), Frame, "R0"), drawing);
            Assert.Equal(("R0", "T2", "M-2"), (Assert.Single(made.Racks).RackId, made.Racks[0].Frame.TemplateId, made.Racks[0].Frame.TemplateName));
            Assert.Equal(2, DrawingTemplatesRegister.Parse(made.RegisterJson).Frames.Count);
        }

        [Fact]
        public void ATemplateThatAFrameCannotTakeIsNotSaved()
        {
            var linked = SteelFrameTemplates.Follow(Frame, M1);
            // A gusset longer than the beam of one of them.
            var far = M1 with { Content = M1.Content with { Left = M1.Content.Left with { Joint = M1.Content.Left.Joint with { EndPlate = M1.Content.Left.Joint.EndPlate with { Haunch = M1.Content.Left.Joint.EndPlate.Haunch with { Along = 100 } } } } } };
            var plan = Plan(Template(SteelFrameTemplateAction.Save, far), Drawing(Register(M1), View(linked, "R1"), View(linked with { Name = "Corto", Span = 100 }, "R2")));
            Assert.False(plan.CanWrite);
            Assert.StartsWith("El marco «Corto», de 100\" de claro y 144\" de alto, no puede tomar esta plantilla: ", plan.Reason);

            Assert.Contains("Ya hay otra plantilla", Plan(Template(SteelFrameTemplateAction.Save, new SteelFrameTemplate("T2", "m-1 ", Frame.Content)), Drawing(Register(M1))).Reason);
            Assert.Equal(SteelFrameDoorTexts.TemplateGone, Plan(Template(SteelFrameTemplateAction.Delete, M1), Drawing(Register())).Reason);
            Assert.False(Plan(Template(SteelFrameTemplateAction.Save, M1), Drawing(DrawingTemplatesRegister.Parse("no"))).CanWrite); // a register that is not read is never written over
            Assert.True(Plan(Ask(Frame, "R1"), Drawing(DrawingTemplatesRegister.Parse("no"), View(Frame, "R1"))).CanWrite); // and does not keep a frame from being written
        }

        // What a later version wrote in a frame stays when this one writes it, the one of the page and the ones of its template.
        [Fact]
        public void WhatThisVersionDoesNotKnowIsWrittenBack()
        {
            RackEmbedDocument Later(string id)
            {
                var view = View(SteelFrameTemplates.Follow(Frame, M1), id);
                var root = JsonNode.Parse(view.Design)!;
                root["SteelFrame"]!["Pintura"] = "gris";
                view.Design = root.ToJsonString();
                return view;
            }

            var drawing = Drawing(Register(M1), Later("R1"), Later("R2"));
            Assert.Contains("Pintura", Plan(Ask(Frame with { Height = 300 }, "R1"), drawing).DesignJson);
            Assert.All(Plan(Template(SteelFrameTemplateAction.Rename, M1 with { Name = "Otra" }), drawing).Racks, rack => Assert.Contains("Pintura", rack.DesignJson));
        }

        // A frame whose measures give it something to look at that the one of the page does not have is drawn, and it is named.
        [Fact]
        public void AFrameWhoseMeasuresNeedALookIsNamed()
        {
            var linked = SteelFrameTemplates.Follow(Frame, M1);
            var plan = Plan(Template(SteelFrameTemplateAction.Save, M1, linked, "R1"), Drawing(Register(M1), View(linked, "R1"), View(linked with { Name = "Largo", Span = 700 }, "R2"), View(linked with { Name = "Igual" }, "R3")));
            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal("Por sus medidas, revisa los avisos del marco «Largo»: ábrelo en la página.", Assert.Single(plan.Notes));
        }

        [Fact]
        public void ATemplateIsRenamedAndDeletedWithoutChangingItsFrames()
        {
            var linked = SteelFrameTemplates.Follow(Frame, M1);
            var drawing = Drawing(Register(M1), View(linked, "R1"), View(Frame, "R0"));

            var renamed = Plan(Template(SteelFrameTemplateAction.Rename, M1 with { Name = "Túnel", Content = null }), drawing);
            Assert.Equal((linked with { TemplateName = "Túnel" }, "R1"), (Assert.Single(renamed.Racks).Frame, renamed.Racks[0].RackId));
            Assert.Equal(M1 with { Name = "Túnel" }, Assert.Single(DrawingTemplatesRegister.Parse(renamed.RegisterJson).Frames));

            var deleted = Plan(Template(SteelFrameTemplateAction.Delete, M1), drawing);
            Assert.Equal(Frame, Assert.Single(deleted.Racks).Frame);
            Assert.Empty(DrawingTemplatesRegister.Parse(deleted.RegisterJson).Frames);
        }

        // ------------------------------------------------------------------ between two points

        [Fact]
        public void BetweenTwoPointsTheSpanIsWhatThereIsBetweenThem()
        {
            var catalog = SteelFrameTestKit.Catalog;
            var (x, y, angle, frame) = SteelFrameDoorRules.Between(Frame, catalog, 10, 5, 310, 5);
            Assert.Equal((10.0, 5.0, 0.0, 300.0), (x, y, angle, frame.Span));

            // From inner face to inner face its axis is half a column behind; picked from the right, column A is still the one at the left.
            var faces = Frame with { SpanMode = SteelFrameSpanMode.Faces };
            (x, y, angle, frame) = SteelFrameDoorRules.Between(faces, catalog, 310, 5, 10, 5);
            Assert.Equal((10 - 6.05, 5.0, 0.0, 300.0), (Math.Round(x, 4), y, angle, frame.Span));
            Assert.Equal((300.0, 312.1), (Math.Round(frame.Parts().SpanOfFaces, 4), Math.Round(frame.Parts().SpanOfAxes, 4)));

            // In a plan it is turned with them.
            (x, y, angle, frame) = SteelFrameDoorRules.Between(faces, catalog, 0, 0, 0, 200);
            Assert.Equal((0.0, -6.05, Math.Round(Math.PI / 2, 6), 200.0), (Math.Round(x, 4), Math.Round(y, 4), Math.Round(angle, 6), frame.Span));

            // What the span itself gives to look at is said when it is written; what the page already said is not.
            var asked = Ask(Frame with { Span = 700 }, null, SteelColumnViewKind.Frontal) with { ByTwoPoints = true };
            Assert.Contains("la regla de claro entre 24", Assert.Single(Plan(asked, Drawing(Register())).Notes));
            Assert.Empty(Plan(asked with { Frame = Frame.Joint(_ => SteelFrameJoints.New(SteelFrameJointKind.Seat)) }, Drawing(Register())).Notes);
            Assert.StartsWith("El marco tiene errores", Plan(asked with { Frame = Frame with { Span = 20 } }, Drawing(Register())).Reason);
        }

        [Fact]
        public void TheBlocksOfAFrameHaveTheirName()
        {
            Assert.Equal("RACKCAD_MARCO_Marco_nino_3_FRONTAL", SteelFrameBlockNames.Suggest("Marco niño 3", SteelColumnViewKind.Frontal));
            Assert.Equal("RACKCAD_MARCO_M-1_PLANTA_3", SteelFrameBlockNames.Free("M-1", SteelColumnViewKind.Planta, name => name.EndsWith("PLANTA") || name.EndsWith("_2")));
            Assert.InRange(SteelFrameBlockNames.Suggest(new string('x', 400), SteelColumnViewKind.LateralRight).Length, 100, 240);
        }
    }
}
