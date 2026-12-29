using System;
using System.Linq;
using System.Text.Json.Nodes;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// H264: a template this build cannot read does not take the others of the drawing with it. It is named, its text is never changed by a
    /// write of the others, and its id stays its own.
    /// </summary>
    public class DrawingTemplatesUnreadEntryTests
    {
        private static readonly RackCatalog Catalog = SelectiveTemplateFixtures.Catalog;

        private static readonly ProjectVariablesReadResult NoVariables = ProjectVariablesReadResult.Absent();

        private static readonly SteelBeamTemplate Beam = new SteelBeamTemplate("V1", "Viga buena", new SteelBeamContent { SectionId = "AISC-W-W21X44" });

        private static readonly SteelColumnTemplate Column = new SteelColumnTemplate("K1", "Columna buena", new SteelColumnContent { SectionId = "AISC-W-W12X65" });

        private static DrawingCabeceraTemplate Good(string id = "t1", string name = "Reforzada") => SelectiveTemplateFixtures.Template(id, name, 240.0);

        private static DrawingSystemTemplate Level(string id = "n1")
        {
            var template = new DrawingSystemTemplate { Id = id, Name = "Nivel base", Kind = DrawingSystemTemplateKind.Nivel };
            template.Levels.Add(SelectiveSystemTemplates.CopyLevel(SelectiveTemplateFixtures.Bay().Levels[0]));
            return template;
        }

        // A drawing with one good template of each kind.
        private static JsonObject Whole()
        {
            var json = DrawingTemplatesRegister.Empty.With(new[] { Good() }, new[] { Level() });
            json = DrawingTemplatesRegister.Parse(json).WithBeams(new[] { Beam });
            json = DrawingTemplatesRegister.Parse(json).WithColumns(new[] { Column });
            json = DrawingTemplatesRegister.Parse(json).WithFrames(new[] { new SteelFrameTemplate("M1", "Marco bueno", SteelFrameTestKit.Sketch().Content) });
            return JsonNode.Parse(json).AsObject();
        }

        private static DrawingTemplatesRegister WithEntry(string list, string entry)
        {
            var node = Whole();
            node[list].AsArray().Insert(0, JsonNode.Parse(entry));
            return DrawingTemplatesRegister.Parse(node.ToJsonString());
        }

        private static DrawingTemplatesSnapshot Read(DrawingTemplatesRegister register, params TemplateRackSource[] racks)
            => DrawingTemplatesRules.Read(register, racks, NoVariables, Catalog);

        private static TemplateRackSource Rack(string id, SelectivePalletDesign design)
            => new TemplateRackSource(id, id, new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(design, id, id)));

        private static TemplatesWritePlan Plan(DrawingTemplatesRegister register, DrawingCabeceraTemplate template, string delete = null, params TemplateRackSource[] racks)
            => DrawingTemplatesRules.PlanWrite(register, racks, NoVariables, Catalog, new TemplatesDoorWrite(7, new SessionId(1), Read(register, racks).Fingerprint, template, null, delete));

        private const string Incomplete = "{\"Id\":\"rota\",\"Name\":\"Sin receta\",\"Dato\":{\"De otra\":[1,2.50]}}";

        public static TheoryData<string, string> Entries => new TheoryData<string, string>
        {
            { "Cabeceras", Incomplete },
            { "Sistemas", Incomplete },
            { "Vigas", Incomplete },
            { "Columnas", Incomplete },
            { "Marcos", "{\"SchemaVersion\":\"9.0\",\"Id\":\"rota\",\"Name\":\"Sin receta\"}" }, // one without a version is of the trial build, which is not said
            { "Vigas", "{\"SchemaVersion\":\"9.0\",\"Id\":\"rota\",\"Name\":\"Sin receta\",\"Dato\":1}" }, // of a later build
            { "Cabeceras", "{\"Id\":\"rota\",\"Name\":\"Sin receta\",\"Cabecera\":7}" }, // a value of another kind
        };

        [Theory]
        [MemberData(nameof(Entries))]
        public void OneThatIsNotReadLeavesTheOthers_IsNamed_AndEveryWriteKeepsItsText(string list, string entry)
        {
            var register = WithEntry(list, entry);

            Assert.True(register.IsReadable, register.Error);
            Assert.Equal(("t1", "n1", "V1", "K1", "M1"), (Assert.Single(register.Cabeceras).Id, Assert.Single(register.Systems).Id, Assert.Single(register.Beams).Id,
                Assert.Single(register.Columns).Id, Assert.Single(register.Frames).Id));
            Assert.Contains("«Sin receta»", Read(register).Notice);

            foreach (var written in new[]
                     {
                         register.With(Array.Empty<DrawingCabeceraTemplate>()), register.WithSystems(Array.Empty<DrawingSystemTemplate>()),
                         register.WithBeams(Array.Empty<SteelBeamTemplate>()), register.WithColumns(Array.Empty<SteelColumnTemplate>()),
                         register.WithFrames(Array.Empty<SteelFrameTemplate>()),
                     })
            {
                Assert.Contains(entry, written);
                Assert.True(DrawingTemplatesRegister.Parse(written).IsReadable);
            }
        }

        [Fact]
        public void TheOthersAreSavedAndDeletedAsAlways()
        {
            var register = WithEntry("Cabeceras", Incomplete);

            var saved = Plan(register, Good("t2", "Nueva"));
            Assert.True(saved.CanWrite, saved.Reason);
            Assert.Contains(Incomplete, saved.RegisterJson);
            Assert.Equal(new[] { "t1", "t2" }, DrawingTemplatesRegister.Parse(saved.RegisterJson).Cabeceras.Select(t => t.Id).OrderBy(id => id));

            var deleted = Plan(register, null, "t1");
            Assert.True(deleted.CanWrite, deleted.Reason);
            Assert.Contains(Incomplete, deleted.RegisterJson);
            Assert.Empty(DrawingTemplatesRegister.Parse(deleted.RegisterJson).Cabeceras);
        }

        [Fact]
        public void WithAllReadThereIsNothingToSay_AndTheTextIsTheSame()
        {
            var json = Whole().ToJsonString();
            var register = DrawingTemplatesRegister.Parse(json);

            Assert.Null(Read(register).Notice);
            var again = register.With(register.Cabeceras, register.Systems);
            Assert.Equal(again, DrawingTemplatesRegister.Parse(again).With(register.Cabeceras, register.Systems));
            Assert.True(JsonNode.DeepEquals(JsonNode.Parse(json), JsonNode.Parse(again)));
        }

        // A rack carries its own copy of the template: it does not take the place of the one of the register that is not read.
        [Fact]
        public void TheCopyOfARackDoesNotTakeItsPlace()
        {
            var register = WithEntry("Cabeceras", Incomplete);
            var design = SelectiveTemplateFixtures.With(Good("ROTA", "Copia del rack"));
            var rack = Rack("A", design);

            Assert.DoesNotContain(Read(register, rack).Templates, t => t.Template.Id == "ROTA");
            Assert.DoesNotContain(DrawingTemplatesRules.Offered(register, new[] { rack }, NoVariables), t => t.Id == "ROTA");
            Assert.Null(DrawingTemplatesRules.Adopt(register, SelectivePalletDesignDocument.From(design, "A", "A")));
            var plan = Plan(register, Good("ROTA", "Encima"), null, rack);
            Assert.False(plan.CanWrite);
            Assert.Null(plan.RegisterJson);
            Assert.Throws<InvalidOperationException>(() => register.With(new[] { Good("ROTA", "Encima") }));
            Assert.Throws<InvalidOperationException>(() => WithEntry("Vigas", Incomplete).WithBeams(new[] { Beam with { Id = "ROTA" } }));
        }

        // The mezzanine neither: it would take the levels of the copy as those of the template. The rack keeps its copy, and its front is offered.
        [Theory]
        [InlineData("Sistemas")]
        [InlineData("Cabeceras")] // the two kinds share their ids
        public void AMezzanineIsNotOfferedTheCopyOfARack(string list)
        {
            var frente = new DrawingSystemTemplate { Id = " ROTA ", Name = "Copia del rack", Kind = DrawingSystemTemplateKind.Frente, FloorBeam = true, FloorBeamRise = 4 };
            frente.Levels.Add(SelectiveSystemTemplates.CopyLevel(SelectiveTemplateFixtures.Bay().Levels[0]));
            var other = SelectiveSystemTemplates.CopyOf(frente);
            (other.Id, other.Name) = ("f2", "Solo del rack");
            var design = SelectiveTemplateFixtures.Design(2);
            SelectiveSystemTemplates.Give(frente, design.Bays[0]);
            SelectiveSystemTemplates.Give(other, design.Bays[1]);
            design.SystemTemplates.Add(frente);
            design.SystemTemplates.Add(other);
            var rack = new RackEmbedDocument
            {
                Id = "A", Kind = RackEmbedDocument.KindSelective, Name = "A", View = RackEmbedDocument.ViewFrontal,
                Design = new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(design, "A", "A")),
            };
            string[] Offered(DrawingTemplatesRegister register) => MezzanineSources.OfDrawing(new[] { rack }, null, register, Catalog).Select(set => set.Source.Name).ToArray();

            var all = Offered(DrawingTemplatesRegister.Parse(Whole().ToJsonString()));
            Assert.Contains("Plantilla de frente «Copia del rack»", all);
            Assert.Contains("Plantilla de frente «Solo del rack»", all);
            Assert.Contains(all, name => name.StartsWith("Selectivo «A»", StringComparison.Ordinal));

            var register = WithEntry(list, Incomplete);
            Assert.True(register.IsReadable, register.Error);
            Assert.Equal(all.Where(name => name != "Plantilla de frente «Copia del rack»"), Offered(register));
        }

        // What is not one entry is not isolated: the register says it cannot be read, as before.
        [Theory]
        [InlineData("{\"SchemaVersion\":1,\"Cabeceras\":5}")]
        [InlineData("{\"SchemaVersion\":1,\"Cabeceras\":[{\"Id\":\"x\"}")]
        [InlineData("{\"SchemaVersion\":2,\"Cabeceras\":[{\"Id\":\"x\"}]}")]
        public void ADamagedRegisterIsStillUnreadable(string json) => Assert.False(DrawingTemplatesRegister.Parse(json).IsReadable);

        [Fact]
        public void AnIdThatIsAlsoOfOneThatIsReadIsStillUnreadable()
            => Assert.False(WithEntry("Cabeceras", "{\"Id\":\"T1\",\"Name\":\"Otra\"}").IsReadable);

        // The id is compared before knowing whether the entry is read: two that are not read with one id block the register too.
        [Theory]
        [InlineData("Cabeceras", "Cabeceras")]
        [InlineData("Cabeceras", "Sistemas")] // the two kinds share their ids
        [InlineData("Sistemas", "Sistemas")]
        [InlineData("Vigas", "Vigas")]
        [InlineData("Columnas", "Columnas")]
        [InlineData("Marcos", "Marcos")]
        public void TwoThatAreNotReadWithOneIdBlockTheRegister(string list, string other)
        {
            var node = Whole();
            node[list].AsArray().Add(JsonNode.Parse("{\"SchemaVersion\":\"9.0\",\"Id\":\"rota\",\"Name\":\"Una\"}"));
            node[other].AsArray().Add(JsonNode.Parse("{\"SchemaVersion\":\"9.0\",\"Id\":\" ROTA \",\"Name\":\"Otra\"}"));
            var register = DrawingTemplatesRegister.Parse(node.ToJsonString());

            Assert.False(register.IsReadable);
            Assert.Contains("mismo identificador", register.Error);
            Assert.Throws<InvalidOperationException>(() => register.With(Array.Empty<DrawingCabeceraTemplate>()));
        }

        // Without an id there is nothing to compare, and the loose pieces have their own ids: each one is said.
        [Fact]
        public void TwoThatAreNotReadWithoutOneIdAreEachSaid()
        {
            var node = Whole();
            node["Cabeceras"].AsArray().Add(JsonNode.Parse("{\"Name\":\"Una\"}"));
            node["Cabeceras"].AsArray().Add(JsonNode.Parse("{\"Name\":\"Otra\"}"));
            node["Vigas"].AsArray().Add(JsonNode.Parse(Incomplete));
            node["Columnas"].AsArray().Add(JsonNode.Parse(Incomplete));
            var register = DrawingTemplatesRegister.Parse(node.ToJsonString());

            Assert.True(register.IsReadable, register.Error);
            Assert.All(new[] { "«Una»", "«Otra»", "de viga «Sin receta»", "de columna «Sin receta»" }, said => Assert.Contains(said, register.Notice));
        }
    }
}
