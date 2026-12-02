using System.Linq;
using RackCad.Application.RackFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using Xunit;

namespace RackCad.Tests
{
    public sealed class CabeceraPanelLayoutTests
    {
        [Theory]
        [InlineData(false, 4, 54, 104, 128)]
        [InlineData(true, 8, 58, 108, 126)]
        public void AGeneralClearKeepsTheHeightAndSurvivesRegeneration(bool structural, double first, double second, double third, double last)
        {
            var editor = Open(structural);
            var baseline = editor.Json;
            var preview = Preview(editor, 50, null);

            Assert.Equal(baseline, editor.Json);
            Assert.NotEmpty(preview.Changes);
            Assert.True(editor.ApplyPanelLayout(preview).Applied);
            Assert.Equal(new[] { first, second, third, last }, Elevations(editor));
            Assert.Equal(132, editor.Height);
            Assert.Equal(42, editor.Configuration.Depth);
            Assert.Equal(50, editor.Configuration.PanelClear);
            Assert.Equal(BracingPattern.NoBracing, editor.Panels.Last().Arrangement);

            var reopened = editor.Snapshot();
            var session = NewEditor(reopened);
            Assert.True(session.SetHeight(160).Applied);
            Assert.Equal(50, session.Configuration.PanelClear);
            Assert.Equal(50, session.Panels[0].ClearHeight);
        }

        [Theory]
        [InlineData(false, 4, 74, 118, 128)]
        [InlineData(true, 8, 78, 122, 122)]
        public void ASeventyInchPanelReflowsTheRemainderWithoutGrowingThePost(bool structural, double first, double second, double third, double last)
        {
            var editor = Open(structural);
            Assert.True(editor.ApplyPanelLayout(Preview(editor, 70, 0)).Applied);

            Assert.Equal(structural ? new[] { first, second, third } : new[] { first, second, third, last }, Elevations(editor));
            Assert.Equal(70, editor.Panels[0].ClearHeight);
            Assert.Equal(132, editor.Height);
            Assert.Equal(44, editor.Configuration.PanelClear);
        }

        [Fact]
        public void RecalculatingFromTheSecondPanelKeepsThePrefixAndItsSettings()
        {
            var editor = Open(true);
            Assert.True(editor.SetPanelFace(new[] { 0, 1 }, FrameSide.Front).Applied);
            editor.Configuration.Horizontals[1].Notes = "Conservar";
            Assert.True(editor.ApplyPanelLayout(Preview(editor, 60, 1)).Applied);

            Assert.Equal(new[] { 8d, 52d, 112d, 126d }, Elevations(editor));
            Assert.Equal(FrameSide.Front, editor.Panels[0].MountingFace);
            Assert.Equal(FrameSide.Front, editor.Panels[1].MountingFace);
            Assert.Equal("Conservar", editor.Horizontals[1].Notes);
            Assert.Equal(BracingPattern.NoBracing, editor.Panels.Last().Arrangement);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AnImpossiblePanelOrGeneralClearLeavesTheDraftAsItWas(bool structural)
        {
            var editor = Open(structural);
            var before = editor.Json;

            Assert.False(editor.PreviewPanelLayout(200, 0, out var panel).Applied);
            Assert.Null(panel);
            Assert.False(editor.PreviewPanelLayout(200, null, out var general).Applied);
            Assert.Null(general);
            Assert.Equal(before, editor.Json);
        }

        [Fact]
        public void ThePreviewCannotOverwriteAnEditMadeAfterItWasShown()
        {
            var editor = Open(false);
            var preview = Preview(editor, 50, null);
            Assert.True(editor.SetDepth(48).Applied);
            var changed = editor.Json;

            Assert.False(editor.ApplyPanelLayout(preview).Applied);
            Assert.Equal(changed, editor.Json);
        }

        private static CabeceraPanelLayout Preview(CabeceraDraftEditor editor, double clear, int? panelIndex)
        {
            var result = editor.PreviewPanelLayout(clear, panelIndex, out var preview);
            Assert.True(result.Applied, result.Error);
            return preview;
        }

        private static double[] Elevations(CabeceraDraftEditor editor) => editor.Horizontals.Select(h => h.Elevation).ToArray();

        private static CabeceraDraftEditor Open(bool structural)
        {
            var factory = new RackFrameConfigurationFactory(StructuralHeaderFixtures.Catalog);
            if (!structural)
            {
                var template = RackFrameTemplateCatalog.FindStandardOrDefault();
                return NewEditor(factory.Build(template, template.Post, 132, 42));
            }

            var source = StructuralHeaderTemplateProvider.FromBaseDirectory().Load()[0];
            Assert.True(factory.TryBuildStructural(source, 132, 42, out var frame, out var reason), reason);
            return NewEditor(frame);
        }

        private static CabeceraDraftEditor NewEditor(RackFrameConfiguration frame)
            => new CabeceraDraftEditor(frame, StructuralHeaderFixtures.Catalog, RackFrameTemplateCatalog.All,
                CabeceraDraftContext.Standalone, StructuralHeaderTemplateProvider.FromBaseDirectory().Load());
    }
}
