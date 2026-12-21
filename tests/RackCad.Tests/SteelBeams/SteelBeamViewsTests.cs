using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelBeams;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-88 (ADR-0085): the views of a beam and its BOM, which read the same pieces.</summary>
    public class SteelBeamViewsTests
    {
        private static SteelBeam Beam => SteelBeamTestKit.Beam();

        private static SteelBeam Full => Beam.With(content => content with
        {
            Left = content.Left with { Plate = SteelBeamTestKit.EndPlate(27) with { HeightMode = SteelBeamPlateHeight.BelowTop } },
            Stiffeners = new[] { SteelBeamEditing.NewStiffener with { Count = 3, Spacing = 40 } },
            Gussets = new[] { SteelBeamEditing.NewGusset with { Count = 2 } },
        });

        private static SteelBeamView View(SteelBeam beam, SteelBeamViewKind kind) => SteelBeamViews.Build(beam, SteelBeamTestKit.Catalog, kind);

        private static double Round(double value) => Math.Round(value, 4);

        private static (int Seen, int Hidden) Count(SteelBeamView view, SteelBeamShapeKind kind) => (view.Shapes.Count(shape => shape.Kind == kind && !shape.IsHidden), view.Shapes.Count(shape => shape.Kind == kind && shape.IsHidden));

        [Fact]
        public void TheFrontalGoesFromFaceToFaceWithItsTopAtZero()
        {
            var view = View(Beam, SteelBeamViewKind.Frontal);
            Assert.Equal((0.0, 292.0, 0.0, -21.2), (Round(view.Bounds.MinX), Round(view.Bounds.MaxX), Round(view.Bounds.MaxY), Round(view.Bounds.MinY))); // the bearing plate is under it
            Assert.Equal((3, 0), Count(view, SteelBeamShapeKind.Profile)); // its outline and the inner line of each flange
            Assert.Equal((2, 0), Count(view, SteelBeamShapeKind.Plate));
            Assert.Equal((0, 10), Count(view, SteelBeamShapeKind.Hole)); // two sides of three rows and of two rows, inside their plates
        }

        [Fact]
        public void EachPieceIsDrawnOnceInTheLongViews()
        {
            var front = View(Full, SteelBeamViewKind.Frontal);
            Assert.Equal((3, 0), Count(front, SteelBeamShapeKind.Stiffener)); // the one behind the web is the same line
            Assert.Equal((1, 0), Count(front, SteelBeamShapeKind.Gusset)); // one behind the other
            var top = View(Full, SteelBeamViewKind.Planta);
            Assert.Equal((0, 6), Count(top, SteelBeamShapeKind.Stiffener)); // under the flange, at both sides of the web
            Assert.Equal((0, 2), Count(top, SteelBeamShapeKind.Gusset)); // under the beam
            Assert.Equal((2, 0), Count(View(Full.With(content => content with { Gussets = new[] { content.Gussets[0] with { Place = SteelBeamGussetPlace.Above } } }), SteelBeamViewKind.Planta), SteelBeamShapeKind.Gusset));

            // Lying down it is the other way round: its stiffeners are seen from the top, and behind its flange from the front.
            var lying = Full.With(content => content with { Rotation = 90, Left = SteelBeamEnd.Nothing, Right = SteelBeamEnd.Nothing, Gussets = Array.Empty<SteelBeamGusset>() });
            Assert.Equal((0, 6), Count(View(lying, SteelBeamViewKind.Frontal), SteelBeamShapeKind.Stiffener));
            Assert.Equal((3, 0), Count(View(lying, SteelBeamViewKind.Planta), SteelBeamShapeKind.Stiffener));
        }

        [Fact]
        public void ThePlanShowsOfABearingPlateOnlyWhatGoesPastTheBeam()
        {
            var view = View(Beam, SteelBeamViewKind.Planta);
            Assert.Equal((-5.75, 5.75), (Round(view.Bounds.MinY), Round(view.Bounds.MaxY)));
            var lines = view.Shapes.Where(shape => shape.Kind == SteelBeamShapeKind.Plate && !shape.IsClosed).ToList();
            Assert.All(lines, line => Assert.Equal(line.Points.All(point => Math.Abs(point.Y) <= 3.25 + 1e-9) && line.Points.Min(point => point.X) < 292 - 1e-9, line.IsHidden));
            Assert.Equal(2 * 11.5 + 2 * 8, lines.Sum(line => Math.Abs(line.Points[1].X - line.Points[0].X) + Math.Abs(line.Points[1].Y - line.Points[0].Y)), 6); // its whole outline, once
            Assert.Equal(4, view.Shapes.Count(shape => shape.IsCircle && !shape.IsHidden)); // its bolts are out of the flange
        }

        // ------------------------------------------------------------------ what an end may have besides a plate

        private static SteelBeam Coped => Beam.With(content => SteelBeamEditing.CopedFor(new SteelBeamEnd(SteelBeamEndKind.WebAngles, null, SteelBeamEditing.AnglesFor(SteelBeamTestKit.Beam().Parts().Section)),
            SteelBeamTestKit.Beam().Parts().Section, SteelBeamTestKit.Beam().Parts().Section) is var end ? content with { Right = end, CopeRadius = 0.5 } : content);

        [Fact]
        public void ACopedEndHasNoFlangeWhereItWasCut()
        {
            var beam = Coped;
            Assert.Equal((new SteelBeamCope(3.625, 1), new SteelBeamCope(3.625, 1)), (beam.Content.Right.TopCope, beam.Content.Right.BottomCope)); // (6.5 − 0.35) / 2 + 1/2, and 0.45 + 1/2, to the eighth above
            var front = View(beam, SteelBeamViewKind.Frontal);
            var outline = front.Shapes.First(shape => shape.Kind == SteelBeamShapeKind.Profile && shape.IsClosed).Points;
            Assert.Equal(291.5, outline.Max(point => point.X), 6); // short of the face of the other beam
            Assert.Equal((-1.0, -19.7), (outline.Where(point => point.X > 289).Max(point => point.Y), Math.Round(outline.Where(point => point.X > 289).Min(point => point.Y), 6)));
            Assert.Contains(outline, point => Math.Abs(point.X - 288.375) < 1e-9 && point.Y == 0); // where the flange starts
            Assert.All(front.Shapes.Where(shape => shape.Kind == SteelBeamShapeKind.Profile && !shape.IsClosed), line => Assert.Equal(288.375, line.Points[1].X, 6)); // and its inner line

            // The area of the outline: the rectangle, less its two corners, plus what the round ones leave.
            double Area(IReadOnlyList<RackCad.Application.Geometry.Point2D> points) => Math.Abs(points.Select((point, at) => point.X * points[(at + 1) % points.Count].Y - points[(at + 1) % points.Count].X * point.Y).Sum()) / 2;
            Assert.Equal((291.5 - 0.375) * 20.7 - 2 * (3.125 * 1 - 0.25 * (1 - Math.PI / 4)), Area(outline), 1);

            var top = View(beam, SteelBeamViewKind.Planta);
            var web = top.Shapes.Where(shape => shape.Kind == SteelBeamShapeKind.Profile && Math.Abs(Math.Abs(shape.Points[0].Y) - 0.175) < 1e-9 && shape.Points[0].Y == shape.Points[1].Y).ToList();
            Assert.Equal(new[] { true, true, false, false }, web.Select(line => line.IsHidden).OrderByDescending(hidden => hidden)); // under the flange and, where there is none, seen
            Assert.All(web.Where(line => !line.IsHidden), line => Assert.Equal((288.375, 291.5), (Math.Round(line.Points[0].X, 6), Math.Round(line.Points[1].X, 6))));
        }

        [Fact]
        public void ACopeOfOnlyTheTopShowsTheFlangeUnderIt()
        {
            var beam = Beam.With(content => content with { Right = SteelBeamEnd.Nothing with { TopCope = new SteelBeamCope(4, 1.5) } });
            var top = View(beam, SteelBeamViewKind.Planta);
            Assert.Equal(new[] { -3.25, 3.25 }, top.Shapes.Where(shape => shape.Kind == SteelBeamShapeKind.Profile && !shape.IsHidden && shape.Points[0].Y == shape.Points[1].Y && Math.Abs(shape.Points[0].Y) > 1).Select(line =>
            {
                Assert.Equal((0.375, 292.0), (line.Points[0].X, line.Points[1].X)); // one line from end to end: the top flange and then the bottom one
                return line.Points[0].Y;
            }).OrderBy(y => y));
            Assert.Contains(top.Shapes, shape => shape.Kind == SteelBeamShapeKind.Profile && !shape.IsHidden && Math.Abs(shape.Points[0].X - 288) < 1e-9 && Math.Abs(shape.Points[1].X - 288) < 1e-9); // the edge of the cut
        }

        [Fact]
        public void TheAnglesAreDrawnInEveryView()
        {
            var beam = Beam.With(content => content with { Right = new SteelBeamEnd(SteelBeamEndKind.WebAngles, null, SteelBeamEditing.AnglesFor(Beam.Parts().Section)) });
            var front = View(beam, SteelBeamViewKind.Frontal);
            Assert.Equal(5, front.Shapes.Count(shape => shape.IsCircle && !shape.IsHidden && Math.Abs(shape.Points[0].X - (292 - 2.25)) < 1e-9)); // the holes of the leg on the web, once
            Assert.Equal(10, View(beam, SteelBeamViewKind.LateralRight).Shapes.Count(shape => shape.IsCircle)); // those of the two legs of the other piece
            var top = View(beam, SteelBeamViewKind.Planta);
            var angles = top.Shapes.Where(shape => shape.Kind == SteelBeamShapeKind.Plate && shape.Points[0].X > 280 && !shape.IsClosed).ToList();
            Assert.Equal(2 * (4 + 4 + 0.375 * 2 + 3.625 * 2), angles.Sum(line => Math.Abs(line.Points[1].X - line.Points[0].X) + Math.Abs(line.Points[1].Y - line.Points[0].Y)), 6);
            Assert.Equal(4.175, top.Bounds.MaxY, 6);
            Assert.All(angles, line => Assert.Equal(line.Points.Average(point => point.X) < 291.5 && Math.Abs(line.Points.Average(point => point.Y)) < 3.25, line.IsHidden)); // under the flange, and past the tip of the beam seen
        }

        [Fact]
        public void TheHolesOfTheGroupsAreSeenOnTheirFaceAndHiddenOnTheirEdge()
        {
            var group = SteelBeamEditing.NewHoleGroup;
            SteelBeam With(params SteelBeamHoleGroup[] groups) => Beam.With(content => content with { Left = SteelBeamEnd.Nothing, Right = SteelBeamEnd.Nothing, HoleGroups = groups });
            var web = With(group with { Count = 3 });
            Assert.Equal((6, 0), Count(View(web, SteelBeamViewKind.Frontal), SteelBeamShapeKind.Hole));
            Assert.Equal((0, 6), Count(View(web, SteelBeamViewKind.Planta), SteelBeamShapeKind.Hole)); // two sides of three places

            var flanges = With(group with { Place = SteelBeamHolePlace.BothFlanges, RowSpacing = 3.5 });
            Assert.Equal((2, 0), Count(View(flanges, SteelBeamViewKind.Planta), SteelBeamShapeKind.Hole)); // the ones of the bottom are under those of the top
            Assert.Equal((0, 4), Count(View(flanges, SteelBeamViewKind.Frontal), SteelBeamShapeKind.Hole));
            Assert.Equal((0, 2), Count(View(With(group with { Place = SteelBeamHolePlace.BottomFlange, RowSpacing = 3.5 }), SteelBeamViewKind.Planta), SteelBeamShapeKind.Hole));

            var slot = View(With(group with { SlotLength = 2, Rows = 1 }), SteelBeamViewKind.Frontal).Shapes.Single(shape => shape.Kind == SteelBeamShapeKind.Hole);
            Assert.False(slot.IsCircle);
            Assert.Equal((2.0, 0.8125), (Round(slot.Points.Max(point => point.X) - slot.Points.Min(point => point.X)), Round(slot.Points.Max(point => point.Y) - slot.Points.Min(point => point.Y))));

            // A tube has them in its two walls: one behind the other. Lying down, the holes of the web are seen from the top.
            Assert.Equal((2, 0), Count(View(With(group).With(content => content with { SectionId = "AISC-HSS-RECT-HSS8X4X_250" }), SteelBeamViewKind.Frontal), SteelBeamShapeKind.Hole));
            Assert.Equal((2, 0), Count(View(With(group).With(content => content with { Rotation = 90 }), SteelBeamViewKind.Planta), SteelBeamShapeKind.Hole));
        }

        [Fact]
        public void AGussetWithItsPlateIsClosedAlongItsSlope()
        {
            var beam = Full.With(content => content with { Gussets = new[] { SteelBeamEditing.NewGusset with { Along = 12, Tall = 5, Plate = new SteelBeamGussetPlate(0.5) } } });
            var plate = Assert.Single(beam.Parts().GussetPlates);
            Assert.Equal((6.5, 14.4083), (plate.Width, Round(plate.Length))); // a 5-12-13 triangle: (12 + 0.5 × 13 / 5) and (5 + 0.5 × 13 / 12)
            Assert.Equal((2, 0), Count(View(beam, SteelBeamViewKind.Frontal), SteelBeamShapeKind.Gusset));
            Assert.Equal((0, 2), Count(View(beam, SteelBeamViewKind.LateralLeft), SteelBeamShapeKind.Gusset)); // behind the end plate
            Assert.Contains("Placa de cartabón 1/2\" × 6 1/2\" × 14 7/16\"", SteelBeamBom.Build(beam, SteelBeamTestKit.Catalog).Components[0].Pieces.Select(piece => piece.Description));
        }

        [Fact]
        public void EachLateralShowsItsOwnEndFromOutside()
        {
            var beam = Beam.With(content => content with { Left = content.Left with { Plate = content.Left.Plate with { Shift = SteelBeamShift.Front, ShiftOffset = 1 } } });
            var left = View(beam, SteelBeamViewKind.LateralLeft);
            Assert.Equal(6, left.Shapes.Count(shape => shape.IsCircle));
            Assert.Equal(5, Round(left.Shapes.Where(shape => shape.Kind == SteelBeamShapeKind.Plate).Max(shape => shape.Points.Max(point => point.X)))); // the front is at the right
            Assert.Contains(left.Shapes, shape => shape.Kind == SteelBeamShapeKind.Profile && shape.IsHidden); // behind the plate

            var right = View(beam, SteelBeamViewKind.LateralRight);
            Assert.Equal(0, right.Shapes.Count(shape => shape.IsCircle)); // a bearing plate is seen on its edge
            Assert.All(right.Shapes.Where(shape => shape.Kind == SteelBeamShapeKind.Profile), shape => Assert.False(shape.IsHidden));

            var other = beam.With(content => content with { Right = content.Left });
            Assert.Equal(-5, Round(View(other, SteelBeamViewKind.LateralRight).Shapes.Where(shape => shape.Kind == SteelBeamShapeKind.Plate).Min(shape => shape.Points.Min(point => point.X)))); // the same front, at the left
        }

        [Fact]
        public void TheViewsOfOneInsertionDoNotTouch()
        {
            var views = SteelBeamViews.Kinds.Select(kind => View(Full, kind)).ToArray();
            var placed = SteelBeamViews.Arrange(views.Reverse());
            Assert.Equal((SteelBeamViewKind.Frontal, 0.0, 0.0), (placed[0].View.Kind, placed[0].OffsetX, placed[0].OffsetY));
            Assert.Equal(0, placed[1].OffsetX); // the plan is under it, with their ends aligned
            for (var one = 0; one < placed.Count; one++)
                for (var other = one + 1; other < placed.Count; other++)
                {
                    var (a, b) = (placed[one], placed[other]);
                    Assert.True(a.OffsetX + a.View.Bounds.MaxX < b.OffsetX + b.View.Bounds.MinX || a.OffsetY + a.View.Bounds.MinY > b.OffsetY + b.View.Bounds.MaxY, a.View.Kind + " " + b.View.Kind);
                }

            Assert.Equal((0.0, 0.0), (SteelBeamViews.Arrange(new[] { views[3] })[0].OffsetX, SteelBeamViews.Arrange(new[] { views[3] })[0].OffsetY)); // one alone goes at the point
        }

        [Fact]
        public void EveryFamilyAndEveryPositionIsDrawn()
        {
            foreach (var id in new[] { SteelBeamTestKit.W21, "AISC-S-S10X25_4", "AISC-C-C10X15_3", "AISC-L-L6X4X1_2", "AISC-HSS-RECT-HSS8X4X_250" })
            {
                SteelBeamTestKit.Catalog.TryGetById(id, out var definition);
                foreach (var position in SteelBeamEditing.PositionsOf(definition))
                    foreach (var kind in SteelBeamViews.Kinds)
                    {
                        var view = View(Beam.With(content => content with { SectionId = id, Rotation = position.Rotation, Mirrored = position.Mirrored }), kind);
                        Assert.True(view.Bounds.HasArea, id + " " + position.Label + " " + kind);
                        Assert.All(view.Shapes, shape => Assert.All(shape.Points, point => Assert.True(double.IsFinite(point.X) && double.IsFinite(point.Y))));
                        Assert.NotEmpty(SteelBeamIsometric.Build(Beam.With(content => content with { SectionId = id, Rotation = position.Rotation, Mirrored = position.Mirrored }).Parts(), kind == SteelBeamViewKind.LateralRight));
                    }
            }
        }

        [Fact]
        public void TheEndInThreeDimensionsIsPaintedFromTheBackToTheFront()
        {
            var beam = Full.With(content => content with
            {
                Right = Coped.Content.Right, CopeRadius = 0.5, Gussets = new[] { SteelBeamEditing.NewGusset with { Along = 12, Tall = 5, Plate = SteelBeamEditing.NewGussetPlate } },
                HoleGroups = new[] { SteelBeamEditing.NewHoleGroup with { At = 20 }, SteelBeamEditing.NewHoleGroup with { Place = SteelBeamHolePlace.BottomFlange, At = 24, RowSpacing = 3.5 } },
            });
            var left = SteelBeamIsometric.Build(beam.Parts(), isRight: false);
            Assert.Equal(SteelBeamShapeKind.Plate, left[0].Kind); // the end plate is behind all
            Assert.Equal(SteelBeamShapeKind.Plate, left[^1].Kind); // and the plate under the gusset, before all
            Assert.Equal(6 + 2 + 2, left.Sum(face => face.Holes.Count)); // of the end plate, the web and the flange
            Assert.Equal((10, 2), (SteelBeamIsometric.Build(beam.Parts(), isRight: true).Where(face => face.Kind == SteelBeamShapeKind.Plate).Sum(face => face.Holes.Count) - 5, beam.Parts().AnglesAt(true).Count())); // the front angle has its two legs, the back one the other
            foreach (var isRight in new[] { false, true })
                Assert.All(SteelBeamIsometric.Build(beam.Parts(), isRight), face => Assert.All(face.Points.Concat(face.Holes.SelectMany(hole => hole)), point => Assert.True(double.IsFinite(point.X) && double.IsFinite(point.Y))));
        }

        // ------------------------------------------------------------------ the BOM

        // Each end in three dimensions has its tip at its side, as in the frontal.
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void EachEndInThreeDimensionsHasItsTipAtItsSide(bool isRight)
        {
            var beam = Beam.With(content => content with { Right = content.Left });
            double Middle(SteelBeamShapeKind kind) => SteelBeamIsometric.Build(beam.Parts(), isRight).Where(face => face.Kind == kind).SelectMany(face => face.Points).Average(point => point.X);
            Assert.Equal(isRight, Middle(SteelBeamShapeKind.Plate) > Middle(SteelBeamShapeKind.Profile));
        }

        [Fact]
        public void TheBomHasTheBeamWithItsPieces()
        {
            var bom = SteelBeamBom.Build(Full, SteelBeamTestKit.Catalog);
            var beam = Assert.Single(bom.Components);
            Assert.Equal(("Viga", 292.0, 1, "W21X44, con placa de extremo, placa de apoyo, 6 atiesadores y 2 cartabones"), (beam.Category, beam.Length, beam.Quantity, beam.Description));
            Assert.Equal(new[]
            {
                "Perfil estructural|W21X44|291.625|1",
                "Placa|Placa de extremo 3/8\" × 8\" × 27\", 6 barrenos Ø 13/16\" (3 × 2, paso 3\", gramil 5 1/2\")|0|1",
                "Placa|Placa de apoyo 1/2\" × 11 1/2\" × 8\", 4 barrenos Ø 13/16\" (2 × 2, paso 4\", gramil 8 1/2\")|0|1",
                "Atiesador|Atiesador 1/4\" × 3\" × 19.8\", chaflán 3/4\"|0|6",
                "Cartabón|Cartabón 3/8\" × 6\" × 6\"|0|2",
            }, beam.Pieces.Select(piece => FormattableString.Invariant($"{piece.Category}|{piece.Description}|{piece.Length}|{piece.Quantity}")));
        }

        [Fact]
        public void TheBomSaysTheAnglesAndWhatIsDoneToTheSection()
        {
            var beam = Coped.With(content => content with { HoleGroups = new[] { SteelBeamEditing.NewHoleGroup with { Count = 2 }, SteelBeamEditing.NewHoleGroup with { Place = SteelBeamHolePlace.BothFlanges, RowSpacing = 3.5 } } });
            var one = SteelBeamBom.Build(beam, SteelBeamTestKit.Catalog).Components[0];
            Assert.Equal("W21X44, con placa de extremo y 2 ángulos de conexión (troqueles: 9 en el alma y 4 en los patines; despatinado derecho arriba 3 5/8\" × 1\" y abajo 3 5/8\" × 1\")", one.Description);
            var angles = Assert.Single(one.Pieces, piece => piece.Category == SteelBeamBom.Angle);
            Assert.Equal((2, 14.5, "Ángulo de conexión L4X4X3/8, 5 filas de barrenos Ø 13/16\" cada 3\", orilla 1 1/4\", gramil 2 1/4\" y 2 1/4\", atornillado"), (angles.Quantity, angles.Length, angles.Description));
            Assert.Equal(292 - 0.375 - 0.5, one.Pieces[0].Length);
        }

        [Fact]
        public void TwoEqualPlatesAreOnePieceOfTwoAndTwoGridsAreTwoPieces()
        {
            IReadOnlyList<BomLine> Plates(SteelBeamEnd right) => SteelBeamBom.Build(Beam.With(content => content with { Right = right }), SteelBeamTestKit.Catalog).Components[0].Pieces.Where(piece => piece.Category == SteelBeamBom.Plate).ToList();
            var left = Beam.Content.Left;
            Assert.Equal(2, Assert.Single(Plates(left)).Quantity);
            Assert.Equal(2, Plates(left with { Plate = left.Plate with { Holes = left.Plate.Holes with { FirstRow = 2 } } }).Count);
        }

        [Fact]
        public void TwoBeamsAreTheSameItemOnlyWhenTheyAreTheSamePiece()
        {
            string Key(SteelBeam beam) => SteelBeamBom.Build(beam, SteelBeamTestKit.Catalog).Components[0] is var one ? one.ProfileId + "|" + one.Length : null;
            Assert.Equal(Key(Beam), Key(Beam with { Name = "Otra", TemplateId = "T", TemplateName = "V" }));
            Assert.NotEqual(Key(Beam), Key(Beam with { Length = 293 }));
            Assert.NotEqual(Key(Beam), Key(Beam.With(content => content with { Right = SteelBeamEnd.Nothing })));
            Assert.StartsWith("W21X44-", Key(Beam));
        }

        [Fact]
        public void ABeamWithErrorsHasNoBom()
        {
            Assert.Throws<InvalidOperationException>(() => SteelBeamBom.Build(Beam with { Length = 1 }, SteelBeamTestKit.Catalog));
        }
    }
}
