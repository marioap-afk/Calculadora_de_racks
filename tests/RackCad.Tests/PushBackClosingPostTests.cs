using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// The post that closes the separator of a Push Back two pallets deep (Owner, 2026-12-09, after testing the
    /// cabecera-separador-poste): «el poste está apuntando hacia afuera, cuando debería de apuntar hacia adentro, el extremo
    /// del poste debe de cumplir con la longitud del sistema, además de ir reforzado, por lo tanto el tope de igual manera
    /// quedaría del otro lado».
    ///
    /// <para>
    /// The closing post is built like the rear post of a reinforced cabecera: its outer face on the end of the rack, the
    /// profile mirrored toward the inside, and the reinforcement one post further in. The rear larguero and its tope then
    /// take the hand they take at the end of a cabecera. Every view and the BOM agree.
    /// </para>
    /// </summary>
    public class PushBackClosingPostTests
    {
        private const double Tolerance = 1e-6;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static PushBackEditorComputation TwoDeep(int fronts = 2, bool reinforced = true, int palletsDeep = 2)
        {
            var assembler = new PushBackEditorDesignAssembler(Catalog);
            var state = new PushBackEditorState();
            var inputs = state.LoadNew();
            inputs.PalletsDeep = palletsDeep;
            inputs.DerivedPostReinforced = reinforced;
            state.SetFrontCount(fronts);
            for (var front = 0; front < fronts; front++)
            {
                state.Structure.Fronts[front].LoadLevels = 2;
                state.Structure.Fronts[front].PalletsDeep = palletsDeep;
                state.AdjustLevels(front, 0);
            }

            var computation = assembler.Build(state, inputs);
            Assert.True(computation.IsValid, computation.Error);
            return computation;
        }

        private static PushBackEditorComputation Composite()
        {
            var state = new PushBackCompositeEditorState();
            state.SideA.LoadNew();
            state.SetSlotCount(2);
            state.SetSideBPresent(true);
            state.SideB.LoadNew();
            state.SetSlotCount(2);
            for (var slot = 0; slot < 2; slot++)
            {
                state.SetSlotPresent(PushBackSide.B, slot, true);
            }

            state.SetGap(54.0);
            state.SetCentralSeparator(false);
            foreach (var front in state.SideA.Structure.Fronts) front.PalletsDeep = 2;
            foreach (var front in state.SideB.Structure.Fronts) front.PalletsDeep = 2;

            var inputs = PushBackEditorInputs.NewDesign();
            inputs.Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg");
            inputs.PalletsDeep = 2;
            var design = new PushBackCompositeEditorAssembler(Catalog).BuildDesign(state, inputs);
            var computation = new PushBackEditorDesignAssembler(Catalog).BuildFrom(design, PushBackSide.A);
            Assert.True(computation.IsValid, computation.Error);
            return computation;
        }

        private static double FinPoste(DynamicRackSystem structure)
            => Catalog.ConnectionLayout.FindConnectionLayout(
                DynamicFrontGeometry.PostId(structure, Catalog), "FIN_POSTE", "LATERAL").LocalX;

        private static List<HeaderBlockInstance> Lateral(PushBackSystem system)
            => new PushBackSystemLateralBuilder().Build(system, Catalog).Flatten().Instances.ToList();

        private static List<HeaderBlockInstance> PostsAfter(IEnumerable<HeaderBlockInstance> instances, double x)
            => instances.Where(instance => instance.Role == HeaderBlockRole.Post && instance.ConnectionAnchor.X > x + 1.0)
                .OrderByDescending(instance => instance.ConnectionAnchor.X)
                .ToList();

        private static int Posts(BillOfMaterials bom)
            => bom.Lines.Where(line => line.Category == BomBuilder.Post).Sum(line => line.Quantity);

        [Fact]
        public void TheClosingPost_PointsInward_EndsOnTheLengthOfTheRack_AndIsReinforced()
        {
            var system = TwoDeep().System;
            var structure = system.Structure;
            var length = structure.TotalLength;
            var fin = FinPoste(structure);
            var lateral = Lateral(system);

            // The post and its reinforcement, both mirrored toward the inside: the outer face on the length of the rack.
            var closing = PostsAfter(lateral, structure.Modules[0].EndX);
            Assert.Equal(2, closing.Count);
            Assert.All(closing, post => Assert.True(post.MirroredX));
            Assert.Equal(length, closing[0].ConnectionAnchor.X, 6);
            Assert.Equal(length - fin, closing[1].ConnectionAnchor.X, 6);

            // One base plate, under the outer profile and turned with it, as under the rear post of a cabecera.
            var plates = lateral.Where(instance => instance.Role == HeaderBlockRole.BasePlate
                                                   && instance.ConnectionAnchor.X > structure.Modules[0].EndX + 1.0).ToList();
            var plate = Assert.Single(plates);
            Assert.True(plate.MirroredX);
            Assert.Equal(length, plate.ConnectionAnchor.X, 6);

            // Nothing of the structure sticks out of the rack any more.
            Assert.DoesNotContain(lateral, instance => (instance.Role == HeaderBlockRole.Post || instance.Role == HeaderBlockRole.BasePlate)
                                                       && !instance.MirroredX && instance.ConnectionAnchor.X > length - Tolerance);
        }

        [Fact]
        public void TheRearLarguero_AndItsTope_TakeTheHandOfTheEndOfACabecera()
        {
            var twoDeep = TwoDeep().System;
            var threeDeep = TwoDeep(palletsDeep: 3).System;

            (HeaderBlockInstance Beam, HeaderBlockInstance Tope) Rear(PushBackSystem system)
            {
                var length = system.Structure.TotalLength;
                var lateral = Lateral(system);
                var beam = lateral.Where(instance => instance.Role == HeaderBlockRole.Beam
                                                     && Math.Abs(instance.ConnectionAnchor.X - length) <= 1.0)
                    .OrderBy(instance => instance.ConnectionAnchor.Y).First();
                var tope = lateral.Where(instance => instance.Role == HeaderBlockRole.Tope)
                    .OrderBy(instance => instance.ConnectionAnchor.Y).First();
                return (beam, tope);
            }

            var two = Rear(twoDeep);
            var three = Rear(threeDeep);

            // The rear larguero hangs on the inner side of the post, mirrored as on the rear post of a cabecera.
            Assert.True(two.Beam.MirroredX);
            Assert.Equal(three.Beam.MirroredX, two.Beam.MirroredX);

            // And the tope goes to the other side: inside the rack, exactly as far from the end as on a cabecera.
            Assert.Equal(three.Tope.MirroredX, two.Tope.MirroredX);
            Assert.True(two.Tope.ConnectionAnchor.X < twoDeep.Structure.TotalLength);
            Assert.Equal(threeDeep.Structure.TotalLength - three.Tope.ConnectionAnchor.X,
                twoDeep.Structure.TotalLength - two.Tope.ConnectionAnchor.X, 6);
        }

        [Fact]
        public void ThePlanta_DrawsTheSameClosingPost_OnEveryPostLine()
        {
            var system = TwoDeep(fronts: 2).System;
            var structure = system.Structure;
            var length = structure.TotalLength;
            var fin = FinPoste(structure);

            var planta = new PushBackSystemPlantaBuilder().Build(system, Catalog);
            var closing = PostsAfter(planta, structure.Modules[0].EndX);

            // Three post lines, a post and its reinforcement on each, both turned toward the inside.
            Assert.Equal(6, closing.Count);
            Assert.All(closing, post => Assert.True(post.MirroredX));
            Assert.Equal(3, closing.Count(post => Math.Abs(post.ConnectionAnchor.X - length) <= Tolerance));
            Assert.Equal(3, closing.Count(post => Math.Abs(post.ConnectionAnchor.X - (length - fin)) <= Tolerance));
        }

        [Fact]
        public void TheBom_BuysTheReinforcementOfEveryClosingPost()
        {
            // Two fronts: three post lines. Each line has the two posts of its cabecera and the closing post with its
            // reinforcement: 3 x (2 + 2) = 12 posts, three of them as a reinforced post.
            var bom = TwoDeep(fronts: 2).Bom;

            Assert.Equal(12, Posts(bom));
        }

        [Fact]
        public void WithoutReinforcement_TheClosingPost_IsOneProfile_StillInward()
        {
            var computation = TwoDeep(reinforced: false);
            var structure = computation.System.Structure;

            var closing = PostsAfter(Lateral(computation.System), structure.Modules[0].EndX);

            var post = Assert.Single(closing);
            Assert.True(post.MirroredX);
            Assert.Equal(structure.TotalLength, post.ConnectionAnchor.X, 6);
            Assert.Equal(9, Posts(computation.Bom));
        }

        [Fact]
        public void InAComposite_EachSideClosesItsSeparatorFromItsOwnSideOfTheGap()
        {
            var computation = Composite();
            var structure = computation.System.Structure;
            var fin = FinPoste(structure);
            var innerA = structure.Modules.Single(module => module.ModuleId == "M2").EndX;
            var innerB = structure.Modules.Single(module => module.ModuleId == "B:M2").StartX;
            var posts = Lateral(computation.System).Where(instance => instance.Role == HeaderBlockRole.Post).ToList();

            // Side A ends at the gap: its post is turned back toward A, the reinforcement further into A.
            var a = posts.Where(post => post.ConnectionAnchor.X > innerA - 2.0 * fin - 1.0 && post.ConnectionAnchor.X < innerA + 1.0)
                .OrderByDescending(post => post.ConnectionAnchor.X).ToList();
            Assert.Equal(2, a.Count);
            Assert.All(a, post => Assert.True(post.MirroredX));
            Assert.Equal(innerA, a[0].ConnectionAnchor.X, 6);
            Assert.Equal(innerA - fin, a[1].ConnectionAnchor.X, 6);

            // Side B starts after the gap: the same post, seen from the other side.
            var b = posts.Where(post => post.ConnectionAnchor.X > innerB - 1.0 && post.ConnectionAnchor.X < innerB + 2.0 * fin + 1.0)
                .OrderBy(post => post.ConnectionAnchor.X).ToList();
            Assert.Equal(2, b.Count);
            Assert.All(b, post => Assert.False(post.MirroredX));
            Assert.Equal(innerB, b[0].ConnectionAnchor.X, 6);
            Assert.Equal(innerB + fin, b[1].ConnectionAnchor.X, 6);

            // The rear tope of each side goes to the inner side of its post, inside its own side.
            var topes = Lateral(computation.System).Where(instance => instance.Role == HeaderBlockRole.Tope).ToList();
            Assert.Contains(topes, tope => tope.ConnectionAnchor.X < innerA && tope.ConnectionAnchor.X > innerA - 3.0);
            Assert.Contains(topes, tope => tope.ConnectionAnchor.X > innerB && tope.ConnectionAnchor.X < innerB + 3.0);
            Assert.DoesNotContain(topes, tope => tope.ConnectionAnchor.X >= innerA && tope.ConnectionAnchor.X <= innerB);

            // Three post lines: 2 cabeceras x 2 posts + 2 reinforced closing posts x 2 profiles = 8 per line.
            Assert.Equal(24, Posts(computation.Bom));
        }

        [Fact]
        public void InAStructuralRack_TheTwoChannelsStayInside_AndTheSeparatorEndsOnThem()
        {
            var design = TwoDeep().Design;
            design.Structure.HeaderConstruction = FrameConstruction.StructuralBolted;
            design.Structure.PostPeralte = 4.0;
            var system = new PushBackResolver(Catalog).Resolve(design);
            var structure = system.Structure;
            var length = structure.TotalLength;
            var flange = Catalog.ConnectionLayout.FindConnectionLayout(
                DynamicFrontGeometry.PostId(structure, Catalog), StructuralCabeceraIds.FlangeEndPoint, "LATERAL").LocalX;
            var lateral = Lateral(system);

            // The outer channel on the end of the rack, turned inward; the other one two flanges in, the flanges meeting.
            var closing = PostsAfter(lateral, structure.Modules[0].EndX);
            Assert.Equal(2, closing.Count);
            Assert.Equal(length, closing[0].ConnectionAnchor.X, 6);
            Assert.True(closing[0].MirroredX);
            Assert.Equal(length - 2.0 * flange, closing[1].ConnectionAnchor.X, 6);
            Assert.False(closing[1].MirroredX);

            // The separator runs up to the face of the pair, not through it.
            var separatorModule = structure.Modules[1];
            var separators = lateral.Where(instance => instance.Role == HeaderBlockRole.Separator).ToList();
            Assert.NotEmpty(separators);
            Assert.All(separators, separator => Assert.Equal(separatorModule.Length - 2.0 * flange,
                separator.DynamicParameters[SelectiveRackDefaults.LengthParam], 6));
        }

        [Fact]
        public void AReopenedRack_KeepsTheClosingPost()
        {
            var reopened = new PushBackResolver(Catalog).Resolve(TwoDeep().Design).Structure;

            Assert.Equal(DynamicDepthPattern.PushBack, reopened.DepthPattern);
            Assert.Equal(DynamicClosingPostSide.End, DynamicDepthGeometry.ClosingPostSide(reopened, reopened.TotalLength));
        }

        [Fact]
        public void TheReflectedComposite_KeepsBothRearsClosed_AndNeitherEntrance()
        {
            // A corrida drawn from B is resolved on the reflected structure: the gap is still the rear of both sides.
            var mirrored = PushBackMirror.Structure(Composite().System.Structure);

            Assert.Equal(DynamicDepthPattern.PushBack, mirrored.DepthPattern);
            Assert.Equal(DynamicClosingPostSide.End, DynamicDepthGeometry.ClosingPostSide(mirrored, mirrored.InteriorFaceStartX.Value));
            Assert.Equal(DynamicClosingPostSide.Start, DynamicDepthGeometry.ClosingPostSide(mirrored, mirrored.InteriorFaceEndX.Value));
            Assert.Equal(DynamicClosingPostSide.None, DynamicDepthGeometry.ClosingPostSide(mirrored, 0.0));
            Assert.Equal(DynamicClosingPostSide.None, DynamicDepthGeometry.ClosingPostSide(mirrored, mirrored.TotalLength));
        }

        [Fact]
        public void AnEntranceClosedByAPost_IsNoClosingPost()
        {
            // A front nested deeper leaves a separator at the entrance, closed there by a boundary post. That post already
            // faces into the rack, and the Owner asked about the rear: it keeps its historic placement (the golden pins it).
            var structure = PushBackGoldenTests.ScenarioForDiff(Catalog).Structure;

            Assert.Equal(DynamicRackModuleKind.Separator, structure.Modules[0].Kind);
            Assert.Contains(0.0, DynamicDepthGeometry.BoundaryPostOffsets(structure, DynamicDepthGeometry.CoverageAtPost(structure, 0)));
            Assert.Equal(DynamicClosingPostSide.None, DynamicDepthGeometry.ClosingPostSide(structure, 0.0));
        }

        [Fact]
        public void TheDinamico_KeepsItsBoundaryPostWhereItWas()
        {
            // The same modules read as a Dinamico: its boundary post is not a closing post, and stays on the boundary
            // facing out, one profile, as it always was. The Owner asked for the Push Back.
            var structure = TwoDeep().System.Structure;
            structure.DepthPattern = DynamicDepthPattern.PalletFlow;

            var lateral = new DynamicSystemLateralBuilder().Build(structure, Catalog).Flatten().Instances;

            Assert.Equal(DynamicClosingPostSide.None, DynamicDepthGeometry.ClosingPostSide(structure, structure.TotalLength));
            var post = Assert.Single(PostsAfter(lateral, structure.Modules[0].EndX));
            Assert.False(post.MirroredX);
            Assert.Equal(structure.TotalLength, post.ConnectionAnchor.X, 6);
        }
    }
}
