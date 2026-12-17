using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-76: the cabecera templates of the drawing in a Selectivo. Every post uses the calculated cabecera, a template (by its id), or one of its
    /// own. The resolver puts what the template gives where a custom would be, so the drawing and the BOM read it as they read any cabecera.
    /// The operations of the editor are in <see cref="SelectiveDraftTemplatesTests"/>.
    /// </summary>
    public class SelectiveCabeceraTemplatesTests
    {
        private static RackCatalog Catalog => SelectiveTemplateFixtures.Catalog;

        private const double FixedHeight = SelectiveTemplateFixtures.FixedHeight;

        private static SelectivePalletDesign Design() => SelectiveTemplateFixtures.Design();

        private static RackFrameConfiguration Recipe(double height = FixedHeight) => SelectiveTemplateFixtures.Recipe(height);

        private static DrawingCabeceraTemplate Template(string id = "t1", string name = "Reforzada", double height = FixedHeight, bool eachPost = false)
            => SelectiveTemplateFixtures.Template(id, name, height, eachPost);

        private static SelectivePalletDesign With(DrawingCabeceraTemplate template, params string[] posts) => SelectiveTemplateFixtures.With(template, posts);

        private static SelectiveRackSystem Resolve(SelectivePalletDesign design) => new SelectiveGeometryResolver().Resolve(design, Catalog);

        // ------------------------------------------------------------------ the resolver and the drawing

        [Fact]
        public void Resolver_OnlyThePostsThatNameTheTemplateTakeIt_WithTheDepthAndPeralteOfTheirPlace()
        {
            var design = With(Template(), "t1", null, "T1", "t1"); // the id is compared without case
            foreach (var peralte in new[] { 0.0, 0.0, 0.0, 4.0 }) design.PostPeraltes.Add(peralte);

            var system = Resolve(design);

            Assert.Null(system.PostCabeceras[1]);
            foreach (var i in new[] { 0, 2, 3 })
            {
                var copy = system.PostCabeceras[i];
                Assert.Equal(FixedHeight, copy.Height);
                Assert.NotSame(design.CabeceraTemplates[0].Cabecera, copy);
                Assert.Equal(SelectiveDepthLayout.CabeceraDepthOfFondo(system, 0), copy.Depth, 6);
                Assert.Equal(SelectivePostGeometry.PostPeralteAt(system, i), copy.PostPeralte, 6);
            }

            // The posts of the same place share ONE copy (the planta draws them as one group); another peralte is another copy.
            Assert.Same(system.PostCabeceras[0], system.PostCabeceras[2]);
            Assert.NotSame(system.PostCabeceras[0], system.PostCabeceras[3]);
        }

        [Fact]
        public void Resolver_TheOwnCustomOfAPostWinsOverItsTemplate_AndATemplateTheRackLacksIsCalculated()
        {
            var design = With(Template(), "t1", "t1", "otra", null);
            var own = Recipe(252.0);
            design.PostCabeceras.Add(null);
            design.PostCabeceras.Add(own);

            var system = Resolve(design);

            Assert.Same(own, system.PostCabeceras[1]);
            Assert.Null(system.PostCabeceras[2]);
            Assert.Null(system.PostCabeceras[3]);
        }

        [Fact]
        public void Resolver_EachFondoTakesItWithItsDepth_AndAShortRowIsCalculated()
        {
            var design = With(Template());
            design.DepthCount = 2;
            design.ExtraFondoDepths.Add(54.0);
            design.ExtraFondoBays.Add(Design().Bays.ToList());
            design.PostCabeceraTemplateIds.Add(new List<string> { "t1", "t1" });

            var system = Resolve(design);

            Assert.Equal(SelectiveDepthLayout.CabeceraDepthOfFondo(system, 0), system.PostCabeceras[0].Depth, 6);
            Assert.Equal(SelectiveDepthLayout.CabeceraDepthOfFondo(system, 1), system.ExtraFondoPostCabeceras[0][0].Depth, 6);
            Assert.NotEqual(system.PostCabeceras[0].Depth, system.ExtraFondoPostCabeceras[0][0].Depth, 6);
            Assert.Equal(2, system.ExtraFondoPostCabeceras[0].Count(c => c != null));
        }

        [Fact]
        public void Resolver_ATemplateOfAnotherConstructionBlocksTheRackWithItsName()
        {
            var template = Template();
            template.Cabecera.Construction = FrameConstruction.StructuralBolted;

            var error = Assert.Throws<RackOutputBlockedException>(() => Resolve(With(template)));

            Assert.Contains("«Reforzada»", error.Message);
        }

        [Fact]
        public void Planta_ThePostsThatUseTheTemplateAreOneGroup_OwnCustomsAreNeverShared()
        {
            var shared = new SelectivePlantaBuilder().BuildPlan(Resolve(With(Template())), Catalog).Headers.Where(h => h.Placements.Count > 0).ToList();
            Assert.Equal(4, Assert.Single(shared).Placements.Count);

            var owned = Design();
            for (var i = 0; i < 4; i++) owned.PostCabeceras.Add(Recipe());
            Assert.Equal(4, new SelectivePlantaBuilder().BuildPlan(Resolve(owned), Catalog).Headers.Count(h => h.Placements.Count > 0));
        }

        [Fact]
        public void Drawing_TheCortesTheFrontalAndTheBomUseTheFixedHeight_AndTheRailingRisesOnTop()
        {
            var design = With(Template());
            design.PostFrontExtensions.Add(60.0);
            var system = Resolve(design);

            var cortes = new SelectiveLateralBuilder().Cortes(system, Catalog);
            Assert.Equal(4, cortes.Count);
            Assert.All(cortes, corte => Assert.Equal(FixedHeight, corte.Cabecera.Height));
            Assert.Equal(FixedHeight, cortes.Single(c => c.PostIndex == 0).Largueros.Single(i => i.Role == HeaderBlockRole.Post).Insertion.Y, 4);

            var plain = Resolve(With(Template()));
            var posts = new SelectiveFrontalBuilder().Build(plain, Catalog).Where(i => i.Role == HeaderBlockRole.Post).ToList();
            Assert.Equal(4, posts.Count);
            Assert.All(posts, post => Assert.Equal(FixedHeight, post.DynamicParameters[SelectiveRackDefaults.LengthParam], 4));

            var frames = SelectiveBomBuilder.Build(plain, Catalog).Components.Where(c => c.Category == BomBuilder.Cabecera).ToList();
            Assert.Equal(4, frames.Sum(c => c.Quantity));
            Assert.All(frames, frame => Assert.Equal(FixedHeight, frame.Length));
        }

        [Fact]
        public void EachPostHeight_AStandardTemplateDrawsAndQuotesWhatTheCalculatedCabeceraDoes()
        {
            var calculated = Resolve(SelectiveTemplateFixtures.Stepped());
            var design = SelectiveTemplateFixtures.Stepped();
            design.CabeceraTemplates.Add(Template(height: 300.0, eachPost: true));
            design.PostCabeceraTemplateIds.Add(new List<string> { "t1", "t1", "t1", "t1" });
            var templated = Resolve(design);

            var heights = Enumerable.Range(0, 4).Select(p => SelectiveCabeceraTemplates.PostHeight(calculated, 0, p)).ToList();
            Assert.True(heights.Distinct().Count() > 1, "the rack must have posts of different heights");
            Assert.Equal(heights, templated.PostCabeceras.Select(c => c.Height));
            Assert.Equal(Cortes(calculated), Cortes(templated));
            Assert.Equal(Pieces(calculated), Pieces(templated));
        }

        /// <summary>
        /// A template saved with its panels at a short clear, or so low that it only has closings, in posts taller than it: the lateral and the BOM
        /// read the same cabecera, and the panels that are added have their celosía.
        /// </summary>
        [Theory]
        [InlineData(false, 40.0)]
        [InlineData(true, 44.0)]
        public void EachPostHeight_ATemplateAtAShortClearOrALowOneDrawsAndQuotesItsCelosiaInATallerPost(bool low, double clear)
        {
            var system = Resolve(With(low ? SelectiveTemplateFixtures.Low() : SelectiveTemplateFixtures.ShortClear()));

            Assert.All(system.PostCabeceras, cabecera => Assert.True(cabecera.Height >= 168.0));
            Assert.All(system.PostCabeceras, cabecera => SelectiveTemplateFixtures.AssertOnlyTheClosingsAreBare(cabecera, clear));
            Assert.All(new SelectiveLateralBuilder().Cortes(system, Catalog), corte => SelectiveTemplateFixtures.AssertOnlyTheClosingsAreBare(corte.Cabecera, clear));
            var braced = system.PostCabeceras[0].BracingPanels.Count(p => p.Arrangement != BracingPattern.NoBracing);
            var quoted = SelectiveBomBuilder.Build(system, Catalog).Components.Where(c => c.Category == BomBuilder.Cabecera).ToList();
            Assert.NotEmpty(quoted);
            Assert.All(quoted, cabecera => Assert.Equal(braced, cabecera.Pieces.Where(p => p.Category == BomBuilder.Diagonal).Sum(p => p.Quantity)));
        }

        private static List<string> Cortes(SelectiveRackSystem system)
            => new SelectiveLateralBuilder().Cortes(system, Catalog)
                .Select(c => c.PostIndex + "|" + c.Cabecera.Height + "|" + string.Join(",", c.Cabecera.Horizontals.Select(h => h.Elevation))).ToList();

        private static List<string> Pieces(SelectiveRackSystem system)
            => SelectiveBomBuilder.Build(system, Catalog).Components.Select(c => c.Category + "|" + c.Length + "|" + c.Quantity).OrderBy(t => t, StringComparer.Ordinal).ToList();

        // ------------------------------------------------------------------ the document

        [Fact]
        public void Document_RoundTrips_AndWritesNothingWithoutTemplates()
        {
            var store = new SelectivePalletDesignStore();
            var plain = store.Serialize(SelectivePalletDesignDocument.From(Design(), "id", "A"));
            Assert.DoesNotContain("CabeceraTemplates", plain);
            Assert.DoesNotContain("CabeceraType", plain);

            var json = store.Serialize(SelectivePalletDesignDocument.From(With(Template(eachPost: true), "t1", null, "t1", null), "id", "A"));
            var design = store.Deserialize(json).ToDomain();

            var template = Assert.Single(design.CabeceraTemplates);
            Assert.Equal(("t1", "Reforzada", true, FixedHeight), (template.Id, template.Name, template.EachPostHeight, template.Cabecera.Height));
            Assert.Equal(new[] { "t1", null, "t1", null }, Assert.Single(design.PostCabeceraTemplateIds));
            Assert.Equal(json, store.Serialize(SelectivePalletDesignDocument.From(design, "id", "A")));
        }

        [Fact]
        public void Document_LeavesOutATemplateNoPostUses_AndTheIdOfAPostWithItsOwn()
        {
            var design = With(Template(), "t1", "t2", null, null);
            design.CabeceraTemplates.Add(Template("t2", "Otra"));
            design.CabeceraTemplates.Add(Template("t3", "Sin uso"));
            design.PostCabeceras.Add(null);
            design.PostCabeceras.Add(Recipe(252.0));

            var document = SelectivePalletDesignDocument.From(design, "id", "A");

            Assert.Equal("t1", Assert.Single(document.CabeceraTemplates).Id);
            Assert.Equal(new[] { "t1", null, null, null }, document.PostCabeceraTemplates[0]);
        }

        [Fact]
        public void Document_TheCarrierKeepsTheTemplates()
        {
            var store = new SelectivePalletDesignStore();
            var saved = store.Deserialize(store.Serialize(SelectivePalletDesignDocument.From(Design(), "id", "A")));

            Assert.Equal("t1", Assert.Single(saved.WithDesign(With(Template())).CabeceraTemplates).Id);
        }

        [Fact]
        public void Document_AStructuralTemplatePutsTheRackOnTheStructuralLine_AndAFormedLineRefusesIt()
        {
            var design = With(new DrawingCabeceraTemplate { Id = "t1", Name = "Estructural", Cabecera = SelectiveTemplateFixtures.Structural(FixedHeight) });
            design.HeaderConstruction = FrameConstruction.StructuralBolted;
            var store = new SelectivePalletDesignStore();
            var json = store.Serialize(SelectivePalletDesignDocument.From(design, "id", "A"));

            Assert.Equal(FrameConstruction.StructuralBolted, Assert.Single(store.Deserialize(json).ToDomain().CabeceraTemplates).Cabecera.Construction);

            var node = JsonNode.Parse(json).AsObject();
            var formed = JsonNode.Parse(store.Serialize(SelectivePalletDesignDocument.From(Design(), "id", "A"))).AsObject();
            node["SchemaVersion"] = formed["SchemaVersion"].DeepClone();
            Assert.ThrowsAny<Exception>(() => store.Deserialize(node.ToJsonString()));
        }

        // ------------------------------------------------------------------ a drawing of I-75

        // What I-75 wrote: the «cabecera tipo» with its name and its recipe, and no ids.
        private static string LegacyJson(string name, SelectivePalletDesign design)
        {
            var document = SelectivePalletDesignDocument.From(design, "id", "A");
            document.CabeceraType = new SelectiveCabeceraTypeDocument { Name = name, Cabecera = RackFrameProjectDocument.FromConfiguration(Recipe()) };
            return new SelectivePalletDesignStore().Serialize(document);
        }

        [Fact]
        public void Legacy_TheCabeceraTipoOpensAsATemplateInEveryPostWithoutItsOwn_OfEveryFondo()
        {
            var old = Design();
            old.DepthCount = 2;
            old.ExtraFondoBays.Add(new List<SelectiveBayDesign> { SelectiveTemplateFixtures.Bay(), SelectiveTemplateFixtures.Bay() }); // the second fondo is shorter
            old.PostCabeceras.Add(null);
            old.PostCabeceras.Add(Recipe(252.0));
            var store = new SelectivePalletDesignStore();

            var design = store.Deserialize(LegacyJson(" TIPO 340 ", old)).ToDomain();

            var template = Assert.Single(design.CabeceraTemplates);
            Assert.Equal("TIPO 340", template.Name);
            Assert.False(template.EachPostHeight);
            Assert.Equal(new[] { template.Id, null, template.Id, template.Id }, design.PostCabeceraTemplateIds[0]);
            Assert.Equal(new[] { template.Id, template.Id, template.Id }, design.PostCabeceraTemplateIds[1]);
            var system = Resolve(design);
            Assert.Equal(new[] { FixedHeight, 252.0, FixedHeight, FixedHeight }, system.PostCabeceras.Select(c => c.Height));
            Assert.Equal(new[] { FixedHeight, FixedHeight, FixedHeight }, system.ExtraFondoPostCabeceras[0].Select(c => c.Height));

            // The next write leaves the old field out.
            var next = store.Serialize(store.Deserialize(LegacyJson("TIPO 340", old)).WithDesign(design));
            Assert.DoesNotContain("\"CabeceraType\"", next);
            Assert.Contains("CabeceraTemplates", next);
        }

        [Fact]
        public void Legacy_TheSameNameIsTheSameTemplateInEveryRack_WithoutCase()
        {
            Assert.Equal(SelectiveCabeceraTemplates.LegacyTypeId("Mezzanine"), SelectiveCabeceraTemplates.LegacyTypeId(" MEZZANINE "));
            Assert.NotEqual(SelectiveCabeceraTemplates.LegacyTypeId("Mezzanine"), SelectiveCabeceraTemplates.LegacyTypeId("Mezzanine 2"));
        }
    }

    /// <summary>I-76: in a structural cabecera the peralte is the channel, so the post is the one of the rack.</summary>
    public class SelectiveStructuralTemplatesTests
    {
        [Theory]
        [InlineData(3.0, 4.0)]
        [InlineData(4.0, 3.0)]
        [InlineData(4.0, 4.0)]
        public void AStructuralTemplateTakesThePostOfTheRack_AndTheFrontsKeepTheirPlace(double templatePeralte, double rackPeralte)
        {
            var catalog = SelectiveTemplateFixtures.Catalog;
            var recipe = SelectiveTemplateFixtures.Structural(240.0);
            StructuralPostRule.PutPost(recipe, SelectiveTemplateFixtures.StructuralPost(templatePeralte), catalog);
            var design = SelectiveTemplateFixtures.StructuralDesign(rackPeralte);
            var calculated = new SelectiveGeometryResolver().Resolve(design, catalog);
            design.CabeceraTemplates.Add(new DrawingCabeceraTemplate { Id = "t1", Name = "Atornillada", EachPostHeight = true, Cabecera = recipe });
            design.PostCabeceraTemplateIds.Add(new List<string> { "t1", "t1", "t1", "t1" });

            var system = new SelectiveGeometryResolver().Resolve(design, catalog);

            var post = SelectiveTemplateFixtures.StructuralPost(rackPeralte);
            for (var p = 0; p < 4; p++)
            {
                var cabecera = system.PostCabeceras[p];
                Assert.True(StructuralPostRule.IsPost(cabecera, post));
                // The same cabecera the rack calculates there: post, celosía and all.
                var standard = SystemCabecera.BuildStructural(catalog, post, cabecera.Height, cabecera.Depth);
                Assert.Equal(standard.Horizontals.Select(h => h.ProfileId), cabecera.Horizontals.Select(h => h.ProfileId));
                Assert.Equal(standard.BracingPanels.Select(b => b.DiagonalProfileId), cabecera.BracingPanels.Select(b => b.DiagonalProfileId));
            }

            Assert.Equal(SelectivePostGeometry.Compute(calculated, catalog).PostXs, SelectivePostGeometry.Compute(system, catalog).PostXs);
        }
    }

    /// <summary>The racks and templates of the tests of I-76.</summary>
    internal static class SelectiveTemplateFixtures
    {
        public const double FixedHeight = 240.0;

        private const string PostId = TestCatalogIds.Profiles.Posts.Standard;

        public static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        public static SelectiveBayDesign Bay(int levels = 3)
        {
            var bay = new SelectiveBayDesign();
            for (var l = 0; l < levels; l++)
                bay.Levels.Add(new SelectiveCell
                {
                    Pallet = new Tarima { Frente = 40, Alto = 60 },
                    PalletCount = 2,
                    BeamId = TestCatalogIds.Profiles.Beams.SelectiveThreeRivet,
                    BeamPeralte = 4.0,
                });
            return bay;
        }

        public static SelectivePalletDesign Design(int bays = 3)
        {
            var design = new SelectivePalletDesign { PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 42.0 };
            for (var b = 0; b < bays; b++) design.Bays.Add(Bay());
            return design;
        }

        /// <summary>A rack whose posts have different heights: the second and the third front have one level.</summary>
        public static SelectivePalletDesign Stepped()
        {
            var design = Design();
            design.Bays[1] = Bay(1);
            design.Bays[2] = Bay(1);
            return design;
        }

        public static RackFrameConfiguration Recipe(double height = FixedHeight)
            => new RackFrameConfigurationFactory(Catalog).Build(RackFrameTemplateCatalog.FindStandardOrDefault(), PostId, height, 36.0);

        /// <summary>A template with the height of each post and its two panels with celosía at 40 in: 128 in tall, with two closings of 20 in.</summary>
        public static DrawingCabeceraTemplate ShortClear()
        {
            var draft = new CabeceraDraftEditor(Recipe(136.0), Catalog, HeaderTemplateLibrary.Shipped(), null);
            Assert.True(draft.SetPanelClear(new[] { 0, 1 }, 40.0).Applied);
            return new DrawingCabeceraTemplate { Id = "t1", Name = "Claro corto", EachPostHeight = true, Cabecera = draft.Snapshot() };
        }

        /// <summary>A template with the height of each post, 48 in tall: so low that it only has two closings, with no celosía.</summary>
        public static DrawingCabeceraTemplate Low() => new DrawingCabeceraTemplate { Id = "t1", Name = "Baja", EachPostHeight = true, Cabecera = Recipe(48.0) };

        /// <summary>The panels from the floor up are whole and have celosía; over them, less than one of them has none.</summary>
        public static void AssertOnlyTheClosingsAreBare(RackFrameConfiguration cabecera, double clear = 40.0)
        {
            var bare = cabecera.BracingPanels.SkipWhile(p => p.Arrangement != BracingPattern.NoBracing).ToList();
            Assert.True(cabecera.BracingPanels.Count - bare.Count > 2, "the post must be taller than the template");
            Assert.All(bare, p => Assert.Equal(BracingPattern.NoBracing, p.Arrangement));
            var from = cabecera.Horizontals[cabecera.BracingPanels.Count - bare.Count].Elevation;
            Assert.True(cabecera.Horizontals[cabecera.Horizontals.Count - 1].Elevation - from < clear, "a whole panel has no celosía");
        }

        public static RackFrameConfiguration Structural(double height)
        {
            Assert.True(new RackFrameConfigurationFactory(Catalog).TryBuildStructural(Catalog.StructuralHeaderTemplates.First(), height, 36.0, out var frame, out var reason), reason);
            return frame;
        }

        /// <summary>A rack of structural cabeceras with the channel of that peralte.</summary>
        public static SelectivePalletDesign StructuralDesign(double peralte)
        {
            var design = Design();
            design.HeaderConstruction = FrameConstruction.StructuralBolted;
            design.PostId = StructuralPost(peralte);
            design.PostPeralte = peralte;
            return design;
        }

        public static string StructuralPost(double peralte) => Catalog.StructuralPostProfiles.Single(p => Math.Abs(p.Width - peralte) < 0.001).Id;

        public static DrawingCabeceraTemplate Template(string id = "t1", string name = "Reforzada", double height = FixedHeight, bool eachPost = false)
            => new DrawingCabeceraTemplate { Id = id, Name = name, EachPostHeight = eachPost, Cabecera = Recipe(height) };

        public static SelectivePalletDesign With(DrawingCabeceraTemplate template, params string[] posts)
        {
            var design = Design();
            design.CabeceraTemplates.Add(template);
            design.PostCabeceraTemplateIds.Add(posts.Length == 0 ? new List<string> { template.Id, template.Id, template.Id, template.Id } : posts.ToList());
            return design;
        }
    }
}
