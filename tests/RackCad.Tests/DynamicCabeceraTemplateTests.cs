using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-76 (Owner, 2026-12-13: «Todo el rack»): a Dinámico and a Push Back choose ONE cabecera template for the whole rack. Every calculated
    /// cabecera takes it; a template of fixed height is the height of the rack; a cabecera of its own keeps it. The template travels with the
    /// design, through the sibling comparison of AUTH-13 and the page «Plantillas», which updates, replaces or releases it in every rack.
    /// </summary>
    public class DynamicCabeceraTemplateTests
    {
        private static readonly RackCatalog Catalog = SelectiveTemplateFixtures.Catalog;

        private const double FixedHeight = SelectiveTemplateFixtures.FixedHeight;

        private static DrawingCabeceraTemplate Template(string id = "t1", string name = "Reforzada", double height = FixedHeight, bool eachPost = false)
            => SelectiveTemplateFixtures.Template(id, name, height, eachPost);

        private static DrawingCabeceraTemplate StructuralTemplate()
            => new DrawingCabeceraTemplate { Id = "s1", Name = "Atornillada", Cabecera = SelectiveTemplateFixtures.Structural(FixedHeight) };

        // A new Dinámico of the window, through its persisted JSON: what the drawing stores.
        private static DynamicRackDesign DynamicDesign(DrawingCabeceraTemplate template = null)
        {
            var draft = DynamicDraftEditor.CreateNew(Catalog);
            Assert.NotNull(draft.Design);
            var store = new RackProjectStore();
            var design = store.Deserialize(store.Serialize(RackProject.ForDynamic(draft.Design))).DynamicDesign;
            design.CabeceraTemplate = DrawingCabeceraTemplates.CopyOf(template);
            return design;
        }

        private static PushBackDesign PushBackDesign(DrawingCabeceraTemplate template = null)
        {
            var draft = PushBackDraftEditor.CreateNew(Catalog);
            Assert.NotNull(draft.Design);
            var store = new RackProjectStore();
            var design = store.Deserialize(store.Serialize(RackProject.ForPushBack(draft.Design))).PushBackDesign;
            design.Structure.CabeceraTemplate = DrawingCabeceraTemplates.CopyOf(template);
            return design;
        }

        private static DynamicRackSystem Resolve(DynamicRackDesign design) => new DynamicRackSystemResolver(Catalog).Resolve(design).System;

        private static List<DynamicRackModule> CalculatedHeaders(DynamicRackSystem system)
            => system.Modules.Where(m => m.IsHeader && m.UseCalculatedHeaderConfiguration).ToList();

        // ------------------------------------------------------------------ the resolver

        [Fact]
        public void Resolver_EveryCalculatedCabeceraTakesTheTemplate_AndAFixedHeightIsTheHeightOfTheRack()
        {
            var without = Resolve(DynamicDesign());
            var system = Resolve(DynamicDesign(Template()));

            var headers = CalculatedHeaders(system);
            Assert.NotEmpty(headers);
            Assert.NotEqual(FixedHeight, without.Fronts[0].Height, 6);
            Assert.All(headers, module =>
            {
                Assert.Equal(FixedHeight, module.AssociatedFrameConfiguration.Height, 6);
                Assert.Equal(module.Length, module.AssociatedFrameConfiguration.Depth, 6);
            });
            Assert.All(system.Fronts, front => Assert.Equal(FixedHeight, front.Height, 6));
            Assert.Equal("t1", system.CabeceraTemplate.Id);
        }

        [Fact]
        public void Resolver_ATemplateWithTheHeightOfEachPostKeepsTheCalculatedHeight()
        {
            var calculated = Resolve(DynamicDesign());
            var system = Resolve(DynamicDesign(Template(eachPost: true)));

            Assert.Equal(calculated.Fronts.Select(f => f.Height), system.Fronts.Select(f => f.Height));
            var header = CalculatedHeaders(system)[0];
            Assert.Equal(CalculatedHeaders(calculated)[0].AssociatedFrameConfiguration.Height, header.AssociatedFrameConfiguration.Height, 6);
            Assert.True(system.CabeceraTemplate.EachPostHeight); // fitted to the calculated height: its panels are the ones of that height
        }

        /// <summary>The templates of <see cref="SelectiveTemplateFixtures"/> at a short clear and so low that they only have closings: every taller cabecera has its celosía.</summary>
        [Theory]
        [InlineData(false, 40.0)]
        [InlineData(true, 44.0)]
        public void Resolver_ATemplateAtAShortClearOrALowOneHasItsCelosiaInATallerRack(bool low, double clear)
        {
            var design = DynamicDesign(low ? SelectiveTemplateFixtures.Low() : SelectiveTemplateFixtures.ShortClear());
            design.ManualHeaderHeightOverride = 288.0;
            var system = Resolve(design);

            var headers = CalculatedHeaders(system);
            Assert.NotEmpty(headers);
            Assert.All(headers, module =>
            {
                Assert.Equal(288.0, module.AssociatedFrameConfiguration.Height, 6);
                SelectiveTemplateFixtures.AssertOnlyTheClosingsAreBare(module.AssociatedFrameConfiguration, clear);
                SelectiveTemplateFixtures.AssertOnlyTheClosingsAreBare(DynamicFrontGeometry.HeaderConfigurationAtPost(system, module, Catalog, 0), clear);
            });
        }

        [Fact]
        public void Resolver_ACabeceraOfItsOwnKeepsIt_AndAnUnusableTemplateIsTheCalculatedOne()
        {
            var design = DynamicDesign(Template());
            var module = design.Modules.First(m => m.IsHeader);
            module.UseCalculatedHeaderConfiguration = false;
            module.HeaderConfiguration = SelectiveTemplateFixtures.Recipe(252.0);

            var system = Resolve(design);

            Assert.Equal(252.0, system.Modules.First(m => m.ModuleId == module.ModuleId).AssociatedFrameConfiguration.Height, 6);

            var broken = DynamicDesign(new DrawingCabeceraTemplate { Id = "x", Name = "Sin receta" });
            Assert.Equal(Resolve(DynamicDesign()).Fronts.Select(f => f.Height), Resolve(broken).Fronts.Select(f => f.Height));
        }

        [Fact]
        public void PushBack_TheStructureTakesTheTemplate_AndItsHeight()
        {
            var system = new PushBackResolver(Catalog).Resolve(PushBackDesign(Template()));

            Assert.Equal("t1", system.Structure.CabeceraTemplate?.Id);
            var headers = CalculatedHeaders(system.Structure);
            Assert.NotEmpty(headers);
            Assert.All(headers, module => Assert.Equal(FixedHeight, module.AssociatedFrameConfiguration.Height, 6));
        }

        [Fact]
        public void PushBack_ARackOfTwoSidesTakesTheTemplateInBoth()
        {
            var state = new PushBackCompositeEditorState();
            state.SideA.LoadNew();
            state.SetSlotCount(2);
            state.SetSideBPresent(true);
            state.SideB.LoadNew();
            state.SetSlotCount(2);
            for (var slot = 0; slot < 2; slot++) state.SetSlotPresent(PushBackSide.B, slot, true);
            var inputs = PushBackEditorInputs.NewDesign();
            inputs.Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg");
            inputs.CabeceraTemplate = Template();

            var design = new PushBackCompositeEditorAssembler(Catalog).Build(state, inputs, Catalog).Design;
            var system = new PushBackResolver(Catalog).Resolve(design);

            Assert.Equal("t1", design.Structure.CabeceraTemplate?.Id);
            var headers = CalculatedHeaders(system.Structure);
            Assert.Contains(headers, m => m.ModuleId.StartsWith(PushBackCompositeStructure.SideBModulePrefix, StringComparison.Ordinal));
            Assert.All(headers, m => Assert.Equal(FixedHeight, m.AssociatedFrameConfiguration.Height, 6));
        }

        // ------------------------------------------------------------------ what the drawing stores

        [Fact]
        public void Document_TheTemplateTravelsWithTheDesign_AndARackWithoutItWritesNothing()
        {
            var store = new RackProjectStore();
            var json = store.Serialize(RackProject.ForDynamic(DynamicDesign(Template(name: "Reforzada", eachPost: true))));

            var back = store.Deserialize(json).DynamicDesign.CabeceraTemplate;

            Assert.Equal(("t1", "Reforzada", true), (back.Id, back.Name, back.EachPostHeight));
            Assert.True(DrawingCabeceraTemplates.SameRecipe(Template().Cabecera, back.Cabecera));
            Assert.DoesNotContain("\"CabeceraTemplate\"", store.Serialize(RackProject.ForDynamic(DynamicDesign())));

            var pushBack = store.Serialize(RackProject.ForPushBack(PushBackDesign(Template())));
            Assert.Equal("t1", store.Deserialize(pushBack).PushBackDesign.Structure.CabeceraTemplate.Id);
        }

        [Theory]
        [InlineData(RackEmbedDocument.KindDynamic)]
        [InlineData(RackEmbedDocument.KindPushBack)]
        public void Auth13_ViewsWithTheSameTemplateCoincide_AndAnotherVersionDiverges(string kind)
        {
            string Json(DrawingCabeceraTemplate template) => kind == RackEmbedDocument.KindDynamic
                ? new RackProjectStore().Serialize(RackProject.ForDynamic(DynamicDesign(template)))
                : new RackProjectStore().Serialize(RackProject.ForPushBack(PushBackDesign(template)));

            RackSiblingView View(string source, string view, string design)
                => new RackSiblingView(source, RackEmbedComposer.Compose(null, kind, "R1", "Rack", view, 0, design));

            var same = RackSiblingDesigns.Compare("R1", new[] { View("A", "FRONTAL", Json(Template())), View("B", "PLANTA", Json(Template())) });
            var other = RackSiblingDesigns.Compare("R1", new[] { View("A", "FRONTAL", Json(Template())), View("B", "PLANTA", Json(Template(height: 264.0))) });

            Assert.Equal(RackSiblingDesignsOutcome.Same, same.Outcome);
            Assert.Equal(RackSiblingDesignsOutcome.Divergent, other.Outcome);
        }

        // ------------------------------------------------------------------ the choice

        [Fact]
        public void Choice_RefusesWhatCannotBeUsed_TheOtherType_AndAFixedHeightBelowTheTopLoad()
        {
            var system = Resolve(DynamicDesign());

            Assert.Null(RackCabeceraTemplateChoice.Refusal(Template(), FrameConstruction.Formed, system));
            Assert.Equal(DrawingTemplatesText.NotUsable, RackCabeceraTemplateChoice.Refusal(new DrawingCabeceraTemplate { Id = "x" }, FrameConstruction.Formed, system));
            Assert.Equal(DrawingTemplatesText.WrongType(StructuralTemplate(), FrameConstruction.Formed),
                RackCabeceraTemplateChoice.Refusal(StructuralTemplate(), FrameConstruction.Formed, system));
            Assert.Contains("por debajo del nivel de carga superior", RackCabeceraTemplateChoice.Refusal(Template(height: 24.0), FrameConstruction.Formed, system));
            Assert.Null(RackCabeceraTemplateChoice.Refusal(Template(height: 24.0, eachPost: true), FrameConstruction.Formed, system));
            Assert.True(DynamicCabeceraTemplate.TopLoadLevel(system) > 24.0);
        }

        [Fact]
        public void Choice_AFormedTemplateBringsItsPost_AStructuralOneTakesTheRacks()
        {
            Assert.Equal(Template().Cabecera.LeftPost.PostCatalogId, RackCabeceraTemplateChoice.PostOf(Template(), "OTRO"));
            Assert.Equal("OTRO", RackCabeceraTemplateChoice.PostOf(StructuralTemplate(), "OTRO"));
            Assert.Equal("OTRO", RackCabeceraTemplateChoice.PostOf(null, "OTRO"));
        }

        // ------------------------------------------------------------------ the drafts

        [Fact]
        public void DynamicDraft_TheTemplateTakesANewVersion_AndReleasedTheRackStaysAsItIs()
        {
            var draft = DynamicDraftEditor.CreateNew(Catalog);
            draft.CabeceraTemplate = Template();
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(FixedHeight, draft.HeaderHeight, 6);

            Assert.Null(draft.UpdateCabeceraTemplate(Template(height: 264.0)));
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(264.0, draft.Design.CabeceraTemplate.Cabecera.Height, 6);
            Assert.All(CalculatedHeaders(draft.System), m => Assert.Equal(264.0, m.AssociatedFrameConfiguration.Height, 6));

            Assert.Null(draft.ReleaseCabeceraTemplate("T1"));
            Assert.True(draft.Recompose(), draft.LastError);

            Assert.Null(draft.Design.CabeceraTemplate);
            Assert.Equal(264.0, draft.ManualHeaderHeight);
            var headers = draft.System.Modules.Where(m => m.IsHeader).ToList();
            Assert.All(headers, m =>
            {
                Assert.False(m.UseCalculatedHeaderConfiguration);
                Assert.Equal(264.0, m.AssociatedFrameConfiguration.Height, 6);
            });
        }

        [Fact]
        public void DynamicDraft_ATemplateItDoesNotUseIsNotTouched_AndARefusalChangesNothing()
        {
            var draft = DynamicDraftEditor.CreateNew(Catalog);
            draft.CabeceraTemplate = Template();
            Assert.True(draft.Recompose(), draft.LastError);

            Assert.Null(draft.ReplaceCabeceraTemplate("otra", Template("t2", "Otra", 264.0)));
            Assert.Equal("t1", draft.CabeceraTemplate.Id);

            Assert.Equal(DrawingTemplatesText.WrongType(StructuralTemplate(), FrameConstruction.Formed), draft.ReplaceCabeceraTemplate("t1", StructuralTemplate()));
            Assert.Equal("t1", draft.CabeceraTemplate.Id);
        }

        [Fact]
        public void PushBackDraft_ReleasedTheRackKeepsItsCabecerasAsItsOwn()
        {
            var draft = PushBackDraftEditor.CreateNew(Catalog);
            draft.State.CabeceraTemplate = Template();
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.All(CalculatedHeaders(draft.System.Structure), m => Assert.Equal(FixedHeight, m.AssociatedFrameConfiguration.Height, 6));

            Assert.Null(draft.ReleaseCabeceraTemplate("t1"));
            Assert.True(draft.Recompose(), draft.LastError);

            Assert.Null(draft.Design.Structure.CabeceraTemplate);
            Assert.Equal(FixedHeight, draft.State.Advanced.ManualHeaderHeightOverride);
            var headers = draft.System.Structure.Modules.Where(m => m.IsHeader).ToList();
            Assert.NotEmpty(headers);
            Assert.All(headers, m =>
            {
                Assert.False(m.UseCalculatedHeaderConfiguration);
                Assert.Equal(FixedHeight, m.AssociatedFrameConfiguration.Height, 6);
            });
        }

        // ------------------------------------------------------------------ the page «Plantillas»

        private static DrawingTemplatesRegister Register(params DrawingCabeceraTemplate[] templates)
            => DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.With(templates));

        private static TemplateRackSource DynamicRack(string id, DynamicRackDesign design)
            => new TemplateRackSource(id, id, new RackProjectStore().Serialize(RackProject.ForDynamic(design)), RackEmbedDocument.KindDynamic);

        private static TemplateRackSource PushBackRack(string id, PushBackDesign design)
            => new TemplateRackSource(id, id, new RackProjectStore().Serialize(RackProject.ForPushBack(design)), RackEmbedDocument.KindPushBack);

        private static TemplatesWritePlan Plan(DrawingTemplatesRegister register, TemplateRackSource[] racks, DrawingCabeceraTemplate template,
            string[] keep = null, string delete = null, string replacement = null)
        {
            var fingerprint = DrawingTemplatesRules.Read(register, racks, ProjectVariablesReadResult.Absent(), Catalog).Fingerprint;
            return DrawingTemplatesRules.PlanWrite(register, racks, ProjectVariablesReadResult.Absent(), Catalog,
                new TemplatesDoorWrite(7, new SessionId(1), fingerprint, template, keep, delete, replacement));
        }

        [Fact]
        public void Page_ReadsTheDinamicosAndPushBacksThatUseATemplate_ForTheWholeRack()
        {
            var racks = new[]
            {
                DynamicRack("D1", DynamicDesign(Template())),
                PushBackRack("P1", PushBackDesign(Template())),
                DynamicRack("D2", DynamicDesign()),
                new TemplateRackSource("C1", "C1", "{\"CabeceraTemplate\":{}}", RackEmbedDocument.KindCama),
            };

            var snapshot = DrawingTemplatesRules.Read(Register(Template()), racks, ProjectVariablesReadResult.Absent(), Catalog);

            var uses = snapshot.Find("t1").Uses;
            Assert.Equal(new[] { ("D1", TemplateRackKind.Dynamic, "Todo el rack"), ("P1", TemplateRackKind.PushBack, "Todo el rack") },
                uses.Select(u => (u.RackId, u.Kind, u.Where)));
            Assert.All(uses, u => Assert.True(Assert.Single(u.Posts).TopLoadLevel > 24.0));
            Assert.Equal("todas sus cabeceras", uses[0].PlacesOf(uses[0].TooLow(Template(height: 24.0))));
            Assert.Null(snapshot.Notice);
            Assert.Equal("t1", Assert.Single(DrawingTemplatesRules.Offered(DrawingTemplatesRegister.Empty, racks, ProjectVariablesReadResult.Absent())).Id);
        }

        [Fact]
        public void Page_ANewVersionGoesToEveryDinamicoAndPushBack_AndOneThatKeepsItsOwnLetsItGo()
        {
            var racks = new[] { DynamicRack("D1", DynamicDesign(Template())), PushBackRack("P1", PushBackDesign(Template())), DynamicRack("D2", DynamicDesign(Template())) };

            var plan = Plan(Register(Template()), racks, Template(height: 264.0), keep: new[] { "D2" });

            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(new[] { ("D1", UpdateAllSystem.Dynamic), ("D2", UpdateAllSystem.Dynamic), ("P1", UpdateAllSystem.PushBack) },
                plan.Racks.Select(r => (r.RackId, r.System)));
            var updated = plan.Racks.Single(r => r.RackId == "D1").Dynamic;
            Assert.Equal(264.0, updated.Design.CabeceraTemplate.Cabecera.Height, 6);
            Assert.All(CalculatedHeaders(updated.System), m => Assert.Equal(264.0, m.AssociatedFrameConfiguration.Height, 6));
            Assert.Equal(264.0, plan.Racks.Single(r => r.RackId == "P1").PushBack.Design.Structure.CabeceraTemplate.Cabecera.Height, 6);

            var kept = plan.Racks.Single(r => r.RackId == "D2").Dynamic;
            Assert.Null(kept.Design.CabeceraTemplate);
            Assert.All(kept.Design.Modules.Where(m => m.IsHeader), m => Assert.Equal(FixedHeight, m.HeaderConfiguration.Height, 6));
            Assert.Contains("1 rack se quedó con su cabecera como propia", plan.DoneText);
        }

        [Fact]
        public void Page_AReplacementOfTheOtherTypeRefusesEverything()
        {
            var racks = new[] { DynamicRack("D1", DynamicDesign(Template())) };
            var register = Register(Template(), StructuralTemplate());

            var plan = Plan(register, racks, null, delete: "t1", replacement: "s1");

            Assert.False(plan.CanWrite);
            Assert.Contains("No se escribió nada.", plan.Reason);
            Assert.Contains("D1", plan.Reason);
            Assert.Empty(plan.Racks);
        }

        [Fact]
        public void Register_TheTemplateOfAWrittenDinamicoJoinsIt_Once()
        {
            var json = DrawingTemplatesRules.AdoptTemplates(Register(), new[] { Template(), null });

            Assert.Equal("t1", Assert.Single(DrawingTemplatesRegister.Parse(json).Cabeceras).Id);
            Assert.Null(DrawingTemplatesRules.AdoptTemplates(Register(Template()), new[] { Template(height: 264.0) }));
            Assert.Null(DrawingTemplatesRules.AdoptTemplates(Register(), new DrawingCabeceraTemplate[] { null }));
        }
    }
}
