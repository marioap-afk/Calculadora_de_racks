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
using K = RackCad.Application.Systems.SteelFrames.SteelFrameJointKind;

namespace RackCad.Tests
{
    /// <summary>I-88 (ADR-0087): the frame puts a column at each side and a beam between them, as their own pages make them, with the numbers of the approved sketch.</summary>
    public class SteelFramePartsTests
    {
        private const string W10 = "AISC-W-W10X49", W8 = "AISC-W-W8X31", W18 = "AISC-W-W18X35", W12Beam = "AISC-W-W12X26";

        // The three frames of the comparison: two equal columns; two different ones, measured between faces and under the beam; and a tube with a W. The pieces of the last two take a joint each.
        private static SteelFrame Of(int number, K left, K right)
        {
            static SteelColumnContent On(string section) => SteelFrameEditing.ColumnOf(section, SteelFrameTestKit.Catalog);
            if (number == 0) return SteelFrameTestKit.Sketch(left);
            var (one, other, beam) = number == 1 ? (On(W10), On(W8), W12Beam) : (On(SteelColumnTestKit.Hss), SteelFrameTestKit.ColumnC2, W18);
            var frame = SteelFrameTestKit.Of(one, SteelFrameEditing.BeamOf(beam)).Side(true, side => side with { Column = other });
            frame = number == 1 ? frame with { Span = 180, SpanMode = SteelFrameSpanMode.Faces, Height = 120, HeightMode = SteelFrameHeightMode.Clear } : frame with { Span = 300, Height = 160 };
            return frame.Joined(left).Joined(right, true);
        }

        [Theory]
        [InlineData(0, K.HaunchPlate, K.HaunchPlate, 144, 113, 227.65, 226.65, 150, 150)]
        [InlineData(1, K.HaunchPlate, K.EndPlate, 142.5, 120, 179.75, 178.625, 148.5, 148.5)]
        [InlineData(2, K.HaunchPlate, K.EndPlate, 160, 132, 289.7, 288.575, 166, 166)]
        [InlineData(0, K.EndPlate, K.EndPlate, 144, 120.3375, 227.65, 226.4, 150, 150)]
        [InlineData(0, K.FlangePlates, K.FlangePlates, 144, 122.675, 226.9, 226.9, 150, 150)]
        [InlineData(2, K.EndPlate, K.FlangePlates, 160, 139.3, 289.325, 288.7, 166, 166)]
        [InlineData(1, K.FlangePlates, K.Seat, 138.2, 120, 179, 179, 144.2, 144.2)]
        [InlineData(2, K.FlangePlates, K.Seat, 160, 136.3, 288.95, 288.95, 166, 166)]
        [InlineData(0, K.Seat, K.Seat, 144, 117.3, 226.9, 226.9, 150, 150)]
        [InlineData(1, K.Seat, K.Bracket, 141.7, 120, 179, 179, 147.7, 147.7)]
        [InlineData(2, K.Seat, K.Bracket, 160, 132.8, 288.95, 288.95, 166, 166)]
        [InlineData(0, K.Bracket, K.Bracket, 144, 113.8, 226.9, 226.9, 150, 150)]
        [InlineData(1, K.Bracket, K.ShearTab, 141.7, 120, 179, 179, 147.7, 147.7)]
        [InlineData(2, K.Bracket, K.ShearTab, 160, 132.8, 288.95, 288.95, 166, 166)]
        [InlineData(0, K.ShearTab, K.ShearTab, 144, 123.3, 226.9, 226.9, 150, 150)]
        [InlineData(1, K.ShearTab, K.WebAngles, 132.2, 120, 179.5, 179, 138.2, 138.2)]
        [InlineData(2, K.ShearTab, K.WebAngles, 160, 142.3, 289.45, 288.95, 166, 166)]
        [InlineData(0, K.WebAngles, K.WebAngles, 144, 123.3, 227.9, 226.9, 150, 150)]
        [InlineData(1, K.WebAngles, K.OverPlates, 132.2, 120, 194, 193.5, 138.2, 119.5)]
        [InlineData(0, K.OverPlates, K.OverPlates, 144, 123.3, 264.1, 264.1, 122.8, 122.8)]
        [InlineData(1, K.OverPlates, K.OverFlange, 132.2, 120, 210, 210, 119.5, 120)]
        [InlineData(0, K.OverFlange, K.OverFlange, 144, 123.3, 264.1, 264.1, 123.3, 123.3)]
        [InlineData(1, K.OverFlange, K.HaunchPlate, 142.5, 120, 195.875, 195.375, 130.3, 148.5)]
        public void TheMeasuresAreTheOnesOfTheSketch(int number, K left, K right, double top, double clear, double beam, double cut, double heightA, double heightB)
        {
            var frame = Of(number, left, right);
            Assert.Empty(frame.Errors());
            var parts = frame.Parts();
            void Same(double expected, double actual, string what) => Assert.True(Math.Abs(expected - actual) < 0.0501 && Math.Abs(expected - actual) < (what == "clear" ? 0.0501 : 1e-3), what + ": " + expected + " and it is " + actual);
            Same(top, parts.Top, "top");
            Same(clear, parts.Clear, "clear");
            Same(beam, parts.Beam.Beam.Length, "beam");
            Same(cut, parts.Beam.CutLength, "cut");
            Same(heightA, parts.Left.Height, "column A");
            Same(heightB, parts.Right.Height, "column B");
            Same(number == 1 ? 180 : number == 0 ? 240 - 12.1 : 300 - 4 - 6.05, parts.SpanOfFaces, "faces");
            var check = frame.Check();
            Assert.Equal((left, right), (SteelFrameJoints.KindOf(check.Left).Value, SteelFrameJoints.KindOf(check.Right).Value));
        }

        // The columns and the beam of the frame are the ones of their pages, whole and with nothing else: the frame only gives them their length and stands them up.
        [Fact]
        public void TheFrameChangesNothingOfItsPieces()
        {
            var catalog = SteelFrameTestKit.Catalog;
            // The case of the Owner: a column of the drawing with its gussets, its holes and what it has for other beams.
            var column = SteelFrameTestKit.Sketch().Content.Left.Column with { HoleGroups = new[] { new SteelColumnHoleGroup { Place = SteelColumnPlace.Open, Diameter = 0.8125, Across = 2, Rows = 2, Gage = 3.5, Pitch = 3, At = 60, Count = 2, Every = 20 } } };
            var frame = SteelFrameTestKit.Sketch().Both(side => side with { Column = column });
            Assert.Empty(frame.Errors());
            var parts = frame.Parts();
            foreach (var side in parts.Sides)
            {
                Assert.Equal(column with { Arrivals = side.Own.Content.Arrivals }, side.Own.Content);
                var alone = SteelColumnParts.Of(new SteelColumn { Name = "C", Height = side.Height, Content = side.Own.Content }, catalog);
                Assert.Equal(alone.Pieces.Where(piece => piece.Kind != SteelColumnPieceKind.Beam).GroupBy(piece => piece.Kind).Select(same => (same.Key, same.Count(), same.Sum(piece => piece.Drills.Count))),
                    side.Pieces.GroupBy(piece => piece.Kind).Select(same => (same.Key, same.Count(), same.Sum(piece => piece.Drills.Count))));
            }

            Assert.Equal(new SteelBeam { Name = parts.Beam.Beam.Name, Length = parts.Beam.Beam.Length, Content = frame.Content.Beam }, parts.Beam.Beam);
            Assert.Equal((2, 4, 4), (parts.Left.Pieces.Count(piece => piece.Kind == SteelColumnPieceKind.Gusset), parts.Left.Pieces.Count(piece => piece.Kind == SteelColumnPieceKind.Stiffener), parts.Left.Parts.GroupHoles.Count / 2));
        }

        [Fact]
        public void WhatWasAtTheFrontOfATurnedColumnGoesToItsRight()
        {
            // A beam at each side, and the edge of the steel where it arrives: turning the column whole, each beam keeps its place on the steel.
            var column = SteelFrameTestKit.ColumnC2 with
            {
                Base = SteelFrameTestKit.ColumnC2.Base with { MoveX = 1, MoveZ = 2, EdgeX = 2.5, EdgeZ = 3 },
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

        // A column stands with the side it has for a beam towards the one of the frame; one that has none, with a flange or, a tube, with its short wall.
        [Fact]
        public void AColumnStandsWithItsSideForTheBeamTowardsIt()
        {
            var catalog = SteelFrameTestKit.Catalog;
            foreach (var (section, rotation) in new[] { (SteelColumnTestKit.W12, 90), (SteelColumnTestKit.LongHss, 0), (SteelColumnTestKit.LongHss, 90) })
                foreach (var side in SteelFrameTestKit.Bare.Both(side => side with { Column = SteelColumnEditing.WithPosition(SteelFrameEditing.ColumnOf(section, catalog), rotation, false, catalog) }).Parts().Sides)
                {
                    Assert.True(side.Section.Width >= side.Section.Deep - 1e-9);
                    Assert.False(side.Section.Room(side.Face).IsWeb);
                }

            foreach (var face in Enum.GetValues<SteelColumnFace>())
            {
                var column = SteelFrameTestKit.ColumnC2 with { Arrivals = new[] { SteelColumnTestKit.Arrival(face, 6, SteelColumnEditing.BeamOf(SteelBeamTestKit.W21), SteelColumnArrivalKind.ShearTab) with { From = SteelColumnFrom.Top } } };
                var frame = SteelFrameTestKit.Bare.Both(side => side with { Column = column, Above = 40 });
                Assert.Empty(frame.Errors());
                foreach (var side in frame.Parts().Sides)
                {
                    Assert.True(side.SaysAbove);
                    Assert.Equal((6.0, 150.0), (side.Above, side.Height)); // the template says it, and not the frame
                    Assert.Equal(face is SteelColumnFace.Front or SteelColumnFace.Back, side.Section.Room(side.Face).IsWeb);
                    var tab = Assert.Single(side.Pieces, piece => piece.Kind == SteelColumnPieceKind.Tab);
                    Assert.True(tab.Base.All(point => side.Towards * (point.X - side.Axis) > 0));
                }
            }

            // Of several, the one at its right; and with none there, the highest.
            var many = SteelFrameTestKit.ColumnC2 with { Arrivals = new[] { Tab(SteelColumnFace.Front, 100), Tab(SteelColumnFace.Right, 60), Tab(SteelColumnFace.Left, 130) } };
            Assert.Equal(1, SteelFrameTestKit.Bare.Both(side => side with { Column = many }).Parts().Left.Arrival);
            Assert.Equal(1, SteelFrameTestKit.Bare.Both(side => side with { Column = many with { Arrivals = new[] { Tab(SteelColumnFace.Front, 100), Tab(SteelColumnFace.Left, 130) } } }).Parts().Left.Arrival);
            static SteelColumnArrival Tab(SteelColumnFace face, double at) => SteelColumnTestKit.Arrival(face, at, SteelColumnEditing.BeamOf(W12Beam), SteelColumnArrivalKind.ShearTab);
        }

        // The holes that share a bolt, from the solids that are drawn and without what looks at the joints: the same place in two pieces that touch.
        private static (double X, double Y, double Z)[] Holes(IEnumerable<SteelColumnPiece> pieces, Func<SteelPoint, bool> isOut) => pieces.SelectMany(piece => piece.Drills).Where(drill => isOut(drill.Out))
            .Select(drill => (Math.Round(drill.Middle.X, 3), Math.Round(drill.Middle.Y, 3), Math.Round(drill.Middle.Z, 3))).Distinct().ToArray();

        [Fact]
        public void EveryHoleOfTheBeamIsOverAHoleOfItsColumn()
        {
            foreach (var number in new[] { 0, 1, 2 })
                foreach (var left in SteelFrameJoints.All)
                {
                    var right = SteelFrameJoints.All[((int)left + 1) % SteelFrameJoints.All.Count];
                    var (parts, check) = (Of(number, left, right).Parts(), Of(number, left, right).Check());
                    foreach (var side in parts.Sides)
                    {
                        var kind = SteelFrameJoints.KindOf(check.At(side.IsRight)).Value;
                        var where = number + " " + kind + " " + side.Letter;
                        // Only what is by this column.
                        var beam = parts.BeamPieces.Select(piece => piece with { Drills = piece.Drills.Where(drill => Math.Abs(drill.Middle.X - side.Axis) < 40).ToArray() }).ToArray();
                        var column = side.Pieces.Where(piece => piece.Kind is not (SteelColumnPieceKind.BasePlate or SteelColumnPieceKind.Grout)).ToArray();
                        bool Near(double one, double other) => Math.Abs(one - other) < 1.5e-3;
                        void Pair(Func<SteelPoint, bool> way, Func<(double X, double Y, double Z), (double X, double Y, double Z), bool> same, int least)
                        {
                            var (ones, others) = (Holes(beam, way), Holes(column, way));
                            Assert.True(ones.Length >= least, where + ": " + ones.Length);
                            Assert.All(ones, one => Assert.True(others.Any(other => same(one, other)), where + ": the beam at " + one));
                            Assert.All(others, other => Assert.True(ones.Any(one => same(one, other)), where + ": the column at " + other));
                        }

                        if (kind is K.HaunchPlate or K.EndPlate or K.WebAngles) Pair(way => Math.Abs(way.X) > 0.5, (one, other) => Near(one.Y, other.Y) && Near(one.Z, other.Z), 4);
                        if (kind is K.ShearTab or K.FlangePlates) Pair(way => Math.Abs(way.Z) > 0.5, (one, other) => Near(one.X, other.X) && Near(one.Y, other.Y), 3);
                        if (kind is K.Seat or K.Bracket or K.FlangePlates or K.OverPlates or K.OverFlange) Pair(way => Math.Abs(way.Y) > 0.5, (one, other) => Near(one.X, other.X) && Near(one.Z, other.Z), 2);
                    }
                }
        }

        [Fact]
        public void TheOtherColumnIsTheSamePieceTurnedAround()
        {
            foreach (var kind in SteelFrameJoints.All)
            {
                var bom = SteelFrameBom.Build(SteelFrameTestKit.Sketch(kind), SteelFrameTestKit.Catalog);
                Assert.Equal(new[] { (SteelColumnBom.Column, 2), (SteelBeamBom.Beam, 1) }, bom.Components.Select(one => (one.Category, one.Quantity)));
                // And with one thing changed in one of them they are two.
                var other = SteelFrameBom.Build(SteelFrameTestKit.Sketch(kind).Side(true, side => side with { Column = side.Column with { Base = side.Column.Base with { Thickness = 1.5 } } }), SteelFrameTestKit.Catalog);
                Assert.Equal(3, other.Components.Count);
            }
        }

        // Each piece is counted as its own page counts it.
        [Fact]
        public void TheBomIsTheOneOfThePiecesByThemselves()
        {
            var catalog = SteelFrameTestKit.Catalog;
            foreach (var kind in SteelFrameJoints.All)
            {
                var parts = SteelFrameTestKit.Sketch(kind).Parts();
                var bom = SteelFrameBom.Build(parts, catalog);
                var column = SteelColumnBom.Build(new SteelColumn { Name = "C", Height = parts.Left.Height, Content = parts.Left.Own.Content }, catalog).Components[0];
                var beam = SteelBeamBom.Build(new SteelBeam { Name = "V", Length = parts.Beam.Beam.Length, Content = parts.Beam.Beam.Content }, catalog).Components[0];
                Assert.Equal(column.Pieces.Select(piece => (piece.Description, piece.Quantity, piece.Length)), bom.Components[0].Pieces.Select(piece => (piece.Description, piece.Quantity, piece.Length)));
                Assert.Equal(beam.Pieces.Select(piece => (piece.Description, piece.Quantity, piece.Length)), bom.Components[1].Pieces.Select(piece => (piece.Description, piece.Quantity, piece.Length)));
                Assert.DoesNotContain(bom.Components.SelectMany(one => one.Pieces), piece => new[] { "calza", "tornillo", "soldadura" }.Any(word => piece.Description.Contains(word, StringComparison.OrdinalIgnoreCase)));
            }

            string[] Lines(K kind) => SteelFrameBom.Build(SteelFrameTestKit.Sketch(kind), catalog).Components.SelectMany(one => one.Pieces.Skip(1).Select(piece => one.Category[0] + " " + piece.Quantity + " " + piece.Description + (piece.Length > 0 ? " L=" + piece.Length : string.Empty)))
                .Where(line => !line.Contains("base", StringComparison.Ordinal) && !line.StartsWith("C 1 Tapa 3/4\" × 14\" × 14\", sin", StringComparison.Ordinal)).ToArray();
            Assert.Equal(new[] { "C 4 Atiesador 1/2\" × 5 3/4\" × 10.89\", chaflán 3/4\"", "V 2 Cartabón 3/8\" × 12\" × 6\"", "V 2 Placa de cartabón 1/2\" × 6 1/2\" × 14 11/16\"" },
                Lines(K.HaunchPlate).Where(line => !line.Contains("extremo", StringComparison.Ordinal)));
            var plates = Lines(K.FlangePlates);
            Assert.Contains("C 2 Placa de patín 5/8\" × 7\" × 10\", 6 barrenos Ø 13/16\" cada 3\", gramil 3 1/2\", a 2 1/2\"", plates);
            Assert.Contains("C 1 Placa de cortante 3/8\" × 4 1/2\" × 15\", 5 barrenos Ø 13/16\" cada 3\", orilla 1 1/2\", a 3\"", plates);
            Assert.Contains("C 1 Ángulo de asiento L6X4X1/2, el ala larga en la columna, 2 barrenos Ø 13/16\", gramil 3 1/2\", a 2 1/2\", soldado L=8", Lines(K.Seat));
            Assert.Contains("V 4 Ángulo de conexión L4X4X3/8, 5 filas de barrenos Ø 13/16\" cada 3\", orilla 1 1/4\", gramil 2 1/4\" y 2 1/4\", atornillado L=14.5", Lines(K.WebAngles));
            var over = Lines(K.OverPlates);
            Assert.Contains(over, line => line.StartsWith("C 1 Tapa ", StringComparison.Ordinal) && line.Contains("4 barrenos Ø 13/16\"", StringComparison.Ordinal));
            Assert.Contains(over, line => line.StartsWith("V 2 Placa de apoyo 1/2\" × ", StringComparison.Ordinal));
            Assert.Contains(over, line => line.StartsWith("V 8 Atiesador 1/2\" × ", StringComparison.Ordinal));
        }

        [Fact]
        public void TheFrameThatIsOfferedHasNothingWrong()
        {
            var start = SteelFrameEditing.Start(SteelFrameTestKit.Catalog);
            Assert.Empty(start.Errors());
            Assert.Empty(start.Notices());
            Assert.True(start.Check().Fits);
            Assert.Equal(K.HaunchPlate, SteelFrameJoints.KindOf(start.Check().Left));
            Assert.All(new[] { start.Content.Left, start.Content.Right }, side => Assert.Equal((null, false), (side.ColumnTemplateId, side.IsColumnChanged)));
        }

        [Fact]
        public void EveryBodyHasItsOwnNumber()
        {
            foreach (var kind in SteelFrameJoints.All)
            {
                var parts = SteelFrameTestKit.Sketch(kind).Parts();
                Assert.Empty(parts.Left.Pieces.Select(piece => piece.Body).Intersect(parts.Right.Pieces.Concat(parts.BeamPieces).Select(piece => piece.Body)));
                Assert.Empty(parts.Right.Pieces.Select(piece => piece.Body).Intersect(parts.BeamPieces.Select(piece => piece.Body)));
            }
        }

        // ------------------------------------------------------------------ what cannot be made

        private static readonly SteelFrame Sketch = SteelFrameTestKit.Sketch();

        public static TheoryData<string, SteelFrame> Wrong => new TheoryData<string, SteelFrame>
        {
            { "Al marco le faltan datos", new SteelFrame() },
            { "Al marco le faltan datos", Sketch.Side(true, side => side with { Column = null }) },
            { "Al marco le faltan datos", Sketch with { Content = Sketch.Content with { Beam = null } } },
            { "Columna B: el perfil «NO» no está en el catálogo", Sketch.Side(true, side => side with { Column = side.Column with { SectionId = "NO" } }) },
            { "El claro no puede pasar de", Sketch with { Span = 1e6 } },
            { "El claro no puede pasar de", Sketch with { Span = double.NaN } },
            { "El alto no puede pasar de", Sketch with { Height = -1 } },
            { "Entre las columnas quedan 47 7/8\": el claro es muy corto, hacen falta 48\".", Sketch with { Span = 60 } },
            { "Bajo la viga y sus uniones quedan 23\": el marco es muy bajo, hacen falta 24\".", Sketch with { Height = 54 } },
            { "Columna A: arriba de la viga sigue de 0 a", SteelFrameTestKit.Bare.Side(false, side => side with { Above = -1 }) },
            { "Columna A: arriba de la viga sigue de 0 a", SteelFrameTestKit.Bare.Side(false, side => side with { Above = double.NaN }) },
            { "Columna B: la posición del perfil no es una de las que se dibujan.", Sketch.Side(true, side => side with { Column = side.Column with { Rotation = 45 } }) },
            { "Viga: cartabones 1: son más largos que la viga.", Sketch.WithBeam(Sketch.Content.Beam with { Gussets = Sketch.Content.Beam.Gussets.Select(gusset => gusset with { Along = 230 }).ToArray() }) },
        };

        [Theory]
        [MemberData(nameof(Wrong))]
        public void WhatCannotBeMadeIsAnError(string expected, SteelFrame frame)
        {
            var errors = frame.Errors();
            Assert.True(errors.Count > 0 && errors[0].StartsWith(expected, StringComparison.Ordinal), string.Join(" | ", errors));
            Assert.Throws<InvalidOperationException>(() => SteelFrameBom.Build(frame, SteelFrameTestKit.Catalog));
        }

        // ------------------------------------------------------------------ what is worth a look

        private static SteelFrame With(K kind, string column = null) => (column == null ? SteelFrameTestKit.Bare : SteelFrameTestKit.Of(SteelFrameEditing.ColumnOf(column, SteelFrameTestKit.Catalog), SteelFrameTestKit.Bare.Content.Beam)).Joined(kind);

        private static SteelFrame Arrivals(SteelFrame frame, Func<SteelColumnArrival, SteelColumnArrival> change) => frame.Both(side => side with { Column = side.Column with { Arrivals = side.Column.Arrivals.Select(change).ToArray() } });

        public static TheoryData<string, SteelFrame> WorthALook => new TheoryData<string, SteelFrame>
        {
            { "Las dos uniones dejan girar a la viga: el marco no se sostiene solo de lado.", With(K.ShearTab) },
            { "Las dos uniones dejan girar a la viga: el marco no se sostiene solo de lado.", With(K.Seat) },
            { "Las dos uniones dejan girar a la viga: el marco no se sostiene solo de lado.", With(K.WebAngles) },
            { "Abajo quedan 69\" libres: una persona no pasa de pie.", Sketch with { Height = 100 } },
            { "La viga tiene 20 11/16\" de peralte; para este claro, la regla de claro entre 24 da 24 1/2\".", Sketch with { Span = 600 } },
            { "Columnas A y B: viga 1: en un tubo no hay por dónde apretar la tuerca", With(K.EndPlate, SteelColumnTestKit.Hss) },
            { "Uniones A y B: la columna va sin atiesadores: solo si quien calcula dice que su patín y su alma alcanzan.", Sketch.Both(side => side with { Column = side.Column with { Stiffeners = Array.Empty<SteelColumnStiffener>() } }) },
            { "Uniones A y B: sin el ángulo de arriba, algo más tiene que evitar que la viga se voltee.", Arrivals(With(K.Seat), one => one with { Seat = one.Seat with { HasTopAngle = false } }) },
            { "Uniones A y B: la viga trae 1 barreno más en esa punta, que esta unión no usa.", SpareHole() },
            { "Uniones A y B: ninguna de las dos trae la unión.", SteelFrameTestKit.Bare },
            { "Uniones A y B: a la viga le falta su parte.", Sketch.WithBeam(SteelFrameTestKit.Bare.Content.Beam) },
            { "Uniones A y B: a la columna le falta su parte.", SteelFrameTestKit.Mixed(SteelFrameTestKit.Bare, Sketch) },
            { "Unión B: a la columna le falta su parte.", Sketch.Side(true, _ => SteelFrameTestKit.Bare.Content.Right) },
        };

        // The holes of a shear tab, and another one further from the tip in the same web.
        private static SteelFrame SpareHole()
        {
            var frame = With(K.ShearTab);
            SteelBeamHoleGroup One(SteelBeamFrom from) => frame.Content.Beam.HoleGroups[0] with { From = from, At = 6, Rows = 1, Columns = 1, Count = 1 };
            return frame.WithBeam(frame.Content.Beam with { HoleGroups = frame.Content.Beam.HoleGroups.Append(One(SteelBeamFrom.LeftEnd)).Append(One(SteelBeamFrom.RightEnd)).ToArray() });
        }

        [Theory]
        [MemberData(nameof(WorthALook))]
        public void WhatIsWorthALookIsSaidAndStillDrawn(string expected, SteelFrame frame)
        {
            Assert.Empty(frame.Errors());
            Assert.True(frame.Notices().Any(notice => notice.StartsWith(expected, StringComparison.Ordinal)), string.Join(" | ", frame.Notices()));
        }

        // What the pages of the pieces say of them is said here with where it is of.
        [Fact]
        public void TheNoticesOfThePiecesAreTheOnesOfTheirPages()
        {
            var frame = Sketch.Both(side => side with { Column = side.Column with { HoleGroups = new[] { new SteelColumnHoleGroup { Place = SteelColumnPlace.FirstAndSecond, Diameter = 0.8125, Across = 2, Gage = 1, At = 60 } } } })
                .WithBeam(Sketch.Content.Beam with { HoleGroups = new[] { new SteelBeamHoleGroup { Place = SteelBeamHolePlace.Web, Diameter = 0.8125, Rows = 2, Columns = 1, RowSpacing = 0.5, From = SteelBeamFrom.LeftEnd, At = 60, Count = 1 } } });
            Assert.Empty(frame.Errors());
            var parts = frame.Parts();
            var (column, beam) = (SteelColumnRules.NoticesOf(parts.Left.OwnParts), SteelBeamRules.NoticesOf(parts.Beam));
            Assert.NotEmpty(column);
            Assert.NotEmpty(beam);
            static string Lower(string text) => char.ToLowerInvariant(text[0]) + text.Substring(1);
            Assert.Superset(column.Select(notice => "Columnas A y B: " + Lower(notice)).Concat(beam.Select(notice => "Viga: " + Lower(notice))).ToHashSet(), frame.Notices().ToHashSet());
        }

        // With its own plate the bolts go at the sides of the flange (D-65), and the frame does not say the holes are out of it; over the flange itself they are inside.
        [Fact]
        public void WithItsPlateTheBoltsGoAtTheSidesOfTheFlange()
        {
            foreach (var kind in new[] { K.OverPlates, K.OverFlange })
            {
                var frame = SteelFrameTestKit.Sketch(kind);
                Assert.Empty(frame.Notices().Where(notice => !notice.StartsWith("Las dos uniones", StringComparison.Ordinal)));
                Assert.All(frame.Check().Left.Pairs.Single().Beam, hole => Assert.Equal(kind == K.OverPlates, Math.Abs(hole.Across) > 6.5 / 2));
            }
        }

        [Fact]
        public void NoNoticeOrErrorHasAWordThatDoesNotExist()
        {
            var texts = SteelFrameJoints.All.SelectMany(column => SteelFrameJoints.All.SelectMany(beam =>
            {
                var frame = SteelFrameTestKit.Mixed(SteelFrameTestKit.Sketch(column), SteelFrameTestKit.Sketch(beam));
                var check = frame.Check();
                return frame.Errors().Concat(frame.Notices()).Append(check.Left.Why).Append(check.Left.OfBeamText).Append(check.Left.OfColumnText);
            })).Distinct().ToArray();
            Assert.True(texts.Length > 40, texts.Length.ToString());
            Assert.All(texts, text => Assert.False(text.Contains("barrenoes", StringComparison.Ordinal) || text.Contains("..", StringComparison.Ordinal) || text.Contains("  ", StringComparison.Ordinal) || text.Contains(" -", StringComparison.Ordinal) || text.Contains("NaN", StringComparison.Ordinal), text));
        }
    }
}
