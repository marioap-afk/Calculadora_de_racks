using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 INV-24 (Proposal §5.1) — the rules of the header editor of the RackCad window for a STRUCTURAL BOLTED
    /// cabecera, on the draft (no WPF): the height is a written datum and no write recalculates it; every operation
    /// that moves or adds a horizontal is refused when a lattice plate would rise above the post or come closer than
    /// its own height to another; the minimum clear is the plate's height; changing the type regenerates from the
    /// template of the type with ITS pieces and keeps height and depth; «Comprobación» shows the reasons of the
    /// resolver. The reference frame is the one of the Proposal: 132 in, plates at 8, 52, 96, 110 and 126 in, plate
    /// of 5 in.
    /// </summary>
    public class StructuralCabeceraEditorTests
    {
        private const double PlateHeight = 5.0;

        private static readonly string Post = StructuralHeaderFixtures.Post;
        private static readonly string Angle = StructuralHeaderFixtures.Angle;
        private static readonly string PlateM = StructuralHeaderFixtures.PlateM;
        private static readonly string BasePlate = StructuralHeaderFixtures.WeldedBasePlate;

        private static RackCatalog Catalog => StructuralHeaderFixtures.Catalog;

        private static IReadOnlyList<StructuralHeaderTemplate> Templates => StructuralHeaderTemplateProvider.FromBaseDirectory().Load();

        private static RackFrameConfiguration Structural(double height = 132.0)
        {
            Assert.True(new RackFrameConfigurationFactory(Catalog).TryBuildStructural(Templates[0], height, 42.0, out var built, out var reason), reason);
            built.Name = "Cabecera 1";
            return built;
        }

        private static RackFrameConfiguration Formed()
            => new RackFrameConfigurationFactory(Catalog).Build(RackFrameTemplateCatalog.FindStandardOrDefault(), TestCatalogIds.Profiles.Posts.Standard, 132.0, 42.0);

        private static CabeceraDraftEditor Editor(
            RackFrameConfiguration opened = null, CabeceraDraftContext context = null, RackCatalog catalog = null,
            IReadOnlyList<StructuralHeaderTemplate> templates = null)
            => new CabeceraDraftEditor(opened ?? Structural(), catalog ?? Catalog, RackFrameTemplateCatalog.All,
                context ?? CabeceraDraftContext.Standalone, templates ?? Templates);

        [Theory]
        [InlineData(null)]
        [InlineData(PostSide.Left)]
        [InlineData(PostSide.Right)]
        public void SelectingTheFourInchChannelSetsTheAngleAndSizesOnlyTheMatchingBasePlate(PostSide? oneSide)
        {
            const string post = "POSTE_CPS_4_X_6.7_TROQUEL_REDONDO";
            const string angle = "CELOSIA_ANGULO_2_X_2_1_8";
            var editor = Editor();
            var before = Elevations(editor);

            var edit = oneSide.HasValue ? editor.SetSidePost(new[] { oneSide.Value }, post) : editor.SetPostProfile(post);
            Assert.True(edit.Applied);
            Assert.Equal(132.0, editor.Height);
            Assert.Equal(42.0, editor.Configuration.Depth);
            Assert.Equal(before, Elevations(editor));
            Assert.Equal(oneSide == PostSide.Right ? Post : post, editor.Side(PostSide.Left).PostCatalogId);
            Assert.Equal(oneSide == PostSide.Left ? Post : post, editor.Side(PostSide.Right).PostCatalogId);
            Assert.All(editor.Horizontals, item => Assert.Equal(angle, item.ProfileId));
            Assert.All(editor.Panels, item => Assert.Equal(angle, item.DiagonalProfileId));

            var configuration = editor.Snapshot();
            var result = LooseCabecera.Resolve(configuration, Catalog);
            Assert.True(result.IsResolved, string.Join(" | ", result.Reasons));
            var model = result.Model;
            var planta = model.Planta.Where(block => block.Role == HeaderBlockRole.BasePlate).ToList();
            Assert.Equal(2, planta.Count);
            for (var index = 0; index < planta.Count; index++)
            {
                var side = index == 0 ? PostSide.Left : PostSide.Right;
                if (oneSide.HasValue && oneSide.Value != side)
                    Assert.Empty(planta[index].DynamicParameters);
                else
                    Assert.Equal(new KeyValuePair<string, double>("PERALTE", 5.0), Assert.Single(planta[index].DynamicParameters));
            }
            Assert.All(model.Lateral.Where(block => block.Role == HeaderBlockRole.BasePlate), block => Assert.Empty(block.DynamicParameters));

            Assert.True(editor.SetHeight(144.0).Applied);
            Assert.Equal(oneSide == PostSide.Right ? Post : post, editor.Side(PostSide.Left).PostCatalogId);
            Assert.Equal(oneSide == PostSide.Left ? Post : post, editor.Side(PostSide.Right).PostCatalogId);
            Assert.All(editor.Horizontals, item => Assert.Equal(angle, item.ProfileId));
            Assert.All(editor.Panels, item => Assert.Equal(angle, item.DiagonalProfileId));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ReturningToThreeInchPostsRestoresTheTemplateBracing(bool sideBySide)
        {
            var editor = Editor();
            var before = Elevations(editor);

            Assert.True(editor.SetPostProfile(StructuralHeaderFixtures.FourInchPost).Applied);
            if (sideBySide)
            {
                Assert.True(editor.SetSidePost(new[] { PostSide.Left }, Post).Applied);
                Assert.All(editor.Horizontals, item => Assert.Equal(StructuralHeaderFixtures.TwoInchAngle, item.ProfileId));
                Assert.All(editor.Panels, item => Assert.Equal(StructuralHeaderFixtures.TwoInchAngle, item.DiagonalProfileId));
                Assert.True(editor.SetSidePost(new[] { PostSide.Right }, Post).Applied);
            }
            else
            {
                Assert.True(editor.SetPostProfile(Post).Applied);
            }

            Assert.Equal(132.0, editor.Height);
            Assert.Equal(before, Elevations(editor));
            Assert.Equal(Post, editor.Side(PostSide.Left).PostCatalogId);
            Assert.Equal(Post, editor.Side(PostSide.Right).PostCatalogId);
            Assert.All(editor.Horizontals, item => Assert.Equal(Templates[0].HorizontalProfile, item.ProfileId));
            Assert.All(editor.Panels, item => Assert.Equal(Templates[0].DiagonalProfile, item.DiagonalProfileId));

            var result = LooseCabecera.Resolve(editor.Snapshot(), Catalog);
            Assert.True(result.IsResolved, string.Join(" | ", result.Reasons));
            var members = result.Model.Lateral
                .Where(block => block.Role == HeaderBlockRole.Horizontal || block.Role == HeaderBlockRole.Diagonal);
            Assert.Contains(members, block => block.Role == HeaderBlockRole.Horizontal);
            Assert.Contains(members, block => block.Role == HeaderBlockRole.Diagonal);
            Assert.All(members, block => Assert.Equal(Angle, block.PieceId));
        }

        private static double[] Elevations(CabeceraDraftEditor editor) => editor.Horizontals.Select(h => h.Elevation).ToArray();

        private static RackCatalog WithoutRow(string piece, string point, string view)
        {
            var source = Catalog;
            return new RackCatalog
            {
                PostProfiles = source.PostProfiles,
                TrussProfiles = source.TrussProfiles,
                BasePlates = source.BasePlates,
                StructuralPostProfiles = source.StructuralPostProfiles,
                StructuralTrussProfiles = source.StructuralTrussProfiles,
                StructuralBasePlates = source.StructuralBasePlates,
                LatticePlates = source.LatticePlates,
                ConnectionPoints = source.ConnectionPoints,
                ConnectionLayout = source.ConnectionLayout
                    .Where(row => !(row.PieceId == piece && row.ConnectionPointId == point && row.View == view)).ToList(),
                Views = source.Views,
                Blocks = source.Blocks.ToList(),
                Defaults = source.Defaults
            };
        }

        // ---- The height is a written datum ----------------------------------------------------------------------

        [Fact]
        public void OpeningAStructuralCabeceraDoesNotRecalculateItsHeight()
        {
            // The formed rule would say 126 + 4 = 130: the top horizontal plus the remate.
            var editor = Editor();

            Assert.True(editor.IsStructural);
            Assert.Equal(132.0, editor.Height);
            Assert.Equal(132.0, editor.Configuration.Height);
            Assert.Equal(132.0, editor.GeneratedHeight);
            Assert.Equal(new[] { 8.0, 52.0, 96.0, 110.0, 126.0 }, Elevations(editor));
            Assert.False(editor.IsDirty);
            Assert.Empty(editor.Changes());
        }

        [Fact]
        public void NoWriteThatMovesAddsOrRemovesAHorizontalChangesTheHeight()
        {
            var editor = Editor();

            Assert.True(editor.SetElevation(4, 127.0).Applied);              // flush with the top: 127 + 5 = 132
            Assert.True(editor.ShiftHorizontals(new[] { 3 }, 2.0).Applied);  // 110 → 112
            Assert.True(editor.SetPanelClear(new[] { 0 }, 42.0).Applied);    // everything above comes down 2 in
            Assert.Equal(new[] { 8.0, 50.0, 94.0, 110.0, 125.0 }, Elevations(editor));
            Assert.True(editor.SplitPanel(0).Applied);                       // a horizontal at 29
            Assert.True(editor.DeleteHorizontals(new[] { 1 }).Applied);      // and out again
            Assert.True(editor.CombineWithAbove(0).Applied);                 // the one at 50 goes
            Assert.True(editor.DeleteHorizontals(new[] { 3 }).Applied);      // the top one goes
            Assert.Equal(new[] { 8.0, 94.0, 110.0 }, Elevations(editor));
            Assert.True(editor.AddPanelOnTop(10.0).Applied);                 // 120: its plate ends at 125
            Assert.True(editor.DuplicateAbove(0).Applied);                   // 8 + 44 = 52
            Assert.Equal(new[] { 8.0, 52.0, 94.0, 110.0, 120.0 }, Elevations(editor));

            Assert.Equal(132.0, editor.Height);
            Assert.Equal(132.0, editor.Configuration.Height);
            Assert.Equal(132.0, editor.Snapshot().Height);
        }

        [Fact]
        public void TheHeightSurvivesDiscardAndTheWrittenBaseline()
        {
            var editor = Editor();
            Assert.True(editor.SetElevation(3, 112.0).Applied);
            Assert.True(editor.IsDirty);

            editor.Discard();

            Assert.False(editor.IsDirty);
            Assert.True(editor.IsStructural);
            Assert.Equal(132.0, editor.Height);
            Assert.Equal(new[] { 8.0, 52.0, 96.0, 110.0, 126.0 }, Elevations(editor));
            Assert.Empty(editor.Changes());

            Assert.True(editor.SetElevation(3, 112.0).Applied);
            var sent = new RackFrameProjectStore().Serialize(editor.Snapshot());
            editor.MarkWritten(sent);
            Assert.False(editor.IsDirty);
            Assert.Equal(132.0, new RackFrameProjectStore().DeserializeLoose(editor.BaselineJson).Height);
        }

        [Theory]
        [InlineData(120.0, new[] { 8.0, 52.0, 96.0, 114.0 })]
        [InlineData(100.0, new[] { 8.0, 52.0, 72.0, 94.0 })]
        [InlineData(104.0, new[] { 8.0, 52.0, 96.0 })]
        public void WritingAnotherHeightRegeneratesFromTheTemplateWithTheRuleOfTheStructural(double height, double[] expected)
        {
            var editor = Editor();

            var result = editor.SetHeight(height);

            Assert.True(result.Applied, result.Error);
            Assert.Equal(height, editor.Height);
            Assert.Equal(height, editor.GeneratedHeight);
            Assert.Equal(expected, Elevations(editor));
            Assert.True(editor.IsStructural);
            Assert.Equal(Post, editor.Configuration.LeftPost.PostCatalogId);
            Assert.Equal("Cabecera 1", editor.Configuration.Name);
            Assert.Empty(editor.Changes());
        }

        [Fact]
        public void AHeightWhereNotEvenTheFirstPlateFitsIsRefusedWithItsReason()
        {
            var editor = Editor();

            var result = editor.SetHeight(10.0);

            Assert.False(result.Applied);
            Assert.Contains("primera placa", result.Error);
            Assert.Equal(132.0, editor.Height);
        }

        // ---- Operations that would leave a plate above the top --------------------------------------------------

        private static CabeceraEdit Run(CabeceraDraftEditor editor, string operation)
        {
            switch (operation)
            {
                case "Elevación arriba": return editor.SetElevation(4, 128.0);                    // 128 + 5 > 132
                case "Desplazar arriba": return editor.ShiftHorizontals(new[] { 4 }, 2.0);        // 126 → 128
                case "Claro arriba": return editor.SetPanelClear(new[] { 0 }, 46.0);              // the top goes to 128
                case "Agregar panel arriba": return editor.AddPanelOnTop(PlateHeight);            // 131: 131 + 5 > 132
                case "Duplicar arriba": return editor.DuplicateAbove(3);                          // 110 + 44 = 154
                case "Elevación encima": return editor.SetElevation(3, 122.0);                    // 4 in under H5
                case "Desplazar encima": return editor.ShiftHorizontals(new[] { 3 }, 12.0);       // 110 → 122
                case "Claro encima": return editor.SetPanelClear(new[] { 3 }, 4.0);               // under the plate's height
                case "Agregar panel encima": return editor.AddPanelOnTop(4.0);
                case "Duplicar encima":
                    // H1 + 44 = 52; with H2 at 56.5 the copy would sit 4.5 in under it.
                    Assert.True(editor.SetElevation(1, 56.5).Applied);
                    return editor.DuplicateAbove(0);
                case "Dividir encima":
                    // A panel of 9 in: each half would be shorter than the plate.
                    Assert.True(editor.SetElevation(3, 105.0).Applied);
                    return editor.SplitPanel(2);
                default: throw new ArgumentOutOfRangeException(nameof(operation));
            }
        }

        [Theory]
        [InlineData("Elevación arriba")]
        [InlineData("Desplazar arriba")]
        [InlineData("Claro arriba")]
        [InlineData("Agregar panel arriba")]
        [InlineData("Duplicar arriba")]
        public void AnOperationThatLeavesAPlateAboveTheTopIsRefusedAndChangesNothing(string operation)
        {
            var editor = Editor();
            var before = editor.Json;

            var result = Run(editor, operation);

            Assert.False(result.Applied, operation + " se aplicó.");
            Assert.Contains("tope", result.Error);
            Assert.Equal(before, editor.Json);
            Assert.Equal(132.0, editor.Height);
        }

        [Theory]
        [InlineData("Elevación encima")]
        [InlineData("Desplazar encima")]
        [InlineData("Claro encima")]
        [InlineData("Agregar panel encima")]
        [InlineData("Duplicar encima")]
        [InlineData("Dividir encima")]
        public void AnOperationThatLeavesTwoPlatesCloserThanAPlateHeightIsRefusedAndChangesNothing(string operation)
        {
            var editor = Editor();
            string before = null;
            CabeceraEdit result;
            if (operation == "Duplicar encima" || operation == "Dividir encima")
            {
                // The preparation is a valid write; what is measured is the frame right before the refused operation.
                result = RunCapturing(editor, operation, out before);
            }
            else
            {
                before = editor.Json;
                result = Run(editor, operation);
            }

            Assert.False(result.Applied, operation + " se aplicó.");
            Assert.Contains("5 in", result.Error);
            Assert.Equal(before, editor.Json);
            Assert.Equal(132.0, editor.Height);
        }

        private static CabeceraEdit RunCapturing(CabeceraDraftEditor editor, string operation, out string before)
        {
            if (operation == "Duplicar encima")
            {
                Assert.True(editor.SetElevation(1, 56.5).Applied);
                before = editor.Json;
                return editor.DuplicateAbove(0);
            }

            Assert.True(editor.SetElevation(3, 105.0).Applied);
            before = editor.Json;
            return editor.SplitPanel(2);
        }

        [Fact]
        public void TheMinimumClearIsTheHeightOfTheLatticePlateAndExactlyThatMuchIsAccepted()
        {
            var structural = Editor();
            var formed = Editor(Formed());

            Assert.Equal(PlateHeight, structural.MinimumPanelClear);
            Assert.Equal(CabeceraDraftEditor.MinimumClear, formed.MinimumPanelClear);

            // Exactly one plate height between two plates is accepted; half an inch less is not.
            Assert.True(structural.SetPanelClear(new[] { 3 }, PlateHeight).Applied);   // 126 → 115
            Assert.True(structural.SetElevation(2, 105.0).Applied);                    // 5 in under the one at 110
            Assert.Equal(new[] { 8.0, 52.0, 105.0, 110.0, 115.0 }, Elevations(structural));
            Assert.False(structural.SetElevation(2, 105.5).Applied);
            Assert.Equal(new[] { 8.0, 52.0, 105.0, 110.0, 115.0 }, Elevations(structural));
        }

        [Fact]
        public void AFrameThatAlreadyBreaksTheRuleCanStillBeRepairedOneProblemAtATime()
        {
            // A document can bring plates on top of each other (it does not resolve). The editor refuses a write that
            // ADDS a problem, not one that leaves the frame with the problems it already had.
            var opened = Structural();
            opened.Horizontals[1].Elevation = 10.0;  // 2 in over H1
            opened.Horizontals[3].Elevation = 123.0; // 3 in under H5
            var editor = Editor(opened);
            Assert.NotNull(editor.OutputBlockedReason);

            Assert.True(editor.SetElevation(3, 110.0).Applied);
            Assert.NotNull(editor.OutputBlockedReason);
            Assert.True(editor.SetElevation(1, 52.0).Applied);

            Assert.Null(editor.OutputBlockedReason);
            Assert.Equal(new[] { 8.0, 52.0, 96.0, 110.0, 126.0 }, Elevations(editor));
        }

        // ---- The type of cabecera -------------------------------------------------------------------------------

        [Fact]
        public void ChangingTheTypeToStructuralRegeneratesFromItsTemplateWithItsOwnPieces()
        {
            var formed = Formed();
            formed.Name = string.Empty;
            var editor = Editor(formed);
            Assert.False(editor.IsStructural);
            Assert.True(editor.CanChangeConstruction);

            // It says first what is lost: the pieces are replaced, always.
            var losses = editor.RegenerationLossesForConstruction(FrameConstruction.StructuralBolted);
            Assert.Contains(losses, loss => loss.Text.Contains("perfil estructural predeterminado") && loss.Text.Contains(Templates[0].Name));

            var result = editor.SetConstruction(FrameConstruction.StructuralBolted);

            Assert.True(result.Applied, result.Error);
            var frame = editor.Configuration;
            Assert.Equal(FrameConstruction.StructuralBolted, frame.Construction);
            Assert.Equal(132.0, editor.Height);
            Assert.Equal(132.0, frame.Height);
            Assert.Equal(42.0, frame.Depth);
            Assert.Equal(new[] { 8.0, 52.0, 96.0, 110.0, 126.0 }, Elevations(editor));
            foreach (var post in new[] { frame.LeftPost, frame.RightPost })
            {
                Assert.Equal(Post, post.PostCatalogId);
                Assert.Equal(PlateM, post.LatticePlateCatalogId);
            }

            Assert.Equal(BasePlate, frame.LeftBasePlate.PlateCatalogId);
            Assert.Equal(BasePlate, frame.RightBasePlate.PlateCatalogId);
            Assert.All(frame.Horizontals, horizontal => Assert.Equal(Angle, horizontal.ProfileId));
            Assert.All(frame.BracingPanels, panel => Assert.Equal(Angle, panel.DiagonalProfileId));
            Assert.Equal(8.0, frame.CelosiaStartElevation);
            // The name stays as it was: blank, so the insertion gives it «Cabecera N» like a formed one.
            Assert.Equal(string.Empty, frame.Name);
            Assert.Equal(Templates[0].Id, editor.TemplateId);
            Assert.Equal(Templates[0].Name, editor.TemplateName);
            Assert.Empty(editor.Changes());
            Assert.Null(editor.OutputBlockedReason);
            Assert.True(LooseCabecera.Resolve(editor.Snapshot(), Catalog).IsResolved);
        }

        [Fact]
        public void ChangingTheTypeBackToFormedRegeneratesWithThePiecesOfTheFormedTemplate()
        {
            var editor = Editor();
            var catalog = Catalog;
            var expected = new RackFrameConfigurationFactory(catalog).Build(RackFrameTemplateCatalog.FindStandardOrDefault(), null, 132.0, 42.0);

            Assert.NotEmpty(editor.RegenerationLossesForConstruction(FrameConstruction.Formed));
            var result = editor.SetConstruction(FrameConstruction.Formed);

            Assert.True(result.Applied, result.Error);
            var frame = editor.Configuration;
            Assert.Equal(FrameConstruction.Formed, frame.Construction);
            Assert.Null(frame.CelosiaStartElevation);
            Assert.Null(frame.LeftPost.LatticePlateCatalogId);
            Assert.Null(frame.RightPost.LatticePlateCatalogId);
            Assert.Equal(132.0, editor.Height);
            Assert.Equal(42.0, frame.Depth);
            // Its pieces are those of the formed template: none of the previous (structural) ones is reused.
            Assert.Equal(expected.LeftPost.PostCatalogId, frame.LeftPost.PostCatalogId);
            Assert.Equal(expected.LeftBasePlate.PlateCatalogId, frame.LeftBasePlate.PlateCatalogId);
            Assert.Equal(expected.Horizontals.Select(h => h.ProfileId), frame.Horizontals.Select(h => h.ProfileId));
            Assert.Equal(expected.Horizontals.Select(h => h.Elevation), frame.Horizontals.Select(h => h.Elevation));
            Assert.Equal(expected.BracingPanels.Select(p => p.StartConnectionPointId), frame.BracingPanels.Select(p => p.StartConnectionPointId));
            Assert.DoesNotContain(catalog.StructuralPostProfiles, post => post.Id == frame.LeftPost.PostCatalogId);
            Assert.Equal("Cabecera 1", frame.Name);
            Assert.Equal(CabeceraDraftEditor.MinimumClear, editor.MinimumPanelClear);
        }

        [Fact]
        public void TheSameTypeChangesNothingAndAskNothing()
        {
            var editor = Editor();
            var before = editor.Json;

            Assert.Empty(editor.RegenerationLossesForConstruction(FrameConstruction.StructuralBolted));
            Assert.True(editor.SetConstruction(FrameConstruction.StructuralBolted).Applied);
            Assert.Equal(before, editor.Json);
        }

        [Fact]
        public void WithoutAStructuralTemplateTheTypeIsRefusedWithItsReason()
        {
            var editor = Editor(Formed(), templates: new List<StructuralHeaderTemplate>());
            var before = editor.Json;

            var result = editor.SetConstruction(FrameConstruction.StructuralBolted);

            Assert.False(result.Applied);
            Assert.Contains("plantilla", result.Error);
            Assert.Equal(before, editor.Json);
        }

        [Fact]
        public void InsideARackTheTypeDoesNotExistAndTheCabeceraIsOfTheTypeOfTheRack()
        {
            // I-72 A-8: a rack has ONE cabecera type, so the type is of the rack and never a field of the cabecera of a post.
            var inFormed = new CabeceraDraftContext(true, LockedDepth: 42.0, DepthOrigin: "El fondo del rack.");
            var editor = Editor(Formed(), inFormed);

            Assert.False(editor.CanChangeConstruction);
            Assert.False(editor.SetConstruction(FrameConstruction.StructuralBolted).Applied);
            Assert.Equal(FrameConstruction.Formed, editor.Configuration.Construction);
            var refused = Assert.Throws<InvalidOperationException>(() => Editor(Structural(), inFormed));
            Assert.Contains("del tipo de su rack", refused.Message);

            var inStructural = new CabeceraDraftContext(true, LockedDepth: 42.0, DepthOrigin: "El fondo del rack.",
                RackConstruction: FrameConstruction.StructuralBolted);
            var structural = Editor(Structural(), inStructural);

            Assert.False(structural.CanChangeConstruction);
            Assert.False(structural.SetConstruction(FrameConstruction.Formed).Applied);
            Assert.Equal(FrameConstruction.StructuralBolted, structural.Configuration.Construction);
            Assert.Throws<InvalidOperationException>(() => Editor(Formed(), inStructural));
        }

        [Fact]
        public void AnotherStructuralTemplateRegeneratesWithItsOwnStartAndKeepsEachPost()
        {
            var other = new StructuralHeaderTemplate
            {
                Id = "EST-OTRA",
                Name = "Estructural de prueba",
                DefaultHeight = 132.0,
                DefaultDepth = 42.0,
                BasePlate = BasePlate,
                LatticePlate = PlateM,
                HorizontalProfile = Angle,
                DiagonalProfile = Angle,
                CelosiaStartElevation = 10.0,
                DefaultArrangement = BracingPattern.NoBracing
            };
            var editor = Editor(templates: new[] { Templates[0], other });
            Assert.True(editor.SetSidePost(new[] { PostSide.Right }, StructuralHeaderFixtures.FourInchPost).Applied);

            var result = editor.SetTemplate("EST-OTRA");

            Assert.True(result.Applied, result.Error);
            Assert.Equal("EST-OTRA", editor.TemplateId);
            Assert.Equal("Estructural de prueba", editor.TemplateName);
            Assert.Equal(Post, editor.Side(PostSide.Left).PostCatalogId);
            Assert.Equal(StructuralHeaderFixtures.FourInchPost, editor.Side(PostSide.Right).PostCatalogId);
            Assert.Equal(42.0, editor.Configuration.Depth);
            Assert.All(editor.Horizontals, horizontal => Assert.Equal(StructuralHeaderFixtures.TwoInchAngle, horizontal.ProfileId));
            Assert.Equal(new[] { 10.0, 54.0, 98.0, 112.0, 126.0 }, Elevations(editor));
            Assert.All(editor.Panels, panel => Assert.Equal(BracingPattern.NoBracing, panel.Arrangement));
            Assert.Equal(132.0, editor.Height);
        }

        // ---- «Inicio de la celosía», in inches ------------------------------------------------------------------

        [Fact]
        public void TheStartOfTheCelosiaIsInInchesAndRegeneratesTheElevations()
        {
            var editor = Editor();

            var result = editor.SetCelosiaStartElevation(10.0);

            Assert.True(result.Applied, result.Error);
            Assert.Equal(10.0, editor.Configuration.CelosiaStartElevation);
            Assert.Equal(new[] { 10.0, 54.0, 98.0, 112.0, 126.0 }, Elevations(editor));
            Assert.Equal(132.0, editor.Height);
            // The standard follows the start that was written: nothing is «changed» against it.
            Assert.Empty(editor.Changes());
        }

        [Fact]
        public void AStartWhereTheFirstPlateDoesNotFitIsRefused()
        {
            var editor = Editor();
            var before = editor.Json;

            var result = editor.SetCelosiaStartElevation(130.0);

            Assert.False(result.Applied);
            Assert.Contains("primera placa", result.Error);
            Assert.Equal(before, editor.Json);
        }

        // ---- «Lado» ---------------------------------------------------------------------------------------------

        [Fact]
        public void LadoIsWrittenOnPanelsAndHorizontalsAndIsAChangeAgainstTheStandard()
        {
            var editor = Editor();
            Assert.All(editor.Horizontals, horizontal => Assert.Equal(FrameSide.Front, horizontal.MountingFace));
            Assert.All(editor.Panels, panel => Assert.Equal(FrameSide.Back, panel.MountingFace));

            Assert.True(editor.SetHorizontalFace(new[] { 0, 1 }, FrameSide.Both).Applied);
            Assert.True(editor.SetPanelFace(new[] { 0 }, FrameSide.Front).Applied);

            Assert.Equal(FrameSide.Both, editor.Horizontals[0].MountingFace);
            Assert.Equal(FrameSide.Both, editor.Horizontals[1].MountingFace);
            Assert.Equal(FrameSide.Front, editor.Panels[0].MountingFace);
            Assert.True(editor.HorizontalDiffers(0));
            Assert.True(editor.PanelDiffers(0));
            Assert.False(editor.PanelDiffers(1));
            var changes = editor.Changes().Select(change => change.Line).ToList();
            Assert.Contains("H1: lado A → ambos lados", changes);
            Assert.Contains("P1: lado B → lado A", changes);

            Assert.True(editor.Restore(new[] { CabeceraChangeCategory.Horizontals, CabeceraChangeCategory.Panels }).Applied);
            Assert.Empty(editor.Changes());
        }

        [Fact]
        public void LadoIsNotWrittenOnAFormedCabecera()
        {
            var editor = Editor(Formed());
            var before = editor.Json;

            Assert.False(editor.SetHorizontalFace(new[] { 0 }, FrameSide.Both).Applied);
            Assert.False(editor.SetPanelFace(new[] { 0 }, FrameSide.Back).Applied);
            Assert.False(editor.SetSideLatticePlate(new[] { PostSide.Left }, PlateM).Applied);
            Assert.False(editor.SetCelosiaStartElevation(10.0).Applied);
            Assert.Equal(before, editor.Json);
        }

        // ---- What the structural does not support is refused at the write ---------------------------------------

        public static IEnumerable<object[]> UnsupportedWrites()
        {
            yield return new object[] { "cantidad 2" };
            yield return new object[] { "diagonal doble" };
            yield return new object[] { "celosía en X" };
            yield return new object[] { "celosía en K" };
            yield return new object[] { "personalizado" };
            yield return new object[] { "punto de inicio" };
            yield return new object[] { "punto de fin" };
            yield return new object[] { "inicio en troqueles" };
            yield return new object[] { "separación abajo" };
            yield return new object[] { "separación arriba" };
            yield return new object[] { "peralte del poste" };
            yield return new object[] { "peralte de la placa" };
            yield return new object[] { "poste formado" };
            yield return new object[] { "poste formado de un lado" };
            yield return new object[] { "refuerzo formado" };
            yield return new object[] { "celosía formada en la diagonal" };
            yield return new object[] { "celosía formada en la horizontal" };
            yield return new object[] { "placa base formada" };
            yield return new object[] { "placa de celosía desconocida" };
        }

        [Theory]
        [MemberData(nameof(UnsupportedWrites))]
        public void AWriteTheStructuralDoesNotSupportIsRefusedAndChangesNothing(string write)
        {
            var catalog = Catalog;
            var formedPost = catalog.PostProfiles.First().Id;
            var formedTruss = catalog.TrussProfiles.First().Id;
            var formedPlate = catalog.BasePlates.First().Id;
            var editor = Editor();
            var before = editor.Json;
            var both = new[] { PostSide.Left, PostSide.Right };

            CabeceraEdit result;
            switch (write)
            {
                case "cantidad 2": result = editor.SetHorizontalQuantity(new[] { 0 }, 2); break;
                case "diagonal doble": result = editor.SetPanelArrangement(new[] { 0 }, BracingPattern.DoubleDiagonal); break;
                case "celosía en X": result = editor.SetPanelArrangement(new[] { 0 }, BracingPattern.XBracing); break;
                case "celosía en K": result = editor.SetPanelArrangement(new[] { 0 }, BracingPattern.KBracing); break;
                case "personalizado": result = editor.SetPanelArrangement(new[] { 0 }, BracingPattern.Custom); break;
                case "punto de inicio": result = editor.SetPanelStartPoint(new[] { 0 }, "TROQUEL"); break;
                case "punto de fin": result = editor.SetPanelEndPoint(new[] { 0 }, "TROQUEL"); break;
                case "inicio en troqueles": result = editor.SetCelosiaStart(3); break;
                case "separación abajo": result = editor.SetDiagonalStartOffset(2); break;
                case "separación arriba": result = editor.SetDiagonalEndOffset(2); break;
                case "peralte del poste": result = editor.SetPostPeralte(4.0); break;
                case "peralte de la placa": result = editor.SetSidePlatePeralte(both, 4.0); break;
                case "poste formado": result = editor.SetPostProfile(formedPost); break;
                case "poste formado de un lado": result = editor.SetSidePost(new[] { PostSide.Left }, formedPost); break;
                case "refuerzo formado": result = editor.SetSideReinforcementType(both, formedPost); break;
                case "celosía formada en la diagonal": result = editor.SetPanelProfile(new[] { 0 }, formedTruss); break;
                case "celosía formada en la horizontal": result = editor.SetHorizontalProfile(new[] { 0 }, formedTruss); break;
                case "placa base formada": result = editor.SetSidePlate(both, formedPlate); break;
                case "placa de celosía desconocida": result = editor.SetSideLatticePlate(both, "PLACA_QUE_NO_EXISTE"); break;
                default: throw new ArgumentOutOfRangeException(nameof(write));
            }

            Assert.False(result.Applied, write + " se aplicó.");
            Assert.False(string.IsNullOrWhiteSpace(result.Error));
            Assert.Equal(before, editor.Json);
            Assert.Null(editor.OutputBlockedReason);
        }

        [Fact]
        public void WhatTheStructuralSupportsIsWritten()
        {
            var editor = Editor();
            var both = new[] { PostSide.Left, PostSide.Right };

            Assert.True(editor.SetPanelArrangement(new[] { 2 }, BracingPattern.SingleDiagonal).Applied);
            Assert.True(editor.SetPanelArrangement(new[] { 0 }, BracingPattern.NoBracing).Applied);
            Assert.True(editor.SetPanelDirection(new[] { 1 }, DiagonalDirection.UpRight).Applied);
            Assert.True(editor.SetHorizontalQuantity(new[] { 0 }, 1).Applied);
            Assert.True(editor.SetPostProfile(Post).Applied);
            Assert.True(editor.SetPanelProfile(new[] { 1 }, Angle).Applied);
            Assert.True(editor.SetHorizontalProfile(new[] { 1 }, Angle).Applied);
            Assert.True(editor.SetSidePlate(both, BasePlate).Applied);
            Assert.True(editor.SetSideLatticePlate(both, PlateM).Applied);
            Assert.True(editor.SetSideReinforced(new[] { PostSide.Left }, true).Applied);
            Assert.True(editor.SetSideReinforcementType(new[] { PostSide.Left }, Post).Applied);
            Assert.True(editor.SetSideReinforcementHeight(new[] { PostSide.Left }, 60.0).Applied);
            Assert.True(editor.SetHorizontalNotes(new[] { 0 }, "revisar").Applied);
            Assert.True(editor.SetDepth(48.0).Applied);

            Assert.Equal(BracingPattern.NoBracing, editor.Panels[0].Arrangement);
            Assert.Equal(Post, editor.Side(PostSide.Left).ReinforcementCatalogId);
            Assert.Equal(48.0, editor.Configuration.Depth);
            Assert.Equal(132.0, editor.Height);
            Assert.Null(editor.OutputBlockedReason);
        }

        // ---- «Comprobación» -------------------------------------------------------------------------------------

        [Fact]
        public void ComprobacionIsEmptyForACabeceraThatResolvesAndHasNoneOfTheTroquelNoticesOfTheFormed()
        {
            var editor = Editor();

            // The formed rule would ask for the lower horizontal on the start troquel (0 in) and it is at 8 in.
            Assert.Empty(editor.Notices());
            Assert.Null(editor.OutputBlockedReason);
        }

        [Fact]
        public void ComprobacionShowsTheReasonsOfTheResolverAndTheyBlockTheOutput()
        {
            var catalog = WithoutRow(Post, StructuralCabeceraIds.WebEndPoint, StructuralCabeceraResolver.LateralView);
            var editor = Editor(catalog: catalog);
            var reasons = LooseCabecera.Resolve(editor.Snapshot(), catalog).Reasons;
            Assert.NotEmpty(reasons);

            Assert.Equal(reasons, editor.Notices());
            Assert.Equal(LooseCabecera.Reason(reasons), editor.OutputBlockedReason);
            Assert.Contains("FIN_ALMA", editor.OutputBlockedReason);
        }

        [Fact]
        public void APlateStraddlingTheEndOfTheReinforcementIsSaidInComprobacionWithTheWordsOfTheOwner()
        {
            var editor = Editor();
            Assert.True(editor.SetSideReinforced(new[] { PostSide.Left }, true).Applied);
            Assert.True(editor.SetSideReinforcementHeight(new[] { PostSide.Left }, 54.0).Applied); // the plate at 52 ends at 57

            Assert.Contains(editor.Notices(), notice => notice.Contains(StructuralCabeceraResolver.StraddlingPlateAdvice));
            Assert.Contains(StructuralCabeceraResolver.StraddlingPlateAdvice, editor.OutputBlockedReason);
        }

        // ---- The formed cabecera is the one of before -----------------------------------------------------------

        [Fact]
        public void AFormedCabeceraKeepsItsRules()
        {
            var editor = Editor(Formed());
            var top = editor.TopElevation;

            Assert.False(editor.IsStructural);
            Assert.Equal(top + RackFrameConfigurationFactory.PostTopRemate, editor.Height);
            Assert.Null(editor.OutputBlockedReason);
            Assert.Equal(RackFrameTemplateCatalog.FindStandardOrDefault().Name, editor.TemplateName);

            // The height follows the top horizontal, and 4 in is still the minimum clear.
            Assert.True(editor.SetElevation(editor.HorizontalCount - 1, top + 6.0).Applied);
            Assert.Equal(top + 6.0 + RackFrameConfigurationFactory.PostTopRemate, editor.Height);
            Assert.True(editor.AddPanelOnTop(4.0).Applied);
            Assert.False(editor.AddPanelOnTop(3.9).Applied);
            Assert.True(editor.SetHorizontalQuantity(new[] { 0 }, 2).Applied);
            Assert.True(editor.SetPanelArrangement(new[] { 0 }, BracingPattern.XBracing).Applied);
        }
    }
}
