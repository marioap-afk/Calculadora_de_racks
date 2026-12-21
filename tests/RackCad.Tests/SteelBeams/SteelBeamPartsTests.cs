using System;
using System.Linq;
using RackCad.Application.Geometry;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelBeams;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-88 (ADR-0085): every piece of a beam in its place, what is wrong with it, and how its measures are written.</summary>
    public class SteelBeamPartsTests
    {
        private static SteelBeam Beam => SteelBeamTestKit.Beam();

        private static double Round(double value) => Math.Round(value, 4);

        // ------------------------------------------------------------------ the section

        [Theory]
        [InlineData("AISC-W-W21X44", 0, 20.7, 6.5)]
        [InlineData("AISC-W-W21X44", 90, 6.5, 20.7)]
        [InlineData("AISC-HSS-RECT-HSS8X4X_250", 0, 8, 4)]
        [InlineData("AISC-C-C10X15_3", 0, 10, 2.6)]
        [InlineData("AISC-C-C10X15_3", 270, 2.6, 10)]
        [InlineData("AISC-L-L6X4X1_2", 0, 6, 4)]
        [InlineData("AISC-S-S10X25_4", 0, 10, 4.66)]
        public void TheContourAndTheRectanglesOfASectionTakeTheSameRoom(string id, int rotation, double height, double width)
        {
            foreach (var mirrored in new[] { false, true })
            {
                var section = SteelBeamSection.Of(new SteelBeamContent { SectionId = id, Rotation = rotation, Mirrored = mirrored }, SteelBeamTestKit.Catalog);
                Assert.Equal((height, width), (Round(section.Height), Round(section.Width)));
                var contour = Bounds2D.FromPoints(section.Contour()[0]);
                Assert.Equal((-width / 2, -height, width / 2, 0.0), (Round(contour.MinX), Round(contour.MinY), Round(contour.MaxX), Round(contour.MaxY)));
                Assert.Equal((-width / 2, -height, width / 2, 0.0), (Round(section.Boxes.Min(box => box.MinZ)), Round(section.Boxes.Min(box => box.MinY)), Round(section.Boxes.Max(box => box.MaxZ)), Round(section.Boxes.Max(box => box.MaxY))));

                // And the steel is where the contour has it: the middle of every rectangle is inside, and the bore of a tube is not steel.
                foreach (var box in section.Boxes)
                    Assert.True(IsInside(section, (box.MinZ + box.MaxZ) / 2, (box.MinY + box.MaxY) / 2) == (box.Part != SteelBeamSectionPart.Bore), id + " " + rotation + " " + mirrored + " " + box);
            }
        }

        private static bool IsInside(SteelBeamSection section, double x, double y) => section.Contour().Sum(contour =>
        {
            var crossings = 0;
            for (int at = 0, before = contour.Count - 1; at < contour.Count; before = at++)
                if (contour[at].Y > y != contour[before].Y > y && x < (contour[before].X - contour[at].X) * (y - contour[at].Y) / (contour[before].Y - contour[at].Y) + contour[at].X) crossings++;
            return crossings;
        }) % 2 == 1;

        [Fact]
        public void ASectionShowsItsFlangesAndHidesWhatIsBehind()
        {
            static string Edges(System.Collections.Generic.IEnumerable<SteelBeamEdge> edges) => string.Join(" ", edges.Select(edge => Round(edge.At).ToString(System.Globalization.CultureInfo.InvariantCulture) + (edge.IsHidden ? "h" : string.Empty)));
            SteelBeamSection Of(string id, int rotation = 0) => SteelBeamSection.Of(new SteelBeamContent { SectionId = id, Rotation = rotation }, SteelBeamTestKit.Catalog);

            // An IPR shows its two flanges from the front, and from the top its web is under the flange.
            Assert.Equal("-20.7 -20.25 -0.45 0", Edges(Of(SteelBeamTestKit.W21).FrontEdges()));
            Assert.Equal("-3.25 -0.175h 0.175h 3.25", Edges(Of(SteelBeamTestKit.W21).TopEdges()));
            Assert.Equal("-6.5 -3.425h -3.075h 0", Edges(Of(SteelBeamTestKit.W21, 90).FrontEdges())); // lying down it is the other way round

            // A tube shows nothing of its walls; a channel shows its flanges from its open side only.
            Assert.Equal("-8 -7.75h -0.25h 0", Edges(Of("AISC-HSS-RECT-HSS8X4X_250").FrontEdges()));
            Assert.Equal("-10 -9.564 -0.436 0", Edges(Of("AISC-C-C10X15_3").FrontEdges()));
            Assert.Equal("-10 -9.564h -0.436h 0", Edges(Of("AISC-C-C10X15_3", 180).FrontEdges()));
        }

        [Fact]
        public void EveryPositionOfAnAngleIsOneCorner()
        {
            SteelBeamTestKit.Catalog.TryGetById("AISC-L-L6X4X1_2", out var angle);
            var positions = SteelBeamEditing.PositionsOf(angle);
            Assert.Equal(8, positions.Count);
            Assert.Equal(8, positions.Select(one => one.Label).Distinct().Count());
            foreach (var position in positions)
            {
                var section = SteelBeamSection.Of(new SteelBeamContent { SectionId = "AISC-L-L6X4X1_2", Rotation = position.Rotation, Mirrored = position.Mirrored }, SteelBeamTestKit.Catalog);
                Assert.Equal(position.Label.Contains("vertical") ? 6.0 : 4.0, Round(section.Height));
                var isBack = position.Label.Contains("y atrás");
                var isLow = position.Label.Contains("Esquina abajo");
                Assert.True(IsInside(section, (isBack ? -1 : 1) * (section.Width / 2 - 0.25), isLow ? -section.Height + 0.25 : -0.25), position.Label); // the steel of the corner
                Assert.False(IsInside(section, (isBack ? 1 : -1) * (section.Width / 2 - 0.25), isLow ? -0.25 : -section.Height + 0.25), position.Label); // and none across it
            }
        }

        // ------------------------------------------------------------------ the plates

        [Fact]
        public void AnEndPlateIsOutsideTheSectionAndItsLengthIsTheOneOfTheBeam()
        {
            var parts = Beam.Parts();
            Assert.Equal((0.375, 292.0, 291.625), (parts.ProfileStart, parts.ProfileEnd, parts.CutLength));
            var plate = parts.PlateAt(isRight: false);
            Assert.Equal(new SteelBeamBox(0, 0.375, -19.35, -1.35, -4, 4), Rounded(plate.Box)); // centred in 20.7
            Assert.Equal(new[] { (1, -7.35, -2.75), (2, -7.35, 2.75), (3, -10.35, -2.75), (4, -10.35, 2.75), (5, -13.35, -2.75), (6, -13.35, 2.75) }, plate.Holes.Select(hole => (hole.Number, Round(hole.Y), Round(hole.Z))));

            // At the right end it is the mirror of it, and the front is still the front.
            var both = Beam.With(content => content with { Right = content.Left }).Parts();
            Assert.Equal(new SteelBeamBox(291.625, 292, -19.35, -1.35, -4, 4), Rounded(both.PlateAt(true).Box));
            Assert.Equal(291.25, both.CutLength);
        }

        [Fact]
        public void AnEndPlateGoesWhereItIsTold()
        {
            SteelBeamBox With(Func<SteelBeamPlate, SteelBeamPlate> change) => Rounded(Beam.With(content => content with { Left = content.Left with { Plate = change(content.Left.Plate) } }).Parts().PlateAt(false).Box);

            Assert.Equal(-2, With(plate => plate with { HeightMode = SteelBeamPlateHeight.BelowTop, HeightOffset = 2 }).MaxY);
            Assert.Equal(3, With(plate => plate with { HeightMode = SteelBeamPlateHeight.AboveTop, HeightOffset = 3 }).MaxY);
            Assert.Equal((-3.0, 5.0), (With(plate => plate with { Shift = SteelBeamShift.Front, ShiftOffset = 1 }).MinZ, With(plate => plate with { Shift = SteelBeamShift.Front, ShiftOffset = 1 }).MaxZ));
            Assert.Equal(-5, With(plate => plate with { Shift = SteelBeamShift.Back, ShiftOffset = 1 }).MinZ);

            var first = Beam.With(content => content with { Left = content.Left with { Plate = content.Left.Plate with { Holes = SteelBeamTestKit.Grid() with { FirstRow = 1.5 } } } }).Parts().PlateAt(false);
            Assert.Equal(-1.35 - 1.5, first.Holes[0].Y, 6); // from the top edge of the plate
        }

        [Fact]
        public void ABearingPlateIsUnderTheTipAndCutsNothing()
        {
            var beam = Beam.With(content => content with { Right = content.Right with { Plate = content.Right.Plate with { FromEnd = 1, Holes = content.Right.Plate.Holes with { FirstRow = 2 } } } });
            var plate = beam.Parts().PlateAt(isRight: true);
            Assert.Equal(new SteelBeamBox(283, 291, -21.2, -20.7, -5.75, 5.75), Rounded(plate.Box));
            Assert.Equal(new[] { 289.0, 289.0, 285.0, 285.0 }, plate.Holes.Select(hole => hole.X)); // from the edge at the tip
        }

        // ------------------------------------------------------------------ the stiffeners

        [Fact]
        public void AStiffenerFollowsTheSectionUntilItIsToldItsMeasures()
        {
            var stiffener = new SteelBeamStiffener { From = SteelBeamFrom.LeftEnd, At = 30, Count = 2, Spacing = 12, Thickness = 0.25, Clip = 0.75 };
            var beam = Beam.With(content => content with { Stiffeners = new[] { stiffener } });
            var parts = beam.Parts();
            Assert.Equal(4, parts.Stiffeners.Count); // two places, both sides of the web
            Assert.Equal(new[] { 30.0, 30.0, 42.0, 42.0 }, parts.Stiffeners.Select(one => one.X));
            Assert.Equal((3.0, 19.8), (parts.Stiffeners[0].Width, parts.Stiffeners[0].Height)); // (6.5 − 0.35) / 2 = 3.075 to the eighth below, and 20.7 − 2 × 0.45
            Assert.Equal((-20.25, -0.45), (Round(parts.Stiffeners[0].Outline.Min(point => point.Y)), Round(parts.Stiffeners[0].Outline.Max(point => point.Y))));
            Assert.Equal(6, parts.Stiffeners[0].Outline.Count); // its two corners at the web are cut
            Assert.Equal((-3.175, -0.175), (Round(parts.Stiffeners[0].Outline.Min(point => point.X)), Round(parts.Stiffeners[0].Outline.Max(point => point.X))));

            var smaller = SteelBeamEditing.WithSection(beam.Content, "AISC-W-W12X19", SteelBeamTestKit.Catalog);
            var other = (beam with { Content = smaller }).Parts().Stiffeners[0];
            Assert.Equal((1.875, 11.5), (other.Width, Round(other.Height))); // d 12.2, bf 4.01, tw 0.235, tf 0.35

            var own = beam.With(content => content with { Stiffeners = new[] { stiffener with { Width = 2.5, Height = 8, Against = SteelBeamFlange.Bottom, Clip = 0, Sides = SteelBeamStiffenerSides.Front } } }).Parts();
            Assert.Equal(2, own.Stiffeners.Count);
            Assert.Equal((-20.25, -12.25, 0.175, 2.675), (Round(own.Stiffeners[0].Outline.Min(point => point.Y)), Round(own.Stiffeners[0].Outline.Max(point => point.Y)),
                Round(own.Stiffeners[0].Outline.Min(point => point.X)), Round(own.Stiffeners[0].Outline.Max(point => point.X))));
        }

        [Fact]
        public void ThePlacesAreMeasuredFromWhereItIsTold()
        {
            double[] Places(SteelBeamFrom from, double at, int count) => Beam.Parts().PlacesOf(new SteelBeamStiffener { From = from, At = at, Count = count, Spacing = 20 }).ToArray();
            Assert.Equal(new[] { 10.0, 30.0 }, Places(SteelBeamFrom.LeftEnd, 10, 2));
            Assert.Equal(new[] { 282.0, 262.0 }, Places(SteelBeamFrom.RightEnd, 10, 2));
            Assert.Equal(new[] { 126.0, 146.0, 166.0 }, Places(SteelBeamFrom.Center, 0, 3));
            Assert.Equal(new[] { 141.0 }, Places(SteelBeamFrom.Center, -5, 1));
        }

        [Theory]
        [InlineData("AISC-C-C10X15_3", 0, 1)] // only its open side
        [InlineData("AISC-HSS-RECT-HSS8X4X_250", 0, 0)] // none: it has no web between flanges
        [InlineData("AISC-S-S10X25_4", 0, 2)]
        [InlineData("AISC-W-W21X44", 90, 2)]
        public void OnlyASectionWithAWebAndFlangesTakesStiffeners(string id, int rotation, int count)
        {
            var beam = SteelBeamTestKit.Beam(id).With(content => content with { Rotation = rotation, Left = SteelBeamEnd.Nothing, Right = SteelBeamEnd.Nothing, Stiffeners = new[] { SteelBeamEditing.NewStiffener } });
            var parts = beam.Parts();
            Assert.Equal(count, parts.Stiffeners.Count);
            foreach (var one in parts.Stiffeners)
            {
                Assert.InRange(one.Outline.Min(point => point.Y), -parts.Section.Height, 0);
                Assert.InRange(one.Outline.Max(point => Math.Abs(point.X)), 0, parts.Section.Width / 2 + 1e-9);
            }

            Assert.Equal(count == 0, SteelBeamRules.ErrorsOf(beam, SteelBeamTestKit.Catalog).Any(error => error.Contains("no lleva atiesadores")));
        }

        // ------------------------------------------------------------------ the gussets

        [Fact]
        public void AGussetIsAgainstTheEndPlateAndTheFlange()
        {
            var gusset = new SteelBeamGusset { Ends = SteelBeamGussetEnds.Both, Place = SteelBeamGussetPlace.Both, Count = 2, Spacing = 4, Thickness = 0.5, Along = 6, Tall = 3 };
            var parts = Beam.With(content => content with { Right = content.Left, Gussets = new[] { gusset } }).Parts();
            Assert.Equal(8, parts.Gussets.Count); // two ends, over and under, two across
            var under = parts.Gussets.First(one => !one.IsRight && !one.IsAbove);
            Assert.Equal(new[] { (0.375, -20.7), (6.375, -20.7), (0.375, -23.7) }, under.Triangle.Select(point => (Round(point.X), Round(point.Y))));
            Assert.Equal((-2.25, -1.75), (under.MinZ, under.MaxZ));
            var over = parts.Gussets.First(one => one.IsRight && one.IsAbove);
            Assert.Equal(new[] { (291.625, 0.0), (285.625, 0.0), (291.625, 3.0) }, over.Triangle.Select(point => (Round(point.X), Round(point.Y))));
        }

        // ------------------------------------------------------------------ what is wrong

        [Fact]
        public void AGoodBeamHasNothingToSay()
        {
            var beam = Beam.With(content => content with { Stiffeners = new[] { SteelBeamEditing.NewStiffener } });
            Assert.Empty(SteelBeamRules.ErrorsOf(beam, SteelBeamTestKit.Catalog));
            Assert.Empty(SteelBeamRules.NoticesOf(beam, SteelBeamTestKit.Catalog));
        }

        [Fact]
        public void WhatCannotBeMadeIsAnError()
        {
            string[] Errors(SteelBeam beam) => SteelBeamRules.ErrorsOf(beam, SteelBeamTestKit.Catalog).ToArray();
            SteelBeam Left(Func<SteelBeamPlate, SteelBeamPlate> change) => Beam.With(content => content with { Left = content.Left with { Plate = change(content.Left.Plate) } });
            SteelBeam Stiffened(SteelBeamStiffener one) => Beam.With(content => content with { Stiffeners = new[] { one } });

            Assert.Contains("no está en el catálogo", Assert.Single(Errors(SteelBeamTestKit.Beam("AISC-W-W1X1"))));
            Assert.Contains("El largo va de 6 a 2400", Assert.Single(Errors(Beam with { Length = 5 })));
            Assert.Single(Errors(Beam with { Length = double.NaN }));
            Assert.StartsWith("Extremo izquierdo: el espesor", Assert.Single(Errors(Left(plate => plate with { Thickness = 0 }))));
            Assert.StartsWith("Extremo izquierdo: los barrenos van", Assert.Single(Errors(Left(plate => plate with { Holes = plate.Holes with { Rows = 0 } }))));
            Assert.Contains("no cabe en el largo", Assert.Single(Errors(Beam with { Length = 7 })));
            Assert.Contains("queda fuera del perfil", Assert.Single(Errors(Stiffened(SteelBeamEditing.NewStiffener with { From = SteelBeamFrom.LeftEnd, At = 0 })))); // on the end plate
            Assert.Contains("se enciman", Assert.Single(Errors(Stiffened(SteelBeamEditing.NewStiffener with { Count = 2, Spacing = 0.25 }))));
            Assert.Contains("no caben entre los patines", Assert.Single(Errors(Stiffened(SteelBeamEditing.NewStiffener with { Height = 20 }))));
            Assert.Contains("más largos que la viga", Assert.Single(Errors((Beam with { Length = 20 }).With(content => content with { Gussets = new[] { SteelBeamEditing.NewGusset with { Along = 21 } } }))));
        }

        [Fact]
        public void AHoleThatDoesNotFitIsSaidAndStillDrawn()
        {
            string Notice(SteelBeamPlate plate)
            {
                var beam = Beam.With(content => content with { Left = new SteelBeamEnd(SteelBeamEndKind.EndPlate, plate), Right = SteelBeamEnd.Nothing });
                Assert.Empty(SteelBeamRules.ErrorsOf(beam, SteelBeamTestKit.Catalog));
                return string.Join(" | ", SteelBeamRules.NoticesOf(beam, SteelBeamTestKit.Catalog));
            }

            var good = SteelBeamTestKit.EndPlate();
            Assert.Equal(string.Empty, Notice(good));
            Assert.Equal("Extremo izquierdo: los barrenos 1 a 6 quedan a menos de 1 1/2 diámetros de la orilla de la placa (1 7/32\").", Notice(good with { Width = 7.5 }));
            Assert.Equal("Extremo izquierdo: los barrenos 1 a 6 chocan con el alma de la viga: falta 1/4\" para la tuerca.", Notice(good with { Holes = good.Holes with { Gage = 1 } }));
            Assert.Equal("Extremo izquierdo: los barrenos 1, 2, 13 y 14 quedan fuera de la placa.", Notice(good with { Holes = good.Holes with { Rows = 7 } }));
            Assert.StartsWith("Extremo izquierdo: los barrenos 1 y 2 chocan con un patín", Notice(good with { Height = 21, Holes = good.Holes with { Rows = 1, Gage = 4, FirstRow = 1.22 } }));
            Assert.Contains("se enciman", Notice(good with { Holes = good.Holes with { Pitch = 0.5 } }));
        }

        [Fact]
        public void AGussetWithNoPlateToGoOnIsSaid()
        {
            string Notice(SteelBeamEnd left, SteelBeamGusset gusset) => string.Join(" | ", SteelBeamRules.NoticesOf(Beam.With(content => content with { Left = left, Right = SteelBeamEnd.Nothing, Gussets = new[] { gusset } }), SteelBeamTestKit.Catalog));
            var under = SteelBeamEditing.NewGusset;
            SteelBeamEnd Plate(double height, double below) => new SteelBeamEnd(SteelBeamEndKind.EndPlate, SteelBeamTestKit.EndPlate(height) with { HeightMode = SteelBeamPlateHeight.BelowTop, HeightOffset = below });

            Assert.Equal(string.Empty, Notice(Plate(26, 1), under)); // 27 − 20.7 = 6.3 past the beam
            Assert.Equal("Cartabones 1: en el extremo izquierdo la placa sobresale 4.3\" por abajo y el cartabón mide 6\" de alto.", Notice(Plate(24, 1), under));
            Assert.Contains("no sobresale por arriba", Notice(Plate(24, 1), under with { Place = SteelBeamGussetPlace.Above }));
            Assert.Contains("se sueldan a la pieza donde llega la viga", Notice(SteelBeamEnd.Nothing, under));
            Assert.Contains("la placa de apoyo ocupa el lugar", Notice(new SteelBeamEnd(SteelBeamEndKind.BearingPlate, SteelBeamTestKit.BearingPlate()), under));
        }

        [Fact]
        public void TheRowUnderAGussetIsOneMoreRowOfTheEndPlate()
        {
            var plate = SteelBeamTestKit.EndPlate(31) with { HeightMode = SteelBeamPlateHeight.BelowTop, Holes = SteelBeamTestKit.Grid() with { FirstRow = 3, LowerRow = 1.5 } };
            var placed = Beam.With(content => content with { Left = new SteelBeamEnd(SteelBeamEndKind.EndPlate, plate) }).Parts().PlateAt(false);
            Assert.Equal((8, 8), (plate.Holes.Count, placed.Holes.Count));
            Assert.Equal((-29.5, -29.5), (placed.Holes[6].Y, placed.Holes[7].Y));
        }

        [Fact]
        public void WhatASectionDoesNotTakeIsAnErrorAndIsNotPlaced()
        {
            foreach (var (id, rotation) in new[] { ("AISC-HSS-RECT-HSS8X4X_250", 0), ("AISC-L-L6X4X1_2", 0), (SteelBeamTestKit.W21, 90) })
            {
                var end = new SteelBeamEnd(SteelBeamEndKind.WebAngles, null, SteelBeamEditing.AnglesFor(Beam.Parts().Section)) { TopCope = new SteelBeamCope(4, 1) };
                var beam = SteelBeamTestKit.Beam(id).With(content => content with { Rotation = rotation, Right = end });
                Assert.Empty(beam.Parts().Angles);
                Assert.Equal(292, beam.Parts().ProfileEnd);
                Assert.Null(beam.Parts().CopeAt(true, true));
                var errors = SteelBeamRules.ErrorsOf(beam, SteelBeamTestKit.Catalog);
                Assert.Contains(errors, error => error.StartsWith("Extremo derecho: los ángulos van en un alma vertical"));
                Assert.Contains(errors, error => error.StartsWith("Extremo derecho: solo se despatina"));
            }

            var angle = SteelBeamTestKit.Beam("AISC-L-L6X4X1_2").With(content => content with { HoleGroups = new[] { SteelBeamEditing.NewHoleGroup with { Place = SteelBeamHolePlace.TopFlange } } });
            Assert.Contains("no tiene patines", Assert.Single(SteelBeamRules.ErrorsOf(angle, SteelBeamTestKit.Catalog)));
        }

        [Fact]
        public void ACopeForTheBeamThatReceivesItClearsItWhateverTheTwoAre()
        {
            var ids = new[] { SteelBeamTestKit.W21, "AISC-W-W18X35", "AISC-W-W12X19", "AISC-W-W10X33", "AISC-W-W8X31", "AISC-S-S10X25_4", "AISC-C-C10X15_3" };
            foreach (var own in ids)
                foreach (var other in ids.Where(id => !id.Contains("-C-")))
                    foreach (var kind in new[] { SteelBeamEndKind.EndPlate, SteelBeamEndKind.WebAngles, SteelBeamEndKind.None })
                    {
                        var section = SteelBeamSection.Of(new SteelBeamContent { SectionId = own }, SteelBeamTestKit.Catalog);
                        var end = new SteelBeamEnd(kind, SteelBeamEditing.PlateFor(kind, section), kind == SteelBeamEndKind.WebAngles ? SteelBeamEditing.AnglesFor(section) : null) { ReceivingSectionId = other };
                        var coped = SteelBeamEditing.CopedFor(end, section, SteelBeamSection.Of(new SteelBeamContent { SectionId = other }, SteelBeamTestKit.Catalog));
                        var beam = new SteelBeam { Length = 200, Content = new SteelBeamContent { SectionId = own, Right = coped, CopeRadius = 0.5 } };
                        var why = own + " en " + other + " con " + kind + ": ";
                        Assert.True(SteelBeamRules.ErrorsOf(beam, SteelBeamTestKit.Catalog).Count == 0, why + string.Join(" ", SteelBeamRules.ErrorsOf(beam, SteelBeamTestKit.Catalog)));
                        Assert.DoesNotContain(SteelBeamRules.NoticesOf(beam, SteelBeamTestKit.Catalog), notice => notice.Contains("choca con el de la viga") || notice.Contains("más que el recorte") || notice.Contains("no caben en el alma"));
                    }

            // Without the cut, it is said.
            var clash = Beam.With(content => content with { Right = SteelBeamEnd.Nothing with { ReceivingSectionId = "AISC-W-W12X19" } });
            Assert.Equal(2, SteelBeamRules.CopeNoticesOf(clash.Parts(), true).Count(notice => notice.Contains("choca con el de la viga que la recibe")));
        }

        [Fact]
        public void WhatIsWrongWithTheAnglesIsSaid()
        {
            var good = SteelBeamEditing.AnglesFor(Beam.Parts().Section);
            string Notice(SteelBeamWebAngles angles, Func<SteelBeamContent, SteelBeamContent> more = null)
            {
                var beam = Beam.With(content => content with { Right = new SteelBeamEnd(SteelBeamEndKind.WebAngles, null, angles) }).With(more ?? (content => content));
                Assert.Empty(SteelBeamRules.ErrorsOf(beam, SteelBeamTestKit.Catalog));
                return string.Join(" | ", SteelBeamRules.AngleNoticesOf(beam.Parts(), true));
            }

            Assert.Equal(string.Empty, Notice(good));
            Assert.Equal(string.Empty, Notice(good with { SectionId = "AISC-L-L5X3_1_2X3_8", LongLegOnWeb = false, AtBothSides = false, IsBolted = false })); // welded: the leg of the web has no holes
            Assert.Equal("los ángulos no caben en el alma: ahí quedan 19.8\" y miden 20\".", Notice(good with { Height = 20 }));
            Assert.Contains("pegados al patín", Notice(good with { Top = 0.6 }));
            Assert.Contains("no caben en el alto", Notice(good with { Rows = 8 }));
            Assert.Contains("en el ala que va en la otra pieza, los barrenos quedan junto al lomo", Notice(good with { OtherGage = 1 }));
            Assert.Contains("en el ala que va en el alma, los barrenos quedan a menos de", Notice(good with { WebGage = 3.5 }));
            Assert.Contains("troqueles del alma debajo", Notice(good, content => content with { HoleGroups = new[] { SteelBeamEditing.NewHoleGroup with { From = SteelBeamFrom.RightEnd, At = 2 } } }));
            Assert.Contains("un atiesador encima", Notice(good, content => content with { Stiffeners = new[] { SteelBeamEditing.NewStiffener with { From = SteelBeamFrom.RightEnd, At = 3 } } }));
        }

        [Fact]
        public void WhatIsWrongWithAGroupOfHolesIsSaid()
        {
            var good = SteelBeamEditing.NewHoleGroup;
            var flange = good with { Place = SteelBeamHolePlace.TopFlange, RowSpacing = 3.5, Diameter = 0.6875 };
            string Notice(SteelBeamHoleGroup group, Func<SteelBeamContent, SteelBeamContent> more = null) =>
                string.Join(" | ", SteelBeamRules.GroupNoticesOf(Beam.With(content => content with { HoleGroups = new[] { group } }).With(more ?? (content => content)).Parts(), 0));

            Assert.Equal(string.Empty, Notice(good));
            Assert.Equal(string.Empty, Notice(flange));
            Assert.Equal("1 troquel no cabe en el alma.", Notice(good with { Top = 0.5 }));
            Assert.Contains("2 troqueles quedan junto al patín", Notice(good with { Rows = 1, Columns = 2, Top = 1.5 }));
            Assert.Equal("2 troqueles se salen del patín, que mide 6 1/2\" de ancho.", Notice(flange with { RowSpacing = 6 }));
            Assert.Equal("2 troqueles quedan junto al alma: falta 1/4\" para la tuerca.", Notice(flange with { RowSpacing = 1 }));
            Assert.Contains("2 troqueles quedan fuera del largo", Notice(good with { At = 0 }));
            Assert.Contains("2 troqueles caen sobre un atiesador", Notice(good, content => content with { Stiffeners = new[] { SteelBeamEditing.NewStiffener with { From = SteelBeamFrom.LeftEnd, At = 24 } } }));
            Assert.Contains("2 troqueles caen sobre la placa de apoyo", Notice(flange with { Place = SteelBeamHolePlace.BottomFlange, From = SteelBeamFrom.RightEnd, At = 4 }));
            Assert.Contains("2 troqueles caen donde se despatinó", Notice(flange with { From = SteelBeamFrom.RightEnd, At = 2 }, content => content with { Right = SteelBeamEnd.Nothing with { TopCope = new SteelBeamCope(4, 1) } }));
            Assert.Equal(string.Empty, Notice(flange with { Place = SteelBeamHolePlace.BottomFlange, From = SteelBeamFrom.RightEnd, At = 2 }, content => content with { Right = SteelBeamEnd.Nothing with { TopCope = new SteelBeamCope(4, 1) } }));
            Assert.Contains("se enciman", Notice(good with { Columns = 2, ColumnSpacing = 1, SlotLength = 2 }));
            Assert.Contains("son más de 1000", Assert.Single(SteelBeamRules.ErrorsOf(Beam.With(content => content with { HoleGroups = new[] { good with { Rows = 50, Columns = 50 } } }), SteelBeamTestKit.Catalog)));
        }

        // ------------------------------------------------------------------ what the page offers

        [Fact]
        public void WhatIsOfferedForEverySectionCanBeDrawn()
        {
            foreach (var section in SteelBeamTestKit.Catalog.Enabled)
            {
                var content = new SteelBeamContent { SectionId = section.SectionId.Value };
                var placed = SteelBeamSection.Of(content, SteelBeamTestKit.Catalog);
                Assert.True(placed != null, section.DisplayName);
                foreach (var kind in new[] { SteelBeamEndKind.EndPlate, SteelBeamEndKind.BearingPlate })
                {
                    var end = new SteelBeamEnd(kind, SteelBeamEditing.PlateFor(kind, placed));
                    var beam = new SteelBeam { Length = 240, Content = content with { Left = end, Right = end, Stiffeners = placed.TakesStiffeners ? new[] { SteelBeamEditing.NewStiffener } : Array.Empty<SteelBeamStiffener>() } };
                    Assert.True(SteelBeamRules.ErrorsOf(beam, SteelBeamTestKit.Catalog).Count == 0, section.DisplayName + ": " + string.Join(" ", SteelBeamRules.ErrorsOf(beam, SteelBeamTestKit.Catalog)));
                }
            }
        }

        [Fact]
        public void AnotherSectionTakesThePlateOfferedForItAndKeepsTheOneOfTheUser()
        {
            var start = SteelBeamEditing.Start(SteelBeamTestKit.Catalog);
            Assert.Empty(SteelBeamRules.ErrorsOf(start, SteelBeamTestKit.Catalog));
            Assert.Empty(SteelBeamRules.NoticesOf(start, SteelBeamTestKit.Catalog));

            var own = start.Content with { Right = new SteelBeamEnd(SteelBeamEndKind.EndPlate, SteelBeamTestKit.EndPlate()) };
            var small = SteelBeamEditing.WithSection(own, "AISC-W-W12X19", SteelBeamTestKit.Catalog);
            Assert.Equal(10, small.Left.Plate.Height);
            Assert.Equal(own.Right, small.Right);

            // A position the new section does not have goes back to the first one.
            var lying = SteelBeamEditing.WithSection(own with { Rotation = 180 }, "AISC-HSS-RECT-HSS6X6X_375", SteelBeamTestKit.Catalog);
            Assert.Equal(0, lying.Rotation);
        }

        // ------------------------------------------------------------------ the numbers

        [Theory]
        [InlineData(3, "3")]
        [InlineData(1.25, "1 1/4")]
        [InlineData(0.15625, "5/32")]
        [InlineData(0.0747, "0.0747")]
        [InlineData(19.8, "19.8")]
        [InlineData(-5.5, "-5 1/2")]
        [InlineData(0, "0")]
        public void AMeasureIsWrittenAsTheShopReadsIt(double value, string text)
        {
            Assert.Equal(text, SteelBeamNumbers.Plain(value));
            if (value < 0) return;
            Assert.True(SteelBeamNumbers.TryParse(text, out var read));
            Assert.Equal(value, read, 6);
        }

        [Fact]
        public void TheUsualThicknessesHaveANameAndAnyOtherIsItsMeasure()
        {
            Assert.Equal("Calibre 14", SteelBeamSizes.ThicknessText(0.0747));
            Assert.Equal("3/8\"", SteelBeamSizes.ThicknessText(0.375));
            Assert.Equal("0.12\"", SteelBeamSizes.ThicknessText(0.12));
            Assert.Equal(SteelBeamSizes.Thicknesses.Select(size => size.Value).OrderBy(value => value), SteelBeamSizes.Thicknesses.Select(size => size.Value));
        }

        private static SteelBeamBox Rounded(SteelBeamBox box) => new SteelBeamBox(Round(box.MinX), Round(box.MaxX), Round(box.MinY), Round(box.MaxY), Round(box.MinZ), Round(box.MaxZ));
    }
}
