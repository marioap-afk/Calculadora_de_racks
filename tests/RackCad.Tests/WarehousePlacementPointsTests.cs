using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Layout;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>RACKLAYOUT and RACKRELLENAR place every copy at the elevation of the original, as RACKDUPLICAR does, and its label with it.</summary>
    public class WarehousePlacementPointsTests
    {
        private const string Grid = "src/RackCad.Plugin/RackLayoutCommands.cs";
        private const string Fill = "src/RackCad.Plugin/RackLayoutCommands.Fill.cs";

        [Theory]
        [InlineData(0.0)]
        [InlineData(120.0)]
        [InlineData(-36.5)]
        public void TheCopiesOfAGridKeepTheElevationOfTheOriginal(double elevation)
        {
            var plan = WarehouseGridPlanner.Plan(48, 96, 2, 3, 120, 0, seedX: 10, seedY: 20);
            var points = plan.Cells.Where(cell => !cell.IsSeed).Select(cell => (Cell: cell, Point: WarehousePlacementPoints.OfGrid(cell, elevation))).ToList();
            Assert.Equal(5, points.Count);
            Assert.All(points, one => Assert.Equal(new WarehousePoint(one.Cell.X, one.Cell.Y, elevation), one.Point));
        }

        [Theory]
        [InlineData(0.0)]
        [InlineData(120.0)]
        [InlineData(-36.5)]
        public void TheCopiesOfAFillKeepTheElevationOfTheOriginal(double elevation)
        {
            var fill = WarehouseAutoFill.Fill(new WarehouseSite(600, 400), 48, 96, 120, 0);
            Assert.True(fill.Cells.Count > 1);
            Assert.All(fill.Cells, cell => Assert.Equal(new WarehousePoint(cell.X + 2, cell.Y - 3, elevation), WarehousePlacementPoints.OfFill(cell, -2, 3, elevation)));
        }

        [Fact]
        public void TheLabelIsAtTheCentreOfTheFootprintOnThePlaneOfItsRack()
            => Assert.Equal(new WarehousePoint(34, 68, 120), WarehousePlacementPoints.OfLabel(10, 20, 48, 96, 120));

        /// <summary>What only the Plugin does: the elevation is read from the original, which is not written, and nothing is placed at a fixed one.</summary>
        [Fact]
        public void TheCommandsReadTheElevationOfTheOriginalAndPlaceWithIt()
        {
            var grid = WorkspaceHostSource.Code(Grid);
            var fill = WorkspaceHostSource.Code(Fill);
            Assert.Contains("seed.OriginZ = reference.Position.Z;", grid);
            Assert.Contains("new BlockReference(ToPoint3d(WarehousePlacementPoints.OfGrid(cell, seed.OriginZ)), definitionId)", grid);
            Assert.Contains("new BlockReference(ToPoint3d(WarehousePlacementPoints.OfFill(cell, offsetX, offsetY, seed.OriginZ)), seed.DefinitionId)", fill);
            Assert.Single(Regex.Matches(grid, @"WarehousePlacementPoints\.OfLabel\([^;]*seed\.OriginZ\)"));
            Assert.Single(Regex.Matches(fill, @"WarehousePlacementPoints\.OfLabel\([^;]*seed\.OriginZ\)"));
            Assert.Single(Regex.Matches(grid, @"new Point3d\(")); // the one that turns a point of the layout into one of AutoCAD
            Assert.DoesNotContain("new Point3d(", fill);
            foreach (var code in new[] { grid, fill })
            {
                Assert.Single(Regex.Matches(code, @"OpenMode\.ForWrite")); // the model space, to append; never the original
                Assert.DoesNotContain("UpgradeOpen", code);
            }
        }
    }
}
