using System;
using System.Collections.Generic;
using System.Linq;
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
    /// I-72 A-14 — decisions §41 (the Owner, after the smoke of the largueros: «Funciona bien para intermedios, pero para el de
    /// salida no creo»; and to the question of the session, «Sí, al origen»): the high-end larguero of a Push Back bed that ENDS on
    /// a reinforced derived post of a rack of structural cabeceras goes on the ORIGIN of that post, where its intermediate
    /// largueros already go (decisions §38).
    /// <para>
    /// It stood on the boundary between the two separators. In a formed rack the reinforcement of the post starts there and the
    /// larguero stands on it; in a structural rack the two channels meet there flange to flange, so the larguero covered the
    /// reinforcement channel and stuck out of the pair. The formed rack, the post without reinforcement and the beds that end on
    /// a post of a cabecera are the control: nothing moves there. Neither does the commercial length of the bed, nor its supports.
    /// </para>
    /// </summary>
    public class StructuralHighEndBeamAtDerivedPostTests
    {
        private const string HighBeam = PushBackDefaults.HighEndBeamCatalogId;
        private const string Intermediate = DynamicRackDefaults.IntermediateBeamCatalogId;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static double R(double value) => Math.Round(value, 4);

        /// <summary>
        /// How far before its boundary the primary profile of a reinforced derived post starts, WRITTEN OUT from
        /// assets/catalogs/connection-layout.csv: these tests do not ask the product where it is. Formed post: FIN_POSTE, 3 in.
        /// Channel: FIN_PATIN, 1.41 in (CPS of 3 in) or 1.584 in (CPS of 4 in).
        /// </summary>
        private static double Written(FrameConstruction construction, double peralte)
            => construction != FrameConstruction.StructuralBolted ? 3.0 : peralte > 3.0 ? 1.584 : 1.41;

        /// <summary>The catalog still says what <see cref="Written"/> says, for the post this rack really has.</summary>
        private static double Checked(DynamicRackSystem structure, FrameConstruction construction, double peralte)
        {
            var written = Written(construction, peralte);
            var structural = construction == FrameConstruction.StructuralBolted;
            var postId = DynamicFrontGeometry.PostId(structure, Catalog);
            if (structural)
            {
                Assert.Equal(peralte > 3.0 ? StructuralHeaderFixtures.FourInchPost : StructuralHeaderFixtures.Post, postId);
            }

            var row = Catalog.ConnectionLayout.FindConnectionLayout(postId, structural ? "FIN_PATIN" : "FIN_POSTE", "LATERAL");
            Assert.NotNull(row);
            Assert.Equal(R(written), R(row.LocalX));
            return written;
        }

        // ------------------------------------------------------------------ the racks

        /// <summary>The levels of the ladder: level N is a bed of N + 2 fondos.</summary>
        private const int LadderLevels = 6;

        /// <summary>The level of the ladder whose bed, of four fondos, ends on the derived post.</summary>
        private const int OnTheDerivedPost = 2;

        /// <summary>
        /// The rack the Owner measured in I-42: a structure of EIGHT fondos with one bed per level, from three to eight fondos
        /// deep. Its only derived post stands after the fourth position, so the bed of four fondos ends on it and the other five
        /// end on a post of a cabecera.
        /// </summary>
        private static PushBackSystem Ladder(FrameConstruction construction, double peralte = 0.0, bool reinforced = true)
        {
            var state = new PushBackEditorState();
            var inputs = state.LoadNew();
            inputs.Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg");
            inputs.PalletsDeep = 8;
            inputs.HeaderConstruction = construction;
            inputs.DerivedPostReinforced = reinforced;
            if (peralte > 0.0)
            {
                inputs.PostPeralte = peralte;
            }

            state.SetFrontCount(1);
            state.Structure.Fronts[0].LoadLevels = LadderLevels;
            state.Structure.Fronts[0].PalletsDeep = 8;
            state.AdjustLevels(0, 0);
            for (var level = 0; level < LadderLevels; level++)
            {
                state.ToggleCell(0, level, false);
                state.ApplyPalletsDeep(level + 3, DynamicRackCellScope.Cell);
            }

            var computation = new PushBackEditorDesignAssembler(Catalog).Build(state, inputs);
            Assert.True(computation.IsValid, computation.Error);
            var system = computation.System;
            Assert.Equal(construction, system.Structure.HeaderConstruction);
            Assert.Equal(reinforced, system.Structure.DerivedPostReinforced);
            for (var level = 1; level <= LadderLevels; level++)
            {
                Assert.Equal(level + 2, system.EffectivePalletsDeepAt(0, level - 1));
            }

            return system;
        }

        private const int TwoSidedLevels = 2;

        /// <summary>A Push Back of two sides, one slot, <paramref name="deep"/> fondos on each side.</summary>
        private static PushBackSystem TwoSided(
            FrameConstruction construction, PushBackCellTopology topology, PushBackRunDirection direction, int deep,
            Action<PushBackCompositeEditorState> cells)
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
                    matrix.Fronts[index].PalletsDeep = deep;
                    state.Of(side).AdjustLevels(index, TwoSidedLevels - matrix.Fronts[index].LoadLevels);
                }
            }

            state.SetDefaults(topology, direction);
            cells(state);

            var inputs = PushBackEditorInputs.NewDesign();
            inputs.Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg");
            inputs.PalletsDeep = deep;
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
            return system;
        }

        // ------------------------------------------------------------------ the views

        private static IReadOnlyList<HeaderBlockInstance> Cut(PushBackSystem system, int postIndex = 0)
            => new PushBackSystemLateralBuilder().Build(system, Catalog, postIndex).Flatten().Instances;

        /// <summary>Every lateral cut of the rack: among them each bed shows, whatever its depth.</summary>
        private static IReadOnlyList<HeaderBlockInstance> Cuts(PushBackSystem system)
            => Enumerable.Range(0, system.Structure.Fronts.Count + 1).SelectMany(postIndex => Cut(system, postIndex)).ToList();

        private static IReadOnlyList<HeaderBlockInstance> Planta(PushBackSystem system)
            => new PushBackSystemPlantaBuilder().BuildPlan(system, Catalog).Flatten().Instances;

        private static bool At(HeaderBlockInstance item, double x) => Math.Abs(item.ConnectionAnchor.X - x) < 1e-4;

        private static List<HeaderBlockInstance> Posts(IEnumerable<HeaderBlockInstance> view, double x)
            => view.Where(item => item.Role == HeaderBlockRole.Post && At(item, x)).ToList();

        private static List<HeaderBlockInstance> Beams(IEnumerable<HeaderBlockInstance> view, string pieceId)
            => view.Where(item => item.Role == HeaderBlockRole.Beam && item.PieceId == pieceId).ToList();

        /// <summary>The largueros of <paramref name="pieceId"/> within <paramref name="reach"/> of a boundary.</summary>
        private static List<HeaderBlockInstance> Near(
            IEnumerable<HeaderBlockInstance> view, string pieceId, double boundary, double reach)
            => Beams(view, pieceId).Where(item => Math.Abs(item.ConnectionAnchor.X - boundary) <= reach + 1e-4).ToList();

        // ------------------------------------------------------------------ the rule, per construction

        [Fact]
        public void OnlyTheStructuralConstructionPutsTheLargueroDeSalidaOnTheOriginOfADerivedPost()
        {
            Assert.False(HeaderConstructionRules.Formed.HighEndBeamOnDerivedPostOrigin);
            Assert.True(HeaderConstructionRules.StructuralBolted.HighEndBeamOnDerivedPostOrigin);
            Assert.False(HeaderConstructionRules.For(FrameConstruction.Formed).HighEndBeamOnDerivedPostOrigin);
            Assert.True(HeaderConstructionRules.For(FrameConstruction.StructuralBolted).HighEndBeamOnDerivedPostOrigin);
        }

        /// <summary>
        /// The authority, asked directly: it answers the boundary everywhere but on a reinforced derived post of a structural
        /// rack. A boundary where a cabecera stands, one in the middle of a module and a rack with nothing to ask are the control.
        /// </summary>
        [Fact]
        public void TheAuthorityAnswersTheBoundaryEverywhereButOnAReinforcedDerivedPostOfAStructuralRack()
        {
            var structural = Ladder(FrameConstruction.StructuralBolted).Structure;
            var written = Checked(structural, FrameConstruction.StructuralBolted, 0.0);
            var boundary = Assert.Single(structural.GetDerivedPostOffsets());

            Assert.Equal(R(boundary - written), R(PushBackHighEndBeamGeometry.OriginX(structural, Catalog, boundary)));
            foreach (var module in structural.Modules.Where(module => Math.Abs(module.EndX - boundary) > 1e-4))
            {
                Assert.Equal(module.EndX, PushBackHighEndBeamGeometry.OriginX(structural, Catalog, module.EndX));
            }

            Assert.Equal(boundary - 1.0, PushBackHighEndBeamGeometry.OriginX(structural, Catalog, boundary - 1.0));
            Assert.Equal(boundary, PushBackHighEndBeamGeometry.OriginX(null, Catalog, boundary));

            var formed = Ladder(FrameConstruction.Formed).Structure;
            Assert.Equal(boundary, PushBackHighEndBeamGeometry.OriginX(formed, Catalog, boundary));
            var plain = Ladder(FrameConstruction.StructuralBolted, reinforced: false).Structure;
            Assert.Equal(boundary, PushBackHighEndBeamGeometry.OriginX(plain, Catalog, boundary));
        }

        // ------------------------------------------------------------------ A14-INV-01: the larguero, on the origin of its post

        [Theory]
        [InlineData(0.0)] // the channel of 3 in
        [InlineData(4.0)] // the channel of 4 in
        public void TheLargueroDeSalidaOfABedThatEndsOnTheReinforcedDerivedPostGoesOnTheOriginOfThePost(double peralte)
        {
            var system = Ladder(FrameConstruction.StructuralBolted, peralte);
            var structure = system.Structure;
            var written = Checked(structure, FrameConstruction.StructuralBolted, peralte);
            var boundary = Assert.Single(structure.GetDerivedPostOffsets());
            // The bed of four fondos ends on that boundary: that is its identity, and it does not move.
            Assert.Equal(R(boundary), R(PushBackCellDepth.RearX(system, structure.Fronts[0], OnTheDerivedPost)));

            var cut = Cut(system);
            var salida = Assert.Single(Near(cut, HighBeam, boundary, written));

            // One flange before the boundary, not on it.
            Assert.Equal(R(boundary - written), R(salida.ConnectionAnchor.X));
            Assert.Equal(R(boundary - written), R(salida.Insertion.X));
            Assert.False(salida.MirroredX);

            // That line is the origin of the primary channel of the pair, the one drawn as it is.
            var channel = Assert.Single(Posts(cut, boundary - written));
            Assert.False(channel.MirroredX);
            var reinforcement = Assert.Single(Posts(cut, boundary + written));
            Assert.True(reinforcement.MirroredX);
            Assert.Empty(Posts(cut, boundary));

            // And it is where the intermediate largueros of that post go: the ones of the four deeper beds.
            var intermediates = Near(cut, Intermediate, boundary, written);
            Assert.Equal(4, intermediates.Count);
            Assert.All(intermediates, beam =>
            {
                Assert.Equal(R(salida.ConnectionAnchor.X), R(beam.ConnectionAnchor.X));
                Assert.Equal(salida.MirroredX, beam.MirroredX);
            });
        }

        // ------------------------------------------------------------------ A14-INV-05: what does not move

        [Fact]
        public void InAFormedRackTheLargueroDeSalidaStaysOnTheBoundaryOnTheReinforcement()
        {
            var system = Ladder(FrameConstruction.Formed);
            var written = Checked(system.Structure, FrameConstruction.Formed, 0.0);
            var boundary = Assert.Single(system.Structure.GetDerivedPostOffsets());

            var cut = Cut(system);
            var salida = Assert.Single(Near(cut, HighBeam, boundary, written));

            Assert.Equal(R(boundary), R(salida.ConnectionAnchor.X));
            Assert.False(salida.MirroredX);
            // The post starts one FIN_POSTE before and its reinforcement on the boundary, where the larguero stands.
            Assert.Single(Posts(cut, boundary - written));
            Assert.Single(Posts(cut, boundary));
            Assert.All(Near(cut, Intermediate, boundary, written), beam => Assert.Equal(R(boundary - written), R(beam.ConnectionAnchor.X)));
        }

        [Fact]
        public void WithoutReinforcementTheLargueroDeSalidaStaysOnTheBoundaryWithItsChannel()
        {
            var system = Ladder(FrameConstruction.StructuralBolted, reinforced: false);
            var written = Checked(system.Structure, FrameConstruction.StructuralBolted, 0.0);
            var boundary = Assert.Single(system.Structure.GetDerivedPostOffsets());

            var cut = Cut(system);
            var salida = Assert.Single(Near(cut, HighBeam, boundary, written));

            Assert.Equal(R(boundary), R(salida.ConnectionAnchor.X));
            Assert.False(salida.MirroredX);
            // One channel, on the boundary, and the larguero with it.
            Assert.Single(Posts(cut, boundary));
            Assert.Empty(Posts(cut, boundary - written));
            Assert.Empty(Posts(cut, boundary + written));
        }

        [Theory]
        [InlineData(FrameConstruction.Formed)]
        [InlineData(FrameConstruction.StructuralBolted)]
        public void TheBedsThatEndOnAPostOfACabeceraKeepTheirLargueroDeSalidaOnThatPost(FrameConstruction construction)
        {
            var system = Ladder(construction);
            var structure = system.Structure;
            var cut = Cut(system);

            foreach (var level in Enumerable.Range(1, LadderLevels).Where(level => level != OnTheDerivedPost))
            {
                var rearX = PushBackCellDepth.RearX(system, structure.Fronts[0], level);
                Assert.DoesNotContain(structure.GetDerivedPostOffsets(), offset => Math.Abs(offset - rearX) < 1e-4);

                // Exactly on the boundary, which is the origin of the post of the cabecera, with the hand of that post.
                var salida = Assert.Single(Near(cut, HighBeam, rearX, 0.0));
                var post = Assert.Single(Posts(cut, rearX));
                Assert.Equal(post.MirroredX, salida.MirroredX);
            }

            // The planta collapses the levels: it draws the larguero of the deepest bed, at the end of the rack.
            var planta = Assert.Single(Beams(Planta(system), HighBeam));
            Assert.Equal(R(structure.TotalLength), R(planta.ConnectionAnchor.X));
        }

        // ------------------------------------------------------------------ A14-INV-04: the hand

        [Fact]
        public void TheHandOfEveryLargueroDeSalidaIsTheOneOfAFormedRackAndTheOneOfTheIntermediateOnThatBoundary()
        {
            List<bool> Hands(FrameConstruction construction)
            {
                var system = Ladder(construction);
                var reach = Written(construction, 0.0);
                var cut = Cut(system);
                return Enumerable.Range(1, LadderLevels)
                    .Select(level => PushBackCellDepth.RearX(system, system.Structure.Fronts[0], level))
                    .Select(rearX => Assert.Single(Near(cut, HighBeam, rearX, reach)).MirroredX)
                    .ToList();
            }

            var structural = Hands(FrameConstruction.StructuralBolted);

            Assert.Equal(Hands(FrameConstruction.Formed), structural);
            // Written out: beds of 3, 4, 5, 6, 7 and 8 fondos. Mirrored where a cabecera ends on that boundary.
            Assert.Equal(new[] { true, false, false, true, false, true }, structural);

            // The one on the derived post: the module that ends there is a separator, so the larguero is drawn as it is.
            var structure = Ladder(FrameConstruction.StructuralBolted).Structure;
            var boundary = Assert.Single(structure.GetDerivedPostOffsets());
            var ending = Assert.Single(structure.Modules, module => Math.Abs(module.EndX - boundary) < 1e-4);
            Assert.False(ending.IsHeader);
            Assert.Equal(DynamicIntermediateBeamGeometry.HandAtBoundary(ending), structural[OnTheDerivedPost - 1]);
        }

        // ------------------------------------------------------------------ A14-INV-07: the elevations read the same X

        [Theory]
        [InlineData(0.0)]
        [InlineData(4.0)]
        public void TheHighContactOfTheBedIsMeasuredFromTheNewOriginAndItsLargueroStaysOnTheGridOfThePost(double peralte)
        {
            var system = Ladder(FrameConstruction.StructuralBolted, peralte);
            var structure = system.Structure;
            var front = structure.Fronts[0];
            var written = Checked(structure, FrameConstruction.StructuralBolted, peralte);
            var boundary = Assert.Single(structure.GetDerivedPostOffsets());

            var cell = PushBackElevations.Resolve(system, Catalog, front)[OnTheDerivedPost];
            var salida = Assert.Single(Near(Cut(system), HighBeam, boundary, written));

            // The larguero is drawn at the elevation the authority chose for it.
            Assert.Equal(R(cell.RearInsertion), R(salida.Insertion.Y));

            // The contact of the bed is the edge of that larguero, placed on the origin of the post: not one flange behind.
            var hand = DynamicLoadBeamGeometry.Placements(structure, front)
                .First(placement => placement.IsEntrance && placement.LevelNumber == OnTheDerivedPost).MirroredX;
            var contact = PushBackLoadBeamGeometry.RearBeamTangencyPointWorld(
                Catalog, HighBeam, boundary - written, cell.RearInsertion, hand);
            Assert.True(contact.HasValue);
            Assert.Equal(R(contact.Value.X), R(cell.RearContact.X));
            Assert.Equal(R(contact.Value.Y), R(cell.RearContact.Y));

            // And the larguero is still on a hole of the post: a whole number of pitches above the base of the grid.
            var steps = (cell.RearInsertion - PushBackTroquelGrid.Base(structure, Catalog)) / PushBackTroquelGrid.Pitch(structure);
            Assert.Equal(Math.Round(steps), steps, 6);
            Assert.True(cell.RearContact.Y > cell.LowContact.Y, "the bed still rises toward its high end");
        }

        // ------------------------------------------------------------------ A14-INV-06: the bed, its supports and the BOM

        [Theory]
        [InlineData(FrameConstruction.Formed)]
        [InlineData(FrameConstruction.StructuralBolted)]
        public void TheCommercialLengthOfTheBedItsSupportsAndTheBomAreTheOnesOfTheModuleGrid(FrameConstruction construction)
        {
            var system = Ladder(construction);
            var structure = system.Structure;
            var front = structure.Fronts[0];
            var boundary = Assert.Single(structure.GetDerivedPostOffsets());

            // Written out: the structure of eight fondos, 54 in for the first and the last module and 48 in for the others.
            Assert.Equal(198.0, R(boundary));
            Assert.Equal(198.0, R(PushBackCellDepth.RearX(system, front, OnTheDerivedPost)));
            Assert.Equal(198.0, R(PushBackCellDepth.BedLength(system, front, OnTheDerivedPost)));

            // The bed of four fondos stands on the three boundaries it crosses, and on none at its own end.
            var supports = new PushBackIntermediateBeamLateralBuilder()
                .BuildFor(system, Catalog, front, new[] { OnTheDerivedPost })
                .Select(beam => R(beam.ConnectionAnchor.X)).OrderBy(x => x).ToList();
            Assert.Equal(new[] { 54.0, 102.0, 150.0 }, supports);

            // The BOM: one bed per level, each of the length of its cell, and one larguero de salida per level.
            var bom = PushBackBomBuilder.Build(system, Catalog);
            var beds = bom.Components.Where(component => component.Category == SystemBomBuilder.Cama)
                .OrderBy(component => component.Length)
                .Select(component => (R(component.Length), component.Quantity)).ToList();
            Assert.Equal(new[] { (150.0, 1), (198.0, 1), (246.0, 1), (294.0, 1), (342.0, 1), (396.0, 1) }, beds);
            Assert.Equal(LadderLevels, bom.Lines.Where(line => line.ProfileId == HighBeam).Sum(line => line.Quantity));
        }

        // ------------------------------------------------------------------ A14-INV-02: the bed that is drawn mirrored

        [Theory]
        [InlineData(FrameConstruction.Formed)]
        [InlineData(FrameConstruction.StructuralBolted)]
        public void TheShortBedsOfATwoSidedRackPutTheirLargueroOnTheChannelOfTheirOwnHand(FrameConstruction construction)
        {
            // Encontradas, four fondos on each side: one derived post on each side, after its second position. The first level
            // of each side is a bed of two fondos, so it ends on that post. The bed of side B is the one of side A, mirrored.
            var system = TwoSided(construction, PushBackCellTopology.Encontradas, PushBackRunDirection.AToB, deep: 4, state =>
            {
                foreach (var side in new[] { PushBackSide.A, PushBackSide.B })
                {
                    state.Of(side).ToggleCell(0, 0, false);
                    Assert.Equal(1, state.Of(side).ApplyPalletsDeep(2, DynamicRackCellScope.Cell));
                }
            });
            var structural = construction == FrameConstruction.StructuralBolted;
            var reach = Checked(system.Structure, construction, 0.0);
            var boundaries = system.Structure.GetDerivedPostOffsets().OrderBy(x => x).ToList();
            Assert.Equal(2, boundaries.Count);
            var cuts = Cuts(system);

            foreach (var (boundary, mirrored) in new[] { (boundaries[0], false), (boundaries[1], true) })
            {
                // Formed: on the boundary. Structural: one flange before it, or after it for the bed drawn mirrored.
                var expected = !structural ? boundary : mirrored ? boundary + reach : boundary - reach;

                var salidas = Near(cuts, HighBeam, boundary, reach);
                Assert.NotEmpty(salidas);
                Assert.All(salidas, beam =>
                {
                    Assert.Equal(R(expected), R(beam.ConnectionAnchor.X));
                    Assert.Equal(mirrored, beam.MirroredX);
                });

                if (structural)
                {
                    // The origin of a channel of the pair, of the hand of the larguero.
                    var channel = Assert.Single(Posts(Cut(system), expected));
                    Assert.Equal(mirrored, channel.MirroredX);
                    // Where the intermediate largueros of the deeper bed of that side go.
                    Assert.All(Near(cuts, Intermediate, boundary, reach), beam =>
                    {
                        Assert.Equal(R(expected), R(beam.ConnectionAnchor.X));
                        Assert.Equal(mirrored, beam.MirroredX);
                    });
                }
            }
        }

        // ------------------------------------------------------------------ A14-INV-03: the planta says what the lateral says

        [Theory]
        [InlineData(FrameConstruction.Formed, PushBackRunDirection.AToB)]
        [InlineData(FrameConstruction.Formed, PushBackRunDirection.BToA)]
        [InlineData(FrameConstruction.StructuralBolted, PushBackRunDirection.AToB)]
        [InlineData(FrameConstruction.StructuralBolted, PushBackRunDirection.BToA)]
        public void AShortCorridaThatEndsOnADerivedPostPutsItsLargueroOnTheSameLineInTheLateralAndInThePlanta(
            FrameConstruction construction, PushBackRunDirection direction)
        {
            // Eight fondos on each side: one derived post on each side, after its fourth position. The corrida of the first
            // level is four fondos deep, so it ends on the derived post of the side it starts from. From B to A it is drawn
            // mirrored. The planta draws the larguero de salida of a corrida where the corrida ends.
            var system = TwoSided(construction, PushBackCellTopology.Corrida, direction, deep: 8,
                state => state.SetCorridaDepth(0, 0, 4));
            var structural = construction == FrameConstruction.StructuralBolted;
            var reach = Checked(system.Structure, construction, 0.0);
            var boundaries = system.Structure.GetDerivedPostOffsets().OrderBy(x => x).ToList();
            Assert.Equal(2, boundaries.Count);

            var mirrored = direction == PushBackRunDirection.BToA;
            var boundary = mirrored ? boundaries[1] : boundaries[0];
            var expected = !structural ? boundary : mirrored ? boundary + reach : boundary - reach;

            var lateral = Near(Cuts(system), HighBeam, boundary, reach);
            Assert.NotEmpty(lateral);
            Assert.All(lateral, beam =>
            {
                Assert.Equal(R(expected), R(beam.ConnectionAnchor.X));
                Assert.Equal(mirrored, beam.MirroredX);
            });

            var plantaView = Planta(system);
            var planta = Assert.Single(Near(plantaView, HighBeam, boundary, reach));
            Assert.Equal(R(expected), R(planta.ConnectionAnchor.X));
            Assert.Equal(R(expected), R(planta.Insertion.X));
            Assert.Equal(mirrored, planta.MirroredX);

            if (structural)
            {
                // In both views that line is the origin of a channel of the pair, of the hand of the larguero.
                Assert.Equal(mirrored, Assert.Single(Posts(Cut(system), expected)).MirroredX);
                var channels = Posts(plantaView, expected);
                Assert.NotEmpty(channels);
                Assert.All(channels, channel => Assert.Equal(mirrored, channel.MirroredX));
            }
        }
    }
}
