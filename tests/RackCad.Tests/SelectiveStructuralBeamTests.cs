using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ComputedParameters;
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
    /// I-72 A-7 — the larguero of a Selectivo of structural bolted cabeceras (decisions §20 and the scope of A-6):
    /// the default is the one of troquel redondo, it applies to the levels that name none, and a larguero that was
    /// chosen is validated, never replaced.
    /// <para>
    /// I-72 A-8 — a rack has ONE cabecera type, so the rule is of the whole rack: there is no front with one
    /// structural end and one formed end, and the cabecera of a post is of the type of its rack.
    /// </para>
    /// </summary>
    public class SelectiveStructuralBeamTests
    {
        private const string PostId = TestCatalogIds.Profiles.Posts.Standard;
        private const string ThreeRivet = TestCatalogIds.Profiles.Beams.SelectiveThreeRivet;
        private const string Infinite = "LARGUERO_ESCALON_INFINITO";
        private const string Round = "LARGUERO_ESCALON_TROQUEL_REDONDO";

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static SelectiveBayDesign Bay(string beamId, int levels = 2)
        {
            var bay = new SelectiveBayDesign { FloorBeam = true };
            for (var level = 0; level < levels; level++)
            {
                bay.Levels.Add(new SelectiveCell
                {
                    Pallet = new Tarima { Frente = 40.0, Alto = 45.0 }, PalletCount = 2, BeamId = beamId, BeamPeralte = 4.0
                });
            }

            return bay;
        }

        private static SelectivePalletDesign Design(FrameConstruction construction, params string[] beamOfEachFront)
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = 1,
                HeaderConstruction = construction
            };
            foreach (var beam in beamOfEachFront) design.Bays.Add(Bay(beam));
            return design;
        }

        private static string Json(SelectivePalletDesign design)
            => new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(design, "i72", "Prueba"));

        private static IEnumerable<string> BeamsOf(SelectiveDraftEditor editor, int front)
            => Enumerable.Range(0, editor.LevelCount(0, front)).Select(level => editor.Cell(0, front, level).BeamId);

        // ---- the rule in the resolver, the drawing, the BOM and the gate ------------------------------------------

        [Fact]
        public void TheCatalogSaysWhichLargueroBoltsToAStructuralPost()
        {
            var catalog = Catalog;

            Assert.Equal(Round, SelectiveStructuralBeams.DefaultBeamId);
            Assert.True(SelectiveStructuralBeams.Connects(catalog, Round));
            Assert.False(SelectiveStructuralBeams.Connects(catalog, ThreeRivet));
            Assert.False(SelectiveStructuralBeams.Connects(catalog, Infinite));
            Assert.False(SelectiveStructuralBeams.Connects(catalog, "NO_ESTA_EN_EL_CATALOGO"));
            Assert.False(SelectiveStructuralBeams.Connects(catalog, null));
        }

        [Fact]
        public void AChosenLargueroThatDoesNotConnectIsKeptAndStopsTheOutputWithItsReason()
        {
            var catalog = Catalog;
            var design = Design(FrameConstruction.StructuralBolted, Round, ThreeRivet);

            var system = new SelectiveGeometryResolver().Resolve(design, catalog);

            // Not replaced: the level still names what was chosen.
            Assert.All(system.Bays[0].Levels, level => Assert.Equal(Round, level.BeamId));
            Assert.All(system.Bays[1].Levels, level => Assert.Equal(ThreeRivet, level.BeamId));

            var reason = SelectiveStructuralBeams.BlockReason(system, catalog);
            Assert.StartsWith("Frente 2: el larguero", reason);
            Assert.Contains("no conecta con el poste estructural", reason);
            Assert.Contains("Elige un larguero de troquel redondo", reason);

            Assert.Equal(reason, Assert.Throws<RackOutputBlockedException>(() => SelectiveBomBuilder.Build(system, catalog)).Message);
            Assert.Equal(reason, Assert.Throws<RackOutputBlockedException>(() => new SelectiveFrontalBuilder().Build(system, catalog)).Message);

            var decision = RackOutputVerdict.Evaluate(RackEmbedDocument.KindSelective, Json(design), RackCatalogInput.Loaded(catalog));
            Assert.Equal(RackOutputVerdictKind.Deny, decision.Kind);
            Assert.Equal(reason, decision.DenyReason);
        }

        [Fact]
        public void TheReasonNamesTheFondoWhenTheRackHasSeveral()
        {
            var catalog = Catalog;
            var design = Design(FrameConstruction.StructuralBolted, Round);
            design.DepthCount = 2;
            design.SeparatorLengths.Add(8.0);
            design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { Bay(Infinite) });

            var system = new SelectiveGeometryResolver().Resolve(design, catalog);

            Assert.StartsWith("Fondo 2, frente 1: el larguero", SelectiveStructuralBeams.BlockReason(system, catalog));
        }

        [Fact]
        public void ALevelThatNamesNoLargueroTakesTheDefaultOnlyInAStructuralRack()
        {
            var catalog = Catalog;

            var structural = new SelectiveGeometryResolver().Resolve(Design(FrameConstruction.StructuralBolted, null, null), catalog);
            Assert.All(structural.Bays.SelectMany(bay => bay.Levels), level => Assert.Equal(Round, level.BeamId));

            var formed = new SelectiveGeometryResolver().Resolve(Design(FrameConstruction.Formed, null, null), catalog);
            Assert.All(formed.Bays.SelectMany(bay => bay.Levels), level => Assert.True(string.IsNullOrWhiteSpace(level.BeamId)));
        }

        [Fact]
        public void EveryFrontOfAStructuralRackIsValidated()
        {
            var catalog = Catalog;
            var design = Design(FrameConstruction.StructuralBolted, Round, Round, ThreeRivet);

            var system = new SelectiveGeometryResolver().Resolve(design, catalog);
            Assert.StartsWith("Frente 3: el larguero", SelectiveStructuralBeams.BlockReason(system, catalog));

            foreach (var level in design.Bays[2].Levels) level.BeamId = Round;

            system = new SelectiveGeometryResolver().Resolve(design, catalog);
            Assert.Null(SelectiveStructuralBeams.BlockReason(system, catalog));
            Assert.NotEmpty(SelectiveBomBuilder.Build(system, catalog).Components);
        }

        [Fact]
        public void AFormedRackIsNotAskedAnything()
        {
            var catalog = Catalog;
            var design = Design(FrameConstruction.Formed, ThreeRivet, Infinite, Round);

            var system = new SelectiveGeometryResolver().Resolve(design, catalog);

            Assert.Null(SelectiveStructuralBeams.BlockReason(system, catalog));
            Assert.Equal(new[] { ThreeRivet, Infinite, Round }, system.Bays.Select(bay => bay.Levels[0].BeamId));
            Assert.NotEmpty(new SelectiveFrontalBuilder().Build(system, catalog));
        }

        // ---- the proposal of the editor ----------------------------------------------------------------------------

        private static SelectiveDraftEditor StructuralDraft(RackCatalog catalog, out string formedDefault)
        {
            var editor = SelectiveDraftEditor.CreateNew(catalog);
            formedDefault = editor.Cell(0, 0, 0).BeamId;
            Assert.False(SelectiveStructuralBeams.Connects(catalog, formedDefault));

            editor.HeaderConstruction = FrameConstruction.StructuralBolted;
            editor.PostId = StructuralHeaderFixtures.Post;
            Assert.True(editor.Recompose(), editor.LastError);
            return editor;
        }

        [Fact]
        public void ChoosingTheStructuralTypeProposesTheRoundLargueroOnEveryLevelThatHeldTheDefault()
        {
            var catalog = Catalog;
            var editor = StructuralDraft(catalog, out _);

            for (var front = 0; front < editor.FrontCount(0); front++)
            {
                Assert.All(BeamsOf(editor, front), beam => Assert.Equal(Round, beam));
            }

            Assert.Null(editor.OutputBlockReason);
            Assert.All(editor.Design.Bays.SelectMany(bay => bay.Levels), level => Assert.Equal(Round, level.BeamId));
            Assert.NotEmpty(SelectiveBomBuilder.Build(editor.ResolveCopy(), catalog).Components);
        }

        [Fact]
        public void ALevelAddedToAStructuralRackIsBornWithTheRoundLarguero()
        {
            var catalog = Catalog;
            var editor = StructuralDraft(catalog, out _);
            var levels = editor.LevelCount(0, 0);

            Assert.Null(editor.SetLevelCount(new[] { 0 }, levels + 1).Error);
            Assert.True(editor.Recompose(), editor.LastError);

            Assert.Equal(levels + 1, editor.LevelCount(0, 0));
            Assert.All(BeamsOf(editor, 0), beam => Assert.Equal(Round, beam));
            Assert.Null(editor.OutputBlockReason);
        }

        [Fact]
        public void ALargueroChosenByHandStaysAndTheEditorSaysWhyTheOutputWaits()
        {
            var catalog = Catalog;
            var editor = StructuralDraft(catalog, out _);

            // Level 2: the first level of a new rack is the tarima on the floor, which carries no larguero.
            Assert.Null(editor.SetBeam(new[] { new SelectiveMatrixPosition(1, 1) }, Infinite).Error);
            Assert.True(editor.Recompose(), editor.LastError);

            Assert.Equal(Infinite, editor.Cell(0, 1, 1).BeamId);
            Assert.StartsWith("Frente 2: el larguero", editor.OutputBlockReason);
            Assert.Contains("no conecta con el poste estructural", editor.OutputBlockReason);

            // Recomposing again proposes nothing over it.
            Assert.True(editor.Recompose(), editor.LastError);
            Assert.Equal(Infinite, editor.Cell(0, 1, 1).BeamId);
        }

        [Fact]
        public void ALargueroThatIsNotBuiltDoesNotStopTheOutput()
        {
            var catalog = Catalog;
            var editor = StructuralDraft(catalog, out _);

            // The level on the floor of a front with no «larguero a piso»: its larguero is not drawn and not counted.
            Assert.Null(editor.SetBeam(new[] { new SelectiveMatrixPosition(1, 0) }, Infinite).Error);
            Assert.True(editor.Recompose(), editor.LastError);

            Assert.Equal(Infinite, editor.Cell(0, 1, 0).BeamId);
            Assert.Null(editor.OutputBlockReason);
        }

        [Fact]
        public void GoingBackToFormedGivesBackTheDefaultAndKeepsWhatWasChosen()
        {
            var catalog = Catalog;
            var editor = StructuralDraft(catalog, out var formedDefault);
            Assert.Null(editor.SetBeam(new[] { new SelectiveMatrixPosition(1, 1) }, Infinite).Error);
            Assert.True(editor.Recompose(), editor.LastError);

            editor.HeaderConstruction = FrameConstruction.Formed;
            editor.PostId = PostId;
            Assert.True(editor.Recompose(), editor.LastError);

            Assert.All(BeamsOf(editor, 0), beam => Assert.Equal(formedDefault, beam));
            Assert.Equal(Infinite, editor.Cell(0, 1, 1).BeamId);
            Assert.All(BeamsOf(editor, 1).Where((beam, level) => level != 1), beam => Assert.Equal(formedDefault, beam));
            Assert.Null(editor.OutputBlockReason);
        }

        [Fact]
        public void TheCabeceraOfAPostIsOfTheTypeOfItsRack()
        {
            var catalog = Catalog;

            // A formed rack takes no structural cabecera on a post: nothing is written, and its largueros stay.
            var formed = SelectiveDraftEditor.CreateNew(catalog);
            var formedDefault = formed.Cell(0, 0, 0).BeamId;
            Assert.Equal(FrameConstruction.Formed, formed.CabeceraContext(0, 0, "Rack").RackConstruction);
            var refused = formed.WriteCabecera(0, 0, StructuralHeaderFixtures.Reference(), null, force: true);
            Assert.Contains("Un rack usa un solo tipo de cabecera", refused.Edit.Error);
            Assert.False(formed.HasCustomCabecera(0, 0));
            Assert.True(formed.Recompose(), formed.LastError);
            Assert.All(BeamsOf(formed, 0), beam => Assert.Equal(formedDefault, beam));

            // A structural rack takes one of its type, and then its type does not change while that cabecera is custom.
            var structural = StructuralDraft(catalog, out _);
            Assert.Equal(FrameConstruction.StructuralBolted, structural.CabeceraContext(0, 0, "Rack").RackConstruction);
            var seed = structural.CabeceraSeed(0, 0);
            Assert.Equal(FrameConstruction.StructuralBolted, seed.Construction);
            Assert.Null(structural.WriteCabecera(0, 0, seed, null, force: true).Edit.Error);
            Assert.True(structural.Recompose(), structural.LastError);
            Assert.True(structural.HasCustomCabecera(0, 0));

            structural.HeaderConstruction = FrameConstruction.Formed;
            structural.PostId = PostId;
            Assert.False(structural.Recompose());
            Assert.Contains(RackHeaderType.MixedReason, structural.LastError);
            Assert.Equal(FrameConstruction.StructuralBolted, structural.System.HeaderConstruction);

            // The refused change goes back whole (the largueros too), and «Volver a la calculada» opens the way.
            Assert.True(structural.RestoreLastValid());
            Assert.Equal(FrameConstruction.StructuralBolted, structural.HeaderConstruction);
            Assert.All(BeamsOf(structural, 0), beam => Assert.Equal(Round, beam));
            Assert.Null(structural.ResetCabeceraAt(0, 0).Error);
            structural.HeaderConstruction = FrameConstruction.Formed;
            structural.PostId = PostId;
            Assert.True(structural.Recompose(), structural.LastError);
            Assert.Equal(FrameConstruction.Formed, structural.System.HeaderConstruction);
            Assert.Null(structural.OutputBlockReason);
        }

        [Fact]
        public void ASavedStructuralPostThatIsNotInTheCatalogIsSaidWhenTheRackOpens()
        {
            var catalog = Catalog;
            var saved = Design(FrameConstruction.StructuralBolted, Round);
            saved.PostId = "POSTE_CPS_QUE_YA_NO_ESTA";

            var editor = new SelectiveDraftEditor(catalog);
            Assert.True(editor.LoadFrom(saved, null, "Rack"), editor.LastError);

            Assert.Equal(StructuralHeaderFixtures.Post, editor.PostId);
            Assert.Contains("«POSTE_CPS_QUE_YA_NO_ESTA» no está entre los postes estructurales", editor.LoadNotice);

            // The post that IS in the catalog opens with nothing to say.
            saved.PostId = StructuralHeaderFixtures.FourInchPost;
            saved.PostPeralte = 4.0;
            var again = new SelectiveDraftEditor(catalog);
            Assert.True(again.LoadFrom(saved, null, "Rack"), again.LastError);
            Assert.Equal(StructuralHeaderFixtures.FourInchPost, again.PostId);
            Assert.Null(again.LoadNotice);
        }

        [Fact]
        public void ARackThatIsLoadedKeepsTheLarguerosItWasWrittenWith()
        {
            var catalog = Catalog;
            var saved = Design(FrameConstruction.StructuralBolted, Round, Infinite);
            saved.PostId = StructuralHeaderFixtures.Post;

            var editor = new SelectiveDraftEditor(catalog);
            Assert.True(editor.LoadFrom(saved, null, "Rack"), editor.LastError);

            Assert.All(BeamsOf(editor, 0), beam => Assert.Equal(Round, beam));
            Assert.All(BeamsOf(editor, 1), beam => Assert.Equal(Infinite, beam));
            Assert.StartsWith("Frente 2: el larguero", editor.OutputBlockReason);
        }
    }
}
