using System.Collections.Generic;
using System.Linq;
using RackCad.Application.RackFrames;
using RackCad.Domain.RackFrames;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 (Proposal §3.6, A-5 and A-8) — the standard elevations and the closing of the structural bolted cabecera
    /// (INV-18), the frame its template builds, and the "auto" rule of its diagonals. The five heights of the first
    /// theory are the cases the Owner confirmed, row by row.
    /// </summary>
    public class StructuralElevationsTests
    {
        private const double PlateHeight = 5.0;
        private const double Start = 8.0;
        private const double Clear = 44.0;

        private static IReadOnlyList<double> Elevations(double postHeight, out int arrayCount)
        {
            Assert.True(RackFrameConfigurationFactory.TryComputeStructuralElevations(
                postHeight, PlateHeight, Start, Clear, out var elevations, out arrayCount, out var reason), reason);
            return elevations;
        }

        // ---- INV-18: the table of the Proposal ----------------------------------------------------------------

        [Theory]
        [InlineData(132.0, new[] { 8.0, 52.0, 96.0, 110.0, 126.0 }, 3)] // closing and intermediate
        [InlineData(120.0, new[] { 8.0, 52.0, 96.0, 114.0 }, 3)]        // closing
        [InlineData(104.0, new[] { 8.0, 52.0, 96.0 }, 3)]               // the closing would overlap: none
        [InlineData(101.0, new[] { 8.0, 52.0, 96.0 }, 3)]               // the last one is flush with the top
        [InlineData(100.0, new[] { 8.0, 52.0, 72.0, 94.0 }, 2)]         // the one at 96 does not fit; closing and intermediate
        public void TheStandardElevationsAreTheOnesTheOwnerConfirmed(double postHeight, double[] expected, int expectedArrayCount)
        {
            var elevations = Elevations(postHeight, out var arrayCount);

            Assert.Equal(expected, elevations);
            Assert.Equal(expectedArrayCount, arrayCount);
        }

        [Fact]
        public void TheHeightOfTheShippedTemplateClosesSixInchesAboveItsLastArrayPlate()
        {
            // The consequence the Owner was told about when he chose 240 in (decisiones §10): the plate at 228 fits
            // entirely and the closing lands at 240 - 5 - 1 = 234, which clears it by exactly one inch.
            var elevations = Elevations(240.0, out var arrayCount);

            Assert.Equal(new[] { 8.0, 52.0, 96.0, 140.0, 184.0, 228.0, 234.0 }, elevations);
            Assert.Equal(6, arrayCount);
        }

        [Fact]
        public void NoPlateEverRisesAboveThePostOrOverlapsAnotherOne()
        {
            for (var postHeight = 13.0; postHeight <= 480.0; postHeight += 0.5)
            {
                var elevations = Elevations(postHeight, out var arrayCount);

                Assert.Equal(Start, elevations[0]);
                Assert.InRange(arrayCount, 1, elevations.Count);
                Assert.All(elevations, elevation => Assert.True(elevation + PlateHeight <= postHeight + 1e-6, "sobresale con alto " + postHeight));
                for (var index = 1; index < elevations.Count; index++)
                {
                    Assert.True(elevations[index] - elevations[index - 1] >= PlateHeight - 1e-6, "encimadas con alto " + postHeight);
                }

                // At most one intermediate and one closing above the array.
                Assert.InRange(elevations.Count - arrayCount, 0, 2);
            }
        }

        [Theory]
        [InlineData(12.99)]
        [InlineData(10.0)]
        [InlineData(5.0)]
        public void WhenNotEvenTheFirstPlateFitsTheGenerationIsRejectedWithItsReason(double postHeight)
        {
            var built = RackFrameConfigurationFactory.TryComputeStructuralElevations(
                postHeight, PlateHeight, Start, Clear, out var elevations, out var arrayCount, out var reason);

            Assert.False(built);
            Assert.Empty(elevations);
            Assert.Equal(0, arrayCount);
            Assert.Contains("no cabe", reason);
        }

        [Fact]
        public void APostExactlyAsTallAsTheFirstPlateNeedsCarriesThatPlateAlone()
        {
            Assert.Equal(new[] { 8.0 }, Elevations(13.0, out var arrayCount));
            Assert.Equal(1, arrayCount);
        }

        // ---- The frame the template builds --------------------------------------------------------------------

        private static StructuralHeaderTemplate ShippedTemplate()
            => Assert.Single(StructuralHeaderTemplateProvider.FromBaseDirectory().Load());

        private static RackFrameConfiguration Build(StructuralHeaderTemplate template, double height, double depth)
        {
            var built = new RackFrameConfigurationFactory(StructuralHeaderFixtures.Catalog)
                .TryBuildStructural(template, height, depth, out var configuration, out var reason);
            Assert.True(built, reason);
            return configuration;
        }

        [Fact]
        public void TheShippedTemplateBuildsTheStructuralFrameOfTheInitialCase()
        {
            var template = ShippedTemplate();

            var frame = Build(template, template.DefaultHeight, template.DefaultDepth);

            Assert.Equal(FrameConstruction.StructuralBolted, frame.Construction);
            Assert.Equal(240.0, frame.Height);
            Assert.Equal(42.0, frame.Depth);
            Assert.Equal(8.0, frame.CelosiaStartElevation);
            Assert.Equal(new[] { 8.0, 52.0, 96.0, 140.0, 184.0, 228.0, 234.0 }, frame.Horizontals.Select(h => h.Elevation));

            foreach (var post in new[] { frame.LeftPost, frame.RightPost })
            {
                Assert.Equal(StructuralHeaderFixtures.Post, post.PostCatalogId);
                Assert.Equal(StructuralHeaderFixtures.PlateM, post.LatticePlateCatalogId);
                Assert.False(post.HasReinforcement);
            }

            foreach (var plate in new[] { frame.LeftBasePlate, frame.RightBasePlate })
            {
                Assert.Equal(StructuralHeaderFixtures.WeldedBasePlate, plate.PlateCatalogId);
                Assert.Equal("MONTAJE_POSTE", plate.ConnectionPointId);
                Assert.DoesNotContain("atornillable", plate.Description);
            }

            // Standard of the Owner: travesaños on side A, diagonals on side B; quantity fixed at one.
            Assert.All(frame.Horizontals, h =>
            {
                Assert.Equal(StructuralHeaderFixtures.Angle, h.ProfileId);
                Assert.Equal(FrameSide.Front, h.MountingFace);
                Assert.Equal(1, h.Quantity);
            });
            Assert.All(frame.BracingPanels, p =>
            {
                Assert.Equal(StructuralHeaderFixtures.Angle, p.DiagonalProfileId);
                Assert.Equal(FrameSide.Back, p.MountingFace);
                Assert.Equal(DiagonalDirection.AutoAlternating, p.DiagonalDirection);
                Assert.Equal("TROQUEL_CELOSIA_2", p.StartConnectionPointId);
                Assert.Equal("TROQUEL_CELOSIA_1", p.EndConnectionPointId);
            });

            // The closing panel (228 to 234) carries no diagonal; the five panels of the array do.
            Assert.Equal(
                Enumerable.Repeat(BracingPattern.SingleDiagonal, 5).Append(BracingPattern.NoBracing),
                frame.BracingPanels.Select(p => p.Arrangement));
        }

        [Fact]
        public void TheReferenceFrameOfTheProposalHasNoDiagonalInItsTwoClosingPanels()
        {
            var frame = Build(ShippedTemplate(), 132.0, 42.0);

            Assert.Equal(StructuralHeaderFixtures.ReferenceElevations, frame.Horizontals.Select(h => h.Elevation));
            Assert.Equal(
                new[] { BracingPattern.SingleDiagonal, BracingPattern.SingleDiagonal, BracingPattern.NoBracing, BracingPattern.NoBracing },
                frame.BracingPanels.Select(p => p.Arrangement));
        }

        public static IEnumerable<object[]> BrokenTemplates()
        {
            yield return new object[] { "BasePlate", TestCatalogIds.BasePlates.Standard, "placa base" };
            yield return new object[] { "LatticePlate", "", "placa de celosía" };
            yield return new object[] { "HorizontalProfile", TestCatalogIds.Profiles.Truss.Standard, "travesaño" };
            yield return new object[] { "DiagonalProfile", "NO_EXISTE", "diagonal" };
        }

        [Theory]
        [MemberData(nameof(BrokenTemplates))]
        public void ATemplateWithAPieceThatIsNotStructuralBuildsNothingAndSaysWhichPiece(string field, string value, string named)
        {
            var template = ShippedTemplate();
            typeof(StructuralHeaderTemplate).GetProperty(field).SetValue(template, value);

            var built = new RackFrameConfigurationFactory(StructuralHeaderFixtures.Catalog)
                .TryBuildStructural(template, 132.0, 42.0, out var configuration, out var reason);

            Assert.False(built);
            Assert.Null(configuration);
            Assert.Contains(named, reason);
        }

        [Fact]
        public void AnExplicitFormedPostIsRejectedByTheStructuralFactory()
        {
            var factory = new RackFrameConfigurationFactory(StructuralHeaderFixtures.Catalog);
            Assert.False(factory.TryBuildStructural(ShippedTemplate(), 132.0, 42.0, out var configuration,
                out var reason, leftPostId: TestCatalogIds.Profiles.Posts.Standard));
            Assert.Null(configuration);
            Assert.Contains("poste", reason);
        }

        [Fact]
        public void ATemplateThatDoesNotSayWhereTheCelosiaStartsBuildsNothing()
        {
            var template = ShippedTemplate();
            template.CelosiaStartElevation = null;

            Assert.False(new RackFrameConfigurationFactory(StructuralHeaderFixtures.Catalog)
                .TryBuildStructural(template, 132.0, 42.0, out _, out var reason));
            Assert.Contains("celosía", reason);
        }

        [Theory]
        [InlineData(BracingPattern.DoubleDiagonal)]
        [InlineData(BracingPattern.XBracing)]
        [InlineData(BracingPattern.KBracing)]
        [InlineData(BracingPattern.Custom)]
        public void ATemplateWithAnArrangementTheStructuralDoesNotSupportBuildsNothing(BracingPattern arrangement)
        {
            var template = ShippedTemplate();
            template.DefaultArrangement = arrangement;

            Assert.False(new RackFrameConfigurationFactory(StructuralHeaderFixtures.Catalog)
                .TryBuildStructural(template, 132.0, 42.0, out _, out var reason));
            Assert.Contains("Diagonal simple", reason);
        }

        [Fact]
        public void APostTooShortForItsFirstPlateBuildsNothing()
        {
            Assert.False(new RackFrameConfigurationFactory(StructuralHeaderFixtures.Catalog)
                .TryBuildStructural(ShippedTemplate(), 12.0, 42.0, out _, out var reason));
            Assert.Contains("no cabe", reason);
        }

        // ---- A-8: the "auto" rule of the structural diagonals -------------------------------------------------

        [Theory]
        [InlineData(1, DiagonalDirection.AutoAlternating, PostSide.Right, DiagonalDirection.UpLeft)]
        [InlineData(2, DiagonalDirection.AutoAlternating, PostSide.Left, DiagonalDirection.UpRight)]
        [InlineData(3, DiagonalDirection.AutoAlternating, PostSide.Right, DiagonalDirection.UpLeft)]
        [InlineData(1, DiagonalDirection.UpRight, PostSide.Left, DiagonalDirection.UpRight)]
        [InlineData(2, DiagonalDirection.UpLeft, PostSide.Right, DiagonalDirection.UpLeft)]
        public void AutoStartsTheFirstStructuralPanelAtTheRightPostAndAlternates(
            int number, DiagonalDirection direction, PostSide expectedStart, DiagonalDirection expectedDirection)
        {
            var panel = new BracingPanel { Number = number, DiagonalDirection = direction };

            Assert.Equal(expectedStart, StructuralDiagonalRule.StartPost(panel));
            Assert.Equal(expectedDirection, StructuralDiagonalRule.Direction(panel));
        }

        [Fact]
        public void TheAutoRuleOfTheFormedCabeceraIsUntouched()
        {
            // The formed rule keeps rising left to right on the first panel: the opposite of the structural one.
            Assert.Equal(DiagonalDirection.UpRight, new BracingPanel { Number = 1 }.ResolveDiagonalDirection());
            Assert.Equal(DiagonalDirection.UpLeft, new BracingPanel { Number = 2 }.ResolveDiagonalDirection());
            Assert.Equal(DiagonalDirection.UpLeft, new BracingPanel { Number = 1, DiagonalDirection = DiagonalDirection.UpLeft }.ResolveDiagonalDirection());
        }
    }
}
