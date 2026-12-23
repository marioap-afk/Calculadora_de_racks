using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;
using Xunit;
using K = RackCad.Domain.Systems.SteelFrames.SteelFrameJointKind;

namespace RackCad.Tests
{
    /// <summary>I-88: every piece of a frame in its place, with the numbers of the approved sketch, and what its rules say of it.</summary>
    public class SteelFramePartsTests
    {
        private const string W10 = "AISC-W-W10X49", W8 = "AISC-W-W8X31", W18 = "AISC-W-W18X35", W12Beam = "AISC-W-W12X26";

        private static SteelFrameSide Of(K kind, string section, bool goesOn) => new SteelFrameSide
        {
            Column = section == SteelColumnTestKit.W12 ? SteelFrameTestKit.ColumnC1 : SteelFrameEditing.ColumnOf(section, SteelFrameTestKit.Catalog) is var column ? column with { Base = column.Base with { Width = 18, Depth = 18, Thickness = 1 } } : null,
            Top = goesOn ? new SteelFrameTop(6) : new SteelFrameTop(null, 0.5), Joint = SteelFrameJoints.New(kind),
        };

        // The three frames of the comparison: two equal columns that go on; two different ones that end at the beam, measured between faces and under it; and a tube with a W.
        private static SteelFrame Of(int number, K left, K right) => number switch
        {
            0 => SteelFrameTestKit.Sketch() with { Content = new SteelFrameContent { Left = Of(left, SteelColumnTestKit.W12, true), Right = Of(right, SteelColumnTestKit.W12, true), Beam = SteelFrameEditing.BeamOf(SteelBeamTestKit.W21) } },
            1 => new SteelFrame
            {
                Name = "Marco 1", Span = 180, SpanMode = SteelFrameSpanMode.Faces, Height = 120, HeightMode = SteelFrameHeightMode.Clear,
                Content = new SteelFrameContent { Left = Of(left, W10, false), Right = Of(right, W8, false), Beam = SteelFrameEditing.BeamOf(W12Beam) },
            },
            _ => new SteelFrame { Name = "Marco 1", Span = 300, Height = 160, Content = new SteelFrameContent { Left = Of(left, SteelColumnTestKit.Hss, false), Right = Of(right, SteelColumnTestKit.W12, true), Beam = SteelFrameEditing.BeamOf(W18) } },
        };

        [Theory]
        [InlineData(0, K.HaunchPlate, K.HaunchPlate, 144, 113, 227.65, 226.65, 150, 150, 148)]
        [InlineData(1, K.HaunchPlate, K.EndPlate, 142.5, 120, 179.75, 178.625, 143, 143, 141.5)]
        [InlineData(2, K.HaunchPlate, K.EndPlate, 160, 132, 289.7, 288.575, 160.5, 166, 164)]
        [InlineData(0, K.EndPlate, K.EndPlate, 144, 120.3, 227.65, 226.4, 150, 150, 148)]
        [InlineData(1, K.EndPlate, K.FlangePlates, 135.2, 120, 179.375, 178.75, 135.7, 136.075, 134.45)]
        [InlineData(2, K.EndPlate, K.FlangePlates, 160, 139.3, 289.325, 288.7, 160.5, 166, 164)]
        [InlineData(0, K.FlangePlates, K.FlangePlates, 144, 122.675, 226.9, 226.9, 150, 150, 148)]
        [InlineData(1, K.FlangePlates, K.Seat, 138.2, 120, 179, 179, 139.075, 138.7, 137.2)]
        [InlineData(2, K.FlangePlates, K.Seat, 160, 136.3, 288.95, 288.95, 160.875, 166, 164)]
        [InlineData(0, K.Seat, K.Seat, 144, 117.3, 226.9, 226.9, 150, 150, 148)]
        [InlineData(1, K.Seat, K.Bracket, 141.7, 120, 179, 179, 142.2, 142.2, 140.7)]
        [InlineData(2, K.Seat, K.Bracket, 160, 132.8, 288.95, 288.95, 160.5, 166, 164)]
        [InlineData(0, K.Bracket, K.Bracket, 144, 113.8, 226.9, 226.9, 150, 150, 148)]
        [InlineData(1, K.Bracket, K.ShearTab, 141.7, 120, 179, 179, 142.2, 142.2, 140.7)]
        [InlineData(2, K.Bracket, K.ShearTab, 160, 132.8, 288.95, 288.95, 160.5, 166, 164)]
        [InlineData(0, K.ShearTab, K.ShearTab, 144, 123.3, 226.9, 226.9, 150, 150, 148)]
        [InlineData(1, K.ShearTab, K.WebAngles, 132.2, 120, 179.5, 179, 132.7, 132.7, 131.2)]
        [InlineData(2, K.ShearTab, K.WebAngles, 160, 142.3, 289.45, 288.95, 160.5, 166, 164)]
        [InlineData(0, K.WebAngles, K.WebAngles, 144, 123.3, 227.9, 226.9, 150, 150, 148)]
        [InlineData(1, K.WebAngles, K.OverPlates, 132.2, 120, 194, 193.5, 132.7, 119.5, 117.75)]
        [InlineData(0, K.OverPlates, K.OverPlates, 144, 123.3, 264.1, 264.1, 122.8, 122.8, 120.8)]
        [InlineData(1, K.OverPlates, K.OverFlange, 132.2, 120, 210, 210, 119.5, 120, 118.25)]
        [InlineData(0, K.OverFlange, K.OverFlange, 144, 123.3, 264.1, 264.1, 123.3, 123.3, 121.3)]
        [InlineData(1, K.OverFlange, K.HaunchPlate, 142.5, 120, 195.875, 195.375, 130.3, 143, 141.5)]
        public void TheMeasuresAreTheOnesOfTheSketch(int number, K left, K right, double top, double clear, double beam, double cut, double heightA, double heightB, double cutB)
        {
            var frame = Of(number, left, right);
            Assert.Empty(frame.Errors());
            var parts = frame.Parts();
            void Same(double expected, double actual) => Assert.InRange(actual, expected - 1e-3, expected + 1e-3);
            Same(top, parts.Top);
            Same(clear, parts.Clear);
            Same(beam, parts.Beam.Beam.Length);
            Same(cut, parts.Beam.CutLength);
            Same(heightA, parts.Left.Height);
            Same(heightB, parts.Right.Height);
            Same(cutB, parts.Right.Parts.CutLength);
            Same(number == 1 ? 180 : number == 0 ? 240 - 12.1 : 300 - 4 - 6.05, parts.SpanOfFaces);
        }

        [Fact]
        public void WhatWasAtTheFrontOfATurnedColumnGoesToItsRight()
        {
            // A beam at each side, and the edge of the steel where it arrives: turning the column whole, each beam keeps its place on the steel.
            var column = SteelFrameTestKit.ColumnC1 with
            {
                Base = SteelFrameTestKit.ColumnC1.Base with { MoveX = 1, MoveZ = 2, EdgeX = 2.5, EdgeZ = 3 },
                Arrivals = Enum.GetValues<SteelColumnFace>().Select(face => SteelColumnTestKit.Arrival(face, 120, SteelColumnEditing.BeamOf(W12Beam), SteelColumnArrivalKind.ShearTab)).ToArray(),
            };
            var before = new SteelColumn { Name = "C", Height = 200, Content = column }.Parts();
            var after = new SteelColumn { Name = "C", Height = 200, Content = SteelColumnTurns.Turned(column, 1) }.Parts();
            // (x, z) goes to (z, -x): what was at the front, at +z, is at the right, at +x.
            static IEnumerable<string> Corners(SteelColumnParts parts, Func<SteelPoint, SteelPoint> turn) => parts.Pieces.Where(piece => piece.Kind is not (SteelColumnPieceKind.Beam or SteelColumnPieceKind.Nut)) // a nut has six sides
                .Select(piece => piece.Kind + string.Join(";", piece.Base.Concat(piece.Base.Select(point => point + piece.Along)).Select(turn).Select(point => $"{point.X + 1e-9:0.000},{point.Y + 1e-9:0.000},{point.Z + 1e-9:0.000}").OrderBy(text => text, StringComparer.Ordinal)));
            Assert.Equal(Corners(before, point => new SteelPoint(point.Z, point.Y, -point.X)).OrderBy(text => text, StringComparer.Ordinal), Corners(after, point => point).OrderBy(text => text, StringComparer.Ordinal));
            Assert.Equal(new[] { SteelColumnFace.Right, SteelColumnFace.Back }, new[] { SteelColumnFace.Front, SteelColumnFace.Right }.Select(face => SteelColumnTurns.Turned(column, 1).Arrivals[(int)face].Face));
            Assert.Equal(column.Base, SteelColumnTurns.Turned(column, 4).Base);
            Assert.Equal(column.Rotation, SteelColumnTurns.Turned(column, 4).Rotation);
        }

        [Fact]
        public void AColumnStandsWithAFlangeTowardsTheBeam()
        {
            // The template has its web towards the beam; a tube, its short side.
            foreach (var (section, rotation) in new[] { (SteelColumnTestKit.W12, 90), (SteelColumnTestKit.LongHss, 0), (SteelColumnTestKit.LongHss, 90) })
            {
                var frame = SteelFrameTestKit.Sketch().Both(side => side with { Column = SteelColumnEditing.WithPosition(SteelFrameEditing.ColumnOf(section, SteelFrameTestKit.Catalog), rotation, false, SteelFrameTestKit.Catalog) });
                foreach (var side in frame.Parts().Sides)
                {
                    Assert.True(side.Section.Width >= side.Section.Deep - 1e-9);
                    var room = side.Section.Room(side.IsRight ? SteelColumnFace.Left : SteelColumnFace.Right);
                    Assert.False(room.IsWeb);
                }
            }
        }

        // The holes that share a bolt, from the solids: the same place in two pieces that touch.
        private static IEnumerable<(double X, double Y, double Z)> Holes(IEnumerable<SteelColumnPiece> pieces, Func<SteelPoint, bool> isOut) => pieces.SelectMany(piece => piece.Drills).Where(drill => isOut(drill.Out))
            .Select(drill => (Math.Round(drill.Middle.X, 3), Math.Round(drill.Middle.Y, 3), Math.Round(drill.Middle.Z, 3)));

        [Fact]
        public void EveryHoleOfTheBeamIsOverAHoleOfItsColumn()
        {
            foreach (var number in new[] { 0, 1, 2 })
                foreach (var left in SteelFrameTestKit.Kinds)
                {
                    var right = SteelFrameTestKit.Kinds[((int)left + 1) % SteelFrameTestKit.Kinds.Count];
                    var parts = Of(number, left, right).Parts();
                    foreach (var side in parts.Sides)
                    {
                        // Only what is by this column.
                        var beam = parts.BeamPieces.Select(piece => piece with { Drills = piece.Drills.Where(drill => Math.Abs(drill.Middle.X - side.Axis) < 40).ToArray() }).ToArray();
                        var column = side.Pieces.Where(piece => piece.Kind is not (SteelColumnPieceKind.BasePlate or SteelColumnPieceKind.Grout)).ToArray();
                        bool Near(double one, double other) => Math.Abs(one - other) < 1.5e-3;
                        void Pair(Func<SteelPoint, bool> way, Func<(double X, double Y, double Z), (double X, double Y, double Z), bool> same, int least)
                        {
                            var (ones, others) = (Holes(beam, way).Distinct().ToArray(), Holes(column, way).Distinct().ToArray());
                            Assert.True(ones.Length >= least, side.Joint.Kind + " " + ones.Length);
                            Assert.All(ones, one => Assert.Contains(others, other => same(one, other)));
                            Assert.All(others, other => Assert.Contains(ones, one => same(one, other)));
                        }

                        var goesPast = side.EndPlate != null && parts.Top + side.Joint.EndPlate.Above > side.Parts.ProfileEnd; // its upper holes have nothing behind
                        if ((side.EndPlate != null && !goesPast) || side.Joint.Angles != null) Pair(way => Math.Abs(way.X) > 0.5, (one, other) => Near(one.Y, other.Y) && Near(one.Z, other.Z), 4);
                        if (side.Joint.Tab != null) Pair(way => Math.Abs(way.Z) > 0.5, (one, other) => Near(one.X, other.X) && Near(one.Y, other.Y), 3);
                        if (side.Joint.Seat != null || side.Joint.Bracket != null || side.Joint.FlangePlates != null || side.Joint.Over != null) Pair(way => Math.Abs(way.Y) > 0.5, (one, other) => Near(one.X, other.X) && Near(one.Z, other.Z), 2);
                    }
                }
        }

        [Fact]
        public void ThePlateThatGoesUpMoreThanTheColumnHasItsUpperHolesInTheAir()
        {
            var parts = Of(1, K.EndPlate, K.EndPlate).Parts();
            Assert.Equal(5, parts.Left.EndPlate.Rows.Count);
            Assert.Equal(8, parts.Left.Parts.GroupHoles.Count);
            Assert.All(parts.Left.Parts.GroupHoles, hole => Assert.True(hole.Hole.Y < parts.Left.Parts.ProfileEnd));
            Assert.Contains("La placa sube más que la columna: haz que la columna siga arriba de la viga, o baja la placa.", SteelFrameRules.JointNoticesOf(parts, parts.Left));
        }

        [Fact]
        public void TheOtherColumnIsTheSamePieceTurnedAround()
        {
            foreach (var kind in SteelFrameTestKit.Kinds)
            {
                var bom = SteelFrameBom.Build(SteelFrameTestKit.Sketch(kind), SteelFrameTestKit.Catalog);
                Assert.Equal(new[] { (SteelColumnBom.Column, 2), (SteelBeamBom.Beam, 1) }, bom.Components.Select(one => (one.Category, one.Quantity)));
                // And with one thing changed in one of them they are two.
                var other = SteelFrameBom.Build(SteelFrameTestKit.Sketch(kind).Side(true, side => side with { Top = new SteelFrameTop(7) }), SteelFrameTestKit.Catalog);
                Assert.Equal(SteelFrameJoints.IsOver(kind) ? 2 : 3, other.Components.Count);
            }
        }

        [Fact]
        public void EveryJointHasItsPiecesInTheBom()
        {
            string[] Lines(K kind, bool ends = false) => SteelFrameBom.Build(SteelFrameTestKit.Sketch(kind).Both(side => ends ? side with { Top = new SteelFrameTop(null, 0.5) } : side), SteelFrameTestKit.Catalog).Components
                .SelectMany(one => one.Pieces.Skip(1).Select(piece => one.Category[0] + " " + piece.Quantity + " " + piece.Description + (piece.Length > 0 ? " L=" + piece.Length : string.Empty)))
                .Where(line => !line.Contains("base", StringComparison.Ordinal) && !line.StartsWith("C 1 Tapa 3/4\" × 14\" × 14\", sin", StringComparison.Ordinal)).ToArray();
            Assert.Equal(new[]
            {
                "C 4 Atiesador 1/2\" × 5 3/4\" × 10.89\", chaflán 3/4\"",
                "V 2 Placa de extremo 1/2\" × 8\" × 31\", 12 barrenos Ø 13/16\" (gramil 5 1/2\", filas a 3\", 6 1/2\", 10\", 13 1/2\", 17\" y 29 1/2\" de arriba)", "V 2 Cartabón 3/8\" × 12\" × 6\"", "V 2 Placa de cartabón 1/2\" × 6 1/2\" × 14 11/16\"",
            }, Lines(K.HaunchPlate));
            var plates = Lines(K.FlangePlates);
            Assert.Contains("C 2 Placa de patín 5/8\" × 7\" × 10\", 6 barrenos Ø 13/16\" cada 3\", a 2 1/2\", gramil 3 1/2\"", plates);
            Assert.Contains("C 1 Placa de cortante 3/8\" × 4 1/2\" × 15\", 5 barrenos Ø 13/16\" cada 3\", orilla 1 1/2\", a 3\"", plates);
            var extended = Lines(K.FlangePlates, true);
            Assert.Contains("C 1 Placa de patín 5/8\" × 7\" × 10\", 6 barrenos Ø 13/16\" cada 3\", a 2 1/2\", gramil 3 1/2\"", extended);
            Assert.Contains("C 1 Tapa y placa de arriba, de una pieza: 5/8\" × 13\" × 23.05\", de 7\" de ancho sobre la viga, 6 barrenos Ø 13/16\" cada 3\", a 2 1/2\", gramil 3 1/2\"", extended);
            Assert.Contains("C 1 Ángulo de asiento L6X4X1/2, el ala larga en la columna, 2 barrenos Ø 13/16\", gramil 3 1/2\", a 2 1/2\", soldado L=8", Lines(K.Seat));
            Assert.Equal(2, Lines(K.Seat).Count(line => line.StartsWith("C 1 Ángulo", StringComparison.Ordinal)));
            Assert.Contains("C 1 Ángulo de arriba L4X4X1/4 L=4", Lines(K.Bracket));
            Assert.Contains("V 4 Ángulo de conexión L4X4X3/8, 6 filas de barrenos Ø 13/16\" cada 3\", orilla 1 1/4\", gramil 2 1/4\" y 2 1/4\", atornillado L=17.5", Lines(K.WebAngles));
            var over = Lines(K.OverPlates);
            Assert.Contains(over, line => line.StartsWith("C 1 Tapa 3/4\" × ", StringComparison.Ordinal) && line.Contains("4 barrenos Ø 13/16\"", StringComparison.Ordinal));
            Assert.Contains(over, line => line.StartsWith("V 2 Placa de apoyo 1/2\" × ", StringComparison.Ordinal));
            Assert.Contains(over, line => line.StartsWith("V 8 Atiesador 1/2\" × ", StringComparison.Ordinal));
            // The shim over the beam, the bolts and the anchors are not counted.
            Assert.DoesNotContain(SteelFrameTestKit.Kinds.SelectMany(kind => Lines(kind)), line => line.Contains("calza", StringComparison.OrdinalIgnoreCase) || line.Contains("tornillo", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void TheBeamOfTheFrameTakesThePlaceOfTheOnesOfTheTemplate()
        {
            var column = SteelFrameTestKit.ColumnC1 with
            {
                Arrivals = new[] { SteelColumnTestKit.Arrival(SteelColumnFace.Right, 100, SteelColumnEditing.BeamOf(W12Beam)), SteelColumnTestKit.Arrival(SteelColumnFace.Front, 90, SteelColumnEditing.BeamOf(W12Beam), SteelColumnArrivalKind.ShearTab) },
                Stiffeners = new[] { new SteelColumnStiffener { Arrival = 0, Thickness = 0.5 }, new SteelColumnStiffener { Arrival = 1, Thickness = 0.5 } },
            };
            var frame = SteelFrameTestKit.Sketch().Both(side => side with { Column = column });
            Assert.Empty(frame.Errors());
            foreach (var side in frame.Parts().Sides)
            {
                Assert.Equal((1, 1, 1), (side.Replaced, side.Arrival, side.FirstStiffener));
                Assert.Equal(side.IsRight ? SteelColumnFace.Back : SteelColumnFace.Front, side.Parts.Column.Content.Arrivals[0].Face);
                Assert.Equal(0, side.Parts.Column.Content.Stiffeners[0].Arrival);
                Assert.Contains("La plantilla trae una viga en la cara donde llega la del marco: aquí no va.", SteelFrameRules.ColumnNoticesOf(side));
            }

            // Over the column every one of them stays.
            Assert.All(frame.Joint(_ => SteelFrameJoints.New(K.OverPlates)).Parts().Sides, side => Assert.Equal((0, (int?)null, 2), (side.Replaced, side.Arrival, side.Parts.Column.Content.Arrivals.Count)));
        }

        [Fact]
        public void TheBaseOfTheFrameIsOnlyOfTheFrame()
        {
            var frame = SteelFrameTestKit.Sketch();
            var own = new SteelFrameBase(frame.Content.Left.Column.Base with { Width = 24, MoveX = 1 });
            var parts = frame.Both(side => side with { Base = own }).Parts();
            Assert.Equal(new[] { (24.0, 1.0, 0), (24.0, -1.0, 0) }, parts.Sides.Select(side => (side.Parts.Column.Content.Base.Width, side.Parts.Column.Content.Base.MoveX, side.Parts.Column.Content.Gussets.Count)));
            Assert.Equal(22, frame.Content.Left.Column.Base.Width);
            Assert.Equal(frame.Content.Left.Column.Gussets[0], SteelFrameEditing.BaseFor(frame.Content.Left, SteelFrameTestKit.Catalog).Gusset);
        }

        [Fact]
        public void TheFrameThatIsOfferedHasNothingWrong()
        {
            var start = SteelFrameEditing.Start(SteelFrameTestKit.Catalog);
            Assert.Empty(start.Errors());
            Assert.Empty(start.Notices());
            Assert.Empty(start.Joint(joint => joint with { EndPlate = joint.EndPlate with { Gage = 9.5 } }).Notices()); // 1 1/4" from the edge, of holes of 13/16"
            Assert.Equal((240.0, 144.0, K.HaunchPlate), (start.Span, start.Height, start.Content.Left.Joint.Kind));
            Assert.Equal(start.Content.Left, start.Content.Right);
        }

        [Fact]
        public void EveryJointOfferedCanBeDrawnWithEverySection()
        {
            foreach (var column in new[] { SteelColumnTestKit.W12, "AISC-W-W6X20", "AISC-W-W14X90", "AISC-S-S10X25_4", SteelColumnTestKit.Hss, SteelColumnTestKit.LongHss })
                foreach (var beam in new[] { SteelBeamTestKit.W21, "AISC-W-W8X18", "AISC-W-W12X26", "AISC-S-S12X31_8", "AISC-W-W36X150" })
                    foreach (var kind in SteelFrameTestKit.Kinds)
                        foreach (var goesOn in new[] { true, false })
                        {
                            var frame = SteelFrameTestKit.Sketch(kind).WithBeam(SteelFrameEditing.BeamOf(beam)).Both(side => side with { Column = SteelFrameEditing.ColumnOf(column, SteelFrameTestKit.Catalog), Top = goesOn ? new SteelFrameTop(6) : new SteelFrameTop(null, 0.5) });
                            var errors = frame.Errors();
                            Assert.True(errors.Count == 0, column + " " + beam + " " + kind + ": " + string.Join(" | ", errors));
                            var parts = frame.Parts();
                            // The two columns say the same of themselves, and every body has its own number.
                            Assert.Equal(SteelFrameRules.JointNoticesOf(parts, parts.Left), SteelFrameRules.JointNoticesOf(parts, parts.Right));
                            Assert.Empty(parts.Left.Pieces.Select(piece => piece.Body).Intersect(parts.Right.Pieces.Concat(parts.BeamPieces).Select(piece => piece.Body)));
                            Assert.Empty(parts.Right.Pieces.Select(piece => piece.Body).Intersect(parts.BeamPieces.Select(piece => piece.Body)));
                        }
        }

        private static readonly SteelFrame Sketch = SteelFrameTestKit.Sketch();

        public static TheoryData<string, SteelFrame> Wrong => new TheoryData<string, SteelFrame>
        {
            { "Al marco le faltan datos", new SteelFrame() },
            { "Al marco le faltan datos", Sketch.Side(true, side => side with { Joint = null }) },
            { "Al marco le faltan datos", Sketch.Side(true, side => side with { Joint = side.Joint with { Kind = K.Seat } }) },
            { "Columna B: el perfil «NO» no está en el catálogo", Sketch.Side(true, side => side with { Column = side.Column with { SectionId = "NO" } }) },
            { "Columna A: en un marco va un IPR (W), un S o un HSS", Sketch.Side(false, side => side with { Column = SteelFrameEditing.ColumnOf(SteelColumnTestKit.C10, SteelFrameTestKit.Catalog) }) },
            { "Viga: en un marco va un IPR (W) o un S", Sketch.WithBeam(SteelFrameEditing.BeamOf(SteelColumnTestKit.Hss)) },
            { "Viga: el perfil «» no está", Sketch.WithBeam(SteelFrameEditing.BeamOf(" ")) },
            { "El claro no puede pasar de", Sketch with { Span = 1e6 } },
            { "El claro no puede pasar de", Sketch with { Span = double.NaN } },
            { "El alto no puede pasar de", Sketch with { Height = -1 } },
            { "Entre las columnas quedan 47 7/8\": el claro es muy corto, hacen falta 48\".", Sketch with { Span = 60 } },
            { "Bajo la viga y sus uniones quedan 23\": el marco es muy bajo, hacen falta 24\".", Sketch with { Height = 54 } },
            { "Unión A: el cartabón es más largo que media viga.", Sketch.Joint(joint => joint with { EndPlate = joint.EndPlate with { Haunch = joint.EndPlate.Haunch with { Along = 111 } } }) },
            { "Unión B: los espesores van de 0.01 a", Sketch.Side(true, side => side with { Joint = side.Joint with { StiffenerThickness = 0 } }) },
            { "Unión A: el diámetro de los barrenos va de 0.05 a 12 in.", Sketch.Joint(joint => joint with { EndPlate = joint.EndPlate with { HoleDiameter = 13 } }) },
            { "Unión A: la holgura va de 0 a 12 in.", SteelFrameTestKit.Sketch(K.Seat).Joint(joint => joint with { Gap = -1 }) },
            { "Unión A: el ángulo «NO» no está en el catálogo", SteelFrameTestKit.Sketch(K.Seat).Joint(joint => joint with { Seat = joint.Seat with { SectionId = "NO" } }) },
            { "Unión A: el ángulo «W» no está en el catálogo", SteelFrameTestKit.Sketch(K.WebAngles).Joint(joint => joint with { Angles = joint.Angles with { SectionId = "W" } }) },
            { "Unión A: las filas y los cartabones van de 1 a", SteelFrameTestKit.Sketch(K.Bracket).Joint(joint => joint with { Bracket = joint.Bracket with { Ribs = 0 } }) },
            { "Unión A: el vuelo va de 0 a", SteelFrameTestKit.Sketch(K.OverPlates).Joint(joint => joint with { Over = joint.Over with { Overhang = -2 } }) },
            { "Unión A: el lugar de los barrenos no se puede dibujar.", SteelFrameTestKit.Sketch(K.FlangePlates).Joint(joint => joint with { FlangePlates = joint.FlangePlates with { Pitch = 0 } }) },
            { "Columna A: arriba de la viga sigue de 0 a", Sketch.Side(false, side => side with { Top = new SteelFrameTop(-1) }) },
            { "Columna A: arriba de la viga sigue de 0 a", Sketch.Side(false, side => side with { Top = new SteelFrameTop(null) }) },
            { "Columna B: la posición del perfil no es una de las que se dibujan.", Sketch.Side(true, side => side with { Column = side.Column with { Rotation = 45 } }) },
            // What a joint puts on its pieces is of the joint: the user made no group of stiffeners.
            { "Unión A: la columna sigue muy poco arriba de la viga: no cabe su atiesador de arriba.", Sketch.Both(side => side with { Top = new SteelFrameTop(0) }) },
            { "Unión B: la columna sigue muy poco arriba de la viga: no cabe su atiesador de arriba.", SteelFrameTestKit.Sketch(K.FlangePlates).Side(true, side => side with { Joint = side.Joint with { FlangePlates = side.Joint.FlangePlates with { Shim = 12 } } }) },
            { "Unión A: su atiesador de abajo no cabe en la columna: hazlo más delgado.", SteelFrameTestKit.Sketch(K.EndPlate).WithBeam(SteelFrameEditing.BeamOf("AISC-S-S3X5_7")).Both(side => side with { Top = new SteelFrameTop(null, 0.25), Joint = side.Joint with { StiffenerThickness = 6 } }) },
            { "Unión A: sus atiesadores en la viga: se enciman", With(K.OverPlates, joint => joint with { StiffenerThickness = 6 }, "AISC-W-W4X13") },
            { "Unión A: el asiento es muy corto para atornillarlo a la columna.", SteelFrameTestKit.Sketch(K.Seat).Joint(joint => joint with { Seat = joint.Seat with { IsBolted = true, Length = 3 } }) },
            { "Viga: las dos placas de apoyo se enciman", SteelFrameTestKit.Sketch(K.OverPlates).Joint(joint => joint with { Over = joint.Over with { Bearing = joint.Over.Bearing with { Along = 239 } } }) },
        };

        [Theory]
        [MemberData(nameof(Wrong))]
        public void WhatCannotBeMadeIsAnError(string expected, SteelFrame frame)
        {
            var errors = frame.Errors();
            if (expected.Contains("«»", StringComparison.Ordinal)) Assert.Equal("Al marco le faltan datos: elige sus columnas, su viga y sus uniones.", Assert.Single(errors));
            else Assert.True(errors.Count > 0 && errors[0].StartsWith(expected, StringComparison.Ordinal), string.Join(" | ", errors));
            Assert.Throws<InvalidOperationException>(() => SteelFrameBom.Build(frame, SteelFrameTestKit.Catalog));
        }

        // No measure of a joint goes by without being looked at: what is not one, or is out of every range, is an error of its joint and the frame is not made.
        [Fact]
        public void EveryMeasureOfAJointIsLookedAt()
        {
            static object Copy(object record) => record.GetType().GetMethod("<Clone>$").Invoke(record, null);
            static bool IsMeasure(System.Reflection.PropertyInfo property) => property.CanWrite && (property.PropertyType == typeof(double) || property.PropertyType == typeof(double?));
            var seen = 0;

            // The joint with that value in one of its measures, at any depth.
            IEnumerable<(string Name, object Changed)> Changes(object part, double value)
            {
                foreach (var property in part.GetType().GetProperties().Where(property => property.CanWrite))
                    if (IsMeasure(property))
                    {
                        var copy = Copy(part);
                        property.SetValue(copy, value);
                        yield return (property.Name, copy);
                    }
                    else if (property.PropertyType.IsClass && property.PropertyType != typeof(string) && property.GetValue(part) is { } inner)
                        foreach (var (name, changed) in Changes(inner, value))
                        {
                            var copy = Copy(part);
                            property.SetValue(copy, changed);
                            yield return (property.Name + "." + name, copy);
                        }
            }

            foreach (var kind in SteelFrameTestKit.Kinds)
                foreach (var value in new[] { double.NaN, double.PositiveInfinity, 1e6, -1 })
                {
                    var joint = SteelFrameJoints.New(kind);
                    if (joint.Over != null) joint = joint with { Over = joint.Over with { CapGusset = new SteelFrameCapGusset(6, 0.5) } };
                    foreach (var (name, changed) in Changes(joint, value))
                    {
                        seen++;
                        var errors = SteelFrameTestKit.Sketch(kind).Side(false, side => side with { Joint = (SteelFrameJoint)changed }).Errors();
                        Assert.True(errors.Count > 0 && errors.All(error => error.StartsWith("Unión A: ", StringComparison.Ordinal)), kind + " " + name + " " + value + ": " + string.Join(" | ", errors));
                    }
                }

            Assert.True(seen > 200, seen.ToString());
        }

        private static SteelFrame With(K kind, Func<SteelFrameJoint, SteelFrameJoint> change = null, string column = null) => SteelFrameTestKit.Sketch(kind).Joint(change ?? (joint => joint))
            .Both(side => column == null ? side : side with { Column = SteelFrameEditing.ColumnOf(column, SteelFrameTestKit.Catalog) });

        public static TheoryData<string, SteelFrame> WorthALook => new TheoryData<string, SteelFrame>
        {
            { "Las dos uniones dejan girar a la viga: el marco no se sostiene solo de lado.", With(K.ShearTab) },
            { "La unión derecha deja girar a la viga: de lado, el marco depende de la otra unión y de las bases.", Sketch.Side(true, side => side with { Joint = SteelFrameJoints.New(K.Seat) }) },
            { "Sobre la columna y con tornillos afuera de ella, la unión puede ser rígida o no", With(K.OverPlates, joint => joint with { Over = joint.Over with { Bolts = SteelFrameBolts.Both } }) },
            { "Los cartabones se comen más de la mitad del claro.", Sketch.Joint(joint => joint with { EndPlate = joint.EndPlate with { Haunch = joint.EndPlate.Haunch with { Along = 16 } } }) with { Span = 62 } },
            { "Abajo quedan 69\" libres: una persona no pasa de pie.", Sketch with { Height = 100 } },
            { "Las columnas miden 506\": más de 40 ft, quizá haga falta empalmarlas.", Sketch with { Height = 500 } },
            { "Viga: 20 11/16\" de peralte es poco para 587 7/8\" de claro: la regla de claro entre 24 da 24 1/2\".", Sketch with { Span = 600 } },
            { "Viga: pasa de 40 ft: quizá haga falta empalmarla.", Sketch with { Span = 600 } },
            { "Viga: la plantilla la trae acostada: en el marco va de pie.", Sketch.WithBeam(SteelFrameEditing.BeamOf(SteelBeamTestKit.W21) with { Rotation = 90 }) },
            { "Uniones A y B: esta unión deja girar a la viga: con ella el marco no se sostiene solo de lado", With(K.WebAngles) },
            { "Uniones A y B: la columna es un tubo: no hay por dónde apretar la tuerca.", With(K.EndPlate, column: SteelColumnTestKit.Hss) },
            { "Uniones A y B: los barrenos quedan junto al alma de la columna: no entra la tuerca.", Sketch.Joint(joint => joint with { EndPlate = joint.EndPlate with { Gage = 1.5 } }) },
            { "Uniones A y B: los barrenos quedan a menos de 1 1/2 diámetros de la orilla del patín de la columna.", Sketch.Joint(joint => joint with { EndPlate = joint.EndPlate with { Gage = 11 } }) },
            { "Uniones A y B: los barrenos van muy juntos: sepáralos más.", Sketch.Joint(joint => joint with { EndPlate = joint.EndPlate with { Pitch = 1 } }) },
            { "Uniones A y B: la placa sube más que la columna: deja más columna arriba de la viga.", With(K.EndPlate, joint => joint with { EndPlate = joint.EndPlate with { Above = 8 } }) },
            { "Uniones A y B: el cartabón es más alto que largo: revisa sus medidas.", Sketch.Joint(joint => joint with { EndPlate = joint.EndPlate with { Haunch = joint.EndPlate.Haunch with { Along = 5 } } }) },
            { "Uniones A y B: el cartabón queda casi plano y su placa sale muy larga: revisa sus medidas.", Sketch.Joint(joint => joint with { EndPlate = joint.EndPlate with { Haunch = joint.EndPlate.Haunch with { Along = 12, Tall = 2.5 } } }) },
            { "Unión A: sin atiesadores en la columna: solo si quien calcula dice que su patín y su alma alcanzan.", Sketch.Side(false, side => side with { Joint = side.Joint with { StiffenerThickness = null } }) },
            { "Uniones A y B: las placas miden 14\" de ancho y el patín de la columna 12\".", With(K.FlangePlates, joint => joint with { FlangePlates = joint.FlangePlates with { Width = 14 } }) },
            { "Uniones A y B: los primeros barrenos quedan muy cerca de la punta de la viga.", With(K.FlangePlates, joint => joint with { FlangePlates = joint.FlangePlates with { FromColumn = 1 } }) },
            { "Uniones A y B: la columna es un tubo: su pared recibe todo lo que jalan las placas.", With(K.FlangePlates, column: SteelColumnTestKit.Hss) },
            { "Uniones A y B: el ángulo de arriba no cabe: ahí termina la columna.", With(K.Bracket).Both(side => side with { Top = new SteelFrameTop(null, 0.5) }) },
            { "Uniones A y B: el ángulo de arriba no cabe: ahí termina la columna.", With(K.Seat).Both(side => side with { Top = new SteelFrameTop(2) }) },
            { "Uniones A y B: sin el ángulo de arriba, algo más tiene que evitar que la viga se voltee.", With(K.Seat, joint => joint with { Seat = joint.Seat with { HasTopAngle = false } }) },
            { "Uniones A y B: con los tornillos entre los patines, esta unión se suele tomar como una que deja girar a la viga", With(K.OverPlates) },
            { "Uniones A y B: sin atiesadores en el alma de la viga: ahí se apoya en la columna.", With(K.OverPlates, joint => joint with { StiffenerThickness = null }) },
            { "Uniones A y B: la columna se sale de la tapa.", With(K.OverPlates, joint => joint with { Over = joint.Over with { CapAlong = 10 } }) },
            { "Uniones A y B: la columna es un tubo: adentro no hay cómo apretar la tuerca.", With(K.OverFlange, joint => joint with { Over = joint.Over with { Bolts = SteelFrameBolts.Inside, InnerSpacing = 3, Gage = 3.5 } }, SteelColumnTestKit.Hss) },
            { "Uniones A y B: la placa de apoyo es más corta que el peralte de la columna", With(K.OverPlates, joint => joint with { Over = joint.Over with { Bearing = joint.Over.Bearing with { Along = 8 } } }) },
            { "Uniones A y B: los barrenos quedan pegados al patín de la viga: la tuerca choca con él o con su soldadura.", With(K.OverPlates, joint => joint with { Over = joint.Over with { Gage = 7 } }) },
            { "Uniones A y B: la tapa casi no sobresale de la columna: no hay dónde poner los cartabones.", With(K.OverPlates, joint => joint with { Over = joint.Over with { CapGusset = new SteelFrameCapGusset(6, 0.5) } }) },
            { "Uniones A y B: la placa de apoyo pasa de la punta de la viga: dale más vuelo, o hazla más corta.", With(K.OverPlates, joint => joint with { Over = joint.Over with { Overhang = 0 } }) },
            { "Uniones A y B: los barrenos de afuera quedan en la punta de la viga, o más allá: dale más vuelo.", With(K.OverFlange, joint => joint with { Over = joint.Over with { Overhang = 0 } }, SteelColumnTestKit.Hss) },
            { "Uniones A y B: los primeros barrenos quedan muy cerca de la punta de la viga.", With(K.Bracket, joint => joint with { Gap = 12 }) },
            { "Uniones A y B: en el patín de la viga, 2 barrenos quedan fuera del largo del perfil.", With(K.Seat, joint => joint with { Seat = joint.Seat with { FromColumn = 0.25 } }) },
            { "Uniones A y B: en el patín de la viga, los barrenos se enciman: sepáralos más.", With(K.Seat, joint => joint with { Seat = joint.Seat with { Gage = 0.5 } }) },
            { "Uniones A y B: en el alma, los barrenos quedan muy cerca de la punta de la viga.", With(K.ShearTab, joint => joint with { Tab = joint.Tab with { FromColumn = 0.25 } }) },
            { "Uniones A y B: los barrenos chocan con la columna: no entra la tuerca.", With(K.OverPlates, joint => joint with { Over = joint.Over with { Bolts = SteelFrameBolts.Outside, OuterSpacing = 13 } }) },
            { "Uniones A y B: los barrenos quedan a menos de 1 1/2 diámetros de la orilla de la tapa.", With(K.OverPlates, joint => joint with { Over = joint.Over with { CapAcross = 10 } }) },
            { "Uniones A y B: los barrenos quedan a menos de 1 1/2 diámetros de la orilla de la placa de apoyo.", With(K.OverPlates, joint => joint with { Over = joint.Over with { Bearing = joint.Over.Bearing with { Across = 10 } } }) },
            { "Uniones A y B: los barrenos quedan fuera del patín de la viga.", With(K.OverFlange, joint => joint with { Over = joint.Over with { Gage = 8 } }) },
            { "Uniones A y B: los barrenos quedan junto a un cartabón de la tapa: no entra la tuerca.", With(K.OverFlange, joint => joint with { Over = joint.Over with { Bolts = SteelFrameBolts.Outside, Gage = 1.25, CapAlong = 22, CapGusset = new SteelFrameCapGusset(6, 0.5) } }) },
            { "Uniones A y B: los barrenos de los patines van muy juntos: sepáralos más.", With(K.FlangePlates, joint => joint with { FlangePlates = joint.FlangePlates with { Rows = 3, Pitch = 1 } }) },
            { "Uniones A y B: los barrenos quedan a menos de 1 1/2 diámetros de la orilla de las placas.", With(K.FlangePlates, joint => joint with { FlangePlates = joint.FlangePlates with { Width = 5, Gage = 4 } }) },
            { "Uniones A y B: la placa de arriba queda más alta que la columna: deja más columna arriba de la viga.", With(K.FlangePlates, joint => joint with { StiffenerThickness = null }).Both(side => side with { Top = new SteelFrameTop(0.25) }) },
            { "Uniones A y B: hay barrenos pegados a un patín de la viga: no entra la tuerca.", With(K.EndPlate, joint => joint with { EndPlate = joint.EndPlate with { Above = 0.5, Below = 0.5 } }).WithBeam(SteelFrameEditing.BeamOf("AISC-W-W14X730")) }, // flush, and its first row on a flange of 4 7/8"
            { "Uniones A y B: hay barrenos pegados a un patín de la viga: no entra la tuerca.", With(K.EndPlate, joint => joint with { EndPlate = joint.EndPlate with { Above = 2.5, HoleDiameter = 2 } }) },
            { "Uniones A y B: los barrenos quedan junto al alma de la viga: no entra la tuerca.", With(K.EndPlate, joint => joint with { EndPlate = joint.EndPlate with { Gage = 1.5 } }) },
            { "Uniones A y B: la placa sube más que la columna: haz que la columna siga arriba de la viga, o baja la placa.", With(K.EndPlate).Both(side => side with { Top = new SteelFrameTop(null, 0.5) }) },
            { "Uniones A y B: los atiesadores quedan muy juntos: no cabe la soldadura.", With(K.EndPlate).WithBeam(SteelFrameEditing.BeamOf("AISC-S-S3X5_7")) },
            { "Uniones A y B: sus barrenos se enciman con los troqueles del grupo 1 de la columna.", With(K.EndPlate).Both(side => side with { Column = side.Column with { HoleGroups = new[] { new SteelColumnHoleGroup { Place = SteelColumnPlace.FirstAndSecond, Diameter = 1, Across = 2, Gage = 5.5, Rows = 30, Pitch = 4, At = 20 } } } }) },
            { "Uniones A y B: los barrenos quedan a menos de 1 1/2 diámetros de la orilla del patín de la columna.", Sketch.Joint(joint => joint with { EndPlate = joint.EndPlate with { Gage = 9.6 } }) },
            { "Bases A y B: la columna no lleva placa base.", Sketch.Both(side => side with { Column = side.Column with { Base = null, Gussets = Array.Empty<SteelColumnGusset>() } }) },
        };

        [Theory]
        [MemberData(nameof(WorthALook))]
        public void WhatIsWorthALookIsSaidAndStillDrawn(string expected, SteelFrame frame)
        {
            Assert.Empty(frame.Errors());
            Assert.True(frame.Notices().Any(notice => notice.StartsWith(expected, StringComparison.Ordinal)), string.Join(" | ", frame.Notices()));
        }

        // «Vuelo» in 0 ends flush with the column, whatever the column, the beam and the way of holding it; and the holes of a joint may miss the beam, with a notice.
        [Fact]
        public void ABeamThatEndsFlushWithItsColumnIsDrawn()
        {
            foreach (var kind in new[] { K.OverPlates, K.OverFlange })
                foreach (var column in new[] { SteelColumnTestKit.W12, SteelColumnTestKit.Hss, "AISC-W-W8X31", "AISC-HSS-RECT-HSS10X10X_375" })
                    foreach (var bolts in Enum.GetValues<SteelFrameBolts>())
                        foreach (var overhang in new[] { 0, 0.25, 1, 3 })
                        {
                            var frame = With(kind, joint => joint with { Over = joint.Over with { Bolts = bolts, Overhang = overhang } }, column);
                            Assert.Empty(frame.Errors());
                            var (side, beam) = (frame.Parts().Left, frame.Parts().Beam);
                            Assert.Equal(side.Axis - side.Half - overhang, side.Tip, 9);
                            // Its bearing plate is centered on the column, also past the tip.
                            if (kind == K.OverPlates) Assert.Equal(side.Axis, side.Tip + (beam.PlateAt(false).Box.MinX + beam.PlateAt(false).Box.MaxX) / 2, 9);
                            foreach (var hole in beam.GroupHoles.Where(hole => hole.X < 40)) Assert.Contains(side.CapHoles, cap => Math.Abs(side.Axis + cap.X - side.Tip - hole.X) < 1e-9);
                        }
        }

        [Fact]
        public void NoNoticeOrErrorHasAWordThatDoesNotExist()
        {
            var frame = SteelFrameTestKit.Sketch(K.FlangePlates).WithBeam(SteelFrameEditing.BeamOf(SteelBeamTestKit.W21) with
            {
                Stiffeners = new[] { new SteelBeamStiffener { From = SteelBeamFrom.LeftEnd, At = 2, Count = 40, Spacing = 1, Thickness = 0.5, Clip = 0.75 } },
            });
            Assert.Contains(frame.Notices(), notice => notice.Contains("barrenos quedan junto a un atiesador", StringComparison.Ordinal));
            Assert.DoesNotContain(frame.Notices(), notice => notice.Contains("barrenoes", StringComparison.Ordinal));
        }

        [Fact]
        public void TwoColumnsForOtherAnchorsAreTwoPieces()
        {
            static SteelFrameSide Anchored(SteelFrameSide side, double diameter) => side with { Base = new SteelFrameBase(side.Column.Base with { AnchorDiameter = diameter, HoleDiameter = 2 }, null) };
            var frame = Sketch.Both(side => Anchored(side, 1));
            Assert.Equal(new[] { 2, 1 }, SteelFrameBom.Build(frame, SteelFrameTestKit.Catalog).Components.Select(component => component.Quantity));
            var components = SteelFrameBom.Build(frame.Side(true, side => Anchored(side, 1.25)), SteelFrameTestKit.Catalog).Components;
            Assert.Equal(new[] { 1, 1, 1 }, components.Select(component => component.Quantity));
            Assert.Equal(new[] { true, false }, components.Take(2).Select(component => component.Pieces.Any(piece => piece.Description.Contains("para ancla de 1\"", StringComparison.Ordinal))));
        }

        // The clear height is the one of the beam; the cap goes down a little more, only by the column.
        [Theory]
        [InlineData(K.HaunchPlate, 0)]
        [InlineData(K.OverPlates, 1.25)]
        [InlineData(K.OverFlange, 0.75)]
        public void HowMuchTheCapGoesDownIsKnown(K kind, double expected)
        {
            Assert.Equal(expected, SteelFrameTestKit.Sketch(kind).Parts().CapsUnder, 9);
            if (expected == 0) return;
            Assert.Equal(0, With(kind, joint => joint with { Over = joint.Over with { CapGusset = new SteelFrameCapGusset(6, 0.5) } }).Parts().CapsUnder);
            Assert.Equal(0, With(kind, joint => joint with { Over = joint.Over with { CapAlong = 10 } }).Parts().CapsUnder);
        }

        // The anchors by the web and out of the flanges, on a plate that has room for them there.
        [Theory]
        [InlineData(22, 22)]
        [InlineData(16, 21)]
        [InlineData(14, 21)]
        public void TheAnchorsGoWhereItIsAsked(double width, double expected)
        {
            var section = Sketch.Parts().Left.Section;
            var own = new SteelFrameBase(new SteelColumnBasePlate { Width = width, Depth = width, Thickness = 1, AnchorDiameter = 1, AnchorsAcross = 2, AnchorsDeep = 2, EdgeX = 2, EdgeZ = 2 }, null);
            var inside = SteelFrameEditing.WithAnchors(own, section, true);
            Assert.True(SteelFrameEditing.AreAnchorsInside(inside.Plate, section));
            // By the web: its washer goes from the web and from the inner face of the flange.
            Assert.InRange(width / 2 - inside.Plate.EdgeZ, section.WebThickness / 2 + 1, section.WebThickness / 2 + 3);
            Assert.InRange(width / 2 - inside.Plate.EdgeX, 1.25, section.Width / 2 - section.FlangeThickness - 1);
            var outside = SteelFrameEditing.WithAnchors(inside, section, false);
            Assert.False(SteelFrameEditing.AreAnchorsInside(outside.Plate, section));
            Assert.Equal((expected, 2.5, 2.5), (outside.Plate.Width, outside.Plate.EdgeX, outside.Plate.EdgeZ));
            Assert.Empty(Sketch.Both(side => side with { Base = outside }).Notices().Where(notice => notice.Contains("rondana", StringComparison.Ordinal)));
        }

        // Where a plate goes over the beam, and what pulls is in front of its middle.
        [Fact]
        public void TheStiffenersAreInFrontOfThePlatesAndOfTheFlanges()
        {
            var frame = SteelFrameTestKit.Sketch(K.FlangePlates);
            var (side, plates) = (frame.Parts().Left, frame.Parts().Left.Joint.FlangePlates);
            Assert.Equal(new[] { 144 - 20.7 - plates.Thickness / 2, 144 + plates.Shim + plates.Thickness / 2 }.Select(at => Math.Round(at, 9)), side.StiffenerHeights.Select(at => Math.Round(at, 9)));
            var haunched = Sketch.Parts().Left; // in front of the plate that closes the haunch, at its foot
            Assert.Equal(Math.Round(144 - 20.7 - haunched.Joint.EndPlate.Haunch.Tall - haunched.EndPlate.HaunchPlateTall / 2, 9), Math.Round(haunched.StiffenerHeights[0], 9));
            var end = SteelFrameTestKit.Sketch(K.EndPlate).Parts();
            Assert.Equal(new[] { 144 - 20.7 + end.Beam.Section.FlangeThickness / 2, 144 - end.Beam.Section.FlangeThickness / 2 }.Select(at => Math.Round(at, 9)), end.Left.StiffenerHeights.Select(at => Math.Round(at, 9)));
        }

        // The row past the beam and the first one under its flange are as far from it.
        [Fact]
        public void TheRowsByTheUpperFlangeAreAsFarFromIt()
        {
            var parts = SteelFrameTestKit.Sketch(K.EndPlate).Parts();
            var (plate, rows, flange) = (parts.Left.Joint.EndPlate, parts.Left.EndPlate.Rows, parts.Beam.Section.FlangeThickness);
            Assert.True(plate.Above >= 2.5);
            Assert.Equal(1.5, rows[0]);
            Assert.Equal(plate.Above - rows[0], rows[1] - plate.Above - flange, 9);
        }

        [Fact]
        public void APersonGoesUnderTheirHeight()
        {
            var frame = SteelFrameTestKit.Sketch(K.ShearTab) with { HeightMode = SteelFrameHeightMode.Clear, Height = 78 };
            Assert.DoesNotContain(frame.Notices(), notice => notice.Contains("una persona no pasa de pie", StringComparison.Ordinal));
            Assert.Contains((frame with { Height = 77 }).Notices(), notice => notice.Contains("una persona no pasa de pie", StringComparison.Ordinal));
        }

        // Of the groups of the beam, only the ones that are over each other are said, by their number; with the ones of a joint, by the joint.
        [Fact]
        public void TheGroupsThatAreOverEachOtherAreNamed()
        {
            static SteelBeamHoleGroup Group(double at) => new SteelBeamHoleGroup { Place = SteelBeamHolePlace.Web, Diameter = 1, Rows = 2, RowSpacing = 6, From = SteelBeamFrom.LeftEnd, At = at };
            var notices = SteelFrameTestKit.Sketch(K.ShearTab).WithBeam(SteelFrameEditing.BeamOf(SteelBeamTestKit.W21) with { HoleGroups = new[] { Group(60), Group(60.25), Group(90) } }).Notices();
            Assert.Contains("Viga: troqueles 1: se enciman con los del grupo 2.", notices);
            Assert.Contains("Viga: troqueles 2: se enciman con los del grupo 1.", notices);
            Assert.DoesNotContain(notices, notice => notice.StartsWith("Viga: troqueles 3", StringComparison.Ordinal));
        }

        // The least room there has to be is enough, to the hair.
        [Fact]
        public void TheLeastRoomIsEnough()
        {
            var frame = SteelFrameTestKit.Sketch(K.ShearTab) with { SpanMode = SteelFrameSpanMode.Faces, Span = 48, HeightMode = SteelFrameHeightMode.Clear, Height = 24 };
            Assert.Empty(frame.Errors());
            Assert.Single((frame with { Span = 47.9 }).Errors());
            Assert.Single((frame with { Height = 23.9 }).Errors());
        }

        // An end plate flush with the beam has all its rows between the flanges, 3" from the edges of the beam.
        [Fact]
        public void TheRowsOfAFlushPlateAreInsideTheBeam()
        {
            var parts = SteelFrameTestKit.Sketch(K.EndPlate).Joint(joint => joint with { EndPlate = joint.EndPlate with { Above = 0.5, Below = 0.5 } }).Parts();
            var shape = parts.Left.EndPlate;
            Assert.Equal((21.7, 3.5, 18.2), (Math.Round(shape.Height, 9), Math.Round(shape.Rows[0], 9), Math.Round(shape.Rows[^1], 9)));
            Assert.All(shape.Rows.Zip(shape.Rows.Skip(1), (one, next) => next - one), apart => Assert.True(apart >= 2 - 1e-9));
        }

        [Fact]
        public void AColumnOfFortyFeetHasNothingToSay() => Assert.DoesNotContain((Sketch with { Height = 474 }).Notices(), notice => notice.Contains("más de 40 ft", StringComparison.Ordinal));

        // The same beam has the same mark wherever its frame holds it: higher, or on columns of another depth.
        [Fact]
        public void TheMarkOfTheBeamIsOfTheBeamAndNotOfItsPlace()
        {
            foreach (var kind in SteelFrameTestKit.Kinds)
            {
                var frame = SteelFrameTestKit.Sketch(kind);
                string MarkOf(SteelFrame one) => SteelFrameBom.Build(one, SteelFrameTestKit.Catalog).Components[^1].ProfileId;
                Assert.StartsWith(frame.Parts().Beam.Section.Designation + "-", MarkOf(frame), StringComparison.Ordinal);
                Assert.Equal(MarkOf(frame), MarkOf(frame with { Height = 180 }));
                Assert.NotEqual(MarkOf(frame), MarkOf(frame with { Span = frame.Span + 12 }));
            }
        }

        [Fact]
        public void AHaunchAsTallAsItIsLongHasNothingToSay() =>
            Assert.DoesNotContain(Sketch.Joint(joint => joint with { EndPlate = joint.EndPlate with { Haunch = joint.EndPlate.Haunch with { Along = 10, Tall = 10 } } }).Notices(), notice => notice.Contains("más alto que largo", StringComparison.Ordinal));

        // The plate over the beam, of its own or of one piece with the cap, and what fills the room between it and the beam.
        [Fact]
        public void ThePlatesOfTheFlangesAreWhereTheyAreBolted()
        {
            static (double, double) Along(IEnumerable<SteelColumnPiece> pieces, Func<SteelPoint, double> of) => (Math.Round(pieces.SelectMany(piece => piece.Base).Min(of), 6), Math.Round(pieces.SelectMany(piece => piece.Base).Max(of), 6));
            foreach (var top in new[] { new SteelFrameTop(6), new SteelFrameTop(null, 0.5) })
            {
                var parts = SteelFrameTestKit.Sketch(K.FlangePlates).Both(side => side with { Top = top }).Parts();
                foreach (var side in parts.Sides)
                {
                    var plates = side.Joint.FlangePlates;
                    double Out(double from) => side.Face + side.Towards * from;
                    (double, double) Between(double one, double other) => (Math.Round(Math.Min(one, other), 6), Math.Round(Math.Max(one, other), 6));
                    var under = side.Pieces.Single(piece => piece.Kind == SteelColumnPieceKind.Tab && piece.Drills.Count == 2 * plates.Rows && piece.Base[0].Y < 144);
                    Assert.Equal((144 - 20.7 - plates.Thickness, plates.Thickness), (Math.Round(under.Base[0].Y, 6), Math.Round(under.Along.Y, 6))); // against the lower flange
                    var over = side.Pieces.Where(piece => (piece.Kind == (side.IsCapExtended ? SteelColumnPieceKind.Cap : SteelColumnPieceKind.Tab)) && piece.Base.All(point => point.Y >= 144)).ToArray();
                    Assert.Equal(top.GoesOn ? 1 : 2, over.Length);
                    Assert.Equal(Between(top.GoesOn ? Out(0) : Out(-side.Section.Width / 2 - side.Cap.Width / 2), Out(SteelFrameJoints.LengthOf(plates))), Along(over, point => point.X));
                    Assert.Equal(Between(-plates.Width.Value / 2, plates.Width.Value / 2), Along(over.TakeLast(1), point => point.Z));
                    Assert.Equal(2 * plates.Rows, over.Sum(piece => piece.Drills.Count));
                    var shim = parts.BeamPieces.Single(piece => piece.Kind == SteelColumnPieceKind.Shim && piece.Of == (side.IsRight ? 1 : 0));
                    Assert.Equal(Between(Out(0.75), Out(SteelFrameJoints.LengthOf(plates))), Along(new[] { shim }, point => point.X)); // 1/4" from the end of the beam, that is 1/2" from the column
                    var wide = Math.Min(plates.Width.Value, parts.Beam.Section.Width) / 2;
                    Assert.Equal(Between(-wide, wide), Along(new[] { shim }, point => point.Z)); // on the flange, and under the plate
                }
            }
        }

        // The shim starts past the end of the beam, however far the beam stays from its column.
        [Fact]
        public void TheShimStartsWhereTheBeamDoes()
        {
            var parts = SteelFrameTestKit.Sketch(K.FlangePlates).Joint(joint => joint with { Gap = 1.5 }).Parts();
            var shims = parts.BeamPieces.Where(piece => piece.Kind == SteelColumnPieceKind.Shim).ToArray();
            Assert.Equal(2, shims.Length);
            foreach (var side in parts.Sides)
                Assert.Contains(shims, shim => Math.Abs(shim.Base.Min(point => side.Towards * (point.X - side.Face)) - 1.75) < 1e-9);
        }

        // The cap that is offered covers the column and has a hole and a half past its bolts.
        [Fact]
        public void TheCapOfABeamThatGoesOverCoversTheColumnAndItsHoles()
        {
            foreach (var kind in new[] { K.OverPlates, K.OverFlange })
                foreach (var column in new[] { SteelColumnTestKit.W12, SteelColumnTestKit.Hss, "AISC-W-W8X31" })
                {
                    var side = With(kind, column: column).Parts().Left;
                    Assert.True(side.Joint.Over.CapAcross >= Math.Max(side.Section.Deep, side.Joint.Over.Gage.Value + 3) - 1e-9);
                    Assert.True(side.Joint.Over.CapAlong >= side.Section.Width);
                    Assert.Equal((side.Joint.Over.CapAlong, side.Joint.Over.CapAcross), (side.Cap.Width, side.Cap.Depth));
                }
        }

        // The cap of a joint is counted by the joint, once; the one of the column, by the column.
        [Fact]
        public void EveryCapIsCountedOnce()
        {
            foreach (var kind in SteelFrameTestKit.Kinds)
                foreach (var top in new[] { new SteelFrameTop(6), new SteelFrameTop(null, 0.5) })
                {
                    var pieces = SteelFrameBom.Build(SteelFrameTestKit.Sketch(kind).Both(side => side with { Top = top }), SteelFrameTestKit.Catalog).Components[0].Pieces;
                    Assert.Equal(1, pieces.Where(piece => piece.Description.StartsWith("Tapa", StringComparison.Ordinal)).Sum(piece => piece.Quantity));
                }
        }

        [Fact]
        public void TheGussetsOfTheCapHaveWhereToGo()
        {
            var side = SteelFrameTestKit.Sketch(K.OverPlates).Parts().Left;
            var over = SteelFrameEditing.WithCapGusset(side.Side.Joint.Over, side.Joint, side.Section);
            Assert.Equal(21, over.CapAlong);
            var frame = With(K.OverPlates, joint => joint with { Over = over });
            Assert.DoesNotContain(frame.Notices(), notice => notice.Contains("cartabones", StringComparison.Ordinal));
            Assert.Equal(4.125, frame.Parts().Left.CapGussetAlong);

            // One that already goes past the column at least 2 1/2" stays.
            var wide = side.Side.Joint.Over with { CapAlong = side.Section.Width + 5 };
            Assert.Equal(wide.CapAlong, SteelFrameEditing.WithCapGusset(wide, SteelFrameJoints.Resolve(side.Side.Joint with { Over = wide }, side.Section, frame.Parts().Beam.Section, side.Own.Cap), side.Section).CapAlong);
        }

        [Fact]
        public void TheTwoWaysOverTheColumnKeepWhatTheyShare()
        {
            var plates = SteelFrameJoints.New(K.OverPlates) with { StiffenerThickness = 0.75 };
            plates = plates with { Over = plates.Over with { Overhang = 9, CapThickness = 1, Gage = 10 } };
            var flange = SteelFrameJoints.WithKind(plates, K.OverFlange);
            Assert.Equal((9.0, 1.0, (double?)null, 0.75), (flange.Over.Overhang, flange.Over.CapThickness, flange.Over.Gage, flange.StiffenerThickness));
            Assert.Null(flange.Over.Bearing);
            Assert.NotNull(SteelFrameJoints.WithKind(flange, K.OverPlates).Over.Bearing);
            Assert.Equal(SteelFrameJoints.New(K.Seat), SteelFrameJoints.WithKind(plates, K.Seat));
            Assert.Equal(plates, SteelFrameJoints.WithKind(plates, K.OverPlates));
        }
    }
}
