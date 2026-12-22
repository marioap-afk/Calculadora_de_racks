using System;
using System.Linq;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-88 (D-57): the two sums of the page, what each piece carries, and the changes the page asks for.</summary>
    public class SteelFrameSumsTests
    {
        private static readonly string[] Columns = { "AISC-W-W12X65", "AISC-HSS-RECT-HSS8X8X_375" };

        private static SteelFrame Of(string column, SteelFrameJointKind kind) =>
            SteelFrameTestKit.Sketch().Both(side => SteelFrameEditing.WithColumn(side, SteelFrameEditing.ColumnOf(column, SteelFrameTestKit.Catalog), null, SteelFrameTestKit.Catalog) with { Joint = SteelFrameJoints.New(kind) });

        // What the lines say adds up to what is drawn, whatever joins the pieces and whichever measure is the one given.
        [Fact]
        public void TheLinesAddUpToTheLengthAndTheHeight()
        {
            foreach (var column in Columns)
                foreach (var kind in SteelFrameTestKit.Kinds)
                    foreach (var isBoth in new[] { true, false })
                        foreach (var goesOn in new[] { true, false })
                            foreach (var mode in Enum.GetValues<SteelFrameSpanMode>())
                            {
                                var frame = isBoth ? Of(column, kind) : SteelFrameTestKit.Sketch().Side(true, _ => Of(column, kind).Content.Right);
                                if (!goesOn) frame = frame.Both(side => side with { Top = new SteelFrameTop(null, 0.5) });
                                var parts = (frame with { SpanMode = mode }).Parts();
                                var where = string.Join(", ", column, kind, isBoth, goesOn, mode);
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
            var apart = (SteelFrameTestKit.Sketch() with { SpanMode = SteelFrameSpanMode.Faces, Span = 228 }).Side(true, side => side with { Joint = SteelFrameJoints.New(SteelFrameJointKind.OverPlates) }).Parts();
            Assert.Equal(new[] { "Claro, entre caras", "menos la holgura del lado A", "más el peralte de la columna B", "más el vuelo del lado B" }, SteelFrameSums.BeamOf(apart).Lines.Select(line => line.Text).ToArray());
            Assert.Equal(new[] { "Arriba de la viga", "menos el peralte de la viga", "menos su placa de apoyo" }, SteelFrameSums.ColumnOf(apart, apart.Right).Lines.Select(line => line.Text).ToArray());

            // Without a plate there is nothing to take away.
            var bare = SteelFrameTestKit.Sketch().Both(side => side with { Column = side.Column with { Base = null, Gussets = Array.Empty<SteelColumnGusset>(), Cap = null } }).Parts();
            Assert.Equal("El perfil mide lo mismo que la columna.", SteelFrameSums.CutTextOf(bare.Left));
            Assert.False(SteelFrameSums.ColumnOf(bare, bare.Left).IsCutShorter);
        }

        [Fact]
        public void EachPieceSaysWhatItCarries()
        {
            string Text(SteelFrameJointKind kind, Func<SteelFrameSide, SteelFrameSide> change = null)
            {
                var parts = SteelFrameTestKit.Sketch(kind).Both(change ?? (side => side)).Parts();
                var (beam, column) = SteelFrameSums.PiecesOf(parts, parts.Left);
                Assert.Equal((beam, column), SteelFrameSums.PiecesOf(parts, parts.Right) is var other ? (beam.SequenceEqual(other.OfBeam) ? beam : other.OfBeam, column.SequenceEqual(other.OfColumn) ? column : other.OfColumn) : default); // the two ends are the same
                return string.Join("; ", beam) + " | " + string.Join("; ", column);
            }

            Assert.Equal("placa de extremo; cartabón, con la placa que lo cierra | 4 atiesadores; 12 barrenos en su patín", Text(SteelFrameJointKind.HaunchPlate));
            Assert.Equal("17 barrenos en su perfil | placa de patín de arriba; placa de patín de abajo; placa de cortante; 4 atiesadores", Text(SteelFrameJointKind.FlangePlates));
            Assert.Equal("17 barrenos en su perfil | tapa, que es también la placa de arriba; placa de patín de abajo; placa de cortante; 2 atiesadores", Text(SteelFrameJointKind.FlangePlates, side => side with { Top = new SteelFrameTop(null, 0.5) }));
            Assert.Equal("5 barrenos en su perfil | placa de cortante", Text(SteelFrameJointKind.ShearTab));
            Assert.Equal("5 barrenos en su perfil | placa de cortante; tapa", Text(SteelFrameJointKind.ShearTab, side => side with { Top = new SteelFrameTop(null, 0.5) }));
            Assert.Equal("2 barrenos en su perfil | ángulo de asiento, soldado; ángulo de arriba", Text(SteelFrameJointKind.Seat));
            Assert.Equal("2 barrenos en su perfil | ménsula de placa con 2 cartabones; ángulo de arriba", Text(SteelFrameJointKind.Bracket));
            Assert.Equal("2 ángulos, atornillados al alma; 6 barrenos en su perfil | 12 barrenos en su patín", Text(SteelFrameJointKind.WebAngles));
            Assert.Equal("4 atiesadores; 4 barrenos en su perfil | tapa, con 4 barrenos", Text(SteelFrameJointKind.OverFlange));
            Assert.Equal("placa de apoyo; 4 atiesadores | tapa, con 4 barrenos", Text(SteelFrameJointKind.OverPlates));
        }

        // Another column or beam takes its own of the template it follows, and nothing of the one before; the measures written of the joint stay.
        [Fact]
        public void AnotherPieceGoesInItsPlace()
        {
            var catalog = SteelFrameTestKit.Catalog;
            var side = SteelFrameTestKit.Sketch().Content.Left with { Base = SteelFrameEditing.BaseFor(SteelFrameTestKit.Sketch().Content.Left, catalog) };
            var template = new SteelColumnTemplate("K1", "C-1", SteelFrameEditing.ColumnOf("AISC-W-W10X49", catalog));
            var followed = SteelFrameEditing.WithColumn(side, template.Content, template, catalog);
            Assert.Equal((template.Content, "K1", "C-1"), (followed.Column, followed.ColumnTemplateId, followed.ColumnTemplateName));
            Assert.Equal(side.Joint, followed.Joint);
            var loose = SteelFrameEditing.WithColumn(followed, SteelFrameEditing.ColumnOf("AISC-W-W12X65", catalog), null, catalog);
            Assert.Equal((null, null), (loose.ColumnTemplateId, loose.ColumnTemplateName));

            var content = SteelFrameEditing.WithBeam(SteelFrameTestKit.Sketch().Content, SteelFrameEditing.BeamOf("AISC-W-W18X50"), new SteelBeamTemplate("B1", "V-1", SteelFrameEditing.BeamOf("AISC-W-W18X50")));
            Assert.Equal(("AISC-W-W18X50", "B1", "V-1"), (content.Beam.SectionId, content.BeamTemplateId, content.BeamTemplateName));
            Assert.Null(SteelFrameEditing.WithBeam(content, content.Beam, null).BeamTemplateId);
        }

        // The base goes out for its anchors, or takes them in beside the web, and it is read back as it was put.
        [Theory]
        [InlineData("AISC-W-W12X65")]
        [InlineData("AISC-W-W8X31")]
        [InlineData("AISC-S-S12X40_8")]
        public void TheAnchorsGoInsideOrOutside(string section)
        {
            var catalog = SteelFrameTestKit.Catalog;
            var column = SteelFrameEditing.ColumnOf(section, catalog);
            var own = SteelColumnSection.Of(column, catalog);
            var start = SteelFrameEditing.BaseFor(SteelFrameTestKit.Sketch().Content.Left with { Column = column }, catalog);
            foreach (var isInside in new[] { true, false, true })
            {
                var changed = SteelFrameEditing.WithAnchors(start, own, isInside);
                Assert.Equal(isInside, SteelFrameEditing.AreAnchorsInside(changed.Plate, own));
                Assert.Empty(SteelFrameTestKit.Sketch().Both(side => side with { Column = column, Base = changed }).Errors());
            }
        }

        [Fact]
        public void ASeatOfAnEqualLegAngleHasNoLongOne()
        {
            var catalog = SteelFrameTestKit.Catalog;
            Assert.True(SteelFrameEditing.HasTwoLegs("AISC-L-L6X4X1_2", catalog));
            Assert.False(SteelFrameEditing.HasTwoLegs("AISC-L-L4X4X3_8", catalog));
            var seat = SteelFrameEditing.WithAngle(SteelFrameJoints.New(SteelFrameJointKind.Seat).Seat, "AISC-L-L4X4X3_8", true, catalog);
            Assert.Equal("AISC-L-L4X4X3_8", seat.SectionId);
            foreach (var isLong in new[] { true, false })
            {
                var turned = SteelFrameEditing.WithAngle(SteelFrameJoints.New(SteelFrameJointKind.Seat).Seat, "AISC-L-L6X4X1_2", isLong, catalog);
                Assert.Equal(isLong, turned.LongLegUp);
                Assert.Empty(SteelFrameTestKit.Sketch(SteelFrameJointKind.Seat).Joint(joint => joint with { Seat = turned }).Errors());
            }
        }

        [Fact]
        public void AFrameIsSaidInOneLine()
        {
            Assert.Contains("W12X65", SteelFrameBom.DescriptionOf(SteelFrameTestKit.Sketch().Parts()));
            Assert.Contains("W21X44", SteelFrameBom.DescriptionOf(SteelFrameTestKit.Sketch().Parts()));
            var apart = SteelFrameTestKit.Sketch().Side(true, _ => Of("AISC-HSS-RECT-HSS8X8X_375", SteelFrameJointKind.OverPlates).Content.Right);
            Assert.Contains("HSS8X8X3/8", SteelFrameBom.DescriptionOf(apart.Parts()));
        }
    }
}
