using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.PickTower;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-79 (Lote 11, ADR-0082): each header of each line of posts may go to another height, as the ones beside the aisles of a tower often do.</summary>
    public class PickTowerHeaderHeightTests
    {
        private static PickTowerRack Example() => PickTowerExample.Create();

        private static PickTowerPlans Plans(PickTowerRack rack) => new PickTowerPlans(rack, PickTowerTestKit.Catalog);

        private static PickTowerHeaderKey A(int line, int number) => new PickTowerHeaderKey(line, PickTowerHeaderZone.A, number);

        private static PickTowerHeaderKey B(int line, int number) => new PickTowerHeaderKey(line, PickTowerHeaderZone.B, number);

        private static PickTowerHeaderKey T(int line, int number) => new PickTowerHeaderKey(line, PickTowerHeaderZone.Tunnel, number);

        // Every header of the two lines of the aisles, at 372.
        private static PickTowerRack TallAisles()
        {
            var layout = PickTowerLayout.Of(Example());
            return PickTowerEditing.WithHeaderHeight(Example(),
                new[] { 6, 7, 20, 21 }.SelectMany(line => layout.Modules.Where(module => module.IsHeader).Select(module => layout.KeyOf(line, module).Value)), 372);
        }

        [Fact]
        public void AHeaderIsNamedFromTheFaceOfItsSide()
        {
            var layout = PickTowerLayout.Of(Example());
            var headers = layout.Modules.Where(module => module.IsHeader).ToList();
            var keys = headers.Select(module => layout.KeyOf(6, module).Value).ToList();
            Assert.Equal((A(6, 1), B(6, 1)), (keys[0], keys[^1])); // each side counts from its own face
            Assert.Equal(keys.Count, keys.Distinct().Count());
            Assert.Equal(Example().HeadersA, keys.Count(key => key.Zone == PickTowerHeaderZone.A));
            Assert.Equal(Example().HeadersB, keys.Count(key => key.Zone == PickTowerHeaderZone.B));
            for (var i = 0; i < headers.Count; i++) Assert.Same(headers[i], layout.HeaderOf(keys[i]));
            Assert.Null(layout.KeyOf(6, layout.Modules.First(module => !module.IsHeader)));
            Assert.Null(layout.HeaderOf(A(0, Example().HeadersA + 1)));

            // So another header on side A does not move what was written on side B.
            var rack = PickTowerEditing.WithHeaderHeight(Example(), new[] { B(6, 1) }, 372) with { HeadersA = Example().HeadersA + 1 };
            var line = PickTowerLayout.Of(rack).LineOf(6);
            Assert.Equal((324.0, 372.0), (line.Spans[0].Top, line.Spans[^1].Top));
        }

        [Fact]
        public void OnlyTheHeadersChosenGoToIt()
        {
            var rack = PickTowerEditing.WithHeaderHeight(Example(), new[] { A(6, 1), A(6, 2) }, 372);
            var layout = PickTowerLayout.Of(rack);
            var line = layout.LineOf(6);
            Assert.Equal(new[] { 372.0, 372, 372, 324, 324 }, layout.Modules.Take(5).Select(module => line.Spans[module.Index].Top)); // a separator goes to the lower of its two
            Assert.All(layout.Lines.Where(one => one.Line != 6), one => Assert.All(one.Spans, span => Assert.Equal(324, span.Top)));
            Assert.Equal((372.0, 324.0), (layout.Highest, rack.Height));

            // The same number as the tower is still its own; without it, it has the one of the tower again.
            Assert.Equal(324, Assert.Single(PickTowerEditing.WithHeaderHeight(Example(), new[] { A(6, 1) }, 324).HeaderHeights).Height);
            Assert.Equal(new[] { new PickTowerHeaderHeight(A(6, 2), 372) }, PickTowerEditing.WithHeaderHeight(rack, new[] { A(6, 1) }, null).HeaderHeights);
            // The height the levels ask for does not change with them.
            Assert.Equal(324, PickTowerHeights.Settled(rack).Height);
        }

        [Theory]
        [InlineData(FrameConstruction.StructuralBolted)]
        [InlineData(FrameConstruction.Formed)]
        public void TheViewsAndTheBomHaveThem(FrameConstruction construction)
        {
            var (plain, tall) = (Plans(Example() with { Construction = construction, Floors = PickTowerFloors.Off }), Plans(TallAisles() with { Construction = construction, Floors = PickTowerFloors.Off }));
            static double Tallest(PickTowerPlans plans, PickTowerViewKey key) => PickTowerViews.Build(plans, key).Plan.Flatten().Instances.Where(piece => piece.Role == HeaderBlockRole.Post)
                .Max(piece => piece.Insertion.Y + piece.DynamicParameters.Where(pair => pair.Key == "LONGITUD").Select(pair => pair.Value).DefaultIfEmpty(0).Max());
            static PickTowerViewKey Cut(int front) => new PickTowerViewKey(PickTowerViewKind.Section, front);

            // The aisle is its own cut, 48 in taller; a front far from it is the one it was; and the face has the two heights.
            Assert.Equal(48, Tallest(tall, Cut(7)) - Tallest(plain, Cut(7)), 6);
            Assert.Equal(Tallest(plain, Cut(1)), Tallest(tall, Cut(1)), 6);
            var face = new PickTowerViewKey(PickTowerViewKind.Face, 0);
            Assert.Equal(48, Tallest(tall, face) - Tallest(plain, face), 6);

            // As many headers as before, and the ones of the four lines, taller.
            static Dictionary<double, int> Headers(PickTowerPlans of) => PickTowerBom.Build(of).Components.Where(one => one.Category == BomBuilder.Cabecera)
                .GroupBy(one => one.Length).ToDictionary(group => group.Key, group => group.Sum(one => one.Quantity));
            var (was, now) = (Headers(plain), Headers(tall));
            Assert.Equal(was.Values.Sum(), now.Values.Sum());
            var floor = plain.Layout.Modules.Count(module => module.IsHeader && module.Zone != PickTowerZone.Tunnel);
            Assert.Equal((4 * floor, was[324] - 4 * floor), (now[372], now[324]));
        }

        [Fact]
        public void AHeaderTooShortIsSaidWithItsLinesAndWhatItNeeds()
        {
            static string[] Errors(PickTowerRack rack) => PickTowerRules.Check(rack).Where(issue => issue.IsError).Select(issue => issue.Text).ToArray();
            Assert.Empty(Errors(TallAisles()));
            Assert.NotEmpty(Errors(PickTowerEditing.WithHeaderHeight(Example(), new[] { A(6, 1) }, -5)));
            Assert.Contains(Errors(PickTowerEditing.WithHeaderHeight(Example(), new[] { A(6, 1), A(7, 1) }, 30)), text => text.StartsWith("Avanzado: la cabecera 1 de P7 y P8 ", StringComparison.Ordinal));
            Assert.Contains(Errors(PickTowerEditing.WithHeaderHeight(Example(), new[] { T(6, 1) }, 115)), text => text.Contains("túnel", StringComparison.Ordinal) && text.Contains("P7", StringComparison.Ordinal));

            // The beds of the fronts beside it need their posts.
            Assert.Contains(Errors(PickTowerEditing.WithHeaderHeight(Example(), new[] { A(3, 1) }, 200)), text => text.Contains("súbela en «Avanzado»", StringComparison.Ordinal));
            // A header between two aisles in a row holds no bed: it may be lower.
            var gap = PickTowerEditing.WithUse(Example(), new[] { 8 }, PickTowerFrontUse.Aisle) with { Floors = PickTowerFloors.Off };
            Assert.Empty(Errors(PickTowerEditing.WithHeaderHeight(gap, new[] { A(7, 1) }, 150)));
        }

        // Eight fronts, the seventh an aisle, and nothing across: the last line is P9.
        private static PickTowerRack Short() => PickTowerEditing.WithFrontCount(Example() with { CrossTunnels = Array.Empty<PickTowerCrossTunnel>() }, 8);

        private static int[] CutLines(PickTowerRack rack) => Enumerable.Range(1, rack.Fronts.Count).Select(PickTowerLayout.Of(rack).CutLineOf).ToArray();

        private static string[] Warnings(PickTowerRack rack) => PickTowerRules.Check(rack).Select(issue => issue.Text).Where(text => text.Contains("ningún corte", StringComparison.Ordinal)).ToArray();

        // The own heights the headers of the cuts go up to, and the ones the BOM counts.
        private static void SeesWhatItCounts(PickTowerRack rack, params double[] heights)
        {
            var plans = Plans(rack);
            var layout = PickTowerLayout.Of(rack);
            var cuts = PickTowerViews.CutsOf(rack).Select(fronts => PickTowerViews.Build(plans, new PickTowerViewKey(PickTowerViewKind.Section, fronts[0])));
            var drawn = cuts.SelectMany(cut => cut.Plan.Flatten().Instances).Where(piece => piece.Role == HeaderBlockRole.Post && piece.Insertion.Y < 1)
                .Select(piece => piece.DynamicParameters.TryGetValue("LONGITUD", out var length) ? length : 0);
            var counted = PickTowerBom.Build(plans).Components.Where(one => one.Category == BomBuilder.Cabecera).Select(one => one.Length);
            double[] Over(IEnumerable<double> all) => all.Where(height => height > 324.5).Distinct().OrderBy(height => height).ToArray();
            Assert.Equal(heights, Over(drawn));
            Assert.Equal(heights, Over(counted));
        }

        [Fact]
        public void AHeightNoOtherCutShowsTurnsTheCutOfItsFront()
        {
            // With no heights of their own, each cut draws the line before its front, as always.
            Assert.Equal(Enumerable.Range(0, 8), CutLines(Short()));

            // The last line of the tower was in no cut, and neither was the one before a blank front: what is counted is drawn.
            var last = PickTowerEditing.WithHeaderHeight(Short(), new[] { A(8, 2) }, 400);
            Assert.Equal(new[] { 0, 1, 2, 3, 4, 5, 6, 8 }, CutLines(last));
            Assert.Contains(PickTowerViews.CutsOf(last), fronts => fronts.SequenceEqual(new[] { 8 }));
            SeesWhatItCounts(last, 400);
            var blank = PickTowerEditing.WithHeaderHeight(PickTowerEditing.WithUse(Short(), new[] { 4 }, PickTowerFrontUse.Blank), new[] { A(3, 2) }, 400);
            Assert.Equal(3, CutLines(blank)[2]);
            SeesWhatItCounts(blank, 400);

            // Two lines in a row: the cut of the front before turns too, and both are seen.
            var two = PickTowerEditing.WithHeaderHeight(last, new[] { A(7, 2) }, 372);
            Assert.Equal(new[] { 0, 1, 2, 3, 4, 5, 7, 8 }, CutLines(two));
            SeesWhatItCounts(two, 372, 400);
            Assert.All(new[] { last, blank, two }, rack => Assert.Empty(Warnings(rack)));

            // Nine lines of nine heights do not go in eight cuts: the one left out is said.
            var all = Enumerable.Range(0, 9).Aggregate(Short(), (rack, line) => PickTowerEditing.WithHeaderHeight(rack, new[] { A(line, 2) }, 330 + 6 * line));
            var hidden = Assert.Single(PickTowerLayout.Of(all).LinesInNoCut);
            Assert.Equal("Avanzado: ningún corte muestra las alturas de P" + (hidden + 1) + ", porque cada corte dibuja una sola de las dos líneas de su frente. El BOM sí las cuenta.", Assert.Single(Warnings(all)));
            Assert.Equal(8, CutLines(all).Distinct().Count());

            // Over a tunnel across from end to end, the cuts show the posts on its beam, and the lines at its ends have nothing else to show.
            var across = PickTowerEditing.WithFrontCount(Short(), 3) with { CrossTunnels = new[] { new PickTowerCrossTunnel(PickTowerSide.A, 1, 3) } };
            var over = PickTowerEditing.WithHeaderHeight(across, new[] { B(1, 1) }, 372);
            Assert.Equal(new[] { 1, 1, 2 }, CutLines(over));
            Assert.Empty(Warnings(over));
        }

        [Fact]
        public void ACutThatTurnsLosesNoSafetyWhenAnotherCutCanTurnWithIt()
        {
            static PickTowerRack Guarded(PickTowerRack rack) => rack with { Safety = PickTowerSafetyRules.Defaults(PickTowerTestKit.Catalog) };
            static string[] Hidden(PickTowerRack rack) => Plans(rack).Issues.Select(issue => issue.Text).Where(text => text.Contains("seguridad", StringComparison.Ordinal)).ToArray();

            // A defense of its own in P8: the cut of front 7 turns to keep it, and the one of front 8 shows P9.
            var rack = Guarded(Short());
            var defense = rack.Safety.First(selection => selection.ElementId == Plans(rack).Safety.Of(SelectiveSafetyDefaults.DefensaType).ElementId);
            defense.DefensaPosts.Add(new SafetyPostDefense { PostIndex = 7, ExitLength = 96, EntranceAuto = true });
            var turned = PickTowerEditing.WithHeaderHeight(rack, new[] { A(8, 2) }, 400);
            Assert.Equal(new[] { 0, 1, 2, 3, 4, 5, 7, 8 }, CutLines(turned));
            Assert.Empty(Hidden(turned));

            // With two fronts there is no other cut: the height is seen, and what is not is said.
            var two = PickTowerEditing.WithHeaderHeight(Guarded(PickTowerEditing.WithFrontCount(Short(), 2)), new[] { A(2, 2) }, 400);
            Assert.Equal(new[] { 0, 2 }, CutLines(two));
            Assert.Equal("Avanzado: para enseñar las alturas propias, ningún corte muestra la seguridad de P2. La planta y el BOM sí la llevan.", Assert.Single(Hidden(two)));
            Assert.Empty(Hidden(two with { Safety = Array.Empty<SelectiveSafetySelection>() }));
            Assert.Empty(Hidden(Guarded(PickTowerEditing.WithFrontCount(Short(), 2))));
        }

        [Fact]
        public void ABlockOfAnotherHeightHasAnotherName()
        {
            static string[] Names(PickTowerPlans plans, int front) => plans.Section(front).Headers.Select(group => group.Name).Where(name => !name.StartsWith("TORRE CAMA", StringComparison.Ordinal)).Distinct().ToArray();
            var plans = Plans(TallAisles());
            Assert.Contains(Names(plans, 7), name => name.EndsWith(" H372", StringComparison.Ordinal));
            Assert.DoesNotContain(Names(plans, 1), name => name.Contains(" H", StringComparison.Ordinal));
            Assert.Empty(Names(plans, 7).Intersect(Names(plans, 1)));
        }

        [Fact]
        public void AHeightGoesAndStaysWithItsHeader()
        {
            var rack = PickTowerEditing.WithHeaderHeight(Short(), new[] { A(8, 3), B(8, 1) }, 372);
            Assert.Equal(new[] { B(8, 1) }, PickTowerEditing.WithStructure(rack, old => old with { HeadersA = 2 }).HeaderHeights.Select(own => own.Header));
            Assert.Empty(PickTowerEditing.WithFrontCount(rack, 7).HeaderHeights);
            Assert.Equal(2, PickTowerEditing.WithFrontCount(rack, 8).HeaderHeights.Count);

            // The fronts taken away that come back bring them, without touching what is written there meanwhile.
            var three = PickTowerEditing.WithFrontCount(rack, 3);
            Assert.Equal(rack.HeaderHeights, PickTowerEditing.WithFrontCount(three, 8, null, rack.HeaderHeights).HeaderHeights);
            Assert.Empty(PickTowerEditing.WithFrontCount(three, 7, null, rack.HeaderHeights).HeaderHeights);

            // Between blank fronts there are no posts, but what was written there comes back with them, as what their cells carry.
            var blank = PickTowerEditing.WithUse(rack, new[] { 8 }, PickTowerFrontUse.Blank);
            Assert.False(PickTowerLayout.LineExists(blank, 8));
            Assert.Equal(rack.HeaderHeights, PickTowerEditing.WithUse(blank, new[] { 8 }, PickTowerFrontUse.Loaded).HeaderHeights);
        }

        [Fact]
        public void AHeightItsTemplateDoesNotGoInIsSaidBeforeInserting()
        {
            // A recipe that starts at 48 went in every header when it was chosen; then one over the tunnel is cut short.
            var template = PickTowerTestKit.Template(FrameConstruction.StructuralBolted, eachPostHeight: true);
            template.Cabecera.Horizontals[0].Elevation = 48;
            var rack = PickTowerEditing.WithUse(Example(), new[] { 7, 8 }, PickTowerFrontUse.Aisle) with { Floors = PickTowerFloors.Off };
            Assert.Null(PickTowerCabeceraTemplate.Refusal(template, rack, PickTowerTestKit.Catalog));
            rack = PickTowerCabeceraTemplate.With(rack, template);
            Assert.Empty(Plans(rack).Issues);

            var cut = PickTowerEditing.WithHeaderHeight(rack, new[] { T(7, 1) }, 150);
            Assert.Empty(PickTowerRules.Check(cut).Where(issue => issue.IsError));
            var said = Assert.Single(Plans(cut).Issues);
            Assert.True(said.IsError);
            Assert.StartsWith("La plantilla «" + template.Name + "» no queda en una cabecera de ", said.Text, StringComparison.Ordinal);
        }

        [Fact]
        public void ThePlanOfALevelHasTheHeadersThatReachIt()
        {
            var rack = PickTowerEditing.WithUse(Example(), new[] { 7, 8 }, PickTowerFrontUse.Aisle) with { Floors = PickTowerFloors.Off };
            var low = PickTowerEditing.WithHeaderHeight(rack, new[] { A(7, 1) }, 200);
            int Posts(PickTowerRack of, int level)
            {
                var plans = Plans(of);
                return plans.PlanOf(level).Flatten().Instances.Count(piece => piece.Role == HeaderBlockRole.Post && Math.Abs(piece.Insertion.Y - plans.Lines[7]) < 3);
            }

            Assert.Equal((Posts(rack, 2), Posts(rack, 3) - 2), (Posts(low, 2), Posts(low, 3)));
        }

        [Fact]
        public void ATemplateGivesItsCabeceraAtEachHeight()
        {
            // One whose lattice follows the height is made at 372 too.
            var rack = TallAisles() with { Construction = FrameConstruction.Formed, Floors = PickTowerFloors.Off };
            var template = PickTowerTestKit.Template(FrameConstruction.Formed, eachPostHeight: true);
            Assert.Null(PickTowerCabeceraTemplate.Refusal(template, rack, PickTowerTestKit.Catalog));
            var headers = PickTowerBom.Build(PickTowerCabeceraTemplate.With(rack, template), PickTowerTestKit.Catalog).Components.Where(one => one.Category == BomBuilder.Cabecera).ToList();
            Assert.Contains(headers, one => one.Length == 372);
            Assert.Contains(headers, one => one.Length == 324);
        }
    }
}
