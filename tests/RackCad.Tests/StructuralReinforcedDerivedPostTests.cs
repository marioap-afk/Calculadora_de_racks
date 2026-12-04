using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 A-9 — the REINFORCED DERIVED POST of a structural rack (Dinámico and Push Back): the post born between two
    /// consecutive separators, with its reinforcement.
    /// <para>
    /// The smoke of A-8 drew it as two CPS posts, each one with its base plate. The Owner: «debería ser una placa base
    /// igual a la normal con dos canales cps, como una cabecera reforzada». So the two channels stay where they were
    /// —mirrored against each other, their flanges meeting on the boundary— and the pair stands on ONE base plate: the
    /// one of the post, mated at its origin as the plate of any post. The lateral, the planta and the BOM say the same.
    /// </para>
    /// <para>The formed rack keeps what it had: the last three tests pin it so that this change does not move it.</para>
    /// </summary>
    public class StructuralReinforcedDerivedPostTests
    {
        private const string Lateral = "LATERAL";
        private const string Planta = "PLANTA";
        private const string FlangeEnd = "FIN_PATIN";

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        /// <summary>A rack of one front, four pallets deep: its only separator-separator boundary carries the derived post.</summary>
        private sealed class Rack
        {
            public DynamicRackSystem Structure;
            public IReadOnlyList<HeaderBlockInstance> LateralView;
            public IReadOnlyList<HeaderBlockInstance> PlantaView;
            public BillOfMaterials Bom;
            public string PostId;
            public string PlateId;
            public double Boundary;
        }

        private static Rack Build(bool pushBack, FrameConstruction construction, bool reinforced = true)
        {
            var catalog = Catalog;
            var design = new DynamicRackDesign
            {
                Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg"),
                PalletsDeep = 4,
                LoadLevels = 3,
                FirstLevelHeight = 6.0,
                BeamDepth = 4.0,
                HeaderConstruction = construction,
                DerivedPostReinforced = reinforced
            };

            Rack rack;
            if (pushBack)
            {
                var system = new PushBackResolver(catalog).Resolve(new PushBackDesign { Structure = design });
                rack = new Rack
                {
                    Structure = system.Structure,
                    LateralView = new PushBackSystemLateralBuilder().Build(system, catalog).Flatten().Instances,
                    PlantaView = new PushBackSystemPlantaBuilder().Build(system, catalog),
                    Bom = PushBackBomBuilder.Build(system, catalog)
                };
            }
            else
            {
                var system = new DynamicRackSystemResolver(catalog).Resolve(design).System;
                rack = new Rack
                {
                    Structure = system,
                    LateralView = new DynamicSystemLateralBuilder().Build(system, catalog).Flatten().Instances,
                    PlantaView = new DynamicSystemPlantaBuilder().Build(system, catalog),
                    Bom = SystemBomBuilder.Build(system, catalog)
                };
            }

            Assert.Equal(construction, rack.Structure.HeaderConstruction);
            Assert.Equal(reinforced, rack.Structure.DerivedPostReinforced);
            rack.PostId = DynamicFrontGeometry.PostId(rack.Structure, catalog);
            rack.PlateId = DynamicFrontGeometry.PlateId(rack.Structure, catalog);
            rack.Boundary = Assert.Single(rack.Structure.GetDerivedPostOffsets());
            Assert.False(string.IsNullOrWhiteSpace(rack.PostId));
            Assert.False(string.IsNullOrWhiteSpace(rack.PlateId));
            return rack;
        }

        private static double Flange(Rack rack, string view)
        {
            var row = Catalog.ConnectionLayout.FindConnectionLayout(rack.PostId, FlangeEnd, view);
            Assert.NotNull(row);
            Assert.True(row.LocalX > 0.0);
            return row.LocalX;
        }

        private static bool At(HeaderBlockInstance item, double x) => Math.Abs(item.ConnectionAnchor.X - x) < 1e-4;

        private static List<HeaderBlockInstance> Of(IEnumerable<HeaderBlockInstance> view, HeaderBlockRole role, params double[] xs)
            => view.Where(item => item.Role == role && xs.Any(x => At(item, x))).ToList();

        private static BomComponent Reinforced(Rack rack)
            => Assert.Single(rack.Bom.Components, component => component.Category == SystemBomBuilder.ReinforcedPost);

        // ---- the structural rack: two channels on ONE base plate -----------------------------------------------------------

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheLateralOfAStructuralReinforcedDerivedPostHasTwoChannelsOnOneBasePlate(bool pushBack)
        {
            var rack = Build(pushBack, FrameConstruction.StructuralBolted);
            var flange = Flange(rack, Lateral);
            var primaryX = rack.Boundary - flange;
            var reinforcementX = rack.Boundary + flange;

            // The two channels, mirrored against each other, with their flanges meeting on the boundary.
            var primary = Assert.Single(Of(rack.LateralView, HeaderBlockRole.Post, primaryX));
            var reinforcement = Assert.Single(Of(rack.LateralView, HeaderBlockRole.Post, reinforcementX));
            Assert.Equal(rack.PostId, primary.PieceId);
            Assert.Equal(rack.PostId, reinforcement.PieceId);
            Assert.False(primary.MirroredX);
            Assert.True(reinforcement.MirroredX);

            // ONE base plate, the one of the post: mated at its origin, not mirrored. The reinforcement has none.
            var plate = Assert.Single(Of(rack.LateralView, HeaderBlockRole.BasePlate, primaryX, reinforcementX));
            Assert.Equal(rack.PlateId, plate.PieceId);
            Assert.True(At(plate, primaryX));
            Assert.False(plate.MirroredX);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ThePlantaOfAStructuralReinforcedDerivedPostHasTwoChannelsOnOneBasePlatePerLine(bool pushBack)
        {
            var rack = Build(pushBack, FrameConstruction.StructuralBolted);
            var flange = Flange(rack, Planta);
            var primaryX = rack.Boundary - flange;
            var reinforcementX = rack.Boundary + flange;

            var primaries = Of(rack.PlantaView, HeaderBlockRole.Post, primaryX);
            var reinforcements = Of(rack.PlantaView, HeaderBlockRole.Post, reinforcementX);
            var plates = Of(rack.PlantaView, HeaderBlockRole.BasePlate, primaryX, reinforcementX);

            // One pair per post line of the front grid (two lines for one front).
            Assert.True(primaries.Count >= 2);
            Assert.Equal(primaries.Count, reinforcements.Count);
            Assert.All(primaries, post => Assert.False(post.MirroredX));
            Assert.All(reinforcements, post => Assert.True(post.MirroredX));

            // ONE base plate per pair: under the post, with its orientation. None under the reinforcement.
            Assert.Equal(primaries.Count, plates.Count);
            Assert.All(plates, plate =>
            {
                Assert.Equal(rack.PlateId, plate.PieceId);
                Assert.True(At(plate, primaryX));
                Assert.False(plate.MirroredX);
            });
            Assert.Equal(
                primaries.Select(post => Math.Round(post.ConnectionAnchor.Y, 4)).OrderBy(y => y),
                plates.Select(plate => Math.Round(plate.ConnectionAnchor.Y, 4)).OrderBy(y => y));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheBomOfAStructuralReinforcedDerivedPostCountsTwoChannelsAndOneBasePlate(bool pushBack)
        {
            var rack = Build(pushBack, FrameConstruction.StructuralBolted);
            var component = Reinforced(rack);

            Assert.Equal(2, component.Pieces.Count(piece => piece.Category == BomBuilder.Post && piece.ProfileId == rack.PostId));
            var plate = Assert.Single(component.Pieces, piece => piece.Category == BomBuilder.BasePlate);
            Assert.Equal(rack.PlateId, plate.ProfileId);
            Assert.Equal(1, plate.Quantity);

            // The BOM buys the base plates the planta draws: one per pair, and the ones of the cabeceras.
            var drawn = rack.PlantaView.Count(item => item.Role == HeaderBlockRole.BasePlate && item.PieceId == rack.PlateId);
            var bought = rack.Bom.Lines.Where(line => line.Category == BomBuilder.BasePlate && line.ProfileId == rack.PlateId)
                .Sum(line => line.Quantity);
            Assert.Equal(drawn, bought);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AStructuralDerivedPostWithoutReinforcementKeepsItsChannelAndItsBasePlate(bool pushBack)
        {
            var rack = Build(pushBack, FrameConstruction.StructuralBolted, reinforced: false);

            var post = Assert.Single(Of(rack.LateralView, HeaderBlockRole.Post, rack.Boundary));
            Assert.False(post.MirroredX);
            var plate = Assert.Single(Of(rack.LateralView, HeaderBlockRole.BasePlate, rack.Boundary));
            Assert.False(plate.MirroredX);

            var posts = Of(rack.PlantaView, HeaderBlockRole.Post, rack.Boundary);
            Assert.True(posts.Count >= 2);
            Assert.Equal(posts.Count, Of(rack.PlantaView, HeaderBlockRole.BasePlate, rack.Boundary).Count);

            Assert.DoesNotContain(rack.Bom.Components, component => component.Category == SystemBomBuilder.ReinforcedPost);
            var derived = Assert.Single(rack.Bom.Components, component => component.Category == SystemBomBuilder.DerivedPost);
            Assert.Equal(1, Assert.Single(derived.Pieces, piece => piece.Category == BomBuilder.BasePlate).Quantity);
        }

        // ---- the formed rack: what it had ---------------------------------------------------------------------------------

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheFormedReinforcedDerivedPostKeepsItsLateral(bool pushBack)
        {
            var rack = Build(pushBack, FrameConstruction.Formed);
            var finPoste = Catalog.ConnectionLayout.FindConnectionLayout(rack.PostId, "FIN_POSTE", Lateral).LocalX;
            var primaryX = rack.Boundary - finPoste;

            Assert.Single(Of(rack.LateralView, HeaderBlockRole.Post, primaryX));
            var reinforcement = Assert.Single(Of(rack.LateralView, HeaderBlockRole.Post, rack.Boundary));
            Assert.False(reinforcement.MirroredX);
            var plate = Assert.Single(Of(rack.LateralView, HeaderBlockRole.BasePlate, primaryX, rack.Boundary));
            Assert.True(At(plate, primaryX));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheFormedReinforcedDerivedPostKeepsItsPlanta(bool pushBack)
        {
            var rack = Build(pushBack, FrameConstruction.Formed);
            // The planta of the formed rack reads FIN_POSTE on the row of the LATERAL view, as it always did.
            var finPoste = Catalog.ConnectionLayout.FindConnectionLayout(rack.PostId, "FIN_POSTE", Lateral).LocalX;
            var primaryX = rack.Boundary - finPoste;

            var primaries = Of(rack.PlantaView, HeaderBlockRole.Post, primaryX);
            var reinforcements = Of(rack.PlantaView, HeaderBlockRole.Post, rack.Boundary);
            Assert.True(primaries.Count >= 2);
            Assert.Equal(primaries.Count, reinforcements.Count);
            Assert.All(reinforcements, post => Assert.False(post.MirroredX));

            // A plate under each of the two profiles, as before I-72.
            Assert.Equal(primaries.Count, Of(rack.PlantaView, HeaderBlockRole.BasePlate, primaryX).Count);
            Assert.Equal(reinforcements.Count, Of(rack.PlantaView, HeaderBlockRole.BasePlate, rack.Boundary).Count);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheFormedReinforcedDerivedPostKeepsItsBom(bool pushBack)
        {
            var rack = Build(pushBack, FrameConstruction.Formed);
            var component = Reinforced(rack);

            Assert.Equal(2, component.Pieces.Count(piece => piece.Category == BomBuilder.Post && piece.ProfileId == rack.PostId));
            var plate = Assert.Single(component.Pieces, piece => piece.Category == BomBuilder.BasePlate);
            Assert.Equal(rack.PlateId, plate.ProfileId);
            Assert.Equal(2, plate.Quantity);
        }
    }
}
