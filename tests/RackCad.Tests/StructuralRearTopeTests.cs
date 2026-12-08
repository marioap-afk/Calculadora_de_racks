using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 A-10 — the REAR TOPE of a Push Back of structural cabeceras.
    /// <para>
    /// The smoke of A-8 found it counted in the BOM and drawn in no view (H-5): the views anchor the stop on a point the
    /// CPS post does not publish and skip it, and the BOM asked the configuration alone. The Owner: «El tope para cabecera
    /// estructural es uno especial, aún no añado ese bloque pero va en el troquel». So the stops of the catalog are not
    /// for this rack, and its own does not exist yet: until it does, a structural Push Back places NO rear stop — none
    /// drawn, none counted — and the question is asked in one place by everyone.
    /// </para>
    /// <para>The formed rack keeps what it had; the marks of the cells, the type and the saque are not touched.</para>
    /// <para>
    /// I-72 A-16 (Owner 2026-12-08: «Funciona bien, falta agregarlo al pushback»): the poste tope of A-15 goes on a CPS post and is
    /// the default of a structural side (its geometry: <see cref="StructuralPushBackPosteTopeTests"/>). What stays of A-10 is a side
    /// whose piece does not go on that post, the larguero tope chosen by hand: kept, not drawn, not counted, asked by everyone in
    /// one place.
    /// </para>
    /// </summary>
    public class StructuralRearTopeTests
    {
        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static PalletSpecification Pallet => new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg");

        /// <summary>A rack of one side: one front, four pallets deep, three levels — three cells, each with its rear tope.</summary>
        /// <summary>The larguero tope, the piece a side may choose by hand and that does not go on a CPS post (I-72 A-16).</summary>
        private const string Larguero = PushBackRearTopeBuilder.TopePieceId;

        /// <summary>The poste tope, the one piece of the catalog that goes on a CPS post (I-72 A-15 and A-16).</summary>
        private const string Poste = "POSTE_3_1_5_8_TOPE";

        private static PushBackSystem OneSided(RackCatalog catalog, FrameConstruction construction, string piece = null)
        {
            var system = new PushBackResolver(catalog).Resolve(new PushBackDesign
            {
                RearTope = new PushBackRearTopeConfig { PieceId = piece },
                Structure = new DynamicRackDesign
                {
                    Pallet = Pallet,
                    PalletsDeep = 4,
                    LoadLevels = 3,
                    FirstLevelHeight = 6.0,
                    BeamDepth = 4.0,
                    HeaderConstruction = construction
                }
            });

            Assert.False(system.IsComposite);
            Assert.Equal(construction, system.Structure.HeaderConstruction);
            return system;
        }

        /// <summary>A rack of two sides with beds that meet («encontradas»): each side has its own high end, and its own tope.</summary>
        private static PushBackSystem TwoSided(RackCatalog catalog, FrameConstruction construction, string piece = null)
        {
            var inputs = PushBackEditorInputs.NewDesign();
            inputs.Pallet = Pallet;
            inputs.HeaderConstruction = construction;

            var state = new PushBackCompositeEditorState();
            state.SideA.LoadNew();
            state.SetSideBPresent(true);
            state.SideB.LoadNew();
            state.SideA.RearTopePieceId = piece;
            state.SideB.RearTopePieceId = piece;
            state.SetSlotCount(2);
            state.SetDefaults(PushBackCellTopology.Encontradas, PushBackRunDirection.AToB);
            for (var slot = 0; slot < state.SlotCount; slot++)
            {
                state.SetSlotPresent(PushBackSide.B, slot, true);
            }

            var system = new PushBackCompositeEditorAssembler(catalog).Build(state, inputs, catalog).System;
            Assert.True(system.IsComposite);
            Assert.Equal(construction, system.Structure.HeaderConstruction);
            return system;
        }

        private static PushBackSystem Rack(RackCatalog catalog, FrameConstruction construction, bool twoSided, string piece = null)
            => twoSided ? TwoSided(catalog, construction, piece) : OneSided(catalog, construction, piece);

        private static int Topes(IEnumerable<HeaderBlockInstance> view) => view.Count(item => item.Role == HeaderBlockRole.Tope);

        private static int Topes(BillOfMaterials bom)
            => bom.Components.Where(component => component.Category == PushBackBomBuilder.RearTope).Sum(component => component.Quantity);

        private static (int Lateral, int Frontal, int Planta, int Bom) Topes(PushBackSystem system, RackCatalog catalog)
            => (Topes(new PushBackSystemLateralBuilder().Build(system, catalog).Flatten().Instances),
                Topes(new PushBackSystemFrontalBuilder().BuildPlan(system, catalog, PushBackFrontalEnd.Posterior).Flatten().Instances),
                Topes(new PushBackSystemPlantaBuilder().Build(system, catalog)),
                Topes(PushBackBomBuilder.Build(system, catalog)));

        // ---- the structural rack with the larguero tope: no rear tope, in the views nor in the BOM ------------------------

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AStructuralPushBackWithTheLargueroTopeDrawsNoRearTopeAndItsBomCountsNone(bool twoSided)
        {
            var catalog = Catalog;
            var system = Rack(catalog, FrameConstruction.StructuralBolted, twoSided, Larguero);
            var topes = Topes(system, catalog);

            // The piece is kept: it is the choice of the user (I-72 A-16, decisions §45).
            Assert.Equal(Larguero, system.RearTope.PieceId);

            // H-5 of the smoke: the three views were already empty and the BOM said three.
            Assert.Equal(0, topes.Lateral);
            Assert.Equal(0, topes.Frontal);
            Assert.Equal(0, topes.Planta);
            Assert.Equal(0, topes.Bom);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheAnswerIsTheOneOfThePieceAndTheIntentOfTheCellsIsNotTouched(bool twoSided)
        {
            var catalog = Catalog;
            var structural = Rack(catalog, FrameConstruction.StructuralBolted, twoSided, Larguero);
            var poste = Rack(catalog, FrameConstruction.StructuralBolted, twoSided);
            var formed = Rack(catalog, FrameConstruction.Formed, twoSided, Larguero);

            Assert.False(PushBackRearTopeBuilder.Available(structural, catalog));
            Assert.True(PushBackRearTopeBuilder.Available(poste, catalog));
            Assert.True(PushBackRearTopeBuilder.Available(formed, catalog));

            // The configuration still says «a tope in this cell»: what changed is that its piece does not go on the post.
            Assert.True((structural.RearTope ?? new PushBackRearTopeConfig()).Draws(0, 0));
            Assert.False(PushBackRearTopeBuilder.Places(structural, catalog, 0, 0));
            Assert.True(PushBackRearTopeBuilder.Places(poste, catalog, 0, 0));
            Assert.True(PushBackRearTopeBuilder.Places(formed, catalog, 0, 0));

            // The cell that the user switched off stays off.
            (formed.RearTope ??= new PushBackRearTopeConfig()).Disable(0, 0);
            Assert.False(PushBackRearTopeBuilder.Places(formed, catalog, 0, 0));
            (poste.RearTope ??= new PushBackRearTopeConfig()).Disable(0, 0);
            Assert.False(PushBackRearTopeBuilder.Places(poste, catalog, 0, 0));
        }

        [Fact]
        public void TheRulesSayWhichPieceGoesOnThePostsOfTheirConstruction()
        {
            var catalog = Catalog;
            Assert.True(HeaderConstructionRules.Formed.TopeFits(catalog, Larguero));
            Assert.True(HeaderConstructionRules.Formed.TopeFits(catalog, Poste));
            Assert.False(HeaderConstructionRules.StructuralBolted.TopeFits(catalog, Larguero));
            Assert.True(HeaderConstructionRules.StructuralBolted.TopeFits(catalog, Poste));

            // No rack at all answers as a formed rack: what every caller before I-72 got.
            Assert.True(PushBackRearTopeBuilder.Available(null, catalog));
            Assert.True(PushBackRearTopeBuilder.Places(null, catalog, 0, 0));
        }

        // ---- the formed rack keeps its topes ----------------------------------------------------------------------------

        [Fact]
        public void TheFormedPushBackOfOneSideKeepsItsThreeRearTopes()
        {
            var catalog = Catalog;
            var topes = Topes(OneSided(catalog, FrameConstruction.Formed), catalog);

            // One per cell in the two elevations and in the BOM; the planta collapses the levels of the front into one.
            Assert.Equal(3, topes.Lateral);
            Assert.Equal(3, topes.Frontal);
            Assert.Equal(1, topes.Planta);
            Assert.Equal(3, topes.Bom);
        }

        [Fact]
        public void TheFormedPushBackOfTwoSidesKeepsItsRearTopes()
        {
            var catalog = Catalog;
            var topes = Topes(TwoSided(catalog, FrameConstruction.Formed), catalog);

            Assert.True(topes.Lateral > 0);
            Assert.True(topes.Frontal > 0);
            Assert.True(topes.Planta > 0);
            Assert.True(topes.Bom > 0);
        }

        // ---- the draft of the window --------------------------------------------------------------------------------------

        [Fact]
        public void TheDraftOfAStructuralPushBackDrawsThePosteTopeAndKeepsTheMarksOfALargueroTope()
        {
            var catalog = Catalog;
            var draft = PushBackDraftEditor.CreateNew(catalog);
            var formedPost = draft.State.PostCatalogId;
            var formedPeralte = draft.State.PostPeralte;
            var cells = draft.AllCells().ToList();

            Assert.NotEmpty(cells);
            Assert.True(draft.TopeAvailable);
            Assert.Equal(string.Empty, draft.TopePendingNotice);
            Assert.All(cells, cell => Assert.True(draft.TopeDrawnAt(cell.Side, cell.Front, cell.Level)));
            var formedTopes = Topes(draft.Computation.Bom);
            Assert.Equal(cells.Count, formedTopes);

            var post = HeaderConstructionRules.StructuralBolted.Posts(catalog).First();
            draft.State.HeaderConstruction = FrameConstruction.StructuralBolted;
            draft.State.PostCatalogId = post.Id;
            draft.State.PostPeralte = post.Width;
            Assert.True(draft.Recompose(), draft.LastError);

            // I-72 A-16: a side with no type takes the poste tope, and the rack draws and counts it as the formed one did.
            Assert.Equal(FrameConstruction.StructuralBolted, draft.System.Structure.HeaderConstruction);
            Assert.Equal(Poste, draft.TopePieceIdAt(PushBackSide.A));
            Assert.True(draft.TopeAvailable);
            Assert.Equal(string.Empty, draft.TopePendingNotice);
            Assert.All(cells, cell => Assert.True(draft.TopeDrawnAt(cell.Side, cell.Front, cell.Level)));
            Assert.Equal(formedTopes, Topes(draft.Computation.Bom));
            Assert.False(draft.TopeVariantOffered(Larguero));
            Assert.True(draft.TopeVariantOffered(Poste));

            // The larguero tope chosen by hand does not go on a CPS post: kept, with the marks, and nothing drawn nor counted.
            draft.Side(PushBackSide.A).RearTopePieceId = Larguero;
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(Larguero, draft.TopePieceIdAt(PushBackSide.A));
            Assert.False(draft.TopeAvailable);
            Assert.Equal(
                PushBackDraftEditor.TopeNotFitText(Label(catalog, Larguero), new[] { Label(catalog, Poste) }),
                draft.TopePendingNotice);
            Assert.All(cells, cell => Assert.False(draft.TopeDrawnAt(cell.Side, cell.Front, cell.Level)));
            Assert.All(cells, cell => Assert.True(draft.TopeIntentAt(cell.Side, cell.Front, cell.Level)));
            Assert.Equal(0, Topes(draft.Computation.Bom));

            // Back to formed cabeceras: the marks were kept, so the topes are back.
            draft.State.HeaderConstruction = FrameConstruction.Formed;
            draft.State.PostCatalogId = formedPost;
            draft.State.PostPeralte = formedPeralte;
            Assert.True(draft.Recompose(), draft.LastError);

            Assert.True(draft.TopeAvailable);
            Assert.True(draft.TopeVariantOffered(Larguero));
            Assert.All(cells, cell => Assert.True(draft.TopeDrawnAt(cell.Side, cell.Front, cell.Level)));
            Assert.Equal(formedTopes, Topes(draft.Computation.Bom));
        }

        private static string Label(RackCatalog catalog, string id) => catalog.SafetyElements.Single(entry => entry.Id == id).Label;

        // ---- one authority ------------------------------------------------------------------------------------------------

        [Fact]
        public void OnlyTheBuilderOfTheRearTopeAsksItsConfigurationWhetherACellHasOne()
        {
            // PushBackRearTopeConfig.Draws(front, level) is the intent of the user. Whoever needs to know whether a stop is
            // PLACED asks PushBackRearTopeBuilder.Places, which adds what the rack can place. H-5 was a caller asking alone.
            var application = Application();
            var asksAlone = new Regex(@"\.Draws\(\s*[\w.]+\s*,", RegexOptions.Compiled);
            var files = Directory.EnumerateFiles(Path.Combine(application, "Systems", "PushBack"), "*.cs", SearchOption.AllDirectories)
                .Concat(Directory.EnumerateFiles(Path.Combine(application, "VentanaRackCad"), "PushBack*.cs", SearchOption.TopDirectoryOnly))
                .Where(file => asksAlone.IsMatch(Code(file)))
                .Select(Path.GetFileName)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();

            Assert.Equal(new[] { "PushBackRearTopeBuilder.cs" }, files);
        }

        private static string Application()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "RackCad.sln")))
            {
                directory = directory.Parent;
            }

            Assert.NotNull(directory);
            return Path.Combine(directory.FullName, "src", "RackCad.Application");
        }

        private static string Code(string file)
            => Regex.Replace(
                Regex.Replace(File.ReadAllText(file), @"/\*.*?\*/", string.Empty, RegexOptions.Singleline), @"//[^\r\n]*", string.Empty);
    }
}
