using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Geometry;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-88 (ADR-0086): the views of a column, the pictures of its page and its BOM, which read the same pieces.</summary>
    public class SteelColumnViewsTests
    {
        private static SteelColumn Bare => SteelColumnTestKit.Bare();

        private static SteelColumn Sketch => SteelColumnTestKit.Sketch();

        private static SteelColumnView View(SteelColumn column, SteelColumnViewKind kind) => SteelColumnViews.Build(column, SteelColumnTestKit.Catalog, kind);

        private static double Round(double value) => Math.Round(value, 4);

        private static (double MinX, double MaxX, double MinY, double MaxY) Box(IEnumerable<Point2D> points) => points.ToArray() is var all ? (Round(all.Min(point => point.X)), Round(all.Max(point => point.X)), Round(all.Min(point => point.Y)), Round(all.Max(point => point.Y))) : default;

        private static SteelColumnShape[] Of(SteelColumnView view, SteelColumnShapeKind kind, bool? isHidden = null) => view.Shapes.Where(shape => shape.Kind == kind && (isHidden == null || shape.IsHidden == isHidden)).ToArray();

        private static double Length(IEnumerable<SteelColumnShape> shapes) => shapes.Where(shape => !shape.IsCircle).Sum(shape =>
            Enumerable.Range(0, shape.Points.Count - (shape.IsClosed ? 0 : 1)).Sum(at => Distance(shape.Points[at], shape.Points[(at + 1) % shape.Points.Count])));

        private static double Distance(Point2D one, Point2D other) => Math.Sqrt((one.X - other.X) * (one.X - other.X) + (one.Y - other.Y) * (one.Y - other.Y));

        // ------------------------------------------------------------------ the three views

        [Fact]
        public void TheUprightViewsGoFromTheGroutToTheTop()
        {
            foreach (var kind in new[] { SteelColumnViewKind.Frontal, SteelColumnViewKind.LateralRight })
                Assert.Equal((-11.75, 11.75, -1.5, 240.0), (Round(View(Bare, kind).Bounds.MinX), Round(View(Bare, kind).Bounds.MaxX), Round(View(Bare, kind).Bounds.MinY), Round(View(Bare, kind).Bounds.MaxY)));

            // The edges of the section, from the plate up; behind the flanges, the web.
            static double[] Edges(SteelColumnView view, bool isHidden) => Of(view, SteelColumnShapeKind.Profile, isHidden).Where(line => line.Points[0].X == line.Points[^1].X).Select(line => Round(line.Points[0].X)).OrderBy(x => x).ToArray();
            var front = View(Bare, SteelColumnViewKind.Frontal);
            Assert.Equal(new[] { -6.05, -5.445, 5.445, 6.05 }, Edges(front, false));
            Assert.Empty(Edges(front, true));
            var side = View(Bare, SteelColumnViewKind.LateralRight);
            Assert.Equal(new[] { -6.0, 6.0 }, Edges(side, false));
            Assert.Equal(new[] { -0.195, 0.195 }, Edges(side, true));
            Assert.All(Of(front, SteelColumnShapeKind.Profile).Where(line => line.Points[0].X == line.Points[^1].X), line => Assert.Equal((1.25, 240.0), (line.Points.Min(point => point.Y), line.Points.Max(point => point.Y))));

            // Without plates the section ends with a line at each end.
            var alone = View(Bare.With(content => content with { Base = null }), SteelColumnViewKind.Frontal);
            Assert.Equal(new[] { 0.0, 240.0 }, Of(alone, SteelColumnShapeKind.Profile, false).Where(line => line.Points[0].Y == line.Points[^1].Y).Select(line => line.Points[0].Y).OrderBy(y => y));
            Assert.DoesNotContain(front.Shapes, shape => shape.Kind == SteelColumnShapeKind.Profile && shape.Points.All(point => point.Y == 1.25)); // over the plate it is its line
        }

        [Fact]
        public void ThePlanHasTheFrontBelow()
        {
            var column = Bare.With(content => content with { Gussets = new[] { new SteelColumnGusset { Place = SteelColumnPlace.Open, Thickness = 0.5, Along = 5, Tall = 8 } } }); // the web, at the front
            var plan = View(column, SteelColumnViewKind.Planta);
            Assert.Equal((-0.25, 0.25, -5.195, -0.195), Box(Of(plan, SteelColumnShapeKind.Gusset).SelectMany(shape => shape.Points)));
            Assert.Equal((-11.75, 11.75, -11.75, 11.75), (Round(plan.Bounds.MinX), Round(plan.Bounds.MaxX), Round(plan.Bounds.MinY), Round(plan.Bounds.MaxY)));
            Assert.Equal((-6.05, 6.05, -6.0, 6.0), Box(Assert.Single(Of(plan, SteelColumnShapeKind.Profile)).Points)); // its real contour, with its curves
            Assert.True(Of(plan, SteelColumnShapeKind.Profile)[0].Points.Count > 12);

            // From the right the front is at the left.
            Assert.Equal((-5.195, -0.195), (Box(Of(View(column, SteelColumnViewKind.LateralRight), SteelColumnShapeKind.Gusset).SelectMany(shape => shape.Points)).MinX, Box(Of(View(column, SteelColumnViewKind.LateralRight), SteelColumnShapeKind.Gusset).SelectMany(shape => shape.Points)).MaxX));
        }

        [Fact]
        public void EachAnchorIsSeenOverItsPlateAndItsHoleUnderIt()
        {
            var plan = View(Bare, SteelColumnViewKind.Planta);
            Assert.Equal(new[] { (-8.5, -8.5), (-8.5, 8.5), (8.5, -8.5), (8.5, 8.5) }, Of(plan, SteelColumnShapeKind.Hole).Where(shape => shape.IsCircle).Select(shape => (Round(shape.Points[0].X), Round(shape.Points[0].Y))).OrderBy(at => at));
            Assert.All(Of(plan, SteelColumnShapeKind.Hole), shape => Assert.Equal((true, 0.9375), (shape.IsHidden, shape.Radius))); // under its washer
            Assert.Equal(4, Of(plan, SteelColumnShapeKind.Anchor).Count(shape => shape.IsCircle && !shape.IsHidden && shape.Radius == 0.5)); // the rod
            var front = View(Bare, SteelColumnViewKind.Frontal);
            Assert.All(Of(front, SteelColumnShapeKind.Hole), shape => Assert.True(shape.IsHidden));
            Assert.Equal(4, Of(front, SteelColumnShapeKind.Hole).Length); // the two sides of each row, once
            Assert.Equal((1.25, 3.625), (Box(Of(front, SteelColumnShapeKind.Anchor).SelectMany(shape => shape.Points)).MinY, Box(Of(front, SteelColumnShapeKind.Anchor).SelectMany(shape => shape.Points)).MaxY)); // washer 3/8", nut 1" and rod 1"
        }

        // D-66: without its anchors, each hole of the plate is seen: a circle, whole.
        [Fact]
        public void WithoutItsAnchorsTheRoundHolesOfThePlateAreSeen()
        {
            var column = Bare.With(content => content with { Base = content.Base with { AnchorsDrawn = false } });
            Assert.DoesNotContain(column.Parts().Pieces, piece => piece.Kind is SteelColumnPieceKind.Washer or SteelColumnPieceKind.Nut or SteelColumnPieceKind.Rod);
            foreach (var kind in SteelColumnViews.Kinds) Assert.Empty(Of(View(column, kind), SteelColumnShapeKind.Anchor));
            var holes = Of(View(column, SteelColumnViewKind.Planta), SteelColumnShapeKind.Hole);
            Assert.All(holes, shape => Assert.Equal((true, false, 0.9375), (shape.IsCircle, shape.IsHidden, shape.Radius)));
            Assert.Equal(new[] { (-8.5, -8.5), (-8.5, 8.5), (8.5, -8.5), (8.5, 8.5) }, holes.Select(shape => (Round(shape.Points[0].X), Round(shape.Points[0].Y))).OrderBy(at => at));
            Assert.Equal(4, Of(View(column, SteelColumnViewKind.Frontal), SteelColumnShapeKind.Hole, true).Length); // through the thickness of the plate they are hidden, as before
            var face = SteelColumnIsometric.Base(column.Parts()).Single(one => one.Kind == SteelColumnPieceKind.BasePlate && one.Shade == 0);
            Assert.Equal(4, face.Holes.Count);
            Assert.All(face.Holes, hole => Assert.Equal(32, hole.Count)); // round to the eye

            // They are only not drawn: the column is the same piece, with the same notices.
            Assert.Equal((4, 1.875), (column.Parts().Anchors.Count, column.Parts().AnchorHole));
            var near = Bare.With(content => content with { Base = content.Base with { EdgeX = 1 } });
            Assert.NotEmpty(near.Notices());
            Assert.Equal(near.Notices(), near.With(content => content with { Base = content.Base with { AnchorsDrawn = false } }).Notices());
            static (string, string) Item(SteelColumn one) => SteelColumnBom.Build(one, SteelColumnTestKit.Catalog).Components[0] is var item ? (item.ProfileId, string.Join("|", item.Pieces.Select(piece => piece.Description))) : default;
            Assert.Equal(Item(Bare), Item(column));
        }

        // A thin gusset over the middle of a hole does not hide it: it is seen, whole. One that covers most of it does.
        [Fact]
        public void AHoleIsHiddenWhenMostOfItIsCovered()
        {
            SteelColumnShape[] Holes(double thickness) => Of(View(Bare.With(content => content with
            {
                Base = content.Base with { AnchorsDrawn = false, AnchorsAcross = 3, AnchorsDeep = 3 }, Gussets = new[] { new SteelColumnGusset { Place = SteelColumnPlace.FirstAndSecond, Thickness = thickness, Along = 4.5, Tall = 9 } },
            }), SteelColumnViewKind.Planta), SteelColumnShapeKind.Hole);
            var middle = new[] { (-8.5, 0.0), (8.5, 0.0) };
            Assert.Equal(8, Holes(0.5).Length);
            Assert.All(Holes(0.5), shape => Assert.Equal((true, false), (shape.IsCircle, shape.IsHidden)));
            Assert.Equal(middle, Holes(1.5).Where(shape => shape.IsHidden).Select(shape => (Round(shape.Points[0].X), Round(shape.Points[0].Y))).OrderBy(at => at));
            Assert.All(Holes(1.5), shape => Assert.True(shape.IsCircle));
        }

        // D-67: without grout, the plate is what is lowest.
        [Fact]
        public void WithoutGroutNothingIsUnderThePlate()
        {
            var column = Bare.With(content => content with { Base = content.Base with { Grout = 0 } });
            foreach (var kind in SteelColumnViews.Kinds) Assert.Empty(Of(View(column, kind), SteelColumnShapeKind.Grout));
            Assert.Equal((-11.0, 11.0, 0.0), (Round(View(column, SteelColumnViewKind.Frontal).Bounds.MinX), Round(View(column, SteelColumnViewKind.Frontal).Bounds.MaxX), Round(View(column, SteelColumnViewKind.Frontal).Bounds.MinY)));
            Assert.Equal(-11, Round(View(column, SteelColumnViewKind.Planta).Bounds.MinY));
        }

        [Fact]
        public void AHoleIsSeenOnItsFaceAndHiddenOnItsEdge()
        {
            var column = Bare.With(content => content with
            {
                HoleGroups = new[] { new SteelColumnHoleGroup { Place = SteelColumnPlace.Open, Diameter = 0.8125, At = 60 }, new SteelColumnHoleGroup { Place = SteelColumnPlace.Second, Diameter = 1.0625, At = 80, Across = 2, Gage = 5.5, SlotLength = 2 } },
            });
            var (front, side) = (View(column, SteelColumnViewKind.Frontal), View(column, SteelColumnViewKind.LateralRight));
            var web = Assert.Single(Of(front, SteelColumnShapeKind.Hole, false));
            Assert.Equal((true, 0.40625, 0.0, 60.0), (web.IsCircle, web.Radius, Round(web.Points[0].X), web.Points[0].Y));
            // In the left flange: from the front its two sides, through the thickness of the flange; from the right it is behind everything.
            var edges = Of(front, SteelColumnShapeKind.Hole, true).Where(line => line.Points[0].Y > 10).ToArray(); // not the ones of the base plate
            Assert.Equal(2, edges.Length);
            Assert.All(edges, line => Assert.Equal((-6.05, -5.445), (Round(line.Points.Min(point => point.X)), Round(line.Points.Max(point => point.X)))));
            Assert.Equal(new[] { 79.0, 81.0 }, edges.Select(line => Round(line.Points[0].Y)).OrderBy(y => y));
            Assert.All(Of(side, SteelColumnShapeKind.Hole), shape => Assert.True(shape.IsHidden));
            Assert.Equal(new[] { -2.75, 2.75 }, Of(side, SteelColumnShapeKind.Hole).Where(shape => shape.IsClosed && !shape.IsCircle).Select(shape => Round(shape.Points.Average(point => point.X))).OrderBy(x => x));
            var first = Bare.With(content => content with { HoleGroups = new[] { column.Content.HoleGroups[1] with { Place = SteelColumnPlace.First } } });
            Assert.Equal(2, Of(View(first, SteelColumnViewKind.LateralRight), SteelColumnShapeKind.Hole, false).Length); // in the right one they are seen
        }

        [Fact]
        public void TheBeamsAreNotOfTheColumn()
        {
            var alone = Bare.With(content => content with { Arrivals = new[] { SteelColumnTestKit.Arrival(SteelColumnFace.Right, 228, SteelColumnTestKit.Haunched) } });
            foreach (var kind in SteelColumnViews.Kinds)
            {
                var (with, without) = (View(alone, kind), View(Bare, kind));
                Assert.Equal((Round(without.Bounds.MinX), Round(without.Bounds.MaxX), Round(without.Bounds.MaxY)), (Round(with.Bounds.MinX), Round(with.Bounds.MaxX), Round(with.Bounds.MaxY)));
                foreach (var part in Enum.GetValues<SteelColumnShapeKind>().Where(part => part != SteelColumnShapeKind.Hole)) Assert.Equal(Of(without, part).Length, Of(with, part).Length);
            }

            Assert.Equal(12, Of(View(alone, SteelColumnViewKind.LateralRight), SteelColumnShapeKind.Hole, false).Length); // only its holes
            Assert.Contains(alone.Parts().Pieces, piece => piece.Kind == SteelColumnPieceKind.Beam);
        }

        [Fact]
        public void AStiffenerIsSeenFromTheFrontAndBehindTheFlangeFromTheSide()
        {
            var column = Bare.With(content => content with { Stiffeners = new[] { new SteelColumnStiffener { At = 100, Thickness = 0.5 } } });
            Assert.Equal((-5.445, 5.445, 99.75, 100.25), Box(Of(View(column, SteelColumnViewKind.Frontal), SteelColumnShapeKind.Stiffener, false).SelectMany(shape => shape.Points)));
            var side = Of(View(column, SteelColumnViewKind.LateralRight), SteelColumnShapeKind.Stiffener);
            Assert.All(side, shape => Assert.True(shape.IsHidden));
            Assert.Equal((-5.945, 5.945, 99.75, 100.25), Box(side.SelectMany(shape => shape.Points))); // 0.195 + 5 3/4
            Assert.Empty(Of(View(column, SteelColumnViewKind.Planta), SteelColumnShapeKind.Stiffener)); // the plan is of the base
        }

        // Behind a narrow column its seat is seen from its flat back: the leg the beam rests on is behind the other one.
        [Fact]
        public void TheOtherHalfOfAPieceHidesToo()
        {
            var column = SteelColumnTestKit.Bare("AISC-HSS-RECT-HSS6X6X_375").With(content => content with { Arrivals = new[] { SteelColumnTestKit.Arrival(SteelColumnFace.Left, 120, SteelColumnEditing.BeamOf("AISC-W-W12X26")) } });
            var lines = Of(View(column, SteelColumnViewKind.LateralRight), SteelColumnShapeKind.Plate, false).Where(shape => shape.Points.All(point => point.Y > 50 && point.Y < 110)).ToArray();
            Assert.NotEmpty(lines);
            var level = lines.SelectMany(shape => Enumerable.Range(0, shape.Points.Count - (shape.IsClosed ? 0 : 1)).Select(at => (One: shape.Points[at], Other: shape.Points[(at + 1) % shape.Points.Count]))).Where(side => Math.Abs(side.One.Y - side.Other.Y) < 1e-6);
            Assert.All(level, side => Assert.True(Math.Abs(side.One.Y - 101.8) < 1e-6 || Math.Abs(side.One.Y - 107.8) < 1e-6, "a line at " + side.One.Y)); // only its outline
        }

        // A plate that does not cover the whole section leaves the end of the rest seen.
        [Fact]
        public void TheEndOfTheSectionIsDrawnWhereNoPlateClosesIt()
        {
            var column = Bare.With(content => content with { Cap = new SteelColumnCap { Width = 8, Depth = 14, Thickness = 0.75, MoveX = 1 } });
            var ends = Of(View(column, SteelColumnViewKind.Frontal), SteelColumnShapeKind.Profile, false).Where(line => line.Points[0].Y == line.Points[^1].Y).Select(line => (line.Points[0].Y, Round(line.Points.Min(point => point.X)), Round(line.Points.Max(point => point.X)))).OrderBy(line => line.Item2).ToArray();
            Assert.Equal(new[] { (239.25, -6.05, -3.0), (239.25, 5.0, 6.05) }, ends);
            Assert.DoesNotContain(Of(View(column, SteelColumnViewKind.LateralRight), SteelColumnShapeKind.Profile), line => line.Points.All(point => point.Y == 239.25));
        }

        // An L is one piece: where its two halves join there is no line.
        [Fact]
        public void ASeatIsOneOutlineFromTheSide()
        {
            var column = Bare.With(content => content with { Arrivals = new[] { SteelColumnTestKit.Arrival(SteelColumnFace.Left, 120, SteelColumnEditing.BeamOf("AISC-W-W12X26")) is var one ? one with { Seat = one.Seat with { HasTopAngle = false } } : null } });
            var seat = Of(View(column, SteelColumnViewKind.Frontal), SteelColumnShapeKind.Plate, false).Where(shape => shape.Points.All(point => point.Y > 50)).ToArray();
            Assert.Equal((-10.05, -6.05, 101.8, 107.8), Box(seat.SelectMany(shape => shape.Points)));
            Assert.Equal(20, Length(seat), 3); // the outline of an L6X4: 2 × (6 + 4)
            Assert.DoesNotContain(seat.SelectMany(shape => Enumerable.Range(0, shape.Points.Count - 1).Select(at => (shape.Points[at], shape.Points[at + 1]))), side => Round(side.Item1.X) == -6.55 && Round(side.Item2.X) == -6.55 && Math.Max(side.Item1.Y, side.Item2.Y) > 107.31);
        }

        // ------------------------------------------------------------------ what is behind something is hidden

        // Every line, against the solids themselves: looked at one point at a time, without the engine that cuts them.
        [Fact]
        public void WhatIsHiddenIsWhatHasSomethingInFront()
        {
            var columns = SteelColumnTestKit.EveryStanding().Select(column => column.With(content => content with
            {
                Arrivals = new[] { SteelColumnTestKit.Arrival(SteelColumnFace.Right, 120, SteelColumnEditing.BeamOf("AISC-W-W12X26")), SteelColumnTestKit.Arrival(SteelColumnFace.Front, 160, SteelColumnEditing.BeamOf("AISC-W-W12X26"), SteelColumnArrivalKind.Bracket) },
                Gussets = new[] { new SteelColumnGusset { Place = SteelColumnPlace.FirstAndSecond, Thickness = 0.5, Along = 4, Tall = 8, Clip = 0.5 } },
                Stiffeners = column.Parts().Section.TakesStiffeners ? new[] { new SteelColumnStiffener { At = 60, Thickness = 0.5 } } : Array.Empty<SteelColumnStiffener>(),
            })).Append(Sketch).Append(SteelColumnTestKit.Receiving()).ToArray();
            var (seen, hidden) = (0, 0);
            foreach (var column in columns)
                foreach (var isFront in new[] { true, false })
                {
                    double Across(SteelPoint point) => isFront ? point.X : -point.Z;
                    double Near(SteelPoint point) => isFront ? point.Z : point.X;
                    var parts = column.Parts();
                    var faces = parts.Pieces.Where(piece => piece.Kind is not (SteelColumnPieceKind.Beam or SteelColumnPieceKind.Shim)).SelectMany(piece => SteelColumnViews.FacesOf(isFront ? SteelEye.Front : SteelEye.FromRight, piece)
                        .Select(face => (Piece: piece, Face: face, Outline: face.Corners.Select(corner => new Point2D(Across(corner), corner.Y)).ToArray()))).ToArray();
                    bool IsBehind(SteelColumnPiece own, double depth, double x, double y) => faces.Any(face => !ReferenceEquals(face.Piece, own) && Has(face.Outline, x, y) && At(face.Face, x, y, Across, Near) > depth + 1e-3);
                    var view = SteelColumnViews.Build(parts, isFront ? SteelColumnViewKind.Frontal : SteelColumnViewKind.LateralRight);
                    foreach (var shape in view.Shapes.Where(shape => !shape.IsCircle && shape.Kind is SteelColumnShapeKind.Plate or SteelColumnShapeKind.Gusset or SteelColumnShapeKind.Stiffener))
                        for (var at = 0; at < shape.Points.Count - (shape.IsClosed ? 0 : 1); at++)
                        {
                            var (one, other) = (shape.Points[at], shape.Points[(at + 1) % shape.Points.Count]);
                            var length = Distance(one, other);
                            if (length < 0.05) continue;
                            var (nx, ny) = (-(other.Y - one.Y) / length * 1e-3, (other.X - one.X) / length * 1e-3);
                            foreach (var part in new[] { 0.21, 0.52, 0.83 })
                            {
                                // The edges of the pieces of that kind that are there, each with how near it is; one is hidden with something in front of both of its sides.
                                var (x, y) = (one.X + (other.X - one.X) * part, one.Y + (other.Y - one.Y) * part);
                                var edges = faces.Where(face => KindOf(face.Piece.Kind) == shape.Kind).SelectMany(face => EdgesAt(face.Face, x, y, Across, Near).Select(depth => (face.Piece, Depth: depth))).ToArray();
                                Assert.NotEmpty(edges);
                                var isSeen = edges.Any(edge => !(IsBehind(edge.Piece, edge.Depth, x + nx, y + ny) && IsBehind(edge.Piece, edge.Depth, x - nx, y - ny)));
                                // One behind another of the same place may go further than it: there the one in front is drawn too.
                                var isDrawnSeen = !shape.IsHidden || view.Shapes.Any(own => own.Kind == shape.Kind && !own.IsHidden && !own.IsCircle && Goes(own, x, y));
                                Assert.True(isSeen == isDrawnSeen, column.Content.SectionId + " " + column.Content.Rotation + " " + view.Kind + " " + shape.Kind + " at " + x + ", " + y + (isSeen ? ": hidden, and nothing is in front" : ": seen, with something in front"));
                                if (isSeen) seen++;
                                else hidden++;
                            }
                        }
                }

            Assert.InRange(seen, 1000, 1000000);
            Assert.InRange(hidden, 500, 1000000);
        }

        private static bool Goes(SteelColumnShape shape, double x, double y) => Enumerable.Range(0, shape.Points.Count - (shape.IsClosed ? 0 : 1)).Any(at =>
        {
            var (one, other) = (shape.Points[at], shape.Points[(at + 1) % shape.Points.Count]);
            return Math.Abs(Distance(one, new Point2D(x, y)) + Distance(other, new Point2D(x, y)) - Distance(one, other)) < 1e-6;
        });

        private static SteelColumnShapeKind KindOf(SteelColumnPieceKind kind) => kind switch
        {
            SteelColumnPieceKind.Stiffener => SteelColumnShapeKind.Stiffener,
            SteelColumnPieceKind.Gusset or SteelColumnPieceKind.CapGusset or SteelColumnPieceKind.Rib or SteelColumnPieceKind.SeatStiffener => SteelColumnShapeKind.Gusset,
            SteelColumnPieceKind.BasePlate or SteelColumnPieceKind.Cap or SteelColumnPieceKind.Seat or SteelColumnPieceKind.TopAngle or SteelColumnPieceKind.Tab or SteelColumnPieceKind.Bracket or SteelColumnPieceKind.FlangePlate => SteelColumnShapeKind.Plate,
            _ => SteelColumnShapeKind.Profile,
        };

        // How near the edges of a face that go through a point of the paper are there.
        private static IEnumerable<double> EdgesAt(SteelFace face, double x, double y, Func<SteelPoint, double> across, Func<SteelPoint, double> near)
        {
            for (var at = 0; at < face.Corners.Count; at++)
            {
                var (one, other) = (face.Corners[at], face.Corners[(at + 1) % face.Corners.Count]);
                var (dx, dy) = (across(other) - across(one), other.Y - one.Y);
                var length = Math.Sqrt(dx * dx + dy * dy);
                if (length < 1e-6) continue;
                var along = ((x - across(one)) * dx + (y - one.Y) * dy) / (length * length);
                if (along > 0 && along < 1 && Math.Abs((x - across(one)) * dy - (y - one.Y) * dx) / length < 1e-5) yield return near(one) + along * (near(other) - near(one));
            }
        }

        private static bool Has(IReadOnlyList<Point2D> outline, double x, double y)
        {
            var isIn = false;
            for (var at = 0; at < outline.Count; at++)
            {
                var (one, other) = (outline[at], outline[(at + 1) % outline.Count]);
                if (one.Y > y != other.Y > y && x < (other.X - one.X) * (y - one.Y) / (other.Y - one.Y) + one.X) isIn = !isIn;
            }

            return isIn;
        }

        private static double At(SteelFace face, double x, double y, Func<SteelPoint, double> across, Func<SteelPoint, double> near)
        {
            // The plane through three corners that are not in line.
            for (var third = 2; third < face.Corners.Count; third++)
            {
                var (a, b, c) = (face.Corners[0], face.Corners[1], face.Corners[third]);
                var (ux, uy, un, vx, vy, vn) = (across(b) - across(a), b.Y - a.Y, near(b) - near(a), across(c) - across(a), c.Y - a.Y, near(c) - near(a));
                var cross = ux * vy - uy * vx;
                if (Math.Abs(cross) < 1e-9) continue;
                var (dx, dy) = (x - across(a), y - a.Y);
                return near(a) + (dx * vy - dy * vx) / cross * un + (ux * dy - uy * dx) / cross * vn;
            }

            return double.NegativeInfinity;
        }

        [Fact]
        public void EveryColumnIsDrawnWithEveryLineOnce()
        {
            foreach (var column in SteelColumnTestKit.EveryStanding().Append(Sketch).Append(SteelColumnTestKit.Receiving()))
                foreach (var kind in SteelColumnViews.Kinds)
                {
                    var view = View(column, kind);
                    Assert.NotEmpty(Of(view, SteelColumnShapeKind.Profile));
                    Assert.All(view.Shapes, shape => Assert.True(shape.IsCircle ? shape.Points.Count == 1 : shape.Points.Count >= (shape.IsClosed ? 3 : 2)));
                    Assert.All(view.Shapes.SelectMany(shape => shape.Points), point => Assert.True(double.IsFinite(point.X) && double.IsFinite(point.Y)));
                    Assert.All(view.Shapes.Where(shape => !shape.IsCircle && !shape.IsClosed), shape => Assert.True(Length(new[] { shape }) > 1e-6));
                    var keys = view.Shapes.Select(shape => shape.Kind + "|" + shape.IsClosed + "|" + Round(shape.Radius) + "|" + string.Join(" ", shape.Points.Select(point => Round(point.X) + "," + Round(point.Y)))).ToArray();
                    Assert.Equal(keys.Length, keys.Distinct().Count());
                }
        }

        [Fact]
        public void TheViewsOfOneInsertionDoNotTouch()
        {
            var placed = SteelColumnViews.Arrange(SteelColumnViews.Kinds.Reverse().Select(kind => View(Sketch, kind)));
            Assert.Equal((SteelColumnViewKind.Frontal, 0.0, 0.0), (placed[0].View.Kind, placed[0].OffsetX, placed[0].OffsetY));
            (double MinX, double MaxX, double MinY, double MaxY) Room(SteelColumnPlacedView one) => (one.OffsetX + one.View.Bounds.MinX, one.OffsetX + one.View.Bounds.MaxX, one.OffsetY + one.View.Bounds.MinY, one.OffsetY + one.View.Bounds.MaxY);
            var (front, side, plan) = (Room(placed[0]), Room(placed[1]), Room(placed[2]));
            Assert.Equal((0.0, SteelColumnViews.Room), (placed[1].OffsetY, Round(side.MinX - front.MaxX))); // at the same height
            Assert.Equal((0.0, SteelColumnViews.Room), (placed[2].OffsetX, Round(front.MinY - plan.MaxY))); // under the frontal, in line with it
            Assert.Equal((0.0, 0.0), (SteelColumnViews.Arrange(new[] { View(Sketch, SteelColumnViewKind.Planta) })[0].OffsetX, SteelColumnViews.Arrange(new[] { View(Sketch, SteelColumnViewKind.Planta) })[0].OffsetY));
            Assert.Equal(new[] { "Frontal", "Lateral derecha", "Planta" }, SteelColumnViews.Kinds.Select(SteelColumnViews.LabelOf));
        }

        // ------------------------------------------------------------------ the pictures of the page

        [Fact]
        public void ThePicturesShowEveryBeamFromItsSideAndFromWhereItComes()
        {
            foreach (var column in SteelColumnTestKit.EveryStanding())
                foreach (var face in Enum.GetValues<SteelColumnFace>())
                    foreach (var kind in new[] { SteelColumnArrivalKind.Seat, SteelColumnArrivalKind.ShearTab, SteelColumnArrivalKind.Bracket, SteelColumnArrivalKind.FlangePlates })
                    {
                        var parts = column.With(content => content with { Arrivals = new[] { SteelColumnTestKit.Arrival(face, 120, SteelColumnEditing.BeamOf("AISC-W-W12X26"), kind) } }).Parts();
                        var placed = parts.Arrivals[0];
                        var (side, front) = (SteelColumnDetails.Arrival(parts, placed, isFromBeam: false), SteelColumnDetails.Arrival(parts, placed, isFromBeam: true));
                        foreach (var detail in new[] { side, front })
                        {
                            Assert.NotEmpty(detail.Others); // the beam, dashed
                            Assert.NotEmpty(detail.Faces);
                            Assert.True(detail.GoesOnDown && detail.GoesOnUp);
                            Assert.InRange(detail.From, 1.25, Math.Min(placed.From, placed.Bottom));
                            Assert.InRange(detail.To, placed.Top, 240);
                        }

                        // What the column has for it is seen: nothing of the section is left in front.
                        var own = kind == SteelColumnArrivalKind.Bracket ? SteelColumnShapeKind.Gusset : SteelColumnShapeKind.Plate;
                        Assert.Contains(side.Shapes, shape => shape.Kind == own && !shape.IsHidden && Length(new[] { shape }) > 1);
                        var section = parts.Section;
                        Assert.Equal(section.HasTips && placed.Room.IsWeb, side.IsOpened && section.HasTips); // only a W hides its web from the side
                        if (section.IsTube) Assert.False(side.IsOpened);
                        Assert.Equal(SteelColumnDetails.IsSeenFromFront(face), face is SteelColumnFace.Right or SteelColumnFace.Left);
                        Assert.NotEmpty(SteelColumnIsometric.Arrival(parts, placed));
                    }
        }

        [Fact]
        public void ThePicturesOfThePartsShowThem()
        {
            var parts = Sketch.Parts();
            var whole = SteelColumnDetails.Whole(parts, SteelColumnViewKind.Frontal);
            Assert.Equal((1.25, 239.25, -6.05, 6.05, false, false), (whole.From, whole.To, Round(whole.Left), Round(whole.Right), whole.GoesOnDown, whole.GoesOnUp));
            Assert.True(whole.Bounds.MaxX > 18); // with its beams
            Assert.Empty(SteelColumnDetails.Whole(parts, SteelColumnViewKind.Planta).Others);
            Assert.Equal((1.25, 18.25, false, true), SteelColumnDetails.Base(parts, true) is var foot ? (foot.From, foot.To, foot.GoesOnDown, foot.GoesOnUp) : default);
            Assert.Equal(27.25, SteelColumnDetails.Base(Sketch.With(content => content with { Gussets = new[] { content.Gussets[0] with { Tall = 19 } } }).Parts(), true).To); // 7" over the tallest gusset

            var holes = SteelColumnDetails.Holes(parts, 0);
            Assert.Equal((60 - 0.40625 - 6, 63 + 0.40625 + 6), (holes.From, holes.To)); // the first time of the group, with 6" over and under it
            Assert.Equal(4, holes.Shapes.Count(shape => shape.IsCircle && !shape.IsHidden));

            // Out of the section, the end of it that is nearest to them.
            var over = SteelColumnDetails.Holes(Sketch.With(content => content with { HoleGroups = new[] { content.HoleGroups[0] with { At = 900 } } }).Parts(), 0);
            Assert.Equal((parts.ProfileEnd - 6, parts.ProfileEnd), (over.From, over.To));
            var under = SteelColumnDetails.Holes(Sketch.With(content => content with { HoleGroups = new[] { content.HoleGroups[0] with { At = -900 } } }).Parts(), 0);
            Assert.Equal((parts.ProfileStart, parts.ProfileStart + 6), (under.From, under.To));
            var cap = SteelColumnDetails.Cap(parts);
            Assert.Equal((4, 2), (cap.Shapes.Count(shape => shape.IsCircle), cap.Others.Count)); // and the beam over it, with its web
            Assert.Equal((-9.0, 9.0), (Round(cap.Bounds.MinX), Round(cap.Bounds.MaxX)));
            Assert.Equal((-9.0, 9.0), (Round(SteelColumnDetails.Cap(Sketch.With(content => content with { Cap = content.Cap with { BeamRunsDeep = true } }).Parts()).Bounds.MinY), 9.0));
            Assert.Empty(SteelColumnDetails.Cap(Sketch.With(content => content with { Cap = content.Cap with { BeamSectionId = null } }).Parts()).Others);

            var stiffeners = SteelColumnDetails.Stiffeners(parts, 0);
            Assert.Equal(2, stiffeners.Shapes.Count(shape => shape.Kind == SteelColumnShapeKind.Stiffener)); // one at each side of the web, at one height
            Assert.Equal((-5.445, 5.445, -5.945, 5.945), Box(stiffeners.Shapes.Where(shape => shape.Kind == SteelColumnShapeKind.Stiffener).SelectMany(shape => shape.Points)));
        }

        // Its faces come from the back to the front: over a point, the last one painted is the nearest one.
        [Fact]
        public void ThePicturesInThreeDimensionsArePaintedFromTheBackToTheFront()
        {
            foreach (var column in SteelColumnTestKit.EveryStanding().Append(Sketch).Append(SteelColumnTestKit.Receiving()))
            {
                var parts = column.Parts();
                foreach (var faces in new[] { SteelColumnIsometric.Base(parts), SteelColumnIsometric.Top(parts) })
                {
                    Assert.NotEmpty(faces);
                    Assert.All(faces, face => Assert.InRange(face.Shade, 0, 0.3));
                }

                // The rod of each anchor ends over its nut, and the nut over its washer.
                var order = SteelColumnIsometric.Base(parts).Select(face => face.Kind).ToArray();
                Assert.True(Array.LastIndexOf(order, SteelColumnPieceKind.Rod) > Array.IndexOf(order, SteelColumnPieceKind.Washer));
                Assert.Equal(0, Array.IndexOf(order, SteelColumnPieceKind.Grout)); // the first of all
            }

            var top = SteelColumnIsometric.Top(Sketch.Parts());
            Assert.Equal(SteelColumnPieceKind.Cap, top[^1].Kind);
            Assert.Equal(4, top.Where(face => face.Kind == SteelColumnPieceKind.Cap).Max(face => face.Holes.Count));
            Assert.Equal(12, SteelColumnIsometric.Arrival(Sketch.Parts(), Sketch.Parts().Arrivals[0]).Where(face => face.Kind == SteelColumnPieceKind.Profile).Max(face => face.Holes.Count));
            Assert.Contains(SteelColumnIsometric.Stiffeners(Sketch.Parts(), 0), face => face.Kind == SteelColumnPieceKind.Beam);
            Assert.Empty(SteelColumnIsometric.Stiffeners(Bare.Parts(), 0));
        }

        // ------------------------------------------------------------------ the BOM

        [Fact]
        public void TheBomHasTheColumnWithItsPieces()
        {
            var component = Assert.Single(SteelColumnBom.Build(Sketch, SteelColumnTestKit.Catalog).Components);
            Assert.Equal((SteelColumnBom.Column, 240.0, 1), (component.Category, component.Length, component.Quantity));
            Assert.Equal("W12X65, con placa base, 2 cartabones, tapa, 1 asiento, 1 placa de cortante y 4 atiesadores (troqueles: 12 en el alma y 12 en los patines)", component.Description);
            Assert.StartsWith("W12X65-", component.ProfileId);
            Assert.Equal(new[]
            {
                (1, SteelColumnBom.Section, "W12X65", 238.0),
                (1, SteelColumnBom.Plate, "Placa base 1 1/4\" × 22\" × 22\", 4 barrenos Ø 1 7/8\" para ancla de 1\" (2 × 2, a 2 1/2\" y 2 1/2\" de las orillas)", 0),
                (2, SteelColumnBom.Gusset, "Cartabón de la base 1/2\" × 4 1/2\" × 9\", chaflán 3/4\"", 0),
                (1, SteelColumnBom.Plate, "Tapa 3/4\" × 14\" × 14\", 4 barrenos Ø 13/16\" (2 × 2, cada 4\" a lo ancho, cada 3 1/2\" a lo fondo)", 0),
                (1, SteelColumnBom.Angle, "Ángulo de asiento L6X4X1/2, el ala larga en la columna, 2 barrenos Ø 13/16\", gramil 3 1/2\", a 2 1/2\", soldado", 8),
                (1, SteelColumnBom.Angle, "Ángulo de arriba L4X4X1/4", 4),
                (1, SteelColumnBom.Plate, "Placa de cortante 3/8\" × 4 1/2\" × 12\", 4 barrenos Ø 13/16\" cada 3\", orilla 1 1/2\", a 3\"", 0),
                (4, SteelColumnBom.Stiffener, "Atiesador 1/2\" × 5 3/4\" × 10.89\", chaflán 3/4\"", 0),
            }, component.Pieces.Select(piece => (piece.Quantity, piece.Category, piece.Description, piece.Length)));
            Assert.DoesNotContain(component.Pieces, piece => piece.Description.Contains("ancla", StringComparison.OrdinalIgnoreCase) && piece.Category != SteelColumnBom.Plate); // D-43
        }

        [Fact]
        public void TheOtherPiecesOfAColumnAreCountedToo()
        {
            string[] Pieces(Func<SteelColumnContent, SteelColumnContent> change) => SteelColumnBom.Build(Bare.With(change), SteelColumnTestKit.Catalog).Components[0].Pieces.Skip(1).Select(piece => piece.Quantity + " " + piece.Description).ToArray();
            var beam = SteelColumnEditing.BeamOf("AISC-W-W12X26");
            Assert.Equal(new[] { "1 Placa de ménsula 1/2\" × 8\" × 10\", 2 barrenos Ø 13/16\", gramil 3 1/2\", a 6\"", "2 Cartabón de ménsula 1/2\" × 9 1/2\" × 9\"" },
                Pieces(content => content with { Base = null, Arrivals = new[] { SteelColumnTestKit.Arrival(SteelColumnFace.Right, 120, beam, SteelColumnArrivalKind.Bracket) } }));
            var seat = Pieces(content => content with { Base = null, Arrivals = new[] { SteelColumnTestKit.Arrival(SteelColumnFace.Right, 120, beam) is var one ? one with { Seat = one.Seat with { IsBolted = true, StiffenerThickness = 0.375, HasTopAngle = false } } : null } });
            Assert.Equal("1 Ángulo de asiento L6X4X1/2, el ala larga en la columna, 2 barrenos Ø 13/16\", gramil 3 1/2\", a 2 1/2\", atornillado con 4", seat[0]);
            Assert.StartsWith("1 Cartabón de asiento 3/8\" × 3 1/4\" × 5 1/4\"", seat[1]); // the legs less their thickness and 1/4"
            Assert.Equal(2, seat.Length);
            Assert.EndsWith("(3 × 3, solo en la orilla, a 2 1/2\" y 2 1/2\" de las orillas), y uno de Ø 2\" para el grout", Pieces(content => content with { Base = content.Base with { AnchorsAcross = 3, AnchorsDeep = 3, GroutHole = new SteelColumnGroutHole(2, 0, 7.5) } })[0]);
            Assert.EndsWith("(1 × 2, a 2 1/2\" de la orilla)", Pieces(content => content with { Base = content.Base with { AnchorsAcross = 1, EdgeX = 9 } })[0]); // the row goes in the middle: its other edge says nothing
            Assert.Equal("1 Tapa 3/4\" × 14\" × 14\", sin barrenos", Pieces(content => content with { Base = null, Cap = Sketch.Content.Cap with { Holes = null } })[0]);
        }

        [Fact]
        public void TwoColumnsAreTheSameItemOnlyWhenTheyAreTheSamePiece()
        {
            string Id(SteelColumn column) => SteelColumnBom.Build(column, SteelColumnTestKit.Catalog).Components[0].ProfileId;
            var own = Id(Sketch);
            Assert.Equal(own, Id(Sketch with { Name = "Otra", TemplateId = "T", TemplateName = "C-9" }));
            Assert.Equal(own, Id(Sketch.With(content => content with { Cap = content.Cap with { BeamSectionId = null, BeamRunsDeep = true } }))); // only to be looked at
            Assert.Equal(own, Id(Sketch.With(content => content with { Base = content.Base with { Grout = 0 } }))); // neither is the grout of the column
            // Of the beam that arrives only its holes count: with another plate they are the same.
            Assert.Equal(own, Id(Sketch.With(content => content with { Arrivals = content.Arrivals.Select((one, at) => at == 0 ? one with { Beam = one.Beam with { Left = one.Beam.Left with { Plate = one.Beam.Left.Plate with { Thickness = 1 } } } } : one).ToArray() })));
            // The same holes asked for by another beam are the same holes, and measured from the top they are at the same place.
            Assert.Equal(own, Id(Sketch.With(content => content with { Arrivals = content.Arrivals.Select((one, at) => at == 0 ? one with { From = SteelColumnFrom.Top, At = 12, BeamTemplateName = "V-9" } : one).ToArray() })));

            foreach (var other in new Func<SteelColumnContent, SteelColumnContent>[]
                     {
                         content => content with { HoleGroups = new[] { content.HoleGroups[0] with { At = 61 } } },
                         content => content with { HoleGroups = new[] { content.HoleGroups[0] with { SlotLength = 1 } } },
                         content => content with { Rotation = 90 },
                         content => content with { Base = content.Base with { MoveX = 1 } },
                         content => content with { Base = content.Base with { HoleDiameter = 1.25 } },
                         content => content with { Gussets = new[] { content.Gussets[0] with { Clip = 0.5 } } },
                         content => content with { Arrivals = content.Arrivals.Select((one, at) => at == 0 ? one with { At = 227 } : one).ToArray() },
                         content => content with { Stiffeners = new[] { content.Stiffeners[0] with { Sides = SteelColumnStiffenerSides.Open } } },
                     }) Assert.NotEqual(own, Id(Sketch.With(other)));
        }

        // Neither the order they were described in, nor from which side of the web a hole was said, make another piece.
        [Fact]
        public void TheSameColumnDescribedInAnotherWayIsTheSameItem()
        {
            string Id(SteelColumn column) => SteelColumnBom.Build(column, SteelColumnTestKit.Catalog).Components[0].ProfileId;
            var beam = SteelColumnEditing.BeamOf("AISC-W-W12X26");
            var full = Sketch.With(content => content with
            {
                Gussets = new[] { content.Gussets[0], new SteelColumnGusset { Place = SteelColumnPlace.OpenAndBehind, Thickness = 0.375, Along = 6, Tall = 8 } },
                Arrivals = new[] { SteelColumnTestKit.Arrival(SteelColumnFace.Right, 120, beam), SteelColumnTestKit.Arrival(SteelColumnFace.Left, 150, beam) },
                Stiffeners = new[] { new SteelColumnStiffener { At = 90, Thickness = 0.5 }, new SteelColumnStiffener { At = 180, Thickness = 0.375 } },
                HoleGroups = new[] { content.HoleGroups[0], new SteelColumnHoleGroup { Place = SteelColumnPlace.First, Diameter = 0.8125, At = 20 } },
            });
            Assert.Equal(Id(full), Id(full.With(content => content with { Gussets = content.Gussets.Reverse().ToArray(), Arrivals = content.Arrivals.Reverse().ToArray(), Stiffeners = content.Stiffeners.Reverse().ToArray(), HoleGroups = content.HoleGroups.Reverse().ToArray() })));

            var plated = new SteelBeamContent { SectionId = "AISC-W-W12X26", Left = new SteelBeamEnd(SteelBeamEndKind.EndPlate, new SteelBeamPlate { Width = 6, Height = 9, Thickness = 0.5, Holes = new SteelBeamHoles(0.8125, 3, 2, 3, 3) }) };
            SteelColumn With(params SteelColumnFace[] faces) => Bare.With(content => content with { Arrivals = faces.Select(face => SteelColumnTestKit.Arrival(face, 120, plated)).ToArray() });
            Assert.Equal(Id(With(SteelColumnFace.Front)), Id(With(SteelColumnFace.Back)));
            Assert.Equal(Id(With(SteelColumnFace.Front)), Id(With(SteelColumnFace.Front, SteelColumnFace.Back)));
            Assert.NotEqual(Id(With(SteelColumnFace.Right)), Id(With(SteelColumnFace.Left))); // on a flange, each side is its own
        }

        [Fact]
        public void AHoleAskedForTwiceIsOneHole()
        {
            var group = new SteelColumnHoleGroup { Place = SteelColumnPlace.Open, Diameter = 0.8125, At = 60, Across = 2, Gage = 3 };
            Assert.Equal(" (troqueles: 2 en el alma)", SteelColumnBom.WorkOf(Bare.With(content => content with { HoleGroups = new[] { group, group with { From = SteelColumnFrom.Top, At = 180 } } }).Parts()));
            Assert.Equal(" (troqueles: 4 en las caras)", SteelColumnBom.WorkOf(SteelColumnTestKit.Bare(SteelColumnTestKit.Hss).With(content => content with { HoleGroups = new[] { group with { Place = SteelColumnPlace.OpenAndBehind } } }).Parts()));
            Assert.Equal(" (troqueles: 2 en las alas)", SteelColumnBom.WorkOf(SteelColumnTestKit.Bare(SteelColumnTestKit.L6).With(content => content with { HoleGroups = new[] { group with { Place = SteelColumnPlace.Behind } } }).Parts()));
            Assert.Equal(string.Empty, SteelColumnBom.WorkOf(Bare.Parts()));
        }

        [Fact]
        public void AColumnWithErrorsHasNoBom() => Assert.Throws<InvalidOperationException>(() => SteelColumnBom.Build(Bare with { Height = 1 }, SteelColumnTestKit.Catalog));
    }
}
