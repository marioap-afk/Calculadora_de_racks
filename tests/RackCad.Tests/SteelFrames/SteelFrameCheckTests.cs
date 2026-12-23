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
using S = RackCad.Application.Systems.SteelFrames.SteelFrameJointState;

namespace RackCad.Tests
{
    /// <summary>I-88 (ADR-0087, D-81 and D-82): the frame looks at whether its pieces agree and, when they do not, proposes how to make them.</summary>
    public class SteelFrameCheckTests
    {
        private static readonly SteelFrame Bare = SteelFrameTestKit.Bare;

        private static SteelFrame Mixed(K? column, K? beam) => SteelFrameTestKit.Mixed(column is { } one ? SteelFrameTestKit.Sketch(one) : Bare, beam is { } other ? SteelFrameTestKit.Sketch(other) : Bare);

        [Fact]
        public void EveryJointThatIsChosenAgreesInBothPieces()
        {
            foreach (var kind in SteelFrameJoints.All)
            {
                var check = SteelFrameTestKit.Sketch(kind).Check();
                Assert.True(check.Fits && check.AreEqual, kind.ToString());
                Assert.Equal((S.Fits, S.Fits, 0), (check.Left.State, check.Right.State, check.OpenCount));
                Assert.Equal(kind, SteelFrameJoints.KindOf(check.Left));
                Assert.All(check.Left.Pairs, pair => Assert.True(pair.Fits && pair.Beam.Count > 0));
                Assert.Contains("caen uno frente al otro", check.Left.Why);
            }

            Assert.Equal(9, SteelFrameJoints.All.Distinct().Count());
            Assert.Equal(Enum.GetValues<K>().Length, SteelFrameJoints.All.Count);
        }

        [Fact]
        public void EachWayOfNotAgreeingIsSaid()
        {
            void Is(S state, string why, SteelFrame frame)
            {
                var joint = frame.Check().Left;
                Assert.True(state == joint.State && joint.Why.Contains(why, StringComparison.Ordinal), joint.State + ": " + joint.Why);
                Assert.False(frame.Check().Fits);
                Assert.Equal((1, 2), (frame.Check().OpenCount, frame.Check().Open.Count)); // the two are the same one
                Assert.Empty(frame.Errors()); // it can be inserted as it is (D-86)
            }

            Is(S.None, "Elige cómo se unen", Bare);
            Is(S.ColumnMissing, "La viga trae placa de extremo de 1/2\" con cartabón y 12 barrenos Ø 13/16\". La columna no trae", Mixed(null, K.HaunchPlate));
            Is(S.ColumnMissing, "barrenos en su tapa", Mixed(null, K.OverPlates));
            Is(S.BeamMissing, "La columna trae una ménsula. La viga no trae nada en su punta.", Mixed(K.Bracket, null));
            Is(S.Different, "La viga trae barrenos en su alma, para una placa de cortante. La columna trae una ménsula.", Mixed(K.Bracket, K.ShearTab));
            Is(S.Different, "para los ángulos de la viga", Mixed(K.WebAngles, K.EndPlate));
            Is(S.HolesApart, "12 barrenos en la viga y 16 en la columna", Mixed(K.EndPlate, K.HaunchPlate));

            SteelFrame Seat(Func<SteelBeamHoleGroup, SteelBeamHoleGroup> change) => Mixed(K.Seat, K.Seat) is var frame ? frame.WithBeam(frame.Content.Beam with { HoleGroups = frame.Content.Beam.HoleGroups.Select(change).ToArray() }) : null;
            Is(S.HolesApart, "Los de la viga quedan a 3 1/2\" del paño de la columna y los de la columna, a 2 1/2\"", Seat(group => group with { At = 3 }));
            Is(S.HolesApart, "Ø 15/16\" en la viga y Ø 13/16\" en la columna", Seat(group => group with { Diameter = 0.9375 }));
            Is(S.HolesApart, "ramil de 4\" en la viga y de 3 1/2\" en la columna", Seat(group => group with { RowSpacing = 4 }));
            // A column made for a deeper beam holds this one lower than it comes.
            var lower = Mixed(K.Seat, K.Seat).WithBeam(Mixed(K.Seat, K.Seat).Content.Beam with { SectionId = "AISC-W-W18X50" });
            Is(S.HolesApart, "El asiento queda 2 11/16\" abajo de la viga", lower);
            Assert.Contains("La columna espera una viga W21X44 y llega una W18X50.", lower.Check().Left.Why);
        }

        // Less than what a hole has more than its bolt is nothing, and a slot gives more; the beam goes in as far as its holes ask, and not past the column.
        [Fact]
        public void AHoleHasASixteenthToSpare()
        {
            var frame = SteelFrameTestKit.Sketch(K.Seat);
            SteelFrame Changed(double by, double gage, double? slot) => frame.WithBeam(frame.Content.Beam with { HoleGroups = frame.Content.Beam.HoleGroups.Select(one => one with { At = one.At + by, RowSpacing = one.RowSpacing + gage, SlotLength = slot }).ToArray() });
            Assert.Equal(new[] { true, false }, new[] { 0.12, 0.13 }.Select(gage => Changed(0, gage, null).Check().Fits));
            Assert.Equal(new[] { 0.5, 0.4, 0.0 }, new[] { 0, 0.1, 0.5 }.Select(by => Math.Round(Changed(by, 0, null).Parts().Left.Gap, 6)));
            Assert.All(new[] { 0.1, 0.5 }, by => Assert.True(Changed(by, 0, null).Check().Fits));
            Assert.False(Changed(1, 0, null).Check().Fits); // it would go into the column
            Assert.Equal(new[] { true, false }, new[] { 0.4, 1.0 }.Select(by => Changed(0.5 + by, 0, 0.8125 + 1.9).Check().Fits && !Changed(0.5 + by, 0, null).Check().Fits));
        }

        // The holes of a column made by hand are as good as the ones it has for a beam: the bolt goes through all the same.
        [Fact]
        public void TheHolesOfAGroupOfTheColumnCount()
        {
            var plate = new SteelBeamPlate { Width = 8, Height = 20, Thickness = 0.5, Holes = new SteelBeamHoles(0.8125, 4, 2, 4, 5.5) };
            var beam = Bare.Content.Beam with { Left = new SteelBeamEnd(SteelBeamEndKind.EndPlate, plate), Right = new SteelBeamEnd(SteelBeamEndKind.EndPlate, plate) };
            var frame = Bare.WithBeam(beam);
            var first = frame.Check().Left.Shown.Beam.Min(hole => hole.Along);
            SteelFrame Grouped(double at) => frame.Both(side => side with { Column = side.Column with { HoleGroups = new[] { new SteelColumnHoleGroup { Place = SteelColumnPlace.First, Diameter = 0.8125, Across = 2, Rows = 4, Gage = 5.5, Pitch = 4, From = SteelColumnFrom.Top, At = 6 + at } } } });
            var check = Grouped(first).Check();
            Assert.Equal((S.Fits, S.Fits), (check.Left.State, check.Right.State)); // the other column is turned around
            Assert.Equal("barrenos en su patín", check.Left.OfColumnText);
            Assert.Equal(S.ColumnMissing, Grouped(first + 1).Check().Left.State);
        }

        // A plate without holes is welded on site, and it is said.
        [Fact]
        public void APlateWithoutHolesIsWelded()
        {
            var beam = SteelFrameTestKit.Sketch(K.EndPlate).Content.Beam;
            SteelBeamEnd Bored(SteelBeamEnd end) => end with { Plate = end.Plate with { Holes = null } };
            var frame = Bare.WithBeam(beam with { Left = Bored(beam.Left), Right = Bored(beam.Right) });
            Assert.True(frame.Check().Left.IsWelded);
            Assert.Contains("se suelda a la columna en obra", frame.Check().Left.Why);
            Assert.Contains("Uniones A y B: va soldada en obra: sus placas no traen barrenos.", frame.Notices());
        }

        // ------------------------------------------------------------------ the proposals

        // Whatever a column has and whatever the beam does, there is a way, and every one of them ends in two pieces that agree.
        [Fact]
        public void EveryProposalMakesTheJointAgree()
        {
            var kinds = SteelFrameJoints.All.Select(kind => (K?)kind).Append(null).ToArray();
            var (seen, single) = (0, 0);
            foreach (var column in kinds)
                foreach (var beam in kinds)
                {
                    var frame = Mixed(column, beam);
                    var where = "column " + column + ", beam " + beam;
                    Assert.True(frame.Errors().Count == 0, where + ": " + string.Join(" | ", frame.Errors()));
                    var fixes = frame.Fixes();
                    Assert.True(fixes.Count == 0 == frame.Check().Left.Fits, where + ": " + frame.Check().Left.State + ", " + fixes.Count);
                    foreach (var fix in fixes)
                    {
                        seen++;
                        if (fix.ChangesColumn != fix.ChangesBeam) single++;
                        var after = fix.Frame.Check();
                        Assert.True(after.Fits && fix.Frame.Errors().Count == 0, where + ", " + fix.Text + ": " + after.Left.Why + " | " + after.Right.Why + " | " + string.Join(" | ", fix.Frame.Errors()));
                        Assert.Equal(fix.ChangesBeam, !fix.Frame.Content.Beam.Equals(frame.Content.Beam));
                        Assert.Equal(fix.ChangesColumn, !fix.Frame.Content.Left.Column.Equals(frame.Content.Left.Column));
                        Assert.Equal((frame.Span, frame.Height, frame.Name), (fix.Frame.Span, fix.Frame.Height, fix.Frame.Name));
                        Assert.Empty(fix.Frame.Fixes()); // there is nothing else to do
                    }
                }

            Assert.True(seen > 200 && single > 90, seen + ", " + single);
        }

        // The case of the Owner: the column has nothing for the beam. What is recommended is to give it to the column, and everything it had is still there.
        [Fact]
        public void TheColumnOfATemplateKeepsWhatItHas()
        {
            var linked = Mixed(null, K.HaunchPlate).Both(side => side with { ColumnTemplateId = "K1", ColumnTemplateName = "C-2" }) is var frame ? frame with { Content = frame.Content with { BeamTemplateId = "B1", BeamTemplateName = "V-1" } } : null;
            var fixes = linked.Fixes();
            Assert.Equal(new[] { ("Arreglar la columna", true, false), ("Poner otra unión en las dos piezas", true, true) }, fixes.Select(fix => (fix.Header, fix.ChangesColumn, fix.ChangesBeam)));
            Assert.Equal("Barrenar su patín igual que la placa de la viga, y ponerle atiesadores", fixes[0].Text);
            var after = fixes[0].Frame.Content;
            foreach (var side in new[] { after.Left, after.Right })
            {
                var had = SteelFrameTestKit.ColumnC2;
                Assert.Equal(had, side.Column with { Arrivals = had.Arrivals, Stiffeners = had.Stiffeners });
                Assert.Equal(("K1", "C-2", true), (side.ColumnTemplateId, side.ColumnTemplateName, side.IsColumnChanged)); // it says it has changes of this frame
            }

            Assert.Equal((linked.Content.Beam, "B1", false), (after.Beam, after.BeamTemplateId, after.IsBeamChanged));

            // What it changes, in the words of the BOM and said of one column.
            var change = SteelFramePieces.ColumnChange(linked.Parts().Left, fixes[0].Frame.Parts().Left);
            Assert.Equal(new[] { "Atiesador 1/2\" × 5 3/4\" × 10.89\", chaflán 3/4\", 4 piezas", "12 barrenos Ø 13/16\" en su patín derecho, gramil 5 1/2\", de 3\" a 29 1/2\" abajo del borde de arriba de la viga" }, change.Added.Select(line => line.Said));
            Assert.Empty(change.Removed);
            Assert.True(SteelFramePieces.BeamChange(linked.Parts(), fixes[0].Frame.Parts()).IsEmpty);
            var both = SteelFramePieces.BeamChange(Bare.Parts(), SteelFrameTestKit.Sketch().Parts(), true);
            Assert.All(both.Added, line => Assert.Equal(1, line.Count));
            Assert.Equal(3, both.Added.Count);
        }

        // The other way around: the beam is changed at its two tips, and what it has in its middle stays.
        [Fact]
        public void TheBeamKeepsWhatIsNotOfItsJoint()
        {
            var stiffener = new SteelBeamStiffener { From = SteelBeamFrom.Center, At = 0, Count = 1, Spacing = 1, Thickness = 0.5, Clip = 0.75 };
            var hole = new SteelBeamHoleGroup { Place = SteelBeamHolePlace.Web, Diameter = 0.8125, Rows = 2, Columns = 1, RowSpacing = 4, From = SteelBeamFrom.Center, At = 30, Count = 1 };
            foreach (var kind in SteelFrameJoints.All)
                foreach (var had in SteelFrameJoints.All.Where(one => one != kind))
                {
                    var frame = Mixed(kind, had);
                    var content = frame.Content.Beam with { Stiffeners = frame.Content.Beam.Stiffeners.Prepend(stiffener).ToArray(), HoleGroups = frame.Content.Beam.HoleGroups.Prepend(hole).ToArray() };
                    foreach (var fix in frame.WithBeam(content).Fixes().Where(fix => fix.ChangesBeam))
                    {
                        Assert.Equal(stiffener, fix.Frame.Content.Beam.Stiffeners[0]);
                        Assert.Equal(hole, fix.Frame.Content.Beam.HoleGroups[0]);
                        Assert.True(fix.Frame.Check().AreEqual, kind + " " + had + " " + fix.Text);
                    }
                }
        }

        [Fact]
        public void OneSideIsFixedWithoutTouchingTheOther()
        {
            // B has what its side needs, and A nothing.
            var frame = SteelFrameTestKit.Sketch().Side(false, _ => Bare.Content.Left);
            var check = frame.Check();
            Assert.Equal((false, S.ColumnMissing, S.Fits, 1), (check.AreEqual, check.Left.State, check.Right.State, check.OpenCount));
            Assert.Empty(frame.Fixes(true));
            foreach (var kind in SteelFrameJoints.All)
                foreach (var fix in frame.Fixes(false, kind))
                {
                    Assert.True(fix.Frame.Check().Fits, kind + " " + fix.Text + ": " + fix.Frame.Check().Right.Why);
                    Assert.Equal(frame.Content.Right, fix.Frame.Content.Right);
                    Assert.Equal(frame.Content.Beam.Right, fix.Frame.Content.Beam.Right);
                }

            Assert.Equal(frame.Content.Right, frame.Fixes()[0].Frame.Content.Left); // the same column again
        }

        // Any two sections of the catalog take a joint that is chosen, or it is not offered; and none of the ones that are leaves an error or a joint that does not agree.
        [Theory]
        [InlineData("AISC-W-W21X44")]
        [InlineData("AISC-W-W8X18")]
        [InlineData("AISC-S-S12X31_8")]
        [InlineData("AISC-W-W36X150")]
        [InlineData("AISC-C-C10X15_3")]
        [InlineData("AISC-HSS-RECT-HSS8X4X_250")]
        public void EverySectionTakesTheJointsItIsOffered(string beam)
        {
            var catalog = SteelFrameTestKit.Catalog;
            foreach (var column in new[] { SteelColumnTestKit.W12, "AISC-W-W6X20", "AISC-W-W14X90", "AISC-S-S10X25_4", SteelColumnTestKit.Hss, SteelColumnTestKit.LongHss, SteelColumnTestKit.C10, SteelColumnTestKit.L6 })
            {
                var frame = SteelFrameTestKit.Of(SteelFrameEditing.ColumnOf(column, catalog), SteelFrameEditing.BeamOf(beam));
                Assert.True(frame.Errors().Count == 0, column + " " + beam + ": " + string.Join(" | ", frame.Errors()));
                var kinds = SteelFrameFixes.KindsFor(frame.Check(), false, catalog);
                Assert.True(kinds.Count >= 3, column + " " + beam + ": " + string.Join(", ", kinds));
                foreach (var kind in kinds)
                {
                    var made = frame.Joined(kind);
                    Assert.True(made.Errors().Count == 0 && made.Check().Fits, column + " " + beam + " " + kind + ": " + made.Check().Left.Why + " | " + made.Check().Right.Why + " | " + string.Join(" | ", made.Errors()));
                    // The two columns say the same of themselves.
                    Assert.Equal(SteelFrameRules.JointNoticesOf(made.Check().Left), SteelFrameRules.JointNoticesOf(made.Check().Right));
                }
            }
        }

        [Fact]
        public void TheWaysOfAnIprAreAllOffered() => Assert.Equal(SteelFrameJoints.All, SteelFrameFixes.KindsFor(Bare.Check(), false, SteelFrameTestKit.Catalog));

        // Moving the holes puts them where the other piece has them, and leaves the rest as it was.
        [Fact]
        public void TheHolesAreMovedInTheOneThatIsChosen()
        {
            var frame = SteelFrameTestKit.Sketch(K.Bracket);
            frame = frame.WithBeam(frame.Content.Beam with { HoleGroups = frame.Content.Beam.HoleGroups.Select(group => group with { At = group.At + 1, RowSpacing = 4 }).ToArray() });
            Assert.Equal(S.HolesApart, frame.Check().Left.State);
            var fixes = frame.Fixes();
            Assert.Equal(new[] { "Mover los barrenos de la columna", "Mover los barrenos de la viga", "Poner otra unión en las dos piezas" }, fixes.Select(fix => fix.Header));
            var bracket = fixes[0].Frame.Content.Left.Column.Arrivals[0].Bracket;
            Assert.Equal((7.0, 4.0), (bracket.FromColumn, bracket.Gage));
            Assert.Equal(frame.Content.Left.Column.Arrivals[0].Bracket with { FromColumn = 7, Gage = 4 }, bracket);
            Assert.Equal(SteelFrameTestKit.Sketch(K.Bracket).Content.Beam, fixes[1].Frame.Content.Beam);
        }

        // The column of an end plate takes the holes of a plate with a haunch: its lower stiffeners go down with it, and it is said; the ones that are put are not said twice.
        [Fact]
        public void TheStiffenersThatGoSomewhereElseAreSaid()
        {
            var frame = Mixed(K.EndPlate, K.HaunchPlate);
            var after = frame.Fixes()[0].Frame;
            var change = SteelFramePieces.ColumnChange(frame.Parts().Left, after.Parts().Left);
            Assert.Equal("2 atiesadores cambian de altura", Assert.Single(change.Moved).Said);
            Assert.False(change.IsEmpty);
            Assert.DoesNotContain(change.Added.Concat(change.Removed), line => line.Text.StartsWith("Atiesador", StringComparison.Ordinal));

            var put = SteelFramePieces.ColumnChange(Bare.Parts().Left, SteelFrameTestKit.Sketch().Parts().Left);
            Assert.Empty(put.Moved);
            Assert.Contains(put.Added, line => line.Text.StartsWith("Atiesador", StringComparison.Ordinal));
            Assert.True(SteelFramePieces.ColumnChange(frame.Parts().Left, frame.Parts().Right).IsEmpty);
        }

        // The state of a side does not depend on how the frame is measured nor on how long it is.
        [Fact]
        public void TheSpanAndTheHeightDoNotChangeTheJoints()
        {
            foreach (var column in SteelFrameJoints.All)
                foreach (var beam in SteelFrameJoints.All)
                {
                    var frame = Mixed(column, beam);
                    var state = frame.Check().Left.State;
                    foreach (var other in new[] { frame with { Span = 400 }, frame with { Span = 130 }, frame with { Height = 260 }, frame with { SpanMode = SteelFrameSpanMode.Faces }, frame with { HeightMode = SteelFrameHeightMode.Clear } })
                        Assert.True((state, state) == (other.Check().Left.State, other.Check().Right.State), column + " " + beam);
                }
        }
    }
}
