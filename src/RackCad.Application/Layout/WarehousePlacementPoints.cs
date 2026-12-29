namespace RackCad.Application.Layout
{
    /// <summary>A point of the drawing where a layout places something. Pure data — no AutoCAD types.</summary>
    public readonly record struct WarehousePoint(double X, double Y, double Z);

    /// <summary>
    /// Where RACKLAYOUT and RACKRELLENAR put each reference and its label. The grid and the site are worked out in plan, so the elevation is
    /// always the one of the original: a copy placed on another plane is not beside it, and RACKDUPLICAR keeps it too.
    /// </summary>
    public static class WarehousePlacementPoints
    {
        /// <summary>The insertion of a cell of the grid, whose points are already origins of rack.</summary>
        public static WarehousePoint OfGrid(WarehouseCell cell, double seedElevation) => new WarehousePoint(cell.X, cell.Y, seedElevation);

        /// <summary>The insertion of a cell of the fill, whose points are the min corner of the footprint; the offset goes from the origin to that corner.</summary>
        public static WarehousePoint OfFill(WarehouseCell cell, double offsetX, double offsetY, double seedElevation)
            => new WarehousePoint(cell.X - offsetX, cell.Y - offsetY, seedElevation);

        /// <summary>The label of a cell: the centre of its footprint, on the plane of its rack.</summary>
        public static WarehousePoint OfLabel(double cornerX, double cornerY, double footprintX, double footprintY, double seedElevation)
            => new WarehousePoint(cornerX + footprintX / 2.0, cornerY + footprintY / 2.0, seedElevation);
    }
}
