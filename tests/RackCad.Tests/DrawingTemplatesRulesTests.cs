using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;
using RackCad.Application.RackFrames;

namespace RackCad.Tests
{
    /// <summary>
    /// I-76: the templates of a drawing. The register and the racks say which there are and where they are used; a change is planned for every
    /// rack that uses the template or for none.
    /// </summary>
    public class DrawingTemplatesRulesTests
    {
        private static readonly RackCatalog Catalog = SelectiveTemplateFixtures.Catalog;

        private static readonly ProjectVariablesReadResult NoVariables = ProjectVariablesReadResult.Absent();

        private static DrawingCabeceraTemplate Template(string id = "t1", string name = "Reforzada", double height = 240.0, bool eachPost = false)
            => SelectiveTemplateFixtures.Template(id, name, height, eachPost);

        private static DrawingTemplatesRegister Register(params DrawingCabeceraTemplate[] templates)
            => DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.With(templates));

        private static TemplateRackSource Rack(string id, SelectivePalletDesign design, string name = null)
            => new TemplateRackSource(id, name ?? id, new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(design, id, name ?? id)));

        private static SelectivePalletDesign With(DrawingCabeceraTemplate template, params string[] posts) => SelectiveTemplateFixtures.With(template, posts);

        private static DrawingTemplatesSnapshot Read(DrawingTemplatesRegister register, params TemplateRackSource[] racks)
            => DrawingTemplatesRules.Read(register, racks, NoVariables, Catalog);

        private static TemplatesWritePlan Plan(DrawingTemplatesRegister register, TemplateRackSource[] racks, DrawingCabeceraTemplate template,
            string[] keep = null, string delete = null, string replacement = null, string fingerprint = null)
            => DrawingTemplatesRules.PlanWrite(register, racks, NoVariables, Catalog,
                new TemplatesDoorWrite(7, new SessionId(1), fingerprint ?? Read(register, racks).Fingerprint, template, keep, delete, replacement));

        private static IEnumerable<double> Heights(UpdateAllItem item) => item.Selective.System.PostCabeceras.Select(c => c?.Height ?? 0.0);

        // ------------------------------------------------------------------ the register

        [Fact]
        public void Register_RoundTrips_AndKeepsWhatALaterBuildAdded()
        {
            var json = DrawingTemplatesRegister.Empty.With(new[] { Template(), Template("t2", "Otra", eachPost: true) });
            var node = JsonNode.Parse(json).AsObject();
            node["Largueros"] = new JsonArray(JsonValue.Create("L1"));

            var register = DrawingTemplatesRegister.Parse(node.ToJsonString());

            Assert.True(register.IsReadable);
            Assert.Equal(new[] { ("t1", false), ("t2", true) }, register.Cabeceras.Select(t => (t.Id, t.EachPostHeight)));
            Assert.Contains("\"Largueros\":[\"L1\"]", register.With(register.Cabeceras.Take(1)));
        }

        [Theory]
        [InlineData("")]
        [InlineData("no es json")]
        [InlineData("{\"SchemaVersion\":2,\"Cabeceras\":[]}")]
        [InlineData("{\"SchemaVersion\":1,\"Cabeceras\":5}")] // one entry that is not read is another thing: DrawingTemplatesUnreadEntryTests (H264)
        public void Register_WhatCannotBeReadIsNeverWrittenOver(string json)
        {
            var register = DrawingTemplatesRegister.Parse(json);

            Assert.False(register.IsReadable);
            Assert.Throws<InvalidOperationException>(() => register.With(Array.Empty<DrawingCabeceraTemplate>()));
            Assert.False(Read(register).IsReadable);
            var plan = DrawingTemplatesRules.PlanWrite(register, Array.Empty<TemplateRackSource>(), NoVariables, Catalog, new TemplatesDoorWrite(1, new SessionId(1), null, Template()));
            Assert.False(plan.CanWrite);
            Assert.Null(plan.RegisterJson);
        }

        [Fact]
        public void Register_TwoTemplatesWithOneIdAreNotRead()
        {
            Assert.False(DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.With(new[] { Template(), Template("T1", "Otra") })).IsReadable);
        }

        // ------------------------------------------------------------------ which there are and where

        [Fact]
        public void Read_ListsTheRegisterAndWhatTheRacksCarry_WithTheirPostsAndLoads()
        {
            var snapshot = Read(Register(Template("sola", "Sin uso")), Rack("B", With(Template(), "t1", null, "t1", "t1")), Rack("A", With(Template())),
                Rack("C", SelectiveTemplateFixtures.Design()));

            Assert.Equal(new[] { "Reforzada", "Sin uso" }, snapshot.Templates.Select(t => t.Template.Name));
            Assert.Empty(snapshot.Find("sola").Uses);
            var uses = snapshot.Find("T1").Uses;
            Assert.Equal(new[] { ("A", "P1 a P4"), ("B", "P1, P3, P4") }, uses.Select(u => (u.RackName, u.Where)));
            Assert.All(uses.SelectMany(u => u.Posts), p => Assert.True(p.TopLoadLevel > 100.0));
            Assert.Null(snapshot.Notice);
        }

        [Fact]
        public void Read_TheRegisterRules_AndARackWithAnotherRecipeIsAnOlderVersion()
        {
            var snapshot = Read(Register(Template(name: "Nombre nuevo", height: 288.0)), Rack("A", With(Template())), Rack("B", With(Template(height: 288.0))));

            var entry = Assert.Single(snapshot.Templates);
            Assert.Equal(("Nombre nuevo", 288.0), (entry.Template.Name, entry.Template.Cabecera.Height));
            Assert.Equal(new[] { false, true }, entry.Uses.Select(entry.IsCurrent)); // the name alone does not make a version
        }

        [Fact]
        public void Read_WithoutRegisterTheVersionMostRacksHaveRules()
        {
            var snapshot = Read(DrawingTemplatesRegister.Empty, Rack("A", With(Template(height: 264.0))), Rack("B", With(Template())), Rack("C", With(Template())));

            Assert.Equal(240.0, Assert.Single(snapshot.Templates).Template.Cabecera.Height);
        }

        [Fact]
        public void Read_TheTemplatesOfARackWithTwoOfThemAreCountedApart_ByFondo()
        {
            var design = With(Template(), "t1", "t1", "t2", null);
            design.CabeceraTemplates.Add(Template("t2", "Otra"));
            design.DepthCount = 2;
            design.ExtraFondoBays.Add(SelectiveTemplateFixtures.Design().Bays.ToList());
            design.PostCabeceraTemplateIds.Add(new List<string> { null, "t1", "t1", "t1" });

            var snapshot = Read(DrawingTemplatesRegister.Empty, Rack("A", design));

            Assert.Equal("Fondo 1: P1, P2 · Fondo 2: P2 a P4", Assert.Single(snapshot.Find("t1").Uses).Where);
            Assert.Equal("Fondo 1: P3", Assert.Single(snapshot.Find("t2").Uses).Where);
        }

        [Fact]
        public void Read_ARackThatCannotBeReadIsNamed()
        {
            var snapshot = Read(DrawingTemplatesRegister.Empty, new TemplateRackSource("X", "Roto", "{\"CabeceraTemplates\": 5"), Rack("A", With(Template())));

            Assert.True(snapshot.IsReadable);
            Assert.Contains("«Roto»", snapshot.Notice);
            Assert.Single(snapshot.Templates);
        }

        [Fact]
        public void Offered_GivesTheSameTemplatesWithoutResolvingTheRacks()
        {
            var racks = new[] { Rack("A", With(Template())) };
            Assert.Equal(new[] { "Otra", "Reforzada" }, DrawingTemplatesRules.Offered(Register(Template("t2", "Otra")), racks, NoVariables).Select(t => t.Name));
            Assert.Empty(DrawingTemplatesRules.Offered(DrawingTemplatesRegister.Parse(""), racks, NoVariables));
        }

        // ------------------------------------------------------------------ the change

        [Fact]
        public void Save_EveryRackThatUsesItTakesIt_AndOnlyThose()
        {
            var racks = new[] { Rack("A", With(Template())), Rack("B", With(Template("t2", "Otra"))), Rack("C", With(Template(), "t1", null, null, null)) };

            var plan = Plan(Register(Template()), racks, Template(height: 288.0));

            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(new[] { "A", "C" }, plan.Racks.Select(i => i.RackId));
            Assert.All(plan.Racks, i => Assert.True(i.IsWellFormed));
            Assert.Equal(new[] { 288.0, 288.0, 288.0, 288.0 }, Heights(plan.Racks[0]));
            Assert.Equal(new[] { 288.0, 0.0, 0.0, 0.0 }, Heights(plan.Racks[1]));
            Assert.Equal(288.0, DrawingCabeceraTemplates.Find(plan.Racks[0].Selective.Design.CabeceraTemplates, "t1").Cabecera.Height);
            var stored = DrawingTemplatesRegister.Parse(plan.RegisterJson).Cabeceras;
            Assert.Equal(new[] { ("t2", 240.0), ("t1", 288.0) }, stored.Select(t => (t.Id, t.Cabecera.Height))); // the one only a rack had goes to the register too
            Assert.Contains("se actualizaron 2 racks", plan.DoneText);
        }

        [Fact]
        public void Save_TheWriteOfEachRackIsTheOneItsActualizarWouldPlan()
        {
            var racks = new[] { Rack("A", With(Template()), "Rack 1") };

            var item = Assert.Single(Plan(Register(Template()), racks, Template(height: 288.0)).Racks);

            var check = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, racks[0].DesignJson, NoVariables, item.Selective, Catalog);
            Assert.True(check.CanWrite, check.Reason);
            Assert.Equal("Rack 1", item.Selective.Name);
        }

        [Fact]
        public void Save_ARackBelowItsLoadsStopsThemAll_UnlessItKeepsItsOwn()
        {
            var low = SelectiveTemplateFixtures.Design();
            foreach (var i in new[] { 0, 1, 2 }) low.Bays[i] = SelectiveTemplateFixtures.Bay(1);
            low.CabeceraTemplates.Add(Template());
            low.PostCabeceraTemplateIds.Add(new List<string> { "t1", "t1", "t1", "t1" });
            var racks = new[] { Rack("Bajo", low), Rack("Alto", With(Template())) };
            var shorter = Template(height: 100.0);

            var refused = Plan(Register(Template()), racks, shorter);

            Assert.False(refused.CanWrite);
            Assert.Empty(refused.Racks);
            Assert.Contains("«Alto»: La plantilla «Reforzada» mide 100 in", refused.Reason);
            Assert.DoesNotContain("«Bajo»", refused.Reason);
            Assert.Equal(4, Read(Register(Template()), racks).Find("t1").Uses.Single(u => u.RackId == "Alto").TooLow(shorter).Count); // the page says it before

            var plan = Plan(Register(Template()), racks, shorter, keep: new[] { "ALTO" });
            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(new[] { 240.0, 240.0, 240.0, 240.0 }, Heights(plan.Racks.Single(i => i.RackId == "Alto")));
            Assert.Empty(plan.Racks.Single(i => i.RackId == "Alto").Selective.Design.CabeceraTemplates);
            Assert.Equal(100.0, Heights(plan.Racks.Single(i => i.RackId == "Bajo")).First());
            Assert.Contains("1 rack se quedó con su cabecera como propia", plan.DoneText);
        }

        /// <summary>
        /// A rack already saved with a template at a short clear. What is saved is the template, not the cabecera of each post: the page says it is up to
        /// date and writes nothing by itself, and any write of the rack, as the one of a note in the template, draws it with its celosía.
        /// </summary>
        [Fact]
        public void Save_ARackWithATemplateAtAShortClearIsUpToDate_AndItsNextWriteHasTheCelosia()
        {
            var racks = new[] { Rack("A", With(SelectiveTemplateFixtures.ShortClear())) };
            var register = Register(SelectiveTemplateFixtures.ShortClear());

            var snapshot = Read(register, racks);
            var entry = Assert.Single(snapshot.Templates);
            Assert.True(entry.IsCurrent(Assert.Single(entry.Uses)));
            Assert.Empty(Plan(register, racks, SelectiveTemplateFixtures.ShortClear()).Racks);

            var noted = SelectiveTemplateFixtures.ShortClear();
            noted.Cabecera.Horizontals[0].Notes = "revisada";
            var item = Assert.Single(Plan(register, racks, noted).Racks);
            Assert.Equal(4, item.Selective.System.PostCabeceras.Count);
            Assert.All(item.Selective.System.PostCabeceras, cabecera => SelectiveTemplateFixtures.AssertOnlyTheClosingsAreBare(cabecera));
        }

        [Fact]
        public void Save_ANewNameOrANewTemplateRedrawsNothing()
        {
            var racks = new[] { Rack("A", With(Template())) };

            var renamed = Plan(Register(Template()), racks, Template(name: " Otro nombre "));
            var made = Plan(Register(Template()), racks, Template("nueva", "Nueva"));

            Assert.Empty(renamed.Racks);
            Assert.Equal("Otro nombre", Assert.Single(DrawingTemplatesRegister.Parse(renamed.RegisterJson).Cabeceras).Name);
            Assert.Empty(made.Racks);
            Assert.Equal(2, DrawingTemplatesRegister.Parse(made.RegisterJson).Cabeceras.Count);
        }

        [Fact]
        public void Save_ChangingHowItTakesTheHeightReachesTheRacks()
        {
            var plan = Plan(Register(Template()), new[] { Rack("A", With(Template())) }, Template(eachPost: true));

            var item = Assert.Single(plan.Racks);
            Assert.All(Enumerable.Range(0, 4), p => Assert.Equal(SelectiveCabeceraTemplates.PostHeight(item.Selective.System, 0, p), item.Selective.System.PostCabeceras[p].Height));
        }

        [Fact]
        public void Save_ANameAnotherTemplateHasIsRefused()
        {
            Assert.Contains("Ya hay una plantilla con ese nombre", Plan(Register(Template(), Template("t2", "Otra")), Array.Empty<TemplateRackSource>(), Template(name: "otra")).Reason);
            Assert.Contains("Escribe un nombre", Plan(Register(Template()), Array.Empty<TemplateRackSource>(), Template(name: " ")).Reason);
        }

        [Fact]
        public void Write_OfAPageThatIsNoLongerTheDrawingIsRefused()
        {
            var shown = Read(Register(Template()), Rack("A", With(Template())));

            var another = Plan(Register(Template()), new[] { Rack("A", With(Template(), "t1", "t1", null, null)) }, Template(height: 288.0), fingerprint: shown.Fingerprint);
            var register = Plan(Register(Template(height: 264.0)), new[] { Rack("A", With(Template())) }, Template(height: 288.0), fingerprint: shown.Fingerprint);

            Assert.Equal(DrawingTemplatesRules.ChangedText, another.Reason);
            Assert.Equal(DrawingTemplatesRules.ChangedText, register.Reason);
        }

        [Fact]
        public void Delete_LeavesEachRackItsOwnCopy_OrPutsAnotherTemplate()
        {
            var racks = new[] { Rack("A", With(Template())) };
            var register = Register(Template(), Template("t2", "Otra", 264.0));

            var own = Plan(register, racks, null, delete: "t1");
            var swap = Plan(register, racks, null, delete: "t1", replacement: "T2");

            Assert.Equal(new[] { 240.0, 240.0, 240.0, 240.0 }, Heights(Assert.Single(own.Racks)));
            Assert.Empty(own.Racks[0].Selective.Design.CabeceraTemplates);
            Assert.Equal(new[] { 264.0, 264.0, 264.0, 264.0 }, Heights(Assert.Single(swap.Racks)));
            Assert.Equal("t2", Assert.Single(swap.Racks[0].Selective.Design.CabeceraTemplates).Id);
            Assert.All(new[] { own, swap }, p => Assert.Equal("t2", Assert.Single(DrawingTemplatesRegister.Parse(p.RegisterJson).Cabeceras).Id));
            Assert.False(Plan(register, racks, null, delete: "nadie").CanWrite);
            Assert.False(Plan(register, racks, null, delete: "t1", replacement: "t1").CanWrite);
        }

        [Fact]
        public void Delete_ADrawingOfTheCabeceraTipoWorksTheSame()
        {
            var document = SelectivePalletDesignDocument.From(SelectiveTemplateFixtures.Design(), "A", "A");
            document.CabeceraType = new SelectiveCabeceraTypeDocument { Name = "Tipo anterior", Cabecera = RackFrameProjectDocument.FromConfiguration(SelectiveTemplateFixtures.Recipe()) };
            var racks = new[] { new TemplateRackSource("A", "A", new SelectivePalletDesignStore().Serialize(document)) };
            var entry = Assert.Single(Read(DrawingTemplatesRegister.Empty, racks).Templates);
            Assert.Equal("Tipo anterior", entry.Template.Name);

            var changed = DrawingCabeceraTemplates.CopyOf(entry.Template);
            changed.Cabecera = SelectiveTemplateFixtures.Recipe(288.0);

            Assert.Equal(new[] { 288.0, 288.0, 288.0, 288.0 }, Heights(Assert.Single(Plan(DrawingTemplatesRegister.Empty, racks, changed).Racks)));
        }

        // ------------------------------------------------------------------ what a template carries, in words

        private static string Fact(DrawingCabeceraTemplate template, string label) => DrawingTemplateFacts.Of(template, Catalog).Single(f => f.Label == label).Value;

        [Fact]
        public void Facts_SayEachSideOnlyWhenTheyDiffer_AndNeverWhatTheRackPuts()
        {
            var template = Template();
            Assert.Equal("Sin refuerzo", Fact(template, "Refuerzo"));
            Assert.Equal("240 in", Fact(template, "Alto"));
            Assert.DoesNotContain(Fact(template, "Postes"), c => c == '\n' || c == '\r');

            template.EachPostHeight = true;
            template.Cabecera.LeftPost.HasReinforcement = true;
            template.Cabecera.LeftPost.ReinforcementHeight = 120.0;

            Assert.Equal("Alto de cada poste", Fact(template, "Alto"));
            Assert.Equal("Izquierdo: Hasta 120 in · Derecho: Sin refuerzo", Fact(template, "Refuerzo"));
            Assert.EndsWith("con refuerzo", DrawingTemplateFacts.Summary(template));
            Assert.DoesNotContain(DrawingTemplateFacts.Of(template, Catalog), f => f.Label.Contains("ondo") || f.Label.Contains("eralte"));

            var structural = new DrawingCabeceraTemplate { Id = "s", Name = "S", Cabecera = SelectiveTemplateFixtures.Structural(240.0) };
            Assert.Equal("Estructural atornillada", Fact(structural, "Tipo"));
            Assert.DoesNotContain(DrawingTemplateFacts.Of(structural, Catalog), f => f.Label == "Refuerzo");
        }

        [Fact]
        public void Changes_NameEachFactThatChanged_AndNeverHideOneThatHasNoFact()
        {
            Assert.Empty(DrawingTemplateFacts.Changes(Template(), Template(), Catalog));
            Assert.Equal(new[] { "Nombre: Reforzada → Otra" }, DrawingTemplateFacts.Changes(Template(), Template(name: "Otra"), Catalog));
            Assert.Contains("Alto: 240 in → 264 in", DrawingTemplateFacts.Changes(Template(), Template(height: 264.0), Catalog));

            // The depth and the peralte are not of the template.
            var other = Template();
            other.Cabecera.Depth = 60.0;
            other.Cabecera.PostPeralte = 5.0;
            Assert.Empty(DrawingTemplateFacts.Changes(Template(), other, Catalog));

            // A change without a line of its own is said all the same.
            var turned = Template();
            turned.Cabecera.BracingPanels[0].DiagonalDirection = DiagonalDirection.UpLeft;
            Assert.Equal("Detalles de la celosía, los perfiles o las conexiones", Assert.Single(DrawingTemplateFacts.Changes(Template(), turned, Catalog)));
        }

        [Fact]
        public void Facts_WithTheHeightOfEachPost_DoNotSayWhatIsOnlyOfTheRecipe()
        {
            var template = Template(eachPost: true);
            foreach (var post in new[] { template.Cabecera.LeftPost, template.Cabecera.RightPost })
            {
                post.HasReinforcement = true;
                post.ReinforcementHeight = 240.0;
            }

            Assert.Equal("Todo el poste", Fact(template, "Refuerzo"));
            Assert.Equal("Alto de cada poste · con refuerzo", DrawingTemplateFacts.Summary(template));

            template.EachPostHeight = false;
            Assert.Equal("Hasta 240 in", Fact(template, "Refuerzo"));
            Assert.Contains("paneles", DrawingTemplateFacts.Summary(template));

            Assert.Equal("Los de cada rack", Fact(new DrawingCabeceraTemplate { Id = "s", Name = "S", Cabecera = SelectiveTemplateFixtures.Structural(240.0) }, "Postes"));
        }

        // ------------------------------------------------------------------ a rack that is written

        [Fact]
        public void TheTemplatesOfARackJoinTheRegisterWhenItIsWritten_SoTheyStayWhenNoPostUsesThem()
        {
            var made = SelectivePalletDesignDocument.From(With(Template()), "r1", "A");

            var first = DrawingTemplatesRules.Adopt(DrawingTemplatesRegister.Empty, made, null);

            var register = DrawingTemplatesRegister.Parse(first);
            Assert.Equal("Reforzada", Assert.Single(register.Cabeceras).Name);
            Assert.True(DrawingCabeceraTemplates.SameVersion(Template(), register.Cabeceras[0]));
            // The same rack again, and then with no template: nothing to write, and the template is still there.
            var plain = SelectivePalletDesignDocument.From(SelectiveTemplateFixtures.Design(), "r1", "A");
            Assert.Null(DrawingTemplatesRules.Adopt(register, made, made));
            Assert.Null(DrawingTemplatesRules.Adopt(register, plain, made));
            Assert.Single(DrawingTemplatesRules.Read(register, Array.Empty<TemplateRackSource>(), null, Catalog).Templates);
        }

        [Fact]
        public void AdoptTakesWhatTheRackHadBefore_NeverChangesWhatIsThere_AndNeverWritesOverWhatCannotBeRead()
        {
            var before = SelectivePalletDesignDocument.From(With(Template()), "r1", "A");
            var now = SelectivePalletDesignDocument.From(SelectiveTemplateFixtures.Design(), "r1", "A");

            // A template only the rack carried (a drawing of I-75, a rack pasted from another drawing) is not lost by the write that stops using it.
            Assert.Equal("Reforzada", Assert.Single(DrawingTemplatesRegister.Parse(DrawingTemplatesRules.Adopt(DrawingTemplatesRegister.Empty, now, before)).Cabeceras).Name);

            // The register rules: a rack with another version does not change it.
            var register = DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.With(new[] { Template(name: "La del dibujo", height: 264.0) }));
            Assert.Null(DrawingTemplatesRules.Adopt(register, before, null));

            Assert.Null(DrawingTemplatesRules.Adopt(DrawingTemplatesRegister.Unreadable("x"), before, null));
            Assert.False(DrawingTemplatesRules.CarriesTemplates(now));
            Assert.False(DrawingTemplatesRules.CarriesTemplates(null));
        }
    }
}
