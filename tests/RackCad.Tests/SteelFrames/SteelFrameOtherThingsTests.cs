using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;
using Xunit;
using K = RackCad.Application.Systems.SteelFrames.SteelFrameJointKind;
using S = RackCad.Application.Systems.SteelFrames.SteelFrameJointState;

namespace RackCad.Tests
{
    /// <summary>
    /// I-88 (ADR-0087): the pieces of a frame come from their own pages with things that are not of the joint: what a column has for a beam of another line, what hangs from the beam, a brace on
    /// its web. The frame does not take them for its joint, and a proposal leaves them there.
    /// </summary>
    public class SteelFrameOtherThingsTests
    {
        private static SteelColumnArrival Other(SteelColumnFace face, SteelColumnArrivalKind kind, double at = 96) =>
            SteelColumnEditing.WithKind(new SteelColumnArrival { Face = face, From = SteelColumnFrom.Bottom, At = at, Beam = SteelFrameEditing.BeamOf("AISC-W-W12X26") }, kind, SteelFrameTestKit.Catalog);

        private static SteelFrame With(SteelFrame frame, SteelColumnArrival arrival) => frame.Both(side => side with { Column = side.Column with { Arrivals = side.Column.Arrivals.Append(arrival).ToArray() } });

        private static SteelBeamHoleGroup Holes(SteelBeamFrom from, SteelBeamHolePlace place, double at, int columns = 1) =>
            new SteelBeamHoleGroup { Place = place, Diameter = 0.5625, Rows = 2, RowSpacing = 3, Columns = columns, ColumnSpacing = 3, From = from, At = at, Count = 1, Every = 24 };

        private static SteelFrame WithHoles(SteelFrame frame, SteelBeamHolePlace place, double at, int columns = 1) =>
            frame.WithBeam(frame.Content.Beam with { HoleGroups = frame.Content.Beam.HoleGroups.Concat(new[] { SteelBeamFrom.LeftEnd, SteelBeamFrom.RightEnd }.Select(from => Holes(from, place, at, columns))).ToArray() });

        // ------------------------------------------------------------------ what the column has for other beams

        // The cap says which way the beam over it runs: what is at the other sides is for another one.
        [Fact]
        public void WhatIsForABeamAcrossIsNotOfTheFrame()
        {
            foreach (var column in new[] { SteelColumnTestKit.W12, "AISC-W-W8X31", SteelColumnTestKit.LongHss })
                foreach (var joint in new[] { K.OverFlange, K.OverPlates })
                    foreach (var kind in new[] { SteelColumnArrivalKind.Bracket, SteelColumnArrivalKind.Seat, SteelColumnArrivalKind.ShearTab })
                    {
                        var frame = SteelFrameTestKit.Of(SteelFrameEditing.ColumnOf(column, SteelFrameTestKit.Catalog), SteelFrameTestKit.Bare.Content.Beam).Joined(joint);
                        var other = Other(SteelColumnFace.Front, kind);
                        if (other.Bracket != null) other = other with { Bracket = other.Bracket with { Reach = 12 } };
                        var (before, after) = (frame.Parts(), With(frame, other).Parts());
                        Assert.True(before.Left.IsOver && after.Left.IsOver && new SteelFrameCheck(after).Fits, column + " " + joint + " " + kind);
                        Assert.Equal((before.Left.Height, before.Beam.Beam.Length, (int?)null), (after.Left.Height, after.Beam.Beam.Length, after.Left.Arrival));
                        Assert.Equal(96, after.Left.OwnParts.Arrivals.Single().Top); // where its page puts it
                    }

            // One that is at the right is the one of the frame, whatever the cap is for.
            var both = SteelFrameTestKit.Sketch(K.OverFlange).Content.Left.Column;
            both = both with { Cap = both.Cap with { BeamRunsDeep = true }, Arrivals = new[] { Other(SteelColumnFace.Front, SteelColumnArrivalKind.Seat), Other(SteelColumnFace.Right, SteelColumnArrivalKind.Seat) } };
            Assert.Equal(1, SteelFrameParts.ArrivalOf(both));
            Assert.Equal(0, SteelFrameParts.ArrivalOf(both with { Arrivals = both.Arrivals.Take(1).ToArray() }));
            Assert.Null(SteelFrameParts.ArrivalOf(both with { Cap = both.Cap with { BeamRunsDeep = false }, Arrivals = both.Arrivals.Take(1).ToArray() }));
        }

        [Fact]
        public void AProposalLeavesTheColumnWhatIsForAnotherBeam()
        {
            var other = Other(SteelColumnFace.Front, SteelColumnArrivalKind.Seat);
            foreach (var kind in new[] { K.OverFlange, K.OverPlates })
            {
                // Under a beam that goes over it, the seat of the other one stays; what it had for this one goes, and it is said.
                var across = SteelFrameTestKit.Of(SteelFrameTestKit.ColumnC2 with { Arrivals = new[] { other } }, SteelFrameTestKit.Sketch(kind).Content.Beam);
                var fix = across.Fixes().First(one => one.ChangesColumn && !one.ChangesBeam);
                Assert.Equal("Cambiar su tapa por una con los barrenos de la viga", fix.Text);
                Assert.Equal(new[] { other }, fix.Frame.Content.Left.Column.Arrivals);
                Assert.True(fix.Frame.Check().Fits && fix.Frame.Parts().Left.IsOver);
                var own = across.Both(side => side with { Column = side.Column with { Arrivals = new[] { other with { Face = SteelColumnFace.Right } } } });
                fix = own.Fixes().First(one => one.ChangesColumn && !one.ChangesBeam);
                Assert.Equal("Cambiar su tapa por una con los barrenos de la viga, y quitarle lo que traía para una viga a su lado", fix.Text);
                Assert.Empty(fix.Frame.Content.Left.Column.Arrivals);
                Assert.True(fix.Frame.Check().Fits);
                // One that would be left over the column, which now ends under the beam, cannot stay.
                var high = across.Both(side => side with { Column = side.Column with { Arrivals = new[] { other with { At = 155 } } } });
                Assert.EndsWith("y quitarle lo que traía para una viga a su lado", high.Fixes().First(one => one.ChangesColumn && !one.ChangesBeam).Text);
            }

            // And one with a cap for a beam over it, when the beam comes to its side.
            var frame = SteelFrameTestKit.Mixed(With(SteelFrameTestKit.Sketch(K.OverFlange), other), SteelFrameTestKit.Sketch(K.EndPlate));
            Assert.Equal(S.Different, frame.Check().Left.State);
            var made = frame.Fixes().First(one => one.ChangesColumn && !one.ChangesBeam).Frame;
            Assert.Equal(new[] { (SteelColumnFace.Front, SteelColumnArrivalKind.Seat), (SteelColumnFace.Right, SteelColumnArrivalKind.BeamPlate) }, made.Content.Left.Column.Arrivals.Select(one => (one.Face, one.Kind)));
            Assert.Equal(other, made.Content.Left.Column.Arrivals[0]);
            Assert.True(made.Check().Fits);
        }

        // ------------------------------------------------------------------ what the beam has for other things

        // Holes for what hangs from the beam, or for a brace, do not make it go over the column.
        [Fact]
        public void WhatHangsFromTheBeamDoesNotPutItOverTheColumn()
        {
            foreach (var kind in SteelFrameJoints.All.Where(kind => !(kind is K.OverFlange or K.OverPlates)))
            {
                var frame = SteelFrameTestKit.Sketch(kind);
                foreach (var (place, at) in new[] { (SteelBeamHolePlace.BottomFlange, 20.0), (SteelBeamHolePlace.BottomFlange, 36), (SteelBeamHolePlace.BottomFlange, 47), (SteelBeamHolePlace.Web, 12), (SteelBeamHolePlace.TopFlange, 12) })
                {
                    var hung = WithHoles(frame, place, at, 2);
                    Assert.True(hung.Check().Fits && !hung.Parts().Left.IsOver, kind + " " + place + " " + at + ": " + hung.Check().Left.Why);
                    Assert.Equal(frame.Parts().Left.Height, hung.Parts().Left.Height);
                }
            }

            // Nor when the beam has nothing at its tip yet: it is what it lacks.
            Assert.Equal(S.BeamMissing, SteelFrameTestKit.Mixed(SteelFrameTestKit.Sketch(), WithHoles(SteelFrameTestKit.Bare, SteelBeamHolePlace.BottomFlange, 20, 2)).Check().Left.State);
        }

        [Fact]
        public void AProposalLeavesTheBeamItsOtherHoles()
        {
            var lost = new List<string>();
            var seen = 0;
            foreach (var column in SteelFrameJoints.All)
                foreach (var beam in SteelFrameJoints.All.Select(kind => (K?)kind).Append(null).Where(kind => kind != column))
                    foreach (var (place, at) in new[] { (SteelBeamHolePlace.Web, 12.0), (SteelBeamHolePlace.TopFlange, 12), (SteelBeamHolePlace.TopFlange, 30) })
                    {
                        var frame = SteelFrameTestKit.Mixed(SteelFrameTestKit.Sketch(column), WithHoles(beam is { } one ? SteelFrameTestKit.Sketch(one) : SteelFrameTestKit.Bare, place, at));
                        if (frame.Errors().Count > 0 || (beam == null || column == K.ShearTab) && place == SteelBeamHolePlace.Web) continue; // for a plate on the web, or on a web with nothing else, they are the ones of the joint
                        if (beam == K.FlangePlates && place == SteelBeamHolePlace.TopFlange && at == 12) continue; // so near of the ones of the joint they are one group with them
                        foreach (var fix in frame.Fixes().Where(fix => fix.ChangesBeam))
                        {
                            seen++;
                            var has = fix.Frame.Content.Beam.HoleGroups.Count(group => group == Holes(SteelBeamFrom.LeftEnd, place, at) || group == Holes(SteelBeamFrom.RightEnd, place, at));
                            if (has != 2) lost.Add(column + "/" + beam + " " + place + " " + at + ": " + fix.Text);
                            Assert.True(fix.Frame.Check().Fits);
                        }
                    }

            Assert.True(lost.Count == 0, string.Join(Environment.NewLine, lost));
            Assert.True(seen > 200, seen.ToString());
        }

        // ------------------------------------------------------------------ the plate for the web

        // The web of a channel, or of an angle, is not in the middle: the plate of each column goes at the side where the web is.
        [Theory]
        [InlineData("AISC-C-C10X15_3")]
        [InlineData("AISC-C-C15X33_9")]
        [InlineData(SteelColumnTestKit.L6)]
        [InlineData(SteelBeamTestKit.W21)]
        public void ThePlateOfTheWebTouchesIt(string beam)
        {
            var isEven = beam == SteelBeamTestKit.W21;
            foreach (var kind in new[] { K.ShearTab, K.FlangePlates })
            {
                var bare = SteelFrameTestKit.Of(SteelFrameTestKit.ColumnC2, SteelFrameEditing.BeamOf(beam));
                if (SteelFrameFixes.With(bare.Check(), false, kind, SteelFrameTestKit.Catalog)?.Frame is not { } frame) continue;
                var check = frame.Check();
                Assert.True(check.Fits, kind + ": " + check.Left.Why + " " + check.Right.Why);
                Assert.Equal((0.0, 0.0), (check.Left.Aside, check.Right.Aside));
                Assert.Equal(isEven, check.AreEqual);
                if (isEven) continue;

                // The same column at both sides has its plate far from the web in one of them.
                var same = frame with { Content = frame.Content with { Right = frame.Content.Left } };
                var right = same.Check().Right;
                Assert.Equal((S.Fits, S.HolesApart), (same.Check().Left.State, right.State));
                Assert.StartsWith("La placa de cortante queda a ", right.Why);
                Assert.Contains("del alma de la viga", right.Why);
                var fix = same.Fixes(isRight: true).First();
                Assert.Equal(("Mover la placa de cortante de la columna", "Queda contra el alma de la viga", false), (fix.Header, fix.Text, fix.ChangesBeam));
                Assert.Equal((frame.Content.Left, true), (fix.Frame.Content.Left, fix.Frame.Check().Fits));
            }
        }

        // ------------------------------------------------------------------ the stiffeners

        // The holes of the plate are the same on a deeper beam, and the stiffeners of the column are not in front of it any more (D-50).
        [Fact]
        public void TheStiffenersHaveToBeInFrontOfTheBeamThatComes()
        {
            var frame = SteelFrameTestKit.Sketch();
            SteelFrame Other(string section) => frame.WithBeam(SteelBeamEditing.WithSection(frame.Content.Beam, section, SteelFrameTestKit.Catalog));
            foreach (var (section, off) in new[] { ("AISC-W-W24X55", "2 7/8\""), ("AISC-W-W16X26", "5\""), ("AISC-W-W12X26", "8 1/2\"") })
            {
                var other = Other(section);
                var joint = other.Check().Left;
                Assert.True(joint.State == S.StiffenersOff && joint.Why.Contains("un atiesador de la columna queda a " + off + " de donde empuja la viga. La columna espera una viga W21X44", StringComparison.Ordinal), section + ": " + joint.Why);
                Assert.Empty(other.Errors());
                Assert.Contains("Uniones A y B: los atiesadores no quedan frente a la viga.", other.Notices());
                var fix = other.Fixes().First();
                Assert.Equal(("Mover los atiesadores de la columna", true, false), (fix.Header, fix.ChangesColumn, fix.ChangesBeam));
                Assert.True(fix.Frame.Check().Fits);
                var change = SteelFramePieces.ColumnChange(other.Parts().Left, fix.Frame.Parts().Left);
                Assert.Equal((0, 0), (change.Added.Count, change.Removed.Count));
                Assert.Equal("2 atiesadores cambian de altura", Assert.Single(change.Moved).Said); // the ones of above are three hundredths from where they were
            }

            // Half an inch is nothing, and one without them has nothing to move.
            Assert.True(frame.WithBeam(SteelBeamEditing.WithSection(frame.Content.Beam, "AISC-W-W21X50", SteelFrameTestKit.Catalog)).Check().Fits);
            Assert.True(Other("AISC-W-W24X55").Both(side => side with { Column = side.Column with { Stiffeners = Array.Empty<SteelColumnStiffener>() } }).Check().Fits);

            // A beam of another depth that takes the plate the column waits for brings the stiffeners with it.
            var bare = SteelFrameTestKit.Mixed(frame, SteelFrameTestKit.Of(SteelFrameTestKit.ColumnC2, SteelFrameEditing.BeamOf("AISC-W-W24X55")));
            var both = bare.Fixes().First(fix => fix.Header == "Arreglar la viga");
            Assert.EndsWith(", y mover los atiesadores de la columna", both.Text);
            Assert.True(both.ChangesColumn && both.ChangesBeam && both.Frame.Check().Fits);
        }

        // ------------------------------------------------------------------ what is not changed

        [Fact]
        public void APieceThatStaysAsItWasIsNotAChangeOfItsTemplate()
        {
            static SteelFrame Linked(SteelFrame frame) => frame with { Content = frame.Content with { BeamTemplateId = "B1", BeamTemplateName = "V-1", Left = Of(frame.Content.Left), Right = Of(frame.Content.Right) } };
            static SteelFrameSide Of(SteelFrameSide side) => side with { ColumnTemplateId = "K1", ColumnTemplateName = "C-1" };
            foreach (var kind in SteelFrameJoints.All)
            {
                // The one that has it already stays; and when both do, choosing it again changes nothing.
                var toColumn = Linked(SteelFrameTestKit.Mixed(SteelFrameTestKit.Bare, SteelFrameTestKit.Sketch(kind)));
                Assert.All(toColumn.Fixes().Where(fix => !fix.ChangesBeam), fix => Assert.Equal((toColumn.Content.Beam, false), (fix.Frame.Content.Beam, fix.Frame.Content.IsBeamChanged)));
                var toBeam = Linked(SteelFrameTestKit.Mixed(SteelFrameTestKit.Sketch(kind), SteelFrameTestKit.Bare));
                Assert.All(toBeam.Fixes().Where(fix => !fix.ChangesColumn), fix => Assert.Equal((toBeam.Content.Left, false), (fix.Frame.Content.Left, fix.Frame.Content.Left.IsColumnChanged)));
                foreach (var fix in toColumn.Fixes().Concat(toBeam.Fixes()).Append(SteelFrameFixes.With(Linked(SteelFrameTestKit.Sketch(kind)).Check(), false, kind, SteelFrameTestKit.Catalog)))
                {
                    var (before, after) = (Linked(SteelFrameTestKit.Sketch(kind)).Content, fix.Frame.Content);
                    Assert.Equal(fix.ChangesBeam, after.IsBeamChanged);
                    Assert.Equal(fix.ChangesColumn, after.Left.IsColumnChanged);
                    if (!fix.ChangesBeam && !fix.ChangesColumn) Assert.Equal(before, after);
                }
            }
        }

        // ------------------------------------------------------------------ short frames

        // Which half of the beam a hole is in depends on how long it comes out, and that on what is at its tips.
        [Fact]
        public void AShortFrameHasTheSameJointAsALongOne()
        {
            foreach (var column in new[] { SteelColumnTestKit.W12, "AISC-W-W36X150", SteelColumnTestKit.LongHss })
                foreach (var kind in SteelFrameJoints.All)
                {
                    var start = SteelFrameTestKit.Of(SteelFrameEditing.ColumnOf(column, SteelFrameTestKit.Catalog), SteelFrameTestKit.Bare.Content.Beam);
                    if (SteelFrameFixes.With(start.Check(), false, kind, SteelFrameTestKit.Catalog)?.Frame is not { } frame) continue;
                    foreach (var span in new[] { 48.0, 60, 72, 84, 120 })
                    {
                        var small = frame with { Span = span, SpanMode = SteelFrameSpanMode.Faces };
                        Assert.True(small.Check().Fits, column + " " + kind + " " + span + ": " + small.Check().Left.Why);
                        Assert.Equal(span, small.Parts().SpanOfFaces, 6);
                        Assert.Equal(frame.Parts().Left.IsOver, small.Parts().Left.IsOver);
                    }
                }
        }

        // ------------------------------------------------------------------ the templates that are saved

        [Fact]
        public void ATemplateThatCannotBeDrawnIsNotSaved()
        {
            var (column, beam) = (SteelFrameTestKit.Sketch(K.Seat).Content.Left.Column, SteelFrameTestKit.Sketch(K.Seat).Content.Beam);
            SteelFrameWritePlan Plan(SteelColumnContent one, SteelBeamContent other) => SteelFrameDoorRules.PlanWrite(new SteelFrameWriteRequest(1, new SessionId(7), null, null, Array.Empty<SteelColumnViewKind>())
            {
                ColumnTemplate = one == null ? null : new SteelColumnTemplate("K9", "Mala", one), BeamTemplate = other == null ? null : new SteelBeamTemplate("B9", "Mala viga", other),
            }, null, new SteelFrameDrawing(Array.Empty<RackEmbedDocument>(), DrawingTemplatesRegister.Empty), SteelFrameTestKit.Catalog);

            Assert.True(Plan(column, beam).CanWrite);
            foreach (var bad in new[] { column with { Cap = column.Cap with { Thickness = -3 } }, column with { SectionId = null }, column with { SectionId = "NO" } })
            {
                var plan = Plan(bad, null);
                Assert.True(!plan.CanWrite && plan.Reason.StartsWith("La plantilla de columna «Mala» tiene errores: ", StringComparison.Ordinal), plan.Reason);
            }

            foreach (var bad in new[] { beam with { SectionId = null }, beam with { SectionId = "NO" } }) Assert.StartsWith("La plantilla de viga «Mala viga» tiene errores: ", Plan(null, bad).Reason);
        }
    }
}
