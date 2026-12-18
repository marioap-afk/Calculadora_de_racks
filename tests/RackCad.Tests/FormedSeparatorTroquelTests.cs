using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// The FORMED separator ends on the troquel of the post it meets (Owner, 2026-12-14, validating the Push Back two deep):
    /// «el separador que va en un poste derivado, tanto el de la izquierda como el de la derecha, no tienen la longitud
    /// correcta para terminar en los troqueles como debería de ser, en dos de fondo es muy evidente, en estructural funciona
    /// correctamente».
    ///
    /// <para>
    /// Its anchor is its troquel, TROQUEL_SEPARADOR inside the face of the post it starts at; its length is the clear span
    /// from that face to the face of the post it ends at. Each test reads the two faces back from the anchor and the length,
    /// and checks them against where the posts are drawn: a cabecera's post on the boundary, a derived post from the boundary
    /// toward +X (its primary profile one profile before it when reinforced), the post that closes a Push Back inside it.
    /// </para>
    /// </summary>
    public class FormedSeparatorTroquelTests
    {
        private const double Tolerance = 1e-6;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static PushBackEditorComputation PushBack(int palletsDeep, bool reinforced = true, int fronts = 2)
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
            Assert.Equal(FrameConstruction.Formed, computation.System.Structure.HeaderConstruction);
            return computation;
        }

        private static double Profile(DynamicRackSystem structure)
            => Catalog.ConnectionLayout.FindConnectionLayout(DynamicFrontGeometry.PostId(structure, Catalog), "FIN_POSTE", "LATERAL").LocalX;

        private static double Troquel(DynamicRackSystem structure, string view)
            => Catalog.ConnectionLayout.FindConnectionLayout(DynamicFrontGeometry.PostId(structure, Catalog),
                DynamicRackDefaults.SeparatorPostPoint, view).LocalX;

        /// <summary>The faces each separator of <paramref name="instances"/> spans, as (start, end), in drawing order.</summary>
        private static List<(double Start, double End)> Faces(IEnumerable<HeaderBlockInstance> instances, double troquel)
            => instances.Where(instance => instance.Role == HeaderBlockRole.Separator)
                .Select(instance =>
                {
                    var start = instance.ConnectionAnchor.X + troquel;
                    return (start, start + instance.DynamicParameters[SelectiveRackDefaults.LengthParam]);
                })
                .ToList();

        private static List<HeaderBlockInstance> Lateral(DynamicRackSystem structure)
            => new DynamicSystemLateralBuilder().Build(structure, Catalog).Flatten().Instances.ToList();

        private static void AllSpan(IEnumerable<(double Start, double End)> faces, double start, double end)
        {
            var list = faces.ToList();
            Assert.NotEmpty(list);
            Assert.All(list, face =>
            {
                Assert.Equal(start, face.Start, 6);
                Assert.Equal(end, face.End, 6);
            });
        }

        [Fact]
        public void TwoDeep_TheSeparatorEndsOnTheReinforcementOfTheClosingPost_InsideTheRack()
        {
            var structure = PushBack(palletsDeep: 2).System.Structure;
            var separator = structure.Modules[1];
            Assert.Equal(DynamicRackModuleKind.Separator, separator.Kind);
            var profile = Profile(structure);

            // From the face of the cabecera's rear post to the face of the reinforcement, two profiles inside the end. The
            // module would have reached the end of the rack, past both profiles of the closing post.
            AllSpan(Faces(Lateral(structure), Troquel(structure, "LATERAL")), separator.StartX, structure.TotalLength - 2.0 * profile);
        }

        [Fact]
        public void TwoDeep_WithoutReinforcement_TheSeparatorEndsOnTheClosingPostItself()
        {
            var structure = PushBack(palletsDeep: 2, reinforced: false).System.Structure;
            var profile = Profile(structure);

            AllSpan(Faces(Lateral(structure), Troquel(structure, "LATERAL")), structure.Modules[1].StartX, structure.TotalLength - profile);
        }

        [Fact]
        public void AtAReinforcedDerivedPost_EachSeparatorEndsOnItsOwnProfile_AndTheyNoLongerCross()
        {
            // Four deep: cabecera, separator, separator, cabecera. The derived post between the separators has its primary
            // profile before the boundary and the reinforcement after it.
            var structure = PushBack(palletsDeep: 4).System.Structure;
            Assert.Equal(new[] { true, false, false, true }, structure.Modules.Select(module => module.IsHeader).ToArray());
            var boundary = structure.Modules[1].EndX;
            var profile = Profile(structure);
            var faces = Faces(Lateral(structure), Troquel(structure, "LATERAL"));

            AllSpan(faces.Where(face => face.Start < boundary), structure.Modules[1].StartX, boundary - profile);
            AllSpan(faces.Where(face => face.Start > boundary), boundary + profile, structure.Modules[2].EndX);
        }

        [Fact]
        public void AtADerivedPostWithoutReinforcement_TheFirstEndsOnTheBoundary_AndTheSecondStartsPastThePost()
        {
            var structure = PushBack(palletsDeep: 4, reinforced: false).System.Structure;
            var boundary = structure.Modules[1].EndX;
            var profile = Profile(structure);
            var faces = Faces(Lateral(structure), Troquel(structure, "LATERAL"));

            AllSpan(faces.Where(face => face.Start < boundary), structure.Modules[1].StartX, boundary);
            AllSpan(faces.Where(face => face.Start >= boundary), boundary + profile, structure.Modules[2].EndX);
        }

        [Fact]
        public void BetweenTwoCabeceras_TheSeparatorKeepsTheModule()
        {
            // Three deep: cabecera, separator, cabecera. The case that was always right does not move.
            var structure = PushBack(palletsDeep: 3).System.Structure;
            var separator = structure.Modules[1];
            Assert.Equal(DynamicRackModuleKind.Separator, separator.Kind);

            AllSpan(Faces(Lateral(structure), Troquel(structure, "LATERAL")), separator.StartX, separator.EndX);
        }

        [Theory]
        [InlineData(2)]
        [InlineData(4)]
        public void ThePlanta_DrawsTheSameSeparators_OnEveryPostLine(int palletsDeep)
        {
            var system = PushBack(palletsDeep).System;
            var structure = system.Structure;
            var lateral = Faces(Lateral(structure), Troquel(structure, "LATERAL")).Distinct().OrderBy(face => face.Start).ToList();
            var planta = Faces(new PushBackSystemPlantaBuilder().Build(system, Catalog), Troquel(structure, "PLANTA"));

            // Three post lines: every separator of the lateral, once on each.
            Assert.Equal(3 * lateral.Count, planta.Count);
            foreach (var face in lateral)
            {
                Assert.Equal(3, planta.Count(item => System.Math.Abs(item.Start - face.Start) <= Tolerance
                                                    && System.Math.Abs(item.End - face.End) <= Tolerance));
            }
        }

        [Theory]
        [InlineData(2, true)]
        [InlineData(2, false)]
        [InlineData(4, true)]
        public void TheBom_BuysTheSeparatorWithTheLengthItIsDrawnWith(int palletsDeep, bool reinforced)
        {
            var computation = PushBack(palletsDeep, reinforced);
            var structure = computation.System.Structure;
            var drawn = Faces(Lateral(structure), Troquel(structure, "LATERAL"))
                .Select(face => System.Math.Round(face.End - face.Start, 3)).Distinct().OrderBy(length => length).ToList();

            var bought = computation.Bom.Lines.Where(line => line.Category == SystemBomBuilder.Separator)
                .Select(line => System.Math.Round(line.Length, 3)).Distinct().OrderBy(length => length).ToList();

            Assert.Equal(drawn, bought);
        }
    }
}
