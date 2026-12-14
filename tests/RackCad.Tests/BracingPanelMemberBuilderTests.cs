using System.Linq;
using RackCad.Application.RackFrames;
using RackCad.Domain.RackFrames;
using Xunit;

namespace RackCad.Tests
{
    public class BracingPanelMemberBuilderTests
    {
        private static readonly BracingPanelMemberBuilder Builder = new BracingPanelMemberBuilder();

        private static RackFrameConfiguration BuildStandardModel()
        {
            var configuration = new HardcodedStandardRackFrameService().CreateDefault();
            Builder.RefreshPhysicalModel(configuration);
            return configuration;
        }

        private static bool IsHorizontal(FrameMember member)
        {
            return member.MemberType == FrameMemberType.LowerHorizontal ||
                   member.MemberType == FrameMemberType.UpperHorizontal ||
                   member.MemberType == FrameMemberType.IntermediateHorizontal ||
                   member.MemberType == FrameMemberType.AdditionalHorizontal;
        }

        [Fact]
        public void RefreshPhysicalModel_StandardFrame_GeneratesOneMemberPerHorizontalPlusOneDiagonalPerBracedPanel()
        {
            var configuration = BuildStandardModel();

            // Standard now: 5 horizontals (3 standard + 2 closings) and 2 diagonals (the closing panels carry none).
            Assert.Equal(5, configuration.Members.Count(IsHorizontal));
            Assert.Equal(2, configuration.Members.Count(m => m.MemberType == FrameMemberType.DiagonalBrace));
            Assert.Equal(7, configuration.Members.Count);
        }

        [Fact]
        public void RefreshPhysicalModel_AttachesDiagonalsToBracedPanelsOnly()
        {
            var configuration = BuildStandardModel();
            var bracedPanels = configuration.BracingPanels.Where(p => p.Arrangement != BracingPattern.NoBracing).ToList();
            var closingPanels = configuration.BracingPanels.Where(p => p.Arrangement == BracingPattern.NoBracing).ToList();

            Assert.All(bracedPanels, panel => Assert.Single(panel.Members));
            Assert.All(closingPanels, panel => Assert.Empty(panel.Members));
            // Horizontals are not attached to any panel.
            Assert.DoesNotContain(configuration.BracingPanels.SelectMany(p => p.Members), IsHorizontal);
        }

        [Fact]
        public void RefreshPhysicalModel_ResolvesPanelElevationsFromHorizontals()
        {
            var configuration = BuildStandardModel();
            var panels = configuration.BracingPanels.OrderBy(p => p.Number).ToList();

            Assert.Equal((4.0, 48.0), (panels[0].StartElevation, panels[0].EndElevation));
            Assert.Equal((48.0, 92.0), (panels[1].StartElevation, panels[1].EndElevation));
            Assert.Equal((92.0, 110.0), (panels[2].StartElevation, panels[2].EndElevation));
            Assert.Equal((110.0, 128.0), (panels[3].StartElevation, panels[3].EndElevation));
        }

        [Fact]
        public void AutoAlternating_AlternatesDiagonalDirectionByPanelNumber()
        {
            var configuration = BuildStandardModel();
            var panels = configuration.BracingPanels.OrderBy(p => p.Number).ToList();

            // P1 (odd) rises to the right: start on the left post, end on the right post.
            var p1 = panels[0].Members.Single();
            Assert.Equal(PostSide.Left, p1.Start.PostSide);
            Assert.Equal(PostSide.Right, p1.End.PostSide);

            // P2 (even) rises to the left: start on the right post, end on the left post.
            var p2 = panels[1].Members.Single();
            Assert.Equal(PostSide.Right, p2.Start.PostSide);
            Assert.Equal(PostSide.Left, p2.End.PostSide);
        }

        [Fact]
        public void NoBracing_ProducesNoDiagonalsButKeepsHorizontals()
        {
            var configuration = new HardcodedStandardRackFrameService().CreateDefault();
            foreach (var panel in configuration.BracingPanels)
            {
                panel.Arrangement = BracingPattern.NoBracing;
            }

            Builder.RefreshPhysicalModel(configuration);

            Assert.DoesNotContain(configuration.Members, m => m.MemberType == FrameMemberType.DiagonalBrace);
            Assert.Equal(5, configuration.Members.Count(IsHorizontal));
            Assert.All(configuration.BracingPanels, panel => Assert.Empty(panel.Members));
        }

        [Fact]
        public void XBracing_ProducesTwoCrossingDiagonalsPerPanel()
        {
            var configuration = new HardcodedStandardRackFrameService().CreateDefault();
            var target = configuration.BracingPanels.First();
            target.Arrangement = BracingPattern.XBracing;

            Builder.RefreshPhysicalModel(configuration);

            Assert.Equal(2, target.Members.Count);
            // The two braces run in opposite directions.
            Assert.Contains(target.Members, m => m.Start.PostSide == PostSide.Left && m.End.PostSide == PostSide.Right);
            Assert.Contains(target.Members, m => m.Start.PostSide == PostSide.Right && m.End.PostSide == PostSide.Left);
        }

        [Fact]
        public void BothFaces_DuplicatesDiagonalsOnFrontAndBack()
        {
            var configuration = new HardcodedStandardRackFrameService().CreateDefault();
            var target = configuration.BracingPanels.First();
            target.MountingFace = FrameSide.Both;

            Builder.RefreshPhysicalModel(configuration);

            Assert.Equal(2, target.Members.Count);
            Assert.Contains(target.Members, m => m.MountingFace == FrameSide.Front);
            Assert.Contains(target.Members, m => m.MountingFace == FrameSide.Back);
        }

        [Fact]
        public void RefreshPhysicalModel_DuplicateHorizontalIds_DoesNotThrow()
        {
            var configuration = new HardcodedStandardRackFrameService().CreateDefault();
            // Force a duplicate Id; the core regeneration path must degrade gracefully, not throw.
            configuration.Horizontals[1].Id = configuration.Horizontals[0].Id;

            var exception = Record.Exception(() => Builder.RefreshPhysicalModel(configuration));

            Assert.Null(exception);
        }

        [Fact]
        public void DoubleDiagonal_TwoFullDepthDiagonals_OffsetVerticallyBySpacing_WithSetbacks()
        {
            // Regression against the old preview bug: the double diagonal used to offset the two braces HORIZONTALLY by
            // 0.14·fondo across the full height. Now it matches the DWG — full-depth braces offset VERTICALLY by the
            // troquel spacing, set back start/end. P1: elevations 4..48, rises UpRight; defaults paso 2, offsets 2/2, spacing 1.
            var configuration = new HardcodedStandardRackFrameService().CreateDefault();
            var target = configuration.BracingPanels.First();
            target.Arrangement = BracingPattern.DoubleDiagonal;

            Builder.RefreshPhysicalModel(configuration);

            Assert.Equal(2, target.Members.Count);

            // Both diagonals span the FULL depth (post to post), not a 0.14-offset partial span.
            Assert.All(target.Members, m =>
            {
                var ratios = new[] { m.Start.HorizontalPositionRatio, m.End.HorizontalPositionRatio }.OrderBy(r => r).ToArray();
                Assert.Equal(0.0, ratios[0], 6);
                Assert.Equal(1.0, ratios[1], 6);
            });

            var lower = target.Members.OrderBy(m => m.Start.Elevation).First();
            var upper = target.Members.OrderBy(m => m.Start.Elevation).Last();
            Assert.Equal(8.0, lower.Start.Elevation, 6);   // 4 (bottom) + 4 (start setback)
            Assert.Equal(42.0, lower.End.Elevation, 6);    // 48 (top) − 4 (end) − 2 (spacing)
            Assert.Equal(10.0, upper.Start.Elevation, 6);  // lower + 2" (1 troquel) spacing
            Assert.Equal(44.0, upper.End.Elevation, 6);
            Assert.Equal(lower.Length, upper.Length, 6);   // parallel
        }

        [Fact]
        public void BracingDiagonalGeometry_OffsetsVerticallyAndSetsBack()
        {
            var e = BracingDiagonalGeometry.DoubleDiagonal(bottomElevation: 4, topElevation: 48, startOffset: 4, endOffset: 4, doubleSpacing: 2);

            Assert.Equal(8.0, e.LowerStart, 6);
            Assert.Equal(42.0, e.LowerEnd, 6);
            Assert.Equal(10.0, e.UpperStart, 6);
            Assert.Equal(44.0, e.UpperEnd, 6);
        }

        [Theory]
        [InlineData(DiagonalDirection.UpRight, 0.0, 1.0)]
        [InlineData(DiagonalDirection.UpLeft, 1.0, 0.0)]
        public void KBracing_TwoDiagonalsMeetAtMidHeightOfThePostTheLowerOneRisesTo(DiagonalDirection direction, double far, double node)
        {
            // I-76, decided by the Owner on 2026-12-13 («A: al centro del poste»): the BOM counts the K the lateral draws, two diagonals,
            // and no longer four half diagonals to the panel's center. P1: 4..48, paso 2, set back 2 troqueles, a troquel apart.
            var configuration = new HardcodedStandardRackFrameService().CreateDefault();
            var target = configuration.BracingPanels.First();
            target.Arrangement = BracingPattern.KBracing;
            target.DiagonalDirection = direction;

            Builder.RefreshPhysicalModel(configuration);

            Assert.Equal(2, target.Members.Count);
            var lower = target.Members.OrderBy(m => m.Start.Elevation).First();
            var upper = target.Members.OrderBy(m => m.Start.Elevation).Last();
            Assert.Equal((far, 8.0, node, 26.0), (lower.Start.HorizontalPositionRatio, lower.Start.Elevation, lower.End.HorizontalPositionRatio, lower.End.Elevation));
            Assert.Equal((node, 28.0, far, 44.0), (upper.Start.HorizontalPositionRatio, upper.Start.Elevation, upper.End.HorizontalPositionRatio, upper.End.Elevation));
            Assert.All(target.Members, m => Assert.NotEqual(FrameMemberEndRole.PanelCenter, m.End.Role));
            Assert.All(target.Members, m => Assert.True(m.Angle > 0.0));
        }

        [Fact]
        public void BracingDiagonalGeometry_KBracing_PutsTheNodeAtMidHeightOnATroquelAndKnowsWhenItDoesNotFit()
        {
            var k = BracingDiagonalGeometry.KBracing(bottomElevation: 4, topElevation: 48, startOffset: 4, endOffset: 4, nodeSpacing: 2, paso: 2);
            Assert.Equal((8.0, 26.0, 28.0, 44.0), (k.LowerStart, k.LowerEnd, k.UpperStart, k.UpperEnd));
            Assert.True(k.Fits);

            // Without a troquel grid the node is the exact middle.
            var free = BracingDiagonalGeometry.KBracing(4, 48, 4, 4, 2, 0);
            Assert.Equal((25.0, 27.0), (free.LowerEnd, free.UpperStart));

            // The node is a whole number of troqueles above the bottom: half of (30 − 3) is 4.5 troqueles of 3, rounded up: 3 + 15 = 18.
            Assert.Equal(18.0, BracingDiagonalGeometry.KBracing(3, 33, 0, 0, 3, 3).LowerEnd, 6);

            Assert.False(BracingDiagonalGeometry.KBracing(4, 14, 4, 4, 2, 2).Fits);
        }

        [Fact]
        public void Custom_ArrangementProducesNoDerivedDiagonals()
        {
            var configuration = new HardcodedStandardRackFrameService().CreateDefault();
            foreach (var panel in configuration.BracingPanels)
            {
                panel.Arrangement = BracingPattern.Custom;
            }

            Builder.RefreshPhysicalModel(configuration);

            Assert.DoesNotContain(configuration.Members, m => m.MemberType == FrameMemberType.DiagonalBrace);
        }
    }
}
