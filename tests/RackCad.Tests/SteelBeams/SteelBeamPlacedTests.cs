using System;
using System.Linq;
using System.Text.Json.Nodes;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-88: what the final review of the page «Viga» found: the top is the top however the section is turned, a plate only hides what is behind it, pieces that clash or do not
    /// touch the beam are said, and what a template does to beams of other lengths. Each one was a wrong drawing or a silence.
    /// </summary>
    public class SteelBeamPlacedTests
    {
        private const string C10 = "AISC-C-C10X15_3"; // d 10, tf 0.436
        private const string L6 = "AISC-L-L6X4X1_2";
        private const string Hss = "AISC-HSS-RECT-HSS8X4X_250";

        private static SteelBeam Beam => SteelBeamTestKit.Beam();

        private static double Round(double value) => Math.Round(value, 4);

        private static SteelBeam Plain(string section, int rotation = 0, bool mirrored = false, double length = 240) =>
            new SteelBeam { Name = "V", Length = length, Content = new SteelBeamContent { SectionId = section, Rotation = rotation, Mirrored = mirrored } };

        private static SteelBeam Holed(SteelBeam beam, params SteelBeamHoleGroup[] groups) => beam.With(content => content with { HoleGroups = groups });

        private static SteelBeamHoleGroup Web => SteelBeamEditing.NewHoleGroup with { Rows = 1 };

        private static SteelBeamHoleGroup Flange(SteelBeamHolePlace place) => Web with { Place = place };

        private static string[] Notices(SteelBeam beam)
        {
            Assert.Empty(SteelBeamRules.ErrorsOf(beam, SteelBeamTestKit.Catalog));
            return SteelBeamRules.NoticesOf(beam, SteelBeamTestKit.Catalog).ToArray();
        }

        // ------------------------------------------------------------------ the top is the top

        // «Alma vertical, abierto atrás» is the table turned upside down: what the page calls «de arriba» is what is up in the beam.
        [Theory]
        [InlineData(C10, 0, false)]
        [InlineData(C10, 180, false)]
        [InlineData(C10, 0, true)]
        [InlineData(SteelBeamTestKit.W21, 0, false)]
        [InlineData(SteelBeamTestKit.W21, 180, false)]
        [InlineData(Hss, 0, false)]
        [InlineData(Hss, 90, false)]
        [InlineData(Hss, 270, false)]
        public void TheTopFlangeIsTheOneOnTop(string section, int rotation, bool mirrored)
        {
            var beam = Holed(Plain(section, rotation, mirrored), Flange(SteelBeamHolePlace.TopFlange), Flange(SteelBeamHolePlace.BottomFlange), Web with { Top = 2 });
            var parts = beam.Parts();
            var (top, bottom) = (parts.GroupHoles.First(hole => hole.Group == 0), parts.GroupHoles.First(hole => hole.Group == 1));
            Assert.True(top.IsVertical && bottom.IsVertical);
            Assert.Equal((0.0, Round(-parts.Section.Height)), (Round(top.Through.MaxY), Round(bottom.Through.MinY)));
            Assert.All(parts.GroupHoles.Where(hole => hole.IsInWeb), hole => Assert.Equal((-2.0, false), (hole.Middle, hole.IsVertical))); // two inches from the top
            Assert.Equal("patín de arriba", parts.Section.FlangeName(true));
        }

        // Lying down there is no top flange: the first one is the one at the front, and the web is measured from there.
        [Theory]
        [InlineData(SteelBeamTestKit.W21, 90)]
        [InlineData(SteelBeamTestKit.W21, 270)]
        [InlineData(C10, 90)]
        [InlineData(C10, 270)]
        public void LyingDownTheFirstFlangeIsTheOneAtTheFront(string section, int rotation)
        {
            var parts = Holed(Plain(section, rotation), Flange(SteelBeamHolePlace.TopFlange), Web with { Top = 2 }).Parts();
            var half = parts.Section.Width / 2;
            Assert.Equal(Round(half), Round(parts.GroupHoles.Single(hole => hole.Group == 0).Through.MaxZ));
            Assert.Equal((Round(half - 2), true), (Round(parts.GroupHoles.Single(hole => hole.Group == 1).Middle), parts.GroupHoles.Single(hole => hole.Group == 1).IsVertical));
            Assert.Equal(("patín del frente", "patín de atrás"), (parts.Section.FlangeName(true), parts.Section.FlangeName(false)));
        }

        // In every position of an angle the holes go through its upright leg, from its top, and the other leg is not room for them.
        [Fact]
        public void TheHolesOfAnAngleGoThroughItsUprightLeg()
        {
            SteelBeamTestKit.Catalog.TryGetById(L6, out var definition);
            foreach (var position in SteelBeamEditing.PositionsOf(definition))
            {
                var parts = Holed(Plain(L6, position.Rotation, position.Mirrored), Web with { Top = 1 }).Parts();
                var hole = Assert.Single(parts.GroupHoles);
                Assert.Equal((-1.0, false, 0.5), (hole.Middle, hole.IsVertical, Round(hole.Through.MaxZ - hole.Through.MinZ)));
                Assert.Equal(Round(parts.Section.Height), Round(hole.Through.MaxY - hole.Through.MinY));
                var foot = parts.Section.Boxes.Single(box => box != hole.Through);
                var isFootOnTop = foot.MaxY > -1e-6;
                Assert.Equal(isFootOnTop ? (0.5, parts.Section.Height) : (0.0, parts.Section.Height - 0.5), (Round(parts.Section.WebRoom.From), Round(parts.Section.WebRoom.To)));
                Assert.Equal(position.Label.Contains("arriba"), isFootOnTop);
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(180)]
        public void AShortStiffenerIsAgainstTheFlangeItSays(int rotation)
        {
            SteelBeamPlacedStiffener One(SteelBeamFlange flange) => Assert.Single(Plain(C10, rotation).With(content => content with { Stiffeners = new[] { SteelBeamEditing.NewStiffener with { Height = 3, Against = flange } } }).Parts().Stiffeners);
            Assert.Equal((-0.436, -3.436), (Round(One(SteelBeamFlange.Top).Outline.Max(point => point.Y)), Round(One(SteelBeamFlange.Top).Outline.Min(point => point.Y))));
            Assert.Equal((-6.564, -9.564), (Round(One(SteelBeamFlange.Bottom).Outline.Max(point => point.Y)), Round(One(SteelBeamFlange.Bottom).Outline.Min(point => point.Y))));
        }

        // The web of a channel is at one edge of its flanges, which one depends on how it is placed.
        [Theory]
        [InlineData(0, false)]
        [InlineData(180, false)]
        [InlineData(0, true)]
        public void AHoleByTheWebOfAChannelIsSaidAtItsSide(int rotation, bool mirrored)
        {
            var small = Flange(SteelBeamHolePlace.TopFlange) with { Diameter = 0.4, Rows = 2, RowSpacing = 1.5 }; // one by the web and one by the edge
            Assert.Equal(new[] { "Troqueles 1: 1 troquel queda junto al alma: falta 1/4\" para la tuerca." }, Notices(Holed(Plain(C10, rotation, mirrored), small)).Where(notice => notice.Contains("alma")).ToArray());
        }

        // Where the web is: at the back when what is at the right of the table goes to the front.
        [Theory]
        [InlineData(0, false, 1)]
        [InlineData(180, false, -1)]
        [InlineData(0, true, -1)]
        [InlineData(90, false, 1)]
        [InlineData(270, false, -1)]
        public void TheWebOfAChannelIsAtOneSide(int rotation, bool mirrored, int side)
        {
            var section = Plain(C10, rotation, mirrored).Parts().Section;
            var web = section.Boxes[0];
            Assert.Equal(side, section.AcrossSide);
            Assert.Equal(-side, Math.Sign(section.IsUpright ? web.MinZ + web.MaxZ : web.MinY + web.MaxY + section.Height));
        }

        // ------------------------------------------------------------------ what a plate hides

        [Fact]
        public void APlateHidesOnlyWhatIsBehindIt()
        {
            // The one the page starts with is shorter than the section: its two flanges go past it.
            var beam = SteelBeamEditing.Start(SteelBeamTestKit.Catalog);
            var box = beam.Parts().PlateAt(false).Box;
            var steel = SteelBeamViews.Build(beam, SteelBeamTestKit.Catalog, SteelBeamViewKind.LateralLeft).Shapes.Where(shape => shape.Kind == SteelBeamShapeKind.Profile).ToArray();
            Assert.Equal((2, 2), (steel.Count(shape => !shape.IsHidden), steel.Count(shape => shape.IsHidden)));
            Assert.All(steel, shape => Assert.All(shape.Points, point => Assert.True(shape.IsHidden ? point.Y <= box.MaxY + 1e-6 && point.Y >= box.MinY - 1e-6 : point.Y >= box.MaxY - 1e-6 || point.Y <= box.MinY + 1e-6)));
            Assert.Equal((0.0, -20.7), (Round(steel.Max(shape => shape.Points.Max(point => point.Y))), Round(steel.Min(shape => shape.Points.Min(point => point.Y)))));

            // A plate that covers it all hides it all, in one outline.
            var whole = beam.With(content => content with { Left = content.Left with { Plate = content.Left.Plate with { Height = 24 } } });
            Assert.True(Assert.Single(SteelBeamViews.Build(whole, SteelBeamTestKit.Catalog, SteelBeamViewKind.LateralLeft).Shapes, shape => shape.Kind == SteelBeamShapeKind.Profile).IsHidden);

            // A gusset under a plate that does not reach it is seen.
            var gusset = beam.With(content => content with { Gussets = new[] { SteelBeamEditing.NewGusset } });
            Assert.False(Assert.Single(SteelBeamViews.Build(gusset, SteelBeamTestKit.Catalog, SteelBeamViewKind.LateralLeft).Shapes, shape => shape.Kind == SteelBeamShapeKind.Gusset).IsHidden);
        }

        [Fact]
        public void WhatIsBehindTheAnglesIsHidden()
        {
            var beam = Beam.With(content => content with
            {
                Left = new SteelBeamEnd(SteelBeamEndKind.WebAngles, null, SteelBeamEditing.AnglesFor(Beam.Parts().Section)), Stiffeners = new[] { SteelBeamEditing.NewStiffener },
            });
            bool[] Hidden(SteelBeamViewKind kind) => SteelBeamViews.Build(beam, SteelBeamTestKit.Catalog, kind).Shapes.Where(shape => shape.Kind == SteelBeamShapeKind.Stiffener).Select(shape => shape.IsHidden).Distinct().ToArray();
            Assert.Equal(new[] { true }, Hidden(SteelBeamViewKind.LateralLeft));
            Assert.Equal(new[] { false }, Hidden(SteelBeamViewKind.LateralRight));
        }

        // In the plan the front is below: a bearing plate moved to the front has its holes there.
        [Fact]
        public void ThePlanHasTheFrontBelow()
        {
            var beam = Beam.With(content => content with { Right = content.Right with { Plate = content.Right.Plate with { Shift = SteelBeamShift.Front, ShiftOffset = 3 } } });
            Assert.Equal(-3, Round(SteelBeamViews.Build(beam, SteelBeamTestKit.Catalog, SteelBeamViewKind.Planta).Shapes.Where(shape => shape.IsCircle).Average(shape => shape.Points[0].Y)));
        }

        // ------------------------------------------------------------------ where each measure goes

        [Fact]
        public void EachMeasureOfAnAngleGoesToItsLeg()
        {
            var angles = SteelBeamEditing.AnglesFor(Beam.Parts().Section) with { SectionId = L6, LongLegOnWeb = true, WebGage = 3.5, OtherGage = 2 };
            SteelBeamPlacedAngle One(SteelBeamWebAngles one) => Beam.With(content => content with { Right = new SteelBeamEnd(SteelBeamEndKind.WebAngles, null, one) }).Parts().AnglesAt(true).First(each => each.IsFront);
            Assert.Equal((6.0, 4.0), (One(angles).WebLeg, One(angles).OtherLeg));
            Assert.Equal((4.0, 6.0), (One(angles with { LongLegOnWeb = false }).WebLeg, One(angles with { LongLegOnWeb = false }).OtherLeg));
            Assert.Equal((292 - 3.5, 2.175), (One(angles).WebHoleX, Round(One(angles).OtherHoleZ)));
        }

        [Fact]
        public void TheColumnsAndTheRowsOfAGroupGoOnFromTheFirst()
        {
            double[] Xs(SteelBeamHoleGroup group) => Holed(Beam, group).Parts().GroupHoles.Select(hole => Round(hole.X)).Distinct().ToArray();
            Assert.Equal(new[] { 268.0, 265, 262 }, Xs(Web with { Columns = 3, From = SteelBeamFrom.RightEnd }));
            Assert.Equal(new[] { -4.0, -7 }, Holed(Beam, Web with { Rows = 2, Top = 4 }).Parts().GroupHoles.Select(hole => Round(hole.Middle)).ToArray());
        }

        [Fact]
        public void ThePlateOfAGussetHasTheWidthItSays()
        {
            double Width(double? width) => Assert.Single(Beam.With(content => content with { Gussets = new[] { SteelBeamEditing.NewGusset with { Plate = new SteelBeamGussetPlate(0.5, width) } } }).Parts().GussetPlates).Width;
            Assert.Equal((6.5, 5.0), (Width(null), Width(5)));
        }

        // ------------------------------------------------------------------ what is said

        [Fact]
        public void HolesThatAreOverOthersAreSaidWhateverMakesThem()
        {
            const string Said = "Troqueles 1: se enciman: sepáralos más.";
            var row = Web with { Columns = 3, ColumnSpacing = 3, Count = 2, Every = 12 };
            Assert.Empty(Notices(Holed(Beam, row)));
            Assert.Equal(new[] { Said }, Notices(Holed(Beam, row with { Every = 3 }))); // the second time starts among the first
            Assert.Equal(new[] { Said }, Notices(Holed(Beam, row with { Every = 2.9 })));
            Assert.Equal(new[] { Said }, Notices(Holed(Beam, Web with { SlotLength = 3, Count = 3, Every = 1 })));
            Assert.Empty(Notices(Holed(Beam, Web with { SlotLength = 3, Count = 3, Every = 3.1 })));
            Assert.Empty(Notices(Holed(Beam, Web, Web with { At = 24.6, Top = 10.95 }))); // askew: they are near, and do not touch
            Assert.Equal(new[] { "Troqueles 1: se enciman con los del grupo 3.", "Troqueles 3: se enciman con los del grupo 1." }, Notices(Holed(Beam, Web, Web with { At = 60 }, Web)));

            // A hole that two groups have is one hole.
            string Work(params SteelBeamHoleGroup[] groups) => SteelBeamBom.WorkOf(Holed(Beam, groups).Parts());
            Assert.Equal(" (troqueles: 1 en el alma)", Work(Web, Web));
            var pair = Flange(SteelBeamHolePlace.BothFlanges) with { Rows = 2, RowSpacing = 3.5 };
            Assert.Equal(" (troqueles: 4 en los patines)", Work(pair));
            Assert.Equal(" (troqueles: 4 en los patines)", Work(pair, pair));
        }

        // The row that is apart may be over another one of the plate.
        [Fact]
        public void TheRowOfBelowOverAnotherIsSaid()
        {
            SteelBeam Lower(double lower) => Beam.With(content => content with { Left = content.Left with { Plate = content.Left.Plate with { Holes = SteelBeamTestKit.Grid(5) with { LowerRow = lower } } } }); // 18" with rows at 3, 6, 9, 12 and 15
            const string Said = "Extremo izquierdo: hay barrenos que se enciman: sepáralos más.";
            Assert.Empty(Notices(Lower(1.5)));
            Assert.Equal(new[] { Said }, Notices(Lower(2.5)));
            Assert.Equal(new[] { Said }, Notices(Lower(3))); // the same place
            Assert.Equal(new[] { 9, 10, 11, 12 }, SteelBeamRules.HoleNoticesOf(Lower(2.5).Parts(), Lower(2.5).Parts().PlateAt(false)).Single().Holes);
        }

        [Fact]
        public void OnlyWhatIsOnThePlateFallsOnIt()
        {
            const string Said = "cae sobre la placa de apoyo";
            bool Falls(string section, int rotation, SteelBeamHolePlace place)
            {
                var beam = Holed(Plain(section, rotation), Flange(place) with { From = SteelBeamFrom.RightEnd, At = 4 }).With(content => content with { Right = new SteelBeamEnd(SteelBeamEndKind.BearingPlate, SteelBeamTestKit.BearingPlate()) });
                return SteelBeamRules.GroupNoticesOf(beam.Parts(), 0).Any(notice => notice.Contains(Said));
            }

            Assert.True(Falls(SteelBeamTestKit.W21, 0, SteelBeamHolePlace.BottomFlange));
            Assert.False(Falls(SteelBeamTestKit.W21, 0, SteelBeamHolePlace.TopFlange));
            Assert.False(Falls(SteelBeamTestKit.W21, 90, SteelBeamHolePlace.BottomFlange)); // it is upright, at the back
            Assert.True(Falls(C10, 90, SteelBeamHolePlace.Web)); // open to the top, its web is what is on the plate
            Assert.False(Falls(C10, 270, SteelBeamHolePlace.Web));
        }

        [Fact]
        public void ACutThatDoesNotFitInTheStiffenerIsAnError()
        {
            SteelBeam With(double clip) => Beam.With(content => content with { Stiffeners = new[] { SteelBeamEditing.NewStiffener with { Clip = clip } } });
            Assert.Empty(SteelBeamRules.ErrorsOf(With(2.7), SteelBeamTestKit.Catalog));
            Assert.Equal("Atiesadores 1: su chaflán no cabe en la placa: va hasta 2 11/16\".", Assert.Single(SteelBeamRules.ErrorsOf(With(5), SteelBeamTestKit.Catalog)));
        }

        // As many as the limits let: the notices are worked out at every change of the page.
        [Fact]
        public void ManyStiffenersAreLookedAtOnce()
        {
            var many = Beam.With(content => content with { Stiffeners = Enumerable.Range(0, 50).Select(at => SteelBeamEditing.NewStiffener with { From = SteelBeamFrom.LeftEnd, At = 10 + at * 0.4, Count = 50, Spacing = 45, Thickness = 0.25 }).ToArray() }) with { Length = 2400 };
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Assert.Empty(Enumerable.Range(0, 50).SelectMany(at => SteelBeamRules.StiffenerNoticesOf(many.Parts(), at)));
            Assert.True(watch.Elapsed.TotalSeconds < 30, watch.Elapsed.ToString()); // it was 36 s, for one time; it takes 1 s, and 12 s with the computer at its limit
        }

        [Fact]
        public void WhatDoesNotTouchTheBeamIsSaid()
        {
            string[] Errors(SteelBeam beam) => SteelBeamRules.ErrorsOf(beam, SteelBeamTestKit.Catalog).ToArray();
            SteelBeam Left(Func<SteelBeamPlate, SteelBeamPlate> change) => Beam.With(content => content with { Left = content.Left with { Plate = change(content.Left.Plate) } });
            const string Off = "Extremo izquierdo: la placa no toca la viga: revisa su altura y cuánto se corre.";
            Assert.Equal(new[] { Off }, Errors(Left(plate => plate with { Shift = SteelBeamShift.Front, ShiftOffset = 100 })));
            Assert.Equal(new[] { Off }, Errors(Left(plate => plate with { HeightMode = SteelBeamPlateHeight.AboveTop, HeightOffset = 18 })));
            Assert.Equal(new[] { Off }, Errors(Left(plate => plate with { HeightMode = SteelBeamPlateHeight.BelowTop, HeightOffset = 21 })));
            Assert.Empty(Errors(Left(plate => plate with { HeightMode = SteelBeamPlateHeight.AboveTop, HeightOffset = 17 })));
            Assert.Equal(new[] { "Las dos placas de apoyo se enciman: la viga es muy corta para ellas." }, Errors(Beam.With(content => content with { Left = content.Right }) with { Length = 10 }));

            var gussets = Beam.With(content => content with { Left = content.Left with { Plate = content.Left.Plate with { Height = 40 } }, Gussets = new[] { SteelBeamEditing.NewGusset with { Count = 3, Spacing = 4 } } });
            Assert.Equal(new[] { "Cartabones 1: los de las orillas se salen de la viga, que mide 6 1/2\" de ancho." }, Notices(gussets));
            Assert.Empty(Notices(gussets.With(content => content with { Gussets = new[] { content.Gussets[0] with { Spacing = 2.5 } } })));

            var twice = SteelBeamEditing.NewStiffener;
            Assert.Equal(new[] { "Atiesadores 1: se enciman con los del grupo 2.", "Atiesadores 2: se enciman con los del grupo 1." }, Notices(Beam.With(content => content with { Stiffeners = new[] { twice, twice } })));
            Assert.Empty(Notices(Beam.With(content => content with { Stiffeners = new[] { twice with { Sides = SteelBeamStiffenerSides.Front }, twice with { Sides = SteelBeamStiffenerSides.Back } } })));
        }

        [Fact]
        public void AStiffenerIsOnlyByWhatIsAtItsSideAndAtItsHeight()
        {
            var angles = SteelBeamEditing.AnglesFor(Beam.Parts().Section) with { AtBothSides = false };
            SteelBeam With(SteelBeamStiffenerSides sides) => Beam.With(content => content with
            {
                Right = new SteelBeamEnd(SteelBeamEndKind.WebAngles, null, angles), Stiffeners = new[] { SteelBeamEditing.NewStiffener with { From = SteelBeamFrom.RightEnd, At = 3, Sides = sides } },
            });
            Assert.Single(Notices(With(SteelBeamStiffenerSides.Front)));
            Assert.Empty(Notices(With(SteelBeamStiffenerSides.Back)));

            var small = SteelBeamEditing.NewStiffener with { From = SteelBeamFrom.LeftEnd, At = 24, Height = 3 };
            SteelBeam Group(SteelBeamHoleGroup group) => Holed(Beam, group).With(content => content with { Stiffeners = new[] { small } });
            Assert.Empty(Notices(Group(Web with { Top = 15 })));
            Assert.Equal(new[] { "Troqueles 1: 1 troquel cae sobre un atiesador." }, Notices(Group(Web with { Top = 2.5 })));
            var flange = Flange(SteelBeamHolePlace.TopFlange) with { Rows = 2, RowSpacing = 3.5, Diameter = 0.6875 };
            Assert.Equal(new[] { "Troqueles 1: 2 troqueles quedan junto a un atiesador: no entra la tuerca." }, Notices(Group(flange)));
            Assert.Empty(Notices(Group(flange with { Place = SteelBeamHolePlace.BottomFlange }))); // it does not reach that one
        }

        [Fact]
        public void HolesInTheSamePlaceAreAnErrorAndSoIsAnEndWithNothingLeft()
        {
            string Error(Func<SteelBeamContent, SteelBeamContent> change, double length = 292) => Assert.Single(SteelBeamRules.ErrorsOf(Beam.With(change) with { Length = length }, SteelBeamTestKit.Catalog));
            Assert.Equal("Troqueles 1: hay troqueles en el mismo lugar: escribe cada cuánto van.", Error(content => content with { HoleGroups = new[] { Web with { Columns = 3, ColumnSpacing = 0 } } }));
            Assert.Equal("Extremo izquierdo: hay barrenos en el mismo lugar: escribe cada cuánto van.", Error(content => content with { Left = content.Left with { Plate = content.Left.Plate with { Holes = content.Left.Plate.Holes with { Pitch = 0 } } } }));
            Assert.Equal("Extremo derecho: hay barrenos en el mismo lugar: escribe cada cuánto van.", Error(content => content with { Right = new SteelBeamEnd(SteelBeamEndKind.WebAngles, null, SteelBeamEditing.AnglesFor(Beam.Parts().Section) with { Pitch = 0 }) }));
            Assert.Equal("Las placas de los extremos no dejan largo para el perfil.",
                Error(content => content with { Left = content.Left with { Plate = content.Left.Plate with { Thickness = 5.8 } }, Right = SteelBeamEnd.Nothing }, 6.5));
            var cope = new SteelBeamCope(150, 10.2);
            Assert.Equal("Extremo derecho: el despatinado no deja alma.", Error(content => content with { Right = SteelBeamEnd.Nothing with { TopCope = cope with { Length = 5 }, BottomCope = cope with { Length = 5 } } }));
            Assert.Equal("El despatinado de arriba de los dos extremos se junta: no queda patín.", Error(content => content with { Left = content.Left with { TopCope = cope }, Right = content.Right with { TopCope = cope } }));
        }

        [Fact]
        public void ADeepCopeAtBothSidesIsSaid()
        {
            string[] Of(double depth) => SteelBeamRules.CopeNoticesOf(Beam.With(content => content with { Right = SteelBeamEnd.Nothing with { TopCope = new SteelBeamCope(4, depth), BottomCope = new SteelBeamCope(4, 1) } }).Parts(), true).ToArray();
            Assert.Empty(Of(4)); // 20% of 20.7 is 4.14
            Assert.Contains("más de 20%", Assert.Single(Of(4.3)));
        }

        // ------------------------------------------------------------------ the BOM

        [Fact]
        public void PiecesThatAreCutInAnotherWayAreNotTheSamePiece()
        {
            var angles = SteelBeamEditing.AnglesFor(Beam.Parts().Section) with { SectionId = L6 };
            SteelBeam Ends(SteelBeamWebAngles right) => Beam.With(content => content with { Left = new SteelBeamEnd(SteelBeamEndKind.WebAngles, null, angles), Right = new SteelBeamEnd(SteelBeamEndKind.WebAngles, null, right) });
            int[] Counts(SteelBeam beam, string category) => SteelBeamBom.Build(beam, SteelBeamTestKit.Catalog).Components[0].Pieces.Where(piece => piece.Category == category).Select(piece => piece.Quantity).ToArray();
            Assert.Equal(new[] { 4 }, Counts(Ends(angles), SteelBeamBom.Angle));
            Assert.Equal(new[] { 2, 2 }, Counts(Ends(angles with { LongLegOnWeb = false }), SteelBeamBom.Angle));
            Assert.Equal(new[] { 2, 2 }, Counts(Ends(angles with { FirstRow = 1.5 }), SteelBeamBom.Angle));

            SteelBeam Stiffened(double clip) => Beam.With(content => content with { Stiffeners = new[] { SteelBeamEditing.NewStiffener, SteelBeamEditing.NewStiffener with { At = 20, Clip = clip } } });
            Assert.Equal(new[] { 4 }, Counts(Stiffened(0.75), SteelBeamBom.Stiffener));
            Assert.Equal(new[] { 2, 2 }, Counts(Stiffened(0), SteelBeamBom.Stiffener));
        }

        // The beam that receives it only says whether they clash: two beams made alike are one item of the total.
        [Fact]
        public void TheReceivingBeamDoesNotMakeItAnotherPiece()
        {
            string Mark(string receiver) => SteelBeamBom.Build(Beam.With(content => content with { Right = content.Right with { ReceivingSectionId = receiver } }), SteelBeamTestKit.Catalog).Components[0].ProfileId;
            Assert.Equal(Mark(null), Mark("AISC-W-W24X55"));
        }

        // Its flanges are only at one side: the cope would be another one.
        [Fact]
        public void AChannelDoesNotReceiveABeam() => Assert.Null(Beam.With(content => content with { Right = content.Right with { ReceivingSectionId = C10 } }).Parts().ReceiverAt(true));

        [Fact]
        public void AnotherSectionTakesTheAnglesOfferedForItAndKeepsTheOnesOfTheUser()
        {
            var offered = SteelBeamEditing.AnglesFor(Beam.Parts().Section);
            SteelBeamWebAngles After(SteelBeamWebAngles angles) => SteelBeamEditing.WithSection(Beam.Content with { Right = new SteelBeamEnd(SteelBeamEndKind.WebAngles, null, angles) }, "AISC-W-W12X26", SteelBeamTestKit.Catalog).Right.Angles;
            Assert.Equal(SteelBeamEditing.AnglesFor(SteelBeamSection.Of(new SteelBeamContent { SectionId = "AISC-W-W12X26" }, SteelBeamTestKit.Catalog)), After(offered));
            Assert.Equal(offered with { Setback = 0.75 }, After(offered with { Setback = 0.75 }));
        }

        // ------------------------------------------------------------------ the templates

        private static readonly SessionId Session = new SessionId(7);

        private static RackEmbedDocument View(SteelBeam beam, string id) => new RackEmbedStore().Deserialize(SteelBeamDesign.PayloadOf(SteelBeamDesign.JsonOf(beam), id, beam.Name, SteelBeamViewKind.Frontal));

        private static DrawingTemplatesRegister Register(params SteelBeamTemplate[] templates) => templates.Length == 0 ? DrawingTemplatesRegister.Empty : DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.WithBeams(templates));

        private static SteelBeamWritePlan Plan(SteelBeamWriteRequest request, DrawingTemplatesRegister register, params RackEmbedDocument[] views) => SteelBeamDoorRules.PlanWrite(request, "Viga 1", new SteelBeamDrawing(views, register), SteelBeamTestKit.Catalog);

        private static SteelBeamWriteRequest Ask(SteelBeamTemplateAction action, SteelBeamTemplate template) => new SteelBeamWriteRequest(1, Session, null, null, Array.Empty<SteelBeamViewKind>()) { TemplateAction = action, Template = template };

        // The page cannot say what a template does to a beam of another length: the answer names it.
        [Fact]
        public void ABeamThatIsShortForItsTemplateIsNamed()
        {
            var template = new SteelBeamTemplate("T1", "V-1", Plain(SteelBeamTestKit.W21).Content);
            var (shortOne, longOne) = (SteelBeamTemplates.Follow(new SteelBeam { Name = "Corta", Length = 100 }, template), SteelBeamTemplates.Follow(new SteelBeam { Name = "Larga", Length = 200 }, template));
            var changed = template with { Content = template.Content with { HoleGroups = new[] { Web with { At = 150 } } } };
            var plan = Plan(Ask(SteelBeamTemplateAction.Save, changed), Register(template), View(shortOne, "A"), View(longOne, "B"));
            Assert.True(plan.CanWrite);
            Assert.Equal(new[] { "Por su largo, revisa los avisos de la viga «Corta»: ábrela en la página." }, plan.Notes);

            var byPoints = new SteelBeamWriteRequest(1, Session, new SteelBeam { Length = 100, Content = changed.Content }, null, new[] { SteelBeamViewKind.Frontal });
            Assert.Empty(Plan(byPoints, Register()).Notes); // the page showed them
            Assert.Equal(new[] { "Con ese largo hay avisos. Troqueles 1: 1 troquel queda fuera del largo del perfil." }, Plan(byPoints with { ByTwoPoints = true }, Register()).Notes);
        }

        // A template is renamed and deleted also when a beam of it has a section the catalog does not have: its lines are not touched.
        [Fact]
        public void OnlyASavedTemplateDrawsItsBeamsAgain()
        {
            var template = new SteelBeamTemplate("T1", "V-1", Beam.Content with { SectionId = "AISC-W-W99X999" });
            var view = View(SteelBeamTemplates.Follow(Beam, template), "A");
            foreach (var action in new[] { SteelBeamTemplateAction.Rename, SteelBeamTemplateAction.Delete })
            {
                var plan = Plan(Ask(action, template with { Name = "Otra" }), Register(template), view);
                Assert.True(plan.CanWrite, plan.Reason);
                Assert.False(Assert.Single(plan.Racks).Redraws);
            }

            Assert.True(Assert.Single(Plan(Ask(SteelBeamTemplateAction.Save, template with { Content = Beam.Content }), Register(template), view).Racks).Redraws);
        }

        // One that only a beam carried is of the drawing: it does not go with the last beam that carried it, and one that cannot join says so.
        [Fact]
        public void ATemplateIsNotLostInSilence()
        {
            var template = new SteelBeamTemplate("T1", "V-1", Beam.Content);
            var carrier = SteelBeamTemplates.Follow(Beam, template);
            var changed = carrier.With(content => content with { CopeRadius = 0.75 });
            var plan = Plan(new SteelBeamWriteRequest(1, Session, changed, "A", Array.Empty<SteelBeamViewKind>()), Register(), View(carrier, "A"));
            Assert.Null(plan.Beam.TemplateId);
            Assert.Equal("V-1", Assert.Single(DrawingTemplatesRegister.Parse(plan.RegisterJson).Beams).Name);

            // Also when the page had already let it go, or took another one.
            var second = new SteelBeamTemplate("T2", "V-2", changed.Content);
            foreach (var beam in new[] { SteelBeamTemplates.LetGo(changed), SteelBeamTemplates.Follow(changed, second) })
                Assert.Equal(new[] { "V-1", "V-2" }, DrawingTemplatesRegister.Parse(Plan(new SteelBeamWriteRequest(1, Session, beam, "A", Array.Empty<SteelBeamViewKind>()), Register(second), View(carrier, "A")).RegisterJson).Beams.Select(one => one.Name).OrderBy(name => name).ToArray());

            var taken = Plan(new SteelBeamWriteRequest(1, Session, carrier, null, new[] { SteelBeamViewKind.Frontal }), Register(template with { Id = "T2" }));
            Assert.Null(taken.Beam.TemplateId);
            Assert.Equal(new[] { "El dibujo ya tiene otra plantilla «V-1»: la viga no sigue ninguna." }, taken.Notes);
        }

        // ------------------------------------------------------------------ what is read

        [Theory]
        [InlineData("Left", "Plate", "HoleDiameter")]
        [InlineData("Left", null, "TopCopeLength")]
        [InlineData("Left", null, "BottomCopeLength")]
        [InlineData("Gussets", null, "PlateThickness")]
        public void HalfAPieceIsNotReadAsNone(string place, string inside, string name)
        {
            var beam = Beam.With(content => content with
            {
                Left = content.Left with { TopCope = new SteelBeamCope(4, 1), BottomCope = new SteelBeamCope(4, 1) }, Gussets = new[] { SteelBeamEditing.NewGusset with { Plate = new SteelBeamGussetPlate(0.5, 5) } },
            });
            var json = JsonNode.Parse(SteelBeamDesign.JsonOf(beam));
            var at = json["SteelBeam"]["Content"][place];
            if (at is JsonArray list) at = list[0];
            if (inside != null) at = at[inside];
            Assert.True(at.AsObject().Remove(name));
            Assert.Contains(name, Assert.Throws<InvalidOperationException>(() => SteelBeamDesign.Read(json.ToJsonString())).Message);
        }
    }
}
