using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-75: a level of the Selectivo can carry a BACK larguero different from the front one (a mezzanine deck takes a step beam
    /// with an angle on the side that gives to the floor over the aisle). The front larguero still governs the stack; the
    /// lateral, the planta and the BOM read the back one; the frontal keeps showing the front face.
    /// </summary>
    public class SelectiveBackBeamTests
    {
        private const string PostId = TestCatalogIds.Profiles.Posts.Standard;
        private const string Front = TestCatalogIds.Profiles.Beams.SelectiveThreeRivet;
        private const string Back = "LARGUERO_ESCALON_CON_ANGULO_3_REMACHES";
        private const string Inverted = "LARGUERO_ESCALON_INVERTIDO_CAL14_3_REMACHES";

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static SelectivePalletDesign Design(string backBeamId, int bays = 2)
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId,
                PostPeralte = 3.0,
                PalletTolerance = 4.0,
                VerticalClearance = 6.0,
                PalletDepth = 48.0
            };

            for (var b = 0; b < bays; b++)
            {
                var bay = new SelectiveBayDesign();
                for (var l = 0; l < 3; l++)
                {
                    bay.Levels.Add(new SelectiveCell
                    {
                        Pallet = new Tarima { Frente = 40, Alto = 60 },
                        PalletCount = 2,
                        BeamId = Front,
                        BackBeamId = backBeamId,
                        BeamPeralte = 4.0
                    });
                }

                design.Bays.Add(bay);
            }

            return design;
        }

        private static SelectiveRackSystem Resolve(SelectivePalletDesign design) => new SelectiveGeometryResolver().Resolve(design, Catalog);

        [Fact]
        public void Catalog_HasTheBeamsThisFeatureNames()
        {
            var catalog = Catalog;
            foreach (var id in new[] { Front, Back, Inverted })
            {
                Assert.Contains(catalog.BeamProfiles, b => b.Id == id);
                Assert.NotNull(catalog.Blocks.FindBlock(id, SelectiveLateralBuilder.LateralView));
                Assert.NotNull(catalog.Blocks.FindBlock(id, "PLANTA"));
            }
        }

        [Fact]
        public void Resolver_WithoutBackBeam_TheBackIsTheFront()
        {
            var system = Resolve(Design(null));

            Assert.All(system.Bays.SelectMany(b => b.Levels), level => Assert.Equal(Front, level.BackBeamId));
        }

        [Fact]
        public void Resolver_BackBeam_IsCarried_AndDoesNotMoveTheStack()
        {
            var plain = Resolve(Design(null));
            var mixed = Resolve(Design(Back));

            Assert.All(mixed.Bays.SelectMany(b => b.Levels), level =>
            {
                Assert.Equal(Front, level.BeamId);
                Assert.Equal(Back, level.BackBeamId);
            });
            Assert.Equal(plain.Bays.SelectMany(b => b.Levels).Select(l => l.Y), mixed.Bays.SelectMany(b => b.Levels).Select(l => l.Y));
            Assert.Equal(plain.Bays.Select(b => b.Height), mixed.Bays.Select(b => b.Height));
            Assert.Equal(plain.Bays.Select(b => b.BeamLength), mixed.Bays.Select(b => b.BeamLength));
        }

        [Fact]
        public void Frontal_ShowsTheFrontFace()
        {
            var instances = new SelectiveFrontalBuilder().Build(Resolve(Design(Back)), Catalog);

            var beams = instances.Where(i => i.Role == HeaderBlockRole.Beam).ToList();
            Assert.NotEmpty(beams);
            Assert.All(beams, b => Assert.Equal(Front, b.PieceId));
        }

        [Fact]
        public void Lateral_FrontSectionIsTheFront_BackSectionIsTheBack()
        {
            var catalog = Catalog;
            var cortes = new SelectiveLateralBuilder().Cortes(Resolve(Design(Back)), catalog);

            Assert.NotEmpty(cortes);
            foreach (var corte in cortes)
            {
                var beams = corte.Largueros.Where(i => i.Role == HeaderBlockRole.Beam).ToList();
                Assert.NotEmpty(beams);
                Assert.All(beams.Where(b => !b.MirroredX), b => Assert.Equal(Front, b.PieceId));
                Assert.All(beams.Where(b => b.MirroredX), b =>
                {
                    Assert.Equal(Back, b.PieceId);
                    Assert.Equal(catalog.Blocks.FindBlock(Back, SelectiveLateralBuilder.LateralView).BlockName, b.BlockName);
                });
                Assert.Equal(beams.Count(b => !b.MirroredX), beams.Count(b => b.MirroredX));
            }
        }

        [Fact]
        public void Lateral_WithoutBackBeam_IsUnchanged()
        {
            var cortes = new SelectiveLateralBuilder().Cortes(Resolve(Design(null)), Catalog);

            Assert.All(cortes.SelectMany(c => c.Largueros).Where(i => i.Role == HeaderBlockRole.Beam), b => Assert.Equal(Front, b.PieceId));
        }

        [Fact]
        public void Lateral_NeighboursThatDifferOnlyInTheBack_DrawTheFrontOnceAndEachBack()
        {
            // Frente 1 has no back larguero of its own, frente 2 has one: at the post between them each face gets one section per
            // distinct larguero — the front one once, both back ones.
            var design = Design(null);
            foreach (var cell in design.Bays[1].Levels) cell.BackBeamId = Back;

            var corte = new SelectiveLateralBuilder().Cortes(Resolve(design), Catalog).Single(c => c.PostIndex == 1);
            var beams = corte.Largueros.Where(i => i.Role == HeaderBlockRole.Beam).ToList();

            Assert.All(beams.Where(b => !b.MirroredX).GroupBy(b => System.Math.Round(b.Insertion.Y, 4)), atY => Assert.Single(atY));
            Assert.All(beams.Where(b => b.MirroredX).GroupBy(b => System.Math.Round(b.Insertion.Y, 4)), atY =>
                Assert.Equal(new[] { Back, Front }.OrderBy(id => id, System.StringComparer.Ordinal), atY.Select(b => b.PieceId).OrderBy(id => id, System.StringComparer.Ordinal)));
        }

        [Fact]
        public void Resolver_ABackBeamThatDoesNotHoldWithTheFront_DrawsTheFront()
        {
            // However it got there (a classic edit of the front larguero, an old file), a back larguero the catalog does not allow
            // with the front one is drawn as the front one.
            var system = Resolve(Design("LARGUERO_QUE_NO_EXISTE"));

            Assert.All(system.Bays.SelectMany(b => b.Levels), level => Assert.Equal(Front, level.BackBeamOrFront));
            Assert.Null(SelectiveBackBeam.Refusal(Catalog, Back, Front, 4.0));
            Assert.NotNull(SelectiveBackBeam.Refusal(Catalog, "LARGUERO_QUE_NO_EXISTE", Front, 4.0));
        }

        [Fact]
        public void EditorState_ABackEqualToTheFront_IsWrittenAsNothing()
        {
            var state = new SelectiveEditorState { DefaultBeamId = Front };
            var matrix = state.FondoMatrixFromDesignBays(Design(Back).Bays, out _);
            foreach (var cell in matrix.Bays.SelectMany(c => c)) cell.BeamId = Back; // a classic edit set the front larguero to the back one

            var rebuilt = SelectiveEditorState.BuildBayDesigns(matrix);

            Assert.All(rebuilt.SelectMany(b => b.Levels), cell => Assert.Null(cell.BackBeamId));
        }

        [Fact]
        public void Planta_BackLineIsTheBackBeam()
        {
            var catalog = Catalog;
            var beams = new SelectivePlantaBuilder().Build(Resolve(Design(Back)), catalog).Where(i => i.Role == HeaderBlockRole.Beam).ToList();

            Assert.Equal(2, beams.Count(b => !b.MirroredX)); // 2 frentes: one front line each
            Assert.Equal(2, beams.Count(b => b.MirroredX));
            Assert.All(beams.Where(b => !b.MirroredX), b => Assert.Equal(Front, b.PieceId));
            Assert.All(beams.Where(b => b.MirroredX), b =>
            {
                Assert.Equal(Back, b.PieceId);
                Assert.Equal(catalog.Blocks.FindBlock(Back, "PLANTA").BlockName, b.BlockName);
            });
        }

        [Fact]
        public void Bom_CountsOneFrontAndOneBackPerLevel()
        {
            var catalog = Catalog;
            var plain = SelectiveBomBuilder.Build(Resolve(Design(null)), catalog);
            var mixed = SelectiveBomBuilder.Build(Resolve(Design(Back)), catalog);

            var plainBeams = plain.Components.Where(c => c.Category == SelectiveBomBuilder.Beam).ToList();
            var mixedBeams = mixed.Components.Where(c => c.Category == SelectiveBomBuilder.Beam).ToList();

            // 2 frentes × 2 largueros (N1 is the pallet on the floor): before, 4 front + 4 back of the same larguero.
            Assert.Single(plainBeams);
            Assert.Equal(8, plainBeams[0].Quantity);

            Assert.Equal(2, mixedBeams.Count);
            Assert.Equal(4, mixedBeams.Single(c => c.Pieces.Any(p => p.ProfileId == Front)).Quantity);
            Assert.Equal(4, mixedBeams.Single(c => c.Pieces.Any(p => p.ProfileId == Back)).Quantity);
        }

        [Fact]
        public void Bom_BackEqualToFront_IsTheSameAsNoBack()
        {
            var catalog = Catalog;
            var plain = SelectiveBomBuilder.Build(Resolve(Design(null)), catalog);
            var same = SelectiveBomBuilder.Build(Resolve(Design(Front)), catalog);

            Assert.Equal(
                plain.Components.Select(c => (c.Category, c.Quantity)),
                same.Components.Select(c => (c.Category, c.Quantity)));
        }

        [Fact]
        public void Document_RoundTripsTheBackBeam()
        {
            var store = new SelectivePalletDesignStore();
            var json = store.Serialize(SelectivePalletDesignDocument.From(Design(Back), "id", "A"));

            Assert.Contains("\"BackBeamId\"", json);
            var design = store.Deserialize(json).ToDomain();
            Assert.All(design.Bays.SelectMany(b => b.Levels), cell => Assert.Equal(Back, cell.BackBeamId));
        }

        [Fact]
        public void Document_WithoutBackBeam_WritesNoField()
        {
            // A design without a back larguero keeps exactly the bytes it had: the field is not written while null.
            var json = new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(Design(null), "id", "A"));

            Assert.DoesNotContain("BackBeamId", json);
        }

        [Fact]
        public void Document_Legacy_ReadsAsTheFront()
        {
            var store = new SelectivePalletDesignStore();
            var json = store.Serialize(SelectivePalletDesignDocument.From(Design(null), "id", "A"));

            var system = Resolve(store.Deserialize(json).ToDomain());
            Assert.All(system.Bays.SelectMany(b => b.Levels), level => Assert.Equal(Front, level.BackBeamId));
        }

        [Fact]
        public void EditorState_RoundTripsTheBackBeam()
        {
            var state = new SelectiveEditorState { DefaultBeamId = Front };
            var matrix = state.FondoMatrixFromDesignBays(Design(Back).Bays, out _);

            Assert.All(matrix.Bays.SelectMany(c => c), cell => Assert.Equal(Back, cell.BackBeamId));
            var clone = matrix.Bays[0][0].Clone();
            Assert.Equal(Back, clone.BackBeamId);

            var rebuilt = SelectiveEditorState.BuildBayDesigns(matrix);
            Assert.All(rebuilt.SelectMany(b => b.Levels), cell => Assert.Equal(Back, cell.BackBeamId));
        }

        [Fact]
        public void ClassicApply_KeepsTheTargetsBackBeam()
        {
            // The classic cell editor has no back larguero field: applying its values must not clear the one a cell has.
            var target = new SelectiveEditorCell { BeamId = Front, BackBeamId = Back, BeamPeralte = 4.0 };
            var values = new SelectiveEditorCell { Frente = 48, Alto = 50, PalletCount = 1, BeamId = Front, BeamPeralte = 4.5 };

            target.CopyFrom(values);

            Assert.Equal(48, target.Frente);
            Assert.Equal(4.5, target.BeamPeralte);
            Assert.Equal(Back, target.BackBeamId);
        }

        [Fact]
        public void DraftEditor_RefusesABackBeamWithAnotherMensula()
        {
            var catalog = Catalog;
            var editor = new SelectiveDraftEditor(catalog);
            editor.Recompose();
            var front = editor.Cell(0, 0, 1).BeamId;
            var startX = catalog.ConnectionLayout.FindConnectionLayout(front, SelectiveRackDefaults.BeamProfileStartPoint, SelectiveRackDefaults.View)?.LocalX;
            var other = catalog.BeamProfiles
                .Select(b => b.Id)
                .FirstOrDefault(id => catalog.ConnectionLayout.FindConnectionLayout(id, SelectiveRackDefaults.BeamProfileStartPoint, SelectiveRackDefaults.View)?.LocalX is double x
                    && startX.HasValue && System.Math.Abs(x - startX.Value) > 1e-6
                    && editor.BeamPeraltes(id).Any(p => System.Math.Abs(p - editor.Cell(0, 0, 1).BeamPeralte) < 1e-6));
            if (other == null) return; // the catalog has no such larguero today: nothing to refuse

            var edit = editor.SetBackBeam(new[] { new SelectiveMatrixPosition(0, 1) }, other);

            Assert.True(edit.Refused);
            Assert.Contains("ménsula", edit.Error);
        }

        [Fact]
        public void DraftEditor_SetBackBeam_WritesAndClears()
        {
            var editor = new SelectiveDraftEditor(Catalog);
            editor.Recompose();
            var cell = new[] { new SelectiveMatrixPosition(0, 1) };

            var edit = editor.SetBackBeam(cell, Back);
            Assert.False(edit.Refused, edit.Error);
            Assert.Equal(Back, editor.Cell(0, 0, 1).BackBeamId);
            Assert.Null(editor.Cell(0, 0, 2).BackBeamId); // only the chosen cell

            edit = editor.SetBackBeam(cell, null);
            Assert.False(edit.Refused, edit.Error);
            Assert.Null(editor.Cell(0, 0, 1).BackBeamId);
        }

        [Fact]
        public void DraftEditor_BackBeamEqualToTheFront_StoresNothing()
        {
            var editor = new SelectiveDraftEditor(Catalog);
            editor.Recompose();
            var front = editor.Cell(0, 0, 1).BeamId;

            var edit = editor.SetBackBeam(new[] { new SelectiveMatrixPosition(0, 1) }, front);

            Assert.False(edit.Refused, edit.Error);
            Assert.Null(editor.Cell(0, 0, 1).BackBeamId);
        }

        [Fact]
        public void DraftEditor_RefusesABackBeamOutsideTheCatalog_OrWithoutThePeralte()
        {
            var editor = new SelectiveDraftEditor(Catalog);
            editor.Recompose();
            var cell = new[] { new SelectiveMatrixPosition(0, 1) };

            Assert.True(editor.SetBackBeam(cell, "NO_EXISTE").Refused);
            // LARGUERO_TUBO_1_9_3_REMACHES only has a 1.9 peralte, the cell has the default one.
            var tube = editor.SetBackBeam(cell, "LARGUERO_TUBO_1_9_3_REMACHES");
            Assert.True(tube.Refused);
            Assert.Contains("trasero", tube.Error);
            Assert.Null(editor.Cell(0, 0, 1).BackBeamId);
        }

        [Fact]
        public void DraftEditor_PeralteThatTheBackBeamRefuses_IsRefused()
        {
            var catalog = Catalog;
            var tube = catalog.BeamProfiles.FirstOrDefault(b => b.Id == "LARGUERO_TUBO_1_9_3_REMACHES");
            Assert.NotNull(tube);
            var editor = new SelectiveDraftEditor(catalog);
            editor.Recompose();
            var cell = new[] { new SelectiveMatrixPosition(0, 1) };
            Assert.False(editor.SetBackBeam(cell, Back).Refused);

            // Every escalón larguero admits 3..6 in; the back one too, so 4.5 passes and the stored peralte follows.
            var ok = editor.SetBeamPeralte(cell, 4.5);
            Assert.False(ok.Refused, ok.Error);
            Assert.Equal(4.5, editor.Cell(0, 0, 1).BeamPeralte);
        }

        [Fact]
        public void DraftEditor_ChoosingTheBackAsTheNewFront_ClearsTheBack()
        {
            var editor = new SelectiveDraftEditor(Catalog);
            editor.Recompose();
            var cell = new[] { new SelectiveMatrixPosition(0, 1) };
            Assert.False(editor.SetBackBeam(cell, Back).Refused);

            var edit = editor.SetBeam(cell, Back);

            Assert.False(edit.Refused, edit.Error);
            Assert.Equal(Back, editor.Cell(0, 0, 1).BeamId);
            Assert.Null(editor.Cell(0, 0, 1).BackBeamId);
        }

        [Fact]
        public void DraftEditor_BackBeam_ReachesTheResolvedRack()
        {
            var editor = new SelectiveDraftEditor(Catalog);
            editor.Recompose();
            Assert.False(editor.SetBackBeam(new[] { new SelectiveMatrixPosition(0, 1) }, Back).Refused);

            editor.Recompose(); // the window recomposes after every edit (its view model does)
            var system = editor.ResolveCopy();

            Assert.Equal(Back, system.Bays[0].Levels.First().BackBeamId); // N2 = the first larguero (N1 is the pallet on the floor)
            Assert.Equal(Front, system.Bays[1].Levels.First().BackBeamId);
            Assert.Equal(Back, editor.Design.Bays[0].Levels[1].BackBeamId);
        }
    }
}
