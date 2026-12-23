using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-88 (ADR-0086): the pieces of a column in their place, worked out by hand from the measures of the AISC catalog.</summary>
    public class SteelColumnPartsTests
    {
        private static StructuralSectionCatalog Catalog => SteelColumnTestKit.Catalog;

        private static SteelColumn Bare => SteelColumnTestKit.Bare();

        private static double Round(double value) => Math.Round(value, 4);

        private static SteelColumnSection SectionOf(string id, int rotation = 0, bool mirrored = false) => SteelColumnSection.Of(new SteelColumnContent { SectionId = id, Rotation = rotation, Mirrored = mirrored }, Catalog);

        // ------------------------------------------------------------------ the section as it stands

        [Fact]
        public void EachSideOfAWHasItsFlangeOrItsWeb()
        {
            var section = SectionOf(SteelColumnTestKit.W12); // d 12.1, bf 12, tw 0.39, tf 0.605
            Assert.Equal((SteelColumnPlace.First, SteelBeamSectionPart.Flange, 6.05, 12.0, 0.605), (section.Room(SteelColumnFace.Right).Place, section.Room(SteelColumnFace.Right).Part, Round(section.Room(SteelColumnFace.Right).Offset),
                Round(section.Room(SteelColumnFace.Right).Width), section.Room(SteelColumnFace.Right).Thickness));
            Assert.Equal((SteelColumnPlace.Open, SteelBeamSectionPart.Web, 0.195, 10.89, 0.39), (section.Room(SteelColumnFace.Front).Place, section.Room(SteelColumnFace.Front).Part, Round(section.Room(SteelColumnFace.Front).Offset),
                Round(section.Room(SteelColumnFace.Front).Width), section.Room(SteelColumnFace.Front).Thickness));
            Assert.Equal(new[] { "patín derecho", "patín izquierdo", "alma, al frente", "alma, atrás" }, section.Rooms.Select(room => room.Name));

            // The back of a channel is whole; inside of it there is only what its flanges leave (d 10, tf 0.436).
            var channel = SectionOf(SteelColumnTestKit.C10);
            Assert.Equal((10.0, 9.128), (Round(channel.Room(SteelColumnFace.Back).Width), Round(channel.Room(SteelColumnFace.Front).Width)));

            // Turned, the same places are at other sides.
            var turned = SectionOf(SteelColumnTestKit.W12, 90);
            Assert.Equal((12.0, 12.1), (Round(turned.Width), Round(turned.Deep)));
            Assert.Equal(new[] { "alma, a la derecha", "alma, a la izquierda", "patín del frente", "patín de atrás" }, turned.Rooms.Select(room => room.Name));
            Assert.Equal((Round(section.Depth), Round(section.FlangeWidth)), (Round(turned.Depth), Round(turned.FlangeWidth)));
        }

        // The label of each way of standing says what is seen from the top: checked against the real contour, not against the rectangles.
        [Fact]
        public void EveryPositionIsAsItsNameSays()
        {
            static IReadOnlyList<Point2D> Contour(SteelColumn column) => column.Parts().Section.Contour()[0];
            foreach (var column in SteelColumnTestKit.EveryStanding())
            {
                var section = column.Parts().Section;
                var label = SteelColumnSection.PositionsOf(section.Definition, Catalog).Single(position => position.Rotation == column.Content.Rotation && position.Mirrored == column.Content.Mirrored).Label;
                var (x, z) = (Contour(column).Average(point => point.X), Contour(column).Average(point => point.Y));
                if (section.IsChannel)
                {
                    // It opens to where it has less steel.
                    var open = label switch { "Abierto al frente" => SteelColumnFace.Front, "Abierto atrás" => SteelColumnFace.Back, "Abierto a la derecha" => SteelColumnFace.Right, _ => SteelColumnFace.Left };
                    Assert.Equal(open, section.RoomsOf(SteelColumnPlace.Open)[0].Face);
                    bool HasSteel(double atX, double atZ) => section.Boxes.Any(box => atX > box.MinX && atX < box.MaxX && atZ > box.MinZ && atZ < box.MaxZ);
                    Assert.False(open switch { SteelColumnFace.Front => HasSteel(0, section.Deep / 2 - 0.01), SteelColumnFace.Back => HasSteel(0, -section.Deep / 2 + 0.01), SteelColumnFace.Right => HasSteel(section.Width / 2 - 0.01, 0), _ => HasSteel(-section.Width / 2 + 0.01, 0) });
                }
                else if (section.IsAngle)
                {
                    // Its heel is the only corner of its box that is a corner of its contour.
                    var heel = Contour(column).Single(point => Math.Abs(Math.Abs(point.X) - section.Width / 2) < 1e-6 && Math.Abs(Math.Abs(point.Y) - section.Deep / 2) < 1e-6);
                    Assert.StartsWith("Esquina " + (heel.Y > 0 ? "al frente" : "atrás") + ", a la " + (heel.X > 0 ? "derecha" : "izquierda"), label);
                    if (Math.Abs(section.Width - section.Deep) > 0.01) Assert.EndsWith(section.Width > section.Deep ? "de lado a lado" : "de atrás al frente", label);
                }
                else if (section.IsTube) Assert.Equal(section.Definition.Dimensions is HssRectangularSectionDimensions { IsSquare: true } ? "Una sola: es cuadrado" : section.Width > section.Deep ? "Lado largo al frente" : "Lado corto al frente", label);
                else Assert.Equal(section.Room(SteelColumnFace.Right).Part == SteelBeamSectionPart.Flange ? "Patines a los lados" : "Patines al frente y atrás", label);
            }
        }

        [Fact]
        public void TheRoomsOfEverySectionAreOnItsSteel()
        {
            foreach (var column in SteelColumnTestKit.EveryStanding())
            {
                var section = column.Parts().Section;
                var contour = section.Contour().SelectMany(points => points).ToArray();
                Assert.Equal((Round(section.Width), Round(section.Deep)), (Round(contour.Max(point => point.X) - contour.Min(point => point.X)), Round(contour.Max(point => point.Y) - contour.Min(point => point.Y))));
                Assert.Equal(0, contour.Max(point => point.X) + contour.Min(point => point.X), 6); // zero is in its middle
                foreach (var room in section.Rooms)
                {
                    bool HasSteel(double outwards, double across) => room.At(outwards, across) is var at && section.Boxes.Any(box => box.Part != SteelBeamSectionPart.Bore && at.X > box.MinX && at.X < box.MaxX && at.Z > box.MinZ && at.Z < box.MaxZ);
                    foreach (var across in new[] { -0.49, 0, 0.49 }.Select(part => room.Middle + part * room.Width))
                    {
                        Assert.True(HasSteel(room.Offset - 0.01, across), section.Designation + " " + room.Name); // under its surface
                        Assert.False(HasSteel(room.Offset + 0.01, across), section.Designation + " " + room.Name); // and nothing over it
                        // Under it there is nothing but the web in the middle of a flange, and the other walls at the edges of one.
                        if (room.Part == SteelBeamSectionPart.Flange ? section.HasTips && Math.Abs(across) > 1 : room.Part == SteelBeamSectionPart.Wall && Math.Abs(across) < 1) Assert.False(HasSteel(room.Offset - room.Thickness - 0.01, across), section.Designation + " " + room.Name);
                    }
                }
            }
        }

        [Fact]
        public void TheCutLengthIsWhatThePlatesLeave()
        {
            Assert.Equal((1.25, 240.0, 238.75), (Bare.Parts().ProfileStart, Bare.Parts().ProfileEnd, Bare.Parts().CutLength));
            Assert.Equal((1.25, 239.25, 238.0), (SteelColumnTestKit.Sketch().Parts().ProfileStart, SteelColumnTestKit.Sketch().Parts().ProfileEnd, SteelColumnTestKit.Sketch().Parts().CutLength));
            Assert.Equal(240, Bare.With(content => content with { Base = null }).Parts().CutLength);
            Assert.Equal((30.0, 210.0), (Bare.Parts().HeightOf(SteelColumnFrom.Bottom, 30), Bare.Parts().HeightOf(SteelColumnFrom.Top, 30)));
        }

        // ------------------------------------------------------------------ the base

        [Fact]
        public void TheAnchorsAreSpreadBetweenTheEdges()
        {
            static (int, double, double)[] Anchors(SteelColumn column) => column.Parts().Anchors.Select(anchor => (anchor.Number, Round(anchor.X), Round(anchor.Z))).ToArray();
            Assert.Equal(new[] { (1, -8.5, -8.5), (2, -8.5, 8.5), (3, 8.5, -8.5), (4, 8.5, 8.5) }, Anchors(Bare)); // 22" less 2 1/2" at each side

            SteelColumn With(Func<SteelColumnBasePlate, SteelColumnBasePlate> change) => Bare.With(content => content with { Base = change(content.Base) });
            var nine = With(plate => plate with { AnchorsAcross = 3, AnchorsDeep = 3, OnlyAround = false, MoveX = 1, MoveZ = -2 });
            Assert.Equal(9, nine.Parts().Anchors.Count);
            Assert.Contains((5, 1.0, -2.0), Anchors(nine)); // the one of the middle, which goes with the plate
            Assert.Equal(8, With(plate => plate with { AnchorsAcross = 3, AnchorsDeep = 3 }).Parts().Anchors.Count);
            Assert.Equal(new[] { (1, 0.0, -8.5), (2, 0.0, 8.5) }, Anchors(With(plate => plate with { AnchorsAcross = 1, EdgeX = 4 }))); // one row goes in the middle, whatever its edge says
        }

        [Fact]
        public void EachAnchorHasTheHoleAndTheWasherOfItsTable()
        {
            // AISC, table 14-2, 15th edition: diameter, hole, side of the washer and its thickness. FROZEN.
            Assert.Equal(new[]
            {
                (0.75, 1.3125, 2, 0.25), (0.875, 1.5625, 2.5, 0.3125), (1, 1.875, 3, 0.375), (1.25, 2.125, 3.5, 0.5), (1.5, 2.375, 4, 0.5), (1.75, 2.875, 4.5, 0.625), (2, 3.25, 5, 0.75), (2.5, 3.75, 5.5, 0.875),
            }, SteelColumnAnchorSize.All.Select(size => (size.Diameter, size.Hole, size.Washer, size.WasherThickness)));
            Assert.Equal(1.875, Bare.Parts().AnchorHole);
            Assert.Equal(1.25, Bare.With(content => content with { Base = content.Base with { HoleDiameter = 1.25 } }).Parts().AnchorHole);

            // Over the plate, the washer, the nut and the end of the rod; under it, the grout goes past it.
            var pieces = Bare.Parts().Pieces;
            double Low(SteelColumnPieceKind kind) => pieces.Where(piece => piece.Kind == kind).Min(piece => piece.Base.Min(point => point.Y));
            Assert.Equal((-1.5, 1.25, 1.625, 2.625), (Low(SteelColumnPieceKind.Grout), Low(SteelColumnPieceKind.Washer), Low(SteelColumnPieceKind.Nut), Low(SteelColumnPieceKind.Rod)));
            Assert.Equal(11.75, pieces.Single(piece => piece.Kind == SteelColumnPieceKind.Grout).Base.Max(point => point.X));
        }

        [Fact]
        public void TheGussetsStandOnTheirSides()
        {
            SteelColumnParts With(params SteelColumnGusset[] gussets) => Bare.With(content => content with { Gussets = gussets }).Parts();
            var one = new SteelColumnGusset { Place = SteelColumnPlace.FirstAndSecond, Count = 2, Spacing = 5, Thickness = 0.5, Along = 4, Tall = 8, Clip = 0.75 };
            var feet = With(one).Gussets.Select(gusset => gusset.Foot(one)).Select(foot => (Round(foot.MinX), Round(foot.MaxX), Round(foot.MinZ), Round(foot.MaxZ))).OrderBy(foot => foot).ToArray();
            Assert.Equal(new[] { (-10.05, -6.05, -2.75, -2.25), (-10.05, -6.05, 2.25, 2.75), (6.05, 10.05, -2.75, -2.25), (6.05, 10.05, 2.25, 2.75) }, feet);

            // At the tips, one in line with each flange: (12.1 − 0.605) / 2 from the middle, from 6" out.
            var tips = one with { Place = SteelColumnPlace.FlangeTips };
            Assert.Equal(new[] { (-5.7475, -6.0), (-5.7475, 6.0), (5.7475, -6.0), (5.7475, 6.0) }, With(tips).Gussets.Select(gusset => gusset.Room.At(gusset.Room.Offset, gusset.Across)).Select(at => (Round(at.X), Round(at.Z))).OrderBy(at => at));
            var solid = With(one).Pieces.First(piece => piece.Kind == SteelColumnPieceKind.Gusset);
            Assert.Equal((1.25, 9.25, 4), (solid.Base.Min(point => point.Y), solid.Base.Max(point => point.Y), solid.Base.Count)); // on the plate, without its corner
            Assert.Empty(Bare.With(content => content with { SectionId = SteelColumnTestKit.Hss, Gussets = new[] { tips } }).Parts().Gussets); // a tube has no tips
        }

        // D-46: a column takes several groups of gussets, each with its own measures.
        [Fact]
        public void EachNewGroupOfGussetsGoesWhereThereIsNone()
        {
            var column = Bare;
            var places = new List<SteelColumnPlace>();
            for (var time = 0; time < 4; time++)
            {
                var gusset = SteelColumnEditing.NewGusset(column.Content, column.Parts().Section);
                places.Add(gusset.Place);
                column = column.With(content => content with { Gussets = content.Gussets.Append(gusset with { Thickness = 0.5 + time * 0.125 }).ToArray() });
                if (time < 3) Assert.Empty(column.Notices().Where(notice => notice.StartsWith("Cartabones")));
            }

            Assert.Equal(new[] { SteelColumnPlace.FirstAndSecond, SteelColumnPlace.OpenAndBehind, SteelColumnPlace.FlangeTips, SteelColumnPlace.FirstAndSecond }, places);
            Assert.Contains("Cartabones 4: se enciman con los del grupo 1.", column.Notices()); // there is no other place: it is said, and it can be changed
            Assert.Empty(column.Errors());
            Assert.Equal(10, column.Parts().Gussets.Count);

            // Beside one of a single face, only what is free: the first pair is not.
            var single = SteelColumnEditing.NewGusset(Bare.Content with { Gussets = new[] { new SteelColumnGusset { Place = SteelColumnPlace.Second } } }, Bare.Parts().Section);
            Assert.Equal(SteelColumnPlace.OpenAndBehind, single.Place);
        }

        [Fact]
        public void TheCapHasItsHolesInItsMiddle()
        {
            var parts = SteelColumnTestKit.Sketch().Parts();
            Assert.Equal(new[] { (1, -2.0, -1.75), (2, -2.0, 1.75), (3, 2.0, -1.75), (4, 2.0, 1.75) }, parts.CapHoles.Select(hole => (hole.Number, hole.X, hole.Z)));
            var cap = parts.Pieces.Single(piece => piece.Kind == SteelColumnPieceKind.Cap);
            Assert.Equal((239.25, 240.0), (cap.Base[0].Y, cap.Base[0].Y + cap.Along.Y));
            Assert.Equal(new[] { (1, -1.0, 1.25), (2, -1.0, 4.75) }, SteelColumnTestKit.Sketch().With(content => content with { Cap = content.Cap with { MoveX = -1, MoveZ = 3, Holes = content.Cap.Holes with { Across = 1 } } }).Parts().CapHoles.Select(hole => (hole.Number, hole.X, hole.Z)));
        }

        // ------------------------------------------------------------------ the beams that arrive

        [Fact]
        public void TheHolesOfTheColumnAreTheOnesOfThePlateOfTheBeam()
        {
            var arrival = SteelColumnTestKit.Sketch().Parts().Arrivals[0]; // at 228: 5 rows from 3", each 3 1/2", and one at 1 1/2" from the lower edge of a plate of 31"
            Assert.Equal(new[] { 198.5, 211, 214.5, 218, 221.5, 225 }, arrival.Holes.Select(hole => Round(hole.Y)).Distinct().OrderBy(y => y));
            Assert.Equal(new[] { -2.75, 2.75 }, arrival.Holes.Select(hole => Round(hole.Across)).Distinct().OrderBy(across => across));
            Assert.Equal((197.0, 228.0), (Round(arrival.From), Round(arrival.To)));
            Assert.All(arrival.Holes, hole => Assert.Equal((0.8125, 0.8125), (hole.Width, hole.Height)));
        }

        // A plate moved to the front of the beam: from which end it arrives, and at which side, says to where of the column that is.
        [Theory]
        [InlineData(SteelColumnFace.Right, false, 0, 1)] // going away to the right, its front is the one of the column
        [InlineData(SteelColumnFace.Left, true, 0, 1)]
        [InlineData(SteelColumnFace.Right, true, 0, -1)] // turned around
        [InlineData(SteelColumnFace.Left, false, 0, -1)]
        [InlineData(SteelColumnFace.Front, false, -1, 0)] // going away to the front, its front looks to the left
        [InlineData(SteelColumnFace.Back, false, 1, 0)]
        public void TheFrontOfTheBeamIsWhereItGoes(SteelColumnFace face, bool atRightEnd, int x, int z)
        {
            var plate = new SteelBeamPlate { Width = 6, Height = 10, Thickness = 0.5, Shift = SteelBeamShift.Front, ShiftOffset = 1, Holes = new SteelBeamHoles(0.8125, 2, 2, 3, 3) };
            var beam = new SteelBeamContent { SectionId = "AISC-W-W12X26", Left = new SteelBeamEnd(SteelBeamEndKind.EndPlate, plate), Right = new SteelBeamEnd(SteelBeamEndKind.EndPlate, plate) };
            var arrival = SteelColumnEditing.WithBeam(new SteelColumnArrival { Face = face, At = 120, AtRightEnd = atRightEnd }, beam, null, Catalog);
            Assert.Equal(SteelColumnArrivalKind.BeamPlate, arrival.Kind);
            var placed = Bare.With(content => content with { Arrivals = new[] { arrival } }).Parts().Arrivals[0];
            var middle = placed.Holes.Select(hole => hole.Room.At(0, hole.Across)).ToArray();
            Assert.Equal((x, z), (Round(middle.Average(at => at.X)), Round(middle.Average(at => at.Z))));
        }

        [Fact]
        public void ASeatIsUnderItsBeam()
        {
            var beam = SteelColumnEditing.BeamOf("AISC-W-W12X26"); // d 12.2, bf 6.49
            SteelColumnParts With(Func<SteelColumnSeat, SteelColumnSeat> change) => Bare.With(content => content with { Arrivals = new[] { SteelColumnTestKit.Arrival(SteelColumnFace.Right, 120, beam) is var one ? one with { Seat = change(one.Seat) } : null } }).Parts();
            var parts = With(seat => seat);
            var placed = parts.Arrivals[0];
            Assert.Equal((107.8, 101.8, 124.0), (Round(placed.Bottom), Round(placed.From), Round(placed.To))); // the long leg of an L6X4 down, and the angle over the beam
            Assert.Empty(placed.Holes); // welded
            var seat = parts.Pieces.Where(piece => piece.Kind == SteelColumnPieceKind.Seat).ToArray();
            Assert.Equal(2, seat.Length);
            Assert.Equal((6.05, 10.05, 101.8, 107.8), (Round(seat.Min(piece => piece.Base.Min(point => point.X))), Round(seat.Max(piece => piece.Base.Max(point => point.X))), Round(seat.Min(piece => piece.Base.Min(point => point.Y))),
                Round(seat.Max(piece => piece.Base.Max(point => point.Y) + Math.Max(0, piece.Along.Y)))));
            Assert.Equal(new[] { (8.55, -1.75), (8.55, 1.75) }, seat.SelectMany(piece => piece.Drills).Select(drill => (Round(drill.Middle.X), Round(drill.Middle.Z))).OrderBy(at => at)); // 2 1/2" from the column, and a gage of 3 1/2"

            Assert.Equal(97.8 + 4, Round(With(one => one with { LongLegUp = true, HasTopAngle = false }).Arrivals[0].From));
            Assert.Equal((103.8, 107.8), (Round(With(one => one with { LongLegUp = false, HasTopAngle = false }).Arrivals[0].From), Round(With(one => one with { LongLegUp = false, HasTopAngle = false }).Arrivals[0].To)));
            var bolted = With(one => one with { IsBolted = true }).Arrivals[0].Holes;
            Assert.Equal(new[] { (-2.75, 103.05), (-2.75, 105.55), (2.75, 103.05), (2.75, 105.55) }, bolted.Select(hole => (Round(hole.Across), Round(hole.Y))).OrderBy(hole => hole)); // 2 1/4" and 4 3/4" under the beam, 1 1/4" from the ends of 8"
            Assert.Single(With(one => one with { StiffenerThickness = 0.375 }).Pieces, piece => piece.Kind == SteelColumnPieceKind.SeatStiffener);
        }

        [Fact]
        public void AShearTabIsAgainstTheWebOfItsBeam()
        {
            var placed = SteelColumnTestKit.Sketch().Parts().Arrivals[2]; // a W16X31: d 15.9, tw 0.275; at 120, a plate of 12"
            Assert.Equal((0.1375, 118.05), (Round(placed.WebSide), Round(placed.TabTop)));
            Assert.Equal((106.05, 118.05), (Round(placed.From), Round(placed.To)));
            Assert.Empty(placed.Holes); // nothing goes through the column
            var tab = SteelColumnTestKit.Sketch().Parts().Pieces.Single(piece => piece.Kind == SteelColumnPieceKind.Tab);
            Assert.Equal((0.195, 4.695), (Round(tab.Base.Min(point => point.Z)), Round(tab.Base.Max(point => point.Z)))); // from the web of the column, 4 1/2" to the front
            Assert.Equal(0.375, Round(tab.Base.Max(point => point.X) - tab.Base.Min(point => point.X)));
            Assert.Equal(new[] { 107.55, 110.55, 113.55, 116.55 }, tab.Drills.Select(drill => Round(drill.Middle.Y)).OrderBy(y => y));
            Assert.All(tab.Drills, drill => Assert.Equal(3.195, Round(drill.Middle.Z)));
            var higher = SteelColumnTestKit.Sketch().With(content => content with { Arrivals = content.Arrivals.Select(one => one.Tab == null ? one : one with { Tab = one.Tab with { Top = 1 } }).ToArray() });
            Assert.Equal(119, Round(higher.Parts().Arrivals[2].TabTop));
        }

        [Fact]
        public void ABracketHoldsItsPlateOnItsRibs()
        {
            var column = Bare.With(content => content with { Arrivals = new[] { SteelColumnTestKit.Arrival(SteelColumnFace.Left, 120, SteelColumnEditing.BeamOf("AISC-W-W12X26"), SteelColumnArrivalKind.Bracket) } });
            var parts = column.Parts();
            Assert.Equal((98.3, 107.8), (Round(parts.Arrivals[0].From), Round(parts.Arrivals[0].To))); // 1/2" of plate and 9" of rib
            var plate = parts.Pieces.Single(piece => piece.Kind == SteelColumnPieceKind.Bracket);
            Assert.Equal((-16.05, -6.05), (Round(plate.Base.Min(point => point.X)), Round(plate.Base.Max(point => point.X))));
            var ribs = parts.Pieces.Where(piece => piece.Kind == SteelColumnPieceKind.Rib).ToArray();
            Assert.Equal(2, ribs.Length);
            Assert.All(ribs, rib => Assert.Equal((-15.55, 98.3, 107.3), (Round(rib.Base.Min(point => point.X)), Round(rib.Base.Min(point => point.Y)), Round(rib.Base.Max(point => point.Y)))));
            Assert.Equal(3, column.With(content => content with { Arrivals = new[] { content.Arrivals[0] with { Bracket = content.Arrivals[0].Bracket with { Ribs = 3, RibSpacing = 3 } } } }).Parts().Pieces.Count(piece => piece.Kind == SteelColumnPieceKind.Rib));
        }

        [Fact]
        public void TheConnectionAnglesOfABeamGiveItsHoles()
        {
            var section = SteelBeamSection.Of(new SteelBeamContent { SectionId = SteelBeamTestKit.W21 }, Catalog);
            var angles = SteelBeamEditing.AnglesFor(section);
            var beam = new SteelBeamContent { SectionId = SteelBeamTestKit.W21, Right = new SteelBeamEnd(SteelBeamEndKind.WebAngles, null, angles) };
            Assert.Equal(SteelColumnArrivalKind.Seat, SteelColumnEditing.KindFor(beam, false, Catalog)); // the other end has nothing
            var arrival = SteelColumnEditing.WithBeam(new SteelColumnArrival { Face = SteelColumnFace.Left, At = 150, AtRightEnd = true }, beam, null, Catalog);
            Assert.Equal(SteelColumnArrivalKind.BeamAngles, arrival.Kind);
            var placed = Bare.With(content => content with { Arrivals = new[] { arrival } }).Parts().Arrivals[0];
            Assert.Equal(2 * angles.Rows, placed.Holes.Count);
            var top = 150 - (section.Height - angles.Height) / 2;
            Assert.Equal((Round(top), Round(top - angles.Height)), (Round(placed.To), Round(placed.From)));
            Assert.Equal(Round(top - angles.FirstRow), Round(placed.Holes.Max(hole => hole.Y)));
            Assert.Equal(Round(section.WebThickness + 2 * angles.OtherGage), Round(placed.Holes.Max(hole => hole.Across) - placed.Holes.Min(hole => hole.Across)));
        }

        // ------------------------------------------------------------------ stiffeners and holes

        [Fact]
        public void TheStiffenersFollowTheFlangesOfTheirBeam()
        {
            static double[] Heights(SteelColumn column, int group = 0) => column.Parts().Stiffeners.Where(one => one.Group == group).Select(one => Round(one.Y)).Distinct().OrderByDescending(y => y).ToArray();
            var plain = Bare.With(content => content with { Arrivals = new[] { SteelColumnTestKit.Arrival(SteelColumnFace.Right, 200, SteelColumnEditing.BeamOf("AISC-W-W12X26")) }, Stiffeners = new[] { new SteelColumnStiffener { Arrival = 0, Thickness = 0.5 } } });
            Assert.Equal(new[] { 199.81, 187.99 }, Heights(plain)); // the middle of each flange: tf 0.38, d 12.2
            Assert.Equal(new[] { 209.81, 197.99 }, Heights(plain.With(content => content with { Arrivals = new[] { content.Arrivals[0] with { At = 210 } } }))); // it moves with it
            Assert.Equal(4, plain.Parts().Stiffeners.Count);

            // Under a gusset closed by a plate, the lower one goes in front of that plate, not of the flange of the beam (228 − 20.7 + 0.225).
            var sketch = Heights(SteelColumnTestKit.Sketch());
            Assert.Equal(227.775, sketch[0]);
            Assert.InRange(sketch[1], 228 - 20.7 - 6 - 0.6, 228 - 20.7 - 6);
            // The gusset of its other end says nothing here.
            var other = SteelColumnTestKit.Haunched with { Right = SteelColumnTestKit.Haunched.Left, Gussets = new[] { SteelColumnTestKit.Haunched.Gussets[0] with { Ends = SteelBeamGussetEnds.Right } } };
            Assert.Equal(207.525, Heights(SteelColumnTestKit.Sketch().With(content => content with { Arrivals = new[] { SteelColumnTestKit.Arrival(SteelColumnFace.Right, 228, other) } }))[1]); // 228 − 20.7 + 0.225
            Assert.Equal((5.75, 10.89), (SteelColumnTestKit.Sketch().Parts().StiffenerWidth, SteelColumnTestKit.Sketch().Parts().StiffenerLength)); // (12 − 0.39) / 2 to the eighth, and 12.1 − 2 × 0.605

            Assert.Equal(new[] { 60.0 }, Heights(plain.With(content => content with { Stiffeners = new[] { new SteelColumnStiffener { At = 60, Thickness = 0.5 } } })));
            Assert.Equal(new[] { 180.0 }, Heights(plain.With(content => content with { Stiffeners = new[] { new SteelColumnStiffener { From = SteelColumnFrom.Top, At = 60, Thickness = 0.5 } } })));
        }

        [Fact]
        public void AStiffenerIsAtTheSidesOfTheWebItSays()
        {
            static SteelColumnFace[] Faces(SteelColumn column) => column.Parts().Stiffeners.Select(one => one.Room.Face).OrderBy(face => face).ToArray();
            SteelColumn With(string section, SteelColumnStiffenerSides sides, int rotation = 0) => SteelColumnTestKit.Bare(section).With(content => content with { Rotation = rotation, Stiffeners = new[] { new SteelColumnStiffener { At = 60, Thickness = 0.5, Sides = sides } } });
            Assert.Equal(new[] { SteelColumnFace.Front, SteelColumnFace.Back }, Faces(With(SteelColumnTestKit.W12, SteelColumnStiffenerSides.Both)));
            Assert.Equal(new[] { SteelColumnFace.Front }, Faces(With(SteelColumnTestKit.W12, SteelColumnStiffenerSides.Open)));
            Assert.Equal(new[] { SteelColumnFace.Back }, Faces(With(SteelColumnTestKit.W12, SteelColumnStiffenerSides.Behind)));
            Assert.Equal(new[] { SteelColumnFace.Front }, Faces(With(SteelColumnTestKit.C10, SteelColumnStiffenerSides.Behind))); // a channel only has room inside of it
            Assert.Empty(Faces(With(SteelColumnTestKit.Hss, SteelColumnStiffenerSides.Both)));
        }

        [Fact]
        public void TheHolesOfAGroupGoOnAwayFromWhereTheyAreMeasured()
        {
            SteelColumnHoleGroup group = new SteelColumnHoleGroup { Place = SteelColumnPlace.Open, Diameter = 0.8125, Across = 2, Rows = 2, Gage = 3.5, Pitch = 3, At = 60, Count = 3, Every = 36 };
            (double, double)[] Holes(SteelColumnHoleGroup one) => Bare.With(content => content with { HoleGroups = new[] { one } }).Parts().GroupHoles.Select(hole => (Round(hole.Hole.Y), Round(hole.Hole.Across))).OrderBy(hole => hole).ToArray();
            Assert.Equal(new[] { 60.0, 63, 96, 99, 132, 135 }.SelectMany(y => new[] { (y, -1.75), (y, 1.75) }), Holes(group));
            Assert.Equal(new[] { 105.0, 108, 141, 144, 177, 180 }, Holes(group with { From = SteelColumnFrom.Top }).Select(hole => hole.Item1).Distinct());
            Assert.Equal(24, Holes(group with { Place = SteelColumnPlace.FirstAndSecond }).Length); // the same in both flanges

            // The web is one plate: said from any of its faces, its hole is through it once.
            var web = Bare.With(content => content with { HoleGroups = new[] { group } }).Parts().Pieces.Where(piece => piece.Kind == SteelColumnPieceKind.Profile).SelectMany(piece => piece.Drills).ToArray();
            Assert.Equal(12, web.Length);
            Assert.All(web, drill => Assert.Equal(0.39, Round(drill.Depth)));
            var slotted = Bare.With(content => content with { HoleGroups = new[] { group with { SlotLength = 2 } } }).Parts().GroupHoles[0].Hole;
            Assert.Equal((0.8125, 2.0), (slotted.Width, slotted.Height)); // standing
        }

        // ------------------------------------------------------------------ what cannot be drawn, and what is worth a look

        [Fact]
        public void AGoodColumnHasNothingToSay()
        {
            Assert.Empty(Bare.Errors());
            Assert.Empty(Bare.Notices());
            Assert.Empty(SteelColumnTestKit.Sketch().Errors());
            Assert.Equal("Viga 3: los tornillos quedan entre los patines de la columna: revisa que entre la llave, o alarga la placa para que salga de ellos.", Assert.Single(SteelColumnTestKit.Sketch().Notices()));
            Assert.All(SteelColumnTestKit.EveryStanding(), column => Assert.Empty(column.Errors()));
        }

        public static IEnumerable<object[]> Wrong()
        {
            static object[] Case(string said, Func<SteelColumn, SteelColumn> change) => new object[] { said, change };
            static Func<SteelColumn, SteelColumn> Of(Func<SteelColumnContent, SteelColumnContent> change) => column => column.With(change);
            static Func<SteelColumn, SteelColumn> Plate(Func<SteelColumnBasePlate, SteelColumnBasePlate> change) => Of(content => content with { Base = change(content.Base) });
            static Func<SteelColumn, SteelColumn> Gusset(Func<SteelColumnGusset, SteelColumnGusset> change) => Of(content => content with { Gussets = new[] { change(content.Gussets[0]) } });
            static Func<SteelColumn, SteelColumn> Cap(Func<SteelColumnCap, SteelColumnCap> change) => Of(content => content with { Cap = change(content.Cap) });
            static Func<SteelColumn, SteelColumn> Seat(Func<SteelColumnSeat, SteelColumnSeat> change) => Of(content => content with { Arrivals = content.Arrivals.Select(one => one.Seat == null ? one : one with { Seat = change(one.Seat) }).ToArray() });
            static Func<SteelColumn, SteelColumn> Tab(Func<SteelColumnTab, SteelColumnTab> change) => Of(content => content with { Arrivals = content.Arrivals.Select(one => one.Tab == null ? one : one with { Tab = change(one.Tab) }).ToArray() });
            static Func<SteelColumn, SteelColumn> Bracket(Func<SteelColumnBracket, SteelColumnBracket> change) =>
                Of(content => content with { Arrivals = content.Arrivals.Select((one, at) => at != 1 ? one : SteelColumnEditing.WithKind(one, SteelColumnArrivalKind.Bracket, Catalog) is var bracket ? bracket with { Bracket = change(bracket.Bracket) } : one).ToArray() });
            static Func<SteelColumn, SteelColumn> Stiffener(Func<SteelColumnStiffener, SteelColumnStiffener> change) => Of(content => content with { Stiffeners = new[] { change(content.Stiffeners[0]) } });
            static Func<SteelColumn, SteelColumn> Holes(Func<SteelColumnHoleGroup, SteelColumnHoleGroup> change) => Of(content => content with { HoleGroups = new[] { change(content.HoleGroups[0]) } });
            return new[]
            {
                Case("A la columna le faltan datos", Of(content => content with { SectionId = " " })),
                Case("A la columna le faltan datos", Of(content => content with { Gussets = null })),
                Case("A la columna le faltan datos", Of(content => content with { Arrivals = new[] { content.Arrivals[1] with { Seat = null } } })),
                Case("A la columna le faltan datos", Of(content => content with { Arrivals = new[] { content.Arrivals[2] with { Tab = null } } })),
                Case("A la columna le faltan datos", Of(content => content with { Arrivals = new[] { content.Arrivals[1] with { Kind = SteelColumnArrivalKind.Bracket } } })),
                Case("El perfil «AISC-W-NADA» no está en el catálogo", Of(content => content with { SectionId = "AISC-W-NADA" })),
                Case("La posición del perfil", Of(content => content with { Rotation = 45 })),
                Case("El alto va de 6 a 2400 in.", column => column with { Height = 5 }),
                Case("El alto va de 6 a 2400 in.", column => column with { Height = double.NaN }),
                Case("La placa base y la tapa no dejan alto", column => column with { Height = 6, Content = column.Content with { Base = column.Content.Base with { Thickness = 5 }, Arrivals = Array.Empty<SteelColumnArrival>(), Stiffeners = Array.Empty<SteelColumnStiffener>(), Gussets = Array.Empty<SteelColumnGusset>() } }),
                Case("Placa base: necesita sus dos medidas", Plate(plate => plate with { Width = 0 })),
                Case("Placa base: el espesor va de 0.01", Plate(plate => plate with { Thickness = 0 })),
                Case("Placa base: su lugar", Plate(plate => plate with { MoveX = 1e6 })),
                Case("Placa base: no toca la columna", Plate(plate => plate with { MoveZ = 20 })),
                Case("Placa base: su ancla no es una de las de la tabla", Plate(plate => plate with { AnchorDiameter = 1.1 })),
                Case("Placa base: el barreno no puede ser más chico que el ancla", Plate(plate => plate with { HoleDiameter = 0.9 })),
                Case("Placa base: las anclas van de 1 a 12 filas", Plate(plate => plate with { AnchorsDeep = 13 })),
                Case("Placa base: la orilla de las anclas", Plate(plate => plate with { EdgeX = -1 })),
                Case("Placa base: hay anclas en el mismo lugar o cruzadas", Plate(plate => plate with { EdgeZ = 11 })),
                Case("Placa base: el grout va de 0 a 12 in.", Plate(plate => plate with { Grout = 13 })),
                Case("Placa base: el barreno para el grout", Plate(plate => plate with { GroutHole = new SteelColumnGroutHole(0, 0, 7) })),
                Case("Tapa: necesita sus dos medidas", Cap(cap => cap with { Depth = -1 })),
                Case("Tapa: no toca la columna", Cap(cap => cap with { MoveX = 14 })),
                Case("Tapa: el diámetro de los barrenos", Cap(cap => cap with { Holes = cap.Holes with { Diameter = 0 } })),
                Case("Tapa: los barrenos van de 1 a 12 filas", Cap(cap => cap with { Holes = cap.Holes with { Across = 0 } })),
                Case("Tapa: la separación de los barrenos", Cap(cap => cap with { Holes = cap.Holes with { SpacingX = -1 } })),
                Case("Tapa: hay barrenos en el mismo lugar", Cap(cap => cap with { Holes = cap.Holes with { SpacingZ = 0 } })),
                Case("Cartabones 1: el espesor", Gusset(gusset => gusset with { Thickness = 0 })),
                Case("Cartabones 1: van de 1 a 50 en cada cara", Gusset(gusset => gusset with { Count = 101 })),
                Case("Cartabones 1: sus dos lados", Gusset(gusset => gusset with { Along = 0 })),
                Case("Cartabones 1: se enciman", Gusset(gusset => gusset with { Count = 2, Spacing = 0.5 })),
                Case("Cartabones 1: su chaflán no se puede dibujar", Gusset(gusset => gusset with { Clip = -1 })),
                Case("Cartabones 1: su chaflán no cabe en la placa: va hasta 4\"", Gusset(gusset => gusset with { Clip = 4.2 })), // 0.9 of 4 1/2"
                Case("Cartabones 1: son más altos que la columna", Gusset(gusset => gusset with { Tall = 239 })),
                Case("Cartabones 1: este perfil no tiene patines a los dos lados", Of(content => content with { SectionId = SteelColumnTestKit.C10, Stiffeners = Array.Empty<SteelColumnStiffener>(), Gussets = new[] { content.Gussets[0] with { Place = SteelColumnPlace.FlangeTips } } })),
                Case("Viga 1: su altura", Of(content => content with { Arrivals = new[] { content.Arrivals[0] with { At = -1 } } })),
                Case("Viga 1: el perfil «AISC-W-NADA» no está en el catálogo", Of(content => content with { Arrivals = new[] { content.Arrivals[1] with { Beam = SteelColumnEditing.BeamOf("AISC-W-NADA") } } })),
                Case("Viga 1: ese extremo de la viga no lleva placa de extremo", Of(content => content with { Arrivals = new[] { content.Arrivals[0] with { AtRightEnd = true } } })),
                Case("Viga 1: ese extremo de la viga no lleva ángulos de conexión", Of(content => content with { Arrivals = new[] { content.Arrivals[0] with { Kind = SteelColumnArrivalKind.BeamAngles } } })),
                Case("Viga 2: queda fuera de la columna, que va de 1 1/4\" a 239 1/4\"", Of(content => content with { Arrivals = content.Arrivals.Select((one, at) => at == 1 ? one with { At = 300 } : one).ToArray() })),
                Case("Viga 2: el ángulo «nada» no está en el catálogo", Seat(seat => seat with { SectionId = "nada" })),
                Case("Viga 2: el ángulo «" + SteelColumnTestKit.W12 + "» no está en el catálogo", Seat(seat => seat with { SectionId = SteelColumnTestKit.W12 })),
                Case("Viga 2: el largo del asiento", Seat(seat => seat with { Length = 1 })),
                Case("Viga 2: el asiento es muy corto para atornillarlo", Seat(seat => seat with { Length = 3, IsBolted = true })),
                Case("Viga 2: el espesor", Seat(seat => seat with { StiffenerThickness = 0 })),
                Case("Viga 2: el diámetro de los barrenos", Seat(seat => seat with { HoleDiameter = 13 })),
                Case("Viga 2: el lugar de los barrenos de la viga", Seat(seat => seat with { Gage = 0 })),
                Case("Viga 3: la placa necesita sus dos medidas", Tab(tab => tab with { Height = 0 })),
                Case("Viga 3: el espesor", Tab(tab => tab with { Thickness = 0 })),
                Case("Viga 3: el diámetro", Tab(tab => tab with { HoleDiameter = 0 })),
                Case("Viga 3: los barrenos van de 1 a 50 filas", Tab(tab => tab with { Rows = 0 })),
                Case("Viga 3: el lugar de la placa o de sus barrenos", Tab(tab => tab with { Top = -1 })),
                Case("Viga 3: hay barrenos en el mismo lugar", Tab(tab => tab with { Pitch = 0 })),
                Case("Viga 2: la ménsula necesita su ancho", Bracket(bracket => bracket with { Reach = 0 })),
                Case("Viga 2: el espesor", Bracket(bracket => bracket with { RibThickness = 0 })),
                Case("Viga 2: los cartabones de la ménsula van de 1 a 12", Bracket(bracket => bracket with { Ribs = 0 })),
                Case("Viga 2: los cartabones de la ménsula se enciman", Bracket(bracket => bracket with { RibSpacing = 0.5 })),
                Case("Viga 2: el lugar de los barrenos de la viga", Bracket(bracket => bracket with { FromColumn = 0 })),
                Case("Atiesadores 1: la viga que siguen ya no está", Stiffener(one => one with { Arrival = 3 })),
                Case("Atiesadores 1: el espesor", Stiffener(one => one with { Thickness = 0 })),
                Case("Atiesadores 1: su altura", Stiffener(one => one with { At = -1 })),
                Case("Atiesadores 1: su chaflán no se puede dibujar", Stiffener(one => one with { Clip = -1 })),
                Case("Atiesadores 1: su chaflán no cabe en la placa", Stiffener(one => one with { Clip = 5 })), // 0.9 of half of 10.89"
                Case("Atiesadores 1: alguno queda fuera del perfil", Stiffener(one => one with { Arrival = null, At = 239.1 })),
                Case("Un HSS no lleva atiesadores", Of(content => content with { SectionId = SteelColumnTestKit.Hss, HoleGroups = Array.Empty<SteelColumnHoleGroup>() })),
                Case("Troqueles 1: su diámetro", Holes(one => one with { Diameter = 0 })),
                Case("Troqueles 1: el largo de un troquel ovalado", Holes(one => one with { SlotLength = 0.5 })),
                Case("Troqueles 1: sus filas", Holes(one => one with { Rows = 0 })),
                Case("Troqueles 1: son más de 1000 troqueles", Holes(one => one with { Count = 251 })),
                Case("Troqueles 1: su separación", Holes(one => one with { Gage = -1 })),
                Case("Troqueles 1: hay troqueles en el mismo lugar", Holes(one => one with { Every = 0 })),
                Case("Troqueles 1: su lugar", Holes(one => one with { At = -1 })),
                Case("Troqueles 1: este perfil no tiene esa parte", Holes(one => one with { Place = SteelColumnPlace.Behind })), // the web is said once
            };
        }

        [Fact]
        public void WhatCannotBeMadeIsAnError()
        {
            var missed = new List<string>();
            foreach (var one in Wrong())
            {
                var (said, change) = ((string)one[0], (Func<SteelColumn, SteelColumn>)one[1]);
                var errors = change(SteelColumnTestKit.Sketch()).Errors();
                if (!errors.Any(error => error.StartsWith(said, StringComparison.Ordinal))) missed.Add("«" + said + "» → " + string.Join(" | ", errors));
            }

            Assert.True(missed.Count == 0, string.Join("\n", missed));
        }

        public static IEnumerable<object[]> WorthALook()
        {
            static object[] Case(string said, Func<SteelColumn, SteelColumn> change) => new object[] { said, change };
            static Func<SteelColumn, SteelColumn> Of(Func<SteelColumnContent, SteelColumnContent> change) => column => column.With(change);
            static Func<SteelColumn, SteelColumn> Plate(Func<SteelColumnBasePlate, SteelColumnBasePlate> change) => Of(content => content with { Base = change(content.Base) });
            static Func<SteelColumn, SteelColumn> Gusset(Func<SteelColumnGusset, SteelColumnGusset> change) => Of(content => content with { Gussets = new[] { change(content.Gussets[0]) } });
            static Func<SteelColumn, SteelColumn> Cap(Func<SteelColumnCap, SteelColumnCap> change) => Of(content => content with { Cap = change(content.Cap) });
            static Func<SteelColumn, SteelColumn> Arrival(int index, Func<SteelColumnArrival, SteelColumnArrival> change) => Of(content => content with { Arrivals = content.Arrivals.Select((one, at) => at == index ? change(one) : one).ToArray() });
            static Func<SteelColumn, SteelColumn> Seat(Func<SteelColumnSeat, SteelColumnSeat> change) => Arrival(1, one => one with { Seat = change(one.Seat) });
            static Func<SteelColumn, SteelColumn> Tab(Func<SteelColumnTab, SteelColumnTab> change) => Arrival(2, one => one with { Tab = change(one.Tab) });
            static Func<SteelColumn, SteelColumn> Bracket(Func<SteelColumnBracket, SteelColumnBracket> change) => Arrival(1, one => SteelColumnEditing.WithKind(one, SteelColumnArrivalKind.Bracket, Catalog) is var bracket ? bracket with { Bracket = change(bracket.Bracket) } : one);
            static Func<SteelColumn, SteelColumn> Holes(Func<SteelColumnHoleGroup, SteelColumnHoleGroup> change) => Of(content => content with { HoleGroups = new[] { change(content.HoleGroups[0]) } });
            static Func<SteelColumn, SteelColumn> Stiffeners(params SteelColumnStiffener[] all) => Of(content => content with { Stiffeners = all });
            var stiffener = new SteelColumnStiffener { Thickness = 0.5, Clip = 0.75 };
            return new[]
            {
                Case("Placa base: el perfil se sale de la placa.", Plate(plate => plate with { Depth = 11 })),
                Case("Placa base: lleva 2 anclas: OSHA pide cuatro", Plate(plate => plate with { AnchorsAcross = 1 })),
                Case("Placa base: las anclas 1 a 4 quedan fuera de la placa.", Plate(plate => plate with { EdgeX = 0.5 })),
                Case("Placa base: las anclas 1 a 4 quedan tan a la orilla que su rondana, de 3\", se sale", Plate(plate => plate with { EdgeX = 1.25 })),
                Case("Placa base: las anclas 1 a 4 chocan con el perfil", Plate(plate => plate with { EdgeX = 6, EdgeZ = 6 })),
                Case("Placa base: las anclas 1 a 4 quedan dentro del tubo", column => SteelColumnTestKit.Bare(SteelColumnTestKit.Hss).With(content => content with { Base = content.Base with { EdgeX = 8, EdgeZ = 8, AnchorDiameter = 0.75 } })),
                Case("Placa base: las anclas 2 y 5 chocan con un cartabón", Plate(plate => plate with { AnchorsDeep = 3 })),
                Case("Placa base: las rondanas de las anclas se enciman", Plate(plate => plate with { AnchorsDeep = 8 })),
                Case("Placa base: el barreno para el grout cae sobre el perfil.", Plate(plate => plate with { GroutHole = new SteelColumnGroutHole(2, 0, 1) })),
                Case("Placa base: el barreno para el grout queda fuera de la placa.", Plate(plate => plate with { GroutHole = new SteelColumnGroutHole(2, 0, 10.5) })),
                Case("Placa base: el barreno para el grout queda junto a un ancla.", Plate(plate => plate with { GroutHole = new SteelColumnGroutHole(2, 8.5, 6.5) })),
                Case("Cartabones 1: sin placa base", Of(content => content with { Base = null })),
                Case("Cartabones 1: se salen 1.05\" de la placa base.", Gusset(gusset => gusset with { Along = 6 })), // 6.05 + 6 − 11
                Case("Cartabones 1: estorban a la rondana de un ancla.", Plate(plate => plate with { AnchorsDeep = 3 })),
                Case("Cartabones 1: no caben a lo ancho: ahí hay 12\".", Gusset(gusset => gusset with { Count = 2, Spacing = 13 })),
                Case("Cartabones 1: llegan a la altura de lo que recibe a una viga", Gusset(gusset => gusset with { Tall = 105 })),
                Case("Cartabones 2: se enciman con los del grupo 1.", Of(content => content with { Gussets = new[] { content.Gussets[0], content.Gussets[0] } })),
                Case("Tapa: el perfil se sale de la placa.", Cap(cap => cap with { Width = 12 })),
                Case("Tapa: los barrenos 1 a 4 quedan fuera de la placa.", Cap(cap => cap with { Holes = cap.Holes with { SpacingX = 13.5 } })),
                Case("Tapa: los barrenos 1 a 4 quedan a menos de 1 1/2 diámetros de la orilla.", Cap(cap => cap with { Holes = cap.Holes with { SpacingX = 12 } })),
                Case("Tapa: los barrenos 1 a 4 chocan con el perfil", Cap(cap => cap with { Holes = cap.Holes with { SpacingX = 11 } })),
                Case("Tapa: los barrenos 1 a 4 quedan dentro del tubo", column => SteelColumnTestKit.Bare(SteelColumnTestKit.Hss).With(content => content with { Cap = SteelColumnEditing.CapFor(null) with { Holes = new SteelColumnCapHoles(0.8125, 2, 2, 3, 3) } })),
                Case("Tapa: los barrenos se enciman", Cap(cap => cap with { Holes = cap.Holes with { SpacingX = 0.5 } })),
                Case("Tapa: los barrenos 1 a 4 quedan bajo el alma de la viga de encima.", Cap(cap => cap with { Holes = cap.Holes with { SpacingZ = 1 } })),
                Case("Tapa: los barrenos 1 a 4 quedan fuera de la viga de encima: solo si la viga trae su placa de apoyo.", Cap(cap => cap with { Holes = cap.Holes with { SpacingZ = 5 } })), // bf 5.53
                Case("Viga 1: queda 2\" más arriba que la punta de la columna.", column => Stiffeners()(Arrival(0, one => one with { At = 242 })(column))),
                Case("Viga 2: el ángulo de arriba no cabe", Arrival(1, one => one with { At = 237 })),
                Case("Viga 1: lo que la recibe pasa de donde termina el perfil.", column => Stiffeners()(Arrival(0, one => one with { At = 239.5 })(column))),
                Case("Viga 1: choca con la base de la columna.", Arrival(0, one => one with { At = 32 })),
                Case("Viga 1: la viga trae placa en ese extremo y la columna no lleva sus barrenos.", Arrival(0, one => SteelColumnEditing.WithKind(one, SteelColumnArrivalKind.ShearTab, Catalog))),
                Case("Viga 1: la viga trae ángulos en ese extremo y la columna no lleva sus barrenos.", Arrival(0, one => SteelColumnEditing.WithKind(one with { Beam = one.Beam with
                {
                    Left = new SteelBeamEnd(SteelBeamEndKind.WebAngles, null, SteelBeamEditing.AnglesFor(SteelBeamSection.Of(one.Beam, Catalog))), Gussets = Array.Empty<SteelBeamGusset>(),
                } }, SteelColumnArrivalKind.Bracket, Catalog))),
                Case("Viga 1: 12 barrenos se salen de donde van: ahí hay 5.47\" de ancho.", column => column.With(content => SteelColumnEditing.WithSection(content, "AISC-W-W6X9", Catalog) with { Rotation = 90, Cap = null, Stiffeners = Array.Empty<SteelColumnStiffener>(), HoleGroups = Array.Empty<SteelColumnHoleGroup>() })),
                Case("Viga 1: 12 barrenos quedan a menos de 1 1/2 diámetros de la orilla.", Arrival(0, one => one with { Beam = one.Beam with { Left = one.Beam.Left with { Plate = one.Beam.Left.Plate with { Width = 12, Holes = one.Beam.Left.Plate.Holes with { Gage = 10.5 } } } } })),
                Case("Viga 1: 12 barrenos quedan junto a un patín de la columna", Arrival(0, one => one with { Face = SteelColumnFace.Back, Beam = one.Beam with { Left = one.Beam.Left with { Plate = one.Beam.Left.Plate with { Width = 10, Holes = one.Beam.Left.Plate.Holes with { Gage = 9.5 } } } } })),
                Case("Viga 1: 12 barrenos quedan junto al alma de la columna", Arrival(0, one => one with { Beam = one.Beam with { Left = one.Beam.Left with { Plate = one.Beam.Left.Plate with { Holes = one.Beam.Left.Plate.Holes with { Gage = 1.5 } } } } })),
                Case("Viga 1: en un tubo no hay por dónde apretar la tuerca", Of(content => content with { SectionId = SteelColumnTestKit.Hss, Cap = null, Stiffeners = Array.Empty<SteelColumnStiffener>() })),
                Case("Viga 1: la placa de la viga sobresale: mide 13\" y ahí hay 12\".", Arrival(0, one => one with { Beam = one.Beam with { Left = one.Beam.Left with { Plate = one.Beam.Left.Plate with { Width = 13 } } } })),
                Case("Viga 1: la placa de la viga mide 11\" y entre los patines hay 10.89\": no cabe.", Arrival(0, one => one with { Face = SteelColumnFace.Back, Beam = one.Beam with { Left = one.Beam.Left with { Plate = one.Beam.Left.Plate with { Width = 11 } } } })),
                Case("Viga 3: la viga mide 12\" de ancho y entre los patines hay 10.89\": hay que despatinarla.", Arrival(2, one => one with { Beam = SteelColumnEditing.BeamOf(SteelColumnTestKit.W12) })),
                Case("Viga 2: el asiento sobresale: mide 13\" y ahí hay 12\".", Seat(seat => seat with { Length = 13 })),
                Case("Viga 2: la viga es más ancha que el asiento.", Seat(seat => seat with { Length = 6 })),
                Case("Viga 2: los barrenos del asiento quedan a menos de 1 1/2 diámetros de su orilla.", Seat(seat => seat with { FromColumn = 3 })),
                Case("Viga 2: los barrenos del asiento quedan junto al lomo", Seat(seat => seat with { FromColumn = 1 })),
                Case("Viga 2: los barrenos del asiento quedan fuera del patín de la viga.", Seat(seat => seat with { Gage = 6 })),
                Case("Viga 2: los barrenos del asiento quedan bajo el alma de la viga.", Seat(seat => seat with { Gage = 1 })),
                Case("Viga 2: los barrenos del asiento quedan junto a su cartabón", Seat(seat => seat with { StiffenerThickness = 2.5 })),
                Case("Viga 3: la placa no cabe entre los patines de la viga.", Tab(tab => tab with { Height = 15 })),
                Case("Viga 3: las filas de barrenos no caben en la placa.", Tab(tab => tab with { Pitch = 4 })),
                Case("Viga 3: hay barrenos a menos de 1 1/2 diámetros de la punta de la placa.", Tab(tab => tab with { FirstRow = 1 })),
                Case("Viga 3: los barrenos quedan a menos de 1 1/2 diámetros de la orilla de la placa.", Tab(tab => tab with { FromColumn = 3.5 })),
                Case("Viga 3: los barrenos se enciman", Tab(tab => tab with { Pitch = 0.5 })),
                Case("Viga 3: los tornillos quedan a más de 3 1/2\" de la columna", Tab(tab => tab with { FromColumn = 8, Width = 10 })),
                Case("Viga 3: con ese tornillo, más de 7/16\" de espesor no deja girar a la viga", Tab(tab => tab with { Thickness = 0.5 })), // 3/8 + 1/16
                Case("Viga 2: la ménsula sobresale: mide 13\" y ahí hay 12\".", Bracket(bracket => bracket with { Width = 13 })),
                Case("Viga 2: los cartabones no caben a lo ancho de la ménsula.", Bracket(bracket => bracket with { RibSpacing = 8 })),
                Case("Viga 2: los barrenos quedan a menos de 1 1/2 diámetros de la orilla de la ménsula.", Bracket(bracket => bracket with { FromColumn = 9 })),
                Case("Viga 2: el gramil es muy ancho para la ménsula.", Bracket(bracket => bracket with { Gage = 6 })),
                Case("Viga 2: los barrenos quedan junto a un cartabón", Bracket(bracket => bracket with { RibSpacing = 4 })),
                Case("Viga 2: los barrenos de la ménsula quedan bajo el alma de la viga.", Bracket(bracket => bracket with { Gage = 1 })),
                Case("Viga 1: se encima con la viga 2.", Arrival(1, one => one with { Face = SteelColumnFace.Right, At = 215 })),
                Case("Viga 3: un atiesador de la columna queda a la altura de esta viga", Stiffeners(stiffener with { At = 112 })),
                Case("Atiesadores 1: chocan con lo que recibe a la viga 3.", Stiffeners(stiffener with { At = 112 })),
                Case("Atiesadores 1: hay troqueles del alma junto a ellos", Stiffeners(stiffener with { At = 60.5 })),
                Case("Atiesadores 2: se enciman con los del grupo 1.", Stiffeners(stiffener with { At = 200 }, stiffener with { At = 200.25 })),
                Case("Troqueles 1: 12 troqueles no caben entre los patines.", Holes(one => one with { Gage = 11 })),
                Case("Troqueles 1: 12 troqueles quedan junto a un patín", Holes(one => one with { Gage = 9.5 })),
                Case("Troqueles 1: 24 troqueles se salen de la orilla.", Holes(one => one with { Place = SteelColumnPlace.FirstAndSecond, Gage = 12 })),
                Case("Troqueles 1: 24 troqueles quedan a menos de 1 1/2 diámetros de la orilla.", Holes(one => one with { Place = SteelColumnPlace.FirstAndSecond, Gage = 10.5 })),
                Case("Troqueles 1: 24 troqueles quedan junto al alma", Holes(one => one with { Place = SteelColumnPlace.FirstAndSecond, Gage = 1.25 })),
                Case("Troqueles 1: 2 troqueles quedan fuera del alto del perfil.", Holes(one => one with { At = 1, Rows = 1, Count = 1 })),
                Case("Troqueles 1: 2 troqueles quedan junto a un atiesador", Holes(one => one with { At = 227, Rows = 1, Count = 1 })),
                Case("Troqueles 1: 4 troqueles quedan donde llega una viga.", Holes(one => one with { At = 110, Count = 1 })),
                Case("Troqueles 1: 2 troqueles quedan junto a un cartabón de la base.", Holes(one => one with { Place = SteelColumnPlace.First, At = 5, Rows = 1, Count = 1, Gage = 1 })),
                Case("Troqueles 1: se enciman: sepáralos más.", Holes(one => one with { Pitch = 0.5 })),
                Case("Troqueles 1: se enciman: sepáralos más.", Holes(one => one with { SlotLength = 2, Pitch = 1.9 })), // standing, their round ends meet
                Case("Troqueles 1: se enciman con los del grupo 2.", Of(content => content with { HoleGroups = new[] { content.HoleGroups[0], content.HoleGroups[0] with { Count = 1, At = 60.25 } } })),
                Case("Troqueles 1: en un tubo solo se aprietan con tornillo ciego", Of(content => content with { SectionId = SteelColumnTestKit.Hss, Stiffeners = Array.Empty<SteelColumnStiffener>(), Cap = null })),
            };
        }

        [Fact]
        public void WhatIsWorthALookIsSaidAndStillDrawn()
        {
            var clean = SteelColumnTestKit.Sketch().Notices();
            var missed = new List<string>();
            foreach (var one in WorthALook())
            {
                var (said, change) = ((string)one[0], (Func<SteelColumn, SteelColumn>)one[1]);
                Assert.DoesNotContain(clean, notice => notice.StartsWith(said, StringComparison.Ordinal));
                var column = change(SteelColumnTestKit.Sketch());
                if (column.Errors().Count > 0) missed.Add("«" + said + "» has errors: " + string.Join(" | ", column.Errors()));
                else if (!column.Notices().Any(notice => notice.StartsWith(said, StringComparison.Ordinal))) missed.Add("«" + said + "» → " + string.Join(" | ", column.Notices().Except(clean)));
            }

            Assert.True(missed.Count == 0, string.Join("\n", missed));
        }

        // ------------------------------------------------------------------ what goes in the way of what

        private static string[] Of(SteelColumn column, string start = "Viga 1: ")
        {
            Assert.Empty(column.Errors());
            return column.Notices().Where(notice => notice.StartsWith(start, StringComparison.Ordinal)).Select(notice => notice.Substring(start.Length)).ToArray();
        }

        private static SteelColumn With(string section, params SteelColumnArrival[] arrivals) => SteelColumnTestKit.Bare(section).With(content => content with { Arrivals = arrivals });

        private static SteelBeamContent Plated(string section, double width, double gage, double shift = 0, int rows = 3) => new SteelBeamContent
        {
            SectionId = section,
            Left = new SteelBeamEnd(SteelBeamEndKind.EndPlate, new SteelBeamPlate { Width = width, Height = 3 * rows, Thickness = 0.5, Shift = shift == 0 ? SteelBeamShift.Centered : SteelBeamShift.Front, ShiftOffset = shift, Holes = new SteelBeamHoles(0.8125, rows, 2, 3, gage) }),
        };

        // In an angle the other leg is in the way of the nut, and of what goes inside of its corner.
        [Fact]
        public void TheOtherLegOfAnAngleIsInTheWay()
        {
            const string Thick = "AISC-L-L6X6X1";
            var close = Of(With(Thick, SteelColumnTestKit.Arrival(SteelColumnFace.Back, 120, Plated("AISC-W-W12X26", 6, 3.5))));
            Assert.Contains("3 barrenos quedan junto a la otra ala de la columna: no entra la tuerca.", close); // 1 1/4" from the heel, and the leg takes 1"
            Assert.DoesNotContain(Of(With(SteelColumnTestKit.L6, SteelColumnTestKit.Arrival(SteelColumnFace.Back, 120, Plated("AISC-W-W12X26", 6, 3)))), notice => notice.Contains("otra ala")); // 1 1/2" from a heel of 1/2"
            Assert.Contains(Of(SteelColumnTestKit.Bare(Thick).With(content => content with { HoleGroups = new[] { new SteelColumnHoleGroup { Place = SteelColumnPlace.Behind, Diameter = 0.8125, Across = 2, Gage = 3.5, At = 60 } } }), "Troqueles 1: "),
                notice => notice.Contains("junto a la otra ala: falta 1/4\" para la tuerca"));

            // The corner of an L6X4X1/2 is at the back, at the left: from the front, 5 1/2" inside of it.
            var inside = Of(With(SteelColumnTestKit.L6, SteelColumnTestKit.Arrival(SteelColumnFace.Front, 120, SteelColumnEditing.BeamOf("AISC-W-W12X26"))));
            Assert.Contains("el asiento mide 8\" y dentro de la esquina hay 5 1/2\": choca con la otra ala.", inside);
            Assert.Contains("la viga mide 6.49\" de ancho y dentro de la esquina hay 5 1/2\": choca con la otra ala.", inside);

            // Moved to its free edge a plate only goes past it; a beam that starts out of the corner hits nothing.
            const string Equal = "AISC-L-L6X6X1_2"; // 5 1/2" inside, from −2.5 to 3
            Assert.Contains(Of(With(Equal, SteelColumnTestKit.Arrival(SteelColumnFace.Front, 120, Plated("AISC-W-W12X26", 4, 1.5, -1.5)))), notice => notice.EndsWith("del centro y ahí hay 2 3/4\": sobresale."));
            Assert.Contains(Of(With(Equal, SteelColumnTestKit.Arrival(SteelColumnFace.Front, 120, Plated("AISC-W-W12X26", 4, 1.5, 1.5)))), notice => notice.EndsWith("del centro y ahí hay 2 3/4\": choca con la otra ala."));
            var far = SteelColumnTestKit.Arrival(SteelColumnFace.Front, 120, SteelColumnEditing.BeamOf("AISC-W-W12X26"), SteelColumnArrivalKind.ShearTab);
            Assert.DoesNotContain(Of(With(SteelColumnTestKit.L6, far with { Tab = far.Tab with { FromColumn = 7, Width = 9 } })), notice => notice.Contains("otra ala"));

            // What the page offers never goes in it.
            foreach (var id in StructuralSectionSearch.Choices(Catalog, new[] { StructuralSectionFamily.Angle }).Select(choice => choice.Id.Value))
                foreach (var place in SectionOf(id).HolePlaces())
                {
                    var column = SteelColumnTestKit.Bare(id).With(content => content with { HoleGroups = new[] { SteelColumnEditing.NewHoleGroup(SectionOf(id)) with { Place = place.Place, Gage = SteelColumnEditing.GageFor(SectionOf(id), place.Place) } } });
                    if (SectionOf(id).RoomsOf(place.Place)[0].Width >= 4.5) Assert.DoesNotContain(column.Notices(), notice => notice.Contains("otra ala"));
                }
        }

        [Fact]
        public void AStiffenerByTheHolesOfABeamIsSaidInBoth()
        {
            foreach (var face in new[] { SteelColumnFace.Right, SteelColumnFace.Front })
            {
                var column = With(SteelColumnTestKit.W12, SteelColumnTestKit.Arrival(face, 120, Plated("AISC-W-W12X26", 6, 3))); // d 12.2, a plate of 9" in the middle: rows at 116.9, 113.9 and 110.9
                Assert.Empty(Of(column));
                var stiffened = column.With(content => content with { Stiffeners = new[] { new SteelColumnStiffener { At = 113.9, Thickness = 0.5, Sides = SteelColumnStiffenerSides.Behind } } });
                Assert.Contains(face == SteelColumnFace.Right ? "1 barreno queda junto a un atiesador de la columna: no entra la tuerca." : "2 barrenos quedan junto a un atiesador de la columna: no entra la tuerca.", Of(stiffened)); // behind a flange, only at its side of the web
                Assert.Contains("quedan junto a los barrenos de la viga 1: no entra la tuerca.", Of(stiffened, "Atiesadores 1: "));
                Assert.Empty(Of(column.With(content => content with { Stiffeners = new[] { new SteelColumnStiffener { At = 100, Thickness = 0.5, Sides = SteelColumnStiffenerSides.Behind } } }), "Atiesadores 1: "));
            }
        }

        // Behind the back of a channel its nuts are between its flanges, and a stiffener inside of it is behind the whole of each flange.
        [Fact]
        public void AChannelHasItsNutsInsideOfIt()
        {
            var back = Of(With(SteelColumnTestKit.C10, SteelColumnTestKit.Arrival(SteelColumnFace.Back, 120, Plated("AISC-W-W12X26", 10, 8.4)))); // 9.13" between its flanges, and 10" of back
            Assert.Contains("6 barrenos se salen de donde van: ahí hay 9.128\" de ancho.", back);
            foreach (var place in SectionOf(SteelColumnTestKit.C10).HolePlaces().Where(place => SectionOf(SteelColumnTestKit.C10).RoomsOf(place.Place)[0].Part == SteelBeamSectionPart.Flange))
            {
                var column = SteelColumnTestKit.Bare(SteelColumnTestKit.C10).With(content => content with
                {
                    HoleGroups = new[] { new SteelColumnHoleGroup { Place = place.Place, Diameter = 0.4375, Across = 2, Gage = 1, At = 60 } },
                    Stiffeners = new[] { new SteelColumnStiffener { At = 60, Thickness = 0.5 } },
                });
                Assert.Contains("Troqueles 1: " + 2 * SectionOf(SteelColumnTestKit.C10).RoomsOf(place.Place).Count() + " troqueles quedan junto a un atiesador: no entra la tuerca.", column.Notices());
            }
        }

        [Fact]
        public void WhatTheBeamBringsFitsWhereverItIsMoved()
        {
            SteelBeamContent Angled(string angle) => new SteelBeamContent { SectionId = "AISC-W-W12X26", Left = new SteelBeamEnd(SteelBeamEndKind.WebAngles, null, SteelBeamEditing.AnglesFor(SteelBeamSection.Of(SteelColumnEditing.BeamOf("AISC-W-W12X26"), Catalog)) with { SectionId = angle }) };
            Assert.Contains("la viga con sus ángulos mide 10.23\" y entre los patines hay 8.86\": no cabe.", Of(With("AISC-W-W10X33", SteelColumnTestKit.Arrival(SteelColumnFace.Front, 120, Angled("AISC-L-L5X5X3_8"))))); // 0.23 + 2 × 5
            Assert.DoesNotContain(Of(With(SteelColumnTestKit.W12, SteelColumnTestKit.Arrival(SteelColumnFace.Front, 120, Angled("AISC-L-L4X4X3_8")))), notice => notice.Contains("no cabe"));
            Assert.Contains("la placa de la viga va corrida: llega a 6 1/2\" del centro y el patín está a 5.445\": no cabe.", Of(With(SteelColumnTestKit.W12, SteelColumnTestKit.Arrival(SteelColumnFace.Front, 120, Plated("AISC-W-W12X26", 8, 3, 2.5)))));
            Assert.Contains("la placa de la viga va corrida: llega a 7\" del centro y ahí hay 6\": sobresale.", Of(With(SteelColumnTestKit.W12, SteelColumnTestKit.Arrival(SteelColumnFace.Right, 120, Plated("AISC-W-W12X26", 8, 3, 3)))));
        }

        // Only a beam that goes between the flanges has to be coped, and one that already is has not.
        [Fact]
        public void ABeamIsCopedOnlyWhereItGoesBetweenTheFlanges()
        {
            const string Said = "hay que despatinarla";
            var wide = SteelColumnEditing.BeamOf(SteelColumnTestKit.W12); // bf 12, and 10.89 between the flanges
            SteelBeamContent Coped(double length) => wide with { Left = SteelBeamEnd.Nothing with { TopCope = new SteelBeamCope(length, 1.25), BottomCope = new SteelBeamCope(length, 1.25) } };
            bool Says(SteelColumnArrival arrival, string section = SteelColumnTestKit.W12) => Of(With(section, arrival)).Any(notice => notice.Contains(Said));
            Assert.True(Says(SteelColumnTestKit.Arrival(SteelColumnFace.Front, 120, wide, SteelColumnArrivalKind.ShearTab)));
            Assert.False(Says(SteelColumnTestKit.Arrival(SteelColumnFace.Front, 120, Coped(6.5), SteelColumnArrivalKind.ShearTab))); // (12 − 0.39) / 2 less 1/2"
            Assert.True(Says(SteelColumnTestKit.Arrival(SteelColumnFace.Front, 120, Coped(4), SteelColumnArrivalKind.ShearTab)));
            Assert.True(Says(SteelColumnTestKit.Arrival(SteelColumnFace.Front, 120, Coped(6.5) with { Left = Coped(6.5).Left with { BottomCope = null } }, SteelColumnArrivalKind.ShearTab)));
            var longer = SteelColumnTestKit.Arrival(SteelColumnFace.Front, 120, wide, SteelColumnArrivalKind.ShearTab);
            Assert.False(Says(longer with { Tab = longer.Tab with { FromColumn = 8, Width = 10 } })); // it starts out of the flanges
            Assert.False(Says(SteelColumnTestKit.Arrival(SteelColumnFace.Right, 120, wide)));

            // At the back of a channel there are no flanges; in front of it, there are.
            var back = Of(With("AISC-C-C6X8_2", SteelColumnTestKit.Arrival(SteelColumnFace.Back, 120, SteelColumnEditing.BeamOf("AISC-W-W12X26"))));
            Assert.Contains("el asiento sobresale: mide 8\" y ahí hay 6\".", back);
            Assert.DoesNotContain(back, notice => notice.Contains("patines") || notice.Contains(Said));
            Assert.Contains(Of(With("AISC-C-C6X8_2", SteelColumnTestKit.Arrival(SteelColumnFace.Front, 120, SteelColumnEditing.BeamOf("AISC-W-W12X26")))), notice => notice.StartsWith("el asiento mide 8\" y entre los patines hay"));
            Assert.DoesNotContain(Of(With("AISC-C-C10X15_3", SteelColumnTestKit.Arrival(SteelColumnFace.Front, 120, SteelColumnEditing.BeamOf("AISC-W-W8X10"), SteelColumnArrivalKind.ShearTab))), notice => notice.StartsWith("los tornillos quedan entre")); // its flanges end at 2.36"
            Assert.Contains(Of(With("AISC-C-C10X15_3", SteelColumnTestKit.Arrival(SteelColumnFace.Front, 120, SteelColumnEditing.BeamOf("AISC-W-W8X10"), SteelColumnArrivalKind.ShearTab))), notice => notice.StartsWith("los tornillos quedan junto a la orilla de los patines")); // 0.64" from them
            Assert.DoesNotContain(Of(With("AISC-C-C8X11_5", SteelColumnTestKit.Arrival(SteelColumnFace.Front, 120, SteelColumnEditing.BeamOf("AISC-W-W8X10"), SteelColumnArrivalKind.ShearTab))), notice => notice.StartsWith("los tornillos quedan")); // 0.96"
            Assert.Contains(Of(With("AISC-C-C15X50", SteelColumnTestKit.Arrival(SteelColumnFace.Front, 120, SteelColumnEditing.BeamOf("AISC-W-W8X10"), SteelColumnArrivalKind.ShearTab))), notice => notice.StartsWith("los tornillos quedan entre los patines de la columna"));
        }

        // A beam that lies down: a tab is against the outer face of its flange, and what it rests on finds no steel for the bolts.
        [Fact]
        public void ABeamThatLiesDownIsReceivedByItsFlange()
        {
            var lying = SteelColumnEditing.BeamOf("AISC-W-W12X26") with { Rotation = 90 }; // 6.49 tall and 12.2 wide
            var tab = SteelColumnTestKit.Arrival(SteelColumnFace.Right, 120, lying, SteelColumnArrivalKind.ShearTab);
            Assert.Equal((2, 6.0), (tab.Tab.Rows, tab.Tab.Height));
            var column = With(SteelColumnTestKit.W12, tab);
            Assert.Equal(6.1, Round(column.Parts().Arrivals[0].WebSide));
            Assert.Equal(new[] { "la placa queda fuera de la columna, que ahí mide 12\" de ancho: no hay a qué soldarla." }, Of(column)); // the beam is wider than its flange
            Assert.Empty(Of(With("AISC-W-W14X90", tab))); // one of 14.5" takes it
            Assert.Contains("la placa es más alta que la viga, que va acostada.", Of(With(SteelColumnTestKit.W12, tab with { Tab = tab.Tab with { Height = 7 } })));
            Assert.Contains("la viga va acostada: los barrenos del asiento no caen en su acero.", Of(With(SteelColumnTestKit.W12, SteelColumnTestKit.Arrival(SteelColumnFace.Right, 120, lying))));
            Assert.Contains(Of(With(SteelColumnTestKit.W12, tab with { Face = SteelColumnFace.Front })), notice => notice == "la viga mide 12.2\" de ancho y entre los patines hay 10.89\": no cabe.");

            // A channel that lies down opening up rests on its web.
            var channel = SteelColumnEditing.BeamOf("AISC-C-C10X15_3");
            var down = SteelBeamEditing.PositionsOf(SteelBeamSection.Of(channel, Catalog).Definition).Select(position => channel with { Rotation = position.Rotation, Mirrored = position.Mirrored }).Where(one => !SteelBeamSection.Of(one, Catalog).IsUpright).ToArray();
            Assert.Equal(new[] { false, true }, down.Select(one => Of(With(SteelColumnTestKit.W12, SteelColumnTestKit.Arrival(SteelColumnFace.Right, 120, one))).Any(notice => notice.Contains("no caen en su acero"))).OrderBy(says => says));
        }

        [Fact]
        public void AnEndPlateWithoutHolesAsksForNone()
        {
            var plated = Plated("AISC-W-W12X26", 6, 3) is var one ? one with { Left = one.Left with { Plate = one.Left.Plate with { Holes = null } } } : null;
            Assert.Empty(Of(With(SteelColumnTestKit.W12, SteelColumnTestKit.Arrival(SteelColumnFace.Right, 120, plated, SteelColumnArrivalKind.ShearTab))));
        }

        [Fact]
        public void AShortLegOfTheSeatCannotBeBolted()
        {
            var seat = SteelColumnTestKit.Arrival(SteelColumnFace.Right, 120, SteelColumnEditing.BeamOf("AISC-W-W12X26"));
            const string Said = "el ala del asiento contra la columna es muy corta para atornillarla: no entra la tuerca.";
            Assert.Contains(Said, Of(With(SteelColumnTestKit.W12, seat with { Seat = seat.Seat with { SectionId = "AISC-L-L3X2X1_4", LongLegUp = false, IsBolted = true, FromColumn = 1.5 } }))); // of 2": its hole is at 1/2"
            Assert.DoesNotContain(Said, Of(With(SteelColumnTestKit.W12, seat with { Seat = seat.Seat with { IsBolted = true } })));
        }

        // The beam over the cap is as its section is: the web of a channel is at one side, and a tube has none.
        [Fact]
        public void TheBeamOverTheCapIsAsItsSectionIs()
        {
            SteelColumn Under(string beam, int deep, double spacing, bool runsDeep = false) => SteelColumnTestKit.Bare().With(content => content with
            {
                Cap = new SteelColumnCap { Width = 14, Depth = 14, Thickness = 0.75, BeamSectionId = beam, BeamRunsDeep = runsDeep, Holes = runsDeep ? new SteelColumnCapHoles(0.8125, deep, 1, spacing, 0) : new SteelColumnCapHoles(0.8125, 2, deep, 5, spacing) },
            });
            const string Web = "bajo el alma de la viga de encima";
            Assert.Contains(Of(Under("AISC-W-W16X31", 2, 1), "Tapa: "), notice => notice.Contains(Web));
            Assert.DoesNotContain(Of(Under("AISC-C-C12X20_7", 2, 0.9), "Tapa: "), notice => notice.Contains("4 quedan " + Web)); // bf 2.94: its web is from −1.47 to −1.19
            Assert.Contains("los barrenos 1 y 3 quedan bajo el alma de la viga de encima.", Of(Under("AISC-C-C12X20_7", 2, 2), "Tapa: ")); // the ones of the back
            Assert.Contains("el barreno 1 queda bajo el alma de la viga de encima.", Of(Under("AISC-C-C12X20_7", 2, 2, true), "Tapa: ")); // and of the left, when it runs deep
            var tube = Of(Under(SteelColumnTestKit.Hss, 2, 3), "Tapa: ");
            Assert.DoesNotContain(tube, notice => notice.Contains(Web));
            Assert.Contains("la viga de encima es un tubo: por dentro no se puede apretar la tuerca.", tube);
        }

        // What a height says is only what another height would not.
        [Fact]
        public void OnlyWhatTheHeightDoesIsOfTheHeight()
        {
            Assert.Empty(SteelColumnRules.HeightNoticesOf(SteelColumnTestKit.Sketch(), Catalog));
            var low = SteelColumnTestKit.Sketch() with { Height = 230 };
            Assert.Equal("Viga 1: lo que la recibe pasa de donde termina el perfil.", Assert.Single(SteelColumnRules.HeightNoticesOf(low with { Height = 228.5 }, Catalog)));
            Assert.Empty(SteelColumnRules.HeightNoticesOf(low, Catalog));
        }

        // ------------------------------------------------------------------ the changes that are more than one value

        [Fact]
        public void WhatIsOfferedForEverySectionCanBeDrawn()
        {
            var sections = StructuralSectionSearch.Choices(Catalog).Where((_, at) => at % 9 == 0).Select(choice => choice.Id.Value).ToArray();
            Assert.InRange(sections.Length, 50, 1000);
            foreach (var id in sections)
            {
                var column = SteelColumnEditing.Start(Catalog).With(content => SteelColumnEditing.WithSection(content, id, Catalog));
                var section = column.Parts().Section;
                Assert.Equal(SteelColumnEditing.BaseFor(section), column.Content.Base);
                Assert.Empty(column.Notices());
                column = column.With(content => content with
                {
                    Gussets = new[] { SteelColumnEditing.NewGusset(content, section), SteelColumnEditing.GussetFor(section, SteelColumnEditing.CapFor(section)) }, Cap = SteelColumnEditing.CapFor(section),
                    Arrivals = new[] { SteelColumnEditing.NewArrival(240, Catalog) }, HoleGroups = new[] { SteelColumnEditing.NewHoleGroup(section) },
                });
                if (section.TakesStiffeners) column = column.With(content => content with { Stiffeners = new[] { SteelColumnEditing.NewStiffener(column) with { Clip = 0.25 } } });
                Assert.True(column.Errors().Count == 0, id + ": " + string.Join(" | ", column.Errors()));
            }
        }

        [Fact]
        public void AnotherSectionTakesWhatWasOfferedForItAndKeepsWhatWasChanged()
        {
            var column = Bare.With(content => content with { Cap = SteelColumnEditing.CapFor(Bare.Parts().Section) });
            column = column.With(content => content with { Gussets = new[] { SteelColumnEditing.NewGusset(content, column.Parts().Section), SteelColumnEditing.NewGusset(content, column.Parts().Section) with { Along = 3 } } });
            Assert.Equal((4.5, 9.0), (column.Content.Gussets[0].Along, column.Content.Gussets[0].Tall));
            Assert.Equal((10.5, 12.0), (SteelColumnEditing.GussetFor(column.Parts().Section, column.Content.Base, SteelColumnPlace.OpenAndBehind).Along, SteelColumnEditing.GussetFor(column.Parts().Section, column.Content.Base, SteelColumnPlace.OpenAndBehind).Tall)); // not twice as tall: 21" is too much
            var other = column.With(content => SteelColumnEditing.WithSection(content, "AISC-W-W8X31", Catalog)); // 8 × 8
            var section = other.Parts().Section;
            Assert.Equal((18.0, 18.0), (other.Content.Base.Width, other.Content.Base.Depth));
            Assert.Equal(SteelColumnEditing.CapFor(section), other.Content.Cap);
            Assert.Equal(SteelColumnEditing.GussetFor(section, other.Content.Base), other.Content.Gussets[0]);
            Assert.Equal(3, other.Content.Gussets[1].Along);

            var own = column.With(content => SteelColumnEditing.WithSection(content with { Base = content.Base with { Thickness = 2 } }, "AISC-W-W8X31", Catalog));
            Assert.Equal((22.0, 2.0), (own.Content.Base.Width, own.Content.Base.Thickness));

            // Without its anchors drawn, without grout or with the hole offered for it, the plate is still the one offered, and it keeps them (D-68). Standing in another way, too.
            SteelColumnBasePlate Turned(Func<SteelColumnBasePlate, SteelColumnBasePlate> change, string section, int rotation = 0) => SteelColumnEditing.WithPosition(SteelColumnEditing.WithSection(column.Content with { Base = change(column.Content.Base) }, section, Catalog), rotation, false, Catalog).Base;
            foreach (var (id, rotation) in new[] { ("AISC-W-W8X31", 0), ("AISC-W-W24X68", 0), ("AISC-W-W24X68", 90) })
            {
                var plain = Turned(plate => plate, id, rotation);
                var hole = SteelColumnEditing.GroutHoleFor(SteelColumnSection.Of(new SteelColumnContent { SectionId = id, Rotation = rotation }, Catalog));
                Assert.Equal(plain with { AnchorsDrawn = false }, Turned(plate => plate with { AnchorsDrawn = false }, id, rotation));
                Assert.Equal(plain with { AnchorsDrawn = false, Grout = 0 }, Turned(plate => plate with { AnchorsDrawn = false, Grout = 0 }, id, rotation));
                Assert.Equal(plain with { Grout = 3, GroutHole = hole }, Turned(plate => plate with { Grout = 3, GroutHole = SteelColumnEditing.GroutHoleFor(column.Parts().Section) }, id, rotation));
            }

            Assert.NotEqual(Turned(plate => plate, "AISC-W-W24X68").Width, Turned(plate => plate, "AISC-W-W24X68", 90).Width);
            Assert.Equal(22, Turned(plate => plate with { GroutHole = new SteelColumnGroutHole(3, 0, 9) }, "AISC-W-W8X31").Width); // a hole of its own was put there for that plate
            Assert.Equal(22, Turned(plate => plate with { AnchorsDrawn = false, EdgeX = 3 }, "AISC-W-W8X31").Width);

            // What was in a part the other one does not have goes to its first one, and a way of standing it does not have, to its first one too.
            var tips = column.With(content => content with { Rotation = 90, Gussets = new[] { new SteelColumnGusset { Place = SteelColumnPlace.FlangeTips, Thickness = 0.5, Along = 4, Tall = 8 } }, HoleGroups = new[] { SteelColumnEditing.NewHoleGroup(column.Parts().Section) } });
            var tube = tips.With(content => SteelColumnEditing.WithSection(content, SteelColumnTestKit.Hss, Catalog));
            Assert.Equal((0, SteelColumnPlace.FirstAndSecond, SteelColumnPlace.Open), (tube.Content.Rotation, tube.Content.Gussets[0].Place, tube.Content.HoleGroups[0].Place));
            Assert.Equal(SteelColumnPlace.Second, tips.With(content => SteelColumnEditing.WithSection(content, SteelColumnTestKit.L6, Catalog)).Content.HoleGroups[0].Place);
            Assert.Equal("AISC-W-NADA", SteelColumnEditing.WithSection(column.Content, "AISC-W-NADA", Catalog).SectionId);
        }

        [Fact]
        public void TurnedThePlateOfferedTurnsToo()
        {
            var column = SteelColumnTestKit.Bare(SteelColumnTestKit.LongHss);
            Assert.Equal((18.0, 14.0), (column.Content.Base.Width, column.Content.Base.Depth));
            var turned = column.With(content => SteelColumnEditing.WithPosition(content, 90, false, Catalog));
            Assert.Equal((90, 14.0, 18.0), (turned.Content.Rotation, turned.Content.Base.Width, turned.Content.Base.Depth));
        }

        [Fact]
        public void AnotherBeamIsReceivedAsItAsksFor()
        {
            var seat = SteelColumnEditing.NewArrival(240, Catalog);
            Assert.Equal((SteelColumnArrivalKind.Seat, SteelColumnFace.Right, 120.0, 8.0), (seat.Kind, seat.Face, seat.At, seat.Seat.Length));
            var template = new SteelBeamTemplate("B1", "V-1", SteelColumnTestKit.Haunched);
            var haunched = SteelColumnEditing.WithBeam(seat, template.Content, template, Catalog);
            Assert.Equal((SteelColumnArrivalKind.BeamPlate, "B1", "V-1"), (haunched.Kind, haunched.BeamTemplateId, haunched.BeamTemplateName));
            Assert.Null(haunched.Seat);

            // With nothing at its end, it is received as the one before; the piece that was offered is the one of the new beam, and one that was changed stays.
            var tab = SteelColumnEditing.WithKind(seat, SteelColumnArrivalKind.ShearTab, Catalog);
            var taller = SteelColumnEditing.WithBeam(tab, SteelColumnEditing.BeamOf(SteelBeamTestKit.W21), null, Catalog);
            Assert.Equal((SteelColumnArrivalKind.ShearTab, SteelColumnEditing.TabFor(SteelColumnEditing.PartsOf(SteelColumnEditing.BeamOf(SteelBeamTestKit.W21), Catalog).Section)), (taller.Kind, taller.Tab));
            Assert.True(taller.Tab.Rows > tab.Tab.Rows);
            Assert.Equal(6, SteelColumnEditing.WithBeam(tab with { Tab = tab.Tab with { Width = 6 } }, SteelColumnEditing.BeamOf(SteelBeamTestKit.W21), null, Catalog).Tab.Width);

            Assert.Equal(new[] { SteelColumnArrivalKind.Seat, SteelColumnArrivalKind.ShearTab, SteelColumnArrivalKind.Bracket, SteelColumnArrivalKind.FlangePlates, SteelColumnArrivalKind.BeamPlate }, SteelColumnEditing.KindsFor(haunched, Catalog));
            Assert.Equal(new[] { SteelColumnArrivalKind.Seat, SteelColumnArrivalKind.ShearTab, SteelColumnArrivalKind.Bracket, SteelColumnArrivalKind.FlangePlates }, SteelColumnEditing.KindsFor(seat, Catalog));
        }

        [Fact]
        public void TurnedAroundOrReadAgainOnlyTheHolesFollowTheEnd()
        {
            var haunched = SteelColumnTestKit.Arrival(SteelColumnFace.Right, 228, SteelColumnTestKit.Haunched); // only its left end has a plate
            Assert.Equal((SteelColumnArrivalKind.Seat, true), (SteelColumnEditing.WithEnd(haunched, true, Catalog).Kind, SteelColumnEditing.WithEnd(haunched, true, Catalog).Seat != null));
            Assert.Equal(haunched, SteelColumnEditing.WithEnd(SteelColumnEditing.WithEnd(haunched, true, Catalog), false, Catalog)); // and back, its holes come again
            var bracket = SteelColumnEditing.WithKind(haunched, SteelColumnArrivalKind.Bracket, Catalog) is var one ? one with { Bracket = one.Bracket with { Reach = 14 } } : null;
            Assert.Equal(bracket with { AtRightEnd = true }, SteelColumnEditing.WithEnd(bracket, true, Catalog));
            Assert.Equal(SteelColumnArrivalKind.Seat, SteelColumnEditing.WithEnd(haunched with { AtRightEnd = true }, true, Catalog).Kind); // holes of a plate that is not at that end are of nothing
            // A piece chosen for the end that has nothing is still there after turning it twice: its other end does not change it for the holes of its plate.
            foreach (var chosen in new[]
            {
                bracket with { AtRightEnd = true },
                SteelColumnEditing.WithKind(haunched with { AtRightEnd = true }, SteelColumnArrivalKind.ShearTab, Catalog),
                SteelColumnEditing.WithEnd(haunched, true, Catalog) is var seated ? seated with { Seat = seated.Seat with { Length = 11 } } : null,
            })
            {
                Assert.Equal(chosen with { AtRightEnd = false }, SteelColumnEditing.WithEnd(chosen, false, Catalog));
                Assert.Equal(chosen, SteelColumnEditing.WithEnd(SteelColumnEditing.WithEnd(chosen, false, Catalog), true, Catalog));
            }

            var bare = new SteelBeamTemplate("B1", "V-1", SteelColumnEditing.BeamOf(SteelBeamTestKit.W21));
            Assert.Equal(SteelColumnArrivalKind.Seat, SteelColumnEditing.WithNewest(haunched, bare, Catalog).Kind);
            Assert.Equal(SteelColumnArrivalKind.BeamPlate, SteelColumnEditing.WithNewest(SteelColumnTestKit.Arrival(SteelColumnFace.Right, 120, bare.Content), new SteelBeamTemplate("B1", "V-1", SteelColumnTestKit.Haunched), Catalog).Kind); // it has a plate now
            Assert.Equal((bare.Content, 14.0), (SteelColumnEditing.WithNewest(bracket, bare, Catalog).Beam, SteelColumnEditing.WithNewest(bracket, bare, Catalog).Bracket.Reach));
        }

        [Fact]
        public void WithoutABeamItsStiffenersGoAndTheOthersFollowTheirs()
        {
            var content = SteelColumnTestKit.Sketch().Content with
            {
                Stiffeners = new[] { new SteelColumnStiffener { Arrival = 0, Thickness = 0.5 }, new SteelColumnStiffener { Arrival = 1, Thickness = 0.5 }, new SteelColumnStiffener { Arrival = 2, Thickness = 0.5 }, new SteelColumnStiffener { At = 50, Thickness = 0.5 } },
            };
            var left = SteelColumnEditing.WithoutArrival(content, 1);
            Assert.Equal(new int?[] { 0, 1, null }, left.Stiffeners.Select(one => one.Arrival));
            Assert.Equal(new[] { content.Arrivals[0], content.Arrivals[2] }, left.Arrivals);

            Assert.Equal((int?)2, SteelColumnEditing.NewStiffener(SteelColumnTestKit.Sketch()).Arrival); // the last beam that has none
            Assert.Equal(((int?)null, 120.0), (SteelColumnEditing.NewStiffener(Bare).Arrival, SteelColumnEditing.NewStiffener(Bare).At));
        }

        [Fact]
        public void TheHolesOfferedFitWhereTheyGo()
        {
            Assert.Empty(Of(Bare.With(content => content with { HoleGroups = new[] { SteelColumnEditing.NewHoleGroup(Bare.Parts().Section) with { Rows = 2, SlotLength = 2, Pitch = 2.1 } } }), "Troqueles 1: ")); // an inch over the other, they do not meet
            Assert.Equal((1, 2), (SteelColumnEditing.NewHoleGroup(SectionOf("AISC-L-L3X3X1_2")).Across, SteelColumnEditing.NewHoleGroup(SectionOf(SteelColumnTestKit.L6, 90)).Across)); // there is no room for two in a leg of 3"
            Assert.Equal(5.5, SteelColumnEditing.GageFor(SectionOf(SteelColumnTestKit.W12), SteelColumnPlace.First));
            Assert.Equal(1, SteelColumnEditing.GageFor(SectionOf(SteelColumnTestKit.C10), SteelColumnPlace.First)); // a flange of 2.6"
            Assert.Equal(3.5, SteelColumnEditing.GageFor(SectionOf(SteelColumnTestKit.L6), SteelColumnPlace.Behind)); // the long leg, of 6"
        }

        // The place of each group turns with the section: seen from the ground they are at another side.
        [Fact]
        public void WhatIsOnAPartTurnsWithIt()
        {
            var column = Bare.With(content => content with { Gussets = new[] { new SteelColumnGusset { Place = SteelColumnPlace.First, Thickness = 0.5, Along = 4, Tall = 8 } }, HoleGroups = new[] { new SteelColumnHoleGroup { Place = SteelColumnPlace.First, Diameter = 0.8125, At = 60 } } });
            Assert.Equal((SteelColumnFace.Right, SteelColumnFace.Right), (column.Parts().Gussets[0].Room.Face, column.Parts().GroupHoles[0].Hole.Room.Face));
            var turned = column.With(content => content with { Rotation = 90 }).Parts();
            Assert.Equal(turned.Gussets[0].Room.Face, turned.GroupHoles[0].Hole.Room.Face);
            Assert.NotEqual(SteelColumnFace.Right, turned.Gussets[0].Room.Face);
            Assert.Equal(SteelBeamSectionPart.Flange, turned.Gussets[0].Room.Part);
        }

        [Fact]
        public void ManyHolesAreLookedAtOnce()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var column = Bare.With(content => content with
            {
                HoleGroups = Enumerable.Range(0, 10).Select(at => new SteelColumnHoleGroup { Place = SteelColumnPlace.Open, Diameter = 0.05, Across = 10, Rows = 50, Count = 2, Gage = 0.5, Pitch = 2, Every = 100, At = 20 + at * 0.1 }).ToArray(),
                Base = content.Base with { AnchorsAcross = 12, AnchorsDeep = 12, OnlyAround = false, Width = 90, Depth = 90 },
            });
            Assert.Empty(column.Errors());
            Assert.Empty(column.Notices());
            foreach (var kind in SteelColumnViews.Kinds) SteelColumnViews.Build(column.Parts(), kind);
            SteelColumnIsometric.Base(column.Parts());
            Assert.InRange(clock.Elapsed.TotalSeconds, 0, 60); // 10 000 holes and 144 anchors
        }
    }
}
