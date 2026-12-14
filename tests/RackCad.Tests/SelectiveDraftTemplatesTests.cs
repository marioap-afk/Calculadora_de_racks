using System.Linq;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-76: what the editor of a Selectivo does with the cabecera templates of the drawing, post by post.</summary>
    public class SelectiveDraftTemplatesTests
    {
        private const double FixedHeight = SelectiveTemplateFixtures.FixedHeight;

        private static DrawingCabeceraTemplate Template(string id = "t1", string name = "Reforzada", double height = FixedHeight, bool eachPost = false)
            => SelectiveTemplateFixtures.Template(id, name, height, eachPost);

        private static SelectivePalletDesign With(DrawingCabeceraTemplate template, params string[] posts) => SelectiveTemplateFixtures.With(template, posts);

        private static SelectiveDraftEditor Editor(SelectivePalletDesign design)
        {
            var editor = new SelectiveDraftEditor(SelectiveTemplateFixtures.Catalog);
            Assert.True(editor.LoadFrom(design, null, "A"), editor.LastError);
            Assert.True(editor.Recompose(), editor.LastError);
            return editor;
        }

        private static SelectiveHeaderAddress[] Posts(params int[] posts) => posts.Select(p => new SelectiveHeaderAddress(0, p)).ToArray();

        private static void Ok(SelectiveDraftEditor editor, SelectiveDraftEdit edit)
        {
            Assert.False(edit.Refused, edit.Error);
            Assert.True(editor.Recompose(), editor.LastError);
        }

        [Fact]
        public void LoadsAndWritesTheSameTemplates()
        {
            var editor = Editor(With(Template(eachPost: true), "t1", null, null, "t1"));

            Assert.Equal("t1", editor.CabeceraTemplateAt(0, 0).Id);
            Assert.Null(editor.CabeceraTemplateAt(0, 1));
            Assert.Equal(new[] { "t1", null, null, "t1" }, editor.Design.PostCabeceraTemplateIds[0]);
            Assert.True(Assert.Single(editor.Design.CabeceraTemplates).EachPostHeight);
        }

        [Fact]
        public void APostUsesATemplate_ThenItsOwn_ThenTheCalculated()
        {
            var editor = Editor(SelectiveTemplateFixtures.Design());

            Ok(editor, editor.UseTemplate(Posts(0, 2), Template()));
            Assert.Equal(new[] { 0, 2 }, editor.PostsOfTemplate("t1").Select(a => a.PostIndex));
            Assert.Equal(FixedHeight, editor.System.PostCabeceras[2].Height);

            Ok(editor, editor.MakeOwnCabecera(Posts(2)));
            Assert.True(editor.HasCustomCabecera(0, 2));
            Assert.Null(editor.CabeceraTemplateAt(0, 2));
            Assert.Equal(FixedHeight, editor.System.PostCabeceras[2].Height); // it keeps the one it had

            Ok(editor, editor.UseTemplate(Posts(0, 2), null));
            Assert.False(editor.HasCustomCabecera(0, 2));
            Assert.All(editor.System.PostCabeceras, c => Assert.Null(c));
            Assert.Empty(editor.Design.CabeceraTemplates);
        }

        [Fact]
        public void WritingACustomCabeceraTakesThePostOutOfItsTemplate()
        {
            var editor = Editor(With(Template()));
            var own = editor.CabeceraSeed(0, 1);
            Assert.Equal(FixedHeight, own.Height); // it starts from what the post draws
            own.Height = 264.0;

            Ok(editor, editor.WriteCabecera(0, 1, own, null, force: true).Edit);

            Assert.True(editor.HasCustomCabecera(0, 1));
            Assert.Null(editor.CabeceraTemplateAt(0, 1));
            Assert.Null(editor.Design.PostCabeceraTemplateIds[0][1]);
            Ok(editor, editor.ResetCabeceraAt(0, 1));
            Assert.Null(editor.System.PostCabeceras[1]); // «Volver a la calculada» is the calculated one, never the template again
        }

        [Fact]
        public void ChangingTheTemplateChangesEveryPostThatUsesIt_AndOnlyThose()
        {
            var editor = Editor(With(Template(), "t1", "t1", null, "t1"));
            var own = editor.CabeceraSeed(0, 3);
            own.Height = 264.0;
            Ok(editor, editor.WriteCabecera(0, 3, own, null, force: true).Edit);

            Ok(editor, editor.UpdateTemplate(Template(name: "Reforzada 2", height: 288.0)));

            Assert.Equal(new[] { 288.0, 288.0, 0.0, 264.0 }, editor.System.PostCabeceras.Select(c => c?.Height ?? 0.0));
            Assert.Equal("Reforzada 2", Assert.Single(editor.Design.CabeceraTemplates).Name);
            Assert.True(editor.UpdateTemplate(Template("otra")).Refused);
        }

        [Fact]
        public void AFixedHeightBelowTheTopLoadIsRefusedWithThePosts_AndNothingChanges()
        {
            var editor = Editor(With(Template(), "t1", null, null, null));

            var edit = editor.UpdateTemplate(Template(height: 60.0));
            var use = editor.UseTemplate(Posts(1), Template("t2", "Baja", 60.0));

            Assert.True(edit.Refused);
            Assert.Contains("por debajo del nivel de carga superior en P1", edit.Error);
            Assert.True(use.Refused);
            Assert.Contains("P2", use.Error);
            Assert.True(editor.Recompose(), editor.LastError);
            Assert.Equal(FixedHeight, editor.System.PostCabeceras[0].Height);
            Ok(editor, editor.UseTemplate(Posts(1), Template("t2", "Baja", 60.0, eachPost: true))); // with the height of each post it always reaches
        }

        [Fact]
        public void ATemplateOfAnotherConstruction_NoPost_OrAPostThatIsNotThere_IsRefused()
        {
            var editor = Editor(SelectiveTemplateFixtures.Design());
            var template = Template();
            template.Cabecera.Construction = FrameConstruction.StructuralBolted;

            var edit = editor.UseTemplate(Posts(0), template);

            Assert.True(edit.Refused);
            Assert.Contains("un solo tipo de cabecera", edit.Error);
            Assert.True(editor.UseTemplate(Posts(), Template()).Refused);
            Assert.True(editor.UseTemplate(Posts(9), Template()).Refused);
        }

        [Fact]
        public void LeavingATemplateKeepsEveryPostAsItIs()
        {
            var editor = Editor(SelectiveTemplateFixtures.Stepped());
            Ok(editor, editor.UseTemplate(Posts(0, 1, 2, 3), Template(height: 300.0, eachPost: true)));
            var before = editor.System.PostCabeceras.Select(c => c.Height).ToList();
            Assert.True(before.Distinct().Count() > 1);

            Ok(editor, editor.ReleaseTemplate("t1"));

            Assert.Equal(before, editor.System.PostCabeceras.Select(c => c.Height));
            Assert.All(Enumerable.Range(0, 4), p => Assert.True(editor.HasCustomCabecera(0, p)));
            Assert.Empty(editor.Design.CabeceraTemplates);
        }

        [Fact]
        public void OneTemplateReplacesAnother()
        {
            var editor = Editor(With(Template(), "t1", null, "t1", null));

            Ok(editor, editor.ReplaceTemplate("t1", Template("t2", "Otra", 264.0)));

            Assert.Equal(new[] { "t2", null, "t2", null }, editor.Design.PostCabeceraTemplateIds[0]);
            Assert.Equal("t2", Assert.Single(editor.Design.CabeceraTemplates).Id);
            Assert.True(editor.ReplaceTemplate("t1", null).Refused);
        }

        [Fact]
        public void MakesATemplateFromAnOwnCabecera_AndItsCopiesUseItToo()
        {
            var editor = Editor(SelectiveTemplateFixtures.Design());
            var own = editor.CabeceraSeed(0, 1);
            own.Height = 264.0;
            Ok(editor, editor.WriteCabecera(0, 1, own, Posts(3), force: true).Edit);

            Ok(editor, editor.MakeTemplate(0, 1, "nueva", "  Alta ", out var template));

            Assert.Equal(("nueva", "Alta", false, 264.0), (template.Id, template.Name, template.EachPostHeight, template.Cabecera.Height));
            Assert.Equal(new[] { null, "nueva", null, "nueva" }, editor.Design.PostCabeceraTemplateIds[0]);
            Assert.False(editor.HasCustomCabecera(0, 3));
            Assert.True(editor.MakeTemplate(0, 1, "x", " ", out _).Refused);
        }

        [Fact]
        public void APostThatAppearsTakesTheTemplateOnlyWhenEveryOtherUsesTheSame()
        {
            var all = Editor(With(Template()));
            Ok(all, all.SetFrontCount(5));
            Assert.Equal(Enumerable.Repeat("t1", 6), all.Design.PostCabeceraTemplateIds[0]);
            Ok(all, all.SetFondoCount(2));
            Assert.Equal(Enumerable.Repeat("t1", 6), all.Design.PostCabeceraTemplateIds[1]); // the new fondo is a copy of the first
            Ok(all, all.SetFrontCount(2));
            Assert.Equal(3, all.Design.PostCabeceraTemplateIds[0].Count);

            var some = Editor(With(Template(), "t1", null, null, "t1"));
            Ok(some, some.SetFrontCount(5));
            Assert.Equal(new[] { "t1", null, null, "t1", null, null }, some.Design.PostCabeceraTemplateIds[0]);
        }

        [Fact]
        public void APostTheDesignSaysNothingAboutIsCalculated_NotANewPost()
        {
            Assert.Equal(new[] { "t1", "t1", null, null }, Editor(With(Template(), "t1", "t1")).Design.PostCabeceraTemplateIds[0]);
        }

        [Fact]
        public void TheRackHasItsOwnCopyOfTheTemplate()
        {
            var editor = Editor(SelectiveTemplateFixtures.Design());
            var template = Template();
            Ok(editor, editor.UseTemplate(Posts(0), template));

            template.Cabecera.Height = 1000.0;
            template.Name = "Cambiada fuera";

            Assert.True(editor.Recompose(), editor.LastError);
            Assert.Equal(("Reforzada", FixedHeight), (editor.CabeceraTemplateAt(0, 0).Name, editor.System.PostCabeceras[0].Height));
        }

        [Fact]
        public void Distribute_APostThatUsesATemplateIsNoSource()
        {
            var editor = new SelectiveHeaderBatchFixtures.Editor(SelectiveHeaderBatchFixtures.State(3));
            editor.State.LoadTemplates(new[] { new DrawingCabeceraTemplate { Id = "t", Name = "T", Cabecera = SelectiveHeaderBatchFixtures.Custom(200.0) } },
                new[] { new[] { "t", "t", "t", "t" } });
            editor.Recompute();
            Assert.NotNull(SelectiveCabeceraAuthority.UsableCustomAt(editor.System, 0, 1));

            var preparation = editor.Prepare(SelectiveHeaderBatchFixtures.Distribute(new SelectiveHeaderAddress(0, 1), 3));

            Assert.Equal(HeaderRejectionCode.SourceUnusable, SelectiveHeaderBatchFixtures.RejectedCode(preparation));
        }

        [Fact]
        public void TryingATemplateDoesNotLoseTheOwnCabecera_ItIsTakenBack()
        {
            var editor = Editor(SelectiveTemplateFixtures.Design());
            var own = editor.CabeceraSeed(0, 2);
            own.Horizontals[1].Quantity = 2;
            var write = editor.WriteCabecera(0, 2, own, null, true);
            Ok(editor, write.Edit);
            Assert.False(editor.TakesBackOwnCabecera(0, 2)); // it has it

            Ok(editor, editor.UseTemplate(Posts(1, 2), Template()));
            Assert.Equal((false, true), (editor.TakesBackOwnCabecera(0, 1), editor.TakesBackOwnCabecera(0, 2)));
            Ok(editor, editor.UseTemplate(Posts(2), null)); // and then the calculated one
            Ok(editor, editor.SetPalletDepth(48.0));
            Ok(editor, editor.MakeOwnCabecera(Posts(1, 2)));

            Assert.Equal(1, editor.System.PostCabeceras[1].Horizontals[1].Quantity); // this one had none: a copy of the template
            Assert.Equal(FixedHeight, editor.System.PostCabeceras[1].Height);
            Assert.Equal(2, editor.System.PostCabeceras[2].Horizontals[1].Quantity);
            Assert.Equal(42.0, editor.System.PostCabeceras[2].Depth); // with the depth its fondo has now

            Ok(editor, editor.ResetCabeceraAt(0, 2));
            Assert.True(editor.TakesBackOwnCabecera(0, 2));
            Assert.True(editor.LoadFrom(editor.Design, null, "A"), editor.LastError);
            Assert.False(editor.TakesBackOwnCabecera(0, 2)); // another opening
        }

        [Fact]
        public void ReleasingATemplateKeepsWhatThePostDraws_NotAnOldOwnCabecera()
        {
            var editor = Editor(SelectiveTemplateFixtures.Design());
            var own = editor.CabeceraSeed(0, 2);
            own.Horizontals[1].Quantity = 2;
            Ok(editor, editor.WriteCabecera(0, 2, own, null, true).Edit);
            Ok(editor, editor.UseTemplate(Posts(2), Template()));

            Ok(editor, editor.ReleaseTemplate("t1"));

            Assert.Equal(1, editor.System.PostCabeceras[2].Horizontals[1].Quantity);
            Assert.Equal(FixedHeight, editor.System.PostCabeceras[2].Height);
        }

        [Fact]
        public void AStructuralCabeceraWithAnotherPostThanTheRackDoesNotBecomeATemplate()
        {
            var editor = Editor(SelectiveTemplateFixtures.StructuralDesign(4.0));
            var own = editor.CabeceraSeed(0, 1);
            StructuralPostRule.PutPost(own, SelectiveTemplateFixtures.StructuralPost(3.0), SelectiveTemplateFixtures.Catalog);
            Ok(editor, editor.WriteCabecera(0, 1, own, null, true).Edit);

            var refused = editor.MakeTemplate(0, 1, "x", "Otra", out var template);

            Assert.True(refused.Refused);
            Assert.Null(template);
            Assert.Contains("el poste lo pone cada rack", refused.Error);
            Ok(editor, editor.MakeTemplate(0, 0, "x", "Otra", out _));
        }
    }
}
