using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelFrames;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-79 (Lote 16): the towers of the tests with the steel of their tunnels, made with the frames and beams of I-88.</summary>
    internal static class PickTowerSteelKit
    {
        internal const string W24 = "AISC-W-W24X55"; // d 23.6, bf 7.01, tw 0.395, tf 0.505
        internal const string W18 = "AISC-W-W18X35"; // d 17.7, bf 6, tw 0.3, tf 0.425
        internal const string W8 = "AISC-W-W8X18"; // d 8.14, bf 5.25, tw 0.23, tf 0.33

        internal static StructuralSectionCatalog Sections => SteelBeamTestKit.Catalog;

        /// <summary>«MR-21»: two C-2 and a W21X44 with end plates, as RackCad joins them.</summary>
        internal static PickTowerFrameChoice Central { get; } = Choice("MR-21", SteelFrameTestKit.Sketch(SteelFrameJointKind.EndPlate));

        /// <summary>«MT-24»: the same columns and a W24X55.</summary>
        internal static PickTowerFrameChoice Transfer { get; } = Choice("MT-24", SteelFrameTestKit.Bare.WithBeam(SteelFrameEditing.BeamOf(W24)).Joined(SteelFrameJointKind.EndPlate));

        /// <summary>«MR-18»: the same columns and a W18X35.</summary>
        internal static PickTowerFrameChoice Cross { get; } = Choice("MR-18", SteelFrameTestKit.Bare.WithBeam(SteelFrameEditing.BeamOf(W18)).Joined(SteelFrameJointKind.EndPlate));

        /// <summary>«SEP-8»: a W8X18 with an end plate welded at each tip, two rows of two holes.</summary>
        internal static PickTowerBeamChoice Tie { get; } = new PickTowerBeamChoice("SEP-8-id", "SEP-8", new SteelBeamContent
        {
            SectionId = W8,
            Left = new SteelBeamEnd(SteelBeamEndKind.EndPlate, TiePlate),
            Right = new SteelBeamEnd(SteelBeamEndKind.EndPlate, TiePlate),
        });

        internal static SteelBeamPlate TiePlate => new SteelBeamPlate { Width = 6, Height = 7, Thickness = 0.375, Holes = new SteelBeamHoles(0.8125, 2, 2, 3, 3.5) };

        /// <summary>«V-21»: a W21X44 with an end plate at each tip, for the edge posts.</summary>
        internal static PickTowerBeamChoice EdgeBeam { get; } = new PickTowerBeamChoice("V-21-id", "V-21", new SteelBeamContent
        {
            SectionId = SteelBeamTestKit.W21,
            Left = new SteelBeamEnd(SteelBeamEndKind.EndPlate, SteelBeamTestKit.EndPlate()),
            Right = new SteelBeamEnd(SteelBeamEndKind.EndPlate, SteelBeamTestKit.EndPlate()),
        });

        /// <summary>
        /// «PUNTA-21»: the end the beams of the central tunnel have at the web of a transfer frame, an end plate of 12 in, as the prototype: it fits between the flanges of the
        /// transfer frame and in what the copes leave of the web of a W21X44, which one of 18 does not.
        /// </summary>
        internal static PickTowerBeamChoice Tip { get; } = new PickTowerBeamChoice("PUNTA-21-id", "PUNTA-21", EdgeBeam.Content with
        {
            Left = new SteelBeamEnd(SteelBeamEndKind.EndPlate, SteelBeamTestKit.EndPlate(12)),
            Right = new SteelBeamEnd(SteelBeamEndKind.EndPlate, SteelBeamTestKit.EndPlate(12)),
        });

        private static PickTowerFrameChoice Choice(string name, SteelFrame frame) => new PickTowerFrameChoice(name + "-id", name, frame.Content);

        /// <summary>The steel of the example: frames in the central tunnel and in the two tunnels across, three separators everywhere, the beams at the web of the transfer frames.</summary>
        internal static PickTowerSteel Steel(PickTowerTransferJoint joint = PickTowerTransferJoint.Web) => new PickTowerSteel
        {
            IsOn = true,
            Support = PickTowerTunnelSupport.Frames,
            Frame = Central,
            Tie = Tie,
            Cross = new[] { new PickTowerCrossSteel { Frame = Cross, Transfer = Transfer, Tie = PickTowerSteelKit.Tie, Joint = joint, Tip = Tip } },
        };

        /// <summary>The example of the tower with that steel, settled as the page settles every change.</summary>
        /// <summary>
        /// The example of the tower with that steel, settled as the page settles every change. Its first level goes up to 124 in: at 109 its Push Back would bring the
        /// tunnels across down, under the deepest frame, and leave them lower than the central one.
        /// </summary>
        internal static PickTowerRack Tower(PickTowerSteel steel = null) => Settled(Example() with { Steel = steel ?? Steel() });

        internal static PickTowerRack Example() => PickTowerExample.Create(PickTowerTestKit.Catalog) with { Levels = new double[] { 124, 196, 269 } };

        internal static PickTowerRack Settled(PickTowerRack rack) => PickTowerHeights.Settled(PickTowerSteelSizes.Settled(PickTowerWidths.Settled(rack), Sections));

        internal static PickTowerPlans Plans(PickTowerRack rack) => new PickTowerPlans(rack, PickTowerTestKit.Catalog, Sections);
    }

    public sealed class PickTowerSteelTests
    {
        private static PickTowerSteelPlan PlanOf(PickTowerRack rack) => PickTowerSteelKit.Plans(rack).Steel;

        [Fact]
        public void TheTunnelBeamsAreTheDeepestOfWhatKeepsTheFreeHeight()
        {
            var rack = PickTowerSteelKit.Tower();

            // The W24X55 of the transfer frame keeps the free height: it is the deepest, with the plates of its joints under it, and everything over the tunnels starts over it.
            var transfer = PickTowerSteelSizes.Draft(PickTowerSteelKit.Transfer, PickTowerSteelKit.Sections);
            Assert.True(transfer.Top - transfer.Clear > 23.6);
            Assert.Equal(transfer.Top - transfer.Clear, rack.TunnelBeam, 6);
            Assert.Equal(rack.TunnelBeam, rack.CrossTunnelBeam);
            Assert.Equal(86.6 + rack.TunnelBeam, rack.TunnelTop, 6);
            // The W21X44 arrives at its web under its top flange: 0.505 and half an inch, to the quarter.
            Assert.Equal(1.25, rack.Steel.Cross[0].Drop);

            // Lower, the transfer frame does not count: the W21X44 of the central frames does.
            var lower = PickTowerSteelKit.Tower(PickTowerSteelKit.Steel() with { UnderTransfer = PickTowerTransferClear.Lower });
            var central = PickTowerSteelSizes.Draft(PickTowerSteelKit.Central, PickTowerSteelKit.Sections);
            Assert.Equal(Math.Max(central.Top - central.Clear, PickTowerSteelSizes.Draft(PickTowerSteelKit.Cross, PickTowerSteelKit.Sections) is { } cross ? cross.Top - cross.Clear : 0), lower.TunnelBeam, 6);
            Assert.Contains(PickTowerSteelKit.Plans(lower).Issues, issue => !issue.IsError && issue.Text.Contains("más bajo"));
        }

        [Fact]
        public void TheOffSteelChangesNothing()
        {
            var rack = PickTowerSteelKit.Example();
            Assert.Same(rack, PickTowerSteelSizes.Settled(rack, PickTowerSteelKit.Sections));
            Assert.Empty(PlanOf(rack).Elements);
            Assert.Equal(0, PickTowerLayout.Of(rack).DropAt(10));
        }

        [Fact]
        public void EveryLineHasItsFrameAndTheLinesOverATunnelAcrossArriveAtItsTransferFrame()
        {
            var rack = PickTowerSteelKit.Tower();
            var plan = PlanOf(rack);
            Assert.DoesNotContain(plan.Issues, issue => issue.IsError);
            var across = plan.Elements.Where(one => !one.IsAlong && one.Kind is PickTowerSteelKind.Central or PickTowerSteelKind.Junction).ToList();
            Assert.Equal(35, across.Count);
            // The tunnels across are on side B, fronts 9 to 13 and 23 to 27: lines 9 to 12 and 23 to 26 lost their column B.
            var junctions = across.Where(one => one.Kind == PickTowerSteelKind.Junction).Select(one => one.Line).ToArray();
            Assert.Equal(new[] { 9, 10, 11, 12, 23, 24, 25, 26 }, junctions);
            Assert.All(across.Where(one => one.Kind == PickTowerSteelKind.Junction), one => Assert.False(one.Kept));

            // Their beam goes lower by the drop, and so do the headers over it.
            var layout = PickTowerLayout.Of(rack);
            Assert.Equal(1.25, layout.DropAt(10));
            Assert.Equal(0, layout.DropAt(8));
            var central = across.First(one => one.Kind == PickTowerSteelKind.Central);
            var junction = across.First(one => one.Kind == PickTowerSteelKind.Junction);
            Assert.Equal(central.BeamTop - 1.25, junction.BeamTop, 6);
            var tunnelModule = layout.Modules.First(module => module.Zone == PickTowerZone.Tunnel);
            Assert.Equal(layout.LineOf(8).Spans[tunnelModule.Index].Base - 1.25, layout.LineOf(10).Spans[tunnelModule.Index].Base, 6);
        }

        [Fact]
        public void TheFramesOfTheCentralTunnelStandInsideItBesideTheEdgePosts()
        {
            var rack = PickTowerSteelKit.Tower();
            var plan = PlanOf(rack);
            var layout = PickTowerLayout.Of(rack);
            var over = layout.Modules.Where(module => module.Zone == PickTowerZone.Tunnel).ToList();
            var frame = plan.Elements.First(one => one.Kind == PickTowerSteelKind.Central);
            Assert.Equal(over[0].Start, frame.OriginX - frame.Frame.Left.Half, 6);
            Assert.Equal(over[^1].End, frame.OriginX + frame.Frame.Right.Axis + frame.Frame.Right.Half, 6);
            Assert.Equal(plan.CentralTop, frame.Frame.Top, 6);
            // A stiffener on both sides under each post over the tunnel: five posts there.
            var added = frame.Beam.Beam.Content.Stiffeners.Count - PickTowerSteelKit.Central.Content.Beam.Stiffeners.Count;
            Assert.Equal(layout.PostsOf(0).Count(post => post.Module.Zone == PickTowerZone.Tunnel), added);
        }

        [Fact]
        public void TheSeparatorsGoAtEqualPartsWithTheirHolesInTheWebs()
        {
            var rack = PickTowerSteelKit.Tower();
            var plan = PlanOf(rack);
            var ties = plan.Elements.Where(one => one.Kind == PickTowerSteelKind.CentralTie && one.Line == 1).OrderBy(one => one.OriginX).ToList();
            Assert.Equal(3, ties.Count);
            var frame = plan.Elements.First(one => one.Kind == PickTowerSteelKind.Central && one.Line == 0);
            var start = frame.OriginX + frame.Frame.Left.Half;
            var free = frame.Frame.SpanOfFaces;
            Assert.Equal(start + free / 4, ties[0].OriginX, 3);
            Assert.Equal(start + free / 2, ties[1].OriginX, 3);
            // As long as what is left between the webs, less 1/8 at each tip.
            var plans = PickTowerSteelKit.Plans(rack);
            var apart = plans.Lines[1] - plans.Lines[0];
            Assert.Equal(apart - 0.35 - 0.25, ties[0].Beam.Beam.Length, 3);
            // The frame at line 0 has the holes of the plates of its three separators: four holes each.
            var holes = frame.Beam.GroupHoles.Count;
            Assert.Equal(3 * 4, holes);
            var middle = plan.Elements.First(one => one.Kind == PickTowerSteelKind.Central && one.Line == 2);
            Assert.Equal(3 * 4, middle.Beam.GroupHoles.Count); // the same holes for the separators of both sides
        }

        [Fact]
        public void TheTransferFrameHasTheHolesOfTheBeamsThatArriveAndItsStiffenersOnTheSideOfTheTunnelAcross()
        {
            var rack = PickTowerSteelKit.Tower();
            var plan = PlanOf(rack);
            var transfer = plan.Elements.Single(one => one.Kind == PickTowerSteelKind.Transfer && one.Cross == 0);
            var added = transfer.Beam.Beam.Content.Stiffeners.Skip(PickTowerSteelKit.Transfer.Content.Beam.Stiffeners.Count).ToList();
            Assert.Equal(4, added.Count); // lines 9 to 12
            Assert.All(added, one => Assert.Equal(SteelBeamStiffenerSides.Front, one.Sides));
            // The end plate of the W21X44 has three rows of two holes; four lines arrive; the separators to the first frame, three of four holes.
            Assert.Equal(4 * 6 + 3 * 4, transfer.Beam.GroupHoles.Count);
            var frames = plan.Elements.Where(one => one.Kind == PickTowerSteelKind.Cross && one.Cross == 0).ToList();
            Assert.Equal(5, frames.Count); // the other five rows of posts of side B
        }

        [Fact]
        public void TheBomCountsTheFramesAsRigidFramesInTheStructure()
        {
            var bom = PickTowerBom.Build(PickTowerSteelKit.Plans(PickTowerSteelKit.Tower()));
            var frames = bom.Components.Where(one => one.Category == PickTowerSteelPlan.FrameCategory).ToList();
            Assert.All(frames, one => Assert.Equal(RackCad.Application.Bom.BomParts.Structure, one.Part));
            Assert.Equal(35 + 2 + 10, frames.Sum(one => one.Quantity)); // a frame per line, a transfer and five frames per tunnel across
            Assert.Equal(8, frames.Where(one => one.Description.Contains("sin la columna del lado B")).Sum(one => one.Quantity));
            Assert.Equal(2, frames.Where(one => one.Description.EndsWith(", de transferencia")).Sum(one => one.Quantity));
            var ties = bom.Components.Where(one => one.Category == PickTowerSteelPlan.TieCategory).ToList();
            Assert.Equal(34 * 3 + 2 * 5 * 3, ties.Sum(one => one.Quantity));
        }

        [Fact]
        public void TheViewsDrawTheSteel()
        {
            var plans = PickTowerSteelKit.Plans(PickTowerSteelKit.Tower());
            var cut = PickTowerViews.Build(plans, new PickTowerViewKey(PickTowerViewKind.Section, 10));
            Assert.Contains(cut.Lines, line => line.Kind == PickTowerLineKind.Steel);
            var face = PickTowerViews.Build(plans, new PickTowerViewKey(PickTowerViewKind.Face, 1));
            Assert.Contains(face.Lines, line => line.Kind == PickTowerLineKind.Steel);
            Assert.Contains(face.Lines, line => line.Kind == PickTowerLineKind.SteelHidden);
            var floor = PickTowerViews.Build(plans, new PickTowerViewKey(PickTowerViewKind.LevelPlan, 1));
            Assert.Contains(floor.Lines, line => line.Kind == PickTowerLineKind.SteelHidden);
            Assert.Contains(floor.Lines, line => line.Kind == PickTowerLineKind.Steel);

            // In the plan, each column is cut over its base: the outline of its section where the frame placed it.
            var central = plans.Steel.Elements.First(one => one.Kind == PickTowerSteelKind.Central);
            var side = central.Frame.SideAt(false);
            var outline = side.Section.Contour().First().ToList();
            (double X, double Y) At(int i) => (central.OriginX + side.Axis + outline[i].X, central.OriginY - (outline[i].Y + side.Shift));
            static bool Near((double X, double Y) one, double x, double y) => Math.Abs(one.X - x) < 1e-6 && Math.Abs(one.Y - y) < 1e-6;
            Assert.Contains(PickTowerSteelViews.Plan(plans, 0), line => line.Kind == PickTowerLineKind.Steel
                && (Near(At(0), line.X1, line.Y1) && Near(At(1), line.X2, line.Y2) || Near(At(1), line.X1, line.Y1) && Near(At(0), line.X2, line.Y2)));
        }

        [Fact]
        public void ACopedBeamIsLevelWithTheTransferFrame()
        {
            var rack = PickTowerSteelKit.Tower(PickTowerSteelKit.Steel(PickTowerTransferJoint.Coped));
            Assert.Equal(0, rack.Steel.Cross[0].Drop);
            var plan = PlanOf(rack);
            Assert.DoesNotContain(plan.Issues, issue => issue.IsError);
            var junction = plan.Elements.First(one => one.Kind == PickTowerSteelKind.Junction);
            Assert.Equal(plan.AcrossTop, junction.BeamTop, 6);
            Assert.NotNull(junction.Beam.Beam.Content.Right.TopCope);
        }

        [Fact]
        public void ALevelThatBringsTheTunnelsAcrossDownLeavesTheTransferFramesLowerAndTheTowerSaysIt()
        {
            var rack = Settled(PickTowerExample.Create(PickTowerTestKit.Catalog) with { Steel = PickTowerSteelKit.Steel() });
            var errors = PickTowerSteelKit.Plans(rack).Issues.Where(issue => issue.IsError).Select(issue => issue.Text).ToList();
            Assert.Contains(errors, text => text.Contains("sus vigas no llegan a su alma") && text.Contains("baja los túneles transversales"));
        }

        private static PickTowerRack Settled(PickTowerRack rack) => PickTowerSteelKit.Settled(rack);

        [Fact]
        public void WithoutTemplatesTheTowerSaysWhichOnes()
        {
            var rack = PickTowerSteelKit.Tower(new PickTowerSteel { IsOn = true });
            var issues = PickTowerSteelKit.Plans(rack).Issues.Where(issue => issue.IsError).Select(issue => issue.Text).ToList();
            Assert.Contains(issues, text => text.Contains("marco rígido del túnel central"));
        }

        // The frames as the page «Marco rígido» makes them, with each joint it offers: the tower is drawn, or says why in its own words.
        [Fact]
        public void EveryJointOfTheFramePageGivesATowerOrSaysWhy()
        {
            foreach (var kind in Enum.GetValues<SteelFrameJointKind>())
            {
                PickTowerFrameChoice Choice(string name, string beam)
                {
                    var frame = SteelFrameEditing.Start(PickTowerSteelKit.Sections);
                    frame = frame with { Content = frame.Content with { Beam = SteelFrameEditing.BeamOf(beam) } };
                    var fix = SteelFrameFixes.With(new SteelFrameCheck(SteelFrameParts.Of(frame, PickTowerSteelKit.Sections)), false, kind, PickTowerSteelKit.Sections);
                    return new PickTowerFrameChoice(name + "-id", name, Assert.IsType<SteelFrameFix>(fix).Frame.Content);
                }

                var central = Choice("MR-21", SteelBeamTestKit.W21);
                var cross = PickTowerSteelKit.Steel().Cross[0] with { Frame = Choice("MR-18", PickTowerSteelKit.W18), Transfer = Choice("MT-24", PickTowerSteelKit.W24) };
                foreach (var tip in new[] { PickTowerSteelKit.Tip, null })
                    foreach (var joint in Enum.GetValues<PickTowerTransferJoint>())
                    {
                        var rack = PickTowerSteelKit.Tower(PickTowerSteelKit.Steel() with { Frame = central, Cross = new[] { cross with { Tip = tip, Joint = joint } } });
                        var plans = PickTowerSteelKit.Plans(rack);
                        var errors = plans.Issues.Where(issue => issue.IsError).Select(issue => issue.Text).ToList();
                        var what = kind + ", " + joint + (tip == null ? ", sin punta" : ", con punta") + ": " + string.Join(" | ", errors);
                        if (tip != null || errors.Count == 0)
                        {
                            // With the tip of 12 in every joint fits; without it, the ones whose beam has no plate are drawn too, with a warning.
                            Assert.True(errors.Count == 0, what);
                            Assert.Equal((47, 0, 132), plans.SteelCounts);
                            Assert.All(PickTowerViews.KeysOf(rack), key => PickTowerViews.Build(plans, key));
                            continue;
                        }

                        // A plate of a joint with a column that does not fit at the web: that, once for each tunnel across, and nothing else.
                        Assert.True(errors.All(text => text.Contains("no cabe entre los patines del marco de transferencia") && text.Contains("«Punta que llega»")), what);
                        Assert.Equal(2, errors.Count);
                        Assert.Equal((0, 0, 0), plans.SteelCounts);
                    }
            }
        }

        // «Sí se cambia la plantilla, al actualizar.»
        [Fact]
        public void ATemplateChangedInTheDrawingIsTakenWhenAskedAndSaidMeanwhile()
        {
            var rack = PickTowerSteelKit.Tower();
            var frames = new[] { Template(PickTowerSteelKit.Central), Template(PickTowerSteelKit.Transfer), Template(PickTowerSteelKit.Cross) };
            var beams = new[] { Template(PickTowerSteelKit.Tie), Template(PickTowerSteelKit.Tip) };
            Assert.Same(rack, PickTowerSteelTemplates.Refreshed(rack, frames, beams));
            Assert.Empty(PickTowerSteelTemplates.Changed(rack, frames, beams));
            Assert.Null(PickTowerSteelTemplates.ChangedText(Array.Empty<string>()));

            // The drawing changed «MR-18» and «SEP-8», renamed «SEP-8B»: the page names them, and the tower takes both, with their new names, where it has them.
            var deeper = frames[2] with { Content = SteelFrameTestKit.Bare.WithBeam(SteelFrameEditing.BeamOf(PickTowerSteelKit.W24)).Joined(SteelFrameJointKind.EndPlate).Content };
            var renamed = beams[0] with { Name = "SEP-8B" };
            var now = new[] { frames[0], frames[1], deeper };
            var nowBeams = new[] { renamed, beams[1] };
            Assert.Equal(new[] { "SEP-8B", "MR-18" }, PickTowerSteelTemplates.Changed(rack, now, nowBeams)); // in the order of the tab: the central tunnel first
            Assert.Equal("Las plantillas «MR-18», «SEP-8B» cambiaron en el dibujo: la torre las toma al actualizar o insertar.", PickTowerSteelTemplates.ChangedText(new[] { "MR-18", "SEP-8B" }));
            var taken = PickTowerSteelTemplates.Refreshed(rack, now, nowBeams);
            Assert.Equal((PickTowerSteelKit.W24, "SEP-8B", "SEP-8B"), (taken.Steel.Cross[0].Frame.Content.Beam.SectionId, taken.Steel.Tie.TemplateName, taken.Steel.Cross[0].Tie.TemplateName));
            Assert.Equal(rack.Steel.Frame, taken.Steel.Frame);
            Assert.Empty(PickTowerSteelTemplates.Changed(taken, now, nowBeams));

            // A template the drawing no longer has stays as the tower carries it; the ids are compared as the templates compare them.
            Assert.Same(rack, PickTowerSteelTemplates.Refreshed(rack, Array.Empty<SteelFrameTemplate>(), Array.Empty<SteelBeamTemplate>()));
            var upper = new[] { frames[0] with { Id = frames[0].Id.ToUpperInvariant(), Content = deeper.Content } };
            Assert.Equal(PickTowerSteelKit.W24, PickTowerSteelTemplates.Refreshed(rack, upper, beams).Steel.Frame.Content.Beam.SectionId);
            // Off, nothing is taken.
            var off = rack with { Steel = rack.Steel with { IsOn = false } };
            Assert.Empty(PickTowerSteelTemplates.Changed(off, now, nowBeams));
        }

        private static SteelFrameTemplate Template(PickTowerFrameChoice choice) => new SteelFrameTemplate(choice.TemplateId, choice.TemplateName, choice.Content);

        private static RackCad.Domain.Systems.SteelBeams.SteelBeamTemplate Template(PickTowerBeamChoice choice) => new RackCad.Domain.Systems.SteelBeams.SteelBeamTemplate(choice.TemplateId, choice.TemplateName, choice.Content);

        [Fact]
        public void TheSteelOfATunnelAcrossGoesWithItAndANewOneTakesTheLast()
        {
            var second = new PickTowerCrossSteel { Frame = PickTowerSteelKit.Transfer, Ties = 5 };
            var rack = PickTowerSteelKit.Example() with { Steel = PickTowerSteelKit.Steel() with { Cross = new[] { PickTowerSteelKit.Steel().Cross[0], second } } };
            Assert.Equal(2, rack.CrossTunnels.Count);

            var withoutFirst = PickTowerEditing.WithTunnelAcrossRemoved(rack, 0);
            Assert.Equal((1, 5), (withoutFirst.CrossTunnels.Count, Assert.Single(withoutFirst.Steel.Cross).Ties));
            var withoutSecond = PickTowerEditing.WithTunnelAcrossRemoved(rack, 1);
            Assert.Equal(3, Assert.Single(withoutSecond.Steel.Cross).Ties);
            // The last one stays for the tunnel added later, and a tunnel without its own takes it.
            var none = PickTowerEditing.WithTunnelAcrossRemoved(withoutSecond, 0);
            Assert.Equal((0, 1), (none.CrossTunnels.Count, none.Steel.Cross.Count));
            Assert.Same(none.Steel.Cross[0], PickTowerEditing.WithTunnelAcrossAdded(none).Steel.CrossAt(0));

            // Changing the steel of the third gives the ones before it the one they showed.
            var three = PickTowerEditing.WithCrossSteel(withoutSecond, 2, cross => cross with { Ties = 7 });
            Assert.Equal(new[] { 3, 3, 7 }, three.Steel.Cross.Select(cross => cross.Ties).ToArray());
            Assert.All(three.Steel.Cross.Take(2), cross => Assert.Same(PickTowerSteelKit.Cross, cross.Frame));
            Assert.Equal(new PickTowerCrossSteel(), PickTowerEditing.WithCrossSteel(PickTowerSteelKit.Example(), 0, _ => null).Steel.Cross[0]);
        }

        [Fact]
        public void TheRulesOfTheSteelSayWhatCannotBe()
        {
            var rack = PickTowerSteelKit.Tower();
            Assert.DoesNotContain(PickTowerRules.Check(rack), issue => issue.Text.StartsWith("Túneles", StringComparison.Ordinal));

            string[] ErrorsOf(PickTowerSteel steel) => PickTowerRules.Check(rack with { Steel = steel }).Where(issue => issue.IsError && issue.Text.StartsWith("Túneles", StringComparison.Ordinal)).Select(issue => issue.Text).ToArray();
            Assert.Contains("Túneles: elige cómo se carga el túnel central.", ErrorsOf(rack.Steel with { Support = (PickTowerTunnelSupport)9 }));
            Assert.Contains("Túneles: elige de dónde sale el ancho del túnel central.", ErrorsOf(rack.Steel with { Measure = (PickTowerTunnelMeasure)9 }));
            Assert.Contains("Túneles: elige el alto libre bajo los marcos de transferencia.", ErrorsOf(rack.Steel with { UnderTransfer = (PickTowerTransferClear)9 }));
            Assert.Contains("Túneles: el ancho libre entre las columnas de los marcos debe ser mayor que 0.", ErrorsOf(rack.Steel with { Measure = PickTowerTunnelMeasure.InsideFrames, InsideWidth = 0 }));
            Assert.Empty(ErrorsOf(rack.Steel with { Measure = PickTowerTunnelMeasure.InsideFrames, InsideWidth = 0, Support = PickTowerTunnelSupport.EdgeBeams })); // not used on edge beams
            Assert.Contains("Túneles: los separadores entre dos marcos del túnel central van de 0 a 20.", ErrorsOf(rack.Steel with { Ties = 21 }));
            Assert.Contains("Túneles: los separadores entre dos marcos del túnel central van de 0 a 20.", ErrorsOf(rack.Steel with { Ties = -1 }));
            Assert.Empty(ErrorsOf(rack.Steel with { Ties = 0 }));
            // Each tunnel across, the one it shows: the second takes the first.
            var cross = rack.Steel.Cross[0];
            Assert.Equal(new[] { "Túneles, túnel transversal 1: los separadores entre dos marcos van de 0 a 20.", "Túneles, túnel transversal 2: los separadores entre dos marcos van de 0 a 20." },
                ErrorsOf(rack.Steel with { Cross = new[] { cross with { Ties = 21 } } }));
            Assert.Equal(new[] { "Túneles, túnel transversal 2: elige cómo llegan las vigas al marco de transferencia." },
                ErrorsOf(rack.Steel with { Cross = new[] { cross, cross with { Joint = (PickTowerTransferJoint)9 } } }));

            // Off, nothing of it is checked; on without tunnels, a warning.
            Assert.Empty(ErrorsOf(rack.Steel with { IsOn = false, Ties = 99 }));
            var plain = PickTowerRules.Check(rack with { HasTunnel = false, CrossTunnels = Array.Empty<PickTowerCrossTunnel>() });
            Assert.Contains(plain, issue => !issue.IsError && issue.Text == "Túneles: el acero está encendido, pero la torre no tiene túneles: no se dibuja nada de él.");
        }
    }
}
