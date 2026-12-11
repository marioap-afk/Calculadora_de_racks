using System;
using System.Linq;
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
    /// I-75: the «cabecera tipo» of a Selectivo. One named cabecera that every post without its own custom cabecera uses, in every fondo:
    /// the resolver puts a copy of it where the calculated one would be, so the drawing and the BOM read it as they read a custom cabecera;
    /// changing the type changes every post that follows it. The name links the racks of a drawing (RACKCABECERATIPO, AutoCAD side).
    /// </summary>
    public class SelectiveCabeceraTypeTests
    {
        private const string PostId = TestCatalogIds.Profiles.Posts.Standard;
        private const string Beam = TestCatalogIds.Profiles.Beams.SelectiveThreeRivet;
        private const double TypeHeight = 200.0;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static SelectivePalletDesign Design(int bays = 3)
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId,
                PostPeralte = 3.0,
                PalletTolerance = 4.0,
                VerticalClearance = 6.0,
                PalletDepth = 42.0
            };

            for (var b = 0; b < bays; b++)
            {
                var bay = new SelectiveBayDesign();
                for (var l = 0; l < 3; l++)
                {
                    bay.Levels.Add(new SelectiveCell { Pallet = new Tarima { Frente = 40, Alto = 60 }, PalletCount = 2, BeamId = Beam, BeamPeralte = 4.0 });
                }

                design.Bays.Add(bay);
            }

            return design;
        }

        private static RackFrameConfiguration Recipe(double height = TypeHeight)
            => new RackFrameConfigurationFactory(Catalog).Build(RackFrameTemplateCatalog.FindStandardOrDefault(), PostId, height, 36.0);

        private static SelectivePalletDesign Typed(string name = "Mezzanine")
        {
            var design = Design();
            design.CabeceraType = new SelectiveCabeceraType { Name = name, Cabecera = Recipe() };
            return design;
        }

        private static SelectiveRackSystem Resolve(SelectivePalletDesign design) => new SelectiveGeometryResolver().Resolve(design, Catalog);

        [Fact]
        public void Resolver_EveryPostWithoutItsOwnCustomTakesTheTypeWithTheDepthAndPeralteOfItsPlace()
        {
            var design = Typed();
            var own = Recipe(150.0);
            design.PostCabeceras.Add(null);
            design.PostCabeceras.Add(own); // P2 keeps its own custom
            foreach (var peralte in new[] { 0.0, 0.0, 0.0, 4.0 }) design.PostPeraltes.Add(peralte); // P4 has its own peralte

            var system = Resolve(design);

            Assert.Equal(4, system.PostCabeceras.Count);
            Assert.Same(own, system.PostCabeceras[1]);
            foreach (var i in new[] { 0, 2, 3 })
            {
                var copy = system.PostCabeceras[i];
                Assert.NotNull(copy);
                Assert.Equal(TypeHeight, copy.Height);
                Assert.NotSame(design.CabeceraType.Cabecera, copy);
                Assert.Equal(SelectiveDepthLayout.CabeceraDepthOfFondo(system, 0), copy.Depth, 6);
                Assert.Equal(SelectivePostGeometry.PostPeralteAt(system, i), copy.PostPeralte, 6);
            }

            // The posts of the same place share ONE copy (the planta draws them as one group); another peralte is another copy.
            Assert.Same(system.PostCabeceras[0], system.PostCabeceras[2]);
            Assert.NotSame(system.PostCabeceras[0], system.PostCabeceras[3]);
            Assert.Equal(4.0, system.PostCabeceras[3].PostPeralte, 6);
        }

        [Fact]
        public void Resolver_AFondoOfAnotherDepthTakesTheTypeWithItsDepth()
        {
            var design = Typed();
            design.DepthCount = 2;
            design.ExtraFondoDepths.Add(54.0);
            var extra = new System.Collections.Generic.List<SelectiveBayDesign>();
            foreach (var bay in Design().Bays) extra.Add(bay);
            design.ExtraFondoBays.Add(extra);

            var system = Resolve(design);

            var first = system.PostCabeceras[0];
            var second = system.ExtraFondoPostCabeceras[0][0];
            Assert.Equal(SelectiveDepthLayout.CabeceraDepthOfFondo(system, 0), first.Depth, 6);
            Assert.Equal(SelectiveDepthLayout.CabeceraDepthOfFondo(system, 1), second.Depth, 6);
            Assert.NotEqual(first.Depth, second.Depth, 6);
            Assert.NotSame(first, second);
        }

        [Fact]
        public void Planta_ThePostsThatFollowTheTypeAreOneGroup_OwnCustomsAreNeverShared()
        {
            var catalog = Catalog;
            var typed = new SelectivePlantaBuilder().BuildPlan(Resolve(Typed()), catalog);
            var frames = typed.Headers.Where(h => h.Placements.Count > 0).ToList();
            Assert.Single(frames);
            Assert.Equal(4, frames[0].Placements.Count);

            var owned = Design();
            for (var i = 0; i < 4; i++) owned.PostCabeceras.Add(Recipe()); // four identical own customs: four groups, as before
            var own = new SelectivePlantaBuilder().BuildPlan(Resolve(owned), catalog);
            Assert.Equal(4, own.Headers.Count(h => h.Placements.Count > 0));
        }

        [Fact]
        public void Resolver_WithoutTypeNothingChanges()
        {
            var system = Resolve(Design());

            Assert.All(system.PostCabeceras, cabecera => Assert.Null(cabecera));
        }

        [Fact]
        public void Resolver_ATypeOfAnotherConstructionBlocksTheRack()
        {
            var design = Typed();
            design.CabeceraType.Cabecera.Construction = FrameConstruction.StructuralBolted;

            var error = Assert.Throws<RackOutputBlockedException>(() => Resolve(design));

            Assert.Contains("cabecera tipo «Mezzanine»", error.Message);
        }

        [Fact]
        public void DoubleDepth_TheOtherFondoTakesTheTypeToo()
        {
            var design = Typed();
            design.DepthCount = 2;
            var extra = new System.Collections.Generic.List<SelectiveBayDesign>();
            foreach (var bay in Design().Bays) extra.Add(bay);
            design.ExtraFondoBays.Add(extra);

            var system = Resolve(design);

            Assert.Single(system.ExtraFondoPostCabeceras);
            Assert.Equal(4, system.ExtraFondoPostCabeceras[0].Count);
            Assert.All(system.ExtraFondoPostCabeceras[0], cabecera => Assert.Equal(TypeHeight, cabecera.Height));
        }

        [Fact]
        public void Drawing_TheCortesAndTheFrontalUseTheTypeHeight()
        {
            var catalog = Catalog;
            var system = Resolve(Typed());

            var cortes = new SelectiveLateralBuilder().Cortes(system, catalog);
            Assert.Equal(4, cortes.Count);
            Assert.All(cortes, corte => Assert.Equal(TypeHeight, corte.Cabecera.Height));

            var posts = new SelectiveFrontalBuilder().Build(system, catalog).Where(i => i.Role == HeaderBlockRole.Post).ToList();
            Assert.Equal(4, posts.Count);
            Assert.All(posts, post => Assert.Equal(TypeHeight, post.DynamicParameters[SelectiveRackDefaults.LengthParam], 4));
        }

        [Fact]
        public void Drawing_TheRailingRisesOnTopOfTheType()
        {
            var design = Typed();
            design.PostFrontExtensions.Add(60.0);

            var corte = new SelectiveLateralBuilder().Cortes(Resolve(design), Catalog).Single(c => c.PostIndex == 0);
            var railing = corte.Largueros.Single(i => i.Role == HeaderBlockRole.Post);

            Assert.Equal(TypeHeight, railing.Insertion.Y, 4);
        }

        [Fact]
        public void Bom_QuotesEveryPostWithTheType()
        {
            var bom = SelectiveBomBuilder.Build(Resolve(Typed()), Catalog);

            var frames = bom.Components.Where(c => c.Category == BomBuilder.Cabecera).ToList();
            Assert.Equal(4, frames.Sum(c => c.Quantity));
            Assert.All(frames, frame => Assert.Equal(TypeHeight, frame.Length));
        }

        [Fact]
        public void Document_RoundTripsTheType_AndWritesNothingWithout()
        {
            var store = new SelectivePalletDesignStore();
            Assert.DoesNotContain("CabeceraType", store.Serialize(SelectivePalletDesignDocument.From(Design(), "id", "A")));

            var json = store.Serialize(SelectivePalletDesignDocument.From(Typed(), "id", "A"));
            var design = store.Deserialize(json).ToDomain();

            Assert.Equal("Mezzanine", design.CabeceraType.Name);
            Assert.Equal(TypeHeight, design.CabeceraType.Cabecera.Height);
        }

        [Fact]
        public void Document_TheCarrierKeepsTheType()
        {
            var store = new SelectivePalletDesignStore();
            var saved = store.Deserialize(store.Serialize(SelectivePalletDesignDocument.From(Design(), "id", "A")));

            var next = saved.WithDesign(Typed("Otro"));

            Assert.Equal("Otro", next.CabeceraType.Name);
        }

        [Fact]
        public void EditorState_CarriesItsOwnCopyOfTheType()
        {
            var design = Typed();
            var copy = SelectiveEditorState.CopyOf(design.CabeceraType);

            Assert.Equal("Mezzanine", copy.Name);
            Assert.NotSame(design.CabeceraType.Cabecera, copy.Cabecera);
            Assert.Null(SelectiveEditorState.CopyOf(null));
            Assert.Null(SelectiveEditorState.CopyOf(new SelectiveCabeceraType { Name = "x" }));
        }

        private static SelectiveDraftEditor Editor()
        {
            var editor = new SelectiveDraftEditor(Catalog);
            Assert.True(editor.Recompose(), editor.LastError);
            return editor;
        }

        [Fact]
        public void DraftEditor_MakesTheTypeFromACalculatedPost()
        {
            var editor = Editor();
            var height = editor.CabeceraHeightAt(0, 1);

            var edit = editor.MakeCabeceraType(0, 1, "  Tipo A ");

            Assert.False(edit.Refused, edit.Error);
            Assert.Equal("Tipo A", editor.CabeceraTypeName);
            Assert.Equal(height, editor.CabeceraTypeHeight);
            Assert.True(editor.FollowsCabeceraType(0, 0));
            Assert.False(editor.HasCustomCabecera(0, 1));
            Assert.True(editor.Recompose(), editor.LastError);
            Assert.Equal("Tipo A", editor.Design.CabeceraType.Name);
            Assert.All(editor.System.PostCabeceras.Take(editor.FrontCount(0) + 1), cabecera => Assert.NotNull(cabecera));
        }

        [Fact]
        public void DraftEditor_TheCopiesOfThePostStopCarryingTheirOwnAndFollowTheType()
        {
            var editor = Editor();
            var seed = editor.CabeceraSeed(0, 1);
            var write = editor.WriteCabecera(0, 1, seed, new[] { new SelectiveHeaderAddress(0, 2) }, force: true);
            Assert.False(write.Edit.Refused, write.Edit.Error);
            Assert.True(editor.Recompose(), editor.LastError);
            Assert.True(editor.HasCustomCabecera(0, 1));
            Assert.True(editor.HasCustomCabecera(0, 2));

            Assert.False(editor.MakeCabeceraType(0, 1, "Tipo A").Refused);

            Assert.False(editor.HasCustomCabecera(0, 1));
            Assert.False(editor.HasCustomCabecera(0, 2));
            Assert.True(editor.FollowsCabeceraType(0, 2));
        }

        [Fact]
        public void DraftEditor_EditingTheTypeChangesEveryPostThatFollowsIt()
        {
            var editor = Editor();
            Assert.False(editor.MakeCabeceraType(0, 0, "Tipo A").Refused);
            var taller = editor.CabeceraTypeSeed();
            taller.Height += 24.0;

            Assert.False(editor.SetCabeceraType(editor.CabeceraTypeName, taller).Refused);
            Assert.True(editor.Recompose(), editor.LastError);

            Assert.All(editor.System.PostCabeceras.Take(editor.FrontCount(0) + 1), cabecera => Assert.Equal(taller.Height, cabecera.Height));
        }

        [Fact]
        public void DraftEditor_RefusesWithoutNameOrOfAnotherConstruction()
        {
            var editor = Editor();

            Assert.True(editor.MakeCabeceraType(0, 0, " ").Refused);
            var structural = Recipe();
            structural.Construction = FrameConstruction.StructuralBolted;
            var edit = editor.SetCabeceraType("X", structural);
            Assert.True(edit.Refused);
            Assert.Contains("un solo tipo de cabecera", edit.Error);
            Assert.True(editor.SetCabeceraType("X", null).Refused);
            Assert.True(editor.RenameCabeceraType("Y").Refused); // there is no type yet
            Assert.True(editor.ClearCabeceraType().Refused);
        }

        [Fact]
        public void DraftEditor_RenamesAndClears()
        {
            var editor = Editor();
            Assert.False(editor.MakeCabeceraType(0, 0, "Tipo A").Refused);

            Assert.False(editor.RenameCabeceraType("Tipo B").Refused);
            Assert.Equal("Tipo B", editor.CabeceraTypeName);
            Assert.Contains("Tipo B", editor.CabeceraTypeSummary());

            Assert.False(editor.ClearCabeceraType().Refused);
            Assert.False(editor.HasCabeceraType);
            Assert.Equal("Sin cabecera tipo", editor.CabeceraTypeSummary());
            Assert.True(editor.Recompose(), editor.LastError);
            Assert.Null(editor.Design.CabeceraType);
        }

        [Fact]
        public void DraftEditor_RefusesATypeBelowTheTopLoadLevelOfAPostThatFollowsIt()
        {
            var editor = Editor();
            Assert.False(editor.MakeCabeceraType(0, 0, "Tipo A").Refused);
            var low = editor.CabeceraTypeSeed();
            low.Height = 20.0;

            var edit = editor.SetCabeceraType("Tipo A", low);

            Assert.True(edit.Refused);
            Assert.Contains("por debajo del nivel de carga superior", edit.Error);
            Assert.Contains("P1", edit.Error);
            Assert.NotEqual(20.0, editor.CabeceraTypeHeight); // nothing was written
        }

        [Fact]
        public void DraftEditor_APostWithItsOwnTallerCabeceraDoesNotHoldTheTypeBack()
        {
            var editor = Editor();
            var tall = editor.CabeceraSeed(0, 0);
            var targets = Enumerable.Range(1, editor.FrontCount(0)).Select(p => new SelectiveHeaderAddress(0, p)).ToList();
            Assert.False(editor.WriteCabecera(0, 0, tall, targets, force: true).Edit.Refused);
            Assert.True(editor.Recompose(), editor.LastError);
            var low = editor.CabeceraSeed(0, 0);
            low.Height = 20.0;

            // Every post has its own cabecera: none follows the type, so none is below it.
            Assert.Empty(editor.CabeceraTypeHeightFindings(low));
        }

        [Fact]
        public void DraftEditor_EditingAPostThatFollowsTheTypeStartsFromTheType()
        {
            var editor = Editor();
            Assert.False(editor.MakeCabeceraType(0, 0, "Tipo A").Refused);
            var taller = editor.CabeceraTypeSeed();
            taller.Height += 24.0;
            Assert.False(editor.SetCabeceraType("Tipo A", taller).Refused);
            Assert.True(editor.Recompose(), editor.LastError);

            var seed = editor.CabeceraSeed(0, 1);

            Assert.Equal(taller.Height, seed.Height);
            Assert.True(CabeceraSameRecipe(taller, seed));
        }

        private static bool CabeceraSameRecipe(RackFrameConfiguration first, RackFrameConfiguration second)
            => SelectiveDraftEditor.SameCabeceraRecipe(first, second);

        [Fact]
        public void DraftEditor_ApplyingTheTypeUnchangedOnAPostKeepsItFollowingTheType()
        {
            var editor = Editor();
            Assert.False(editor.MakeCabeceraType(0, 0, "Tipo A").Refused);
            Assert.True(editor.Recompose(), editor.LastError);

            var write = editor.WriteCabecera(0, 1, editor.CabeceraSeed(0, 1), null, force: true);

            Assert.False(write.Edit.Refused, write.Edit.Error);
            Assert.False(editor.HasCustomCabecera(0, 1));
            Assert.True(editor.FollowsCabeceraType(0, 1));
        }

        [Fact]
        public void DraftEditor_MakingTheTypeFromAPostThatFollowsItKeepsTheType()
        {
            var editor = Editor();
            Assert.False(editor.MakeCabeceraType(0, 0, "Tipo A").Refused);
            var taller = editor.CabeceraTypeSeed();
            taller.Height += 24.0;
            Assert.False(editor.SetCabeceraType("Tipo A", taller).Refused);
            Assert.True(editor.Recompose(), editor.LastError);

            Assert.False(editor.MakeCabeceraType(0, 1, "Tipo A").Refused);

            Assert.Equal(taller.Height, editor.CabeceraTypeHeight);
        }

        [Fact]
        public void Distribute_APostThatFollowsTheTypeIsNoSource()
        {
            var editor = new SelectiveHeaderBatchFixtures.Editor(SelectiveHeaderBatchFixtures.State(3));
            editor.State.CabeceraType = new SelectiveCabeceraType { Name = "T", Cabecera = SelectiveHeaderBatchFixtures.Custom(200.0) };
            editor.Recompute();
            Assert.NotNull(SelectiveCabeceraAuthority.UsableCustomAt(editor.System, 0, 1)); // it resolves to the type

            var preparation = editor.Prepare(SelectiveHeaderBatchFixtures.Distribute(new SelectiveHeaderAddress(0, 1), 3));

            Assert.Equal(HeaderRejectionCode.SourceUnusable, SelectiveHeaderBatchFixtures.RejectedCode(preparation));
        }

        [Fact]
        public void DraftEditor_LoadsTheTypeOfTheDesign()
        {
            var editor = new SelectiveDraftEditor(Catalog);
            Assert.True(editor.LoadFrom(Typed(), null, "A"), editor.LastError);

            Assert.Equal("Mezzanine", editor.CabeceraTypeName);
            Assert.Equal(TypeHeight, editor.CabeceraTypeHeight);
            Assert.Equal("Mezzanine", editor.Design.CabeceraType.Name);
        }
    }
}
