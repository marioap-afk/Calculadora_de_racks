using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Shared;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 18 (decisión 7 del Owner): «Tipo de cabecera» de un Dinámico y de un Push Back con una variable de su lista, con las mismas reglas
    /// que en el Selectivo (<see cref="LinkedHeaderTypeTests"/>): el rack toma el poste de un rack nuevo de ese tipo, y con el tipo que ya tiene no
    /// cambia nada.
    /// </summary>
    public class DraftHeaderTypeTests
    {
        private const string T = Y;

        private static RackCatalog Catalog => DynamicLinkedPropertyTests.Catalog;

        private static PropertyId Type(bool pushBack) => pushBack ? PushBackLinkedProperties.HeaderType : DynamicLinkedProperties.HeaderType;

        private static ProjectVariablesReadResult Register(FrameConstruction type, double x = 4.0) => Read(G9ContractTestSupport.Registry(
            G9ContractTestSupport.Literal(X, "Peralte", x), LinkedChoiceTests.ChoiceJson(T, "TIPO", VariableType.ChoiceHeaderType, type.ToString())));

        private static LinkedDraftEditor Draft(bool pushBack) => pushBack ? PushBackLinkedPropertyTests.Draft() : DynamicLinkedPropertyTests.Draft();

        private static LinkedDraftEditor Open(LinkedRackDesign design)
        {
            if (design.Dynamic != null)
            {
                var dynamicDraft = new DynamicDraftEditor(Catalog);
                dynamicDraft.LoadFrom(design.Dynamic, "R");
                return dynamicDraft;
            }

            var pushBack = new PushBackDraftEditor(Catalog);
            pushBack.LoadFrom(design.PushBack, "R");
            return pushBack;
        }

        private static (FrameConstruction Type, string Post, double Peralte) Of(LinkedDraftEditor draft)
            => draft is PushBackDraftEditor pushBack
                ? (pushBack.State.HeaderConstruction, pushBack.State.PostCatalogId, pushBack.State.PostPeralte)
                : draft is DynamicDraftEditor rack ? (rack.HeaderConstruction, rack.PostCatalogId, rack.PostPeralte) : default;

        // «Tipo de cabecera» a mano: lo que escribe la lista de la ventana en un rack nuevo.
        private static void ByHand(LinkedDraftEditor draft, FrameConstruction type, string post = null)
        {
            var (from, was, peralte) = Of(draft);
            var chosen = post == null ? RackHeaderPosts.Select(Catalog, type, was, peralte) : RackHeaderPosts.For(Catalog, type).Single(one => one.Id == post);
            var change = new RackHeaderTypeMemory().Choose(Catalog, from, was, peralte, type, chosen);
            if (draft is PushBackDraftEditor pushBack) (pushBack.State.HeaderConstruction, pushBack.State.PostCatalogId, pushBack.State.PostPeralte) = (type, change.PostId, change.Peralte);
            if (draft is DynamicDraftEditor rack) (rack.HeaderConstruction, rack.PostCatalogId, rack.PostPeralte) = (type, change.PostId, change.Peralte);
        }

        private static void Link(LinkedDraftEditor draft, PropertyId property, string variable, double value)
        {
            draft.SetSource(new[] { property }, LinkedPropertyEditState.Reference(0.0, VariableId.Parse(variable)), value, "V");
            Assert.True(draft.ComposeLinks(out var error), error);
        }

        private static EffectiveDesignResult<LinkedRackDesign> Resolve(LinkedRackDesign design, FrameConstruction type, double x = 4.0)
            => EffectiveDesigns.Resolve(design, Register(type, x), Catalog);

        private static LinkedRackDesign Linked(bool pushBack, FrameConstruction type = FrameConstruction.Formed)
        {
            var draft = Draft(pushBack);
            Link(draft, Type(pushBack), T, HeaderTypes.Of(type));
            return draft.ComposedDesign;
        }

        private static string Json(LinkedRackDesign design)
            => new RackProjectStore().Serialize(design.Dynamic != null ? RackProject.ForDynamic(design.Dynamic) : RackProject.ForPushBack(design.PushBack));

        private static LinkedRackDesign RoundTrip(LinkedRackDesign design) => LinkedRackDesign.Of(new RackProjectStore().Deserialize(Json(design)));

        // ------------------------------------------------------------------ el resolvedor

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheRackTakesTheTypeOfItsVariableAsByHandAndGoesBack(bool pushBack)
        {
            var design = Linked(pushBack);
            var same = Resolve(design, FrameConstruction.Formed);
            Assert.True(same.IsSuccess, same.Error);
            Assert.False(same.Changed);

            var structural = Resolve(design, FrameConstruction.StructuralBolted);
            Assert.True(structural.IsSuccess, structural.Error);
            Assert.Equal(new[] { Type(pushBack) }, structural.Moved);
            var post = RackHeaderPosts.Default(Catalog, FrameConstruction.StructuralBolted);
            Assert.Equal((FrameConstruction.StructuralBolted, post.Id.Trim(), post.Width), Of(Open(structural.Design)));

            // The rack of the variable is the one of the list of the window with that post, but for the link.
            var hand = Draft(pushBack);
            ByHand(hand, FrameConstruction.StructuralBolted, post.Id);
            Assert.True(hand.ComposeLinks(out var error), error);
            Assert.True(hand.ComposedDesign.SameAs(structural.Design.Without(new[] { Type(pushBack).Value })));

            // It is written and read again, and its variable makes it formed with the post of a new rack.
            var back = Resolve(RoundTrip(structural.Design), FrameConstruction.Formed);
            Assert.True(back.IsSuccess, back.Error);
            Assert.Equal(Of(Draft(pushBack)), Of(Open(back.Design)));
            Assert.False(Resolve(RoundTrip(structural.Design), FrameConstruction.StructuralBolted).Changed);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void WithTheTypeItAlreadyHasAPostChosenByHandStays(bool pushBack)
        {
            var draft = Draft(pushBack);
            Link(draft, Type(pushBack), T, HeaderTypes.Of(FrameConstruction.StructuralBolted));
            var other = RackHeaderPosts.For(Catalog, FrameConstruction.StructuralBolted).First(post => post.Id.Trim() != Of(draft).Post);
            ByHand(draft, FrameConstruction.StructuralBolted, other.Id);
            Assert.True(draft.ComposeLinks(out var error), error);
            var resolution = Resolve(RoundTrip(draft.ComposedDesign), FrameConstruction.StructuralBolted);
            Assert.False(resolution.Changed);
            Assert.Equal((FrameConstruction.StructuralBolted, other.Id.Trim(), other.Width), Of(Open(resolution.Design)));
        }

        [Theory]
        [InlineData(false, "dynamic.postPeralte", "El peralte del poste está vinculado y el rack es estructural")]
        [InlineData(true, "pushback.postPeralte", "El peralte del poste está vinculado y el rack es estructural")]
        [InlineData(false, "dynamic.post", "El poste está vinculado y el rack es estructural")]
        [InlineData(true, "pushback.post", "El poste está vinculado y el rack es estructural")]
        public void ALinkThatDoesNotGoOnTheNewTypeRefusesTheRack(bool pushBack, string token, string says)
        {
            var draft = Draft(pushBack);
            Link(draft, Type(pushBack), T, HeaderTypes.Of(FrameConstruction.Formed));
            var property = PropertyId.Parse(token);
            var isPost = token.EndsWith(".post", StringComparison.Ordinal);
            Link(draft, property, X, isPost ? ChoiceCodes.Of(Of(draft).Post) : 4.0);
            var register = !isPost ? Register(FrameConstruction.StructuralBolted) : Read(G9ContractTestSupport.Registry(
                LinkedChoiceTests.ChoiceJson(X, "POSTE", VariableType.ChoicePost, Of(draft).Post),
                LinkedChoiceTests.ChoiceJson(T, "TIPO", VariableType.ChoiceHeaderType, nameof(FrameConstruction.StructuralBolted))));
            var refused = EffectiveDesigns.Resolve(draft.ComposedDesign, register, Catalog);
            Assert.False(refused.IsSuccess);
            Assert.Contains(says, refused.Error);
        }

        /// <summary>La plantilla de cabecera del rack da su tipo: otro de la variable se rehúsa, y el mismo no.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheTemplateOfTheRackGivesItsType(bool pushBack)
        {
            var draft = Draft(pushBack);
            Link(draft, Type(pushBack), T, HeaderTypes.Of(FrameConstruction.Formed));
            var system = draft is PushBackDraftEditor one ? one.System.Structure : ((DynamicDraftEditor)draft).System;
            var template = new DrawingCabeceraTemplate
            {
                Id = Guid.NewGuid().ToString(), Name = "T", EachPostHeight = true,
                Cabecera = new RackFrameProjectStore().DeepCopy(system.Modules.First(module => module.IsHeader).AssociatedFrameConfiguration),
            };
            if (draft is PushBackDraftEditor two) two.State.CabeceraTemplate = template;
            if (draft is DynamicDraftEditor rack) rack.CabeceraTemplate = template;
            Assert.True(draft.ComposeLinks(out var error), error);

            Assert.True(Resolve(draft.ComposedDesign, FrameConstruction.Formed).IsSuccess);
            var refused = Resolve(draft.ComposedDesign, FrameConstruction.StructuralBolted);
            Assert.False(refused.IsSuccess);
            Assert.Contains("lo da la plantilla de cabecera «T»", refused.Error);
        }

        [Theory]
        [InlineData(false, "Cambia su estructura: la cabecera pasa de «Formada» a «Estructural atornillada», con el poste de ese tipo.")]
        [InlineData(true, "Cambia su estructura: la cabecera pasa de «Formada» a «Estructural atornillada», con el poste de ese tipo.")]
        public void AChangeOfTheVariableRewritesTheRackAndSaysWhatItDoes(bool pushBack, string notice)
        {
            var design = Linked(pushBack);
            var entry = ProjectVariableScanProjection.Project("H-1", new RackEmbedDocument
            {
                Kind = pushBack ? RackEmbedDocument.KindPushBack : RackEmbedDocument.KindDynamic, Id = G9ContractTestSupport.RackA, Name = "R",
                View = RackEmbedDocument.ViewPlanta, Section = -1, Design = Json(design),
            }, 1);
            var result = ProjectVariablesBatch.Plan(Register(FrameConstruction.Formed), new[] { entry }, new ProjectVariablesBatchRequest(
                new[] { new ProjectVariableDraftRow(T, false, "TIPO", nameof(FrameConstruction.StructuralBolted)) }, Array.Empty<string>()), SelectiveLinkedContext.Of(Catalog));
            Assert.True(result.IsSuccess, string.Join(" | ", result.Errors.Select(error => error.Text)));
            var rack = Assert.Single(result.Plan.LinkedMutations);
            Assert.Equal(FrameConstruction.StructuralBolted, Of(Open(rack.Output)).Type);
            Assert.Equal(notice, rack.Before.StructureNotice(rack.Output));
        }

        // ------------------------------------------------------------------ el borrador

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheTypeOfAVariableIsNotChangedRoundItAndStaysWhenItIsUnlinked(bool pushBack)
        {
            var draft = Draft(pushBack);
            Link(draft, Type(pushBack), T, HeaderTypes.Of(FrameConstruction.StructuralBolted));
            ByHand(draft, FrameConstruction.Formed);
            Assert.False(draft.ComposeLinks(out var error));
            Assert.StartsWith("Tipo de cabecera: lo gobierna la variable de proyecto «V».", error);

            ByHand(draft, FrameConstruction.StructuralBolted);
            draft.Unlink(new[] { Type(pushBack) });
            Assert.True(draft.ComposeLinks(out error), error);
            Assert.Equal(FrameConstruction.StructuralBolted, Of(draft).Type);
            Assert.False(draft.ComposedDesign.HasLinks);
            ByHand(draft, FrameConstruction.Formed);
            Assert.True(draft.ComposeLinks(out error), error);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AVariableWithSomethingThatIsNotATypeIsRefusedBeforeItIsPut(bool pushBack)
        {
            var draft = Draft(pushBack);
            var state = LinkedPropertyEditState.Reference(0.0, VariableId.Parse(T));
            Assert.Null(draft.RefusalOf(new[] { Type(pushBack) }, state, HeaderTypes.Of(FrameConstruction.StructuralBolted)));
            Assert.Equal("Tipo de cabecera: «Soldada» no es una opción de la lista «Tipo de cabecera».", draft.RefusalOf(new[] { Type(pushBack) }, state, ChoiceCodes.Of("Soldada")));
            Assert.Equal(FrameConstruction.Formed, Of(draft).Type);
        }
    }
}
