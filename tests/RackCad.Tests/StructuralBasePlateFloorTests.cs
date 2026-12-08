using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 A-17 — the WELDED base plate with its origin on the floor. The Owner moved the block of the welded plate so that its
    /// bottom face is its origin and gave its <c>MONTAJE_POSTE</c>: (0, 0.375) in the frontal and in the lateral, the planta as it
    /// was (decisions §47). It answers finding 2 of evidence §59: the bota, the protector lateral and the defensa stood on the top
    /// face of the plate, not on the floor.
    /// <para>
    /// The rule of the code does not change: the plate goes at the origin of the post minus its <c>MONTAJE_POSTE</c>, and the
    /// safety at the origin of the plate. The post still starts at Y 0. The values below are WRITTEN OUT from the Owner's message:
    /// these tests do not ask the catalog where the floor is.
    /// </para>
    /// </summary>
    public class StructuralBasePlateFloorTests
    {
        private const string Welded = StructuralHeaderFixtures.WeldedBasePlate;
        private const string FormedPlate = TestCatalogIds.BasePlates.Standard;
        private const string Boot = TestCatalogIds.Safety.Boots.C6;
        private const string Guard = TestCatalogIds.Safety.SideProtectors.C6;
        private const string Defense = TestCatalogIds.Safety.Dynamic.ForkliftDefense;
        private const string Round = "LARGUERO_ESCALON_TROQUEL_REDONDO"; // it bolts to a CPS post and hooks on a formed one

        /// <summary>The floor under a welded plate: its 3/8 in under the start of the post, in the frontal and in the lateral.</summary>
        private const double Floor = -0.375;

        /// <summary>The floor under the formed plate, which A-17 does not touch.</summary>
        private const double FormedFrontalFloor = -0.2798;

        private const double FormedLateralFloor = -0.1875;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static List<HeaderBlockInstance> Of(IEnumerable<HeaderBlockInstance> view, HeaderBlockRole role)
            => view.Where(instance => instance.Role == role).ToList();

        private static List<HeaderBlockInstance> Of(IEnumerable<HeaderBlockInstance> view, string pieceId)
            => view.Where(instance => string.Equals(instance.PieceId, pieceId, StringComparison.OrdinalIgnoreCase)).ToList();

        /// <summary>The plates sit on <paramref name="floor"/> and the posts still start at Y 0.</summary>
        private static void PlatesOnTheFloor(IReadOnlyCollection<HeaderBlockInstance> view, string plateId, double floor)
        {
            var plates = Of(view, HeaderBlockRole.BasePlate);
            var posts = Of(view, HeaderBlockRole.Post);
            Assert.NotEmpty(plates);
            Assert.NotEmpty(posts);
            Assert.All(plates, plate => Assert.Equal(plateId, plate.PieceId));
            Assert.All(plates, plate => Assert.Equal(floor, plate.Insertion.Y, 4));
            Assert.All(plates, plate => Assert.Equal(0.0, plate.ConnectionAnchor.Y, 4));
            Assert.All(posts, post => Assert.Equal(0.0, post.Insertion.Y, 4));
        }

        private static void OnTheFloor(IReadOnlyCollection<HeaderBlockInstance> view, string pieceId, double floor)
        {
            var pieces = Of(view, pieceId);
            Assert.NotEmpty(pieces);
            Assert.All(pieces, piece => Assert.Equal(floor, piece.Insertion.Y, 4));
        }

        // ------------------------------------------------------------------ the catalog (A17-INV-01)

        [Theory]
        [InlineData("FRONTAL", 0.0, 0.375)]
        [InlineData("LATERAL", 0.0, 0.375)]
        [InlineData("PLANTA", 0.0, 0.0)]
        public void TheCatalogGivesTheWeldedPlateTheMountTheOwnerGave(string view, double x, double y)
        {
            var row = Catalog.ConnectionLayout.FindConnectionLayout(Welded, "MONTAJE_POSTE", view);

            Assert.NotNull(row);
            Assert.Equal(x, row.LocalX, 4);
            Assert.Equal(y, row.LocalY, 4);
        }

        // ------------------------------------------------------------------ the loose cabecera (A17-INV-02)

        [Fact]
        public void TheLateralOfALooseStructuralCabeceraPutsTheWeldedPlateUnderTheStartOfThePost()
        {
            var resolution = new StructuralCabeceraResolver().Resolve(StructuralHeaderFixtures.Reference(), Catalog);
            Assert.True(resolution.IsResolved, string.Join(" | ", resolution.Reasons));

            PlatesOnTheFloor(resolution.Model.Lateral.ToList(), Welded, Floor);
        }

        [Fact]
        public void ThePlantaOfALooseStructuralCabeceraKeepsTheWeldedPlateOnTheOriginOfThePost()
        {
            var resolution = new StructuralCabeceraResolver().Resolve(StructuralHeaderFixtures.Reference(), Catalog);
            Assert.True(resolution.IsResolved, string.Join(" | ", resolution.Reasons));

            var plates = Of(resolution.Model.Planta, HeaderBlockRole.BasePlate);
            Assert.NotEmpty(plates);
            Assert.All(plates, plate => Assert.Equal(plate.ConnectionAnchor.X, plate.Insertion.X, 4));
            Assert.All(plates, plate => Assert.Equal(plate.ConnectionAnchor.Y, plate.Insertion.Y, 4));
        }

        // ------------------------------------------------------------------ the Selectivo (A17-INV-02, A17-INV-03)

        private static SelectiveBayDesign Bay()
        {
            var bay = new SelectiveBayDesign { FloorBeam = true };
            for (var level = 0; level < 2; level++)
            {
                bay.Levels.Add(new SelectiveCell
                {
                    Pallet = new Tarima { Frente = 40.0, Alto = 45.0 }, PalletCount = 2, BeamId = Round, BeamPeralte = 4.0
                });
            }

            return bay;
        }

        private static SelectiveRackSystem Selectivo(RackCatalog catalog, FrameConstruction construction, string safetyId)
        {
            var design = new SelectivePalletDesign
            {
                PostId = construction == FrameConstruction.StructuralBolted ? StructuralHeaderFixtures.Post : TestCatalogIds.Profiles.Posts.Standard,
                PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = 1,
                HeaderConstruction = construction
            };
            design.Bays.Add(Bay());
            design.Bays.Add(Bay());
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = safetyId, Quantity = 1, Side = SafetySide.Both });

            var system = new SelectiveGeometryResolver().Resolve(design, catalog);
            Assert.Equal(construction, system.HeaderConstruction);
            return system;
        }

        [Theory]
        [InlineData(Boot)]
        [InlineData(Guard)]
        public void TheFrontalOfAStructuralSelectivoPutsThePlateAndTheSafetyOnTheFloor(string safetyId)
        {
            var catalog = Catalog;
            var frontal = new SelectiveFrontalBuilder().Build(Selectivo(catalog, FrameConstruction.StructuralBolted, safetyId), catalog).ToList();

            PlatesOnTheFloor(frontal, Welded, Floor);
            OnTheFloor(frontal, safetyId, Floor);
        }

        [Theory]
        [InlineData(Boot)]
        [InlineData(Guard)]
        public void TheFrontalOfAFormedSelectivoDoesNotChange(string safetyId)
        {
            var catalog = Catalog;
            var frontal = new SelectiveFrontalBuilder().Build(Selectivo(catalog, FrameConstruction.Formed, safetyId), catalog).ToList();

            PlatesOnTheFloor(frontal, FormedPlate, FormedFrontalFloor);
            OnTheFloor(frontal, safetyId, FormedFrontalFloor);
        }

        // ------------------------------------------------------------------ the Dinámico (A17-INV-02, A17-INV-03)

        private static DynamicRackSystem Dinamico(RackCatalog catalog, FrameConstruction construction)
        {
            var design = DynamicFrontGeometryTests.Design();
            design.HeaderConstruction = construction;
            var system = new DynamicRackSystemResolver(catalog).Resolve(design).System;
            system.SafetySelections.Add(new SelectiveSafetySelection { ElementId = Boot, Side = SafetySide.Both, Quantity = 1 });
            system.SafetySelections.Add(new SelectiveSafetySelection { ElementId = Defense, Side = SafetySide.None, Quantity = 1 });
            return system;
        }

        [Theory]
        [InlineData(FrameConstruction.StructuralBolted, Welded, Floor)]
        [InlineData(FrameConstruction.Formed, FormedPlate, FormedFrontalFloor)]
        public void TheFrontalOfADinamicoPutsThePlateTheBotaAndTheDefensaOnTheFloorOfItsPlate(
            FrameConstruction construction, string plateId, double floor)
        {
            var catalog = Catalog;
            var frontal = new DynamicSystemFrontalBuilder().Build(Dinamico(catalog, construction), catalog, DynamicRackEnd.Exit).ToList();

            PlatesOnTheFloor(frontal, plateId, floor);
            OnTheFloor(frontal, Boot, floor);
            OnTheFloor(frontal, Defense, floor);
        }

        [Theory]
        [InlineData(FrameConstruction.StructuralBolted, Welded, Floor)]
        [InlineData(FrameConstruction.Formed, FormedPlate, FormedLateralFloor)]
        public void TheLateralOfADinamicoPutsThePlateAndTheDefensaOnTheFloorOfItsPlate(
            FrameConstruction construction, string plateId, double floor)
        {
            var catalog = Catalog;
            var lateral = new DynamicSystemLateralBuilder().Build(Dinamico(catalog, construction), catalog, 0).Flatten().Instances.ToList();

            PlatesOnTheFloor(lateral, plateId, floor);
            OnTheFloor(lateral, Defense, floor);
        }

        // ------------------------------------------------------------------ the Push Back (A17-INV-02, A17-INV-03)

        private static PushBackSystem PushBack(RackCatalog catalog, FrameConstruction construction)
        {
            var structure = new DynamicRackDesign
            {
                Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg"),
                PalletsDeep = 4,
                LoadLevels = 2,
                FirstLevelHeight = 6.0,
                BeamDepth = 4.0,
                HeaderConstruction = construction
            };
            for (var front = 0; front < 2; front++)
            {
                structure.Fronts.Add(new DynamicRackFrontDesign { PalletCount = 1, LoadLevels = 2, PalletsDeep = 4, DepthStartPosition = 1 });
            }

            var design = new PushBackDesign { Structure = structure };
            foreach (var selection in new PushBackSafetyAuthority(catalog).Defaults())
            {
                design.Structure.SafetySelections.Add(selection);
            }

            var system = new PushBackResolver(catalog).Resolve(design);
            Assert.Equal(construction, system.Structure.HeaderConstruction);
            return system;
        }

        private static string DefenseOf(RackCatalog catalog)
            => catalog.SafetyElements.First(entry => SelectiveSafetyDefaults.IsType(entry.Type, SelectiveSafetyDefaults.DefensaType)).Id;

        [Theory]
        [InlineData(FrameConstruction.StructuralBolted, Welded, Floor)]
        [InlineData(FrameConstruction.Formed, FormedPlate, FormedLateralFloor)]
        public void TheLateralOfAPushBackPutsThePlateAndTheDefensaOnTheFloorOfItsPlate(
            FrameConstruction construction, string plateId, double floor)
        {
            var catalog = Catalog;
            var lateral = new PushBackSystemLateralBuilder().Build(PushBack(catalog, construction), catalog, 0).Flatten().Instances.ToList();

            PlatesOnTheFloor(lateral, plateId, floor);
            OnTheFloor(lateral, DefenseOf(catalog), floor);
        }

        // The defensa of the frontal of a Push Back has its own placement (PushBackDefensePlan): the sabotage of evidence §68
        // (P10) showed no test looked at it.
        [Theory]
        [InlineData(FrameConstruction.StructuralBolted, Welded, Floor)]
        [InlineData(FrameConstruction.Formed, FormedPlate, FormedFrontalFloor)]
        public void TheFrontalOfAPushBackPutsThePlateAndTheDefensaOnTheFloorOfItsPlate(
            FrameConstruction construction, string plateId, double floor)
        {
            var catalog = Catalog;
            var frontal = new PushBackSystemFrontalBuilder()
                .BuildPlan(PushBack(catalog, construction), catalog, PushBackFrontalEnd.EntradaSalida).Flatten().Instances.ToList();

            PlatesOnTheFloor(frontal, plateId, floor);
            OnTheFloor(frontal, DefenseOf(catalog), floor);
        }
    }
}
