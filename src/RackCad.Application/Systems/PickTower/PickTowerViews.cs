using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>The kinds of view of a tower, in the order an insertion lays them out.</summary>
    public enum PickTowerViewKind
    {
        Section,
        Face,
        LevelPlan,
        Positions,
        Structure,
    }

    /// <summary>The groups of views the page offers in «Vistas a insertar».</summary>
    [Flags]
    public enum PickTowerViewSet
    {
        None = 0,
        Sections = 1,
        Faces = 2,
        Plans = 4,
        Positions = 8,
        Structure = 16,
        All = Sections | Faces | Plans | Positions | Structure,
    }

    /// <summary>
    /// Which view of a tower: its kind and its number — the front of a cut (1-based), the side of a face (0 = A, 1 = B), the level of a plan
    /// (1 = the floor) and -1 for a table. They are the view and the section its envelope says.
    /// </summary>
    public readonly record struct PickTowerViewKey(PickTowerViewKind Kind, int Number)
    {
        public PickTowerViewSet Set => Kind switch
        {
            PickTowerViewKind.Section => PickTowerViewSet.Sections,
            PickTowerViewKind.Face => PickTowerViewSet.Faces,
            PickTowerViewKind.LevelPlan => PickTowerViewSet.Plans,
            PickTowerViewKind.Positions => PickTowerViewSet.Positions,
            _ => PickTowerViewSet.Structure,
        };
    }

    /// <summary>What a line of a view is of; each one has its layer.</summary>
    public enum PickTowerLineKind
    {
        /// <summary>A table, on the layer of the annotations.</summary>
        Table = 0,

        /// <summary>The cover of the floor of an aisle (Lote 11): no block of the library is one. Lote 12: the joists, which were lines too, are
        /// the entrepaños of the library now, and their number 2 is not given to another kind.</summary>
        Deck = 1,

        /// <summary>The steel of the tunnels (Lote 16): what is seen of its frames, beams and separators.</summary>
        Steel = 3,

        /// <summary>The same where it is behind something, or over the cut of a plan: dashed.</summary>
        SteelHidden = 4,
    }

    /// <summary>A straight line of a view: of a table, or of a piece with no block.</summary>
    public readonly record struct PickTowerLine(double X1, double Y1, double X2, double Y2, PickTowerLineKind Kind = PickTowerLineKind.Table);

    /// <summary>
    /// One view of a tower, ready to draw: what the drawer of the headers places (blocks, texts and dimensions), its lines, its box
    /// and what its block is called.
    /// </summary>
    public sealed record PickTowerView(PickTowerViewKey Key, string Caption, string BlockSuffix, HeaderRunPlan Plan, IReadOnlyList<PickTowerLine> Lines,
        double MinX, double MinY, double MaxX, double MaxY);

    /// <summary>A view and how far to the right of the insertion point its origin goes.</summary>
    public sealed record PickTowerPlacedView(PickTowerView View, double OffsetX);

    /// <summary>I-79 (Lote 2; Lote 7 with the blocks of RackCad): the views of a tower, one by one or laid out from left to right.</summary>
    public static class PickTowerViews
    {
        /// <summary>The room between two views of an insertion (inches): ten feet.</summary>
        public const double Gap = 120;

        public const double TextHeight = SelectiveAnnotations.TextHeight;

        public const double TitleHeight = 12;

        // What the texts and the dimensions take around the geometry.
        private const double LeftMargin = 150;
        private const double RightMargin = 40;
        private const double BottomMargin = 80;
        private const double TopMargin = 50;

        /// <summary>The room between the dimensions of two heights.</summary>
        private const double HeightStep = 18;

        private const double RowHeight = TextHeight * 2.5;
        private const double CellPadding = 6;

        /// <summary>
        /// The fronts whose cut is the same, in the order of the first one of each: the tower is drawn with one cut per group, the one of its
        /// first front. A blank front between two others that are not has the headers of its neighbours and no bed.
        /// </summary>
        public static IReadOnlyList<IReadOnlyList<int>> CutsOf(PickTowerRack rack)
        {
            var groups = new List<(string Signature, List<int> Fronts)>();
            var layout = rack == null ? null : PickTowerLayout.Of(rack);
            for (var front = 1; front <= (rack?.Fronts?.Count ?? 0); front++)
            {
                var signature = CutSignature(rack, layout, front);
                if (signature == null) continue;
                var known = groups.FindIndex(group => group.Signature == signature);
                if (known < 0) groups.Add((signature, new List<int> { front }));
                else groups[known].Fronts.Add(front);
            }

            return groups.Select(group => (IReadOnlyList<int>)group.Fronts).ToList();
        }

        // What decides the cut of a front; null for a blank front, which has none.
        private static string CutSignature(PickTowerRack rack, PickTowerLayout layout, int front)
        {
            if (rack.FrontAt(front).Use == PickTowerFrontUse.Blank) return null;
            var line = layout.CutLineOf(front);
            var text = new StringBuilder(PickTowerSafetyRules.CutSignature(rack, layout, front, line)).Append(layout.LineOf(line).Key);
            // The floor of an aisle goes where its two lines have a post.
            if (Enumerable.Range(1, rack.LevelCount).Where(level => rack.HasFloorAt(front, level)).ToList() is { Count: > 0 } floors)
                text.Append("piso").AppendJoin(',', floors).Append(layout.LineOf(front - 1).Key).Append('/').Append(layout.LineOf(front).Key);
            foreach (var side in new[] { PickTowerSide.A, PickTowerSide.B })
                text.Append(PickTowerLayout.IsLineRaised(rack, line, side) ? '1' : '0').Append(rack.TunnelAt(side, front) != null ? '1' : '0');
            // Lote 16: with the steel of the tunnels, the cut shows the frames of its tunnel across, which may be of another template than those of the next one.
            if (rack.Steel is { IsOn: true })
                foreach (var side in new[] { PickTowerSide.A, PickTowerSide.B })
                    text.Append('t').Append(rack.TunnelAt(side, front) is { } tunnel ? rack.CrossTunnels.ToList().IndexOf(tunnel) : -1);
            for (var level = 0; level < rack.LevelCount; level++)
            {
                var through = PickTowerLayout.EffectiveThrough(rack, front, level);
                text.Append('|');
                if (through != null) text.Append('T').Append(through.Pallets).Append(through.LoadedAtB ? 'B' : 'A');
                else
                    foreach (var side in new[] { PickTowerSide.A, PickTowerSide.B })
                    {
                        var bed = PickTowerLayout.EffectiveBed(rack, front, level, side);
                        text.Append((int)bed.Kind).Append('x').Append(bed.IsEmpty ? 0 : bed.Pallets).Append(';');
                    }
            }

            return text.ToString();
        }

        /// <summary>Every view a new tower is inserted with: a cut per group of equal fronts, the two sides, the plan of each level and the tables.</summary>
        public static IReadOnlyList<PickTowerViewKey> KeysOf(PickTowerRack rack, PickTowerViewSet set = PickTowerViewSet.All)
        {
            var keys = new List<PickTowerViewKey>();
            keys.AddRange(CutsOf(rack).Select(fronts => new PickTowerViewKey(PickTowerViewKind.Section, fronts[0])));
            keys.Add(new PickTowerViewKey(PickTowerViewKind.Face, 0));
            keys.Add(new PickTowerViewKey(PickTowerViewKind.Face, 1));
            for (var level = 1; level <= (rack?.LevelCount ?? 0); level++) keys.Add(new PickTowerViewKey(PickTowerViewKind.LevelPlan, level));
            keys.Add(new PickTowerViewKey(PickTowerViewKind.Positions, -1));
            keys.Add(new PickTowerViewKey(PickTowerViewKind.Structure, -1));
            return keys.Where(key => (set & key.Set) != 0).ToList();
        }

        /// <summary>Whether the tower has a view: a cut of one of its fronts, or the plan of one of its levels.</summary>
        public static bool Has(PickTowerRack rack, PickTowerViewKey key) => key.Kind switch
        {
            PickTowerViewKind.Section => rack?.FrontAt(key.Number) is PickTowerFront front && front.Use != PickTowerFrontUse.Blank,
            PickTowerViewKind.Face => key.Number == 0 || key.Number == 1,
            PickTowerViewKind.LevelPlan => rack != null && key.Number >= 1 && key.Number <= rack.LevelCount,
            _ => true,
        };

        /// <summary>The name of a view in the window: «Corte del frente 3», «Frente del lado A», «Planta del piso»…</summary>
        public static string CaptionOf(PickTowerViewKey key) => key.Kind switch
        {
            PickTowerViewKind.Section => "Corte del frente " + key.Number.ToString(CultureInfo.InvariantCulture),
            PickTowerViewKind.Face => "Vista frontal del lado " + (key.Number == 1 ? "B" : "A"),
            PickTowerViewKind.LevelPlan => key.Number == 1 ? "Planta del piso" : "Planta del nivel " + (key.Number - 1).ToString(CultureInfo.InvariantCulture),
            PickTowerViewKind.Positions => "Tabla de posiciones",
            _ => "Piezas de la estructura",
        };

        private static string SuffixOf(PickTowerViewKey key) => key.Kind switch
        {
            PickTowerViewKind.Section => "_CORTE_F" + key.Number.ToString(CultureInfo.InvariantCulture),
            PickTowerViewKind.Face => key.Number == 1 ? "_LADO_B" : "_LADO_A",
            PickTowerViewKind.LevelPlan => key.Number == 1 ? "_PLANTA_PISO" : "_PLANTA_N" + (key.Number - 1).ToString(CultureInfo.InvariantCulture),
            PickTowerViewKind.Positions => "_POSICIONES",
            _ => "_ESTRUCTURA",
        };

        /// <summary>One view of a tower with no errors, with its title, its names and its dimensions.</summary>
        public static PickTowerView Build(PickTowerPlans plans, PickTowerViewKey key)
        {
            if (plans == null) throw new ArgumentNullException(nameof(plans));
            if (!Has(plans.Rack, key)) throw new ArgumentOutOfRangeException(nameof(key), key, "La torre no tiene esa vista.");
            plans.Require();
            return key.Kind switch
            {
                PickTowerViewKind.Section => SectionView(plans, key),
                PickTowerViewKind.Face => FaceView(plans, key),
                PickTowerViewKind.LevelPlan => LevelView(plans, key),
                PickTowerViewKind.Positions => TableView(plans.Rack, key, "posiciones", PickTowerPositions.Heads, PickTowerPositions.Rows(plans.Rack)),
                _ => TableView(plans.Rack, key, "piezas de la estructura", PickTowerBom.Heads, PickTowerBom.StructureRows(plans)),
            };
        }

        /// <summary>The views laid out from left to right, the first at the insertion point and all with their origin at the same height.</summary>
        public static IReadOnlyList<PickTowerPlacedView> Arrange(IEnumerable<PickTowerView> views)
        {
            var placed = new List<PickTowerPlacedView>();
            var right = 0.0;
            foreach (var view in views ?? Array.Empty<PickTowerView>())
            {
                var offset = placed.Count == 0 ? 0 : right + Gap - view.MinX;
                placed.Add(new PickTowerPlacedView(view, offset));
                right = offset + view.MaxX;
            }

            return placed;
        }

        private static string NameOf(PickTowerRack rack) => string.IsNullOrWhiteSpace(rack.Name) ? "Torre de picking" : rack.Name.Trim();

        // ------------------------------------------------------------------ the cut

        private static PickTowerView SectionView(PickTowerPlans plans, PickTowerViewKey key)
        {
            var rack = plans.Rack;
            var layout = plans.Layout;
            var view = DynamicRackDefaults.IntermediateBeamView;
            var drawn = plans.Section(key.Number);
            var loose = drawn.LooseInstances.ToList();
            var total = layout.TotalDepth;
            var fronts = CutsOf(rack).FirstOrDefault(group => group.Contains(key.Number)) ?? new[] { key.Number };
            var line = layout.LineOf(layout.CutLineOf(key.Number));
            var top = line.Top;
            loose.Add(Text(NameOf(rack) + ": corte, " + Lower(PickTowerRules.FrontsText(fronts)), view, total / 2, top + 34, TitleHeight));
            loose.Add(Text("A", view, -24, top + 14, TitleHeight));
            loose.Add(Text("B", view, total + 24, top + 14, TitleHeight));
            Levels(plans, loose, view, key.Number);

            // Lote 15: «Estándar» are the ones a cut always had; «Mínimo» only the whole depth and height, «Detallado» also the elevation of each level.
            var detail = DetailOf(rack, DimensionViewKind.Lateral);
            if (detail >= DimensionDetail.Standard) foreach (var module in layout.Modules) loose.Add(Measure(view, module.Start, 0, module.End, 0, -24));
            if (detail >= DimensionDetail.Minimal) loose.Add(Measure(view, 0, 0, total, 0, -60));
            var over = layout.Modules.Where(module => module.Zone == PickTowerZone.Tunnel).ToList();
            if (over.Count > 0 && detail >= DimensionDetail.Standard)
            {
                loose.Add(Measure(view, over[0].Start, 0, over[over.Count - 1].End, 0, -42));
                var middle = (over[0].Start + over[over.Count - 1].End) / 2;
                loose.Add(Measure(view, middle, 0, middle, layout.Central.Clear, 0));
            }

            var left = Heights(view, detail, layout.Modules.Where(module => module.IsHeader).Select(module => line.Spans[module.Index].Top), loose);
            var right = Elevations(plans, view, detail, total, loose, key.Number);
            return View(key, drawn.Headers, loose, -left, -BottomMargin, total + right, top + TopMargin) with
            {
                Lines = plans.Floors.LateralLines(key.Number).Concat(PickTowerSteelViews.Section(plans, key.Number)).ToList(),
            };
        }

        /// <summary>Lote 15: the dimensions a kind of view draws, by the level of the tower and its boxes, with the rule of the other systems.</summary>
        internal static DimensionDetail DetailOf(PickTowerRack rack, DimensionViewKind kind) => DimensionViewPolicy.EffectiveDetail(rack.Dimensions, rack.DimensionViews, kind);

        // One dimension for each height its headers go up to, the lowest one nearest; it says how far to the left they take. «Mínimo» has only the
        // highest one, and «Ninguna» none.
        private static double Heights(string view, DimensionDetail detail, IEnumerable<double> tops, ICollection<HeaderBlockInstance> loose)
        {
            var heights = detail == DimensionDetail.None ? new List<double>() : tops.Distinct().OrderBy(top => top).ToList();
            if (detail == DimensionDetail.Minimal && heights.Count > 1) heights = new List<double> { heights[^1] };
            for (var i = 0; i < heights.Count; i++) loose.Add(Measure(view, 0, 0, 0, heights[i], -120 - i * HeightStep));
            return LeftMargin + Math.Max(0, heights.Count - 1) * HeightStep;
        }

        // Lote 15, «Detallado»: the elevation of each level over the floor, at the right of the view, the lowest one nearest; it says how far to the right
        // the view takes. In the cut of an aisle with a floor, the height that is walked on, the one its name says.
        private static double Elevations(PickTowerPlans plans, string view, DimensionDetail detail, double x, ICollection<HeaderBlockInstance> loose, int aisle = 0)
        {
            if (detail != DimensionDetail.Detailed) return RightMargin;
            var levels = Enumerable.Range(1, Math.Max(0, plans.Rack.LevelCount - 1)).Select(level => HeightOf(plans, aisle, level)).ToList();
            for (var i = 0; i < levels.Count; i++) loose.Add(Measure(view, x, 0, x, levels[i], 30 + i * HeightStep));
            return RightMargin + levels.Count * HeightStep;
        }

        // The name of each level at its elevation; in the cut of an aisle with a floor there, the height that is walked on.
        private static void Levels(PickTowerPlans plans, ICollection<HeaderBlockInstance> loose, string view, int aisle = 0)
        {
            for (var level = 0; level < plans.Rack.LevelCount; level++)
            {
                var floor = FloorOf(plans, aisle, level) != null;
                var elevation = HeightOf(plans, aisle, level);
                var name = PickTowerRules.LevelName(level) + (level == 0 ? string.Empty : (floor ? ", piso " : " ") + PickTowerNumbers.Inches(elevation));
                loose.Add(Text(name, view, -56, elevation + TextHeight, TextHeight));
            }
        }

        private static PickTowerFloorStretch FloorOf(PickTowerPlans plans, int aisle, int level) =>
            plans.Floors.Stretches.FirstOrDefault(one => one.Front == aisle && one.Level == level);

        // The height of a level in a view: in the cut of an aisle with a floor there, the one that is walked on.
        private static double HeightOf(PickTowerPlans plans, int aisle, int level) =>
            FloorOf(plans, aisle, level)?.Walked ?? (level == 0 ? 0 : plans.Layout.ElevationOf(level));

        // ------------------------------------------------------------------ the front view

        private static PickTowerView FaceView(PickTowerPlans plans, PickTowerViewKey key)
        {
            var rack = plans.Rack;
            var side = key.Number == 1 ? PickTowerSide.B : PickTowerSide.A;
            var view = PushBackTarimaPlacement.FrontalView;
            var drawn = plans.Face(side);
            var loose = drawn.LooseInstances.ToList();
            var length = plans.Lines[plans.Lines.Count - 1];
            var tops = plans.Layout.Lines.Select(line => line.Spans[side == PickTowerSide.A ? 0 : line.Spans.Count - 1].Top).ToList();
            var top = tops.Max();
            loose.Add(Text(NameOf(rack) + ": vista frontal del lado " + side, view, length / 2, top + 34, TitleHeight));
            Levels(plans, loose, view);
            for (var front = 1; front <= rack.Fronts.Count; front++)
                loose.Add(Text(front.ToString(CultureInfo.InvariantCulture), view, (plans.Lines[front - 1] + plans.Lines[front]) / 2, -18, TextHeight));
            // Lote 15: «Detallado» also has the width of each front and the elevation of each level.
            var detail = DetailOf(rack, DimensionViewKind.Frontal);
            if (detail >= DimensionDetail.Minimal) loose.Add(Measure(view, 0, 0, length, 0, -48));
            if (detail == DimensionDetail.Detailed)
                for (var front = 1; front <= rack.Fronts.Count; front++) loose.Add(Measure(view, plans.Lines[front - 1], 0, plans.Lines[front], 0, -32));
            var left = Heights(view, detail, tops, loose);
            var right = Elevations(plans, view, detail, length, loose);
            return View(key, drawn.Headers, loose, -left, -BottomMargin, length + right, top + TopMargin) with
            {
                Lines = plans.Floors.FrontalLines(side).Concat(PickTowerSteelViews.Face(plans, side)).ToList(),
            };
        }

        // ------------------------------------------------------------------ the plan of a level

        private static PickTowerView LevelView(PickTowerPlans plans, PickTowerViewKey key)
        {
            var rack = plans.Rack;
            const string view = "PLANTA";
            var level = key.Number - 1;
            var drawn = plans.PlanOf(level);
            var loose = drawn.LooseInstances.ToList();
            var total = plans.Layout.TotalDepth;
            var length = plans.Lines[plans.Lines.Count - 1];
            loose.Add(Text(NameOf(rack) + ": " + Lower(CaptionOf(key)), view, total / 2, length + 34, TitleHeight));
            loose.Add(Text("A", view, -24, length + 14, TitleHeight));
            loose.Add(Text("B", view, total + 24, length + 14, TitleHeight));
            for (var front = 1; front <= rack.Fronts.Count; front++)
                loose.Add(Text(front.ToString(CultureInfo.InvariantCulture), view, -24, (plans.Lines[front - 1] + plans.Lines[front]) / 2, TextHeight));
            // Lote 15: «Mínimo» and «Estándar» are the two whole measures it always had; «Detallado» also has each module and each front.
            var detail = DetailOf(rack, DimensionViewKind.Planta);
            if (detail >= DimensionDetail.Minimal)
            {
                loose.Add(Measure(view, 0, 0, total, 0, -48));
                loose.Add(Measure(view, 0, 0, 0, length, detail == DimensionDetail.Detailed ? -96 : -60));
            }

            // The chain of the fronts goes outside their numbers, and the whole length (above) outside it: with a style that writes the texts
            // horizontal, a chain at 18 in of the numbers would put its texts on them.
            if (detail == DimensionDetail.Detailed)
            {
                foreach (var module in plans.Layout.Modules) loose.Add(Measure(view, module.Start, 0, module.End, 0, -30));
                for (var front = 1; front <= rack.Fronts.Count; front++) loose.Add(Measure(view, 0, plans.Lines[front - 1], 0, plans.Lines[front], -60));
            }

            return View(key, drawn.Headers, loose, -LeftMargin, -BottomMargin, total + RightMargin, length + TopMargin) with
            {
                Lines = plans.Floors.PlanLines(level).Concat(PickTowerSteelViews.Plan(plans, level)).ToList(),
            };
        }

        // ------------------------------------------------------------------ a table

        private static PickTowerView TableView(PickTowerRack rack, PickTowerViewKey key, string what, IReadOnlyList<string> heads, IReadOnlyList<IReadOnlyList<string>> rows)
        {
            const string view = "PLANTA";
            var all = new List<IReadOnlyList<string>> { heads };
            all.AddRange(rows);
            // A column is as wide as its widest text in the widest usual font (txt.shx: a whole height per character).
            var edges = new double[heads.Count + 1];
            for (var c = 0; c < heads.Count; c++) edges[c + 1] = edges[c] + all.Max(row => row[c].Length) * TextHeight + 2 * CellPadding;
            var width = edges[heads.Count];
            var height = all.Count * RowHeight;

            var lines = new List<PickTowerLine>();
            for (var r = 0; r <= all.Count; r++) lines.Add(new PickTowerLine(0, height - r * RowHeight, width, height - r * RowHeight));
            foreach (var x in edges) lines.Add(new PickTowerLine(x, 0, x, height));
            var loose = new List<HeaderBlockInstance>();
            for (var r = 0; r < all.Count; r++)
                for (var c = 0; c < heads.Count; c++)
                    if (all[r][c].Length > 0) loose.Add(Text(all[r][c], view, (edges[c] + edges[c + 1]) / 2, height - (r + 0.5) * RowHeight, TextHeight));
            var title = NameOf(rack) + ": " + what;
            loose.Add(Text(title, view, width / 2, height + 18, TitleHeight));
            var half = Math.Max(width, title.Length * TitleHeight) / 2;
            return View(key, Array.Empty<HeaderGroup>(), loose, width / 2 - half, 0, width / 2 + half, height + 30) with { Lines = lines };
        }

        // ------------------------------------------------------------------ the pieces of a view

        private static PickTowerView View(PickTowerViewKey key, IReadOnlyList<HeaderGroup> groups, IReadOnlyList<HeaderBlockInstance> loose,
            double minX, double minY, double maxX, double maxY) =>
            new PickTowerView(key, CaptionOf(key), SuffixOf(key), new HeaderRunPlan(groups, loose), Array.Empty<PickTowerLine>(), minX, minY, maxX, maxY);

        private static HeaderBlockInstance Text(string text, string view, double x, double y, double height) =>
            SelectiveAnnotations.Label(text, view, new Point2D(x, y), height);

        private static HeaderBlockInstance Measure(string view, double x1, double y1, double x2, double y2, double offset) => new HeaderBlockInstance
        {
            Role = HeaderBlockRole.Dimension,
            View = view,
            Insertion = new Point2D(x1, y1),
            ConnectionAnchor = new Point2D(x2, y2),
            DimensionOffset = offset,
            TextHeight = TextHeight,
        };

        private static string Lower(string text) => text.Length == 0 ? text : char.ToLowerInvariant(text[0]) + text.Substring(1);
    }

    /// <summary>
    /// I-79 (decision D-15): the pallet positions of a tower, as the requests for quotation count them: per level, what its fronts carry and how
    /// many of them are equal.
    /// </summary>
    public static class PickTowerPositions
    {
        public static IReadOnlyList<string> Heads { get; } = new[] { "Nivel", "Elevación", "Lado", "Qué lleva", "Frentes", "Fondo", "Total" };

        /// <summary>One group of equal beds of a level.</summary>
        public sealed record Group(int Level, string Side, string What, int Pallets, int Fronts)
        {
            public long Total => (long)Pallets * Fronts;
        }

        public static IReadOnlyList<Group> Of(PickTowerRack rack)
        {
            var groups = new List<Group>();
            if (rack == null) return groups;
            void Add(int level, string side, string what, int pallets)
            {
                var known = groups.FindIndex(g => g.Level == level && g.Side == side && g.What == what && g.Pallets == pallets);
                if (known < 0) groups.Add(new Group(level, side, what, pallets, 1));
                else groups[known] = groups[known] with { Fronts = groups[known].Fronts + 1 };
            }

            for (var level = 0; level < rack.LevelCount; level++)
            {
                foreach (var side in new[] { PickTowerSide.A, PickTowerSide.B })
                    for (var front = 1; front <= rack.Fronts.Count; front++)
                    {
                        var bed = PickTowerLayout.EffectiveBed(rack, front, level, side);
                        if (!bed.IsEmpty) Add(level, side.ToString(), NameOf(bed.Kind), bed.Pallets);
                    }

                for (var front = 1; front <= rack.Fronts.Count; front++)
                    if (PickTowerLayout.EffectiveThrough(rack, front, level) is PickTowerThroughBed through)
                        Add(level, through.LoadedAtB ? "B hacia A" : "A hacia B", Through, through.Pallets);
            }

            return groups;
        }

        public static long TotalOf(PickTowerRack rack) => Of(rack).Sum(group => group.Total);

        public static IReadOnlyList<IReadOnlyList<string>> Rows(PickTowerRack rack)
        {
            var groups = Of(rack);
            var rows = groups.Select(group => (IReadOnlyList<string>)new[]
            {
                PickTowerRules.LevelName(group.Level), group.Level == 0 ? "—" : PickTowerNumbers.Inches(rack.Levels[group.Level - 1]), group.Side, group.What,
                PickTowerNumbers.Count(group.Fronts), PickTowerNumbers.Count(group.Pallets), PickTowerNumbers.Count(group.Total),
            }).ToList();
            foreach (var kind in groups.GroupBy(group => group.What))
                rows.Add(new[] { "Total", string.Empty, string.Empty, kind.Key, string.Empty, string.Empty, PickTowerNumbers.Count(kind.Sum(group => group.Total)) });
            rows.Add(new[] { "Total", string.Empty, string.Empty, "Toda la torre", string.Empty, string.Empty, PickTowerNumbers.Count(groups.Sum(group => group.Total)) });
            return rows;
        }

        public const string Through = "Dinámico de lado a lado"; // it was «Cama corrida» until Lote 13 (D-143)

        /// <summary>The name of what a side of a cell carries, as the window and the drawing say it.</summary>
        public static string NameOf(PickTowerBedKind kind) => kind switch
        {
            PickTowerBedKind.PushBack => "Push Back",
            PickTowerBedKind.Dynamic => "Dinámico",
            PickTowerBedKind.Floor => "Picking a piso",
            _ => "Vacío",
        };
    }
}
