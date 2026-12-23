using System;
using System.Linq;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;
using Xunit;
using K = RackCad.Application.Systems.SteelFrames.SteelFrameJointKind;

namespace RackCad.Tests
{
    /// <summary>I-88 (D-57): the two sums of the page and the changes of a frame that are more than one value.</summary>
    public class SteelFrameSumsTests
    {
        private static readonly string[] Columns = { "AISC-W-W12X65", "AISC-HSS-RECT-HSS8X8X_375" };

        private static SteelFrame Of(string column, K kind) => SteelFrameTestKit.Of(SteelFrameEditing.ColumnOf(column, SteelFrameTestKit.Catalog), SteelFrameEditing.BeamOf(SteelBeamTestKit.W21)).Joined(kind);

        // What the lines say adds up to what is drawn, whatever joins the pieces and whichever measure is the one given.
        [Fact]
        public void TheLinesAddUpToTheLengthAndTheHeight()
        {
            foreach (var column in Columns)
                foreach (var kind in SteelFrameJoints.All)
                    foreach (var isBoth in new[] { true, false })
                        foreach (var above in new[] { 6, 0.75 })
                            foreach (var mode in Enum.GetValues<SteelFrameSpanMode>())
                                foreach (var height in Enum.GetValues<SteelFrameHeightMode>())
                                {
                                    var frame = isBoth ? Of(column, kind) : SteelFrameTestKit.Sketch().Side(true, _ => Of(column, kind).Content.Right);
                                    var parts = (frame.Both(side => side with { Above = above }) with { SpanMode = mode, HeightMode = height }).Parts();
                                    var where = string.Join(", ", column, kind, isBoth, above, mode, height);
                                    var beam = SteelFrameSums.BeamOf(parts);
                                    Assert.True(Math.Abs(beam.Lines.Sum(line => line.Value) - beam.Total) < 1e-6, where + ": " + string.Join(" ", beam.Lines) + " = " + beam.Total);
                                    Assert.True(beam.Cut <= beam.Total + 1e-6 && beam.Cut > 0, where);
                                    foreach (var side in parts.Sides)
                                    {
                                        var tall = SteelFrameSums.ColumnOf(parts, side);
                                        Assert.True(Math.Abs(tall.Lines.Sum(line => line.Value) - side.Height) < 1e-6, where + " " + side.Letter + ": " + string.Join(" ", tall.Lines) + " = " + side.Height);
                                        Assert.Equal(side.Height, tall.Total);
                                        Assert.True(tall.IsCutShorter, where); // at least its base plate
                                    }
                                }
        }

        [Fact]
        public void TheSumsSayHowTheyComeOut()
        {
            var parts = SteelFrameTestKit.Sketch().Parts();
            Assert.Equal(new[] { "Claro, de eje a eje", "menos medio peralte de las dos columnas (2 × 6 1/16\")", "menos la holgura en las dos puntas (2 × 1/8\")" }, SteelFrameSums.BeamOf(parts).Lines.Select(line => line.Text).ToArray());
            Assert.Equal((227.65, 226.65), (Math.Round(SteelFrameSums.BeamOf(parts).Total, 6), Math.Round(SteelFrameSums.BeamOf(parts).Cut, 6)));
            Assert.Equal(new[] { ("Arriba de la viga", 144.0), ("más lo que sigue arriba", 6.0) }, SteelFrameSums.ColumnOf(parts, parts.Left).Lines.ToArray());
            Assert.Equal("Al perfil se le quitan la placa base, de 1 1/4\", y la tapa, de 3/4\".", SteelFrameSums.CutTextOf(parts.Left));

            // Different sides are said one by one.
            var apart = (SteelFrameTestKit.Sketch().Side(true, _ => SteelFrameTestKit.Bare.Content.Right).Joined(K.OverPlates, true) with { SpanMode = SteelFrameSpanMode.Faces, Span = 228 }).Parts();
            Assert.Equal(new[] { "Claro, entre caras", "menos la holgura del lado A", "más el peralte de la columna B", "más el vuelo del lado B" }, SteelFrameSums.BeamOf(apart).Lines.Select(line => line.Text).ToArray());
            Assert.Equal(new[] { "Arriba de la viga", "menos el peralte de la viga", "menos su placa de apoyo" }, SteelFrameSums.ColumnOf(apart, apart.Right).Lines.Select(line => line.Text).ToArray());

            // Without a plate there is nothing to take away.
            var bare = SteelFrameTestKit.Sketch().Both(side => side with { Column = side.Column with { Base = null, Gussets = Array.Empty<SteelColumnGusset>(), Cap = null } }).Parts();
            Assert.Equal("El perfil mide lo mismo que la columna.", SteelFrameSums.CutTextOf(bare.Left));
            Assert.False(SteelFrameSums.ColumnOf(bare, bare.Left).IsCutShorter);
        }

        // Another column or beam follows its template and leaves the one before; one changed only here says so, and only when it follows one.
        [Fact]
        public void AnotherPieceGoesInItsPlace()
        {
            var catalog = SteelFrameTestKit.Catalog;
            var template = new SteelColumnTemplate("K1", "C-1", SteelFrameEditing.ColumnOf("AISC-W-W10X49", catalog));
            var followed = SteelFrameEditing.WithColumn(SteelFrameTestKit.Sketch().Content.Left with { Above = 9 }, template.Content, template);
            Assert.Equal((template.Content, "K1", "C-1", false, 9.0), (followed.Column, followed.ColumnTemplateId, followed.ColumnTemplateName, followed.IsColumnChanged, followed.Above));
            var changed = SteelFrameEditing.WithOwnColumn(followed, template.Content with { Cap = null, Rotation = 90 });
            Assert.Equal(("K1", true), (changed.ColumnTemplateId, changed.IsColumnChanged));
            Assert.Same(followed, SteelFrameEditing.WithOwnColumn(followed, template.Content));
            var loose = SteelFrameEditing.WithColumn(changed, SteelFrameEditing.ColumnOf("AISC-W-W12X65", catalog), null);
            Assert.Equal((null, null, false), (loose.ColumnTemplateId, loose.ColumnTemplateName, loose.IsColumnChanged));
            Assert.False(SteelFrameEditing.WithOwnColumn(loose, template.Content).IsColumnChanged);

            var content = SteelFrameEditing.WithBeam(SteelFrameTestKit.Sketch().Content, SteelFrameEditing.BeamOf("AISC-W-W18X50"), new SteelBeamTemplate("B1", "V-1", SteelFrameEditing.BeamOf("AISC-W-W18X50")));
            Assert.Equal(("AISC-W-W18X50", "B1", "V-1", false), (content.Beam.SectionId, content.BeamTemplateId, content.BeamTemplateName, content.IsBeamChanged));
            Assert.True(SteelFrameEditing.WithOwnBeam(content, SteelFrameEditing.BeamOf("AISC-W-W16X31")).IsBeamChanged);
            Assert.Null(SteelFrameEditing.WithBeam(content, content.Beam, null).BeamTemplateId);
        }

        [Fact]
        public void AFrameIsSaidInOneLine()
        {
            Assert.Equal("Columnas W12X65, viga W21X44, placa de extremo con cartabón", SteelFrameBom.DescriptionOf(SteelFrameTestKit.Sketch().Parts()));
            var apart = SteelFrameTestKit.Sketch().Side(true, _ => Of("AISC-HSS-RECT-HSS8X8X_375", K.OverPlates).Content.Right);
            Assert.Contains("HSS8X8X3/8", SteelFrameBom.DescriptionOf(apart.Parts()));
            Assert.DoesNotContain("  ", SteelFrameBom.DescriptionOf(SteelFrameTestKit.Bare.Parts()));
        }
    }
}
