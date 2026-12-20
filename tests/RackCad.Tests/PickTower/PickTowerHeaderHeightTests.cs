using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.PickTower;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;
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
