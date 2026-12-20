using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 (Lote 8, ADR-0079): a tower takes ONE cabecera template of the drawing (I-76), with the rules of the Dinámico and the Push Back: its
    /// headers are made with it, those over a tunnel at the height that is left for them; one of fixed height is the height of the tower; one
    /// that does not serve is refused with its reason; and the page «Plantillas» sees it, updates it and replaces it.
    /// </summary>
    public class PickTowerTemplateTests
    {
        private static PickTowerRack Formed() => PickTowerHeights.Settled(PickTowerExample.Create() with { Construction = FrameConstruction.Formed });

        private static DrawingCabeceraTemplate Template(double height = 360, bool eachPost = false, string id = "T-1", string name = "Reforzada",
            FrameConstruction construction = FrameConstruction.Formed) => PickTowerTestKit.Template(construction, eachPost, height, id, name);

        private static string Choose(ref PickTowerRack rack, DrawingCabeceraTemplate template)
        {
            var draft = new PickTowerDraftEditor(rack);
            var refusal = draft.ChooseTemplate(template, PickTowerTestKit.Catalog);
            rack = draft.Rack;
            return refusal;
        }

        private static RackFrameConfiguration HeaderOf(PickTowerRack rack, double height) =>
            new PickTowerPlans(rack, PickTowerTestKit.Catalog).Frame(height).Modules.First(module => module.IsHeader).AssociatedFrameConfiguration;

        [Fact]
        public void ATemplateOfFixedHeightGivesAndLocksTheHeightAndOneOfEachPostLeavesItToTheLevels()
        {
            var rack = PickTowerHeights.With(Formed(), 330);
            Assert.Equal((330.0, false), (rack.Height, rack.IsHeightCalculated));

            Assert.Null(Choose(ref rack, Template()));
            Assert.Equal(("T-1", 360.0, true), (rack.CabeceraTemplate.Id, rack.Height, rack.IsHeightCalculated)); // the one by hand goes
            Assert.Equal(360, PickTowerHeights.With(rack, 400).Height);
            Assert.Equal(360, PickTowerHeights.Settled(PickTowerEditing.WithLevel(rack, 1, 190)).Height);

            Assert.Null(Choose(ref rack, Template(400, eachPost: true, id: "T-2")));
            Assert.Equal(324, rack.Height);
            Assert.Equal(330, PickTowerHeights.With(rack, 330).Height);

            Assert.Null(Choose(ref rack, null));
            Assert.Equal((324.0, true), (rack.Height, rack.CabeceraTemplate == null));
        }

        [Fact]
        public void TheHeadersTakeTheTemplateAndThoseOverATunnelTheHeightThatIsLeft()
        {
            foreach (var construction in new[] { FrameConstruction.Formed, FrameConstruction.StructuralBolted })
            {
                var rack = construction == FrameConstruction.Formed ? Formed() : PickTowerExample.Create();
                var calculated = HeaderOf(rack, rack.Height);
                var template = Template(construction: construction);
                template.Cabecera.BracingPanels[0].Arrangement = BracingPattern.NoBracing; // the mark of the template: the calculated ones have celosía there
                Assert.NotEqual(BracingPattern.NoBracing, calculated.BracingPanels[0].Arrangement);
                Assert.Null(Choose(ref rack, template));

                var floor = HeaderOf(rack, rack.Height);
                Assert.Equal((360.0, rack.HeaderDepth), (floor.Height, floor.Depth));
                // A formed template brings its post and a structural one takes the post of the rack, as in every other system.
                Assert.Equal(construction == FrameConstruction.Formed ? template.Cabecera.LeftPost.PostCatalogId : calculated.LeftPost.PostCatalogId, floor.LeftPost.PostCatalogId);
                Assert.Equal((construction, BracingPattern.NoBracing), (floor.Construction, floor.BracingPanels[0].Arrangement));

                var layout = PickTowerLayout.Of(rack);
                foreach (var from in new[] { layout.Central.Base, layout.Across.Base })
                {
                    var raised = HeaderOf(rack, rack.Height - from);
                    Assert.Equal((360 - from, rack.HeaderDepth, BracingPattern.NoBracing), (raised.Height, raised.Depth, raised.BracingPanels[0].Arrangement));
                }

                // Every view is drawn with it, and the BOM counts what the views draw.
                Assert.All(PickTowerViews.KeysOf(rack), key => Assert.NotNull(PickTowerViews.Build(new PickTowerPlans(rack, PickTowerTestKit.Catalog), key)));
            }
        }

        /// <summary>
        /// I-74 Lote 25 (ADR-0078): a template that gives the peralte of its posts gives it to the whole tower (I-79 Lote 10): to its headers at every
        /// height, also those over a tunnel, to the lines of posts its beds are hung from, and to its safety.
        /// </summary>
        [Fact]
        public void ATemplateWithItsOwnPeralteGivesItToEveryPostAndEveryBed()
        {
            var catalog = PickTowerTestKit.Catalog;
            foreach (var eachPost in new[] { false, true })
            {
                var template = Template(eachPost: eachPost);
                var ofTheCatalog = DynamicFrontGeometry.PostPeralte(new PickTowerPlans(Formed(), catalog).Frame(Formed().Height), catalog);
                template.Cabecera.PostPeralte = ofTheCatalog + 1;

                PickTowerRack Tower(bool own)
                {
                    var chosen = DrawingCabeceraTemplates.CopyOf(template);
                    chosen.OwnPostPeralte = own;
                    var rack = PickTowerHeights.Settled(PickTowerExample.Create(catalog) with { Construction = FrameConstruction.Formed });
                    Assert.Null(Choose(ref rack, chosen));
                    return rack;
                }

                var between = new List<double>();
                foreach (var (rack, peralte) in new[] { (Tower(own: false), ofTheCatalog), (Tower(own: true), ofTheCatalog + 1) })
                {
                    var plans = new PickTowerPlans(rack, catalog);
                    var layout = PickTowerLayout.Of(rack);
                    foreach (var height in new[] { rack.Height, rack.Height - layout.Central.Base, rack.Height - layout.Across.Base })
                        Assert.Equal((peralte, peralte), (HeaderOf(rack, height).PostPeralte, DynamicFrontGeometry.PostPeralte(plans.Frame(height), catalog)));
                    var beds = Enumerable.Range(1, rack.Fronts.Count).SelectMany(front => Enumerable.Range(0, rack.LevelCount).SelectMany(level => plans.BedsAt(front, level))).Distinct().ToList();
                    Assert.Contains(beds, bed => bed.Kind == PickTowerBedKind.Dynamic);
                    Assert.Contains(beds, bed => bed.Kind == PickTowerBedKind.PushBack);
                    Assert.All(beds.Select(plans.BedOf), bed => Assert.Equal(peralte, DynamicFrontGeometry.PostPeralte(bed.Dynamic ?? bed.PushBack.Structure, catalog)));

                    between.Add(plans.Lines[1] - plans.Lines[0]);
                }

                Assert.Equal(1, between[1] - between[0], 6); // the lines of posts are as much farther as their posts are wider
            }
        }

        [Fact]
        public void ATemplateThatDoesNotServeIsRefusedAndTheTowerStaysAsItWas()
        {
            var rack = Formed();
            var before = rack;
            string Refusal(DrawingCabeceraTemplate template)
            {
                var refusal = Choose(ref rack, template);
                Assert.Same(before, rack);
                return refusal;
            }

            Assert.Equal(DrawingTemplatesText.WrongType(Template(construction: FrameConstruction.StructuralBolted), FrameConstruction.Formed),
                Refusal(Template(construction: FrameConstruction.StructuralBolted)));
            Assert.Equal("La plantilla «Reforzada» mide 240\" y queda por debajo de la cama más alta de la torre ("
                         + PickTowerNumbers.Inches(PickTowerHeights.TopLoadLevel(rack)) + ").", Refusal(Template(240)));
            Assert.Equal(DrawingTemplatesText.NotUsable, Refusal(new DrawingCabeceraTemplate { Id = "x", Name = "Vacía" }));

            // A structural recipe that does not fit over the tunnel says in which height.
            var structural = PickTowerExample.Create() with { TunnelClear = 250 };
            structural = structural with { IsHeightCalculated = false, Height = 250 + structural.TunnelBeam + 50 };
            var tall = Template(structural.Height, construction: FrameConstruction.StructuralBolted);
            tall.Cabecera.Horizontals[0].Elevation = 49; // over what is left of the post there
            Assert.StartsWith("La plantilla «Reforzada» no queda en una cabecera de 50\": ", new PickTowerDraftEditor(structural).ChooseTemplate(tall, PickTowerTestKit.Catalog),
                StringComparison.Ordinal);
        }

        // The type of the tower does not change under its template, and a height of a variable is not written over.
        [Fact]
        public void WhileATemplateIsInUseItsTypeAndItsHeightAreItsOwn()
        {
            var rack = Formed();
            Assert.Null(Choose(ref rack, Template()));
            Assert.Contains(PickTowerRules.Check(rack with { Construction = FrameConstruction.StructuralBolted }), issue => issue.IsError);
            Assert.DoesNotContain(PickTowerRules.Check(rack), issue => issue.IsError);
            Assert.Equal("la da la plantilla de cabecera «Reforzada». Desvincula la altura, o elige «Calculadas» en «Plantilla de cabecera».", PickTowerHeights.TemplateText(rack));
        }

        // ------------------------------------------------------------------ the page «Plantillas»

        private static TemplateRackSource Source(string id, PickTowerRack rack) =>
            new TemplateRackSource(id, "Torre " + id, PickTowerDesign.JsonOf(rack with { Name = "Torre " + id }), RackEmbedDocument.KindPickTower);

        private static DrawingTemplatesRegister Register(params DrawingCabeceraTemplate[] templates) =>
            DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.With(templates));

        private static TemplatesWritePlan Plan(TemplateRackSource[] racks, DrawingCabeceraTemplate[] register, DrawingCabeceraTemplate template,
            string[] keep = null, string delete = null, string replacement = null)
        {
            var templates = Register(register);
            var absent = ProjectVariablesReadResult.Absent();
            var fingerprint = DrawingTemplatesRules.Read(templates, racks, absent, PickTowerTestKit.Catalog).Fingerprint;
            return DrawingTemplatesRules.PlanWrite(templates, racks, absent, PickTowerTestKit.Catalog,
                new TemplatesDoorWrite(7, new SessionId(1), fingerprint, template, keep, delete, replacement));
        }

        private static PickTowerRack With(DrawingCabeceraTemplate template)
        {
            var rack = Formed();
            Assert.Null(Choose(ref rack, template));
            return rack;
        }

        [Fact]
        public void ThePageOfTheTemplatesSeesTheTowersThatUseOne()
        {
            var racks = new[] { Source("A", With(Template())), Source("B", Formed()) };
            var snapshot = DrawingTemplatesRules.Read(Register(Template()), racks, ProjectVariablesReadResult.Absent(), PickTowerTestKit.Catalog);
            var use = Assert.Single(snapshot.Find("T-1").Uses);
            Assert.Equal(("A", TemplateRackKind.PickTower, "Todo el rack"), (use.RackId, use.Kind, use.Where));
            Assert.Equal(PickTowerHeights.TopLoadLevel(Formed()), Assert.Single(use.Posts).TopLoadLevel);
            Assert.True(snapshot.Find("T-1").IsCurrent(use));

            // A template that only a tower carries is offered too (a drawing of another time, without its register).
            Assert.Equal("T-1", Assert.Single(DrawingTemplatesRules.Offered(DrawingTemplatesRegister.Empty, racks, ProjectVariablesReadResult.Absent())).Id);
        }

        [Fact]
        public void ANewVersionOfTheTemplateIsWrittenInTheTowersThatUseItAndAnotherOneReplacesIt()
        {
            var racks = new[] { Source("A", With(Template())), Source("B", Formed()) };

            var plan = Plan(racks, new[] { Template() }, Template(384));
            Assert.True(plan.CanWrite, plan.Reason);
            var item = Assert.Single(plan.Racks);
            Assert.Equal((UpdateAllSystem.PickTower, "A", true), (item.System, item.RackId, item.IsWellFormed));
            Assert.Equal((384.0, 384.0, "Torre A"), (item.PickTower.Rack.CabeceraTemplate.Cabecera.Height, item.PickTower.Rack.Height, item.PickTower.Rack.Name));

            // Erased: its towers take the one chosen instead.
            plan = Plan(racks, new[] { Template(), Template(400, id: "T-2", name: "Alta") }, null, delete: "T-1", replacement: "T-2");
            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(("T-2", 400.0), (Assert.Single(plan.Racks).PickTower.Rack.CabeceraTemplate.Id, plan.Racks[0].PickTower.Rack.Height));

            // One that does not serve writes nothing, and says in which tower.
            plan = Plan(racks, new[] { Template() }, Template(240));
            Assert.False(plan.CanWrite);
            Assert.Contains("Torre A", plan.Reason);
        }

        /// <summary>Lote 10: a tower whose safety a variable gives is read with the catalog, so it is not left out of the uses of its template.</summary>
        [Fact]
        public void ATowerWithItsSafetyInAVariableIsOneOfTheRacksOfItsTemplate()
        {
            var tower = PickTowerHeights.Settled(PickTowerExample.Create(PickTowerTestKit.Catalog) with { Construction = FrameConstruction.Formed });
            Assert.Null(Choose(ref tower, Template()));
            var racks = new[] { Source("A", PickTowerSafetyLinkTests.WithBootSideOfAVariable(tower)) };
            var (templates, both) = (Register(Template()), PickTowerSafetyLinkTests.Side("SideBoth"));

            var snapshot = DrawingTemplatesRules.Read(templates, racks, both, PickTowerTestKit.Catalog);
            Assert.Equal("A", Assert.Single(snapshot.Find("T-1").Uses).RackId);
            var plan = DrawingTemplatesRules.PlanWrite(templates, racks, both, PickTowerTestKit.Catalog,
                new TemplatesDoorWrite(7, new SessionId(1), snapshot.Fingerprint, Template(384), null, null, null));
            Assert.True(plan.CanWrite, plan.Reason);
            var written = Assert.Single(plan.Racks).PickTower.Rack;
            Assert.Equal((384.0, "picktower.safety.botaLado"), (written.Height, Assert.Single(written.ValueLinks).Key));
            Assert.Null(RackDoorRules.PickTowerWriteRefusal(written, both, PickTowerTestKit.Catalog)); // with what the variable gives now
        }

        // «Dejar como está»: a tower has no headers of its own to keep them in.
        [Fact]
        public void ATowerCannotKeepTheHeadersOfATemplateAsItsOwn()
        {
            var racks = new[] { Source("A", With(Template())) };
            foreach (var plan in new[] { Plan(racks, new[] { Template() }, Template(384), keep: new[] { "A" }), Plan(racks, new[] { Template() }, null, delete: "T-1") })
            {
                Assert.False(plan.CanWrite);
                Assert.Contains(PickTowerDraftEditor.NoOwnHeadersText, plan.Reason);
                Assert.Empty(plan.Racks);
            }
        }
    }
}
