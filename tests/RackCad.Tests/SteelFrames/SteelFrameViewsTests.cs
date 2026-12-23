using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;
using Xunit;
using K = RackCad.Domain.Systems.SteelFrames.SteelFrameJointKind;

namespace RackCad.Tests
{
    /// <summary>I-88 (ADR-0087): the views of a frame, which AutoCAD draws, and the pictures of its page, which read the same pieces.</summary>
    public class SteelFrameViewsTests
    {
        private static SteelColumnView View(SteelFrame frame, SteelColumnViewKind kind) => SteelFrameViews.Build(frame, SteelFrameTestKit.Catalog, kind);

        private static double Round(double value) => Math.Round(value, 4);

        private static (double MinX, double MaxX, double MinY, double MaxY) Box(Bounds2D bounds) => (Round(bounds.MinX), Round(bounds.MaxX), Round(bounds.MinY), Round(bounds.MaxY));

        private static SteelColumnShape[] Of(IEnumerable<SteelColumnShape> shapes, SteelColumnShapeKind kind, bool? isHidden = null) => shapes.Where(shape => shape.Kind == kind && (isHidden == null || shape.IsHidden == isHidden)).ToArray();

        private static IEnumerable<(Point2D One, Point2D Other)> Sides(SteelColumnShape shape) => Enumerable.Range(0, shape.IsCircle ? 0 : shape.Points.Count - (shape.IsClosed ? 0 : 1)).Select(at => (shape.Points[at], shape.Points[(at + 1) % shape.Points.Count]));

        /// <summary>Every joint at both sides, with the column that goes on and with the one that ends there.</summary>
        private static IEnumerable<SteelFrame> Every() => SteelFrameTestKit.Kinds.SelectMany(kind => new[] { true, false }.Select(goesOn => SteelFrameTestKit.Sketch(kind).Both(side => goesOn ? side : side with { Top = new SteelFrameTop(null, 0.5) })))
            .Append(SteelFrameTestKit.Sketch(K.OverPlates).Side(true, side => side with { Column = SteelFrameEditing.ColumnOf(SteelColumnTestKit.LongHss, SteelFrameTestKit.Catalog), Joint = SteelFrameJoints.New(K.Seat) }));

        [Fact]
        public void TheZeroOfTheViewsIsTheAxisOfTheLeftColumnAtItsBase()
        {
            var sketch = SteelFrameTestKit.Sketch();
            Assert.Equal((-11.75, 251.75, -1.5, 150), Box(View(sketch, SteelColumnViewKind.Frontal).Bounds));
            Assert.Equal((-11.75, 11.75, -1.5, 150), Box(View(sketch, SteelColumnViewKind.LateralRight).Bounds));
            Assert.Equal((-11.75, 251.75, -11.75, 11.75), Box(View(sketch, SteelColumnViewKind.Planta).Bounds));
        }

        [Fact]
        public void TheUprightViewsAreTheTwoColumnsAndTheBeam()
        {
            var front = View(SteelFrameTestKit.Sketch(), SteelColumnViewKind.Frontal);
            // The outer flange of each column, whole; the top of the beam, from plate to plate.
            bool HasSeen(double x0, double y0, double x1, double y1) => front.Shapes.Where(shape => !shape.IsHidden).SelectMany(Sides).Any(side => new[] { side, (side.Other, side.One) }.Any(one => Near(one.Item1, x0, y0) && Near(one.Item2, x1, y1)));
            static bool Near(Point2D point, double x, double y) => Math.Abs(point.X - x) < 1e-3 && Math.Abs(point.Y - y) < 1e-3;
            Assert.True(HasSeen(-6.05, 10.25, -6.05, 149.25)); // from its gusset up
            Assert.True(HasSeen(246.05, 10.25, 246.05, 149.25));
            Assert.True(HasSeen(6.675, 144, 233.325, 144));
            // The haunch and its plate, and the stiffeners of the column behind nothing.
            Assert.NotEmpty(Of(front.Shapes, SteelColumnShapeKind.Gusset, false));
            Assert.NotEmpty(Of(front.Shapes, SteelColumnShapeKind.Stiffener, false));
            // The bolts lie in the paper: their holes are two hidden lines in each thing they go through.
            Assert.All(Of(front.Shapes, SteelColumnShapeKind.Hole), hole => Assert.True(hole.IsHidden));

            // From the right only the near column is seen, and the beam and the other one are behind it.
            var side = View(SteelFrameTestKit.Sketch(), SteelColumnViewKind.LateralRight);
            Assert.All(Of(side.Shapes, SteelColumnShapeKind.Hole), hole => Assert.True(hole.IsHidden));
            Assert.All(Of(side.Shapes, SteelColumnShapeKind.Stiffener), one => Assert.True(one.IsHidden));
        }

        [Fact]
        public void ThePlanIsCutOverTheBeam()
        {
            SteelColumnShape[] Contours(SteelFrame frame) => Of(View(frame, SteelColumnViewKind.Planta).Shapes, SteelColumnShapeKind.Profile).Where(shape => shape.IsClosed && shape.Points.Count > 4).ToArray();
            var goesOn = Contours(SteelFrameTestKit.Sketch());
            Assert.Equal(new[] { false, false }, goesOn.Select(shape => shape.IsHidden));
            Assert.Equal(new[] { 0.0, 240.0 }, goesOn.Select(shape => Round((shape.Points.Min(point => point.X) + shape.Points.Max(point => point.X)) / 2)));
            // Under its cap it is hidden.
            Assert.Equal(new[] { true, true }, Contours(SteelFrameTestKit.Sketch(K.OverPlates)).Select(shape => shape.IsHidden));
            Assert.Equal(new[] { true, true }, Contours(SteelFrameTestKit.Sketch().Both(side => side with { Top = new SteelFrameTop(null, 0.5) })).Select(shape => shape.IsHidden));

            // The holes of the flange plates are seen; the ones under the beam are not.
            SteelColumnShape[] Holes(K kind, bool isHidden) => Of(View(SteelFrameTestKit.Sketch(kind).Both(side => side with { Column = side.Column with { Base = null, Gussets = Array.Empty<SteelColumnGusset>() } }), SteelColumnViewKind.Planta).Shapes, SteelColumnShapeKind.Hole, isHidden).Where(shape => shape.IsCircle).ToArray();
            Assert.Equal((12, 0), (Holes(K.FlangePlates, false).Length, Holes(K.Seat, false).Length));
            Assert.Equal(4, Holes(K.Seat, true).Length);
            // By the sides of the flange they are seen on the plate of the beam.
            Assert.Equal(8, Holes(K.OverPlates, false).Length);
            Assert.Empty(Holes(K.OverFlange, false));
        }

        [Fact]
        public void EveryFrameIsDrawnWithEveryLineOnce()
        {
            foreach (var frame in Every())
            {
                var parts = frame.Parts();
                foreach (var kind in SteelColumnViews.Kinds)
                {
                    var view = SteelFrameViews.Build(parts, kind);
                    var what = frame.Content.Left.Joint.Kind + " " + frame.Content.Left.Top.GoesOn + " " + kind;
                    Assert.All(view.Shapes, shape => Assert.True(shape.IsCircle ? shape.Points.Count == 1 : shape.Points.Count >= (shape.IsClosed ? 3 : 2), what));
                    Assert.All(view.Shapes.SelectMany(shape => shape.Points), point => Assert.True(double.IsFinite(point.X) && double.IsFinite(point.Y)));
                    // No visible line over another one of the same kind: the drawing would have it twice.
                    foreach (var same in view.Shapes.Where(shape => !shape.IsHidden && !shape.IsCircle && shape.Kind != SteelColumnShapeKind.Anchor).GroupBy(shape => shape.Kind))
                    {
                        var keys = same.SelectMany(Sides).Select(side => new[] { side.One, side.Other }.Select(point => Round(point.X) + "," + Round(point.Y)).OrderBy(text => text, StringComparer.Ordinal).ToArray()).Select(ends => ends[0] + " " + ends[1]).ToArray();
                        if (same.Key == SteelColumnShapeKind.Profile) Assert.True(keys.Length == keys.Distinct().Count(), what + ": " + keys.GroupBy(key => key).FirstOrDefault(one => one.Count() > 1)?.Key);
                    }
                }
            }
        }

        [Fact]
        public void WhatIsHiddenHasSomethingInFront()
        {
            // Looked at one point at a time against the boxes of the pieces, without the engine that cuts the lines.
            var (seen, hidden) = (0, 0);
            foreach (var frame in Every())
            {
                var parts = frame.Parts();
                foreach (var kind in new[] { SteelColumnViewKind.Frontal, SteelColumnViewKind.LateralRight })
                {
                    var isFront = kind == SteelColumnViewKind.Frontal;
                    var boxes = parts.Pieces.Where(piece => piece.Radius == 0 && piece.Base.Count == 4 && piece.Along.X == 0 && piece.Along.Z == 0).Select(piece =>
                    {
                        var points = piece.Base.Concat(piece.Base.Select(point => point + piece.Along)).ToArray();
                        double Across(SteelPoint point) => isFront ? point.X : -point.Z;
                        double Near(SteelPoint point) => isFront ? point.Z : point.X;
                        return (MinX: points.Min(Across), MaxX: points.Max(Across), MinY: points.Min(point => point.Y), MaxY: points.Max(point => point.Y), Near: points.Max(Near), piece.Kind);
                    }).ToArray();
                    foreach (var shape in SteelFrameViews.Build(parts, kind).Shapes.Where(shape => shape.Kind == SteelColumnShapeKind.Profile))
                        foreach (var (one, other) in Sides(shape))
                            foreach (var part in new[] { 0.23, 0.71 })
                            {
                                var (x, y) = (one.X + (other.X - one.X) * part, one.Y + (other.Y - one.Y) * part);
                                var isUpright = Math.Abs(one.X - other.X) < 1e-6;
                                var (nx, ny) = isUpright ? (1e-3, 0.0) : (0.0, 1e-3);
                                // The edges of the profiles that go through there, and what is in front of both of its sides.
                                var edges = boxes.Where(box => box.Kind == SteelColumnPieceKind.Profile && x > box.MinX - 1e-5 && x < box.MaxX + 1e-5 && y > box.MinY - 1e-5 && y < box.MaxY + 1e-5
                                    && (isUpright ? Math.Min(Math.Abs(x - box.MinX), Math.Abs(x - box.MaxX)) : Math.Min(Math.Abs(y - box.MinY), Math.Abs(y - box.MaxY))) < 1e-5).ToArray();
                                Assert.NotEmpty(edges);
                                bool IsBehind(double near, double px, double py) => boxes.Any(box => box.Near > near + 1e-3 && px > box.MinX && px < box.MaxX && py > box.MinY && py < box.MaxY);
                                var isSeen = edges.Any(edge => !(IsBehind(edge.Near, x + nx, y + ny) && IsBehind(edge.Near, x - nx, y - ny)));
                                // What is not a box, like a haunch, can also hide it: then the test does not know.
                                if (shape.IsHidden && isSeen && parts.Pieces.Any(piece => piece.Base.Count != 4 || piece.Along.Y == 0)) continue;
                                Assert.True(isSeen != shape.IsHidden, frame.Content.Left.Joint.Kind + " " + kind + " at " + x + ", " + y + (isSeen ? ": hidden, and nothing is in front" : ": seen, with something in front"));
                                if (isSeen) seen++;
                                else hidden++;
                            }
                }
            }

            Assert.InRange(seen, 500, 1000000);
            Assert.InRange(hidden, 200, 1000000);
        }

        [Fact]
        public void TheViewsOfOneInsertionDoNotTouch()
        {
            var placed = SteelColumnViews.Arrange(SteelColumnViews.Kinds.Select(kind => View(SteelFrameTestKit.Sketch(), kind)));
            Assert.Equal(new[] { (0.0, 0.0), (251.75 + 24 + 11.75, 0.0), (0.0, -1.5 - 24 - 11.75) }, placed.Select(one => (Round(one.OffsetX), Round(one.OffsetY))));
        }

        [Fact]
        public void ThePicturesOfEveryJointShowItWhole()
        {
            foreach (var frame in Every())
            {
                var parts = frame.Parts();
                Assert.NotEmpty(SteelFrameDetails.Solid(parts));
                Assert.NotEmpty(SteelFrameDetails.Beam(parts).Shapes);
                foreach (var side in parts.Sides)
                {
                    var (low, high) = SteelFrameDetails.HeightOf(parts, side);
                    var (near, face) = (SteelFrameDetails.Joint(parts, side), SteelFrameDetails.JointFace(parts, side));
                    Assert.True(near.Bounds.MinY <= low + 1e-6 && near.Bounds.MaxY >= high - 1e-6, side.Joint.Kind + " " + side.Letter);
                    Assert.True(near.GoesOnDown);
                    Assert.Equal(side.Side.Top.GoesOn && side.Joint.Over == null && side.Joint.Kind != K.EndPlate ? side.Parts.ProfileEnd > high + 9 : near.GoesOnUp, near.GoesOnUp);
                    Assert.Equal(side.Towards, Math.Sign(near.BeamGoesOn.Value.X - side.Axis));
                    Assert.Equal((parts.Top - parts.Beam.Section.Height, parts.Top), (near.BeamGoesOn.Value.From, near.BeamGoesOn.Value.To));
                    // Where they are cut there is no edge.
                    Assert.DoesNotContain(Of(near.Shapes, SteelColumnShapeKind.Profile).SelectMany(Sides), edge => Math.Abs(edge.One.X - near.BeamGoesOn.Value.X) < 1e-6 && Math.Abs(edge.Other.X - near.BeamGoesOn.Value.X) < 1e-6);
                    Assert.DoesNotContain(Of(near.Shapes, SteelColumnShapeKind.Profile).SelectMany(Sides), edge => Math.Abs(edge.One.Y - near.From) < 1e-6 && Math.Abs(edge.Other.Y - near.From) < 1e-6);
                    Assert.Equal(side.Joint.Over == null, face.Others.Count > 0);
                    Assert.InRange(face.Bounds.MaxX - face.Bounds.MinX, 5, 40);
                    Assert.NotEmpty(SteelFrameDetails.JointSolid(parts, side));
                    Assert.NotEmpty(SteelFrameDetails.Column(side).Shapes);
                    var top = SteelFrameDetails.JointTop(parts, side);
                    Assert.Equal(SteelFrameDetails.HasTop(side.Joint), top != null);
                    if (top == null) continue;
                    var holes = side.Joint.FlangePlates is { } plates ? 2 * plates.Rows : side.Joint.Over != null ? side.CapHoles.Count : 2;
                    Assert.Equal(holes, Of(top.Shapes, SteelColumnShapeKind.Hole, false).Count(shape => shape.IsCircle));
                }
            }
        }

        // The page paints four of these pictures every time something is written.
        [Fact]
        public void ThePicturesAreReadyAtOnce()
        {
            var frame = SteelFrameTestKit.Sketch(K.FlangePlates);
            void Paint()
            {
                var parts = frame.Parts();
                foreach (var kind in SteelColumnViews.Kinds) SteelFrameDetails.Whole(parts, kind);
                SteelFrameDetails.Solid(parts);
                SteelFrameRules.ErrorsOf(frame, SteelFrameTestKit.Catalog);
                SteelFrameRules.NoticesOf(parts);
            }

            Paint();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (var time = 0; time < 5; time++) Paint();
            Assert.InRange(clock.ElapsedMilliseconds / 5, 0, 1500);
        }

        // Of a shape only what no line of another one covers is drawn, also when the lines go at a slant.
        [Theory]
        [InlineData(1, 0)]
        [InlineData(0, 1)]
        [InlineData(3, 4)]
        [InlineData(-5, 12)]
        public void OnlyWhatIsNotOverAnotherLineIsLeft(double x, double y)
        {
            Point2D At(double place) => new Point2D(7 + place * x, 2 + place * y);
            SteelColumnShape Line(double from, double to) => new SteelColumnShape(SteelColumnShapeKind.Profile, new[] { At(from), At(to) }, false, false);
            var lines = new SteelColumnLines(new[] { Line(2, 4), Line(6, 7) });
            Assert.Empty(lines.Rest(Line(2.5, 3.5)));
            var left = lines.Rest(Line(0, 10));
            Assert.Equal(new[] { (0.0, 2.0), (4.0, 6.0), (7.0, 10.0) }, left.Select(one => (Place(one.Points[0]), Place(one.Points[^1]))).OrderBy(one => one.Item1));
            Assert.Empty(lines.Rest(Line(10, 0))); // it is there from now on, also the other way
            var beside = new SteelColumnShape(SteelColumnShapeKind.Profile, new[] { new Point2D(At(0).X - y, At(0).Y + x), new Point2D(At(3).X - y, At(3).Y + x) }, false, false);
            Assert.Same(beside, Assert.Single(lines.Rest(beside)));

            double Place(Point2D point) => Math.Round(Math.Abs(x) > 0 ? (point.X - 7) / x : (point.Y - 2) / y, 6);
        }
    }
}
