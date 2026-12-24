using System;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelFrames;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 Lote 16, what the independent review of the lot found: the separators of a tunnel at one height, the junction without the gusset of the column it lost, the frames
    /// told apart by their holes in the BOM, a removed tunnel that leaves the others their steel, a tunnel of one front that asks for nothing, two tunnels over one line, what the
    /// prototype warned of and what the engine of the beams says of the work the tower adds.
    /// </summary>
    public sealed class PickTowerSteelReviewTests
    {
        private static PickTowerSteelPlan PlanOf(PickTowerRack rack) => PickTowerSteelKit.Plans(rack).Steel;

        private static PickTowerRack Tower(PickTowerSteel steel = null) => PickTowerSteelKit.Tower(steel);

        private static PickTowerSteel Steel(PickTowerTransferJoint joint = PickTowerTransferJoint.Web) => PickTowerSteelKit.Steel(joint);

        private static PickTowerFrameChoice FrameOf(string name, string beam) =>
            new PickTowerFrameChoice(name + "-id", name, SteelFrameTestKit.Bare.WithBeam(SteelFrameEditing.BeamOf(beam)).Joined(SteelFrameJointKind.EndPlate).Content);

        // A frame as the page «Marco rígido» starts it, with its haunches and their gussets, and its beam changed as the page changes it.
        private static PickTowerFrameChoice Started(string name, string beam)
        {
            var frame = SteelFrameEditing.Start(PickTowerSteelKit.Sections);
            if (beam != SteelBeamTestKit.W21)
            {
                frame = frame with { Content = frame.Content with { Beam = SteelFrameEditing.BeamOf(beam) } };
                frame = SteelFrameFixes.With(new SteelFrameCheck(SteelFrameParts.Of(frame, PickTowerSteelKit.Sections)), false, SteelFrameJointKind.HaunchPlate, PickTowerSteelKit.Sections).Frame;
            }

            return new PickTowerFrameChoice(name + "-id", name, frame.Content);
        }

        // A beam as the page «Viga» starts it with that profile; with a height, its plates of that height and four rows of holes.
        private static PickTowerBeamChoice StartedBeam(string name, string section, double? plate = null)
        {
            var content = SteelBeamEditing.WithSection(SteelBeamEditing.Start(PickTowerSteelKit.Sections).Content, section, PickTowerSteelKit.Sections);
            SteelBeamEnd Sized(SteelBeamEnd end) => plate is double height ? end with { Plate = end.Plate with { Height = height, Holes = end.Plate.Holes with { Rows = 4 } } } : end;
            return new PickTowerBeamChoice(name + "-id", name, content with { Left = Sized(content.Left), Right = Sized(content.Right) });
        }

        // The steel of the tower with what the pages start: «MR-21», «MT-24», «MR-18», «SEP-8» and «PUNTA-21» of 12 in.
        private static PickTowerSteel StartedSteel()
        {
            var tie = StartedBeam("SEP-8", PickTowerSteelKit.W8);
            return new PickTowerSteel
            {
                IsOn = true, Frame = Started("MR-21", SteelBeamTestKit.W21), Tie = tie,
                Cross = new[] { new PickTowerCrossSteel { Frame = Started("MR-18", PickTowerSteelKit.W18), Transfer = Started("MT-24", PickTowerSteelKit.W24), Tie = tie, Tip = StartedBeam("PUNTA-21", SteelBeamTestKit.W21, 12) } },
            };
        }

        [Fact]
        public void EverySeparatorOfATunnelIsAtOneHeightAndTheBeamsSayNothingOfThem()
        {
            foreach (var joint in Enum.GetValues<PickTowerTransferJoint>())
            {
                var plan = PlanOf(Tower(StartedSteel() is var started ? started with { Cross = new[] { started.Cross[0] with { Joint = joint } } } : null));
                // The beams at both sides of a beam bolt through the same holes: none over another, and the engine of the beams has nothing to say of them.
                Assert.True(plan.Issues.Count == 0, joint + ": " + string.Join(" | ", plan.Issues.Select(issue => issue.Text)));
                Assert.Single(plan.Elements.Where(one => one.Kind == PickTowerSteelKind.CentralTie).Select(one => one.BeamTop).Distinct());
                Assert.Single(plan.Elements.Where(one => one.Kind == PickTowerSteelKind.CrossTie && one.Cross == 0).Select(one => one.BeamTop).Distinct());
                Assert.All(plan.Elements.Select(plan.Now).Where(one => one.Beam != null), one => Assert.Empty(one.Beam.GroupClashes));
            }
        }

        [Fact]
        public void TheBeamThatArrivesAtTheTransferFrameHasNoGussetWhereItsColumnIsNot()
        {
            var plan = PlanOf(Tower(StartedSteel()));
            var central = plan.Elements.First(one => one.Kind == PickTowerSteelKind.Central);
            Assert.Contains(central.Beam.Beam.Content.Gussets, gusset => gusset.Ends != SteelBeamGussetEnds.Left);
            var junction = plan.Elements.Select(plan.Now).First(one => one.Kind == PickTowerSteelKind.Junction);
            Assert.False(junction.Kept); // the tunnels across are on side B: it keeps the column of side A
            Assert.NotEmpty(junction.Beam.Beam.Content.Gussets);
            Assert.All(junction.Beam.Beam.Content.Gussets, gusset => Assert.Equal(SteelBeamGussetEnds.Left, gusset.Ends));
        }

        [Fact]
        public void TwoFramesThatDifferInTheirHolesAreTwoMarksOfTheBom()
        {
            static BomComponent Central(PickTowerRack rack) => PickTowerBom.Build(PickTowerSteelKit.Plans(rack)).Components
                .First(one => one.Category == PickTowerSteelPlan.FrameCategory && one.Description.StartsWith("«MR-21» Columnas", StringComparison.Ordinal));
            var holed = Central(Tower());
            var bare = Central(Tower(Steel() with { Ties = 0 }));
            Assert.NotEqual(holed.ProfileId, bare.ProfileId);
            Assert.Equal(bare.Pieces.Select(piece => (piece.Category, piece.ProfileId, piece.Length, piece.Quantity)), holed.Pieces.Select(piece => (piece.Category, piece.ProfileId, piece.Length, piece.Quantity)));
            Assert.Contains("(troqueles: ", holed.Description);
            Assert.DoesNotContain("troqueles", bare.Description);

            // In one tower the frames of a kind are the same piece: 27 whole ones, 8 that arrive at a transfer frame, 2 transfer frames and 10 of the tunnels across.
            var frames = PickTowerBom.Build(PickTowerSteelKit.Plans(Tower())).Components.Where(one => one.Category == PickTowerSteelPlan.FrameCategory).ToList();
            Assert.Equal(new[] { 27, 8, 2, 10 }, frames.Select(one => one.Quantity).ToArray());
        }

        [Fact]
        public void RemovingATunnelAcrossLeavesTheOthersTheSteelTheyHad()
        {
            var first = Steel().Cross[0];
            var second = first with { Ties = 5 };
            var rack = PickTowerEditing.WithTunnelAcrossAdded(PickTowerSteelKit.Example() with { Steel = Steel() with { Cross = new[] { first, second } } });
            Assert.Equal(3, rack.CrossTunnels.Count);
            Assert.Equal(5, rack.Steel.CrossAt(2).Ties); // the third took the last one

            var removed = PickTowerEditing.WithTunnelAcrossRemoved(rack, 1);
            Assert.Equal(new[] { 3, 5 }, Enumerable.Range(0, removed.CrossTunnels.Count).Select(i => removed.Steel.CrossAt(i).Ties).ToArray());
        }

        [Fact]
        public void ATunnelAcrossOfOneFrontAsksForNothingAndRaisesNothing()
        {
            var example = PickTowerSteelKit.Example();
            var deep = FrameOf("MT-27", "AISC-W-W27X84");
            PickTowerRack WithOneFront(PickTowerCrossSteel steel) => PickTowerSteelKit.Settled(example with
            {
                CrossTunnels = new[] { example.CrossTunnels[0], new PickTowerCrossTunnel(PickTowerSide.B, 23, 23) },
                Steel = Steel() with { Cross = new[] { Steel().Cross[0], steel } },
            });

            var one = WithOneFront(new PickTowerCrossSteel { Frame = deep, Transfer = deep });
            Assert.Equal((true, false), (PickTowerSteelSizes.HasFrames(one, 0), PickTowerSteelSizes.HasFrames(one, 1)));
            Assert.Equal(Tower().TunnelBeam, one.TunnelBeam, 6);
            var plans = PickTowerSteelKit.Plans(one);
            Assert.DoesNotContain(plans.Issues, issue => issue.IsError);
            Assert.DoesNotContain(plans.Steel.Elements, element => element.Cross == 1);
            Assert.DoesNotContain(PickTowerSteelKit.Plans(WithOneFront(new PickTowerCrossSteel())).Issues, issue => issue.IsError);
        }

        [Fact]
        public void TwoTunnelsOverOneLineAskTheirBeamToArriveTheSameWay()
        {
            var cross = Steel().Cross[0];
            var rack = PickTowerSteelKit.Settled(PickTowerSteelKit.Example() with
            {
                CrossTunnels = new[] { new PickTowerCrossTunnel(PickTowerSide.B, 9, 13), new PickTowerCrossTunnel(PickTowerSide.A, 9, 13) },
                Steel = Steel() with { Cross = new[] { cross, cross with { Joint = PickTowerTransferJoint.Coped } } },
            });
            var errors = PickTowerSteelKit.Plans(rack).Issues.Where(issue => issue.IsError).Select(issue => issue.Text).ToList();
            Assert.Contains(errors, text => text.Contains("uno al alma y otro recortada") && text.Contains("«Cómo llegan las vigas»"));
        }

        [Fact]
        public void WhatThePrototypeWarnedOfTheTowerSays()
        {
            // A transfer frame no deeper than the beams that arrive at it.
            var shallow = Tower(Steel() with { Cross = new[] { Steel().Cross[0] with { Transfer = PickTowerSteelKit.Cross } } });
            Assert.Contains(PlanOf(shallow).Issues, issue => !issue.IsError && issue.Text.Contains("debería tener más peralte que las vigas del túnel central (W21X44)"));

            // Little room between the columns of the frames of the central tunnel.
            var narrow = Tower(Steel() with { Measure = PickTowerTunnelMeasure.InsideFrames, InsideWidth = 150 });
            var plans = PickTowerSteelKit.Plans(narrow);
            Assert.Equal(150, plans.SteelCentralFree.Value, 6);
            Assert.Contains(plans.Issues, issue => !issue.IsError && issue.Text == "Túneles: el paso libre entre las columnas de los marcos del túnel central es de solo 150\".");
            var wide = PickTowerSteelKit.Plans(Tower());
            Assert.Equal(wide.Steel.Elements.First(one => one.Kind == PickTowerSteelKind.Central).Frame.SpanOfFaces, wide.SteelCentralFree.Value, 6);
            Assert.True(wide.SteelCrossFree[0] > 0 && wide.SteelCrossFree[1] > 0);

            // The plate of the tip in what the copes leave of the web: one of 18 in does not fit a W21X44 cut 1 1/2 in at its top.
            var coped = Tower(Steel(PickTowerTransferJoint.Coped) with { Cross = new[] { Steel(PickTowerTransferJoint.Coped).Cross[0] with { Tip = PickTowerSteelKit.EdgeBeam } } });
            Assert.Contains(PlanOf(coped).Issues, issue => issue.IsError && issue.Text.Contains("(18\" de alto) no cabe en lo que queda de su alma (18.75\")"));

            // Lower, under the beams that arrive at a transfer frame the joint of their column hangs lower than the free height.
            var lower = Tower(Steel() with { UnderTransfer = PickTowerTransferClear.Lower });
            Assert.Contains(PlanOf(lower).Issues, issue => !issue.IsError && issue.Text.StartsWith("Túneles: bajo las vigas del túnel central quedan ", StringComparison.Ordinal) && issue.Text.Contains("1.25\" menos"));
        }

        [Fact]
        public void TheEngineOfTheBeamsSaysWhatTheTowerAddsAndNotWhatTheTemplateHas()
        {
            // Some count of separators puts their holes over the holes of the tips in the transfer frame: said in words of the tower, with no number of a group.
            var started = StartedSteel();
            var said = PlanOf(Tower(started with { Ties = 0, Cross = new[] { started.Cross[0] with { Ties = 5 } } })).Issues.Select(issue => issue.Text).ToList();
            Assert.Contains(said, text => text.Contains("hay barrenos que se enciman: los de los separadores caen sobre otros"));
            Assert.DoesNotContain(said, text => text.Contains("grupo"));

            // A separator whose template has holes near the edge of its plate: its page says it, not the tower.
            var plate = PickTowerSteelKit.TiePlate with { Height = 4 };
            var tie = PickTowerSteelKit.Tie with { Content = PickTowerSteelKit.Tie.Content with { Left = new SteelBeamEnd(SteelBeamEndKind.EndPlate, plate), Right = new SteelBeamEnd(SteelBeamEndKind.EndPlate, plate) } };
            Assert.NotEmpty(SteelBeamRules.NoticesOf(new SteelBeam { Length = 40, Content = tie.Content }, PickTowerSteelKit.Sections));
            var plan = PlanOf(Tower(Steel() with { Tie = tie, Cross = new[] { Steel().Cross[0] with { Tie = tie } } }));
            Assert.DoesNotContain(plan.Issues, issue => issue.Text.Contains("orilla de la placa"));
        }

        // The sensitivity check of the lot.
        [Fact]
        public void TheStiffenersUnderThePostsOfTheCentralTunnelAreAtBothSidesOfTheWeb()
        {
            var plan = PlanOf(Tower(StartedSteel()));
            foreach (var kind in new[] { PickTowerSteelKind.Central, PickTowerSteelKind.Junction })
            {
                var beam = plan.Now(plan.Elements.First(one => one.Kind == kind)).Beam.Beam.Content;
                Assert.NotEmpty(beam.Stiffeners);
                Assert.All(beam.Stiffeners, stiffener => Assert.Equal(SteelBeamStiffenerSides.Both, stiffener.Sides));
            }
        }

        [Fact]
        public void AtTheWebOfATransferFrameTooShallowTheBeamOfTheCentralTunnelHitsItsBottomFlange()
        {
            var shallow = Tower(Steel() with { Cross = new[] { Steel().Cross[0] with { Transfer = PickTowerSteelKit.Cross } } });
            Assert.Contains(PlanOf(shallow).Issues, issue => issue.IsError && issue.Text.Contains("con la viga al alma, la W21X44 del túnel central no cabe entre los patines de la W18X35 del marco de transferencia: choca con el de abajo."));
            // Coped, it does not go between its flanges.
            var coped = Tower(Steel(PickTowerTransferJoint.Coped) with { Cross = new[] { Steel(PickTowerTransferJoint.Coped).Cross[0] with { Transfer = PickTowerSteelKit.Cross } } });
            Assert.DoesNotContain(PlanOf(coped).Issues, issue => issue.Text.Contains("choca con el de abajo"));
        }

        [Fact]
        public void EachSideTakesTheTipOfItsOwnEndAndItsHolesWhereItsPlateIs()
        {
            // A tip whose ends are not the same: the beams arrive at the transfer frame of side B with its right end.
            SteelBeamPlate Plate(double height, int rows, SteelBeamShift shift = SteelBeamShift.Centered) => SteelBeamTestKit.EndPlate(height) with
            {
                Holes = SteelBeamTestKit.Grid(rows) with { Pitch = 3, Gage = 3.5 }, Shift = shift, ShiftOffset = shift == SteelBeamShift.Centered ? 0 : 1,
            };
            PickTowerSteel With(SteelBeamPlate left, SteelBeamPlate right) => Steel() with
            {
                Cross = new[] { Steel().Cross[0] with { Ties = 0, Tip = new PickTowerBeamChoice("PUNTA-id", "PUNTA", PickTowerSteelKit.Tip.Content with { Left = new SteelBeamEnd(SteelBeamEndKind.EndPlate, left), Right = new SteelBeamEnd(SteelBeamEndKind.EndPlate, right) }) } },
            };
            var plan = PlanOf(Tower(With(Plate(12, 4), Plate(10, 3))));
            Assert.DoesNotContain(plan.Issues, issue => issue.IsError);
            var junction = plan.Now(plan.Elements.First(one => one.Kind == PickTowerSteelKind.Junction));
            Assert.Equal(10, junction.Beam.Beam.Content.Right.Plate.Height);

            // A plate moved to the front of the beam (towards line 0) moves its holes in the transfer frame towards line 0.
            static double[] Holes(PickTowerSteelPlan plan) => plan.Now(plan.Elements.First(one => one.Kind == PickTowerSteelKind.Transfer && one.Cross == 0)).Beam.Beam.Content.HoleGroups
                .Select(group => Math.Round(group.At, 3)).OrderBy(at => at).ToArray();
            var centred = Holes(PlanOf(Tower(With(Plate(12, 4), Plate(12, 4)))));
            var moved = Holes(PlanOf(Tower(With(Plate(12, 4), Plate(12, 4, SteelBeamShift.Front)))));
            Assert.NotEmpty(centred);
            Assert.Equal(centred.Select(at => Math.Round(at - 1, 3)), moved);
        }

        [Fact]
        public void TheFrontsOfTwoTunnelsAcrossAreTwoCutsAndACopedJointDropsNothing()
        {
            // The second tunnel with other separators: its cut is not the one of the first.
            var cross = Steel().Cross[0];
            var rack = Tower(Steel() with { Cross = new[] { cross, cross with { Ties = 5 } } });
            var first = PickTowerViews.CutsOf(rack).Single(fronts => fronts.Contains(11));
            Assert.DoesNotContain(25, first);
            Assert.Contains(25, PickTowerViews.CutsOf(rack).Single(fronts => fronts.Contains(25)));

            // A tower read with a drop and its beams coped, before it is settled again: nothing goes lower.
            var coped = Tower() with { Steel = Tower().Steel with { Cross = new[] { cross with { Joint = PickTowerTransferJoint.Coped, Drop = 1.25 } } } };
            Assert.Equal(0, PickTowerLayout.Of(coped).DropAt(10));
            Assert.Equal(1.25, PickTowerLayout.Of(Tower()).DropAt(10));
        }

        [Fact]
        public void TheSeparatorsGoAtTheMiddleOfWhatTheWebsOfTheirTunnelShare()
        {
            var plan = PlanOf(Tower(StartedSteel()));
            void Centred(PickTowerSteelElement[] beams, PickTowerSteelKind kind, int cross, (double High, double Low)? expected = null)
            {
                var high = beams.Min(one => one.BeamTop - one.Beam.Section.FlangeThickness);
                var low = beams.Max(one => one.BeamTop - one.Beam.Section.Height + one.Beam.Section.FlangeThickness);
                if (expected is { } both) Assert.Equal(both, (Math.Round(high, 3), Math.Round(low, 3)));
                Assert.All(plan.Elements.Where(one => one.Kind == kind && one.Cross == cross), tie => Assert.Equal((high + low) / 2, tie.BeamTop - tie.Beam.Section.Height / 2, 6));
            }

            // In the central tunnel the beams that arrive at a transfer frame are 1.25 in lower: the webs share from 100.225 (over the bottom flange of the others) to 118.775
            // (under the top flange of those).
            Centred(plan.Elements.Where(one => one.Kind is PickTowerSteelKind.Central or PickTowerSteelKind.Junction).ToArray(), PickTowerSteelKind.CentralTie, -1, (118.775, 100.225));
            Centred(plan.Elements.Where(one => one.Cross == 0 && one.Kind is PickTowerSteelKind.Cross or PickTowerSteelKind.Transfer).ToArray(), PickTowerSteelKind.CrossTie, 0);
        }

        [Fact]
        public void TheSeparatorsOfATunnelAcrossGoAtEqualPartsBetweenTheColumnsOfItsTransferFrameWhenTheyAreWider()
        {
            var wide = new PickTowerFrameChoice("MT-24W-id", "MT-24W", SteelFrameTestKit.Of(SteelFrameEditing.ColumnOf("AISC-W-W14X90", PickTowerSteelKit.Sections), SteelFrameEditing.BeamOf(PickTowerSteelKit.W24))
                .Joined(SteelFrameJointKind.EndPlate).Content);
            var plan = PlanOf(Tower(Steel() with { Cross = new[] { Steel().Cross[0] with { Transfer = wide } } }));
            Assert.DoesNotContain(plan.Issues, issue => issue.IsError);
            var transfer = plan.Elements.First(one => one.Kind == PickTowerSteelKind.Transfer && one.Cross == 0);
            Assert.True(transfer.Frame.Left.Half > plan.Elements.First(one => one.Kind == PickTowerSteelKind.Cross && one.Cross == 0).Frame.Left.Half);
            var places = plan.Elements.Where(one => one.Kind == PickTowerSteelKind.CrossTie && one.Cross == 0 && one.Row == 0).Select(one => one.OriginY).OrderBy(y => y).ToList();
            Assert.Equal(3, places.Count);
            var edges = new[] { transfer.OriginY + transfer.Frame.Left.Inner }.Concat(places).Append(transfer.OriginY + transfer.Frame.Right.Inner).ToList();
            var gaps = edges.Zip(edges.Skip(1), (one, next) => next - one).ToList();
            Assert.All(gaps, gap => Assert.True(Math.Abs(gap - gaps[0]) < 1e-3, gap + " y " + gaps[0]));
        }

        [Fact]
        public void AGussetOnlyAtTheEndOfTheLostColumnGoesWithIt()
        {
            var steel = StartedSteel();
            var gusset = Assert.Single(steel.Frame.Content.Beam.Gussets);
            var split = steel with
            {
                Frame = steel.Frame with { Content = steel.Frame.Content with { Beam = steel.Frame.Content.Beam with { Gussets = new[] { gusset with { Ends = SteelBeamGussetEnds.Left }, gusset with { Ends = SteelBeamGussetEnds.Right } } } } },
            };
            var plan = PlanOf(Tower(split));
            var junction = plan.Now(plan.Elements.First(one => one.Kind == PickTowerSteelKind.Junction));
            Assert.Equal(SteelBeamGussetEnds.Left, Assert.Single(junction.Beam.Beam.Content.Gussets).Ends);
            Assert.Equal(2, plan.Now(plan.Elements.First(one => one.Kind == PickTowerSteelKind.Central)).Beam.Beam.Content.Gussets.Count);
        }

        [Fact]
        public void TheCutOfEveryFrontOfATunnelShowsTheSameSeparators()
        {
            var rack = Tower();
            var plans = PickTowerSteelKit.Plans(rack);
            var group = PickTowerViews.CutsOf(rack).Single(fronts => fronts.Contains(11));
            Assert.True(group.Count > 1);
            // The same lines, whichever way each one is drawn and in however many pieces.
            static string[] Lines(PickTowerPlans plans, int front)
            {
                static double R(double value) => Math.Round(value, 3);
                var lines = PickTowerSteelViews.Section(plans, front).ToList();
                var straight = lines.Where(line => R(line.Y1) == R(line.Y2) || R(line.X1) == R(line.X2))
                    .Select(line => R(line.Y1) == R(line.Y2)
                        ? (Across: true, At: R(line.Y1), From: R(Math.Min(line.X1, line.X2)), To: R(Math.Max(line.X1, line.X2)))
                        : (Across: false, At: R(line.X1), From: R(Math.Min(line.Y1, line.Y2)), To: R(Math.Max(line.Y1, line.Y2))))
                    .GroupBy(piece => (piece.Across, piece.At))
                    .SelectMany(onOne =>
                    {
                        var merged = new System.Collections.Generic.List<(double From, double To)>();
                        foreach (var piece in onOne.OrderBy(piece => piece.From))
                        {
                            if (merged.Count > 0 && piece.From <= merged[^1].To + 1e-3) merged[^1] = (merged[^1].From, Math.Max(merged[^1].To, piece.To));
                            else merged.Add((piece.From, piece.To));
                        }

                        return merged.Select(piece => FormattableString.Invariant($"{(onOne.Key.Across ? "y" : "x")}={onOne.Key.At:0.###} {piece.From:0.###}..{piece.To:0.###}"));
                    });
                var slanted = lines.Where(line => R(line.Y1) != R(line.Y2) && R(line.X1) != R(line.X2))
                    .Select(line => (line.X1, line.Y1) is var a && (line.X2, line.Y2) is var b && a.X1 < b.X2 ? (a, b) : (b, a))
                    .Select(pair => FormattableString.Invariant($"{pair.Item1.Item1:0.###},{pair.Item1.Item2:0.###} {pair.Item2.Item1:0.###},{pair.Item2.Item2:0.###}"));
                return straight.Concat(slanted).OrderBy(text => text, StringComparer.Ordinal).ToArray();
            }

            var first = Lines(plans, group[0]);
            Assert.NotEmpty(first);
            Assert.All(group.Skip(1), front => Assert.Equal(first, Lines(plans, front)));
        }

        [Fact]
        public void ATowerWithoutTheListOfItsTunnelsAcrossOrWithItsSteelOffIsNotTouched()
        {
            var nulled = PickTowerSteelKit.Example() with { Steel = Steel() with { Cross = null } };
            var changed = new SteelFrameTemplate("MR-18-id", "MR-18", PickTowerSteelKit.Transfer.Content);
            Assert.NotNull(PickTowerSteelSizes.Settled(nulled, PickTowerSteelKit.Sections));
            Assert.NotNull(PickTowerSteelTemplates.Refreshed(nulled, new[] { changed }, Array.Empty<SteelBeamTemplate>()));
            Assert.Empty(PickTowerSteelTemplates.Changed(nulled, new[] { changed }, Array.Empty<SteelBeamTemplate>()));
            Assert.NotNull(PickTowerEditing.WithTunnelAcrossRemoved(nulled, 0));
            Assert.Equal(7, PickTowerEditing.WithCrossSteel(nulled, 0, cross => cross with { Ties = 7 }).Steel.Cross[0].Ties);

            // Off, it keeps the copies it had: there is nothing to write.
            var tower = Tower();
            var off = tower with { Steel = tower.Steel with { IsOn = false } };
            Assert.Same(off, PickTowerSteelTemplates.Refreshed(off, new[] { changed }, Array.Empty<SteelBeamTemplate>()));
            Assert.NotSame(tower, PickTowerSteelTemplates.Refreshed(tower, new[] { changed }, Array.Empty<SteelBeamTemplate>()));
        }

        [Fact]
        public void MeasuredInsideTheFramesTheTunnelStartsAsWideAsItIs()
        {
            var tower = Tower();
            var inside = PickTowerSteelSizes.InsideWidthOf(tower, PickTowerSteelKit.Sections);
            var central = PickTowerSteelSizes.Draft(PickTowerSteelKit.Central, PickTowerSteelKit.Sections);
            Assert.Equal(tower.TunnelWidth - 2 * central.Left.Half - 2 * central.Right.Half, inside, 6);
            var measured = Tower(Steel() with { Measure = PickTowerTunnelMeasure.InsideFrames, InsideWidth = inside });
            Assert.Equal(tower.TunnelWidth, measured.TunnelWidth, 6);
            // Without the catalog, or a frame to draft, it is the one the steel has.
            Assert.Equal(0, PickTowerSteelSizes.InsideWidthOf(tower, null));
        }
    }
}
