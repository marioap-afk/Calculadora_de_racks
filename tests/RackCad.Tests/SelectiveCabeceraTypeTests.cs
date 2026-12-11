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
        public void Resolver_EveryPostWithoutItsOwnCustomTakesItsOwnCopyOfTheType()
        {
            var design = Typed();
            var own = Recipe(150.0);
            design.PostCabeceras.Add(null);
            design.PostCabeceras.Add(own); // P2 keeps its own custom

            var system = Resolve(design);

            Assert.Equal(4, system.PostCabeceras.Count);
            Assert.Same(own, system.PostCabeceras[1]);
            foreach (var i in new[] { 0, 2, 3 })
            {
                Assert.NotNull(system.PostCabeceras[i]);
                Assert.Equal(TypeHeight, system.PostCabeceras[i].Height);
                Assert.NotSame(design.CabeceraType.Cabecera, system.PostCabeceras[i]);
            }

            Assert.NotSame(system.PostCabeceras[0], system.PostCabeceras[2]); // each post its own copy: the depth is imposed on each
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
