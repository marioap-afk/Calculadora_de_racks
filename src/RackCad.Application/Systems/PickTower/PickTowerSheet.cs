using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 2): the groups of views the page offers in «Vistas a insertar»: the lateral, the two faces, the plans of every level and the
    /// table of positions. Lote 3: the table of the pieces of the structure.
    /// </summary>
    [Flags]
    public enum PickTowerViewSet
    {
        None = 0,
        Lateral = 1,
        Faces = 2,
        Plans = 4,
        Table = 8,
        Pieces = 16,
        All = Lateral | Faces | Plans | Table | Pieces,
    }

    /// <summary>I-79 (Lote 2): one view of a sheet and how far to the right of the insertion point its origin goes (inches).</summary>
    public sealed record PickTowerPlacedView(PickTowerSchematic Schematic, double OffsetX);

    /// <summary>
    /// I-79 (Lote 2): the views of a tower that one insertion draws, from left to right, each a loose block: the first one at the insertion
    /// point, each next one <see cref="PickTowerSheetBuilder.Gap"/> to the right of the box of the one before, all on the same floor (Y = 0).
    /// <see cref="Section"/> is the cross-section every view was built from; the door checks that they all travel together.
    /// </summary>
    public sealed record PickTowerSheet(PickTowerSection Section, PickTowerCount Count, IReadOnlyList<PickTowerPlacedView> Views)
    {
        /// <summary>The views, never null.</summary>
        public IReadOnlyList<PickTowerPlacedView> ViewsOrEmpty => Views ?? Array.Empty<PickTowerPlacedView>();
    }

    /// <summary>I-79 (Lote 2): builds every view of a tower and lays the chosen ones out in a sheet.</summary>
    public static class PickTowerSheetBuilder
    {
        /// <summary>The room between two views (inches): ten feet.</summary>
        public const double Gap = 120;

        /// <summary>
        /// Every view of a valid section, in the order of the sheet: the lateral, the left face, the right face, the plan of each level from the
        /// floor up, the table of positions and (Lote 3) the table of the pieces of the structure.
        /// </summary>
        public static IReadOnlyList<PickTowerSchematic> Views(PickTowerSection section)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));
            var views = new List<PickTowerSchematic>
            {
                PickTowerSchematicBuilder.Build(section),
                PickTowerFaceBuilder.Build(section, PickTowerViewKind.LeftFace),
                PickTowerFaceBuilder.Build(section, PickTowerViewKind.RightFace),
            };
            for (var level = 1; level <= section.LevelsOrEmpty.Count; level++) views.Add(PickTowerPlanBuilder.Build(section, level));
            views.Add(PickTowerTableBuilder.Build(section));
            views.Add(PickTowerPiecesTableBuilder.Build(section));
            return views;
        }

        /// <summary>The group of «Vistas a insertar» a view belongs to.</summary>
        public static PickTowerViewSet SetOf(PickTowerViewKind view) => view switch
        {
            PickTowerViewKind.LeftFace or PickTowerViewKind.RightFace => PickTowerViewSet.Faces,
            PickTowerViewKind.Plan => PickTowerViewSet.Plans,
            PickTowerViewKind.Table => PickTowerViewSet.Table,
            PickTowerViewKind.Pieces => PickTowerViewSet.Pieces,
            _ => PickTowerViewSet.Lateral,
        };

        /// <summary>The views of <paramref name="section"/> in the groups of <paramref name="set"/>, laid out.</summary>
        public static PickTowerSheet Build(PickTowerSection section, PickTowerViewSet set)
        {
            var chosen = new List<PickTowerSchematic>();
            foreach (var view in Views(section))
                if ((set & SetOf(view.View)) != 0) chosen.Add(view);
            return Arrange(section, chosen);
        }

        /// <summary>
        /// Lays <paramref name="views"/> out from left to right, in their order: the first at the insertion point, each next one
        /// <see cref="Gap"/> to the right of the box of the one before. Every view must be of <paramref name="section"/>, the very object.
        /// </summary>
        public static PickTowerSheet Arrange(PickTowerSection section, IEnumerable<PickTowerSchematic> views)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));
            var placed = new List<PickTowerPlacedView>();
            var right = 0.0;
            foreach (var view in views ?? Array.Empty<PickTowerSchematic>())
            {
                if (view == null) continue;
                if (!ReferenceEquals(view.Section, section)) throw new ArgumentException("Una vista no es del corte de la hoja.", nameof(views));
                var (minX, _, maxX, _) = view.Bounds();
                var offset = placed.Count == 0 ? 0 : right + Gap - minX;
                placed.Add(new PickTowerPlacedView(view, offset));
                right = offset + maxX;
            }

            return new PickTowerSheet(section, PickTowerCount.Of(section), placed);
        }

        /// <summary>
        /// Lote 4 (decision D-27): the same views of <paramref name="sheet"/>, of a copy of its section named <paramref name="name"/>, laid out
        /// again, so the titles and the blocks of a saved tower say the name of the rack (the automatic «Torre N» when the page left it blank).
        /// Only the texts change: the geometry is the one of the same builder. A sheet already of that name is returned as it is.
        /// </summary>
        public static PickTowerSheet Named(PickTowerSheet sheet, string name)
        {
            if (sheet?.Section == null) throw new ArgumentNullException(nameof(sheet));
            if (string.Equals(sheet.Section.Name, name, StringComparison.Ordinal)) return sheet;

            var named = sheet.Section with { Name = name };
            var all = Views(named);
            var views = new List<PickTowerSchematic>();
            foreach (var placed in sheet.ViewsOrEmpty)
            {
                var view = placed.Schematic;
                views.Add(all.First(candidate => candidate.View == view.View && candidate.Level == view.Level));
            }

            return Arrange(named, views);
        }
    }
}
