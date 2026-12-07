using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.RackFrames;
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
    /// I-72 — decisions §38 (the Owner, after the smoke on 5b44125b: «En el intermedio, se debe de corregir llevándolo al inicio
    /// del poste, el orígen»): the intermediate larguero of a REINFORCED DERIVED POST goes on the origin of the post, in a rack of
    /// structural cabeceras as in a formed one.
    /// <para>
    /// Its supports named FIN_POSTE, the point of the formed post. A channel has FIN_PATIN instead, so in a structural rack the
    /// larguero stayed on the boundary between the two separators, where the two flanges meet, while its post stood one flange
    /// before. The formed racks, the post without reinforcement and the posts of the cabeceras are the control: nothing moves there.
    /// </para>
    /// </summary>
    public class StructuralIntermediateBeamAtDerivedPostTests
    {
        private const string Lateral = "LATERAL";
        private const string Planta = "PLANTA";
        private const string Intermediate = DynamicRackDefaults.IntermediateBeamCatalogId;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static double R(double value) => Math.Round(value, 4);

        /// <summary>The load levels of every rack of this file that has one side.</summary>
        private const int Levels = 3;

        // ------------------------------------------------------------------ the racks

        /// <summary>
        /// A rack of one front, with ONE derived post: on its only separator-separator boundary. Four pallets deep it has a
        /// cabecera at each end; eight deep, two more in between.
        /// </summary>
        private sealed class Rack
        {
            public DynamicRackSystem Structure;
            public PushBackSystem PushBack; // null in a Dinámico
            public IReadOnlyList<HeaderBlockInstance> LateralView;
            public IReadOnlyList<IReadOnlyList<HeaderBlockInstance>> Cortes;
            public IReadOnlyList<HeaderBlockInstance> PlantaView;
            public BillOfMaterials Bom;
            public string PostId;
            public double Boundary;
        }

        private static Rack Build(
            bool pushBack, FrameConstruction construction, double peralte = 0.0, bool reinforced = true, int palletsDeep = 4,
            double? reinforcementHeight = null)
        {
            var catalog = Catalog;
            var design = new DynamicRackDesign
            {
                Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg"),
                PalletsDeep = palletsDeep,
                LoadLevels = Levels,
                FirstLevelHeight = 6.0,
                BeamDepth = 4.0,
                HeaderConstruction = construction,
                DerivedPostReinforced = reinforced,
                DerivedPostReinforcementHeight = reinforcementHeight
            };
            if (peralte > 0.0) design.PostPeralte = peralte;

            Rack rack;
            if (pushBack)
            {
                var system = new PushBackResolver(catalog).Resolve(new PushBackDesign { Structure = design });
                rack = new Rack
                {
                    Structure = system.Structure,
                    PushBack = system,
                    LateralView = new PushBackSystemLateralBuilder().Build(system, catalog).Flatten().Instances,
                    Cortes = new PushBackSystemLateralBuilder().Cortes(system, catalog)
                        .Select(corte => (IReadOnlyList<HeaderBlockInstance>)corte.Plan.Flatten().Instances).ToList(),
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
                    Cortes = new DynamicSystemLateralBuilder().Cortes(system, catalog)
                        .Select(corte => (IReadOnlyList<HeaderBlockInstance>)corte.Plan.Flatten().Instances).ToList(),
                    PlantaView = new DynamicSystemPlantaBuilder().Build(system, catalog),
                    Bom = SystemBomBuilder.Build(system, catalog)
                };
            }

            Assert.Equal(construction, rack.Structure.HeaderConstruction);
            Assert.Equal(reinforced, rack.Structure.DerivedPostReinforced);
            rack.PostId = DynamicFrontGeometry.PostId(rack.Structure, catalog);
            rack.Boundary = Assert.Single(rack.Structure.GetDerivedPostOffsets());
            return rack;
        }

        /// <summary>
        /// How far before its boundary the primary profile of a reinforced derived post starts, WRITTEN OUT from
        /// assets/catalogs/connection-layout.csv: these tests do not ask the product where it is. Formed post: FIN_POSTE, 3 in.
        /// Channel: FIN_PATIN, 1.41 in (CPS of 3 in) or 1.584 in (CPS of 4 in).
        /// </summary>
        private static double Written(FrameConstruction construction, double peralte)
            => construction != FrameConstruction.StructuralBolted ? 3.0 : peralte > 3.0 ? 1.584 : 1.41;

        /// <summary>The catalog still says what <see cref="Written"/> says, for the post this rack really has.</summary>
        private static double Checked(Rack rack, FrameConstruction construction, double peralte, string view)
        {
            var written = Written(construction, peralte);
            var structural = construction == FrameConstruction.StructuralBolted;
            if (structural)
            {
                Assert.Equal(peralte > 3.0 ? StructuralHeaderFixtures.FourInchPost : StructuralHeaderFixtures.Post, rack.PostId);
            }

            // The formed rack reads FIN_POSTE on the row of the LATERAL view in every view, as it always did.
            var row = Catalog.ConnectionLayout.FindConnectionLayout(
                rack.PostId, structural ? "FIN_PATIN" : "FIN_POSTE", structural ? view : Lateral);
            Assert.NotNull(row);
            Assert.Equal(R(written), R(row.LocalX));
            return written;
        }

        private static bool At(HeaderBlockInstance item, double x) => Math.Abs(item.ConnectionAnchor.X - x) < 1e-4;

        private static List<HeaderBlockInstance> Posts(IEnumerable<HeaderBlockInstance> view, double x)
            => view.Where(item => item.Role == HeaderBlockRole.Post && At(item, x)).ToList();

        private static List<HeaderBlockInstance> Intermediates(IEnumerable<HeaderBlockInstance> view)
            => view.Where(item => item.Role == HeaderBlockRole.Beam && item.PieceId == Intermediate).ToList();

        /// <summary>The intermediate largueros of the derived post: the ones within one profile of its boundary.</summary>
        private static List<HeaderBlockInstance> AtTheDerivedPost(IEnumerable<HeaderBlockInstance> view, Rack rack, double reach)
            => Intermediates(view).Where(item => Math.Abs(item.ConnectionAnchor.X - rack.Boundary) <= reach + 1e-4).ToList();

        // ------------------------------------------------------------------ the larguero, on the origin of its post

        [Theory]
        [InlineData(false, FrameConstruction.Formed, 0.0)]
        [InlineData(false, FrameConstruction.StructuralBolted, 0.0)] // the channel of 3 in
        [InlineData(false, FrameConstruction.StructuralBolted, 4.0)] // the channel of 4 in
        [InlineData(true, FrameConstruction.Formed, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 4.0)]
        public void TheLateralPutsTheIntermediateLargueroOfAReinforcedDerivedPostOnTheOriginOfThePost(
            bool pushBack, FrameConstruction construction, double peralte)
        {
            var rack = Build(pushBack, construction, peralte);
            var before = Checked(rack, construction, peralte, Lateral);
            var primaryX = rack.Boundary - before;

            // The post is there: the primary profile, one FIN_POSTE or one flange before the boundary.
            Assert.Single(Posts(rack.LateralView, primaryX));

            // And its largueros are on its origin: none on the boundary, none anywhere else near it. One for each level.
            var beams = AtTheDerivedPost(rack.LateralView, rack, before);
            Assert.Equal(Levels, beams.Count);
            Assert.Equal(Levels, beams.Select(beam => R(beam.ConnectionAnchor.Y)).Distinct().Count());
            Assert.All(beams, beam =>
            {
                Assert.Equal(R(primaryX), R(beam.ConnectionAnchor.X));
                Assert.Equal(R(primaryX), R(beam.Insertion.X));
                Assert.False(beam.MirroredX); // the module that ends on that boundary is a separator, not a cabecera
            });
        }

        [Theory]
        [InlineData(false, FrameConstruction.Formed, 0.0)]
        [InlineData(false, FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(false, FrameConstruction.StructuralBolted, 4.0)]
        [InlineData(true, FrameConstruction.Formed, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 4.0)]
        public void ThePlantaPutsTheIntermediateLargueroOfAReinforcedDerivedPostOnTheOriginOfThePost(
            bool pushBack, FrameConstruction construction, double peralte)
        {
            var rack = Build(pushBack, construction, peralte);
            var before = Checked(rack, construction, peralte, Planta);
            var primaryX = rack.Boundary - before;

            Assert.NotEmpty(Posts(rack.PlantaView, primaryX));

            // Seen from above the largueros of every level are one over the other: the planta draws one.
            var beam = Assert.Single(AtTheDerivedPost(rack.PlantaView, rack, before));
            Assert.Equal(R(primaryX), R(beam.ConnectionAnchor.X));
            Assert.False(beam.MirroredX);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheLateralAndThePlantaOfAStructuralRackAgreeOnTheLargueroOfTheDerivedPost(bool pushBack)
        {
            var rack = Build(pushBack, FrameConstruction.StructuralBolted);
            var before = Written(FrameConstruction.StructuralBolted, 0.0);

            var lateral = AtTheDerivedPost(rack.LateralView, rack, before).Select(beam => R(beam.ConnectionAnchor.X)).Distinct().ToList();
            var planta = AtTheDerivedPost(rack.PlantaView, rack, before).Select(beam => R(beam.ConnectionAnchor.X)).Distinct().ToList();

            Assert.Equal(R(rack.Boundary - before), Assert.Single(lateral));
            Assert.Equal(lateral, planta);
        }

        [Theory]
        [InlineData(false, FrameConstruction.Formed)]
        [InlineData(false, FrameConstruction.StructuralBolted)]
        [InlineData(true, FrameConstruction.Formed)]
        [InlineData(true, FrameConstruction.StructuralBolted)]
        public void TheCorteOfEveryPostPutsTheLargueroOnTheOriginOfThePost(bool pushBack, FrameConstruction construction)
        {
            var rack = Build(pushBack, construction);
            var before = Written(construction, 0.0);

            // One front: the corte of each of its two lines of posts.
            Assert.Equal(2, rack.Cortes.Count);
            Assert.All(rack.Cortes, corte =>
            {
                var beams = AtTheDerivedPost(corte, rack, before);
                Assert.Equal(Levels, beams.Count);
                Assert.All(beams, beam => Assert.Equal(R(rack.Boundary - before), R(beam.ConnectionAnchor.X)));
            });
        }

        [Theory]
        [InlineData(FrameConstruction.Formed, 0.0)]
        [InlineData(FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(FrameConstruction.StructuralBolted, 4.0)]
        public void TheLargueroOfOneBedOfAPushBackIsOnTheOriginOfThePost(FrameConstruction construction, double peralte)
        {
            // The beds of a rack of two sides are asked one by one, each with its front: the same supports, by the other door.
            var rack = Build(true, construction, peralte);
            var before = Written(construction, peralte);
            var front = Assert.Single(rack.Structure.Fronts);

            var bed = new PushBackIntermediateBeamLateralBuilder().BuildFor(rack.PushBack, Catalog, front, new[] { 2 });

            var beam = Assert.Single(AtTheDerivedPost(bed, rack, before));
            Assert.Equal(R(rack.Boundary - before), R(beam.ConnectionAnchor.X));
            Assert.False(beam.MirroredX);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AReinforcementThatStopsBelowTheTopLeavesEveryLargueroOnTheOriginOfThePost(bool pushBack)
        {
            // The reinforcement covers the foot of the post; the primary channel is the whole post, and the larguero of every
            // level is on it, also above the end of the reinforcement.
            var rack = Build(pushBack, FrameConstruction.StructuralBolted, reinforcementHeight: 60.0);
            Assert.Equal(60.0, rack.Structure.DerivedPostReinforcementHeight);
            var before = Written(FrameConstruction.StructuralBolted, 0.0);

            var beams = AtTheDerivedPost(rack.LateralView, rack, before);
            Assert.Equal(Levels, beams.Count);
            Assert.Contains(beams, beam => beam.ConnectionAnchor.Y > 60.0);
            Assert.All(beams, beam => Assert.Equal(R(rack.Boundary - before), R(beam.ConnectionAnchor.X)));
        }

        // ------------------------------------------------------------------ the height follows the bed

        [Theory]
        [InlineData(FrameConstruction.Formed, 0.0)]
        [InlineData(FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(FrameConstruction.StructuralBolted, 4.0)]
        public void TheLargueroOfTheDerivedPostOfADinamicoSitsOnTheBedAtItsContact(FrameConstruction construction, double peralte)
        {
            var catalog = Catalog;
            var rack = Build(false, construction, peralte);
            var before = Written(construction, peralte);
            var primaryX = rack.Boundary - before;

            // The contact of the larguero with the rail, in its own block: the left one, because it is not mirrored.
            var mate = catalog.ConnectionLayout.FindConnectionLayout(
                Intermediate, DynamicRackDefaults.IntermediateBeamLeftBedMatePoint, Lateral);
            Assert.NotNull(mate);

            var axes = DynamicFlowBedGeometry.Resolve(rack.Structure, catalog);
            Assert.Equal(3, axes.Count);
            var expected = axes.Select(axis => R(axis.RailOriginYAt(primaryX + mate.LocalX) - mate.LocalY)).OrderBy(y => y).ToList();

            var beams = AtTheDerivedPost(rack.LateralView, rack, before);
            Assert.Equal(expected, beams.Select(beam => R(beam.ConnectionAnchor.Y)).OrderBy(y => y).ToList());

            // The bed is inclined: one profile before the boundary is not the height of the boundary.
            var onTheBoundary = axes.Select(axis => R(axis.RailOriginYAt(rack.Boundary + mate.LocalX) - mate.LocalY)).OrderBy(y => y).ToList();
            Assert.NotEqual(onTheBoundary, expected);
        }

        [Theory]
        [InlineData(false, FrameConstruction.Formed, 0.0)]
        [InlineData(false, FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(false, FrameConstruction.StructuralBolted, 4.0)]
        [InlineData(true, FrameConstruction.Formed, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 4.0)]
        public void TheLarguerosOfOneHandOfALevelLieOnOneInclinedLine(bool pushBack, FrameConstruction construction, double peralte)
        {
            // Asked without the product: the bed is straight, so the origins of the largueros of one hand of one level are on one
            // line. A larguero moved along the fondo that kept the height of its boundary would leave that line.
            var rack = Build(pushBack, construction, peralte, palletsDeep: 8);
            var before = Written(construction, peralte);

            // The largueros drawn as they are: the one of the derived post, one profile before its boundary, and the ones of
            // the cabeceras that start on a boundary, on it.
            var unmirrored = Intermediates(rack.LateralView).Where(beam => !beam.MirroredX).ToList();
            var xs = unmirrored.Select(beam => R(beam.ConnectionAnchor.X)).Distinct().OrderBy(x => x).ToList();
            Assert.Equal(4, xs.Count);
            Assert.Contains(R(rack.Boundary - before), xs);
            Assert.DoesNotContain(R(rack.Boundary), xs);

            var columns = xs
                .Select(x => unmirrored
                    .Where(beam => At(beam, x))
                    .Select(beam => beam.ConnectionAnchor.Y)
                    .OrderBy(y => y)
                    .ToList())
                .ToList();
            Assert.All(columns, column => Assert.Equal(Levels, column.Count));

            for (var level = 0; level < Levels; level++)
            {
                var slopes = Enumerable.Range(1, xs.Count - 1)
                    .Select(index => (columns[index][level] - columns[index - 1][level]) / (xs[index] - xs[index - 1]))
                    .ToList();
                Assert.True(Math.Abs(slopes[0]) > 1e-3, "the bed is inclined");
                Assert.All(slopes, slope => Assert.Equal(slopes[0], slope, 6));
            }
        }

        // ------------------------------------------------------------------ a rack of two sides: the mirrored beds

        /// <summary>A Push Back of two sides, four pallets deep each: one derived post on each side.</summary>
        private sealed class TwoSided
        {
            public IReadOnlyList<HeaderBlockInstance> LateralView;
            public IReadOnlyList<HeaderBlockInstance> PlantaView;
            public double BoundaryA;
            public double BoundaryB;
        }

        private const int TwoSidedLevels = 2;

        private static TwoSided BuildTwoSided(
            FrameConstruction construction, PushBackCellTopology topology, PushBackRunDirection direction)
        {
            var catalog = Catalog;
            var state = new PushBackCompositeEditorState();
            state.SideA.LoadNew();
            state.SetSlotCount(1);
            state.SetSideBPresent(true);
            state.SetSlotPresent(PushBackSide.B, 0, true);
            foreach (var side in new[] { PushBackSide.A, PushBackSide.B })
            {
                var matrix = state.Of(side).Structure;
                for (var index = 0; index < matrix.Count; index++)
                {
                    matrix.Fronts[index].PalletsDeep = 4;
                    state.Of(side).AdjustLevels(index, TwoSidedLevels - matrix.Fronts[index].LoadLevels);
                }
            }

            state.SetDefaults(topology, direction);

            var inputs = PushBackEditorInputs.NewDesign();
            inputs.Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg");
            inputs.PalletsDeep = 4;
            inputs.HeaderConstruction = construction;
            foreach (var selection in new PushBackSafetyAuthority(catalog).Defaults())
            {
                inputs.SafetySelections.Add(selection);
            }

            var computation = new PushBackCompositeEditorAssembler(catalog).Build(state, inputs, catalog);
            Assert.NotNull(computation.System);
            var system = computation.System;
            Assert.Equal(construction, system.Structure.HeaderConstruction);
            Assert.True(system.Structure.DerivedPostReinforced);

            var boundaries = system.Structure.GetDerivedPostOffsets().OrderBy(x => x).ToList();
            Assert.Equal(2, boundaries.Count);
            return new TwoSided
            {
                LateralView = new PushBackSystemLateralBuilder().Build(system, catalog).Flatten().Instances,
                PlantaView = new PushBackSystemPlantaBuilder().Build(system, catalog),
                BoundaryA = boundaries[0],
                BoundaryB = boundaries[1]
            };
        }

        [Theory]
        // Encontradas: the bed of side B is the bed of side A, mirrored.
        [InlineData(FrameConstruction.Formed, PushBackCellTopology.Encontradas, PushBackRunDirection.AToB, false, true)]
        [InlineData(FrameConstruction.StructuralBolted, PushBackCellTopology.Encontradas, PushBackRunDirection.AToB, false, true)]
        // Corrida from A to B: one bed over the two sides, drawn as it is.
        [InlineData(FrameConstruction.Formed, PushBackCellTopology.Corrida, PushBackRunDirection.AToB, false, false)]
        [InlineData(FrameConstruction.StructuralBolted, PushBackCellTopology.Corrida, PushBackRunDirection.AToB, false, false)]
        // Corrida from B to A: that bed, mirrored.
        [InlineData(FrameConstruction.Formed, PushBackCellTopology.Corrida, PushBackRunDirection.BToA, true, true)]
        [InlineData(FrameConstruction.StructuralBolted, PushBackCellTopology.Corrida, PushBackRunDirection.BToA, true, true)]
        public void AMirroredBedOfATwoSidedPushBackPutsItsLargueroAsFarAfterTheBoundary(
            FrameConstruction construction, PushBackCellTopology topology, PushBackRunDirection direction,
            bool mirroredOnA, bool mirroredOnB)
        {
            // Decisions §39. A bed drawn as it is puts the larguero one profile BEFORE the boundary of the derived post, on the
            // origin of the primary profile. A bed drawn mirrored is its mirror image: one profile AFTER, mirrored. The formed
            // rack always did this; the structural one now does the same with its flange, and lands on the origin of a channel.
            var rack = BuildTwoSided(construction, topology, direction);
            var reach = Written(construction, 0.0);

            foreach (var (boundary, mirrored) in new[] { (rack.BoundaryA, mirroredOnA), (rack.BoundaryB, mirroredOnB) })
            {
                var expected = mirrored ? boundary + reach : boundary - reach;

                var lateral = Intermediates(rack.LateralView)
                    .Where(beam => Math.Abs(beam.ConnectionAnchor.X - boundary) <= reach + 1e-4).ToList();
                Assert.Equal(TwoSidedLevels, lateral.Count);
                Assert.All(lateral, beam =>
                {
                    Assert.Equal(R(expected), R(beam.ConnectionAnchor.X));
                    Assert.Equal(mirrored, beam.MirroredX);
                });

                var planta = Assert.Single(Intermediates(rack.PlantaView)
                    .Where(beam => Math.Abs(beam.ConnectionAnchor.X - boundary) <= reach + 1e-4));
                Assert.Equal(R(expected), R(planta.ConnectionAnchor.X));
                Assert.Equal(mirrored, planta.MirroredX);

                // In a structural rack that line is the origin of a channel of the pair, of the hand of the larguero: the
                // primary one for a bed drawn as it is, the one drawn mirrored for a mirrored bed.
                if (construction == FrameConstruction.StructuralBolted)
                {
                    var channel = Assert.Single(Posts(rack.LateralView, expected));
                    Assert.Equal(mirrored, channel.MirroredX);
                }
            }
        }

        // ------------------------------------------------------------------ what does not move

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheLargueroOfAStructuralDerivedPostWithoutReinforcementStaysOnItsBoundary(bool pushBack)
        {
            var rack = Build(pushBack, FrameConstruction.StructuralBolted, reinforced: false);

            // The channel is on the boundary, and its largueros with it, in the two views.
            Assert.Single(Posts(rack.LateralView, rack.Boundary));
            var lateral = AtTheDerivedPost(rack.LateralView, rack, 1.584);
            Assert.NotEmpty(lateral);
            Assert.All(lateral, beam => Assert.Equal(R(rack.Boundary), R(beam.ConnectionAnchor.X)));

            var planta = AtTheDerivedPost(rack.PlantaView, rack, 1.584);
            Assert.NotEmpty(planta);
            Assert.All(planta, beam => Assert.Equal(R(rack.Boundary), R(beam.ConnectionAnchor.X)));
        }

        [Theory]
        [InlineData(false, FrameConstruction.Formed)]
        [InlineData(false, FrameConstruction.StructuralBolted)]
        [InlineData(true, FrameConstruction.Formed)]
        [InlineData(true, FrameConstruction.StructuralBolted)]
        public void TheLarguerosOfThePostsOfTheCabecerasStayOnTheirBoundaries(bool pushBack, FrameConstruction construction)
        {
            var rack = Build(pushBack, construction);
            var before = Written(construction, 0.0);
            var modules = rack.Structure.Modules.Where(module => module.Length > 0.0).ToList();

            // Every boundary with a cabecera on one of its sides: the post of that cabecera has its origin there.
            var ofCabeceras = Enumerable.Range(1, modules.Count - 1)
                .Where(index => modules[index - 1].IsHeader || modules[index].IsHeader)
                .Select(index => R(modules[index].StartX))
                .ToList();
            Assert.NotEmpty(ofCabeceras);

            var others = Intermediates(rack.LateralView)
                .Where(beam => Math.Abs(beam.ConnectionAnchor.X - rack.Boundary) > before + 1e-4)
                .Select(beam => R(beam.ConnectionAnchor.X))
                .Distinct()
                .ToList();
            Assert.NotEmpty(others);
            Assert.All(others, x => Assert.Contains(x, ofCabeceras));

            // A Dinámico supports its bed on every one of them.
            if (!pushBack)
            {
                Assert.Equal(ofCabeceras.OrderBy(x => x), others.OrderBy(x => x));
            }
        }

        [Theory]
        [InlineData(false, FrameConstruction.Formed)]
        [InlineData(false, FrameConstruction.StructuralBolted)]
        [InlineData(true, FrameConstruction.Formed)]
        [InlineData(true, FrameConstruction.StructuralBolted)]
        public void TheBomBuysTheIntermediateLarguerosTheLateralDraws(bool pushBack, FrameConstruction construction)
        {
            var rack = Build(pushBack, construction);

            var drawn = Intermediates(rack.LateralView).Count;
            var bought = rack.Bom.Lines.Where(line => line.ProfileId == Intermediate).Sum(line => line.Quantity);

            Assert.True(drawn > 0);
            Assert.Equal(drawn, bought);
        }

        // ------------------------------------------------------------------ the point, asked to the authority

        [Fact]
        public void TheAuthorityNamesThePointOfThePostOfEachConstruction()
        {
            Assert.Equal("FIN_POSTE", HeaderConstructionRules.For(FrameConstruction.Formed).ReinforcedPostMatePoint);
            Assert.Equal("FIN_PATIN", HeaderConstructionRules.For(FrameConstruction.StructuralBolted).ReinforcedPostMatePoint);
        }

        [Theory]
        [InlineData(FrameConstruction.Formed, 0.0)]
        [InlineData(FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(FrameConstruction.StructuralBolted, 4.0)]
        public void TheSupportsAreToldWhereThePrimaryProfileOfThePostOfTheirRackStarts(FrameConstruction construction, double peralte)
        {
            var rack = Build(false, construction, peralte);

            var mate = DynamicDerivedPostGeometry.PrimaryMate(rack.Structure, Catalog, rack.PostId);

            Assert.Equal(R(Written(construction, peralte)), R(mate.X));
            Assert.Equal(0.0, R(mate.Y));

            // No rack, no point: the caller keeps its boundary.
            var none = DynamicDerivedPostGeometry.PrimaryMate(null, Catalog, rack.PostId);
            Assert.Equal(0.0, none.X);
            Assert.Equal(0.0, none.Y);
        }

        [Theory]
        [InlineData(StructuralHeaderFixtures.Post, 1.41)]
        [InlineData(StructuralHeaderFixtures.FourInchPost, 1.584)]
        public void TheCatalogGivesTheFlangeOfAChannelTheSameReachInItsLateralAndItsPlanta(string postId, double written)
        {
            // The supports read the row of the lateral for every view, as the formed rack always did. The planta places its
            // channels with the row of the planta. The larguero and its channel agree in the planta while these two rows do.
            var lateral = Catalog.ConnectionLayout.FindConnectionLayout(postId, "FIN_PATIN", Lateral);
            var planta = Catalog.ConnectionLayout.FindConnectionLayout(postId, "FIN_PATIN", Planta);

            Assert.NotNull(lateral);
            Assert.NotNull(planta);
            Assert.Equal(written, R(lateral.LocalX));
            Assert.Equal(written, R(planta.LocalX));
            Assert.Equal(0.0, R(lateral.LocalY));
        }

        // ------------------------------------------------------------------ nobody names the point of the formed post again

        [Fact]
        public void OnlyTheFormedPostItselfNamesFinPosteInTheSystemFiles()
        {
            // The supports of the intermediate largueros named FIN_POSTE themselves, and a structural rack paid for it. The two files
            // that still name it place the FORMED derived post, in the branch of the formed rack. A new one asks
            // HeaderConstructionRules for the point of the post of its construction.
            var systems = Path.Combine(Application(), "Systems");
            var naming = Directory.EnumerateFiles(systems, "*.cs", SearchOption.AllDirectories)
                .Where(file => Strip(File.ReadAllText(file)).Contains("\"FIN_POSTE\"", StringComparison.Ordinal))
                .Select(file => Path.GetRelativePath(systems, file).Replace('\\', '/'))
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();

            Assert.Equal(new[] { "Dynamic/DynamicSystemLateralBuilder.cs", "Dynamic/DynamicSystemPlantaBuilder.cs" }, naming);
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

        private static string Strip(string source)
            => Regex.Replace(Regex.Replace(source, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline), @"//[^\r\n]*", string.Empty);
    }
}
