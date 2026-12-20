using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Domain.Systems.Mezzanine;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-78 (Lote 5, ADR-0077): the square metres of floor of a mezzanine and what it is covered with.</summary>
    public class MezzanineAreasTests
    {
        private static MezzanineRack Example() => MezzanineTestKit.Example();

        private static MezzanineAssembly Assembly(MezzanineRack rack) => new MezzanineAssembly(rack, MezzanineTestKit.Catalog);

        private static double Floor(MezzanineRack rack, int floor) => MezzanineAreas.Of(Assembly(rack), floor) is var (racks, aisles) ? racks + aisles : 0;

        [Fact]
        public void ItIsTheLengthOfTheFrontByTheDepthOfItsPlace()
        {
            var assembly = Assembly(Example());
            var pitch = assembly.PostXs[1] - assembly.PostXs[0];
            Assert.Equal(pitch * 32.68 * 0.0254 * 0.0254, MezzanineAreas.OfFront(assembly, 1, 0, 2), 9);
            Assert.Equal(pitch * 38.4 * 0.0254 * 0.0254, MezzanineAreas.OfAisle(assembly, 2, 0, 0), 9);
            Assert.Equal(0, MezzanineAreas.OfFront(assembly, 1, 0, 0)); // load levels there

            // What an edge gives to is of another structure, whatever it measures.
            var edges = MezzanineEditing.WithAisleFloor(Example(), new[] { (0, 4), (6, 4) }, 2, true);
            edges = edges with { Aisles = edges.Aisles.Select((aisle, at) => MezzanineRules.IsEdge(edges, at) ? aisle with { Width = 40 } : aisle).ToArray() };
            Assert.Equal((true, true), (MezzanineRules.HasFloor(edges, 0, 4, 2), MezzanineRules.HasFloor(edges, 6, 4, 2)));
            Assert.Equal((0, 0), (MezzanineAreas.OfAisle(Assembly(edges), 0, 4, 2), MezzanineAreas.OfAisle(Assembly(edges), 6, 4, 2)));

            // The whole of a floor is the one of its places, the racks apart from the aisles, and the whole mezzanine the one of its floors.
            var (racks, aisles) = MezzanineAreas.Of(assembly, 0);
            Assert.Equal(Enumerable.Range(0, 12).Sum(cell => Enumerable.Range(0, 6).Sum(line => MezzanineAreas.OfFront(assembly, line, cell, 0))), racks, 6);
            Assert.Equal(Enumerable.Range(0, 12).Sum(cell => Enumerable.Range(0, 7).Sum(aisle => MezzanineAreas.OfAisle(assembly, aisle, cell, 0))), aisles, 6);
            Assert.True(racks > 0 && aisles > racks);
            Assert.Equal(Enumerable.Range(0, 3).Sum(floor => Floor(Example(), floor)), MezzanineAreas.Total(assembly), 6);

            // What there is between two fondos is of their rack.
            var fondos = Assembly(MezzanineEditing.WithFondos(Example(), new[] { 1 }, 2));
            var more = MezzanineAreas.Of(fondos, 2);
            Assert.Equal(12 * pitch * (32.68 + 12) * 0.0254 * 0.0254, more.Racks - MezzanineAreas.Of(assembly, 2).Racks, 6);
            Assert.Equal(MezzanineAreas.Of(assembly, 2).Aisles, more.Aisles, 6);
        }

        // What is measured is what is drawn as floor, whatever the mezzanine, and what the BOM counts as cover.
        [Fact]
        public void ItIsTheFloorThePlansDraw()
        {
            var example = Example() with { Accesses = Array.Empty<MezzanineAccess>() };
            var posts = MezzanineEditing.WithKind(example, 3, MezzanineLineKind.Posts);
            var cases = new (string Name, MezzanineRack Rack)[]
            {
                ("example", example),
                ("fondos", MezzanineEditing.WithFondos(example, new[] { 1, 3 }, 3)),
                ("a line of posts between aisles", posts),
                ("with a hole beside it", MezzanineEditing.WithAisleFloor(posts, new[] { (3, 4), (3, 5), (4, 5), (4, 8) }, 0, false)),
                ("at the edges", MezzanineEditing.WithAisleFloor(example, Enumerable.Range(0, 12).SelectMany(cell => new[] { (0, cell), (6, cell) }).ToList(), 1, true)),
                ("a longer cell", MezzanineEditing.WithCellLength(posts, new[] { 4 }, 120)),
                ("with no fronts", MezzanineEditing.WithFronts(posts, new[] { (3, 2), (2, 2), (4, 2) }, null)),
            };
            foreach (var (name, rack) in cases)
            {
                var assembly = Assembly(rack);
                var bom = MezzanineBom.Build(rack, MezzanineTestKit.Catalog).Components;
                for (var floor = 0; floor < rack.FloorCount; floor++)
                {
                    var drawn = MezzanineViews.Build(assembly, new MezzanineViewKey(MezzanineViewKind.Plan, floor + 1)).Shapes.Where(shape => shape.Kind == MezzanineShapeKind.Floor)
                        .Sum(shape => Math.Abs((shape.X2 - shape.X1) * (shape.Y2 - shape.Y1))) * 0.0254 * 0.0254;
                    var measured = Floor(rack, floor);
                    Assert.True(Math.Abs(drawn - measured) < 1e-6, name + ", floor " + (floor + 1) + ": " + drawn + " drawn, " + measured + " measured");
                    Assert.Equal((int)Math.Round(measured, MidpointRounding.AwayFromZero), Assert.Single(bom, one => one.ProfileId == "CUBIERTA_PISO_" + (floor + 1)).Quantity);
                }
            }
        }

        // Over the larguero of a line of posts the floors of its two aisles meet: it is floor, in the plan and in the cut. With floor at one side alone it ends there.
        [Fact]
        public void TheFloorGoesOnOverALineOfPosts()
        {
            var rack = MezzanineEditing.WithAisleFloor(MezzanineEditing.WithKind(Example(), 2, MezzanineLineKind.Posts), new[] { (3, 7) }, 0, false);
            var assembly = Assembly(rack);
            Assert.Equal("bbbbbbb-bbbb", string.Concat(Enumerable.Range(0, 12).Select(cell => MezzanineRules.HasFloorAcross(rack, 2, cell, 0) ? 'b' : '-')));
            Assert.False(MezzanineRules.HasFloorAcross(rack, 1, 0, 0)); // a rack has its own
            Assert.False(MezzanineRules.HasFloorAcross(rack, 0, 0, 0)); // the first line has nothing over it
            Assert.Equal((assembly.PostXs[1] - assembly.PostXs[0]) * assembly.DepthOf(2) * 0.0254 * 0.0254, MezzanineAreas.OfFront(assembly, 2, 0, 0), 9);
            var (top, bottom) = (assembly.LineYs[2], assembly.LineYs[2] + assembly.DepthOf(2));
            int Cut(int cell) => MezzanineViews.Build(assembly, new MezzanineViewKey(MezzanineViewKind.Section, cell + 1)).Shapes
                .Count(shape => shape.Kind == MezzanineShapeKind.Floor && Math.Abs(shape.X1 - top) < 1e-6 && Math.Abs(shape.X2 - bottom) < 1e-6);
            Assert.Equal((3, 2), (Cut(0), Cut(7)));

            // Counted with the aisles.
            Assert.Equal(Floor(rack, 0) - Enumerable.Range(0, 12).Sum(cell => Enumerable.Range(0, 6).Where(line => rack.Lines[line].Kind == MezzanineLineKind.Rack).Sum(line => MezzanineAreas.OfFront(assembly, line, cell, 0))), MezzanineAreas.Of(assembly, 0).Aisles, 6);
        }

        [Fact]
        public void ThePlanOfAFloorSaysHowManyThereAre()
        {
            string Title(int number) => MezzanineViews.Build(Assembly(Example()), new MezzanineViewKey(MezzanineViewKind.Plan, number)).Plan.Flatten().Instances.Single(piece => piece.Text?.StartsWith("Mezzanine: ") == true).Text;
            Assert.Equal("Mezzanine: planta general", Title(0));
            for (var floor = 0; floor < 3; floor++) Assert.Equal("Mezzanine: planta del Piso " + (floor + 1) + " · " + MezzanineAreas.Text(Floor(Example(), floor)), Title(floor + 1));
            Assert.Equal(("1,234.6 m²", "12 m²", "0.1 m²"), (MezzanineAreas.Text(1234.56), MezzanineAreas.Text(12.04), MezzanineAreas.Text(0.05)));
        }

        [Fact]
        public void AFloorIsCoveredWithWhatItSays()
        {
            Assert.Equal(new[] { "Aglomerado 38 mm", "MDF", "Resindek", "Rejilla", "Losacero", "Lámina antiderrapante" }, MezzanineCatalog.Decks.Select(MezzanineCatalog.LabelOf).ToArray());
            Assert.Equal(Enum.GetValues<MezzanineDeck>().OrderBy(deck => deck), MezzanineCatalog.Decks.OrderBy(deck => deck));
            foreach (var deck in MezzanineCatalog.Decks)
            {
                var rack = MezzanineEditing.WithFloor(Example(), 1, floor => floor with { Deck = deck });
                Assert.Equal(deck, MezzanineDocument.FromDomain(rack).ToDomain().Floors[1].Deck);
                Assert.Equal("Cubierta del Piso 2, " + MezzanineCatalog.LabelOf(deck) + " (m²)", MezzanineBom.Build(rack, MezzanineTestKit.Catalog).Components.Single(one => one.ProfileId == "CUBIERTA_PISO_2").Description);
            }
        }
    }
}
