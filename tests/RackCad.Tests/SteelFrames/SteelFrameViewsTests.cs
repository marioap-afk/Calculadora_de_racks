using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;
using Xunit;
using K = RackCad.Application.Systems.SteelFrames.SteelFrameJointKind;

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

        /// <summary>Every joint at both sides, with a column that goes on as far as it is asked and with one that ends there; two different sides; and pieces that do not agree yet.</summary>
        private static IEnumerable<SteelFrame> Every() => SteelFrameJoints.All.SelectMany(kind => new[] { SteelFrameTestKit.Sketch(kind), Ending(SteelFrameTestKit.Sketch(kind)) })
            .Append(SteelFrameTestKit.Sketch(K.OverPlates).Side(true, _ => SteelFrameTestKit.Of(SteelFrameEditing.ColumnOf(SteelColumnTestKit.LongHss, SteelFrameTestKit.Catalog), SteelFrameTestKit.Bare.Content.Beam).Content.Right).Joined(K.Seat, true))
            .Append(SteelFrameTestKit.Mixed(SteelFrameTestKit.Sketch(K.Bracket), SteelFrameTestKit.Sketch())).Append(SteelFrameTestKit.Mixed(SteelFrameTestKit.Bare, SteelFrameTestKit.Sketch(K.OverPlates))).Append(SteelFrameTestKit.Bare);

        // Its columns end at the top of the beam, under their caps.
        private static SteelFrame Ending(SteelFrame frame) => frame.Both(side => side with
        {
            Above = 0.75, Column = side.Column with { Arrivals = side.Column.Arrivals.Select(arrival => arrival.From == SteelColumnFrom.Top ? arrival with { At = 0.75 } : arrival).ToArray(), Stiffeners = Array.Empty<SteelColumnStiffener>() },
        });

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
            Assert.Equal(new[] { true, true }, Contours(Ending(SteelFrameTestKit.Sketch())).Select(shape => shape.IsHidden));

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
                    var what = SteelFrameBom.DescriptionOf(parts) + " " + frame.Content.Left.Above + " " + kind;
                    Assert.All(view.Shapes, shape => Assert.True(shape.IsCircle ? shape.Points.Count == 1 : shape.Points.Count >= (shape.IsClosed ? 3 : 2), what));
                    Assert.All(view.Shapes.SelectMany(shape => shape.Points), point => Assert.True(double.IsFinite(point.X) && double.IsFinite(point.Y)));
                    // No visible line over another one of the same kind: the drawing would have it twice.
                    foreach (var same in view.Shapes.Where(shape => !shape.IsHidden && !shape.IsCircle).GroupBy(shape => shape.Kind))
                    {
                        var keys = same.SelectMany(Sides).Select(side => new[] { side.One, side.Other }.Select(point => Round(point.X) + "," + Round(point.Y)).OrderBy(text => text, StringComparer.Ordinal).ToArray()).Select(ends => ends[0] + " " + ends[1]).ToArray();
                        Assert.True(keys.Length == keys.Distinct().Count(), what + ": " + keys.GroupBy(key => key).FirstOrDefault(one => one.Count() > 1)?.Key);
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
                                Assert.True(isSeen != shape.IsHidden, SteelFrameBom.DescriptionOf(parts) + " " + kind + " at " + x + ", " + y + (isSeen ? ": hidden, and nothing is in front" : ": seen, with something in front"));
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
                var (parts, check) = (frame.Parts(), frame.Check());
                Assert.NotEmpty(SteelFrameDetails.Solid(parts));
                foreach (var side in parts.Sides)
                {
                    var joint = check.At(side.IsRight);
                    var where = SteelFrameBom.DescriptionOf(parts) + " " + side.Letter;
                    var room = SteelFrameDetails.NearOf(parts, side);
                    var near = SteelFrameDetails.Joint(parts, side, room);
                    Assert.True(near.Bounds.MinY <= parts.Bottom && near.Bounds.MaxY >= parts.Top - 1e-6, where);
                    Assert.True(near.GoesOnDown, where);
                    Assert.Equal(side.Towards, Math.Sign(near.BeamGoesOn.Value.X - side.Axis));
                    Assert.Equal((parts.Bottom, parts.Top), (near.BeamGoesOn.Value.From, near.BeamGoesOn.Value.To));
                    // Where they are cut there is no edge.
                    Assert.DoesNotContain(Of(near.Shapes, SteelColumnShapeKind.Profile).SelectMany(Sides), edge => Math.Abs(edge.One.X - near.BeamGoesOn.Value.X) < 1e-6 && Math.Abs(edge.Other.X - near.BeamGoesOn.Value.X) < 1e-6);
                    Assert.DoesNotContain(Of(near.Shapes, SteelColumnShapeKind.Profile).SelectMany(Sides), edge => Math.Abs(edge.One.Y - near.From) < 1e-6 && Math.Abs(edge.Other.Y - near.From) < 1e-6);
                    Assert.NotEmpty(SteelFrameDetails.JointApart(parts, side, room));

                    // The holes, one over the other: together when they agree, and each of its piece when they do not.
                    var holes = SteelFrameDetails.HolesOf(joint);
                    Assert.Equal(joint.State == SteelFrameJointState.None, holes == null);
                    if (holes != null)
                    {
                        Assert.Equal(joint.Fits, holes.AreTogether);
                        Assert.NotEmpty(holes.Areas);
                        Assert.All(holes.Holes, hole => Assert.True(hole.IsOfBeam || hole.IsOfColumn, where));
                    }

                    var top = SteelFrameDetails.HasTop(joint) ? SteelFrameDetails.JointTop(joint) : null;
                    if (top == null || !joint.Fits) continue;
                    var expected = joint.Beam == SteelFrameUnion.Flanges ? joint.Pairs.Single(pair => pair.Plane == SteelFramePlane.Top).Beam.Count : joint.Pairs[0].Beam.Count;
                    Assert.True(expected <= Of(top.Shapes, SteelColumnShapeKind.Hole).Count(shape => shape.IsCircle), where + ": " + expected);
                }
            }
        }

        // Of a proposal, what is new is marked in the picture after it, and what goes in the one before; both show the same place.
        [Fact]
        public void WhatAProposalChangesIsMarked()
        {
            var before = SteelFrameTestKit.Mixed(SteelFrameTestKit.Sketch(K.Bracket), SteelFrameTestKit.Sketch());
            var fix = before.Fixes()[0];
            Assert.True(fix.ChangesColumn && !fix.ChangesBeam);
            var (one, other) = (before.Parts(), fix.Frame.Parts());
            foreach (var isRight in new[] { false, true })
            {
                var near = SteelFrameDetails.NearOf(one, other, isRight);
                var (was, will) = (SteelFrameDetails.Joint(one, one.SideAt(isRight), near, other, SteelColumnMark.Gone), SteelFrameDetails.Joint(other, other.SideAt(isRight), near, one, SteelColumnMark.New));
                Assert.Equal((was.From, was.Left, was.Right), (will.From, will.Left, will.Right));
                SteelColumnMark[] Marks(SteelColumnDetail detail) => detail.Faces.Select(face => face.Mark).Distinct().OrderBy(mark => mark).ToArray();
                Assert.Equal(new[] { SteelColumnMark.None, SteelColumnMark.Gone }, Marks(was)); // the bracket
                Assert.Equal(new[] { SteelColumnMark.None, SteelColumnMark.New }, Marks(will)); // the stiffeners

                // Their outlines too: no plate that is new keeps the color of the ones that were there.
                Assert.Contains(was.Shapes, shape => shape.Mark == SteelColumnMark.Gone);
                Assert.All(will.Shapes.Where(shape => shape.Kind == SteelColumnShapeKind.Stiffener), shape => Assert.Equal(SteelColumnMark.New, shape.Mark));
                Assert.All(will.Shapes.Where(shape => shape.Kind == SteelColumnShapeKind.Profile), shape => Assert.Equal(SteelColumnMark.None, shape.Mark));
                Assert.Equal(2, will.Shapes.Where(shape => shape.Kind == SteelColumnShapeKind.Hole).Select(shape => shape.Mark).Distinct().Count()); // the ones of the column are new, the ones of the plate are not
                Assert.Contains(SteelFrameDetails.JointApart(one, one.SideAt(isRight), near, other, SteelColumnMark.Gone), face => face.Mark == SteelColumnMark.Gone);
                Assert.Contains(SteelFrameDetails.JointApart(other, other.SideAt(isRight), near, one, SteelColumnMark.New), face => face.Mark == SteelColumnMark.New);
            }

            // With nothing changed nothing is marked.
            var same = SteelFrameDetails.NearOf(one, one, false);
            Assert.All(SteelFrameDetails.Joint(one, one.Left, same, one, SteelColumnMark.New).Faces, face => Assert.Equal(SteelColumnMark.None, face.Mark));
            Assert.All(SteelColumnViews.Kinds.SelectMany(kind => SteelFrameViews.Build(other, kind).Shapes), shape => Assert.Equal(SteelColumnMark.None, shape.Mark));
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
                SteelFrameRules.NoticesOf(new SteelFrameCheck(parts));
            }

            long Time()
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                Paint();
                return clock.ElapsedMilliseconds;
            }

            // The quickest of them, and with room: by itself it is a few tenths of a second, but with the computer at its limit it was 1.7 s.
            Paint();
            Assert.InRange(Enumerable.Range(0, 5).Min(_ => Time()), 0, 5000);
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
