using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-75: the railing post of a mezzanine. A post of the Selectivo can rise N in above its cabecera, the front post (of fondo 0)
    /// and/or the back post (of the last fondo). The cabecera keeps its height and recipe; the frontal shows the taller post, the
    /// lateral draws one more piece of the same post on top, and the BOM counts that post at its real length.
    /// </summary>
    public class SelectiveRailingPostTests
    {
        private const string PostId = TestCatalogIds.Profiles.Posts.Standard;
        private const string Beam = TestCatalogIds.Profiles.Beams.SelectiveThreeRivet;
        private const double Railing = 60.0;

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

        // Post 0: both posts rise; post 1: only the front one; post 2: only the back one; post 3: none.
        private static SelectivePalletDesign RailingDesign()
        {
            var design = Design();
            foreach (var value in new[] { Railing, Railing, 0.0, 0.0 }) design.PostFrontExtensions.Add(value);
            foreach (var value in new[] { Railing, 0.0, Railing, 0.0 }) design.PostBackExtensions.Add(value);
            return design;
        }

        private static SelectiveRackSystem Resolve(SelectivePalletDesign design) => new SelectiveGeometryResolver().Resolve(design, Catalog);

        [Fact]
        public void Resolver_PadsOnePerPost_AndAStructuralRackHasNone()
        {
            var design = Design();
            design.PostFrontExtensions.Add(Railing); // only post 0 named
            var system = Resolve(design);

            Assert.Equal(new[] { Railing, 0.0, 0.0, 0.0 }, system.PostFrontExtensions);
            Assert.Equal(new[] { 0.0, 0.0, 0.0, 0.0 }, system.PostBackExtensions);
            Assert.Equal(Railing, SelectivePostGeometry.PostExtensionAt(system, 0, back: false));
            Assert.Equal(0.0, SelectivePostGeometry.PostExtensionAt(system, 0, back: true));
            Assert.Equal(0.0, SelectivePostGeometry.PostExtensionAt(system, 9, back: false));
        }

        [Fact]
        public void Resolver_RailingDoesNotChangeTheCabecera()
        {
            var plain = Resolve(Design());
            var railing = Resolve(RailingDesign());

            Assert.Equal(plain.Bays.Select(b => b.Height), railing.Bays.Select(b => b.Height));
            Assert.Equal(plain.Bays.SelectMany(b => b.Levels).Select(l => l.Y), railing.Bays.SelectMany(b => b.Levels).Select(l => l.Y));
        }

        [Fact]
        public void Frontal_ThePostThatRisesIsTaller()
        {
            var catalog = Catalog;
            var plain = Posts(new SelectiveFrontalBuilder().Build(Resolve(Design()), catalog));
            var railing = Posts(new SelectiveFrontalBuilder().Build(Resolve(RailingDesign()), catalog));

            Assert.Equal(4, plain.Count);
            Assert.Equal(4, railing.Count);
            for (var i = 0; i < 4; i++)
            {
                var expected = plain[i] + (i < 3 ? Railing : 0.0); // posts 0-2 have a railing post on some side
                Assert.Equal(expected, railing[i], 4);
            }
        }

        private static System.Collections.Generic.List<double> Posts(System.Collections.Generic.IReadOnlyList<HeaderBlockInstance> instances)
            => instances.Where(i => i.Role == HeaderBlockRole.Post)
                .OrderBy(i => i.Insertion.X)
                .Select(i => i.DynamicParameters[SelectiveRackDefaults.LengthParam])
                .ToList();

        [Fact]
        public void Lateral_DrawsOnePiecePerRisingPost_OnTopOfItsCabecera()
        {
            var system = Resolve(RailingDesign());
            var cortes = new SelectiveLateralBuilder().Cortes(system, Catalog);
            Assert.Equal(4, cortes.Count);

            foreach (var corte in cortes)
            {
                var posts = corte.Largueros.Where(i => i.Role == HeaderBlockRole.Post).ToList();
                var height = corte.Cabecera.Height;
                var depth = corte.Cabecera.Depth;
                var front = posts.Where(p => !p.MirroredX).ToList();
                var back = posts.Where(p => p.MirroredX).ToList();

                Assert.Equal(corte.PostIndex <= 1 ? 1 : 0, front.Count);
                Assert.Equal(corte.PostIndex == 0 || corte.PostIndex == 2 ? 1 : 0, back.Count);
                foreach (var piece in front)
                {
                    Assert.Equal(0.0, piece.Insertion.X, 4);
                    Assert.Equal(height, piece.Insertion.Y, 4);
                    Assert.Equal(Railing, piece.DynamicParameters[SelectiveRackDefaults.LengthParam], 4);
                    Assert.Equal(PostId, piece.PieceId);
                    Assert.False(string.IsNullOrWhiteSpace(piece.BlockName));
                }

                foreach (var piece in back)
                {
                    Assert.Equal(depth, piece.Insertion.X, 4);
                    Assert.Equal(height, piece.Insertion.Y, 4);
                    Assert.Equal(Railing, piece.DynamicParameters[SelectiveRackDefaults.LengthParam], 4);
                }
            }
        }

        [Fact]
        public void Lateral_WithoutRailing_HasNoExtraPost()
        {
            var cortes = new SelectiveLateralBuilder().Cortes(Resolve(Design()), Catalog);

            Assert.All(cortes, c => Assert.DoesNotContain(c.Largueros, i => i.Role == HeaderBlockRole.Post));
        }

        [Fact]
        public void Bom_CountsTheRisingPostAtItsRealLength()
        {
            var catalog = Catalog;
            var plain = SelectiveBomBuilder.Build(Resolve(Design()), catalog);
            var railing = SelectiveBomBuilder.Build(Resolve(RailingDesign()), catalog);

            var plainFrames = plain.Components.Where(c => c.Category == BomBuilder.Cabecera).ToList();
            Assert.Single(plainFrames);
            Assert.Equal(4, plainFrames[0].Quantity);
            var height = plainFrames[0].Length;

            var frames = railing.Components.Where(c => c.Category == BomBuilder.Cabecera).ToList();
            Assert.Equal(4, frames.Sum(c => c.Quantity));
            Assert.Equal(3, frames.Count); // both sides (P1) · front only or back only (P2, P3: same pieces) · none (P4)
            Assert.All(frames, c => Assert.Equal(height, c.Length));

            double PostLength(BomComponent c, bool tall) => c.Pieces.Where(p => p.Category == BomBuilder.Post && (p.Length > height + 1) == tall).Sum(p => p.Quantity);
            var both = frames.Single(c => c.Description.Contains("en los dos postes"));
            Assert.Equal(1, both.Quantity);
            Assert.Equal(2, PostLength(both, tall: true));
            Assert.Contains(both.Pieces, p => p.Category == BomBuilder.Post && System.Math.Abs(p.Length - (height + Railing)) < 0.01);

            var one = frames.Single(c => c.Quantity == 2);
            Assert.Equal(1, PostLength(one, tall: true));
            Assert.Equal(1, PostLength(one, tall: false));

            var none = frames.Single(c => !c.Description.Contains("barandal"));
            Assert.Equal(1, none.Quantity);
            Assert.Equal(2, PostLength(none, tall: false));

            // Everything else of the cabecera is the same recipe.
            Assert.Equal(
                plainFrames[0].Pieces.Where(p => p.Category != BomBuilder.Post).Select(p => (p.Category, p.ProfileId, p.Length, p.Quantity)),
                both.Pieces.Where(p => p.Category != BomBuilder.Post).Select(p => (p.Category, p.ProfileId, p.Length, p.Quantity)));
        }

        [Fact]
        public void Document_RoundTripsTheRailing_AndWritesNothingWithout()
        {
            var store = new SelectivePalletDesignStore();
            var plainJson = store.Serialize(SelectivePalletDesignDocument.From(Design(), "id", "A"));
            Assert.DoesNotContain("PostFrontExtensions", plainJson);
            Assert.DoesNotContain("PostBackExtensions", plainJson);

            var json = store.Serialize(SelectivePalletDesignDocument.From(RailingDesign(), "id", "A"));
            var design = store.Deserialize(json).ToDomain();
            Assert.Equal(new[] { Railing, Railing, 0.0, 0.0 }, design.PostFrontExtensions);
            Assert.Equal(new[] { Railing, 0.0, Railing, 0.0 }, design.PostBackExtensions);
        }

        [Fact]
        public void DraftEditor_SetsAndClearsARailingPost()
        {
            var editor = new SelectiveDraftEditor(Catalog);
            editor.Recompose();

            var edit = editor.SetPostExtension(new[] { 0, 2 }, back: false, Railing);
            Assert.False(edit.Refused, edit.Error);
            Assert.Equal(Railing, editor.PostExtension(0, back: false));
            Assert.Null(editor.PostExtension(1, back: false));
            Assert.Equal(Railing, editor.PostExtension(2, back: false));
            Assert.Null(editor.PostExtension(0, back: true));

            Assert.True(editor.Recompose());
            Assert.Equal(Railing, editor.Design.PostFrontExtensions[0]);
            Assert.Equal(Railing, SelectivePostGeometry.PostExtensionAt(editor.System, 2, back: false));

            Assert.False(editor.SetPostExtension(new[] { 0 }, back: false, null).Refused);
            Assert.Null(editor.PostExtension(0, back: false));
        }

        [Fact]
        public void DraftEditor_RefusesANegativeOrMissingPost()
        {
            var editor = new SelectiveDraftEditor(Catalog);
            editor.Recompose();

            Assert.True(editor.SetPostExtension(new[] { 0 }, back: true, -1.0).Refused);
            Assert.True(editor.SetPostExtension(new[] { 99 }, back: true, Railing).Refused);
            Assert.True(editor.SetPostExtension(System.Array.Empty<int>(), back: true, Railing).Refused);
        }

        [Fact]
        public void DraftEditor_StructuralRackHasNoRailingPost()
        {
            var editor = new SelectiveDraftEditor(Catalog) { HeaderConstruction = FrameConstruction.StructuralBolted };

            var edit = editor.SetPostExtension(new[] { 0 }, back: false, Railing);

            Assert.True(edit.Refused);
            Assert.Equal(SelectiveDraftEditor.StructuralPostExtensionText, edit.Error);
        }

        private static SelectivePalletDesign DoubleDepth()
        {
            var design = RailingDesign();
            design.DepthCount = 2;
            var extra = new System.Collections.Generic.List<SelectiveBayDesign>();
            foreach (var bay in Design().Bays) extra.Add(bay);
            design.ExtraFondoBays.Add(extra);
            return design;
        }

        [Fact]
        public void DoubleDepth_FrontRailingOnFondo1_BackRailingOnTheLastFondo()
        {
            var catalog = Catalog;
            var system = Resolve(DoubleDepth());
            Assert.Equal(2, SelectiveDepthLayout.Count(system));

            var first = SelectiveDepthLayout.FondoSystemView(system, 0);
            var last = SelectiveDepthLayout.FondoSystemView(system, 1);
            Assert.Equal(Railing, SelectivePostGeometry.PostExtensionAt(first, 0, back: false));
            Assert.Equal(0.0, SelectivePostGeometry.PostExtensionAt(first, 0, back: true));
            Assert.Equal(0.0, SelectivePostGeometry.PostExtensionAt(last, 0, back: false));
            Assert.Equal(Railing, SelectivePostGeometry.PostExtensionAt(last, 0, back: true));

            // Lateral: the front piece at the front of fondo 1, the back piece behind the last fondo.
            var corte = new SelectiveLateralBuilder().Cortes(system, catalog).Single(c => c.PostIndex == 0);
            // (the second fondo's cabecera brings its own two posts, from the floor; the railing pieces start on top of the cabecera)
            var pieces = corte.Largueros.Where(i => i.Role == HeaderBlockRole.Post && i.Insertion.Y > 1.0).ToList();
            Assert.Equal(2, pieces.Count);
            Assert.All(pieces, p => Assert.Equal(Railing, p.DynamicParameters[SelectiveRackDefaults.LengthParam], 4));
            Assert.Equal(0.0, pieces.Single(p => !p.MirroredX).Insertion.X, 4);
            Assert.True(pieces.Single(p => p.MirroredX).Insertion.X > corte.Cabecera.Depth + 1.0);

            // BOM: 2 fondos x 4 posts; the front railing on fondo 1's frames, the back one on fondo 2's, never both on one.
            var frames = SelectiveBomBuilder.Build(system, catalog).Components.Where(c => c.Category == BomBuilder.Cabecera).ToList();
            Assert.Equal(8, frames.Sum(c => c.Quantity));
            // fondo 1 P1, P2 (front) and fondo 2 P1, P3 (back): one tall post each, the same frame turned.
            Assert.Equal(4, frames.Where(c => c.Description.Contains("en un poste")).Sum(c => c.Quantity));
            Assert.DoesNotContain(frames, c => c.Description.Contains("en los dos postes"));
        }

        [Fact]
        public void DraftEditor_TheRailingOfAPostTheFondoDoesNotReach_IsRefusedAndDropped()
        {
            // Fondo 1 has 3 frentes (4 posts), the last fondo 2 (3 posts): P4 has a front post but no back one.
            var design = RailingDesign();
            design.DepthCount = 2;
            var extra = new System.Collections.Generic.List<SelectiveBayDesign>();
            foreach (var bay in Design(2).Bays) extra.Add(bay);
            design.ExtraFondoBays.Add(extra);
            design.PostBackExtensions[3] = Railing; // an old file, or a fondo that shrank

            var editor = new SelectiveDraftEditor(Catalog);
            Assert.True(editor.LoadFrom(design, null, "A"), editor.LastError);

            Assert.True(editor.PostExtensionReaches(3, back: false));
            Assert.False(editor.PostExtensionReaches(3, back: true));
            Assert.Null(editor.PostExtension(3, back: true));
            var edit = editor.SetPostExtension(new[] { 3 }, back: true, Railing);
            Assert.True(edit.Refused);
            Assert.Contains("P4", edit.Error);
            Assert.False(editor.SetPostExtension(new[] { 3 }, back: false, Railing).Refused);
            Assert.False(editor.SetPostExtension(new[] { 3 }, back: true, null).Refused); // clearing is always allowed
        }

        [Fact]
        public void EditorState_ARailingAtAPostTheFrontsNoLongerReach_DoesNotComeBack()
        {
            var state = new SelectiveEditorState { DefaultBeamId = Beam };
            state.InitMatrix(3, 3);
            state.SyncPostCabeceras();
            state.PostFrontExtensions[3] = Railing;
            state.PostBackExtensions[3] = Railing;

            state.InitMatrix(2, 3);
            state.SyncPostCabeceras();
            state.InitMatrix(3, 3);
            state.SyncPostCabeceras();

            Assert.Equal(0.0, state.PostFrontExtensions[3]);
            Assert.Equal(0.0, state.PostBackExtensions[3]);
        }

        [Fact]
        public void EditorState_KeepsOneRailingPerPost_WhenFrontsChange()
        {
            var state = new SelectiveEditorState { DefaultBeamId = Beam };
            state.InitMatrix(3, 3);
            state.SyncPostCabeceras();
            Assert.Equal(4, state.PostFrontExtensions.Count);
            Assert.Equal(4, state.PostBackExtensions.Count);

            state.PostFrontExtensions[3] = Railing;
            state.InitMatrix(2, 3);
            state.SyncPostCabeceras();
            Assert.Equal(3, state.PostFrontExtensions.Count);
        }
    }
}
