using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 25 (ADR-0078): the peralte of the posts in a cabecera template of the drawing, «El de cada rack» (the default, what every
    /// template had) or «El de la plantilla». With its own, the template gives it to the posts that use it, and a variable may govern it in the
    /// template; with the one of each rack, the rack gives it, and a variable of the rack. Generic sample racks, no data of a client.
    /// </summary>
    public class TemplatePostPeralteTests
    {
        private const double Own = 4.0;
        private const double OfTheRack = 3.0; // SelectiveTemplateFixtures.Design

        private static RackCatalog Catalog => SelectiveTemplateFixtures.Catalog;

        private static DrawingCabeceraTemplate Template(string id = "t1", string name = "Reforzada", bool own = true, double peralte = Own)
        {
            var template = SelectiveTemplateFixtures.Template(id, name);
            template.Cabecera.PostPeralte = peralte;
            template.OwnPostPeralte = own;
            return template;
        }

        private static SelectiveRackSystem Resolve(SelectivePalletDesign design) => new SelectiveGeometryResolver().Resolve(design, Catalog);

        private static SelectiveDraftEditor Editor(SelectivePalletDesign design)
        {
            var editor = new SelectiveDraftEditor(Catalog);
            Assert.True(editor.LoadFrom(design, null, "A"), editor.LastError);
            Assert.True(editor.Recompose(), editor.LastError);
            return editor;
        }

        private static void Ok(SelectiveDraftEditor editor, SelectiveDraftEdit edit)
        {
            Assert.False(edit.Refused, edit.Error);
            Assert.True(editor.Recompose(), editor.LastError);
        }

        // Two fondos of three fronts; the first one with the template on the posts it says (all of them, saying none), the second one with none.
        private static SelectivePalletDesign TwoFondos(DrawingCabeceraTemplate first, DrawingCabeceraTemplate second = null, string[] firstPosts = null)
        {
            var design = SelectiveTemplateFixtures.With(first, firstPosts ?? System.Array.Empty<string>());
            design.DepthCount = 2;
            design.ExtraFondoBays.Add(SelectiveTemplateFixtures.Design().Bays.ToList());
            if (second != null) design.CabeceraTemplates.Add(second);
            design.PostCabeceraTemplateIds.Add(new List<string> { second?.Id, null, null, null });
            return design;
        }

        // ------------------------------------------------------------------ the template and how it is kept

        [Fact]
        public void ATemplateOfBeforeIsWrittenAsItWasAndOneWithItsOwnPeralteSaysSo()
        {
            var before = DrawingCabeceraTemplateDocument.From(Template(own: false));
            var json = JsonSerializer.Serialize(before);
            Assert.DoesNotContain("OwnPostPeralte", json); // the drawings of before do not change by a byte

            var own = DrawingCabeceraTemplateDocument.From(Template());
            Assert.Contains("\"OwnPostPeralte\":true", JsonSerializer.Serialize(own));
            var read = JsonSerializer.Deserialize<DrawingCabeceraTemplateDocument>(JsonSerializer.Serialize(own))!.ToDomain(admitsStructural: true);
            Assert.True(read.OwnPostPeralte);
            Assert.Equal(Own, read.Cabecera.PostPeralte, 6);
            Assert.False(JsonSerializer.Deserialize<DrawingCabeceraTemplateDocument>(json)!.ToDomain(admitsStructural: true).OwnPostPeralte);
            Assert.True(DrawingCabeceraTemplates.CopyOf(Template()).OwnPostPeralte);
        }

        [Fact]
        public void OnlyAFormedTemplateThatSaysSoGivesItsPeralte()
        {
            Assert.Equal(Own, DrawingCabeceraTemplates.GivenPostPeralte(Template()));
            Assert.Null(DrawingCabeceraTemplates.GivenPostPeralte(Template(own: false)));
            var structural = new DrawingCabeceraTemplate { Id = "s1", Name = "Atornillada", OwnPostPeralte = true, Cabecera = SelectiveTemplateFixtures.Structural(240.0) };
            Assert.False(DrawingCabeceraTemplates.CanOwnPostPeralte(structural));
            Assert.Null(DrawingCabeceraTemplates.GivenPostPeralte(structural));

            Assert.Equal(Own, DrawingCabeceraTemplates.ForPlace(Template(), 36.0, OfTheRack, 0.0, null, Catalog).PostPeralte, 6);
            Assert.Equal(OfTheRack, DrawingCabeceraTemplates.ForPlace(Template(own: false), 36.0, OfTheRack, 0.0, null, Catalog).PostPeralte, 6);
        }

        [Fact]
        public void TheModeAndTheOwnPeralteAreOfTheVersionAndTheOneOfTheRackIsNot()
        {
            Assert.False(DrawingCabeceraTemplates.SameVersion(Template(own: false), Template(own: true)));
            Assert.False(DrawingCabeceraTemplates.SameVersion(Template(peralte: 4.0), Template(peralte: 5.0)));
            Assert.True(DrawingCabeceraTemplates.SameVersion(Template(own: false, peralte: 4.0), Template(own: false, peralte: 5.0)));
        }

        // ------------------------------------------------------------------ the variables of the template

        [Fact]
        public void AVariableGovernsThePeralteOfTheTemplateOnlyWhenItIsItsOwn()
        {
            Assert.True(CabeceraTemplateLinks.Takes(Template(), CabeceraLinkedProperties.PostPeralte));
            Assert.False(CabeceraTemplateLinks.Takes(Template(own: false), CabeceraLinkedProperties.PostPeralte));
            Assert.False(CabeceraTemplateLinks.Takes(Template(peralte: 0.0), CabeceraLinkedProperties.PostPeralte)); // edited by hand: it gives none
            Assert.False(CabeceraTemplateLinks.Takes(Template(), CabeceraLinkedProperties.Depth));

            var draft = new CabeceraDraftEditor(Template().Cabecera, Catalog, HeaderTemplateLibrary.Shipped(), null);
            var to = LinkedPropertyEditState.Reference(1.0, VariableId.Parse(X));
            Assert.Null(draft.RefusalOf(new[] { CabeceraLinkedProperties.PostPeralte }, to, 5.0));
            Assert.True(draft.Change(() =>
            {
                draft.SetSource(new[] { CabeceraLinkedProperties.PostPeralte }, to, 5.0, "P");
                return CabeceraEdit.Done();
            }).Applied);
            var links = TemplateLinks.OfRecipe(draft.Snapshot());
            var registry = ProjectVariablesReadResult.Readable(G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "PERALTE", 5.0)));

            var given = TemplateEffectiveDesign.Resolve(Template(), links, registry, Catalog);
            Assert.True(given.IsSuccess, given.Error);
            Assert.Equal(5.0, given.Design.Cabecera.PostPeralte, 6);

            var refused = TemplateEffectiveDesign.Resolve(Template(own: false), links, registry, Catalog);
            Assert.False(refused.IsSuccess);
            Assert.Contains("«El de la plantilla»", refused.Error);
            Assert.True(CabeceraTemplateLinks.For(Template(own: false), links).IsEmpty);
            Assert.False(CabeceraTemplateLinks.For(Template(), links).IsEmpty);
        }

        // ------------------------------------------------------------------ a Selectivo

        [Fact]
        public void TheSelectivoGivesThePeralteOfTheTemplateToItsPostsAndTheOneOfTheRackToTheOthers()
        {
            var system = Resolve(SelectiveTemplateFixtures.With(Template(), "t1", null, null, "t1"));

            Assert.Equal(new[] { Own, OfTheRack, OfTheRack, Own }, system.PostPeraltes);
            Assert.Equal(Own, system.PostCabeceras[0].PostPeralte, 6);
            Assert.Equal(OfTheRack, system.PostPeralte, 6);

            var ofTheRack = Resolve(SelectiveTemplateFixtures.With(Template(own: false), "t1", null, null, "t1"));
            Assert.All(ofTheRack.PostPeraltes, p => Assert.Equal(OfTheRack, p, 6));
        }

        [Fact]
        public void ThePeralteOfTheTemplateGoesOverTheOwnOfThePostAndTheEditorSaysWhoGivesIt()
        {
            var design = SelectiveTemplateFixtures.With(Template(), "t1", null, null, null);
            foreach (var peralte in new[] { 5.0, 0.0, 0.0, 0.0 }) design.PostPeraltes.Add(peralte);
            var editor = Editor(design);

            Assert.Equal(Own, editor.System.PostPeraltes[0], 6);
            Assert.Equal("t1", editor.PeralteTemplateAt(0).Id);
            Assert.Null(editor.PeralteTemplateAt(1));
            Assert.Equal(new[] { 0 }, editor.PostsWithTemplatePeralte);
            Assert.Equal((Own, OfTheRack), (editor.EffectivePostPeralte(0), editor.EffectivePostPeralte(1)));
            Assert.Equal(Own, editor.CabeceraSeed(0, 0).PostPeralte, 6);
        }

        [Fact]
        public void AStructuralSelectivoKeepsTheChannelOfItsPosts()
        {
            var design = SelectiveTemplateFixtures.StructuralDesign(4.0);
            var template = new DrawingCabeceraTemplate { Id = "s1", Name = "Atornillada", OwnPostPeralte = true, Cabecera = SelectiveTemplateFixtures.Structural(240.0) };
            template.Cabecera.PostPeralte = 6.0;
            design.CabeceraTemplates.Add(template);
            design.PostCabeceraTemplateIds.Add(new List<string> { "s1", "s1", "s1", "s1" });

            Assert.Null(SelectiveCabeceraTemplates.PeralteOf(design, 0));
            Assert.All(Resolve(design).PostPeraltes, p => Assert.Equal(4.0, p, 6));
        }

        [Fact]
        public void TwoTemplatesThatGiveALineDifferentPeraltesDoNotMeetInIt()
        {
            var editor = Editor(TwoFondos(Template(), firstPosts: new[] { "t1", null, null, null })); // in the first fondo, only P1

            var refused = editor.UseTemplate(new[] { new SelectiveHeaderAddress(1, 0) }, Template("t2", "Ligera", peralte: 5.0));

            Assert.True(refused.Refused);
            Assert.Contains("una línea de postes tiene un solo peralte en todos los fondos", refused.Error);
            Assert.Null(editor.CabeceraTemplateAt(1, 0)); // nothing was written

            Ok(editor, editor.UseTemplate(new[] { new SelectiveHeaderAddress(1, 0) }, Template("t3", "Igual", peralte: Own)));
            Ok(editor, editor.UseTemplate(new[] { new SelectiveHeaderAddress(1, 1) }, Template("t2", "Ligera", peralte: 5.0))); // another line
            Assert.Equal(5.0, editor.System.PostPeraltes[1], 6);
            Ok(editor, editor.UseTemplate(new[] { new SelectiveHeaderAddress(1, 2) }, Template("t4", "Del rack", own: false)));
        }

        [Fact]
        public void LeavingTheTemplateAsItIsKeepsThePeralteOfItsPosts()
        {
            var editor = Editor(SelectiveTemplateFixtures.With(Template(), "t1", null, null, "t1"));

            Ok(editor, editor.ReleaseTemplate("t1"));

            Assert.True(editor.HasCustomCabecera(0, 0));
            Assert.Equal((Own, Own), (editor.PostPeralteOverride(0).Value, editor.PostPeralteOverride(3).Value));
            Assert.Equal(new[] { Own, OfTheRack, OfTheRack, Own }, editor.System.PostPeraltes);
        }

        [Fact]
        public void ATemplateWithTheOneOfEachRackLeavesTheVariableOfTheRackGoverningTheLine()
        {
            var editor = Editor(SelectiveTemplateFixtures.With(Template(own: false)));
            Assert.Empty(editor.PostsWithTemplatePeralte);

            Assert.False(editor.SetRackPostPeralte(5.0).Refused);
            Assert.True(editor.Recompose(), editor.LastError);
            Assert.All(editor.System.PostPeraltes, p => Assert.Equal(5.0, p, 6));
            Assert.All(editor.System.PostCabeceras.Where(c => c != null), c => Assert.Equal(5.0, c.PostPeralte, 6));
        }

        // ------------------------------------------------------------------ a Dinámico and a Push Back

        private static DynamicRackDesign DynamicDesign(DrawingCabeceraTemplate template)
        {
            var draft = DynamicDraftEditor.CreateNew(Catalog);
            var store = new RackProjectStore();
            var design = store.Deserialize(store.Serialize(RackProject.ForDynamic(draft.Design))).DynamicDesign;
            design.CabeceraTemplate = DrawingCabeceraTemplates.CopyOf(template);
            return design;
        }

        [Fact]
        public void TheDinamicoTakesThePeralteOfItsTemplateAsOneOfFixedHeightGivesItsHeight()
        {
            var design = DynamicDesign(Template());
            var rack = design.PostPeralte;
            var system = new DynamicRackSystemResolver(Catalog).Resolve(design).System;

            Assert.Equal(Own, system.PostPeralte, 6);
            Assert.All(system.Modules.Where(m => m.IsHeader && m.AssociatedFrameConfiguration != null), m => Assert.Equal(Own, m.AssociatedFrameConfiguration.PostPeralte, 6));
            Assert.Equal(rack, design.PostPeralte); // the one of the rack stays, for when it leaves the template

            var ofTheRack = new DynamicRackSystemResolver(Catalog).Resolve(DynamicDesign(Template(own: false))).System;
            Assert.NotEqual(Own, ofTheRack.PostPeralte, 6);
            Assert.Null(DynamicCabeceraTemplate.PeralteOverride(Template(), FrameConstruction.StructuralBolted));
        }

        [Fact]
        public void ThePushBackTakesItThroughItsStructure()
        {
            var draft = PushBackDraftEditor.CreateNew(Catalog);
            var store = new RackProjectStore();
            var design = store.Deserialize(store.Serialize(RackProject.ForPushBack(draft.Design))).PushBackDesign;
            design.Structure.CabeceraTemplate = DrawingCabeceraTemplates.CopyOf(Template());

            var system = new RackCad.Application.Systems.PushBack.PushBackResolver(Catalog).Resolve(design);

            Assert.Equal(Own, system.Structure.PostPeralte, 6);
        }

        /// <summary>The review (B-1): two views of a rack whose template gives its peralte are the same rack; another mode is another rack.</summary>
        [Theory]
        [InlineData(RackEmbedDocument.KindDynamic)]
        [InlineData(RackEmbedDocument.KindPushBack)]
        public void TwoViewsOfARackWhoseTemplateGivesThePeralteAreTheSameRack(string kind)
        {
            string Json(DrawingCabeceraTemplate template)
            {
                var store = new RackProjectStore();
                if (kind == RackEmbedDocument.KindDynamic) return store.Serialize(RackProject.ForDynamic(DynamicDesign(template)));
                var draft = PushBackDraftEditor.CreateNew(Catalog);
                var design = store.Deserialize(store.Serialize(RackProject.ForPushBack(draft.Design))).PushBackDesign;
                design.Structure.CabeceraTemplate = DrawingCabeceraTemplates.CopyOf(template);
                return store.Serialize(RackProject.ForPushBack(design));
            }

            RackSiblingView View(string source, string view, string design) => new RackSiblingView(source, RackEmbedComposer.Compose(null, kind, "R1", "Rack", view, 0, design));

            Assert.Matches("\"OwnPostPeralte\":\\s*true", Json(Template()));
            var same = RackSiblingDesigns.Compare("R1", new[] { View("A", "FRONTAL", Json(Template())), View("B", "PLANTA", Json(Template())) });
            var other = RackSiblingDesigns.Compare("R1", new[] { View("A", "FRONTAL", Json(Template())), View("B", "PLANTA", Json(Template(own: false))) });

            Assert.Equal(RackSiblingDesignsOutcome.Same, same.Outcome);
            Assert.Equal(RackSiblingDesignsOutcome.Divergent, other.Outcome);
        }

        /// <summary>The review (B-2): a Dinámico opened again keeps its own peralte, the one it has again without the template.</summary>
        [Fact]
        public void ADinamicoOpenedAgainKeepsItsOwnPeralteUnderTheTemplate()
        {
            var design = DynamicDesign(Template());
            var rack = design.PostPeralte;
            Assert.NotEqual(Own, rack, 6);
            var draft = new DynamicDraftEditor(Catalog);
            draft.LoadFrom(design, "DIN 1");

            Assert.Equal(rack, draft.PostPeralte, 6);
            Assert.Equal(Own, draft.System.PostPeralte, 6);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(rack, draft.Design.PostPeralte, 6);

            // Leaving the template (its own copy, «el dibujo no cambia») keeps the peralte it gave; removing it gives back the one of the rack.
            var kept = new DynamicDraftEditor(Catalog);
            kept.LoadFrom(design, "DIN 1");
            Assert.Null(kept.ReleaseCabeceraTemplate("t1"));
            Assert.True(kept.Recompose(), kept.LastError);
            Assert.Equal((Own, Own), (kept.System.PostPeralte, kept.Design.PostPeralte));

            draft.CabeceraTemplate = null;
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(rack, draft.System.PostPeralte, 6);
        }

        /// <summary>The review (M-3): two templates of one line that follow one variable change together.</summary>
        [Fact]
        public void TwoTemplatesOfALineThatChangeTogetherAreTakenTogether()
        {
            var editor = Editor(TwoFondos(Template(), Template("t2", "Otra"), firstPosts: new[] { "t1", null, null, null }));
            Assert.Equal(Own, editor.System.PostPeraltes[0], 6);

            Assert.False(editor.UpdateTemplate(Template(peralte: 5.0)).Refused);
            Assert.False(editor.Recompose()); // only one of the two yet
            Assert.Contains("una línea de postes tiene un solo peralte en todos los fondos", editor.LastError);

            Assert.False(editor.UpdateTemplate(Template("t2", "Otra", peralte: 5.0)).Refused);
            Assert.True(editor.Recompose(), editor.LastError);
            Assert.Equal(5.0, editor.System.PostPeraltes[0], 6);
        }

        /// <summary>The review (M-4): a front more in a fondo that brings a template with another peralte to a line is refused at the recomposition.</summary>
        [Fact]
        public void MoreFrontsThatBringAnotherPeralteToALineAreRefused()
        {
            var design = TwoFondos(Template(), Template("t2", "Ligera", peralte: 5.0));
            design.Bays.RemoveAt(design.Bays.Count - 1); // the first fondo, two fronts: its P4 does not exist
            design.PostCabeceraTemplateIds[0] = new List<string> { "t1", "t1", "t1" };
            design.PostCabeceraTemplateIds[1] = new List<string> { null, null, null, "t2" };
            var editor = Editor(design);
            Assert.Equal(5.0, editor.System.PostPeraltes[3], 6);

            editor.SetFondoScope(0);
            Assert.False(editor.SetFrontCount(3).Refused);

            Assert.False(editor.Recompose());
            Assert.Contains("una línea de postes tiene un solo peralte en todos los fondos", editor.LastError);
            Assert.Equal(5.0, editor.System.PostPeraltes[3], 6); // the system of before stays
        }

        // ------------------------------------------------------------------ the words of the page

        [Fact]
        public void ThePageSaysThePeralteOfAFormedTemplate()
        {
            Assert.Equal("4 in", DrawingTemplatesText.Peralte(Template()));
            Assert.Equal("El de cada rack", DrawingTemplatesText.Peralte(Template(own: false)));
            Assert.Contains(DrawingTemplateFacts.Of(Template(), Catalog), f => f.Label == "Peralte" && f.Value == "4 in");
            Assert.DoesNotContain(DrawingTemplateFacts.Of(Template(own: false), Catalog), f => f.Label == "Peralte"); // the rack puts it (I-76)
            Assert.Contains("Peralte: 4 in → El de cada rack", DrawingTemplateFacts.Changes(Template(), Template(own: false), Catalog));
            Assert.Contains("peralte de 4 in", DrawingTemplateFacts.Summary(Template()));
            Assert.Contains("Peralte: El de cada rack → 4 in", DrawingTemplateFacts.Changes(Template(own: false), Template(), Catalog));
        }
    }
}
