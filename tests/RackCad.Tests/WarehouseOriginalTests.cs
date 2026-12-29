using System;
using System.Text.RegularExpressions;
using RackCad.Application.Layout;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>The copies of RACKLAYOUT and RACKRELLENAR take the layer and the elevation of the planta that was clicked, not of another of the rack.</summary>
    public class WarehouseOriginalTests
    {
        [Fact]
        public void ThePlantaClickedIsTheOriginalWhateverTheOrder()
        {
            Assert.Equal(1, WarehouseOriginal.Choose(new[] { "P1", "P2", "P3" }, "P2"));
            Assert.Equal(0, WarehouseOriginal.Choose(new[] { "P2", "P1" }, "P2"));
        }

        [Fact]
        public void AnotherViewOfTheRackOnlyServesWhenThereIsOnePlanta()
        {
            Assert.Equal(0, WarehouseOriginal.Choose(new[] { "P1" }, "frontal"));
            Assert.Equal(-1, WarehouseOriginal.Choose(new[] { "P1", "P2" }, "frontal"));
            Assert.Equal(-1, WarehouseOriginal.Choose(Array.Empty<string>(), "frontal"));
            Assert.StartsWith("el rack tiene 2 plantas en el dibujo.", WarehouseOriginal.SeveralText(2), StringComparison.Ordinal);
        }

        [Theory]
        [InlineData("src/RackCad.Plugin/RackLayoutCommands.cs")]
        [InlineData("src/RackCad.Plugin/RackLayoutCommands.Fill.cs")]
        public void TheTwoCommandsMeasureThePlantaClicked(string file)
        {
            var code = WorkspaceHostSource.Code(file);
            Assert.Matches(new Regex(@"PickRackBlock\([^;]*out var pickedId\)"), code);
            Assert.Contains("ReadPlantaSeed(document, plantaBlocks, pickedId, out var seed, out var problem)", code);
            Assert.DoesNotContain("FindFirstModelSpaceReference", code);
        }

        [Fact]
        public void ThePlantaChosenIsTheOneMeasured()
        {
            var layout = WorkspaceHostSource.Code("src/RackCad.Plugin/RackLayoutCommands.cs");
            Assert.Matches(new Regex(@"WarehouseOriginal\.Choose\([^;]*, pickedId\);"), layout);
            Assert.Matches(new Regex(@"var reference = references\[chosen\];\s*seed = SeedOf\(transaction, reference\);"), layout);
            Assert.Contains("referenceId = selection.ObjectId;", WorkspaceHostSource.Code("src/RackCad.Plugin/RackCommandSupport.cs"));
        }
    }
}
