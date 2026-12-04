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
    /// </summary>
    public class StructuralRearTopeTests
    {
        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static PalletSpecification Pallet => new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg");

        /// <summary>A rack of one side: one front, four pallets deep, three levels — three cells, each with its rear tope.</summary>
        private static PushBackSystem OneSided(RackCatalog catalog, FrameConstruction construction)
        {
            var system = new PushBackResolver(catalog).Resolve(new PushBackDesign
            {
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
        private static PushBackSystem TwoSided(RackCatalog catalog, FrameConstruction construction)
        {
            var inputs = PushBackEditorInputs.NewDesign();
            inputs.Pallet = Pallet;
            inputs.HeaderConstruction = construction;

            var state = new PushBackCompositeEditorState();
            state.SideA.LoadNew();
            state.SetSideBPresent(true);
            state.SideB.LoadNew();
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

        private static PushBackSystem Rack(RackCatalog catalog, FrameConstruction construction, bool twoSided)
            => twoSided ? TwoSided(catalog, construction) : OneSided(catalog, construction);

        private static int Topes(IEnumerable<HeaderBlockInstance> view) => view.Count(item => item.Role == HeaderBlockRole.Tope);

        private static int Topes(BillOfMaterials bom)
            => bom.Components.Where(component => component.Category == PushBackBomBuilder.RearTope).Sum(component => component.Quantity);

        private static (int Lateral, int Frontal, int Planta, int Bom) Topes(PushBackSystem system, RackCatalog catalog)
            => (Topes(new PushBackSystemLateralBuilder().Build(system, catalog).Flatten().Instances),
                Topes(new PushBackSystemFrontalBuilder().BuildPlan(system, catalog, PushBackFrontalEnd.Posterior).Flatten().Instances),
                Topes(new PushBackSystemPlantaBuilder().Build(system, catalog)),
                Topes(PushBackBomBuilder.Build(system, catalog)));

        // ---- the structural rack: no rear tope, in the views nor in the BOM ---------------------------------------------

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AStructuralPushBackDrawsNoRearTopeAndItsBomCountsNone(bool twoSided)
        {
            var catalog = Catalog;
            var topes = Topes(Rack(catalog, FrameConstruction.StructuralBolted, twoSided), catalog);

            // H-5 of the smoke: the three views were already empty and the BOM said three.
            Assert.Equal(0, topes.Lateral);
            Assert.Equal(0, topes.Frontal);
            Assert.Equal(0, topes.Planta);
            Assert.Equal(0, topes.Bom);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheAnswerIsTheOneOfTheRulesAndTheIntentOfTheCellsIsNotTouched(bool twoSided)
        {
            var catalog = Catalog;
            var structural = Rack(catalog, FrameConstruction.StructuralBolted, twoSided);
            var formed = Rack(catalog, FrameConstruction.Formed, twoSided);

            Assert.False(PushBackRearTopeBuilder.Available(structural.Structure));
            Assert.True(PushBackRearTopeBuilder.Available(formed.Structure));

            // The configuration still says «a tope in this cell»: what changed is that the rack has none to place.
            Assert.True((structural.RearTope ?? new PushBackRearTopeConfig()).Draws(0, 0));
            Assert.False(PushBackRearTopeBuilder.Places(structural, 0, 0));
            Assert.True(PushBackRearTopeBuilder.Places(formed, 0, 0));

            // The cell that the user switched off stays off in a formed rack.
            (formed.RearTope ??= new PushBackRearTopeConfig()).Disable(0, 0);
            Assert.False(PushBackRearTopeBuilder.Places(formed, 0, 0));
        }

        [Fact]
        public void TheRulesSayWhichConstructionHasARearTopeInTheCatalog()
        {
            Assert.True(HeaderConstructionRules.Formed.HasRearTope);
            Assert.False(HeaderConstructionRules.StructuralBolted.HasRearTope);

            // No structure at all answers as a formed rack: what every caller before I-72 got.
            Assert.True(PushBackRearTopeBuilder.Available(null));
            Assert.True(PushBackRearTopeBuilder.Places(null, 0, 0));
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
        public void TheDraftOfAStructuralPushBackSaysItsTopeIsPendingAndKeepsTheMarks()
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

            Assert.Equal(FrameConstruction.StructuralBolted, draft.System.Structure.HeaderConstruction);
            Assert.False(draft.TopeAvailable);
            Assert.Equal(PushBackDraftEditor.TopePendingText, draft.TopePendingNotice);
            Assert.All(cells, cell => Assert.False(draft.TopeDrawnAt(cell.Side, cell.Front, cell.Level)));
            Assert.All(cells, cell => Assert.True(draft.TopeIntentAt(cell.Side, cell.Front, cell.Level)));
            Assert.Equal(0, Topes(draft.Computation.Bom));

            // Back to formed cabeceras: the marks were kept, so the topes are back.
            draft.State.HeaderConstruction = FrameConstruction.Formed;
            draft.State.PostCatalogId = formedPost;
            draft.State.PostPeralte = formedPeralte;
            Assert.True(draft.Recompose(), draft.LastError);

            Assert.True(draft.TopeAvailable);
            Assert.All(cells, cell => Assert.True(draft.TopeDrawnAt(cell.Side, cell.Front, cell.Level)));
            Assert.Equal(formedTopes, Topes(draft.Computation.Bom));
        }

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
