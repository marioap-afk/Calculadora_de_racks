using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.PickTower;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 Lote 14: the BOM of a tower part by part, as the Owner asked: «poder filtrar para saber cuantas piezas ocupa el pushback, cuantas el
    /// dinámico… también paso de gato… lo que es cabeceras y separadores es estructura».
    /// </summary>
    public class PickTowerBomPartsTests
    {
        private static BillOfMaterials Bom() => PickTowerBom.Build(PickTowerExample.Create(PickTowerTestKit.Catalog), PickTowerTestKit.Catalog);

        private static int Count(BillOfMaterials bom, string category) => bom.Components.Where(component => component.Category == category).Sum(component => component.Quantity);

        [Fact]
        public void EachComponentOfTheTowerSaysItsPartInTheOrderOfTheBom()
        {
            var bom = Bom();

            Assert.True(bom.HasParts);
            Assert.All(bom.Components, component => Assert.False(string.IsNullOrWhiteSpace(component.Part)));
            // The example: a Push Back of 9 deep on each side of levels 1 and 2, and a Dinámico of 18 from side to side on level 3.
            Assert.Equal(new[] { BomParts.Structure, "Push Back de 9 de fondo", "Dinámico de 18 de fondo", BomParts.Walkway, BomParts.Safety }, bom.Parts);
            // Each part together, in that order.
            Assert.Equal(bom.Parts, bom.Components.Select(component => component.Part).Distinct());
            Assert.True(bom.Components.Select(component => bom.Parts.ToList().IndexOf(component.Part)).SequenceEqual(
                bom.Components.Select(component => bom.Parts.ToList().IndexOf(component.Part)).OrderBy(index => index)));
        }

        [Fact]
        public void TheHeadersTheSeparatorsAndTheLoosePostsAreTheStructureAndTheLarguerosGoWithTheirBeds()
        {
            var bom = Bom();
            var structure = bom.OfPart(BomParts.Structure);

            // Lote 15: its derived posts go reinforced.
            Assert.Equal(new[] { BomBuilder.Cabecera, SystemBomBuilder.ReinforcedPost, SystemBomBuilder.Separator }.OrderBy(c => c),
                structure.Components.Select(component => component.Category).Distinct().OrderBy(c => c));
            foreach (var category in new[] { BomBuilder.Cabecera, SystemBomBuilder.ReinforcedPost, SystemBomBuilder.Separator })
                Assert.Equal(Count(bom, category), Count(structure, category));

            // The 128 Push Back beds with their largueros, high ends and topes; the 32 beds from side to side are Dinámicos.
            var pushBack = bom.OfPart("Push Back de 9 de fondo");
            var dynamic = bom.OfPart("Dinámico de 18 de fondo");
            Assert.Equal((128, 128, 128), (Count(pushBack, SystemBomBuilder.Cama), Count(pushBack, PushBackBomBuilder.HighEndBeam), Count(pushBack, PushBackBomBuilder.RearTope)));
            Assert.Equal(32, Count(dynamic, SystemBomBuilder.Cama));
            Assert.Equal(Count(bom, SystemBomBuilder.InOutBeam), Count(pushBack, SystemBomBuilder.InOutBeam) + Count(dynamic, SystemBomBuilder.InOutBeam));
            Assert.True(Count(pushBack, SystemBomBuilder.InOutBeam) > 0 && Count(dynamic, SystemBomBuilder.InOutBeam) > 0);
            Assert.DoesNotContain(pushBack.Components.Concat(dynamic.Components), component => component.Category == SelectiveBomBuilder.Safety || component.Category == BomBuilder.Cabecera);
        }

        [Fact]
        public void TheFloorsAreThePasoDeGatoAndTheSafetyHasTheEntranceGuides()
        {
            var bom = Bom();
            var walkway = bom.OfPart(BomParts.Walkway);
            var safety = bom.OfPart(BomParts.Safety);

            Assert.Contains(walkway.Components, component => component.Category == "Piso");
            Assert.Contains(walkway.Components, component => component.Category == "Larguero");
            Assert.All(bom.Components.Where(component => component.Category == "Piso"), component => Assert.Equal(BomParts.Walkway, component.Part));
            Assert.Equal(Count(bom, SelectiveBomBuilder.Safety), Count(safety, SelectiveBomBuilder.Safety));
            Assert.All(safety.Components, component => Assert.Equal(SelectiveBomBuilder.Safety, component.Category));
        }

        [Fact]
        public void ThePartsAddUpToTheWholeTowerPieceByPiece()
        {
            var bom = Bom();
            var parts = bom.Parts.Select(bom.OfPart).ToList();

            // The whole tower, as the Lote 13 counted it before it had parts (compared line by line with its DLL): nothing dropped or counted twice. Lote 15:
            // and the second post of each of its 35 derived posts, which go reinforced on the plate of the first (its headers are structural).
            Assert.Equal((13787 + 35, 4680), (bom.TotalPieces, bom.TotalComponents));
            Assert.Equal(new[] { ("Cabecera", 280), ("Cama", 160), ("Larguero", 138), ("Larguero IN/OUT", 192), ("Larguero intermedio", 1376), ("Larguero troquel redondo", 128),
                    ("Piso", 423), ("Poste reforzado", 35), ("Seguridad", 452), ("Separador", 1368), ("Tope posterior", 128) },
                bom.Components.GroupBy(component => component.Category).Select(group => (group.Key, group.Sum(component => component.Quantity))).OrderBy(pair => pair.Key, StringComparer.Ordinal));

            Assert.Equal(bom.TotalPieces, parts.Sum(part => part.TotalPieces));
            Assert.Equal(bom.TotalComponents, parts.Sum(part => part.TotalComponents));
            Assert.Equal(bom.Components.Count, parts.Sum(part => part.Components.Count));
            var whole = bom.Lines.ToDictionary(line => (line.Category, line.ProfileId, Math.Round(line.Length, 4)), line => line.Quantity);
            var summed = parts.SelectMany(part => part.Lines).GroupBy(line => (line.Category, line.ProfileId, Math.Round(line.Length, 4)))
                .ToDictionary(group => group.Key, group => group.Sum(line => line.Quantity));
            Assert.Equal(whole.OrderBy(pair => pair.Key.ToString()), summed.OrderBy(pair => pair.Key.ToString()));
        }

        [Fact]
        public void TheTableOfTheStructureInTheDrawingIsNotSplitByPart()
        {
            var plans = new PickTowerPlans(PickTowerExample.Create(PickTowerTestKit.Catalog), PickTowerTestKit.Catalog);
            var rows = PickTowerBom.StructureRows(plans);

            Assert.Equal(rows.Count, rows.Select(row => string.Join("|", row.Take(3))).Distinct().Count());
            Assert.Contains(rows, row => row[0] == SelectiveBomBuilder.Safety);

            // The table is the one of always: the structure, the floors and the safety in the order of their categories, with no part first. Its rows
            // are the components of those three parts of the BOM, in the same order.
            var bom = PickTowerBom.Build(plans);
            Assert.Equal(bom.Components.Where(component => component.Part is BomParts.Structure or BomParts.Walkway or BomParts.Safety)
                    .Select(component => string.Join("|", component.Category, component.Description ?? string.Empty, component.Length > 0 ? PickTowerNumbers.Inches(component.Length) : string.Empty,
                        PickTowerNumbers.Count(component.Quantity))),
                rows.Select(row => string.Join("|", row)));
        }

        [Fact]
        public void ABomWithoutPartsHasNoneAndAComponentWithoutItsPartIsOfTheOtherOnes()
        {
            var plain = new BillOfMaterials(new List<BomComponent> { new() { Category = "Cabecera", ProfileId = "C", Quantity = 2 } });
            Assert.False(plain.HasParts);
            Assert.Empty(plain.Parts);
            Assert.Null(plain.PartOf(plain.Components[0]));

            var parted = new BillOfMaterials(new List<BomComponent>
            {
                new() { Category = "Cabecera", ProfileId = "C", Quantity = 2, Part = BomParts.Structure },
                new() { Category = "Tornillo", ProfileId = "T", Quantity = 40, Calculated = 40 },
            });
            Assert.Equal(new[] { BomParts.Structure, BomParts.Others }, parted.Parts);
            Assert.Equal(BomParts.Others, parted.PartOf(parted.Components[1]));
            Assert.Equal(40, parted.OfPart(BomParts.Others).TotalComponents);
            Assert.Empty(parted.OfPart("Paso de gato").Components);
            Assert.Equal(("Push Back de 4 de fondo", "Dinámico de 6 de fondo"), (BomParts.PushBack(4), BomParts.Dynamic(6)));
        }
    }
}
